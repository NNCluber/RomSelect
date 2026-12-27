using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.Data.Sqlite;
namespace RomSelect;
public sealed class PlanItem {
 public string Relative{get;set;}="";public string SourcePath{get;set;}="";public string Destination{get;set;}="";public string Type{get;set;}="";public string Reason{get;set;}="";public long Bytes{get;set;}
 public List<string> Owners{get;set;}=[];public bool Replace{get;set;} public string SharedWith{get;set;}="";public string Audit{get;set;}="Non vérifiée";public string State{get;set;}="À copier";public string Size=>Bytes>0?Files.Size(Bytes):"";
 public bool Missing=>SourcePath==""&&State!="Déjà en destination";
}
public sealed record PlanRoot(string Id,string File,string Destination);
public sealed class ExportPlan {public string Source{get;set;}="";public List<PlanRoot> Roots{get;set;}=[];public List<PlanItem> Items{get;set;}=[];public List<string> Notes{get;set;}=[];public int Selected=>Roots.Count;public long Bytes=>Items.Where(x=>x.State=="À copier"||x.Replace).Sum(x=>x.Bytes);}
public sealed record CopyReport(string Summary,string Log,bool Success);
public sealed record ManifestFile(string Destination,string Relative,string Type,List<string> Owners,string Sha256,bool Created,bool Deleted=false);
public sealed record AuditResult(string Id,string Destination,string Status,string Raw) {
 public static AuditResult Parse(string id,string path,string raw){
  var escaped=System.Text.RegularExpressions.Regex.Escape(id);
  var match=System.Text.RegularExpressions.Regex.Match(raw,@"(?im)^romset\s+"+escaped+@"(?:\s+\[[^\]]+\])?\s+is\s+(good|best available|bad)\s*$");
  string status=match.Success?match.Groups[1].Value switch{"good"=>"Valide","best available"=>"Meilleur disponible","bad"=>"Invalide",_=>"Indéterminé"}:"Indéterminé";
  return new(id,path,status,raw);
 }
}
public static class Exporter {
 public static bool Same(string a,string b)=>Path.TrimEndingDirectorySeparator(Path.GetFullPath(a)).Equals(Path.TrimEndingDirectorySeparator(Path.GetFullPath(b)),StringComparison.OrdinalIgnoreCase);
 public static bool Inside(string root,string path){if(root=="")return false;var r=Path.GetFullPath(root);var prefix=Path.EndsInDirectorySeparator(r)?r:r+Path.DirectorySeparatorChar;return Same(root,path)||Path.GetFullPath(path).StartsWith(prefix,StringComparison.OrdinalIgnoreCase);}
 public static bool NeoGame(Meta? m)=>m?.Platform=="Neo Geo"&&m.Kind!="BIOS"&&m.Kind!="Périphérique";
 public static ExportPlan Build(string source,string dest,IEnumerable<InventoryEntry> selected,Dictionary<string,Meta> index,string refVersion,string neo=""){
  if(!Directory.Exists(source))throw new IOException("Le dossier source n'est pas disponible.");
  if(string.IsNullOrWhiteSpace(dest)||Inside(source,dest)|| (neo!=""&&(Inside(source,neo)||Same(dest,neo))))throw new IOException("Les dossiers source, MAME et Neo Geo doivent être distincts.");
  var archives=Directory.EnumerateFiles(source).Where(Files.IsArchive).Select(p=>new FileInfo(p)).ToList();
  var byName=archives.GroupBy(f=>f.Name,StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.First(),StringComparer.OrdinalIgnoreCase);
  var byId=archives.GroupBy(f=>Files.Id(f.Name),StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.OrderBy(f=>f.Extension.Equals(".7z",StringComparison.OrdinalIgnoreCase)?0:1).First(),StringComparer.OrdinalIgnoreCase);
  var plan=new ExportPlan{Source=source};var items=new Dictionary<string,PlanItem>(StringComparer.OrdinalIgnoreCase);
  foreach(var e in selected.Where(x=>x.Selected)){
   string id=Files.Id(e.File);if(!Files.ValidId(id)||Files.ValidName(e.File)!=e.File)throw new IOException("Nom de ROM invalide : "+e.File);
   string target=neo!=""&&NeoGame(index.GetValueOrDefault(id))?neo:dest;target=Path.GetFullPath(target);
   plan.Roots.Add(new(id,e.File,target));
   void Add(string relative,FileInfo? f,string type,string reason,bool required=false){
    if(!Files.SafeRelative(target,relative))throw new IOException("Chemin interdit : "+relative);
    string key=Path.Combine(target,relative);
    if(!items.TryGetValue(key,out var item)){
     bool exists=File.Exists(key);
     item=new(){Relative=relative,Destination=target,SourcePath=f?.FullName??"",Type=type,Reason=reason,Bytes=f?.Length??0,State=f!=null?(exists?"Déjà présent":"À copier"):(exists?"Déjà en destination":required?"Manquant":"Dépendance à vérifier")};items[key]=item;
    }
    if(type=="Sélection")item.Type=type;
    if(e.ForceReplace&&f!=null&&File.Exists(key)){item.Replace=true;item.State="Remplacement demandé";}

    if(!item.Owners.Contains(id,StringComparer.OrdinalIgnoreCase))item.Owners.Add(id);
   }
   byName.TryGetValue(e.File,out var rootFile);Add(e.File,rootFile,"Sélection",id,true);
   var pending=new Stack<string>();pending.Push(id);var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
   while(pending.TryPop(out var current)){
    if(!seen.Add(current))continue;
    if(!index.TryGetValue(current,out var m)){plan.Notes.Add(current+" : dépendances inconnues.");continue;}
    if(m.Version!=refVersion)plan.Notes.Add(current+" : métadonnées historiques "+m.Version);
    foreach(var dep in m.Deps.Where(Files.ValidId)){
     if(dep==current)continue;var dm=index.GetValueOrDefault(dep);string type=dm?.Kind switch{"BIOS"=>"BIOS","Périphérique"=>"Périphérique",_=>"Parent / dépendance"};
     if(byId.TryGetValue(dep,out var f))Add(f.Name,f,type,current);
     else if(dm?.HasMedia!=false){
      var name=new[]{dep+".7z",dep+".zip"}.FirstOrDefault(n=>File.Exists(Path.Combine(target,n)))??dep+".7z";
      Add(name,null,type,current+" ; archive externe absente de la source (peut être intégrée).");
     }
     pending.Push(dep);
    }
    foreach(var disk in m.Disks){
     var parts=disk.Split('|');string name=parts[0];if(name==""||name!=Path.GetFileName(name)||name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)continue;
     var folders=new List<string>{m.Id};var p=m.Parent!=""?m.Parent:m.RomOf;var visited=new HashSet<string>(StringComparer.OrdinalIgnoreCase){m.Id};
     while(Files.ValidId(p)&&visited.Add(p)){folders.Add(p);p=index.TryGetValue(p,out var pm)?(pm.Parent!=""?pm.Parent:pm.RomOf):"";}
     var paths=(from folder in folders from n in parts.Where(n=>n!=""&&n==Path.GetFileName(n)&&n.IndexOfAny(Path.GetInvalidFileNameChars())<0) select Path.Combine(folder,n+".chd")).ToList();
     var rel=paths.FirstOrDefault(x=>File.Exists(Path.Combine(source,x)));if(rel!=null)Add(rel,new FileInfo(Path.Combine(source,rel)),"CHD",current);
     else Add(paths.FirstOrDefault(x=>File.Exists(Path.Combine(target,x)))??Path.Combine(m.Id,name+".chd"),null,"CHD",current);
    }
   }
  }
  plan.Items=items.Values.OrderBy(x=>x.Destination).ThenBy(x=>x.Type=="Sélection"?0:x.Type=="BIOS"?1:2).ThenBy(x=>x.Relative).ToList();
  foreach(var group in plan.Items.Where(x=>x.Replace).GroupBy(x=>x.Destination,StringComparer.OrdinalIgnoreCase)){
   var replacements=group.ToArray();
   var roots=plan.Roots.Where(r=>Same(r.Destination,group.Key)).Select(r=>r.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
   foreach(var existing in Directory.EnumerateFiles(group.Key).Where(Files.IsArchive).Select(Files.Id).Distinct(StringComparer.OrdinalIgnoreCase)){
    if(roots.Contains(existing))continue;var closure=AuditCache.Closure(existing,index);
    foreach(var item in replacements){var id=Files.IsArchive(item.Relative)?Files.Id(item.Relative):item.Relative.Split(Path.DirectorySeparatorChar)[0];if(closure.Contains(id)||!index.ContainsKey(existing))item.SharedWith+=(item.SharedWith==""?"":", ")+existing;}
   }
  }
  plan.Notes=plan.Notes.Distinct().ToList();return plan;
 }
 static SqliteConnection OpenManifest(){Directory.CreateDirectory(Files.DataDir);var db=new SqliteConnection("Data Source="+Path.Combine(Files.DataDir,"RomSelect.db"));db.Open();using var cmd=db.CreateCommand();cmd.CommandText="CREATE TABLE IF NOT EXISTS manifest (id INTEGER PRIMARY KEY, payload TEXT NOT NULL)";cmd.ExecuteNonQuery();return db;}
 static void Record(ManifestFile f){using var db=OpenManifest();using var cmd=db.CreateCommand();cmd.CommandText="INSERT INTO manifest(payload) VALUES($p)";cmd.Parameters.AddWithValue("$p",JsonSerializer.Serialize(f,Files.JsonOptions));cmd.ExecuteNonQuery();}
 public static List<ManifestFile> LoadManifest(){using var db=OpenManifest();using var cmd=db.CreateCommand();cmd.CommandText="SELECT payload FROM manifest ORDER BY id";using var r=cmd.ExecuteReader();var result=new List<ManifestFile>();while(r.Read()){var f=JsonSerializer.Deserialize<ManifestFile>(r.GetString(0),Files.JsonOptions);if(f!=null)result.Add(f);}return result;}
 static async Task<string> Hash(string path,CancellationToken ct){await using var f=File.OpenRead(path);return Convert.ToHexString(await SHA256.HashDataAsync(f,ct));}
 public static bool NoReparse(string path){var p=Path.GetFullPath(path);while(p!=null){if((File.Exists(p)||Directory.Exists(p))&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)return false;p=Path.GetDirectoryName(p);}return true;}
 public static async Task<CopyReport> CopyAsync(ExportPlan plan,IProgress<(int done,int total,string message)> progress,CancellationToken ct){
  Directory.CreateDirectory(Files.LogDir);string log=Path.Combine(Files.LogDir,"export-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".log");int copies=0,existing=0,replaced=0,errors=0,miss=0,i=0;bool cancelled=false;
  await using var writer=new StreamWriter(log);
  try{foreach(var item in plan.Items){
   ct.ThrowIfCancellationRequested();string msg;var target=Path.Combine(item.Destination,item.Relative);
   try{
    if(!Files.SafeRelative(item.Destination,item.Relative)||!NoReparse(target)||Inside(plan.Source,item.Destination))throw new IOException("Destination non sûre.");
    if(item.SourcePath==""){
     if(File.Exists(target)){existing++;Record(new(item.Destination,item.Relative,item.Type,item.Owners,"",false));msg="Déjà en destination";}
     else {miss++;msg=item.State;}
    }else if(File.Exists(target)){
     bool equal=new FileInfo(target).Length==new FileInfo(item.SourcePath).Length&&await Hash(target,ct)==await Hash(item.SourcePath,ct);
     Record(new(item.Destination,item.Relative,item.Type,item.Owners,"",false));
     if(equal){existing++;msg="Identique";}
     else if(item.Replace){
      var tmp=target+".romselect-"+Guid.NewGuid().ToString("N")+".partial";
      var backup=target+".romselect-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff")+"-"+Guid.NewGuid().ToString("N")+".bak";
      try{
       await using(var a=new FileStream(item.SourcePath,FileMode.Open,FileAccess.Read,FileShare.Read,131072,true))
       await using(var b=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true)){await a.CopyToAsync(b,131072,ct);await b.FlushAsync(ct);}
       var hash=await Hash(tmp,ct);if(hash!=await Hash(item.SourcePath,ct))throw new IOException("Copie de remplacement non conforme.");
       ct.ThrowIfCancellationRequested();if(!NoReparse(target))throw new IOException("Destination devenue non sûre.");
       File.Replace(tmp,target,backup,true);replaced++;
       // Une archive préexistante remplacée n'est jamais rendue supprimable par erreur.
       Record(new(item.Destination,item.Relative,item.Type,item.Owners,hash,false,true));
       msg="Remplacé ; sauvegarde : "+backup;
      }finally{if(File.Exists(tmp))try{File.Delete(tmp);}catch{}}
     }else{errors++;msg="CONFLIT (non écrasé)";}
    }else{
     Directory.CreateDirectory(Path.GetDirectoryName(target)!);var tmp=target+".romselect-"+Guid.NewGuid().ToString("N")+".partial";
     try{
      await using(var a=new FileStream(item.SourcePath,FileMode.Open,FileAccess.Read,FileShare.Read,131072,true))
      await using(var b=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072,true)){await a.CopyToAsync(b,131072,ct);await b.FlushAsync(ct);}
      var hash=await Hash(tmp,ct);ct.ThrowIfCancellationRequested();File.Move(tmp,target);copies++;Record(new(item.Destination,item.Relative,item.Type,item.Owners,hash,true));msg="Copié";
     }finally{if(File.Exists(tmp))try{File.Delete(tmp);}catch{}}
    }
   }catch(OperationCanceledException){throw;}catch(Exception ex){errors++;msg="ERREUR : "+ex.Message;}
   msg+=" : "+target+" ["+string.Join(", ",item.Owners)+"]";await writer.WriteLineAsync(msg);progress.Report((++i,plan.Items.Count,msg));
  }}catch(OperationCanceledException){cancelled=true;await writer.WriteLineAsync("Annulation ; fichiers déjà copiés conservés.");}
  string summary=$"{(cancelled?"Annulé. ":"Terminé. ")}Copiés : {copies} | Remplacés : {replaced} | Identiques / déjà présents : {existing} | Manquants / à vérifier : {miss} | Erreurs / conflits : {errors}";
  await writer.WriteLineAsync(summary);foreach(var note in plan.Notes)await writer.WriteLineAsync(note);await writer.FlushAsync();return new(summary,log,!cancelled&&errors==0&&miss==0);
 }
 public static async Task<List<ManifestFile>> CleanupCandidates(List<AuditResult> results,string source,Dictionary<string,Meta> index,CancellationToken ct){
  var records=LoadManifest();var candidates=new List<ManifestFile>();
  foreach(var group in results.Where(x=>x.Status=="Invalide").GroupBy(x=>x.Destination,StringComparer.OrdinalIgnoreCase)){
   var dest=group.Key;if(source==""||!Directory.Exists(dest)||Inside(source,dest)||!NoReparse(dest)||Inside(dest,source))continue;
   var bad=group.Select(x=>x.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
   var present=Directory.EnumerateFiles(dest).Where(Files.IsArchive).Select(Files.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
   var groups=records.Where(x=>Same(x.Destination,dest)).GroupBy(x=>x.Relative,StringComparer.OrdinalIgnoreCase).ToList();
   // A dependency-only archive created for failing sets is not an independent retained game.
   var removableAux=groups.Where(g=>g.LastOrDefault(x=>x.Created)!=null&&!g.Any(x=>x.Type=="Sélection")&&g.SelectMany(x=>x.Owners).All(bad.Contains)).Select(g=>Files.Id(g.Key)).ToHashSet(StringComparer.OrdinalIgnoreCase);
   var retained=new HashSet<string>(StringComparer.OrdinalIgnoreCase);bool unknown=false;
   foreach(var id in present.Where(x=>!bad.Contains(x)&&!removableAux.Contains(x))){var q=new Stack<string>();q.Push(id);while(q.TryPop(out var x)){if(!retained.Add(x))continue;if(index.TryGetValue(x,out var m)){foreach(var d in m.Deps)q.Push(d);}else unknown=true;}}
   foreach(var g in records.Where(x=>Same(x.Destination,dest)).GroupBy(x=>x.Relative,StringComparer.OrdinalIgnoreCase)){
    ct.ThrowIfCancellationRequested();var f=g.Skip(g.ToList().FindLastIndex(x=>x.Deleted)+1).LastOrDefault(x=>x.Created);if(f==null||!g.SelectMany(x=>x.Owners).All(bad.Contains))continue;
    if(!Files.SafeRelative(dest,f.Relative))continue;string path=Path.Combine(dest,f.Relative);if(!File.Exists(path)||!NoReparse(path)||Inside(source,path))continue;
    var id=Files.IsArchive(path)?Files.Id(path):f.Relative.Split(Path.DirectorySeparatorChar)[0];if(retained.Contains(id)||unknown)continue;
    if(await Hash(path,ct)==f.Sha256)candidates.Add(f);
   }
  }return candidates;
 }
 public static async Task<int> DeleteApproved(List<ManifestFile> candidates,string source,string log,CancellationToken ct){
  int deleted=0;await using var sw=new StreamWriter(log,true);
  foreach(var f in candidates){ct.ThrowIfCancellationRequested();var path=Path.Combine(f.Destination,f.Relative);
   try{if(source==""||Inside(source,f.Destination)||Inside(source,path)||Inside(f.Destination,source)||!Files.SafeRelative(f.Destination,f.Relative)||!NoReparse(path)||!File.Exists(path)||await Hash(path,ct)!=f.Sha256){await sw.WriteLineAsync("Conservé (sécurité) : "+path);continue;}
    File.Delete(path);Record(f with {Created=false,Deleted=true});deleted++;await sw.WriteLineAsync("Supprimé sur confirmation : "+path);
   }catch(Exception ex) when(ex is not OperationCanceledException){await sw.WriteLineAsync("Non supprimé : "+path+" : "+ex.Message);}
  }return deleted;
 }
}
