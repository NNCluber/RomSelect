using System.IO;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Data.Sqlite;
using System.Text.Json;
namespace RomSelect;
public sealed record AuditEntry(string Id,string Path,string Fingerprint,string Version,string Status,string Raw);
public static class AuditCache {
 static SqliteConnection Open(){Directory.CreateDirectory(Files.DataDir);var db=new SqliteConnection("Data Source="+System.IO.Path.Combine(Files.DataDir,"RomSelect.db"));db.Open();using var cmd=db.CreateCommand();cmd.CommandText="CREATE TABLE IF NOT EXISTS audits (id TEXT NOT NULL, path TEXT NOT NULL, payload TEXT NOT NULL, PRIMARY KEY(id,path))";cmd.ExecuteNonQuery();return db;}
 public static string Key(string id,string path)=>id.ToLowerInvariant()+"|"+(path==""?"":Path.TrimEndingDirectorySeparator(Path.GetFullPath(path)).ToUpperInvariant());
 public static Dictionary<string,AuditEntry> Load(){using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="SELECT payload FROM audits";using var r=cmd.ExecuteReader();var d=new Dictionary<string,AuditEntry>(StringComparer.OrdinalIgnoreCase);while(r.Read()){try{var a=JsonSerializer.Deserialize<AuditEntry>(r.GetString(0),Files.JsonOptions);if(a!=null)d[Key(a.Id,a.Path)]=a;}catch(JsonException){}}return d;}
 public static void Save(AuditEntry a){using var db=Open();using var cmd=db.CreateCommand();cmd.CommandText="INSERT INTO audits(id,path,payload) VALUES($i,$p,$v) ON CONFLICT(id,path) DO UPDATE SET payload=$v";cmd.Parameters.AddWithValue("$i",a.Id.ToLowerInvariant());cmd.Parameters.AddWithValue("$p",Path.TrimEndingDirectorySeparator(Path.GetFullPath(a.Path)).ToUpperInvariant());cmd.Parameters.AddWithValue("$v",JsonSerializer.Serialize(a,Files.JsonOptions));cmd.ExecuteNonQuery();}
 public static HashSet<string> Closure(string id,Dictionary<string,Meta> index){var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var q=new Stack<string>();q.Push(id);while(q.TryPop(out var x)){if(!Files.ValidId(x)||!seen.Add(x))continue;if(index.TryGetValue(x,out var m))foreach(var dep in m.Deps)q.Push(dep);}return seen;}
 public static string FileStamp(string path){try{var f=new FileInfo(path);return f.Exists?$"{f.Length}:{f.LastWriteTimeUtc.Ticks}:{f.CreationTimeUtc.Ticks}":"absent";}catch{return "inaccessible";}}
 public sealed class Snapshot {
  readonly string path;readonly Dictionary<string,string> stamps=new(StringComparer.OrdinalIgnoreCase);public bool Available{get;}
  public Snapshot(string p){path=p;try{if(p==""||!Directory.Exists(p))return;foreach(var f in Directory.EnumerateFiles(p).Where(Files.IsArchive)){stamps[Path.GetFileName(f)]=FileStamp(f);}Available=true;}catch{}}
  public bool Has(string id)=>Available&&(stamps.ContainsKey(id+".7z")||stamps.ContainsKey(id+".zip"));
  public bool HasExact(string name)=>Available&&stamps.ContainsKey(name);
  public string Fingerprint(string id,Dictionary<string,Meta> index,string exe,string version,string reference){
   if(!Available||exe==""||!File.Exists(exe))return "";
   var b=new StringBuilder(Key(id,path)).Append('|').Append(exe.ToUpperInvariant()).Append('|').Append(FileStamp(exe)).Append('|').Append(version).Append('|').Append(reference);
   foreach(var dep in Closure(id,index).OrderBy(x=>x,StringComparer.OrdinalIgnoreCase)){
    b.Append('|').Append(dep);
    foreach(var ext in new[]{".zip",".7z"})b.Append('|').Append(stamps.GetValueOrDefault(dep+ext,"absent"));
    if(index.TryGetValue(dep,out var m)){
     b.Append('|').Append(m.Version).Append('|').Append(string.Join(",",m.Deps));
     foreach(var disk in m.Disks){foreach(var name in disk.Split('|').Where(n=>n!=""&&n==Path.GetFileName(n)&&n.IndexOfAny(Path.GetInvalidFileNameChars())<0))b.Append('|').Append(name).Append(':').Append(FileStamp(Path.Combine(path,dep,name+".chd")));}
    }
   }
   return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(b.ToString())));
  }
 }
}
