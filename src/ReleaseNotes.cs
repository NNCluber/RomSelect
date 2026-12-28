using System.Text.RegularExpressions;
namespace RomSelect;
public sealed record NoteSpan(string Text,bool Bold=false,bool Italic=false,bool Code=false);
public sealed record NoteLine(string Kind,int Level,IReadOnlyList<NoteSpan> Spans);
public static class ReleaseNotes {
 // The first language is English; translations are enclosed by explicit version-note markers.
 static readonly Regex Sections=new(@"<!-- romselect-notes:([a-zA-Z-]+) -->\s*([\s\S]*?)\s*<!-- /romselect-notes -->",RegexOptions.CultureInvariant,TimeSpan.FromSeconds(1));
 public static string Select(string body,string language){
  var sections=Sections.Matches(body);
  if(sections.Count==0)return body;
  foreach(Match m in sections)if(m.Groups[1].Value.Equals(language,StringComparison.OrdinalIgnoreCase))return m.Groups[2].Value;
  foreach(Match m in sections)if(m.Groups[1].Value=="en")return m.Groups[2].Value;
  return sections[0].Groups[2].Value;
 }
 // Text-only rendering: no HTML, remote images, scripts or clickable untrusted links.
 static readonly Regex Inline=new(@"(!?\[([^\]\r\n]*)\]\([^\)\r\n]*\))|\*\*([^*\r\n]+)\*\*|__([^_\r\n]+)__|`([^`\r\n]+)`|\*([^*\r\n]+)\*|_([^_\r\n]+)_",RegexOptions.CultureInvariant,TimeSpan.FromSeconds(1));
 static List<NoteSpan> Spans(string text){
  var items=new List<NoteSpan>();int offset=0;
  foreach(Match m in Inline.Matches(text)){
   if(m.Index>offset)items.Add(new(text[offset..m.Index]));
   if(m.Groups[1].Success)items.Add(new(m.Groups[2].Value));
   else if(m.Groups[3].Success||m.Groups[4].Success)items.Add(new(m.Groups[3].Success?m.Groups[3].Value:m.Groups[4].Value,Bold:true));
   else if(m.Groups[5].Success)items.Add(new(m.Groups[5].Value,Code:true));
   else items.Add(new(m.Groups[6].Success?m.Groups[6].Value:m.Groups[7].Value,Italic:true));
   offset=m.Index+m.Length;
  }
  if(offset<text.Length)items.Add(new(text[offset..]));return items;
 }
 public static IReadOnlyList<NoteLine> Parse(string text){
  var result=new List<NoteLine>();bool code=false;
  foreach(var raw in text.Replace("\r","").Split('\n')){
   var line=raw.Trim();
   if(line.StartsWith("```")){code=!code;continue;}
   if(code){result.Add(new("code",0,[new(raw,Code:true)]));continue;}
   if(line.Length==0){result.Add(new("space",0,[]));continue;}
   var heading=Regex.Match(line,@"^(#{1,6})\s+(.+)$");
   if(heading.Success){result.Add(new("heading",heading.Groups[1].Length,Spans(heading.Groups[2].Value)));continue;}
   if(line is "---" or "***" or "___"){result.Add(new("rule",0,[]));continue;}
   var bullet=Regex.Match(line,@"^[-+*]\s+(.+)$");
   if(bullet.Success){result.Add(new("bullet",0,Spans(bullet.Groups[1].Value)));continue;}
   result.Add(new("text",0,Spans(line)));
  }
  return result;
 }
}
