using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
namespace RomSelect;
public partial class MainWindow {
 void Configuration_Click(object sender,RoutedEventArgs e){
  if(cts!=null)return;
  var w=Dialog("Configuration • RomSelect 1.11",840,650);w.ResizeMode=ResizeMode.CanResize;w.MinWidth=680;w.MinHeight=480;
  var layout=new DockPanel{Margin=new Thickness(18)};
  var close=new Button{Content=L.View("Fermer"),IsCancel=true,HorizontalAlignment=HorizontalAlignment.Right,MinWidth=120};DockPanel.SetDock(close,Dock.Bottom);layout.Children.Add(close);
  var tabs=new TabControl{TabStripPlacement=Dock.Left,Margin=new Thickness(0,0,0,12),BorderThickness=new Thickness(1)};
  tabs.SetResourceReference(Control.BackgroundProperty,"Surface");tabs.SetResourceReference(Control.BorderBrushProperty,"Line");tabs.SetResourceReference(Control.ForegroundProperty,"Ink");
  layout.Children.Add(tabs);w.Content=L.View(layout);
  Action? after=null;
  StackPanel Page(string name,string heading,string intro){
   var body=new StackPanel{Margin=new Thickness(22,16,22,16)};
   body.Children.Add(new TextBlock{Text=L.Display(heading),FontSize=23,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,10)});
   body.Children.Add(new TextBlock{Text=L.Display(intro),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,18)});
   tabs.Items.Add(new TabItem{Header=L.View(name),ToolTip=L.View(intro),Content=L.View(new ScrollViewer{Content=L.View(body),VerticalScrollBarVisibility=ScrollBarVisibility.Auto})});
   return body;
  }
  void Label(Panel p,string text){var t=new TextBlock{Text=L.Display(text),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,8,0,5)};t.SetResourceReference(TextBlock.ForegroundProperty,"Muted");p.Children.Add(t);}
  TextBox Field(Panel p,string value,string tip){var t=new TextBox{Text=L.Display(value),IsReadOnly=true,ToolTip=L.View(tip),Margin=new Thickness(0,0,0,7)};p.Children.Add(t);return t;}
  Button Button(Panel p,string label,string tip,Action action,bool closeFirst=false){
   var b=new Button{Content=L.View(label),ToolTip=L.View(tip),HorizontalContentAlignment=HorizontalAlignment.Center};b.Click+=(s,e)=>{if(closeFirst){after=action;w.Close();}else action();};p.Children.Add(b);return b;
  }
  var general=Page("Général","Paramètres généraux","Apparence et dossiers courants. Les réglages sont enregistrés immédiatement.");
  var light=new RadioButton{Content=L.View("Thème clair"),IsChecked=!state.Dark,Margin=new Thickness(0,4,0,8),ToolTip=L.View("Utiliser l’interface claire.")};
  var dark=new RadioButton{Content=L.View("Thème sombre"),IsChecked=state.Dark,Margin=new Thickness(0,0,0,16),ToolTip=L.View("Utiliser l’interface sombre.")};
  light.SetResourceReference(Control.ForegroundProperty,"Ink");dark.SetResourceReference(Control.ForegroundProperty,"Ink");
  light.Checked+=(s,e)=>{state.Dark=false;Theme();Paths();Persist();};dark.Checked+=(s,e)=>{state.Dark=true;Theme();Paths();Persist();};
  general.Children.Add(light);general.Children.Add(dark);
  Label(general,"Langue de l’interface");
  var languages=new ComboBox{ItemsSource=L.Languages,DisplayMemberPath="Name",SelectedItem=L.Languages.First(x=>x.Code==L.Current),Margin=new Thickness(0,0,0,8)};
  general.Children.Add(languages);
  Button(general,"Appliquer la langue et redémarrer","Enregistrer la langue et redémarrer RomSelect sans perdre le catalogue.",()=>{
   if(languages.SelectedItem is not Language language||language.Code==L.Current)return;
   if(LocalizedMessage.Show("Changer la langue et redémarrer RomSelect ?","Langue",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
   try{Persist();L.Save(language.Code);System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=true});w.Close();Close();}catch(Exception ex){LocalizedMessage.Show(ex.Message,"RomSelect");}
  });
  Label(general,"Dossier source");Field(general,state.Source,"Chemin des archives originales, également affiché dans la fenêtre principale.");
  Button(general,"Choisir un autre dossier source","Choisir les archives originales et proposer un nouveau scan.",()=>Source_Click(this,new RoutedEventArgs()),true);
  Button(general,"Relancer l’assistant initial","Configurer successivement la source, la destination et l’installation de MAME.",()=>Wizard_Click(this,new RoutedEventArgs()),true);

  var mame=Page("MAME","MAME et référentiel","Configurer l’exécutable local et le catalogue de métadonnées. Aucun téléchargement n’est lancé sans confirmation.");
  Label(mame,"Dossier MAME local");Field(mame,state.MameFolder,"Emplacement de mame.exe.");
  var found=MameTools.Find(state.MameFolder);Label(mame,found??"Aucun exécutable MAME détecté.");
  var versionLabel=new TextBlock{Text=L.Display("Référentiel : ")+catalog.Version+" • "+L.Display(found==null?"MAME absent":"Détection de version…"),TextWrapping=TextWrapping.Wrap,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,8,0,12)};
  mame.Children.Add(versionLabel);
  w.Loaded+=async(s,e)=>{if(found==null)return;try{var version=await MameVersion(found,CancellationToken.None);versionLabel.Text=L.Display("MAME : ")+L.Display(version)+L.Display(" • Référentiel : ")+catalog.Version+L.Display(version==catalog.Version?"  ✓ Correspondance":"  ⚠ Versions différentes");versionLabel.SetResourceReference(TextBlock.ForegroundProperty,version==catalog.Version?"GoodText":"WarnText");}catch{versionLabel.Text=L.Display("Version MAME non détectée • Référentiel "+catalog.Version);}};
  Button(mame,"Gérer MAME et le référentiel...","Choisir le dossier MAME, mettre à jour le référentiel, importer un XML ou télécharger MAME officiel.",()=>Mame_Click(this,new RoutedEventArgs()),true);

  Label(mame,"Référentiel des genres");
  Label(mame,L.Display("Source")+" : "+L.Display(genreCatalog.Source)+" • "+genreCatalog.Version+" • "+genreCatalog.Entries.Count.ToString("N0"));
  Label(mame,genreCatalog.Version==catalog.Version?"Catégories alignées sur le référentiel MAME.":"Versions des catégories et de MAME différentes ; classification indicative.");
  Button(mame,"Actualiser les genres...","Télécharger, importer ou restaurer le référentiel des genres et sous-genres.",()=>UpdateGenres_Click(this,new RoutedEventArgs()),true);
  Button(mame,"Site des catégories (progetto-SNAPS)","Consulter la source des catégories.",()=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(GenreCatalog.OfficialPage){UseShellExecute=true});}catch(Exception ex){LocalizedMessage.Show(ex.Message,"RomSelect");}});
  var exp=Page("Exportation","Paramètres d’exportation","Préparer les copies et gérer les dossiers de destination ; la source n’est jamais modifiée.");
  Label(exp,"Dossier de destination principal");Field(exp,state.Destination,"Dossier des archives arcade.");
  Button(exp,"Choisir le dossier d’export...","Choisir l’emplacement principal, créé au moment de la copie.",()=>Destination_Click(this,new RoutedEventArgs()),true);
  Label(exp,"Destination Neo Geo");Field(exp,state.NeoDestination==""?DefaultNeo+" (proposé)":state.NeoDestination,"Dossier séparé destiné aux jeux Neo Geo.");
  Button(exp,"Dossier Neo Geo...","Choisir un dossier dédié aux jeux Neo Geo.",()=>NeoFolder_Click(this,new RoutedEventArgs()),true);
  var auto=new CheckBox{Content=L.View("Pré-auditer avant l’export"),IsChecked=state.AuditMode!="none",ToolTip=L.View("Contrôler automatiquement les jeux cochés avant la prévisualisation."),Margin=new Thickness(3,14,0,10)};
  auto.Checked+=(s,e)=>{state.AuditMode="all";UpdateAuditOptions();Persist();};auto.Unchecked+=(s,e)=>{state.AuditMode="none";UpdateAuditOptions();Persist();};exp.Children.Add(auto);
  Button(exp,"Ouvrir le dossier de destination","Ouvrir l’emplacement des ROMs exportées.",()=>OpenDestination_Click(this,new RoutedEventArgs()));
  Button(exp,"Historique des exports","Ouvrir les journaux des opérations d’export.",()=>Logs_Click(this,new RoutedEventArgs()));
  Button(exp,"Actualiser les états","Relire les fichiers et mettre à jour les états d’export et d’audit.",()=>Refresh_Click(this,new RoutedEventArgs()),true);

  var audit=Page("Audits","Audits MAME","Les audits manuels utilisent les lignes surlignées. Choisir un audit complet ou uniquement les fichiers sans résultat compatible. Le pré-audit automatique se règle dans Exportation.");
  Label(audit,"Avertissement à partir de 50 lignes. Estimation indicative selon les durées mesurées.");
  var pending=state.PendingSourceAudit;Label(audit,pending==null?"Aucun pré-audit manuel à reprendre.":$"Dernier audit interrompu : {pending.Date} • {pending.Done:N0}/{pending.Ids.Count:N0} traitées.");
  var resume=new Button{Content=L.View("Reprendre l’audit interrompu..."),IsEnabled=pending!=null,ToolTip=L.View(pending==null?"Aucun audit manuel interrompu disponible.":"Reprendre la dernière liste et réutiliser les résultats encore compatibles.")};
  resume.Click+=(s,e)=>{after=()=>ResumePreaudit_Click(this,new RoutedEventArgs());w.Close();};audit.Children.Add(resume);
  Button(audit,"Ouvrir le dossier des journaux","Consulter les détails des vérifications précédentes.",()=>Logs_Click(this,new RoutedEventArgs()));
  var update=Page("Mises à jour","Mises à jour","Rechercher une nouvelle version sur GitHub ou installer un paquet local ou via HTTPS.");
  Label(update,"Version installée : "+Updater.CurrentVersion);
  var startup=new CheckBox{Content=L.View("Vérifier les mises à jour au démarrage"),IsChecked=state.AutoCheckUpdates,Margin=new Thickness(3,10,0,10),ToolTip=L.View("Recherche en arrière-plan ; aucune installation sans confirmation.")};
  startup.Checked+=(s,e)=>{state.AutoCheckUpdates=true;Persist();};startup.Unchecked+=(s,e)=>{state.AutoCheckUpdates=false;Persist();};update.Children.Add(startup);
  Button(update,"Vérifier les mises à jour...","Rechercher sur GitHub ou contrôler un paquet de mise à jour.",()=>Update_Click(this,new RoutedEventArgs()),true);
  Label(update,"Dépôt : "+GitHubUpdates.Repository);
  var configureToken=Button(update,"Configurer l’accès GitHub","Enregistrer ou remplacer le jeton de lecture dans Windows.",()=>ConfigureGitHubToken(),true);
  var forgetToken=Button(update,"Supprimer le jeton GitHub","Supprimer le jeton enregistré sur ce PC.",()=>ForgetGitHubToken(),true);
  void ApplyAccess(){var saved=GitHubCredential.Exists();configureToken.Visibility=(repositoryAccess==RepositoryAccess.Restricted||(repositoryAccess==RepositoryAccess.Unknown&&saved))?Visibility.Visible:Visibility.Collapsed;forgetToken.Visibility=saved?Visibility.Visible:Visibility.Collapsed;}
  ApplyAccess();
  var updateTab=(TabItem)tabs.Items[tabs.Items.Count-1];
  using var probeCancellation=new CancellationTokenSource();
  bool probed=false;
  tabs.SelectionChanged+=async(s,e)=>{
   if(!ReferenceEquals(e.Source,tabs)||tabs.SelectedItem!=updateTab||probed)return;probed=true;
   try{var access=await GitHubUpdates.ProbeAccessAsync(probeCancellation.Token);if(probeCancellation.IsCancellationRequested)return;if(access!=RepositoryAccess.Unknown)repositoryAccess=access;ApplyAccess();}catch(OperationCanceledException){}
  };
  w.Closed+=(s,e)=>probeCancellation.Cancel();
  Button(update,"Ouvrir les Releases GitHub","Consulter les versions publiées.",()=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(GitHubUpdates.ReleasesPage){UseShellExecute=true});}catch{LocalizedMessage.Show("Impossible d’ouvrir GitHub.","GitHub");}});
  var help=Page("Aide","Aide","Description des fonctions et commandes de RomSelect.");
  BuildHelpPage(help);
  var about=Page("À propos","RomSelect 1.11","Gestionnaire de ROMs MAME pour Windows x64.");
  about.Children.Insert(0,new Image{Source=L.Logo,Width=88,Height=88,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,0,0,12)});
  Label(about,"Développeur : NCluber");
  Label(about,"Créé avec l’aide de l’intelligence artificielle ChatGPT (OpenAI).");
  Label(about,"© 2026 NCluber. Utilisation libre et gratuite. Revente et redistribution payante interdites.");
  Label(about,"Projet indépendant, sans affiliation avec MAME ou OpenAI. Les composants tiers conservent leurs licences.");
  Button(about,"https://github.com/NNCluber/RomSelect","Ouvrir le dépôt de code source sur GitHub.",()=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://github.com/NNCluber/RomSelect"){UseShellExecute=true});}catch(Exception ex){LocalizedMessage.Show(ex.Message,"RomSelect");}});
  Label(about,"RomSelect reste gratuit. Les contributions au développement sont facultatives.");
  Button(about,"Soutenir le développement sur Ko-fi","Ouvrir la page de soutien dans le navigateur.",()=>{try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://ko-fi.com/M6F12DAJCX"){UseShellExecute=true});}catch(Exception ex){LocalizedMessage.Show(ex.Message,"RomSelect");}});
  Label(about,"C# • .NET 8 • WPF • SQLite");
  Label(about,"Référentiel : "+catalog.Version);
  Label(about,"Données de RomSelect : "+Files.DataDir);
  tabs.SelectedIndex=0;w.ShowDialog();after?.Invoke();
 }
 TextBlock ChoiceText(string message){
  var t=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,14)};
  var lines=message.Split('\n');
  if(!lines.Any(line=>line.StartsWith("Valides : ")||new[]{"Valide","Invalide","Absente","Meilleur disponible","Indéterminé"}.Any(status=>line.EndsWith(": "+status,StringComparison.Ordinal)))){t.Text=L.Display(message);return t;}
  for(int i=0;i<lines.Length;i++){
   if(i>0)t.Inlines.Add(new System.Windows.Documents.LineBreak());
   var line=lines[i];
   var parts=line.StartsWith("Valides : ")?line.Split(" | "):new[]{line};
   for(int j=0;j<parts.Length;j++){
    if(j>0)t.Inlines.Add(new System.Windows.Documents.Run(" | "));
    var part=parts[j];string? color=null;
    if(part.StartsWith("Valides : ")||part.EndsWith(": Valide"))color="GoodText";
    else if(part.StartsWith("Invalides : ")||part.StartsWith("Absentes : ")||part.EndsWith(": Invalide")||part.EndsWith(": Absente"))color="BadText";
    else if(part.StartsWith("Meilleur disponible : ")||part.StartsWith("Indéterminées : ")||part.EndsWith(": Meilleur disponible")||part.EndsWith(": Indéterminé"))color="WarnText";
    var run=new System.Windows.Documents.Run(L.Display(part));if(color!=null)run.SetResourceReference(System.Windows.Documents.TextElement.ForegroundProperty,color);t.Inlines.Add(run);
   }
  }
  return t;
 }
 void AuditReport(AuditBatch batch,string title){
  var w=Dialog(L.Format(batch.Completed?"ZXPH0HPXZ terminé":"ZXPH0HPXZ interrompu",L.Display(title)),730,690);w.ResizeMode=ResizeMode.CanResize;w.MinHeight=420;w.MinWidth=570;
  var panel=new DockPanel{Margin=new Thickness(20)};
  var foot=new StackPanel();DockPanel.SetDock(foot,Dock.Bottom);panel.Children.Add(foot);
  foot.Children.Add(new TextBlock{Text=L.Display("Journal : "+batch.Log),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,8)});
  var log=new Button{Content=L.View("Ouvrir le journal"),Style=(Style)FindResource("Primary")};log.Click+=(s,e)=>OpenLog(batch.Log);foot.Children.Add(log);
  var folder=new Button{Content=L.View("Ouvrir le dossier des journaux")};folder.Click+=(s,e)=>OpenFolder(Files.LogDir);foot.Children.Add(folder);foot.Children.Add(new Button{Content=L.View("Fermer"),IsCancel=true});
  var content=new StackPanel();panel.Children.Add(new ScrollViewer{Content=L.View(content),VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
  TextBlock Text(string value,string resource="Ink",int size=14){var t=new TextBlock{Text=L.Display(value),FontSize=size,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,2,0,2)};t.SetResourceReference(TextBlock.ForegroundProperty,resource);return t;}
  content.Children.Add(Text((batch.Completed?"✓ Terminé":"⚠ Interrompu")+$" — {batch.Run.Done:N0}/{batch.Run.Total:N0} traitées",batch.Completed?"GoodText":"WarnText",19));
  content.Children.Add(Text($"MAME : {batch.Run.Live:N0} • Cache : {batch.Run.Cached:N0} • Sans lancement : {batch.Run.Skipped:N0}"));
  var counts=new WrapPanel{Margin=new Thickness(0,10,0,10)};
  foreach(var (label,count,color) in new[]{("Valides",batch.Run.Valid,"GoodText"),("Meilleur disponible",batch.Run.Warning,"WarnText"),("Invalides",batch.Run.Invalid,"BadText"),("Absentes",batch.Run.Missing,"BadText"),("Indéterminées",batch.Run.Unknown,"WarnText")}){
   var t=Text(label+" : "+count.ToString("N0"),color);t.FontWeight=FontWeights.SemiBold;t.Margin=new Thickness(0,3,15,3);counts.Children.Add(t);
  }
  content.Children.Add(counts);content.Children.Add(Text("Temps écoulé : "+AuditRun.Duration(batch.Run.Elapsed.TotalSeconds)));
  content.Children.Add(Text(batch.Completed?"Résultats enregistrés.":"Résultats partiels enregistrés ; les jeux restants n’ont pas été audités.",batch.Completed?"GoodText":"WarnText"));
  content.Children.Add(new Separator{Margin=new Thickness(0,10,0,8)});
  foreach(var r in batch.Results.Take(100)){var color=r.Status=="Valide"?"GoodText":r.Status=="Invalide"||r.Status=="Absente"?"BadText":"WarnText";content.Children.Add(Text(r.Id+" : "+r.Status,color));}
  if(batch.Results.Count>100)content.Children.Add(Text($"… {batch.Results.Count-100:N0} autres résultats dans le journal.","Muted"));
  w.Content=L.View(panel);w.ShowDialog();
 }
}
