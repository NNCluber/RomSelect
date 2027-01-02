using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace RomSelect;
// Pure text localization, shared with regression tests.
public static class TranslationCatalog {
 static readonly Lazy<Dictionary<string,Dictionary<string,string>>> Packs=new(()=>{
  using var stream=typeof(TranslationCatalog).Assembly.GetManifestResourceStream("RomSelect.localization.json")!;
  return JsonSerializer.Deserialize<Dictionary<string,Dictionary<string,string>>>(stream)??new();
 });
 static Dictionary<string,string> Empty=new();
 static Dictionary<string,string> Map(string language)=>Packs.Value.GetValueOrDefault(language)??Empty;
 static readonly Regex Token=new(@"ZXPH(\d+)HPXZ");
 static readonly Regex SizePattern=new(@"^([0-9][0-9.,\s\u00a0\u202f\u066b\u066c]*?) (o|Ko|Mo|Go)$");
 static readonly Dictionary<string,(Regex Pattern,string Result)[]> Patterns=new();
 static readonly Dictionary<string,KeyValuePair<string,string>[]> Fragments=new();
 public static string Source(string language,string text)=>Map(language).FirstOrDefault(x=>x.Value==text).Key??text;
 public static string Format(string language,string template,params string[] arguments){
  var localized=Map(language).GetValueOrDefault(template)??template;
  return Token.Replace(localized,m=>arguments[int.Parse(m.Groups[1].Value,System.Globalization.CultureInfo.InvariantCulture)]);
 }
 static (Regex Pattern,string Result)[] Templates(string language){
  if(Patterns.TryGetValue(language,out var list))return list;
  var result=new List<(Regex,string)>();
  foreach(var kv in Map(language).Where(x=>Token.IsMatch(x.Key)).OrderByDescending(x=>x.Key.Length)){
   // Match only templates that retain literal context; don't mistake game names or raw log lines for labels.
   if(Token.Replace(kv.Key,"").Trim().Length<5)continue;
   int pos=0;var pattern=new StringBuilder("^");foreach(Match m in Token.Matches(kv.Key)){pattern.Append(Regex.Escape(kv.Key[pos..m.Index])).Append("(?<p").Append(m.Groups[1].Value).Append(">.*?)");pos=m.Index+m.Length;}
   pattern.Append(Regex.Escape(kv.Key[pos..])).Append('$');
   try{result.Add((new Regex(pattern.ToString(),RegexOptions.Singleline,TimeSpan.FromMilliseconds(30)),kv.Value));}catch{}
  }
  return Patterns[language]=result.ToArray();
 }
 static KeyValuePair<string,string>[] Parts(string language){
  if(Fragments.TryGetValue(language,out var list))return list;
  var map=new Dictionary<string,string>(Map(language));
  foreach(var kv in Map(language).Where(x=>x.Key.Contains('\n')&&!Token.IsMatch(x.Key))){
   var from=kv.Key.Split('\n');var to=kv.Value.Split('\n');if(from.Length!=to.Length)continue;
   for(int i=0;i<from.Length;i++)if(from[i].Length>0&&!map.ContainsKey(from[i]))map[from[i]]=to[i];
  }
  return Fragments[language]=map.Where(x=>!Token.IsMatch(x.Key)&&x.Key.Trim().Length>=3&&x.Key!=x.Value&&(char.IsWhiteSpace(x.Key[0])||char.IsWhiteSpace(x.Key[^1])||x.Key.EndsWith(':')||x.Key.StartsWith(':')||x.Key.EndsWith("…"))).OrderByDescending(x=>x.Key.Length).ToArray();
 }
 public static string Display(string language,string? value){
  if(value==null)return "";if(language=="fr"||value.Length==0)return value;
  if(value.Contains("|*.")){
   if(!Map(language).TryGetValue(value,out var translated))return value;
   var original=value.Split('|');var localized=translated.Split('|');
   if(original.Length!=localized.Length||original.Length%2!=0)return value;
   for(int i=1;i<original.Length;i+=2)if(original[i]!=localized[i])return value;
   return translated;
  }
  if(Map(language).TryGetValue(value,out var result))return result;
  var size=SizePattern.Match(value);if(size.Success)return Format(language,"ZXPH0HPXZ "+size.Groups[2].Value,size.Groups[1].Value);
  if(value.Length>4&&value[1]==':'&&value[2]=='\\'||value.StartsWith(@"\\")||value.StartsWith("https://"))return value;
  foreach(var entry in Templates(language))try{
   var match=entry.Pattern.Match(value);if(match.Success)return Token.Replace(entry.Result,m=>{var x=match.Groups["p"+m.Groups[1].Value].Value;return Map(language).GetValueOrDefault(x)??x;});
  }catch(RegexMatchTimeoutException){}
  // Translate only explicit UI fragments, not unrecognized raw MAME output or filename tokens.
  if(value.Contains('\n'))return string.Join("\n",value.Split('\n').Select(line=>TranslateLine(language,line)));
  return TranslateLine(language,value);
 }
 static string TranslateLine(string language,string value){
  if(Map(language).TryGetValue(value,out var exact))return exact;
  if(value.Length<4||value.StartsWith(@"\\")||(value.Length>2&&value[1]==':'&&value[2]=='\\'))return value;
  var parts=Parts(language);var b=new StringBuilder();int pos=0;
  while(pos<value.Length){
   KeyValuePair<string,string>? hit=null;
   foreach(var p in parts)if(value.AsSpan(pos).StartsWith(p.Key.AsSpan(),StringComparison.Ordinal)){hit=p;break;}
   if(hit is { } h){b.Append(h.Value);pos+=h.Key.Length;}else{b.Append(value[pos++]);}
  }
  var s=b.ToString();
  // Common audit and metadata suffixes after the identifiers.
  foreach(var label in new[]{"Valide","Invalide","Absente","Meilleur disponible","Indéterminé","Non vérifiée","Bonne","Imparfaite","Préliminaire","Inconnue","Présent","Absent","Machine / jeu","Clone","BIOS","Périphérique","Neo Geo","MAME / autre","Déjà présent","Non exporté","Dossier absent","Dépendance"})
   if((s.EndsWith(": "+label,StringComparison.Ordinal)||s.EndsWith("  ·  "+label,StringComparison.Ordinal))&&Map(language).TryGetValue(label,out var localized))return s[..^label.Length]+localized;
  return s;
 }
}
