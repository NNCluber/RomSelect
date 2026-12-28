using System.Text.Json;
using RomSelect;
internal static class Release110Tests {
 static void Assert(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
 public static void Run(){
  Assert(new State().AutoCheckUpdates,"startup update enabled for new configurations");
  Assert(JsonSerializer.Deserialize<State>("{\"source\":\"test\"}",Files.JsonOptions)!.AutoCheckUpdates,"startup update enabled when migrating old state");
  var off=JsonSerializer.Serialize(new State{AutoCheckUpdates=false},Files.JsonOptions);
  Assert(!JsonSerializer.Deserialize<State>(off,Files.JsonOptions)!.AutoCheckUpdates,"startup update opt-out persisted");
  var body="<!-- romselect-notes:en -->\n# English\n<!-- /romselect-notes -->\n<details>\n<!-- romselect-notes:fr -->\n# Français\n<!-- /romselect-notes -->\n</details>";
  Assert(ReleaseNotes.Select(body,"fr")=="# Français","choose requested release notes");
  Assert(ReleaseNotes.Select(body,"ja")=="# English","release notes fall back to English");
  Assert(ReleaseNotes.Select("# old","fr")=="# old","legacy release notes remain compatible");
  var lines=ReleaseNotes.Parse("# Heading\n- **Bold** and *italic* and `code`\n[link](https://example.org)\n<script>test</script>");
  Assert(lines[0].Kind=="heading"&&lines[1].Kind=="bullet"&&lines[1].Spans.Any(x=>x.Bold&&x.Text=="Bold")&&lines[1].Spans.Any(x=>x.Italic)&&lines[1].Spans.Any(x=>x.Code),"Markdown headings, bullets and inline formatting");
  Assert(lines[2].Spans.Single().Text=="link"&&lines[3].Spans.Single().Text=="<script>test</script>","links and HTML remain inert text");
  var guide=HelpGuide.Load();
  Assert(guide.Count>=9&&guide.Values.Sum(x=>x.Length)>=75,"complete categorized offline help");
  using var stream=typeof(Release110Tests).Assembly.GetManifestResourceStream("RomSelect.localization.json")!;
  var dict=JsonSerializer.Deserialize<Dictionary<string,Dictionary<string,string>>>(stream)!;
  foreach(var (lang,pack) in dict){
   var keys=guide.Keys.Concat(guide.Values.SelectMany(x=>x).SelectMany(x=>new[]{x.Label,x.Description})).Distinct().Where(x=>x is not ("RomSelect" or "MAME" or "✓"));
   Assert(keys.All(k=>pack.TryGetValue(k,out var v)&&!string.IsNullOrWhiteSpace(v)),"offline help translation coverage "+lang);
  }
 }
}
