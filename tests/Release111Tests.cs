using System.Text.Json;
using System.Text.RegularExpressions;
using RomSelect;
internal static class Release111Tests {
 static void Assert(bool ok,string name){if(!ok)throw new Exception(name);Console.WriteLine("PASS "+name);}
 public static void Run(){
  using var stream=typeof(TranslationCatalog).Assembly.GetManifestResourceStream("RomSelect.localization.json")!;
  var packs=JsonSerializer.Deserialize<Dictionary<string,Dictionary<string,string>>>(stream)!;
  var keys=packs["en"].Keys.ToHashSet();
  const string on="Pré-audit automatique : activé", off="Pré-audit automatique : désactivé";
  const string prompt="Cocher ZXPH0HPXZ lignes filtrées ?";
  const string filter="Listes et catalogues (*.txt;*.xlsx)|*.txt;*.xlsx|Fichier texte (*.txt)|*.txt|Excel (*.xlsx)|*.xlsx";
  const string path=@"P:\ROMs\activé\Valide.7z";
  static string[] Tokens(string s)=>Regex.Matches(s,@"ZXPH\d+HPXZ").Select(m=>m.Value).OrderBy(x=>x).ToArray();
  foreach(var (lang,pack) in packs){
   Assert(keys.SetEquals(pack.Keys)&&pack.Values.All(v=>!string.IsNullOrWhiteSpace(v)),"complete locale dictionary "+lang);
   Assert(pack.All(kv=>Tokens(kv.Key).SequenceEqual(Tokens(kv.Value))),"all template arguments retained "+lang);
   Assert(TranslationCatalog.Display(lang,on)==pack[on]&&TranslationCatalog.Display(lang,off)==pack[off]&&pack[on]!=pack[off],"pre-audit enabled and disabled "+lang);
   Assert(TranslationCatalog.Format(lang,prompt,"2,001")==pack[prompt].Replace("ZXPH0HPXZ","2,001"),"large selection prompt "+lang);
   Assert(TranslationCatalog.Format(lang,"En cours • ZXPH0HPXZ",path)==pack["En cours • ZXPH0HPXZ"].Replace("ZXPH0HPXZ",path),"dynamic arguments preserved "+lang);
   Assert(TranslationCatalog.Display(lang,path)==path,"file path unchanged "+lang);
   var translated=TranslationCatalog.Display(lang,filter);
   Assert(translated.Split('|').Where((_,i)=>i%2==1).SequenceEqual(filter.Split('|').Where((_,i)=>i%2==1)),"Windows filter patterns preserved "+lang);
   Assert(TranslationCatalog.Display(lang,"1.5 Go")==pack["ZXPH0HPXZ Go"].Replace("ZXPH0HPXZ","1.5")&&TranslationCatalog.Display(lang,"67 Mo")==pack["ZXPH0HPXZ Mo"].Replace("ZXPH0HPXZ","67"),"size units localized "+lang);
   Assert(TranslationCatalog.Display(lang,"calcul…")==pack["calcul…"],"progress calculation text "+lang);
  }
  Assert(TranslationCatalog.Display("en",on)=="Automatic pre-audit: enabled"&&TranslationCatalog.Display("en",off)=="Automatic pre-audit: disabled","English regression from screenshot");
  Assert(TranslationCatalog.Display("en",filter).StartsWith("Lists and catalogs"),"file filter labels translated");
  Assert(TranslationCatalog.Display("en","dkong  ·  Dépendance")=="dkong  ·  Dependency","dependency type translated");
  Assert(TranslationCatalog.Format("fr",prompt,"2001")=="Cocher 2001 lignes filtrées ?"&&TranslationCatalog.Display("fr",on)==on,"French remains unchanged");
 }
}
