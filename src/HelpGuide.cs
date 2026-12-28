using System.IO;
using System.Text.Json;
namespace RomSelect;
public sealed record HelpEntry(string Label,string Description);
public static class HelpGuide {
 public static Dictionary<string,HelpEntry[]> Load(){
  using var stream=typeof(HelpGuide).Assembly.GetManifestResourceStream("RomSelect.help.json")??throw new IOException("Help resource missing.");
  return JsonSerializer.Deserialize<Dictionary<string,HelpEntry[]>>(stream,new JsonSerializerOptions{PropertyNameCaseInsensitive=true})??new();
 }
}
