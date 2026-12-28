using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System;
using System.ComponentModel;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Data.Sqlite;

namespace RomSelect;

public sealed class Meta {
 public string Id {get;set;}=""; public string Title {get;set;}=""; public string Year {get;set;}=""; public string Manufacturer {get;set;}="";
 public string Kind {get;set;}="Machine / jeu"; public string Parent {get;set;}=""; public string RomOf {get;set;}="";
 public string Status {get;set;}=""; public string Emulation {get;set;}=""; public string Notes {get;set;}=""; public string Version {get;set;}="";
 public string Platform {get;set;}="MAME / autre"; public string[] Disks {get;set;}=[]; public string[] Deps {get;set;}=[]; public bool HasMedia {get;set;}
 public string FrenchStatus => Status switch {"good"=>"Bonne","imperfect"=>"Imparfaite","preliminary"=>"Préliminaire",_=>"Inconnue"};
}
public sealed class CatalogData { public string Version {get;set;}="0.289"; public List<Meta> Machines {get;set;}=[]; }
public sealed class InventoryEntry { public string File {get;set;}=""; public bool Selected {get;set;} public bool ForceReplace {get;set;} public string Presence {get;set;}="Historique"; public long Bytes {get;set;} }
public sealed class AuditResume { public string Source{get;set;}=""; public string Exe{get;set;}=""; public string Version{get;set;}=""; public string Reference{get;set;}=""; public List<string> Ids{get;set;}=[]; public int Done{get;set;} public string Mode{get;set;}="all"; public string Date{get;set;}="";
 public bool Matches(string source,string exe,string version,string reference)=>Source!=""&&Exe!=""&&Exporter.Same(Source,source)&&Exporter.Same(Exe,exe)&&Version==version&&Reference==reference;
 public HashSet<string> CompletedIds()=>Ids.Take(Math.Clamp(Done,0,Ids.Count)).ToHashSet(StringComparer.OrdinalIgnoreCase);
 public void MarkInterrupted(int done)=>Done=Math.Clamp(Math.Max(Done,done),0,Ids.Count);
}
public sealed class State {
 public bool AutoCheckUpdates {get;set;}=true;
 public AuditResume? PendingSourceAudit{get;set;}
 public string Source {get;set;}=""; public string Destination {get;set;}=""; public string MameFolder {get;set;}=""; public string NeoDestination {get;set;}=""; public bool WizardDone {get;set;} public string AuditMode {get;set;}="all"; public Dictionary<string,AuditTiming> AuditTimings {get;set;}=new(StringComparer.OrdinalIgnoreCase);
 public List<InventoryEntry> Inventory {get;set;}=[]; public bool Initialized {get;set;} public string LastScan {get;set;}=""; public bool Dark {get;set;}
}
public static class Files {
 public static JsonSerializerOptions JsonOptions = new(){PropertyNameCaseInsensitive=true,PropertyNamingPolicy=JsonNamingPolicy.CamelCase};
 public static string DataDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RomSelect");
 public static string CatalogPath=>Path.Combine(DataDir,"catalog.json.gz");
 public static string LogDir=>Path.Combine(DataDir,"Logs");
 public static string Id(string s)=>Path.GetFileNameWithoutExtension(s).ToLowerInvariant();
 public static bool ValidId(string id)=>System.Text.RegularExpressions.Regex.IsMatch(id,@"^[a-zA-Z0-9_]+$");
 public static bool SafeRelative(string root,string relative){if(Path.IsPathRooted(relative))return false;var r=Path.GetFullPath(root);if(!Path.EndsInDirectorySeparator(r))r+=Path.DirectorySeparatorChar;return Path.GetFullPath(Path.Combine(root,relative)).StartsWith(r,StringComparison.OrdinalIgnoreCase);}
 public static bool IsArchive(string s)=>Path.GetExtension(s).Equals(".zip",StringComparison.OrdinalIgnoreCase)||Path.GetExtension(s).Equals(".7z",StringComparison.OrdinalIgnoreCase);
 public static string ValidName(string s) { var name=Path.GetFileName(s.Trim().Trim('"')); return IsArchive(name)&&name.IndexOfAny(Path.GetInvalidFileNameChars())<0?name:""; }
 public static T ReadResource<T>(string name) {
  using var res=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)??throw new IOException("Ressource introuvable : "+name);
  using var gz=new GZipStream(res,CompressionMode.Decompress); return JsonSerializer.Deserialize<T>(gz,JsonOptions)!;
 }
 public static CatalogData LoadCatalog(){
  if(File.Exists(CatalogPath)){try{using var f=File.OpenRead(CatalogPath);using var g=new GZipStream(f,CompressionMode.Decompress); return JsonSerializer.Deserialize<CatalogData>(g,JsonOptions)!;}catch(Exception){}}
  return ReadResource<CatalogData>("RomSelect.catalog.json.gz");
 }
 public static void SaveCatalog(CatalogData c) {
  Directory.CreateDirectory(DataDir); var tmp=CatalogPath+".tmp"; using(var f=File.Create(tmp))using(var g=new GZipStream(f,CompressionLevel.Optimal))JsonSerializer.Serialize(g,c,JsonOptions);
  File.Move(tmp,CatalogPath,true);
 }
 public static Dictionary<string,Meta> Index(CatalogData c){
 var ix=c.Machines.ToDictionary(m=>m.Id,StringComparer.OrdinalIgnoreCase);
 foreach(var m in c.Machines){
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var q=new Stack<string>();q.Push(m.Id);
  while(q.TryPop(out var id)){if(!seen.Add(id))continue;if(id=="neogeo"){m.Platform="Neo Geo";break;}if(ix.TryGetValue(id,out var n)){foreach(var p in new[]{n.Parent,n.RomOf}.Concat(n.Deps))if(p!="")q.Push(p);}}
 }
 return ix;
 }
 public static State LoadState(){
  Directory.CreateDirectory(DataDir);
  using var db=new SqliteConnection("Data Source="+Path.Combine(DataDir,"RomSelect.db"));db.Open();
  using var cmd=db.CreateCommand();cmd.CommandText="CREATE TABLE IF NOT EXISTS state (id INTEGER PRIMARY KEY CHECK (id=1), payload TEXT NOT NULL)";cmd.ExecuteNonQuery();
  cmd.CommandText="SELECT payload FROM state WHERE id=1";var val=cmd.ExecuteScalar() as string;
  if(val!=null)return JsonSerializer.Deserialize<State>(val,JsonOptions)??new();
  return new State();
 }
 public static void SaveState(State s){
  Directory.CreateDirectory(DataDir);using var db=new SqliteConnection("Data Source="+Path.Combine(DataDir,"RomSelect.db"));db.Open();
  using var cmd=db.CreateCommand();cmd.CommandText="CREATE TABLE IF NOT EXISTS state (id INTEGER PRIMARY KEY CHECK (id=1), payload TEXT NOT NULL)";cmd.ExecuteNonQuery();
  cmd.CommandText="INSERT INTO state(id,payload) VALUES(1,$p) ON CONFLICT(id) DO UPDATE SET payload=$p";cmd.Parameters.AddWithValue("$p",JsonSerializer.Serialize(s,JsonOptions));cmd.ExecuteNonQuery();
 }
 public static List<InventoryEntry> Scan(string path,IEnumerable<InventoryEntry> previous){
  var actual=Directory.EnumerateFiles(path, "*",SearchOption.TopDirectoryOnly).Where(IsArchive).Select(x=>new FileInfo(x)).ToList();
  var idx=previous.GroupBy(x=>x.File,StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.First(),StringComparer.OrdinalIgnoreCase);
  var list=new List<InventoryEntry>();
  foreach(var f in actual.OrderBy(x=>x.Name,StringComparer.OrdinalIgnoreCase)){
   idx.TryGetValue(f.Name,out var old); list.Add(new InventoryEntry{File=f.Name,Bytes=f.Length,Presence="Présent",Selected=old?.Selected??false,ForceReplace=old?.ForceReplace??false});idx.Remove(f.Name);
  }
  foreach(var old in idx.Values){list.Add(new InventoryEntry{File=old.File,Bytes=old.Bytes,Presence="Absent",Selected=old.Selected,ForceReplace=old.ForceReplace});}
  return list;
 }
 public static List<InventoryEntry> Import(string path){
  var result=new List<InventoryEntry>();
  if(Path.GetExtension(path).Equals(".xlsx",StringComparison.OrdinalIgnoreCase)){
   using var z=ZipFile.OpenRead(path);
   XNamespace x="http://schemas.openxmlformats.org/spreadsheetml/2006/main";
   var ss=z.GetEntry("xl/sharedStrings.xml"); var strings=ss is null?new List<string>():LoadX(ss).Descendants(x+"si").Select(a=>string.Concat(a.Descendants(x+"t").Select(b=>b.Value))).ToList();
   var sheet=z.GetEntry("xl/worksheets/sheet1.xml")??throw new IOException("Première feuille Excel introuvable");
   int header=-1;string romCol=""; 
   foreach(var row in LoadX(sheet).Descendants(x+"row")){
    var map=new Dictionary<string,string>();
    foreach(var cell in row.Elements(x+"c")){
     string col=new string(((string?)cell.Attribute("r")??"").TakeWhile(char.IsLetter).ToArray());
     var v=cell.Element(x+"v")?.Value??string.Concat(cell.Descendants(x+"t").Select(t=>t.Value)); if((string?)cell.Attribute("t")=="s"&&int.TryParse(v,out int k)&&k>=0&&k<strings.Count)v=strings[k];map[col]=v;
    }
    if(header<0){var found=map.FirstOrDefault(p=>p.Value.Trim().Equals("Fichier ROM",StringComparison.OrdinalIgnoreCase));if(!string.IsNullOrEmpty(found.Key)){header=1;romCol=found.Key;}continue;}
    if(!map.TryGetValue(romCol,out var f))continue;
    var name=ValidName(f); if(name=="")continue;
    map.TryGetValue("A",out var mark); result.Add(new(){File=name,Selected=new[]{"X","1","TRUE","OUI","OK"}.Contains((mark??"").Trim(),StringComparer.OrdinalIgnoreCase),Presence="Importé"});
   }
   if(header<0)throw new IOException("Colonne Fichier ROM introuvable dans le classeur.");
  }else{
   foreach(var line in File.ReadLines(path)){var name=ValidName(line);if(name!="")result.Add(new(){File=name,Presence="Importé"});}
  }
  return result.GroupBy(a=>a.File,StringComparer.OrdinalIgnoreCase).Select(g=>g.First()).ToList();
 }
 static XDocument LoadX(ZipArchiveEntry e){using var s=e.Open();return XDocument.Load(s);}
 public static CatalogData ParseMameXml(Stream stream,CatalogData previous){
  var dict=new Dictionary<string,Meta>(StringComparer.OrdinalIgnoreCase);
  var refs=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase); string version="XML importé";
  using var reader=XmlReader.Create(stream,new XmlReaderSettings{DtdProcessing=DtdProcessing.Ignore,IgnoreWhitespace=true,XmlResolver=null});
  while(!reader.EOF){
   if(reader.NodeType==XmlNodeType.Element && reader.Name=="mame"){version=(reader.GetAttribute("build")??"XML importé").Split(' ')[0];reader.Read();}
   else if(reader.NodeType==XmlNodeType.Element && reader.Name=="machine"){
    var e=(XElement)XNode.ReadFrom(reader);string n=(string?)e.Attribute("name")??"";if(!ValidId(n))continue;
    string Attr(XElement? node,string key)=>(string?)node?.Attribute(key)??"";
    var d=e.Element("driver");string parent=Attr(e,"cloneof"),romof=Attr(e,"romof"); if(!ValidId(parent))parent="";if(!ValidId(romof))romof="";
    var disks=e.Elements("disk").Where(a=>Attr(a,"status")!="nodump"&&Attr(a,"optional")!="yes").Select(a=>Attr(a,"name")+"|"+Attr(a,"merge")).ToArray();
    var has=e.Elements("rom").Any(a=>Attr(a,"status")!="nodump"&&Attr(a,"optional")!="yes")||disks.Length>0;
    var type=Attr(e,"isbios")=="yes"?"BIOS":Attr(e,"isdevice")=="yes"?"Périphérique":parent!=""?"Clone":"Machine / jeu";
    string notes=string.Join("; ",e.Elements("feature").Where(a=>Attr(a,"status")!=""||Attr(a,"overall")!="").Select(a=>Attr(a,"type")+": "+(Attr(a,"status")!=""?Attr(a,"status"):Attr(a,"overall"))));
    dict[n]=new(){Id=n,Title=e.Element("description")?.Value??n,Year=e.Element("year")?.Value??"",Manufacturer=e.Element("manufacturer")?.Value??"",Kind=type,Parent=parent,RomOf=romof,Status=Attr(d,"status"),Emulation=Attr(d,"emulation"),Notes=notes,Disks=disks,HasMedia=has,Version=version};
    refs[n]=e.Elements("device_ref").Select(a=>Attr(a,"name")).Where(ValidId).ToArray();
   }else reader.Read();
  }
  if(dict.Count<1)throw new IOException("XML MAME invalide : aucune machine.");
  foreach(var m in dict.Values){
   var deps=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase){m.Id};var stack=new Stack<string>(refs[m.Id]);
   foreach(var p in new[]{m.Parent,m.RomOf})if(p!=""&&p!=m.Id)deps.Add(p);
   while(stack.Count>0){var id=stack.Pop();if(!seen.Add(id)||!dict.TryGetValue(id,out var dep))continue;if(dep.HasMedia)deps.Add(id);foreach(var t in refs[id])stack.Push(t);}
   m.Deps=deps.OrderBy(a=>a).ToArray();
  }
  foreach(var old in previous.Machines)if(!dict.ContainsKey(old.Id))dict[old.Id]=old; // provenance remains unchanged
  return new(){Version=version,Machines=dict.Values.ToList()};
 }
 public static string Size(long n)=>n>=1073741824?$"{n/1073741824.0:N2} Go":n>=1048576?$"{n/1048576.0:N1} Mo":n>=1024?$"{n/1024.0:N0} Ko":$"{n} o";
}

public sealed class RomRow : INotifyPropertyChanged {
 public InventoryEntry Entry{get;} public Meta? Meta{get;} public RomRow(InventoryEntry entry,Meta? meta,GameGenre? genre=null){Entry=entry;Meta=meta;Classification=genre??GameGenre.Unknown;}
 public GameGenre Classification{get;} public string Genre=>Classification.Genre; public string Subgenre=>Classification.Subgenre; public bool IsArcade=>Classification.Arcade;
 public string Platform=>Meta?.Platform??"Inconnu"; public string File=>Entry.File;public string Title=>Meta?.Title??"Non identifié";public string Year=>Meta?.Year??"";public string Manufacturer=>Meta?.Manufacturer??"";public string Kind=>Meta?.Kind??"Non identifié";public string Parent=>Meta?.Parent??"";public string Status=>Meta?.FrenchStatus??"Inconnue";public string Version=>Meta?.Version??"";public string Presence=>Entry.Presence;public string Size=>Entry.Bytes>0?Files.Size(Entry.Bytes):"";
 public string ExportState{get;private set;}="Non configuré"; public string AuditSource{get;private set;}="Non vérifiée"; public string AuditDestination{get;private set;}="Non vérifiée"; public bool AlreadyExported=>ExportState=="Déjà présent"||ExportState=="Remplacement forcé"||ExportState=="Autre format présent";
 public void SetState(string export,string sourceAudit,string destAudit){ExportState=export;AuditSource=sourceAudit;AuditDestination=destAudit;foreach(var name in new[]{nameof(ExportState),nameof(AlreadyExported),nameof(AuditSource),nameof(AuditDestination)})PropertyChanged?.Invoke(this,new(name));}
 public bool Selected{get=>Entry.Selected;set{if(Entry.Selected==value)return;Entry.Selected=value;PropertyChanged?.Invoke(this,new(nameof(Selected)));}}
 public event PropertyChangedEventHandler? PropertyChanged;
}

