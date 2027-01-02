using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
namespace RomSelect;
public partial class MainWindow {
 bool ShowGitHubRelease(GitHubRelease release){
  var w=Dialog("Nouvelle version RomSelect disponible",720,660);w.ResizeMode=ResizeMode.CanResize;w.MinHeight=400;w.MinWidth=460;
  var grid=new DockPanel{Margin=new Thickness(20)};w.Content=grid;
  var header=new StackPanel{Margin=new Thickness(0,0,0,12)};DockPanel.SetDock(header,Dock.Top);grid.Children.Add(header);
  TextBlock Text(string s,int font=14){var b=new TextBlock{Text=s,FontSize=font,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,2,0,2)};b.SetResourceReference(TextBlock.ForegroundProperty,"Ink");return b;}
  header.Children.Add(Text(L.Display("Version installée : ")+Updater.CurrentVersion,16));
  var current=Text(L.Display("Dernière version GitHub : ")+release.Version,20);current.FontWeight=FontWeights.SemiBold;current.SetResourceReference(TextBlock.ForegroundProperty,"GoodText");header.Children.Add(current);
  header.Children.Add(Text(L.Display("Taille : ")+L.Size(Files.Size(release.Size))));
  var buttons=new StackPanel{Margin=new Thickness(0,10,0,0)};DockPanel.SetDock(buttons,Dock.Bottom);grid.Children.Add(buttons);
  var download=new Button{Content=L.View("Télécharger la mise à jour"),IsDefault=true,Style=(Style)FindResource("Primary")};download.Click+=(s,e)=>w.DialogResult=true;buttons.Children.Add(download);buttons.Children.Add(new Button{Content=L.View("Annuler"),IsCancel=true});
  var notes=new StackPanel();var intro=Text(L.Display("Nouveautés :"),17);intro.FontWeight=FontWeights.SemiBold;notes.Children.Add(intro);
  foreach(var line in ReleaseNotes.Parse(ReleaseNotes.Select(release.Notes,L.Current))){
   if(line.Kind=="space"){notes.Children.Add(new Border{Height=8});continue;}
   if(line.Kind=="rule"){notes.Children.Add(new Separator{Margin=new Thickness(0,5,0,5)});continue;}
   var t=Text("",line.Kind=="heading"?(line.Level==1?22:17):14);
   if(line.Kind=="heading"){t.FontWeight=FontWeights.SemiBold;t.Margin=new Thickness(0,8,0,4);}
   if(line.Kind=="bullet"){t.Inlines.Add(new Run("• "));t.Margin=new Thickness(8,2,0,2);}
   foreach(var span in line.Spans){var run=new Run(span.Text);if(span.Bold)run.FontWeight=FontWeights.SemiBold;if(span.Italic)run.FontStyle=FontStyles.Italic;if(span.Code)run.FontFamily=new FontFamily("Consolas");t.Inlines.Add(run);}
   notes.Children.Add(t);
  }
  grid.Children.Add(new ScrollViewer{Content=notes,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  return w.ShowDialog()==true;
 }
}
