using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
namespace RomSelect;
public static class SetupTools {
 const string Key=@"Software\Microsoft\Windows\CurrentVersion\Uninstall\RomSelect";
 static string Root=>Path.Combine(Files.DataDir,"Uninstall");
 static string Self=>Environment.ProcessPath!;
 static bool Same(string? a,string? b)=>a!=null&&b!=null&&string.Equals(Path.GetFullPath(a),Path.GetFullPath(b),StringComparison.OrdinalIgnoreCase);
 static string Hash(string path){using var f=File.OpenRead(path);return Convert.ToHexString(SHA256.HashData(f));}
 static string? Registered(){using var k=Registry.CurrentUser.OpenSubKey(Key);return k?.GetValue("InstallLocation") as string;}
 static string Shortcut(bool desktop)=>Path.Combine(Environment.GetFolderPath(desktop?Environment.SpecialFolder.DesktopDirectory:Environment.SpecialFolder.Programs),"RomSelect.lnk");
 static dynamic Shell()=>Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")!)!;
 static void Link(string path,string target){
  if(!Exporter.NoReparse(path))throw new IOException("Raccourci non sûr : "+path);
  dynamic shell=Shell();dynamic link=shell.CreateShortcut(path);
  if(File.Exists(path)&&!Same((string)link.TargetPath,target))throw new IOException("Raccourci existant conservé : "+path);
  link.TargetPath=target;link.WorkingDirectory=Path.GetDirectoryName(target);link.IconLocation=target+",0";link.Save();
 }
 static void RemoveLink(string path,string target){try{if(File.Exists(path)&&Exporter.NoReparse(path)){dynamic shell=Shell();dynamic link=shell.CreateShortcut(path);if(Same((string)link.TargetPath,target))File.Delete(path);}}catch{}}
 public static bool IsSetup=>Path.GetFileNameWithoutExtension(Self).StartsWith("RomSelect_Setup",StringComparison.OrdinalIgnoreCase);
 public static void UpdateInstalledVersion(){try{if(Same(Registered(),Path.GetDirectoryName(Self))&&Path.GetFileName(Self).Equals("RomSelect.exe",StringComparison.OrdinalIgnoreCase)){using var k=Registry.CurrentUser.OpenSubKey(Key,true);k?.SetValue("DisplayVersion",Updater.CurrentVersion);k?.SetValue("Publisher","NCluber");}}catch{}}
 public static Window Wizard(){
  var w=new Window{Title=L.Display("RomSelect 1.10 • Installation"),Width=680,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=(Brush)Application.Current.FindResource("Background")};
  var p=new StackPanel{Margin=new Thickness(25)};w.Content=L.View(p);
  void Label(string s,double size=13,bool bold=false){p.Children.Add(new TextBlock{Text=L.Display(s),FontSize=size,FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)});}
  Application.Current.MainWindow=w;
  w.Icon=L.Logo;L.Direction(w);
  p.Children.Add(new Image{Source=L.Logo,Width=70,Height=70,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,10)});
  Label("Installer RomSelect 1.10",27,true);Label("Application Windows 64 bits autonome. Aucun droit administrateur ni installation de .NET requis.");
  var classic=new RadioButton{Content=L.View("Installation pour cet utilisateur (recommandée)"),IsChecked=true,Margin=new Thickness(0,6,0,8)};
  var portable=new RadioButton{Content=L.View("Application portable (sans inscription Windows)"),Margin=new Thickness(0,0,0,14)};
  p.Children.Add(classic);p.Children.Add(portable);Label("Dossier du programme",13,true);
  var defaultDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","RomSelect");
  var folder=new TextBox{Text=L.Display(defaultDir)};var browse=new Button{Content=L.View("Parcourir…")};var row=new DockPanel{Margin=new Thickness(0,0,0,12)};DockPanel.SetDock(browse,Dock.Right);row.Children.Add(browse);row.Children.Add(folder);p.Children.Add(row);
  var start=new CheckBox{Content=L.View("Créer un raccourci dans le menu Démarrer"),IsChecked=true,Margin=new Thickness(0,0,0,8)};
  var desktop=new CheckBox{Content=L.View("Créer un raccourci sur le bureau"),Margin=new Thickness(0,0,0,12)};p.Children.Add(start);p.Children.Add(desktop);
  var launch=new CheckBox{Content=L.View("Lancer RomSelect après l’installation"),IsChecked=true,Margin=new Thickness(0,0,0,12)};p.Children.Add(launch);
  Label("Le programme ne modifie ni les ROMs, ni MAME, ni les exports, ni les données existantes. Pour une version déjà installée, utiliser le ZIP de mise à jour depuis RomSelect.");
  var note=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};p.Children.Add(note);
  var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};var cancel=new Button{Content=L.View("Annuler"),MinWidth=100};var install=new Button{Content=L.View("Installer"),MinWidth=125,Style=(Style)Application.Current.FindResource("Primary")};buttons.Children.Add(cancel);buttons.Children.Add(install);p.Children.Add(buttons);
  classic.Checked+=(s,e)=>{start.IsEnabled=desktop.IsEnabled=true;folder.Text=defaultDir;};
  portable.Checked+=(s,e)=>{start.IsEnabled=desktop.IsEnabled=false;folder.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),"RomSelect");};
  browse.Click+=(s,e)=>{var d=new OpenFolderDialog{Title=L.Display("Choisir le dossier du programme")};if(Directory.Exists(folder.Text))d.InitialDirectory=folder.Text;if(d.ShowDialog(w)==true)folder.Text=d.FolderName;};
  cancel.Click+=(s,e)=>w.Close();
  install.Click+=async(s,e)=>{
   string dir,target;bool registered=classic.IsChecked==true;
   try{
    if(string.IsNullOrWhiteSpace(folder.Text)||!Path.IsPathFullyQualified(folder.Text))throw new IOException("Indique un chemin absolu.");
    dir=Path.GetFullPath(folder.Text);target=Path.Combine(dir,"RomSelect.exe");
    if(!Exporter.NoReparse(target)||Exporter.Inside(Files.DataDir,target)||Same(dir,Path.GetPathRoot(dir)))throw new IOException("Choisis un autre dossier.");
    if(File.Exists(target))throw new IOException("RomSelect.exe existe déjà ici. Utilise la fonction de mise à jour du programme.");
    if(registered&&Registered()!=null)throw new IOException("Une installation classique est déjà enregistrée. Utilise la mise à jour ou désinstalle-la d’abord.");
   }catch(Exception ex){note.Text=L.Display(ex.Message);return;}
   install.IsEnabled=cancel.IsEnabled=folder.IsEnabled=browse.IsEnabled=classic.IsEnabled=portable.IsEnabled=start.IsEnabled=desktop.IsEnabled=launch.IsEnabled=false;
   note.Text=L.Display("Installation en cours…");string tmp=target+".install-"+Guid.NewGuid().ToString("N");bool copied=false;var warnings=new List<string>();
   try{
    await Task.Run(()=>{Directory.CreateDirectory(dir);if(!Exporter.NoReparse(target))throw new IOException("Dossier non sûr.");File.Copy(Self,tmp,false);if(Hash(tmp)!=Hash(Self))throw new IOException("Contrôle SHA-256 échoué.");File.Move(tmp,target,false);});
    copied=true;
    if(registered){
     try{using var k=Registry.CurrentUser.CreateSubKey(Key);k.SetValue("InstallLocation",dir);k.SetValue("DisplayName","RomSelect");k.SetValue("DisplayVersion",Updater.CurrentVersion);k.SetValue("Publisher","NCluber");k.SetValue("DisplayIcon",target);k.SetValue("UninstallString","\""+target+"\" --uninstall");k.SetValue("NoModify",1);k.SetValue("NoRepair",1);}catch(Exception ex){warnings.Add("Inscription Windows : "+ex.Message);}
     foreach(var item in new[]{(start.IsChecked==true,false),(desktop.IsChecked==true,true)})if(item.Item1)try{Link(Shortcut(item.Item2),target);}catch(Exception ex){warnings.Add(ex.Message);}
    }
    L.Save(L.Current);
    LocalizedMessage.Show(w,"Installation terminée.\n"+target+(warnings.Count>0?"\n\n"+string.Join("\n",warnings):""),"RomSelect",MessageBoxButton.OK,warnings.Count>0?MessageBoxImage.Warning:MessageBoxImage.Information);
    if(launch.IsChecked==true)Process.Start(new ProcessStartInfo(target){UseShellExecute=true,WorkingDirectory=dir});
    w.Close();
   }catch(Exception ex){note.Text=L.Display((copied?"Programme installé, mais : ":"Installation interrompue : ")+ex.Message);install.IsEnabled=cancel.IsEnabled=folder.IsEnabled=browse.IsEnabled=classic.IsEnabled=portable.IsEnabled=launch.IsEnabled=true;start.IsEnabled=desktop.IsEnabled=registered;}
   finally{try{if(File.Exists(tmp)&&Exporter.NoReparse(tmp))File.Delete(tmp);}catch{}}
  };
  return w;
 }
 public record Removal(string Target,string Sha256,int Parent);
 public static bool StartRemoval(){
  if(!Same(Registered(),Path.GetDirectoryName(Self))||!Path.GetFileName(Self).Equals("RomSelect.exe",StringComparison.OrdinalIgnoreCase)||!Exporter.NoReparse(Self))throw new IOException("Installation classique non reconnue.");
  if(LocalizedMessage.Show("Désinstaller RomSelect ?\n\nSeuls le programme installé et ses raccourcis sont concernés. Les données du catalogue, journaux, ROMs source, exports et MAME seront conservés.","RomSelect",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return false;
  Directory.CreateDirectory(Root);if(!Exporter.NoReparse(Root))throw new IOException("Dossier de désinstallation non sûr.");
  var stage=Path.Combine(Root,"stage-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(stage);
  var helper=Path.Combine(stage,"RomSelect.UninstallHost.exe");File.Copy(Self,helper,false);
  File.WriteAllText(Path.Combine(stage,"remove.json"),JsonSerializer.Serialize(new Removal(Self,Hash(Self),Environment.ProcessId)));
  var psi=new ProcessStartInfo(helper){UseShellExecute=false};psi.ArgumentList.Add("--romselect-uninstall");psi.ArgumentList.Add(stage);Process.Start(psi);return true;
 }
 static bool ValidStage(string s)=>Same(Path.GetDirectoryName(s),Root)&&System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(s),@"^stage-[0-9a-f]{32}$")&&Exporter.NoReparse(s);
 public static void Remove(string stage){
  if(!ValidStage(stage)||!Same(Self,Path.Combine(stage,"RomSelect.UninstallHost.exe")))throw new IOException("Assistant non reconnu.");
  var r=JsonSerializer.Deserialize<Removal>(File.ReadAllText(Path.Combine(stage,"remove.json")))??throw new IOException("Requête invalide.");
  if(!Same(Registered(),Path.GetDirectoryName(r.Target))||!Path.GetFileName(r.Target).Equals("RomSelect.exe",StringComparison.OrdinalIgnoreCase)||!Exporter.NoReparse(r.Target)||Exporter.Inside(Files.DataDir,r.Target)||Hash(Self)!=r.Sha256)throw new IOException("Emplacement non reconnu.");
  try{using var parent=Process.GetProcessById(r.Parent);if(!parent.WaitForExit(20000))throw new IOException("RomSelect est toujours ouvert.");}catch(ArgumentException){}
  if(!File.Exists(r.Target)||Hash(r.Target)!=r.Sha256)throw new IOException("L’exécutable a changé ; aucun fichier supprimé.");
  File.Delete(r.Target);RemoveLink(Shortcut(true),r.Target);RemoveLink(Shortcut(false),r.Target);
  Registry.CurrentUser.DeleteSubKeyTree(Key,false);
  File.WriteAllText(Path.Combine(stage,"completed"),"ok");
  LocalizedMessage.Show("RomSelect désinstallé. Les données et fichiers personnels sont conservés. Le fichier temporaire de désinstallation sera nettoyé au prochain lancement de RomSelect.","RomSelect");
 }
 public static void CleanCompleted(){
  if(!Directory.Exists(Root)||!Exporter.NoReparse(Root))return;
  foreach(var d in Directory.EnumerateDirectories(Root,"stage-*"))try{
   if(!ValidStage(d)||!File.Exists(Path.Combine(d,"completed")))continue;
   foreach(var name in new[]{"RomSelect.UninstallHost.exe","remove.json","completed"}){var f=Path.Combine(d,name);if(File.Exists(f)&&Exporter.NoReparse(f))File.Delete(f);}
   if(!Directory.EnumerateFileSystemEntries(d).Any())Directory.Delete(d);
  }catch{}
 }
}
