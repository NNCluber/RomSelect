using System.Globalization;
using System.Windows;
using System.Windows.Controls;
namespace RomSelect;
public partial class MainWindow{
 void BuildHelpPage(StackPanel parent){
  var sections=HelpGuide.Load();
  var selector=new ComboBox{ItemsSource=new[]{"Toutes les rubriques"}.Concat(sections.Keys).ToArray(),SelectedIndex=0,Margin=new Thickness(0,0,0,8)};
  // Items display in the selected language; indices still identify stable sections.
  var names=new[]{"Toutes les rubriques"}.Concat(sections.Keys).ToArray();selector.ItemsSource=names.Select(L.Display).ToArray();selector.SelectedIndex=0;parent.Children.Add(selector);
  parent.Children.Add(new TextBlock{Text=L.Display("Recherche"),Margin=new Thickness(0,4,0,4)});
  var search=new TextBox{Margin=new Thickness(0,0,0,12)};parent.Children.Add(search);
  var results=new StackPanel();parent.Children.Add(results);
  bool Contains(string s,string q)=>CultureInfo.CurrentCulture.CompareInfo.IndexOf(s,q,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0;
  void Refresh(){
   results.Children.Clear();var q=search.Text.Trim();var selected=selector.SelectedIndex;
   foreach(var pair in sections){
    if(selected>0&&names[selected]!=pair.Key)continue;
    var title=L.Display(pair.Key);var entries=pair.Value.Select(e=>(Label:L.Display(e.Label),Description:L.Display(e.Description))).Where(e=>q==""||Contains(title,q)||Contains(e.Label,q)||Contains(e.Description,q)).ToArray();
    if(entries.Length==0)continue;
    var heading=new TextBlock{Text=title,FontSize=19,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,8)};heading.SetResourceReference(TextBlock.ForegroundProperty,"AccentText");results.Children.Add(heading);
    foreach(var e in entries){
     results.Children.Add(new TextBlock{Text=e.Label,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,5,0,2)});
     results.Children.Add(new TextBlock{Text=e.Description,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)});
    }
   }
   if(results.Children.Count==0)results.Children.Add(new TextBlock{Text=L.Display("Aucun résultat")});
  }
  selector.SelectionChanged+=(s,e)=>Refresh();search.TextChanged+=(s,e)=>{if(search.Text.Trim().Length>0&&selector.SelectedIndex!=0)selector.SelectedIndex=0;Refresh();};Refresh();
 }
}
