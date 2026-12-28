using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Reflection.PortableExecutable;
using System.Buffers.Binary;
using System.Text;
namespace RomSelect;
public sealed record UpdateManifest(string App,string Version,string Sha256,long Size);
public sealed record UpdateRequest(string Target,string OldHash,string NewHash,string Version,int ParentPid,string OldCache="");
public sealed record UpdateComplete(string OldCache,string HostCache,string ProgramName);
public sealed record UpdateHistory(string Target,string Backup,string Hash);
public static class Updater {
 public const string PublishedUrl=""; // Reserved: set to trusted HTTPS release URL when published.
 public const string CurrentVersion="1.10.0";
 static string Root=>Path.Combine(Files.DataDir,"Updates");
 static string History=>Path.Combine(Root,"previous.json");
 static string Hash(string path){using var f=File.OpenRead(path);return Convert.ToHexString(SHA256.HashData(f));}
 static bool Same(string a,string b)=>Exporter.Same(a,b);
 static bool ValidHash(string? h)=>h!=null&&h.Length==64&&h.All(Uri.IsHexDigit);
 public static string Downloads(){
  try{var id=new Guid("374DE290-123F-4565-9164-39C4925E467B");if(SHGetKnownFolderPath(ref id,0,IntPtr.Zero,out var p)==0){try{var s=Marshal.PtrToStringUni(p);if(!string.IsNullOrWhiteSpace(s))return s;}finally{Marshal.FreeCoTaskMem(p);}}}catch{}
  return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),"Downloads");
 }
 [DllImport("shell32.dll")]static extern int SHGetKnownFolderPath(ref Guid id,uint flags,IntPtr token,out IntPtr path);
 static Version ParseVersion(string s){if(!Version.TryParse(s,out var v)||v.Major<0||v.Minor<0)return new Version(0,0,0);return new Version(v.Major,v.Minor,Math.Max(v.Build,0));}
 public static void ValidateCandidate(string path,UpdateManifest m){
  // Verify PE32+ / AMD64 / executable image, in addition to product/version.
  using(var f=File.OpenRead(path))using(var reader=new BinaryReader(f)){
   if(f.Length<128||reader.ReadUInt16()!=0x5a4d)throw new IOException("Exécutable Windows non reconnu.");
   f.Position=0x3c;var offset=reader.ReadInt32();if(offset<64||offset>f.Length-26)throw new IOException("En-tête PE invalide.");
   f.Position=offset;if(reader.ReadUInt32()!=0x4550||reader.ReadUInt16()!=0x8664)throw new IOException("Le paquet n’est pas pour Windows x64.");
   f.Position=offset+22;var flags=reader.ReadUInt16();if((flags&2)==0||(flags&0x2000)!=0||reader.ReadUInt16()!=0x20b)throw new IOException("Image Windows x64 invalide.");
  }
  var version=VersionFields(path);
  if(ParseVersion(version.GetValueOrDefault("FileVersion",""))!=ParseVersion(m.Version)||!string.Equals(version.GetValueOrDefault("ProductName",""),"RomSelect",StringComparison.OrdinalIgnoreCase))throw new IOException("Identité/version de l'exécutable non conforme.");
 }
 static Dictionary<string,string> VersionFields(string path){
  // Read only the executable's RT_VERSION resource, not arbitrary embedded strings.
  using var stream=File.OpenRead(path);using var pe=new PEReader(stream);
  var directory=pe.PEHeaders.PEHeader?.ResourceTableDirectory??throw new IOException("Ressources PE absentes.");
  if(directory.Size<=0||directory.Size>64_000_000)throw new IOException("Ressources PE invalides.");
  var data=pe.GetSectionData(directory.RelativeVirtualAddress).GetContent(0,directory.Size).ToArray();
  uint U32(int o)=>BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(o,4));
  int Count(int o)=>BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(o+12,2))+BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(o+14,2));
  int FindDir(int o,int? id){int count=Count(o);for(int i=0;i<count;i++){int e=o+16+8*i;uint name=U32(e),v=U32(e+4);if((id==null||name==(uint)id)&&(v&0x80000000)!=0)return checked((int)(v&0x7fffffff));}throw new IOException("Ressource de version PE introuvable.");}
  int type=FindDir(0,16),nameDir=FindDir(type,null);int leaf=-1;
  for(int i=0;i<Count(nameDir);i++){uint v=U32(nameDir+16+i*8+4);if((v&0x80000000)==0){leaf=checked((int)v);break;}}
  if(leaf<0)throw new IOException("Ressource de version PE introuvable.");
  int rva=checked((int)U32(leaf)),size=checked((int)U32(leaf+4));if(size<=0||size>1_000_000)throw new IOException("Ressource version invalide.");
  var raw=pe.GetSectionData(rva).GetContent(0,size).ToArray();var fields=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
  int U16(int o)=>BinaryPrimitives.ReadUInt16LittleEndian(raw.AsSpan(o,2));
  int Align(int o)=>(o+3)&~3;
  void Walk(int start,int limit,int depth){
   if(depth>8||start+6>limit)return;
   int len=U16(start),valueLen=U16(start+2),kind=U16(start+4),end=start+len;if(len<6||end>limit)return;
   int k=start+6;while(k+1<end&&U16(k)!=0)k+=2;if(k+1>=end)return;
   var key=Encoding.Unicode.GetString(raw,start+6,k-(start+6));int value=Align(k+2),bytes=kind==1?valueLen*2:valueLen;
   if(value+bytes>end)return;
   if(kind==1&&bytes>0&&(key=="FileVersion"||key=="ProductName"))fields[key]=Encoding.Unicode.GetString(raw,value,bytes).TrimEnd('\0');
   int next=Align(value+bytes);
   while(next+6<=end){int childLen=U16(next);if(childLen<6||next+childLen>end)break;Walk(next,end,depth+1);next=Align(next+childLen);}
  }
  Walk(0,raw.Length,0);return fields;
 }
 static string CacheRoot(string name)=>Path.Combine(Path.GetTempPath(),".net",name);
 static string NativeCache(){
  try{
   if(!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOTNET_BUNDLE_EXTRACT_BASE_DIR")))return "";
   string name=Path.GetFileNameWithoutExtension(Environment.ProcessPath)??"";if(name=="")return "";
   var root=CacheRoot(name);
   foreach(var p in (AppContext.GetData("NATIVE_DLL_SEARCH_DIRECTORIES") as string??"").Split(Path.PathSeparator,StringSplitOptions.RemoveEmptyEntries)){
    var full=Path.TrimEndingDirectorySeparator(Path.GetFullPath(p));var parent=Path.GetDirectoryName(full);if(parent!=null&&Same(parent,root)&&Directory.Exists(full)&&Exporter.NoReparse(full))return full;
   }
  }catch{}return "";
 }
 static void CleanCache(string path,string name){
  if(path==""||name==""||!Directory.Exists(path)||!Exporter.NoReparse(path))return;
  if(!Same(Path.GetDirectoryName(path)!,CacheRoot(name)))return;
  var active=NativeCache();if(active==""||Same(active,path))return;
  var entries=Directory.EnumerateFileSystemEntries(path).ToArray();
  // Conservative: never walk arbitrary nested directories or delete unknown file types.
  if(entries.Any(f=>Directory.Exists(f)||!Exporter.NoReparse(f)||!new[]{".dll",".exe",".json",".pdb",".dat",".bin",".winmd"}.Contains(Path.GetExtension(f),StringComparer.OrdinalIgnoreCase)))return;
  foreach(var f in entries)try{File.Delete(f);}catch{}
  if(!Directory.EnumerateFileSystemEntries(path).Any())Directory.Delete(path);
 }
 public static UpdateManifest ReadManifest(string zip){
  using var archive=ZipFile.OpenRead(zip);var manifests=archive.Entries.Where(e=>e.FullName=="RomSelect.update.json").ToArray();var files=archive.Entries.Where(e=>e.FullName=="RomSelect.exe").ToArray();
  if(manifests.Length!=1||files.Length!=1||manifests[0].Length>8192)throw new IOException("Paquet RomSelect non reconnu.");
  using var stream=manifests[0].Open();var m=JsonSerializer.Deserialize<UpdateManifest>(stream,Files.JsonOptions)??throw new IOException("Manifeste absent.");
  if(m.App!="RomSelect"||m.Sha256==null||!ValidHash(m.Sha256)||ParseVersion(m.Version)<=new Version(0,0,0)||m.Size<=0||m.Size>350_000_000||files[0].Length!=m.Size)throw new IOException("Manifeste de mise à jour invalide.");
  return m;
 }
 public static string? FindLatest(string folder){
  if(!Directory.Exists(folder))return null;var found=new List<(string path,Version version)>();
  foreach(var f in Directory.EnumerateFiles(folder,"RomSelect*.zip"))try{var m=ReadManifest(f);if(ParseVersion(m.Version)>ParseVersion(CurrentVersion))found.Add((f,ParseVersion(m.Version)));}catch{}
  return found.OrderByDescending(x=>x.version).FirstOrDefault().path;
 }
 public static Task<(string Stage,UpdateManifest Manifest)> Prepare(string local,string url,CancellationToken ct)=>PrepareCore(local,url,null,null,null,ct);
 public static Task<(string Stage,UpdateManifest Manifest)> PrepareGitHub(GitHubRelease release,string? token,IProgress<(long Done,long Total)>? progress,CancellationToken ct)=>PrepareCore("","",release,token,progress,ct);
 static async Task<(string Stage,UpdateManifest Manifest)> PrepareCore(string local,string url,GitHubRelease? release,string? token,IProgress<(long Done,long Total)>? progress,CancellationToken ct){
  Directory.CreateDirectory(Root);if(!Exporter.NoReparse(Root))throw new IOException("Dossier de mise à jour non sûr.");
  string stage=Path.Combine(Root,"stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
  try{
   if(release!=null){
    local=Path.Combine(stage,"package.zip");
    await GitHubUpdates.DownloadAsync(release,token,local,progress,ct);
   }else if(url!=""){
    if(!Uri.TryCreate(url,UriKind.Absolute,out var uri)||uri.Scheme!=Uri.UriSchemeHttps)throw new IOException("Une URL HTTPS directe est requise.");
    local=Path.Combine(stage,"package.zip");using var http=new HttpClient(new HttpClientHandler{AllowAutoRedirect=true,MaxAutomaticRedirections=5}){Timeout=TimeSpan.FromMinutes(10)};
    using var response=await http.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead,ct);response.EnsureSuccessStatusCode();if(response.RequestMessage?.RequestUri?.Scheme!=Uri.UriSchemeHttps)throw new IOException("Redirection non sécurisée.");
    if(response.Content.Headers.ContentLength>400_000_000)throw new IOException("Paquet trop volumineux.");
    await using var input=await response.Content.ReadAsStreamAsync(ct);await using var output=new FileStream(local,FileMode.CreateNew,FileAccess.Write);
    var buffer=new byte[131072];long total=0;int n;while((n=await input.ReadAsync(buffer,ct))>0){total+=n;if(total>400_000_000)throw new IOException("Paquet trop volumineux.");await output.WriteAsync(buffer.AsMemory(0,n),ct);}
   }
   var m=ReadManifest(local);if(release!=null&&ParseVersion(m.Version)!=release.Version)throw new IOException("Version du paquet GitHub différente de la publication.");if(ParseVersion(m.Version)<=ParseVersion(CurrentVersion))throw new IOException("La version sélectionnée n'est pas plus récente que "+CurrentVersion+".");
   string candidate=Path.Combine(stage,"candidate.exe");using(var archive=ZipFile.OpenRead(local)){var entry=archive.GetEntry("RomSelect.exe")!;await using var a=entry.Open();await using var b=new FileStream(candidate,FileMode.CreateNew,FileAccess.Write);await a.CopyToAsync(b,ct);}
   if(new FileInfo(candidate).Length!=m.Size||!Hash(candidate).Equals(m.Sha256,StringComparison.OrdinalIgnoreCase))throw new IOException("SHA-256 du programme incorrect.");
   ValidateCandidate(candidate,m);
   return(stage,m);
  }catch{Clean(stage);throw;}
 }
 public static void Launch(string stage,UpdateManifest m){
  var target=Environment.ProcessPath??throw new IOException("Exécutable actif introuvable.");
  if(!Exporter.NoReparse(target)||Exporter.Inside(Files.DataDir,target)||Path.GetExtension(target).ToLowerInvariant()!=".exe")throw new IOException("Emplacement du programme non pris en charge.");
  var req=new UpdateRequest(target,Hash(target),m.Sha256,m.Version,Environment.ProcessId,NativeCache());
  File.WriteAllText(Path.Combine(stage,"request.json"),JsonSerializer.Serialize(req,Files.JsonOptions));
  var host=Path.Combine(stage,"RomSelect.UpdateHost.exe");File.Copy(target,host,false);
  var s=new ProcessStartInfo(host){UseShellExecute=false,WorkingDirectory=stage};s.ArgumentList.Add("--romselect-apply");s.ArgumentList.Add(stage);_ = Process.Start(s)??throw new IOException("Impossible de démarrer le programme de mise à jour.");
 }
 static bool ValidStage(string stage)=>Exporter.Inside(Root,stage)&&Same(Path.GetDirectoryName(stage)!,Root)&&System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(stage),@"^stage-[0-9a-f]{32}$")&&Exporter.NoReparse(stage);
 public static void Clean(string stage){
  if(!ValidStage(stage)||!Directory.Exists(stage))return;
  foreach(var name in new[]{"candidate.exe","RomSelect.UpdateHost.exe","package.zip","request.json","complete.json","previous.obsolete.exe"}){
   var f=Path.Combine(stage,name);try{if(File.Exists(f)&&Exporter.NoReparse(f))File.Delete(f);}catch{}
  }
  try{if(!Directory.EnumerateFileSystemEntries(stage).Any())Directory.Delete(stage);}catch{}
 }
 public static void CleanCompleted(){
  if(!Directory.Exists(Root)||!Exporter.NoReparse(Root))return;
  foreach(var stage in Directory.EnumerateDirectories(Root,"stage-*"))if(ValidStage(stage)&&File.Exists(Path.Combine(stage,"complete.json"))){
   try{var c=JsonSerializer.Deserialize<UpdateComplete>(File.ReadAllText(Path.Combine(stage,"complete.json")),Files.JsonOptions);if(c!=null){CleanCache(c.OldCache,c.ProgramName);CleanCache(c.HostCache,"RomSelect.UpdateHost");}}catch{}
   Clean(stage);
  }
 }
 public static void Apply(string stage){
  if(!ValidStage(stage)||!Same(Environment.ProcessPath??"",Path.Combine(stage,"RomSelect.UpdateHost.exe")))throw new IOException("Hôte de mise à jour invalide.");
  var r=JsonSerializer.Deserialize<UpdateRequest>(File.ReadAllText(Path.Combine(stage,"request.json")),Files.JsonOptions)??throw new IOException("Requête invalide.");
  if(!ValidHash(r.OldHash)||!ValidHash(r.NewHash)||!Exporter.NoReparse(r.Target)||Exporter.Inside(Files.DataDir,r.Target)||!Hash(Environment.ProcessPath!).Equals(r.OldHash,StringComparison.OrdinalIgnoreCase))throw new IOException("Requête non conforme.");
  try{using var p=Process.GetProcessById(r.ParentPid);if(!p.WaitForExit(45000))throw new IOException("RomSelect n'est pas fermé. Mise à jour annulée.");}catch(ArgumentException){}
  var candidate=Path.Combine(stage,"candidate.exe");if(!Hash(candidate).Equals(r.NewHash,StringComparison.OrdinalIgnoreCase)||!Hash(r.Target).Equals(r.OldHash,StringComparison.OrdinalIgnoreCase))throw new IOException("L'exécutable a changé depuis la confirmation.");
  ValidateCandidate(candidate,new UpdateManifest("RomSelect",r.Version,r.NewHash,new FileInfo(candidate).Length));
  string tmp=r.Target+".romselect-update-"+Guid.NewGuid().ToString("N")+".tmp";string backup=r.Target+".previous.exe";string? obsolete=null;
  // Previous program backups are only cleaned if recorded and unchanged.
  UpdateHistory? history=null;try{history=JsonSerializer.Deserialize<UpdateHistory>(File.ReadAllText(History),Files.JsonOptions);}catch{}
  if(history!=null&&Same(history.Target,r.Target)&&Same(Path.GetDirectoryName(history.Backup)!,Path.GetDirectoryName(r.Target)!)&&
     Path.GetFileName(history.Backup).StartsWith(Path.GetFileName(r.Target)+".previous",StringComparison.OrdinalIgnoreCase)&&
     File.Exists(history.Backup)&&Exporter.NoReparse(history.Backup)&&Hash(history.Backup)==history.Hash)obsolete=history.Backup;
  if(File.Exists(backup))backup=r.Target+".previous-"+Guid.NewGuid().ToString("N")+".exe";
  try{
   File.Copy(candidate,tmp,false);if(!Hash(tmp).Equals(r.NewHash,StringComparison.OrdinalIgnoreCase))throw new IOException("Copie de mise à jour incorrecte.");
   File.Replace(tmp,r.Target,backup,true);
   try{
    var proc=Process.Start(new ProcessStartInfo(r.Target){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(r.Target)!})??throw new IOException("Nouveau RomSelect non démarré.");
    // Preserve current backup; remove only previous verified program backup after launch.
    if(obsolete!=null)try{File.Delete(obsolete);}catch{}
    try{File.WriteAllText(History,JsonSerializer.Serialize(new UpdateHistory(r.Target,backup,Hash(backup)),Files.JsonOptions));File.WriteAllText(Path.Combine(stage,"complete.json"),JsonSerializer.Serialize(new UpdateComplete(r.OldCache,NativeCache(),Path.GetFileNameWithoutExtension(r.Target)),Files.JsonOptions));}catch{}
   }catch{var failed=r.Target+".failed-"+Guid.NewGuid().ToString("N")+".exe";File.Replace(backup,r.Target,failed,true);throw;}
  }finally{if(File.Exists(tmp))try{File.Delete(tmp);}catch{}}
 }
}
