using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

namespace RomSelect;
public sealed record ReleaseInfo(string Tag,string Name,string ExeUrl,string ExeName,string SumsUrl);
public static class MameTools {
 public static string? Find(string folder){
  if(string.IsNullOrWhiteSpace(folder))return null;
  if(File.Exists(folder)&&Path.GetExtension(folder).Equals(".exe",StringComparison.OrdinalIgnoreCase))return folder;
  foreach(var name in new[]{"mame.exe","mame64.exe"}){var p=Path.Combine(folder,name);if(File.Exists(p))return p;}return null;
 }
 static ProcessStartInfo StartInfo(string exe,IEnumerable<string> args){
  var s=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetDirectoryName(exe)??Environment.CurrentDirectory};foreach(var a in args)s.ArgumentList.Add(a);return s;
 }
 public static async Task<string> RunAsync(string exe,IEnumerable<string> args,CancellationToken ct){
  using var p=Process.Start(StartInfo(exe,args))??throw new IOException("Impossible de démarrer MAME");
  using var registration=ct.Register(()=>{try{if(!p.HasExited)p.Kill(true);}catch{}});
  var output=p.StandardOutput.ReadToEndAsync(ct);var error=p.StandardError.ReadToEndAsync(ct);
  await p.WaitForExitAsync(ct);return (await output)+"\n"+(await error)+"\nCode retour : "+p.ExitCode;
 }
 public static async Task<CatalogData> CatalogAsync(string exe,CatalogData old,CancellationToken ct){
  var temp=Path.Combine(Path.GetTempPath(),"romselect-"+Guid.NewGuid().ToString("N")+".xml");
  try{
   using var p=Process.Start(StartInfo(exe,["-listxml"]))??throw new IOException("Impossible de démarrer MAME");
   using var registration=ct.Register(()=>{try{if(!p.HasExited)p.Kill(true);}catch{}});
   var err=p.StandardError.ReadToEndAsync(ct);
   await using(var file=File.Create(temp)){await p.StandardOutput.BaseStream.CopyToAsync(file,ct);}
   await p.WaitForExitAsync(ct);if(p.ExitCode!=0)throw new IOException(await err);
   return await Task.Run(()=>{using var f=File.OpenRead(temp);return Files.ParseMameXml(f,old);},ct);
  }finally{if(File.Exists(temp))try{File.Delete(temp);}catch{}}
 }
 static HttpClient Http(){
  var client=new HttpClient(){Timeout=TimeSpan.FromMinutes(15)};client.DefaultRequestHeaders.UserAgent.ParseAdd("RomSelect/1.11");return client;
 }
 public static async Task<string> VersionAsync(string exe,CancellationToken ct){
  var raw=await RunAsync(exe,["-help"],ct);var m=System.Text.RegularExpressions.Regex.Match(raw,@"MAME v(\d+\.\d+)");return m.Success?m.Groups[1].Value:"Inconnue";
 }
 public static async Task<ReleaseInfo> LatestAsync(CancellationToken ct,string version=""){
  using var client=Http();using var json=JsonDocument.Parse(await client.GetStringAsync("https://api.github.com/repos/mamedev/mame/releases/"+(System.Text.RegularExpressions.Regex.IsMatch(version,@"^0\.\d{2,3}$")?"tags/mame"+version.Replace(".",""):"latest"),ct));
  var root=json.RootElement;string tag=root.GetProperty("tag_name").GetString()??"",name=root.GetProperty("name").GetString()??tag;
  string url="",assetName="",sums="";
  foreach(var a in root.GetProperty("assets").EnumerateArray()){
   string n=a.GetProperty("name").GetString()??"",u=a.GetProperty("browser_download_url").GetString()??"";
   if(n.EndsWith("b_x64.exe",StringComparison.OrdinalIgnoreCase)){url=u;assetName=n;}
   if(n=="SHA256SUMS")sums=u;
  }
  if(url==""||sums=="")throw new IOException("La publication officielle ne contient pas l'archive Windows x64 et les sommes SHA-256.");
  return new(tag,name,url,assetName,sums);
 }
 public static async Task<string> InstallAsync(ReleaseInfo r,string folder,IProgress<(long done,long total)> progress,CancellationToken ct){
  // Never extract over an existing installation.
  if(Directory.Exists(folder)&&Directory.EnumerateFileSystemEntries(folder).Any())throw new IOException("Le dossier d'installation doit être vide.");
  var temp=Path.Combine(Path.GetTempPath(),"RomSelect-"+Guid.NewGuid().ToString("N")+".exe");
  try{
   using var http=Http();var sums=await http.GetStringAsync(r.SumsUrl,ct);string? expected=null;
   foreach(var line in sums.Split('\n')){
    var parts=line.Trim().Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
    if(parts.Length>=2&&parts[^1].TrimStart('*').Equals(r.ExeName,StringComparison.OrdinalIgnoreCase)&&parts[0].Length==64){expected=parts[0];break;}
   }
   if(expected==null)throw new IOException("Somme SHA-256 officielle introuvable. Aucun exécutable ne sera lancé.");
   using(var response=await http.GetAsync(r.ExeUrl,HttpCompletionOption.ResponseHeadersRead,ct)){
    response.EnsureSuccessStatusCode();long total=response.Content.Headers.ContentLength??0;
    await using var input=await response.Content.ReadAsStreamAsync(ct);await using var output=File.Create(temp);
    var buffer=new byte[262144];int n;long done=0;while((n=await input.ReadAsync(buffer,ct))>0){await output.WriteAsync(buffer.AsMemory(0,n),ct);done+=n;progress.Report((done,total));}
   }
   using(var f=File.OpenRead(temp)){var got=Convert.ToHexString(await SHA256.HashDataAsync(f,ct));if(!got.Equals(expected,StringComparison.OrdinalIgnoreCase))throw new IOException("SHA-256 incorrect. Archive rejetée.");}
   ct.ThrowIfCancellationRequested();Directory.CreateDirectory(folder);
   if(Directory.EnumerateFileSystemEntries(folder).Any())throw new IOException("Le dossier n'est plus vide, extraction interrompue.");
   var s=new ProcessStartInfo(temp){UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=folder};s.ArgumentList.Add("-y");s.ArgumentList.Add("-o"+folder);
   using var p=Process.Start(s)??throw new IOException("Impossible d'extraire MAME.");
   using var registration=ct.Register(()=>{try{if(!p.HasExited)p.Kill(true);}catch{}});
   await p.WaitForExitAsync(ct);if(p.ExitCode!=0||Find(folder)==null)throw new IOException("Extraction non confirmée. Vérifie le dossier et le mode d'extraction de l'archive officielle.");
   return Find(folder)!;
  }finally{if(File.Exists(temp))try{File.Delete(temp);}catch{}}
 }
}
