using System.Windows;
namespace RomSelect;
public partial class App : Application {
 protected override void OnStartup(StartupEventArgs e){
  base.OnStartup(e);L.Load();HelpTips.Register();L.Register();
  if(e.Args.Length==2&&e.Args[0]=="--romselect-apply"){
   try{Updater.Apply(e.Args[1]);Shutdown(0);}
   catch(Exception ex){LocalizedMessage.Show("Mise à jour interrompue : "+ex.Message+"\nLes données du catalogue sont conservées.","RomSelect",MessageBoxButton.OK,MessageBoxImage.Error);Shutdown(1);}
   return;
  }
  if(e.Args.Length==2&&e.Args[0]=="--romselect-uninstall"){
   try{SetupTools.Remove(e.Args[1]);Shutdown(0);}catch(Exception ex){LocalizedMessage.Show("Désinstallation interrompue : "+ex.Message,"RomSelect");Shutdown(1);}return;
  }
  if(e.Args.Length==1&&e.Args[0]=="--uninstall"){
   try{SetupTools.StartRemoval();Shutdown(0);}catch(Exception ex){LocalizedMessage.Show("Désinstallation interrompue : "+ex.Message,"RomSelect");Shutdown(1);}return;
  }
  SetupTools.CleanCompleted();
  if(SetupTools.IsSetup||(e.Args.Length==1&&e.Args[0]=="--setup")){
   ShutdownMode=ShutdownMode.OnExplicitShutdown;
   if(!L.SelectLanguage()){Shutdown();return;}
   ShutdownMode=ShutdownMode.OnLastWindowClose;SetupTools.Wizard().Show();return;
  }
  if(!L.HasPreference&&!System.IO.File.Exists(System.IO.Path.Combine(Files.DataDir,"RomSelect.db"))){
   ShutdownMode=ShutdownMode.OnExplicitShutdown;if(!L.SelectLanguage()){Shutdown();return;}L.Save(L.Current);ShutdownMode=ShutdownMode.OnLastWindowClose;
  }
  SetupTools.UpdateInstalledVersion();
  var w=new MainWindow();MainWindow=w;L.Direction(w);w.Show();
  _=Task.Run(async()=>{await Task.Delay(4000);try{Updater.CleanCompleted();}catch{}});
 }
}
