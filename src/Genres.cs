using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
namespace RomSelect;
public sealed record GameGenre(string Genre,string Subgenre,bool Arcade) {
 public static readonly GameGenre Unknown=new("Non classé","Non classé",false);
}
public sealed class GenreCatalog {
 public string Version{get;}
 public string Source{get;}
 public IReadOnlyDictionary<string,GameGenre> Entries{get;}
 public GenreCatalog(string version,string source,Dictionary<string,GameGenre> entries){Version=version;Source=source;Entries=entries;}
 public static string CachePath=>Path.Combine(Files.DataDir,"genres.tsv.gz");
 public const string OfficialPage="https://www.progettosnaps.net/catver/";
 const string BaseUrl="https://raw.githubusercontent.com/AntoPISA/MAME_SupportFiles/main/";
 static readonly Regex ValidId=new(@"^[a-zA-Z0-9_]+$",RegexOptions.CultureInvariant);
 static readonly Regex VersionPattern=new(@"\b0\.\d{2,3}\b",RegexOptions.CultureInvariant);
 public static GenreCatalog Load(){
  try{if(File.Exists(CachePath)){using var f=File.OpenRead(CachePath);return Read(f);}}catch{}
  using var stream=typeof(GenreCatalog).Assembly.GetManifestResourceStream("RomSelect.genres.tsv.gz");
  return stream==null?new("—","",new(StringComparer.OrdinalIgnoreCase)):Read(stream);
 }
 public static GenreCatalog Read(Stream stream){
  using var g=new GZipStream(stream,CompressionMode.Decompress);using var r=new StreamReader(g,Encoding.UTF8);
  var header=r.ReadLine()?.Split('\t');if(header==null||header.Length!=3||header[0]!="ROMSELECT-GENRES-1")throw new IOException("Référentiel de genres invalide.");
  var entries=new Dictionary<string,GameGenre>(StringComparer.OrdinalIgnoreCase);
  string? line;while((line=r.ReadLine())!=null){var c=line.Split('\t');if(c.Length!=4||!ValidId.IsMatch(c[0])||c[1].Length==0||c[2].Length==0||(c[3]!="0"&&c[3]!="1"))throw new IOException("Référentiel de genres invalide.");entries[c[0]]=new(c[1],c[2],c[3]=="1");if(entries.Count>200000)throw new IOException("Référentiel de genres trop volumineux.");}
  if(entries.Count==0)throw new IOException("Aucune catégorie trouvée.");return new(header[1],header[2],entries);
 }
 public void Write(Stream stream){
  using var g=new GZipStream(stream,CompressionLevel.Optimal,true);using var w=new StreamWriter(g,new UTF8Encoding(false));
  w.WriteLine("ROMSELECT-GENRES-1\t"+Version+"\t"+Source);
  foreach(var item in Entries.OrderBy(x=>x.Key,StringComparer.Ordinal)){var a=item.Value;w.WriteLine(item.Key+"\t"+a.Genre+"\t"+a.Subgenre+"\t"+(a.Arcade?"1":"0"));}
 }
 public void Save(){Directory.CreateDirectory(Files.DataDir);var temp=CachePath+"."+Guid.NewGuid().ToString("N")+".tmp";try{using(var f=File.Create(temp))Write(f);File.Move(temp,CachePath,true);}finally{if(File.Exists(temp))File.Delete(temp);}}
 public static GenreCatalog Parse(string catver,string? nonMechanical,string source){
  string section="", version="—";var list=new Dictionary<string,GameGenre>(StringComparer.OrdinalIgnoreCase);HashSet<string>? arcade=null;
  if(nonMechanical!=null){arcade=new(StringComparer.OrdinalIgnoreCase);bool root=false;foreach(var raw in nonMechanical.Split('\n')){var t=raw.Trim();if(t.StartsWith('[')){root=t.Equals("[ROOT_FOLDER]",StringComparison.OrdinalIgnoreCase);continue;}if(root&&ValidId.IsMatch(t))arcade.Add(t);}if(arcade.Count==0)throw new IOException("Liste Arcade invalide.");}
  foreach(var raw in catver.Split('\n')){
   var t=raw.Trim().TrimStart('\uFEFF');if(t.StartsWith(';')){if(version=="—"){var v=VersionPattern.Match(t);if(v.Success)version=v.Value;}continue;}
   if(t.StartsWith('[')){section=t;continue;}
   if(!section.Equals("[Category]",StringComparison.OrdinalIgnoreCase))continue;
   int i=t.IndexOf('=');if(i<1)continue;var id=t[..i].Trim();var type=t[(i+1)..].Trim();if(!ValidId.IsMatch(id)||type.Length==0)continue;
   var genre=Normalize(id,type);if(arcade!=null&&genre.Arcade&&!arcade.Contains(id))genre=genre with {Arcade=false};list[id]=genre;
   if(list.Count>200000)throw new IOException("Référentiel de genres trop volumineux.");
  }
  if(list.Count==0)throw new IOException("Aucune catégorie trouvée. Sélectionnez un fichier catver.ini contenant [Category].");
  return new(version,source,list);
 }
 public static GenreCatalog Import(string file){
  if(new FileInfo(file).Length>20_000_000)throw new IOException("Référentiel de genres trop volumineux.");
  return Parse(File.ReadAllText(file),null,"Import local");
 }
 static async Task<string> Fetch(HttpClient c,string url,CancellationToken ct){
  using var response=await c.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,ct);response.EnsureSuccessStatusCode();
  if(response.Content.Headers.ContentLength>20_000_000)throw new IOException("Référentiel de genres trop volumineux.");
  await using var s=await response.Content.ReadAsStreamAsync(ct);using var ms=new MemoryStream();var b=new byte[32768];int n;
  while((n=await s.ReadAsync(b.AsMemory(),ct))>0){if(ms.Length+n>20_000_000)throw new IOException("Référentiel de genres trop volumineux.");ms.Write(b,0,n);}
  return Encoding.UTF8.GetString(ms.ToArray());
 }
 public static async Task<GenreCatalog> Download(CancellationToken ct){
  using var c=new HttpClient{Timeout=TimeSpan.FromSeconds(90)};c.DefaultRequestHeaders.UserAgent.ParseAdd("RomSelect/1.11");
  var a=Fetch(c,BaseUrl+"catver.ini/catver.ini",ct);var b=Fetch(c,BaseUrl+"category.ini/Non%20Mechanical%20Arcade.ini",ct);await Task.WhenAll(a,b);return Parse(await a,await b,"progetto-SNAPS");
 }
 public GameGenre Resolve(string id,Meta? meta,IReadOnlyDictionary<string,Meta> index){
  if(meta?.Kind=="BIOS")return new("Système","BIOS",false);
  if(meta?.Kind=="Périphérique")return new("Système","Périphérique",false);
  if(Entries.TryGetValue(id,out var g))return g;
  var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase){id};
  // Only inherit clone parents, never ROM dependencies / BIOS.
  for(var p=meta?.Parent;!string.IsNullOrEmpty(p)&&seen.Add(p);p=index.GetValueOrDefault(p)?.Parent)
   if(Entries.TryGetValue(p,out var parent))return parent;
  return GameGenre.Unknown;
 }
 static GameGenre Normalize(string id,string category){
  var raw=category.Replace(" * Mature *","",StringComparison.OrdinalIgnoreCase).Trim();
  if(raw.StartsWith("TTL * "))raw=raw[6..];var split=raw.Split(" / ",2);var main=split[0];var sub=split.Length==2?split[1]:"";
  GameGenre A(string a,string b)=>new(a,b,true);GameGenre N(string a,string b)=>new(a,b,false);
  if(id.StartsWith("gauntlet",StringComparison.Ordinal)||id.StartsWith("gaunt2",StringComparison.Ordinal)||id.StartsWith("gauntleg",StringComparison.Ordinal)||id.StartsWith("gauntdl",StringComparison.Ordinal)||id.StartsWith("cadash",StringComparison.Ordinal)||id.StartsWith("todruaga",StringComparison.Ordinal))return A("Aventure","Action-aventure");
  if(id.StartsWith("wjammers",StringComparison.Ordinal))return A("Sport","Disque volant");
  return main switch{
   "Fighter"=>A("Combat",sub switch{"2.5D"=>"Beat 'em up","Versus" or "2D"=>"Duel 2D","3D"=>"Duel 3D","Versus Co-op"=>"Combat coopératif","Compilation"=>"Compilation",_=>"Autre"}),
   "Platform"=>sub switch{"Shooter Scrolling"=>A("Action","Run and gun"),"Fighter Scrolling"=>A("Action","Action de défilement"),"Shooter"=>A("Plateforme","Tir"),"Fighter"=>A("Plateforme","Combat"),"Maze"=>A("Plateforme","Labyrinthe"),_=>A("Plateforme",sub.Contains("Scrolling")?"Défilement":"Saut et course")},
   "Shooter"=>A("Tir",sub switch{"Flying Vertical"=>"Shoot 'em up vertical","Flying Horizontal"=>"Shoot 'em up horizontal","Flying Diagonal"=>"Shoot 'em up diagonal","Flying" or "Flying (chase view)" or "Flying 1st Person"=>"Tir aérien","1st Person"=>"Vue subjective","3rd Person"=>"Vue à la troisième personne","Gun" or "Light Gun" or "Rifle" or "Firelock"=>"Pistolet optique","Gallery" or "Target"=>"Tir sur cibles","Field" or "Walking"=>"Tir au sol","Underwater" or "Submarine"=>"Tir sous-marin","Versus"=>"Duel","Tank Driving"=>"Chars","Driving" or "Driving (chase view)" or "Driving 1st Person" or "Driving Diagonal" or "Driving Horizontal" or "Driving Vertical" or "Motorbike"=>"Tir véhicule","2.5D"=>"2,5D",_=>"Autre"}),
   "Driving"=>sub=="Kiddie Ride"?N("Autres machines","Manège"):A("Course",sub switch{"Motorbike" or "Motorbike (Motocross)" or "Race Bike" or "Race (chase view) Bike"=>"Moto","Race 1st Person" or "1st Person"=>"Vue subjective","Race (chase view)"=>"Vue à la troisième personne","Race Track"=>"Circuit","Demolition Derby"=>"Demolition derby","Boat"=>"Bateau","Plane" or "Landing"=>"Avion",_=>"Automobile"}),
   "Sports"=>A("Sport",sub switch{"Arm Wrestling"=>"Bras de fer","Baseball"=>"Baseball","Basketball"=>"Basketball","Bowling"=>"Bowling","Boxing"=>"Boxe","Darts"=>"Fléchettes","Fishing"=>"Pêche","Football"=>"Football américain","Golf" or "Mini-Golf"=>"Golf","Hockey"=>"Hockey","Horse Racing"=>"Course hippique","Ping Pong"=>"Tennis de table","Pool"=>"Billard","Rugby Football"=>"Rugby","Skateboarding"=>"Skateboard","Skiing"=>"Ski","Soccer"=>"Football","Swimming"=>"Natation","Tennis"=>"Tennis","Track & Field"=>"Athlétisme","Volleyball"=>"Volley-ball","Wrestling"=>"Catch",_=>"Autre"}),
   "Puzzle"=>A("Réflexion",sub switch{"Match"=>"Association","Drop"=>"Chute de blocs","Toss"=>"Lancer de pièces","Sliding"=>"Puzzle coulissant","Maze"=>"Labyrinthe","Cards"=>"Cartes",_=>"Puzzle"}),
   "Maze"=>A("Labyrinthe",sub switch{"Collect" or "Collect & Put"=>"Collecte","Shooter Large" or "Shooter Small"=>"Tir","Fighter"=>"Combat","Digging"=>"Creusement","Escape"=>"Évasion","Run Jump" or "Ladders"=>"Saut et course",_=>"Autre"}),
   "Tabletop"=>A("Jeu de table",sub switch{"Mahjong"=>"Mahjong","Cards"=>"Cartes","Go"=>"Go","Othello - Reversi"=>"Reversi","Shougi"=>"Shogi","Shanghai"=>"Shanghai",_=>"Autre"}),
   "Board Game"=>N("Jeu de table","Jeu de société"),"Card Games"=>N("Jeu de table","Cartes"),
   "Quiz"=>A("Quiz","Questions"),"Music Game"=>A("Musique",sub=="Dance"?"Danse":"Rythme"),
   "MultiGame" or "Multiplay"=>sub=="Gambling Board"?N("Jeux d’argent","Autre"):A("Multijeux",sub=="Mini-Games"?"Mini-jeux":"Compilation"),
   "Ball & Paddle"=>A("Adresse",sub=="Breakout"?"Casse-briques":sub=="Pong"?"Pong":"Autre"),
   "Climbing"=>A("Action","Escalade"),"Whac-A-Mole"=>A("Adresse","Tape-taupe"),
   "Arcade" when sub=="Pinball"=>N("Flipper","Flipper vidéo"),
   "Arcade"=>N("Autres machines","Attraction"),"Medal Game" or "Redemption Game"=>N("Jeux à récompenses","Autre"),
   "Slot Machine"=>N("Jeux d’argent","Machine à sous"),"Gambling" or "Casino"=>N("Jeux d’argent",sub=="Bingo"?"Bingo":sub=="Cards"?"Cartes":sub=="Roulette"?"Roulette":"Autre"),
   "Electromechanical"=>N(sub.Contains("Pinball",StringComparison.OrdinalIgnoreCase)?"Flipper":"Électromécanique","Mécanique"),
   "System"=>N("Système",sub=="BIOS"?"BIOS":sub=="Device"?"Périphérique":"Autre"),
   "Computer" or "Computer Graphic Workstation"=>N("Ordinateur","Informatique"),
   "Game Console" or "Game Console/Computer"=>N("Console","Console de salon"),
   "Handheld" or "Tablet" or "Watch"=>N("Portable","Console portable"),
   "Musical Instrument" or "Musical Instrument Accessory" or "Music Player"=>N("Autres machines","Audio"),
   "Utilities"=>N("Système","Utilitaire"),"Calculator"=>N("Autres machines","Calculatrice"),
   "Non Arcade"=>N("Autres machines","Autre"),"Misc."=>N("Autres machines","Autre"),
   "Simulation"=>N("Simulation","Autre"),"Adventure"=>A("Aventure","Action-aventure"),
   _=>N("Autres machines","Autre")
  };
 }
}
