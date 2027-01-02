using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
namespace RomSelect;

public partial class MainWindow : Window {
 State state=new();CatalogData catalog=new();GenreCatalog genreCatalog=new("—","",new(StringComparer.OrdinalIgnoreCase));Dictionary<string,Meta> index=new(StringComparer.OrdinalIgnoreCase);
 Dictionary<string,AuditEntry> audits=new(StringComparer.OrdinalIgnoreCase); List<RomRow> rows=[]; ICollectionView? view; CancellationTokenSource? cts; bool ready=false,bulk=false; DispatcherTimer saveTimer=new(){Interval=TimeSpan.FromMilliseconds(450)};
 public MainWindow(){
  InitializeComponent();
  try{state=Files.LoadState();catalog=Files.LoadCatalog();index=Files.Index(catalog);genreCatalog=GenreCatalog.Load();audits=AuditCache.Load();}
  catch(Exception ex){LocalizedMessage.Show("Impossible de charger les données : "+ex.Message,"RomSelect",MessageBoxButton.OK,MessageBoxImage.Error);throw;}
  PlatformFilter.ItemsSource=new[]{"Tous","Neo Geo","MAME / autre","Inconnu"};PlatformFilter.SelectedIndex=0;
  TypeFilter.ItemsSource=new[]{"Tous","Machine / jeu","Clone","BIOS","Périphérique","Non identifié"};TypeFilter.SelectedIndex=0;
  StatusFilter.ItemsSource=new[]{"Tous","Bonne","Imparfaite","Préliminaire","Inconnue"};StatusFilter.SelectedIndex=0;
  PresenceFilter.ItemsSource=new[]{"Tous","Présent","Absent","Historique","Importé"};PresenceFilter.SelectedIndex=0;
  ExportFilter.ItemsSource=new[]{"Tous","Déjà présent","Non exporté","Remplacement forcé","Autre format présent","Non configuré","Dossier absent"};ExportFilter.SelectedIndex=0;AuditFilter.ItemsSource=new[]{"Tous","Valide","Meilleur disponible","Invalide","Absente","Indéterminé","Non vérifiée"};AuditFilter.SelectedIndex=0;
  saveTimer.Tick+=(s,e)=>{saveTimer.Stop();Persist();};
  state.AuditMode=state.AuditMode=="none"?"none":"all";ready=true;UpdateAuditOptions();Theme();Rebuild();Paths();
  Loaded+=async(s,e)=>{
   try {
   bool wasConfigured=state.WizardDone||state.Source!=""||state.Destination!=""||state.MameFolder!="";
   if(!wasConfigured){await Wizard();return;}
   if(Directory.Exists(state.Source)){
    int choice=Choice("Dossier source trouvé",state.Source+"\n\nConserver ce dossier et actualiser le catalogue ?",["Conserver et scanner","Conserver sans scanner","Choisir un autre dossier"]);
    if(choice==0)await Scan();else if(choice==2&&ChooseSource())await Scan();
   }else if(Choice("Dossier source indisponible",state.Source+"\nLe catalogue et les sélections sont conservés.",["Choisir un dossier","Ignorer"])==0&&ChooseSource())await Scan();
   } finally { _=StartupUpdateCheckAsync(); }
  };
  Closed+=(s,e)=>startupUpdateCancellation.Cancel();
  Closing+=(s,e)=>{if(cts!=null){if(LocalizedMessage.Show("Une opération est en cours. L'annuler ?","RomSelect",MessageBoxButton.YesNo)!=MessageBoxResult.Yes){e.Cancel=true;return;}cts.Cancel();e.Cancel=true;return;}saveTimer.Stop();Persist();};
 }
 void Persist(){try{Files.SaveState(state);}catch(Exception ex){Footer.Text=L.Display("Erreur de sauvegarde : "+ex.Message);}}
 void ScheduleSave(){saveTimer.Stop();saveTimer.Start();}
 void Rebuild(){
  rows=state.Inventory.Select(e=>{var id=Files.Id(e.File);var meta=index.GetValueOrDefault(id);return new RomRow(e,meta,genreCatalog.Resolve(id,meta,index));}).ToList();
  UpdateGenreFilters();
  foreach(var r in rows)r.PropertyChanged+=RowChanged;
  view=CollectionViewSource.GetDefaultView(rows);view.Filter=Matches;RomsGrid.ItemsSource=view;RomsGrid.UnselectAll();RefreshRows(); Detail(null);
 }
 void RowChanged(object? sender,PropertyChangedEventArgs e){if(bulk||e.PropertyName!=nameof(RomRow.Selected))return;Counts();ScheduleSave();if(SelectedOnly.IsChecked==true)Dispatcher.BeginInvoke(new Action(()=>{view?.Refresh();Counts();}),DispatcherPriority.Background);}
 bool Matches(object item){
  if(item is not RomRow r)return true;
  var q=SearchBox.Text.Trim();if(q!=""&&!new[]{r.Title,r.File,r.Manufacturer,r.Parent,L.Display(r.Genre),L.Display(r.Subgenre)}.Any(a=>a.Contains(q,StringComparison.OrdinalIgnoreCase)))return false;
  if(ArcadeOnly.IsChecked==true&&!r.IsArcade)return false;
  var genre=GenreFilter.SelectedItem as string??"Tous";if(genre!="Tous"&&r.Genre!=genre)return false;
  var subgenre=SubgenreFilter.SelectedItem as string??"Tous";if(subgenre!="Tous"&&r.Subgenre!=subgenre)return false;
  var t=TypeFilter.SelectedItem as string??"Tous";if(t!="Tous"&&r.Kind!=t)return false;
  var s=StatusFilter.SelectedItem as string??"Tous";if(s!="Tous"&&r.Status!=s)return false;
  var p=PresenceFilter.SelectedItem as string??"Tous";if(p!="Tous"&&r.Presence!=p)return false;
  var platform=PlatformFilter.SelectedItem as string??"Tous";if(platform!="Tous"&&r.Platform!=platform)return false;
  if(YearFilter.Text.Trim()!=""&&!r.Year.Contains(YearFilter.Text.Trim(),StringComparison.OrdinalIgnoreCase))return false;
  if(SelectedOnly.IsChecked==true&&!r.Selected)return false;
  var export=ExportFilter.SelectedItem as string??"Tous";if(export!="Tous"&&r.ExportState!=export)return false;
  var audit=AuditFilter.SelectedItem as string??"Tous";if(audit!="Tous"&&r.AuditSource!=audit&&!r.AuditSource.StartsWith(audit+" (",StringComparison.Ordinal))return false;
  if(HideAux.IsChecked==true&&(r.Kind=="BIOS"||r.Kind=="Périphérique"))return false;
  return true;
 }
 void Counts(){TotalCount.Text=L.Display(rows.Count.ToString("N0"));IdentifiedCount.Text=L.Display(rows.Count(x=>x.Meta!=null).ToString("N0"));SelectedCount.Text=L.Display(rows.Count(x=>x.Selected).ToString("N0"));VisibleCount.Text=L.Display((view?.Cast<object>().Count()??0).ToString("N0"));CatalogBadge.Text=L.Display("Référentiel "+catalog.Version);}
 void UpdateGenreFilters(){
  bool prior=ready;ready=false;
  try{var selected=GenreFilter.SelectedItem as string??"Tous";var choices=new[]{"Tous"}.Concat(rows.Select(r=>r.Genre).Distinct().OrderBy(x=>L.Display(x),StringComparer.CurrentCultureIgnoreCase)).ToArray();
   GenreFilter.ItemsSource=choices;GenreFilter.SelectedItem=choices.Contains(selected)?selected:"Tous";UpdateSubgenres();
  }finally{ready=prior;}
 }
 void UpdateSubgenres(){
  bool prior=ready;ready=false;
  try{var selected=SubgenreFilter.SelectedItem as string??"Tous";var genre=GenreFilter.SelectedItem as string??"Tous";var choices=new[]{"Tous"}.Concat(rows.Where(r=>genre=="Tous"||r.Genre==genre).Select(r=>r.Subgenre).Distinct().OrderBy(x=>L.Display(x),StringComparer.CurrentCultureIgnoreCase)).ToArray();SubgenreFilter.ItemsSource=choices;SubgenreFilter.SelectedItem=choices.Contains(selected)?selected:"Tous";}
  finally{ready=prior;}
 }
 void GenreFilter_Changed(object sender,RoutedEventArgs e){if(!ready)return;UpdateSubgenres();Filter_Changed(sender,e);}
 async void UpdateGenres_Click(object sender,RoutedEventArgs e){
  if(cts!=null)return;
  var choice=Choice("Référentiel des genres",L.Display("Source")+" : "+L.Display(genreCatalog.Source)+"\n"+L.Display("Version des catégories : ")+genreCatalog.Version+"\n"+L.Display("Les catégories sont indépendantes du référentiel MAME. La source ROM et les exports ne seront pas modifiés."),["Télécharger les catégories","Importer un fichier catver.ini","Revenir au référentiel intégré","Annuler"]);
  if(choice<0||choice==3)return;
  string? file=null;
  if(choice==1){var d=new OpenFileDialog{Title=L.Display("Importer un fichier catver.ini"),Filter="INI (*.ini)|*.ini",CheckFileExists=true};if(d.ShowDialog()!=true)return;file=d.FileName;}
  if(choice==2&&LocalizedMessage.Show("Restaurer le référentiel de genres intégré ?","Référentiel des genres",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  await Busy("Actualisation des genres...",async token=>{
   GenreCatalog updated;
   if(choice==0)updated=await GenreCatalog.Download(token);
   else if(choice==1)updated=await Task.Run(()=>GenreCatalog.Import(file!),token);
   else {using var builtIn=typeof(GenreCatalog).Assembly.GetManifestResourceStream("RomSelect.genres.tsv.gz")!;updated=GenreCatalog.Read(builtIn);}
   token.ThrowIfCancellationRequested();
   if(choice==2){if(File.Exists(GenreCatalog.CachePath))File.Delete(GenreCatalog.CachePath);}else updated.Save();
   genreCatalog=updated;Rebuild();Footer.Text=L.Display("✓ Référentiel des genres actualisé : ")+updated.Entries.Count.ToString("N0");
   Footer.SetResourceReference(TextBlock.ForegroundProperty,"GoodText");
  });
 }
 void Filter_Changed(object sender,RoutedEventArgs e){if(!ready)return;RomsGrid.UnselectAll();view?.Refresh();Counts();}
 void SelectVisible_Click(object sender,RoutedEventArgs e)=>SetVisible(true);
 void UnselectVisible_Click(object sender,RoutedEventArgs e)=>SetVisible(false);
 void SetVisible(bool value){if(cts!=null||view==null)return;var list=view.Cast<RomRow>().ToArray();if(list.Length>2000&&LocalizedMessage.Show(L.Format(value?"Cocher ZXPH0HPXZ lignes filtrées ?":"Décocher ZXPH0HPXZ lignes filtrées ?",list.Length.ToString("N0")),"RomSelect",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
  bulk=true;try{foreach(var r in list){if(value&&r.AlreadyExported)continue;if(!value)r.Entry.ForceReplace=false;r.Selected=value;}}finally{bulk=false;}RefreshRows();ScheduleSave();
 }
 void Paths(){Footer.SetResourceReference(TextBlock.ForegroundProperty,"Muted");SourceBox.Text=state.Source;DestinationBox.Text=state.Destination;bool available=Directory.Exists(state.Source);SourceStatus.Text=L.Display(available?"Disponible":"Hors ligne");SourceStatus.Foreground=Brush(available?(state.Dark?"#79DCA4":"#16774B"):(state.Dark?"#F4C77F":"#98631D"));Footer.Text=L.Display(available?(state.LastScan==""?"Catalogue historique • scanner pour confirmer les fichiers.":"Dernier scan : "+state.LastScan):"Source indisponible : catalogue et sélections conservés. Les copies sont désactivées.");}
 static SolidColorBrush Brush(string hex)=>new((Color)ColorConverter.ConvertFromString(hex));
 void Theme(){
  var palette=state.Dark?new Dictionary<string,string>{{"Background","#131C29"},{"Surface","#202C3D"},{"Ink","#E9EFF8"},{"Muted","#A9B8CE"},{"Line","#38495E"},{"Accent","#147D80"},{"AccentText","#7AE2DD"},{"GoodText","#79DCA4"},{"WarnText","#F4C77F"},{"BadText","#FFAAAA"},{"AccentSoft","#173D41"},{"Header","#2A384A"},{"Alt","#243246"},{"Selection","#315A65"}}:
   new Dictionary<string,string>{{"Background","#F4F6FA"},{"Surface","#FFFFFF"},{"Ink","#1C293B"},{"Muted","#62728A"},{"Line","#DCE3ED"},{"Accent","#146C73"},{"AccentText","#146C73"},{"GoodText","#16774B"},{"WarnText","#98631D"},{"BadText","#B42318"},{"AccentSoft","#E2F2F0"},{"Header","#E8EDF4"},{"Alt","#F7F9FC"},{"Selection","#D7EFEB"}};
  foreach(var p in palette)Application.Current.Resources[p.Key]=Brush(p.Value);
 }
 void Theme_Click(object sender,RoutedEventArgs e){state.Dark=!state.Dark;Theme();Paths();ScheduleSave();}
 static string? PickFolder(string title,string current){
  var d=new OpenFolderDialog{Title=L.Display(title),Multiselect=false};if(Directory.Exists(current))d.InitialDirectory=current;
  return d.ShowDialog()==true?d.FolderName:null;
 }
 bool ChooseSource(){var p=PickFolder("Sélectionner le dossier contenant les ROMs et BIOS",state.Source);if(p==null)return false;state.Source=p;Paths();RefreshRows();Persist();return true;}
 async void Source_Click(object sender,RoutedEventArgs e){if(cts!=null)return;if(ChooseSource()&&LocalizedMessage.Show("Scanner ce dossier maintenant ?","RomSelect",MessageBoxButton.YesNo)==MessageBoxResult.Yes)await Scan();}
 void Destination_Click(object sender,RoutedEventArgs e){if(cts!=null)return;ChooseExport();}
 async void Scan_Click(object sender,RoutedEventArgs e)=>await Scan();
 async Task Scan(){
  if(cts!=null)return;
  if(!Directory.Exists(state.Source)){if(LocalizedMessage.Show("Dossier source indisponible. Choisir un autre dossier ?\nNon : garder le catalogue.","RomSelect",MessageBoxButton.YesNo)!=MessageBoxResult.Yes||!ChooseSource())return;}
  var old=state.Inventory;string path=state.Source;
  await Busy("Scan du dossier source...",async token=>{
   var results=await Task.Run(()=>Files.Scan(path,old),token);token.ThrowIfCancellationRequested();
   state.Inventory=results;state.LastScan=DateTime.Now.ToString("dd.MM.yyyy HH:mm");state.Initialized=true;Rebuild();Paths();Persist();Footer.Foreground=Brush(state.Dark?"#79DCA4":"#16774B");Footer.Text=L.Display($"✓ Scan terminé — RomSelect prêt : {results.Count(x=>x.Presence=="Présent"):N0} archives présentes, {results.Count(x=>x.Presence=="Absent"):N0} absentes (historique conservé).");
  });
 }
 async void Import_Click(object sender,RoutedEventArgs e){
  if(cts!=null)return;var d=new OpenFileDialog{Title=L.Display("Importer une liste ou un catalogue"),Filter=L.Display("Listes et catalogues (*.txt;*.xlsx)|*.txt;*.xlsx|Fichier texte (*.txt)|*.txt|Excel (*.xlsx)|*.xlsx"),CheckFileExists=true};
  if(d.ShowDialog()!=true)return;
  await Busy("Import du catalogue...",async token=>{
   var newItems=await Task.Run(()=>Files.Import(d.FileName),token);if(newItems.Count==0)throw new IOException("Aucune ROM .zip ou .7z reconnue.");
   var map=state.Inventory.ToDictionary(x=>x.File,StringComparer.OrdinalIgnoreCase);int added=0;
   foreach(var a in newItems){if(map.TryGetValue(a.File,out var old)){if(a.Selected)old.Selected=true;}else{map[a.File]=a;added++;}}
   state.Inventory=map.Values.ToList();Rebuild();Persist();Footer.Text=L.Display($"Import : {newItems.Count:N0} noms, {added:N0} nouveaux. Aucun fichier ROM modifié.");
  });
 }
 void OpenSource_Click(object sender,RoutedEventArgs e)=>OpenFolder(state.Source);
 void OpenDestination_Click(object sender,RoutedEventArgs e)=>OpenFolder(state.Destination);
 void Logs_Click(object sender,RoutedEventArgs e){Directory.CreateDirectory(Files.LogDir);OpenFolder(Files.LogDir);}
 void OpenFolder(string p){if(!Directory.Exists(p)){LocalizedMessage.Show("Dossier indisponible : "+p,"RomSelect");return;}Process.Start(new ProcessStartInfo("explorer.exe"){UseShellExecute=true,Arguments="\""+p+"\""});}
 void Grid_SelectionChanged(object sender,SelectionChangedEventArgs e){if(ready)Detail(RomsGrid.SelectedItem as RomRow);}
 void Detail(RomRow? r){
  DetailTitle.Text=r?.Title??L.Display("Sélectionne une ligne");DetailFile.Text=r?.File??"";
  DetailStatus.Text=L.Display(r==null?"Émulation":r.Status);
  DetailMeta.Text=L.Display(r==null?"":$"Année : {r.Year}\nFabricant : {r.Manufacturer}\nType : {r.Kind}\nSystème : {r.Platform}\nParent : {(r.Parent==""?"—":r.Parent)}\nRéférentiel : {r.Version}\nPrésence source : {r.Presence}\nÉtat export : {r.ExportState}\nAudit source : {r.AuditSource}\nAudit destination : {r.AuditDestination}");
  if(r!=null)DetailMeta.Text+="\n"+L.Display("Genre")+" : "+L.Display(r.Genre)+"\n"+L.Display("Sous-genre")+" : "+L.Display(r.Subgenre)+"\n"+L.Display("Arcade")+" : "+L.Display(r.IsArcade?"Oui":"Non ou non classé");
  var m=r?.Meta;DetailDeps.Text=L.Display(m==null?"—":(m.Deps.Length==0?"Aucune dépendance externe déclarée.":string.Join("\n",m.Deps.Select(x=>x+"  ·  "+L.Display(index.GetValueOrDefault(x)?.Kind??"Dépendance"))))+(m.Disks.Length>0?"\nCHD : "+string.Join(", ",m.Disks.Select(x=>x.Split('|')[0])):""));
  DetailNotes.Text=L.Display(m==null?"Aucune métadonnée officielle pour ce nom.":$"{(m.Emulation==""?"": "Pilote : "+m.Emulation+"\n")}{(m.Notes==""?"Aucune limite spécifique déclarée.":m.Notes)}{(m.Version!=catalog.Version?"\nRéférence historique : vérifier le ROMset actuel.":"")}"); 
 }
 void HelpStatus_Click(object sender,RoutedEventArgs e)=>LocalizedMessage.Show("Bonne : émulation fonctionnelle selon MAME.\n\nImparfaite : certaines fonctionnalités (son, vidéo, protection…) ne sont pas totalement émulées. Souvent jouable.\n\nPréliminaire : lacunes importantes ou pilote incomplet ; peut démarrer mais être partiellement jouable ou ne pas fonctionner.\n\nInconnue : aucune information de référence.\n\nCes statuts ne garantissent ni l’intégrité des archives ni les performances. MAME -verifyroms contrôle les archives, pas la jouabilité.\n\nMeilleur disponible : MAME accepte le meilleur jeu de données connu malgré des éléments non parfaits (dump douteux ou non disponible). Ce résultat est différent d’une ROM invalide.\n\nValide : audit réussi. Invalide : données manquantes ou incorrectes. Indéterminé : résultat non concluant.","Statuts MAME",MessageBoxButton.OK,MessageBoxImage.Information);
 async Task Busy(string label,Func<CancellationToken,Task> action){
  if(cts!=null)return;cts=new();CancelButton.IsEnabled=true;Progress.Value=0;Progress.IsIndeterminate=true;Footer.SetResourceReference(TextBlock.ForegroundProperty,"Ink");Footer.Text=L.Format("En cours • ZXPH0HPXZ",L.Display(label));
  try{await action(cts.Token);}
  catch(OperationCanceledException){Footer.Text=L.Display("Opération annulée.");}
  catch(Exception ex){Footer.Foreground=Brush(state.Dark?"#FFAAAA":"#B42318");Footer.Text=L.Display("Erreur : "+ex.Message);LocalizedMessage.Show(ex.Message,"RomSelect",MessageBoxButton.OK,MessageBoxImage.Error);}
  finally{cts.Dispose();cts=null;CancelButton.IsEnabled=false;Progress.IsIndeterminate=false;Progress.Value=0;}
 }
 void Cancel_Click(object sender,RoutedEventArgs e){if(cts==null)return;cts.Cancel();CancelButton.IsEnabled=false;AuditCancelButton.IsEnabled=false;Footer.Text=L.Display("Interruption demandée…");}
 Window Dialog(string title,double width=650,double height=AutoHeight){
  var w=new Window{Title=L.Display(title),Owner=this,Width=width,WindowStartupLocation=WindowStartupLocation.CenterOwner,FontFamily=FontFamily,FontSize=14,Icon=Icon,ResizeMode=ResizeMode.NoResize};
  w.SetResourceReference(Window.BackgroundProperty,"Background");w.SetResourceReference(Window.ForegroundProperty,"Ink");
  if(height==AutoHeight)w.SizeToContent=SizeToContent.Height;else w.Height=height;
  L.Direction(w);return w;
 }
 const double AutoHeight=-1;
 int Choice(string title,string message,string[] labels,string log=""){
  var w=Dialog(title);var panel=new StackPanel{Margin=new Thickness(20)};panel.Children.Add(new ScrollViewer{MaxHeight=420,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=L.View(ChoiceText(message))});
  int result=-1;for(int i=0;i<labels.Length;i++){int n=i;var b=new Button{Content=L.View(labels[i])};if(i==0)b.Style=(Style)FindResource("Primary");b.Click+=(s,e)=>{result=n;w.Close();};panel.Children.Add(b);}if(log!=""){var b=new Button{Content=L.View("Ouvrir le journal")};b.Click+=(s,e)=>OpenLog(log);panel.Children.Add(b);}w.Content=L.View(panel);w.ShowDialog();return result;
 }
 string DefaultExport=>Path.Combine(AppContext.BaseDirectory,"Export");
 string DefaultNeo=>Path.Combine(state.Destination==""?DefaultExport:state.Destination,"NeoGeo");
 bool ChooseExport(){
  var old=state.Destination;int c=Choice("Dossier d’export","Emplacement proposé :\n"+DefaultExport+"\n\nLe dossier sera créé seulement au moment de la copie.",["Utiliser ce dossier","Choisir un autre dossier","Ignorer"]);
  if(c==0)state.Destination=DefaultExport;else if(c==1){var f=PickFolder("Dossier de destination",state.Destination);if(f==null)return false;state.Destination=f;}else return false;
  if(!string.Equals(old,state.Destination,StringComparison.OrdinalIgnoreCase))foreach(var x in state.Inventory)x.ForceReplace=false;Paths();RefreshRows();Persist();return true;
 }
 bool ChooseNeo(){
  var old=state.NeoDestination;var suggestion=old==""?DefaultNeo:old;
  int c=Choice("Destination Neo Geo","Les jeux Neo Geo et leurs dépendances seront copiés séparément.\n\n"+suggestion,["Utiliser ce dossier","Choisir un autre dossier","Annuler"]);
  if(c==0)state.NeoDestination=suggestion;else if(c==1){var f=PickFolder("Dossier Neo Geo",suggestion);if(f==null)return false;state.NeoDestination=f;}else return false;if(!string.Equals(old,state.NeoDestination,StringComparison.OrdinalIgnoreCase))foreach(var x in state.Inventory.Where(x=>Exporter.NeoGame(index.GetValueOrDefault(Files.Id(x.File)))))x.ForceReplace=false;RefreshRows();Persist();return true;
 }
 void NeoFolder_Click(object sender,RoutedEventArgs e){if(cts==null)ChooseNeo();}
 async void Wizard_Click(object sender,RoutedEventArgs e){if(cts==null)await Wizard();}
 async Task Wizard(){
  if(Choice("Configuration • 1/3","Choisis le dossier contenant les ROMs et BIOS.\n"+(state.Source==""?"Aucun dossier renseigné.":state.Source),["Choisir le dossier source","Continuer / ignorer"])==0)ChooseSource();
  if(Choice("Configuration • 2/3","Choisis le dossier d'export.\n"+(state.Destination==""?"Aucun dossier renseigné.":state.Destination),["Configurer l’export","Continuer / ignorer"])==0)ChooseExport();
  int m=Choice("Configuration • 3/3","MAME local permet de vérifier les ROMs et actualiser le référentiel.\n"+(MameTools.Find(state.MameFolder)??"Aucun exécutable détecté."),["Choisir un MAME existant","Télécharger MAME officiel portable","Continuer / ignorer"]);
  if(m==0){var f=PickFolder("Dossier contenant mame.exe",state.MameFolder);if(f!=null){state.MameFolder=f;RefreshRows();}}else if(m==1)await DownloadMame(catalog.Version);
  state.WizardDone=true;Persist();Paths();if(Directory.Exists(state.Source))await Scan();
 }
 void ReportDialog(string title,string summary,string log,bool success){
  var w=Dialog(title);var p=new StackPanel{Margin=new Thickness(20)};
  p.Children.Add(new TextBlock{Text=L.Display(summary),FontSize=16,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Foreground=Brush(success?(state.Dark?"#79DCA4":"#16774B"):(state.Dark?"#F4C77F":"#98631D"))});
  p.Children.Add(new TextBlock{Text=L.Display("Journal : "+log),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,14,0,8)});
  var b=new Button{Content=L.View("Ouvrir le journal"),Style=(Style)FindResource("Primary")};b.Click+=(s,e)=>OpenLog(log);p.Children.Add(b);
  var folder=new Button{Content=L.View("Ouvrir le dossier des journaux")};folder.Click+=(s,e)=>OpenFolder(Files.LogDir);p.Children.Add(folder);
  var close=new Button{Content=L.View("Fermer"),IsCancel=true};p.Children.Add(close);w.Content=L.View(p);w.ShowDialog();
 }
 void OpenLog(string log){try{Process.Start(new ProcessStartInfo(log){UseShellExecute=true});}catch(Exception ex){LocalizedMessage.Show(ex.Message,"Journal");}}
 async Task<string> MameVersion(string exe,CancellationToken token){using var timeout=CancellationTokenSource.CreateLinkedTokenSource(token);timeout.CancelAfter(TimeSpan.FromSeconds(15));try{return await MameTools.VersionAsync(exe,timeout.Token);}catch(OperationCanceledException) when(!token.IsCancellationRequested){return "Inconnue";}}
 async void Export_Click(object sender,RoutedEventArgs e){
  if(cts!=null)return;if(!state.Inventory.Any(x=>x.Selected)){LocalizedMessage.Show("Sélectionne au moins une ROM.","RomSelect");return;}
  var src=state.Source;if(!Directory.Exists(src)){LocalizedMessage.Show("La source est hors ligne.","RomSelect");return;}if(state.Destination==""&&!ChooseExport())return;var dest=state.Destination;
  var selected=state.Inventory.Where(x=>x.Selected).Select(x=>new InventoryEntry{File=x.File,Selected=true,ForceReplace=x.ForceReplace,Presence=x.Presence,Bytes=x.Bytes}).ToList();
  var neoGames=selected.Where(x=>Exporter.NeoGame(index.GetValueOrDefault(Files.Id(x.File)))).ToList();string neo="";
  if(neoGames.Count>0){
   var names=string.Join("\n",neoGames.Take(10).Select(x=>index[Files.Id(x.File)].Title));if(neoGames.Count>10)names+="\n…";
   int v=Choice("Jeux Neo Geo détectés",$"{neoGames.Count:N0} jeu(x) Neo Geo sélectionné(s) :\n{names}\n\nUn émulateur Neo Geo dédié peut utiliser une destination distincte.",["Garder et exporter séparément","Exclure de cet export","Annuler"]);
   if(v==0){var oldNeo=DestinationFor(Files.Id(neoGames[0].File));if(!ChooseNeo())return;neo=state.NeoDestination;if(!string.Equals(oldNeo,neo,StringComparison.OrdinalIgnoreCase)&&neoGames.Any(x=>x.ForceReplace)){LocalizedMessage.Show("La destination Neo Geo a changé. Resélectionne les jeux à remplacer dans le nouveau dossier.","RomSelect");return;}}else if(v==1){selected=selected.Except(neoGames).ToList();}else return;
  }
  if(selected.Count==0){Footer.Text=L.Display("Aucun jeu à exporter après exclusion.");return;}
  ExportPlan? plan=null;bool preflightComplete=false;var checks=new List<AuditResult>();string preLog="";AuditBatch? batch=null;
  await Busy("Résolution des dépendances...",async token=>{
   plan=await Task.Run(()=>Exporter.Build(src,dest,selected,index,catalog.Version,neo),token);
   var impacted=(state.AuditMode=="none"?Enumerable.Empty<string>():plan.Roots.Select(x=>x.Id)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
   if(state.AuditMode=="none")plan.Notes.Add("Pré-audit désactivé par configuration.");
   var exe=MameTools.Find(state.MameFolder);
   if(impacted.Count==0){preflightComplete=true;return;}
   if(exe==null||await MameVersion(exe,token)!=catalog.Version){plan.Notes.Add("Pré-audit non exécuté : MAME local absent ou de version différente du référentiel.");if(Choice("Pré-audit indisponible",plan.Notes.Last(),["Annuler l’export","Continuer sans audit"])!=1)return;preflightComplete=true;return;}
   if(!ConfirmLargeAudit(selected.Count,impacted.Count,exe,catalog.Version,"Pré-audit automatique",false))return;
   var force=selected.Where(x=>x.ForceReplace).Select(x=>Files.Id(x.File)).ToHashSet(StringComparer.OrdinalIgnoreCase);
   batch=await RunAuditBatch(exe,catalog.Version,impacted.Select(id=>(id,path:src)).ToList(),id=>!force.Contains(id),"Pré-audit avant export","preaudit",token);
   checks=batch.Results;preLog=batch.Log;preflightComplete=batch.Completed;
  });
  RefreshRows();if(batch!=null&&!batch.Completed){FinishAudit(batch,"Pré-audit avant export",true);return;}if(plan==null||!preflightComplete)return;
  if(batch!=null)FinishAudit(batch,"Pré-audit avant export",false);
  if(checks.Count>0){
   var bad=checks.Where(x=>x.Status!="Valide"&&x.Status!="Meilleur disponible").Select(x=>x.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
   var summary=string.Join("\n",checks.Take(15).Select(x=>x.Id+" : "+x.Status))+(checks.Count>15?"\n…":"");
   int choice=Choice("Pré-audit MAME • source",$"{batch?.Run.Summary??checks.Count.ToString()+" ROM(s) traitées"} avant export.\n{summary}\n\nUn audit source valide ne garantit pas l'intégrité de la destination.\nJournal : "+preLog,bad.Count>0?["Exclure les ROMs non validées","Conserver toute la sélection","Annuler"]:["Continuer vers la prévisualisation","Annuler"],preLog);
   if(choice<0||(bad.Count>0&&choice==2)||(bad.Count==0&&choice!=0))return;
   if(bad.Count>0&&choice==0){selected=selected.Where(x=>!bad.Contains(Files.Id(x.File))).ToList();if(selected.Count==0){Footer.Text=L.Display("Aucune ROM restante à exporter.");return;}ExportPlan? revised=null;await Busy("Recalcul des dépendances...",async token=>{revised=await Task.Run(()=>Exporter.Build(src,dest,selected,index,catalog.Version,neo),token);});if(revised==null)return;plan=revised;}
   foreach(var item in plan.Items){var a=item.Owners.Select(id=>checks.FirstOrDefault(x=>x.Id==id)?.Status).ToArray();item.Audit=string.Join(", ",a.Where(s=>s!=null).Distinct());if(item.Audit=="")item.Audit="Non vérifiée";if(item.Missing){if(a.All(s=>s=="Valide"||s=="Meilleur disponible"))item.State="Source validée • à confirmer";else if(a.Any(s=>s=="Invalide"))item.State="Audit source invalide";}}
  }
  Footer.Text=L.Display("Plan d'export préparé.");if(!ShowPlan(plan,dest))return;
  var replace=plan.Items.Where(x=>x.Replace).ToList();
  if(replace.Count>0){var shared=replace.Where(x=>x.SharedWith!="").ToList();var info=string.Join("\n",replace.Take(40).Select(x=>Path.Combine(x.Destination,x.Relative)+(x.SharedWith!=""?" • partagé / à protéger : "+x.SharedWith:"")));
   if(Choice("Confirmer le remplacement",$"{replace.Count} fichier(s) existant(s) peuvent être remplacés. {shared.Count} dépendance(s) potentiellement partagée(s).\nSeuls les fichiers différents seront remplacés ; l'ancien fichier sera sauvegardé en .bak dans la destination.\n"+info+(replace.Count>40?"\n…":""),["Annuler","Confirmer les remplacements"])!=1)return;}

  await Busy("Copie des ROMs...",async token=>{
   var progress=new Progress<(int done,int total,string message)>(p=>{Progress.IsIndeterminate=false;Progress.Value=p.total==0?0:p.done*100.0/p.total;Footer.Text=L.Display(p.message);});
   var result=await Exporter.CopyAsync(plan,progress,token);if(result.Success){bulk=true;try{foreach(var r in rows.Where(r=>plan.Roots.Any(x=>x.File.Equals(r.File,StringComparison.OrdinalIgnoreCase)))){r.Entry.ForceReplace=false;r.Selected=false;}}finally{bulk=false;}Persist();}RefreshRows();Footer.Foreground=Brush(result.Success?(state.Dark?"#79DCA4":"#16774B"):(state.Dark?"#F4C77F":"#98631D"));Footer.Text=L.Display((result.Success?"✓ ":"")+result.Summary);ReportDialog("Export RomSelect",result.Summary,result.Log,result.Success);
  });
 }
 bool ShowPlan(ExportPlan plan,string dest){
  var w=new Window{Title=L.Display("Prévisualisation • export RomSelect"),Owner=this,Width=930,Height=610,MinWidth=700,MinHeight=450,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=Brush(state.Dark?"#131C29":"#F4F6FA"),FontFamily=FontFamily,Foreground=Brush(state.Dark?"#E9EFF8":"#1C293B"),Icon=Icon};
  var grid=new Grid{Margin=new Thickness(18)};grid.RowDefinitions.Add(new(){Height=GridLength.Auto});grid.RowDefinitions.Add(new(){Height=new GridLength(1,GridUnitType.Star)});grid.RowDefinitions.Add(new(){Height=GridLength.Auto});grid.RowDefinitions.Add(new(){Height=GridLength.Auto});
  long free=-1;try{var root=Path.GetPathRoot(Path.GetFullPath(dest));if(root!=null)free=new DriveInfo(root).AvailableFreeSpace;}catch{}
  bool enough=true;foreach(var group in plan.Items.Where(x=>x.State=="À copier"||x.Replace).GroupBy(x=>Path.GetPathRoot(x.Destination),StringComparer.OrdinalIgnoreCase)){try{if(new DriveInfo(group.Key!).AvailableFreeSpace<group.Sum(x=>x.Bytes))enough=false;}catch{}}
  var pending=plan.Items.Count(x=>x.State=="À copier"||x.Replace);var issues=plan.Items.Count(x=>x.Missing);var audited=plan.Items.Count(x=>x.Type=="Sélection"&&x.Audit!="Non vérifiée");
  var summary=new TextBlock{FontSize=16,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap,Text=L.Display($"{plan.Selected:N0} sélectionnées   •   {pending:N0} fichiers à copier ({Files.Size(plan.Bytes)})   •   {issues:N0} archives externes absentes / à vérifier • {audited:N0} jeux avec résultat d’audit\nDestinations : "+string.Join("\n",plan.Items.GroupBy(x=>x.Destination).Select(g=>g.Key+" • "+g.Count()+" fichiers • "+Files.Size(g.Where(x=>x.State=="À copier"||x.Replace).Sum(x=>x.Bytes)))))};grid.Children.Add(summary);
  var table=new DataGrid{ItemsSource=plan.Items,AutoGenerateColumns=false,IsReadOnly=true,CanUserAddRows=false,Margin=new Thickness(0,13,0,10)};
  void Col(string header,string bind,double width){table.Columns.Add(new DataGridTextColumn{Header=L.View(header),Binding=new Binding(bind){Converter=bind is "Type" or "State" or "Audit"?new StatusConverter():null},Width=new DataGridLength(width,DataGridLengthUnitType.Star)});}
  Col("Archive / fichier","Relative",1.6);Col("Destination","Destination",2);Col("Type","Type",1.2);Col("Dépendance de","Reason",2.5);Col("Taille","Size",0.8);Col("État","State",1.4);Col("Audit source","Audit",1.2);Col("Autres jeux concernés","SharedWith",1.4);Grid.SetRow(table,1);grid.Children.Add(table);
  var notes=new TextBlock{TextWrapping=TextWrapping.Wrap,Foreground=Brush(state.Dark?"#E6C07B":"#98631D"),Text=L.Display("Les dépendances absentes peuvent être intégrées à l’archive. Un audit source ne garantit pas la destination. Les fichiers existants sont conservés sauf remplacement explicitement confirmé."+(plan.Notes.Count>0?" "+string.Join(" • ",plan.Notes.Take(2))+(plan.Notes.Count>2?$" (+{plan.Notes.Count-2} autres dans le journal)":""):"")),Margin=new Thickness(0,0,0,9)};Grid.SetRow(notes,2);grid.Children.Add(notes);
  var buttons=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};var cancel=new Button{Content=L.View("Annuler"),IsCancel=true};buttons.Children.Add(cancel);var go=new Button{Content=L.View("Lancer la copie"),Style=(Style)FindResource("Primary"),IsEnabled=enough};go.Click+=(s,e)=>{w.DialogResult=true;};buttons.Children.Add(go);Grid.SetRow(buttons,3);grid.Children.Add(buttons);w.Content=L.View(grid);return w.ShowDialog()==true;
 }
 List<(string Id,string Title,string File)> HighlightedRows()=>RomsGrid.SelectedItems.OfType<RomRow>().Select(r=>(Id:Files.Id(r.File),Title:r.Title,File:r.File)).Where(r=>Files.ValidId(r.Id)).ToList();
 const string SelectionWarning="Attention : les cases à cocher pour l’export sont ignorées. Utilise la sélection des lignes du tableau (Ctrl + clic pour une multisélection).";
 void UpdateAuditOptions(){ ExportAuditStatus.Text=L.Display(state.AuditMode=="none"?"Pré-audit automatique : désactivé":"Pré-audit automatique : activé");ResumeAuditButton.IsEnabled=state.PendingSourceAudit is { Ids.Count: >0 }; }
 AuditTiming TimingFor(string exe,string version){
  var key=exe.ToUpperInvariant()+"|"+version;state.AuditTimings??=new();if(!state.AuditTimings.TryGetValue(key,out var timing)){timing=new AuditTiming();state.AuditTimings[key]=timing;}return timing;
 }
 string WarningFor(int lines,int unique,string exe,string version){
  var warning=AuditRun.LargeSelectionWarning(lines);if(warning=="")return "";
  var history=TimingFor(exe,version);return "\n\n"+warning+" "+(history.Samples>0?"Estimation indicative selon les précédents audits : "+AuditRun.Duration(history.MeanSeconds*unique)+" (hors cache).":"La durée sera estimée à partir des premiers audits réels.")+" Tu peux interrompre l’opération à tout moment.";
 }
 bool ConfirmLargeAudit(int lines,int unique,string exe,string version,string title,bool manual){
  if(lines<50)return true;return Choice(title,$"{lines:N0} lignes • {unique:N0} jeux distincts."+WarningFor(lines,unique,exe,version),["Continuer","Annuler"])==0;
 }
 string DescribeLines(List<(string Id,string Title,string File)> rows)=>string.Join("\n",rows.Take(15).Select(x=>x.Title+" — "+x.File))+(rows.Count>15?$"\n… et {rows.Count-15:N0} autres":"");
 async void ManualPreaudit_Click(object sender,RoutedEventArgs e){
  if(cts!=null)return;var chosen=HighlightedRows();
  if(chosen.Count==0){LocalizedMessage.Show("Aucune ligne sélectionnée.\n\n"+SelectionWarning,"Pré-audit source");return;}
  var ids=chosen.Select(x=>x.Id).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
  await ManualAudit(ids,chosen.Count,DescribeLines(chosen),false);
 }
 async void ResumePreaudit_Click(object sender,RoutedEventArgs e){
  if(cts!=null)return;var saved=state.PendingSourceAudit;if(saved==null||saved.Ids.Count==0){LocalizedMessage.Show("Aucun pré-audit manuel interrompu enregistré.","RomSelect");return;}
  await ManualAudit(saved.Ids,saved.Ids.Count,"Pré-audit interrompu le "+saved.Date+" • "+saved.Done.ToString("N0")+"/"+saved.Ids.Count.ToString("N0")+" précédemment traitées.",true);
 }
 async Task ManualAudit(List<string> ids,int lines,string display,bool resume){
  var exe=MameTools.Find(state.MameFolder);if(exe==null||!Directory.Exists(state.Source)){LocalizedMessage.Show("Le dossier source ou MAME local est indisponible.","Pré-audit source");return;}
  var src=state.Source;AuditBatch? batch=null;var saved=state.PendingSourceAudit;
  await Busy("Pré-audit source...",async token=>{
   var version=await MameVersion(exe,token);if(version=="Inconnue"){LocalizedMessage.Show("Impossible de déterminer la version MAME.","Pré-audit source");return;}
   var mismatch=version!=catalog.Version?"\n⚠ Version différente du référentiel "+catalog.Version+".":"";
   string mode="all";int prior=0;
   if(resume){
    if(saved==null||!saved.Matches(src,exe,version,catalog.Version)){LocalizedMessage.Show("Le dossier source, MAME ou le référentiel a changé. Lance un nouveau pré-audit pour la configuration actuelle. Le dernier audit interrompu reste mémorisé.","Reprendre l’audit");return;}
    prior=Math.Clamp(saved.Done,0,ids.Count);mode=saved.Mode;
    if(Choice("Reprendre le pré-audit",display+"\n\nSource : "+src+"\nMAME : "+version+"\nLes résultats encore compatibles sont réutilisés pour la partie traitée ; les fichiers modifiés et les jeux restants sont contrôlés."+WarningFor(lines,ids.Count,exe,version),["Reprendre le dernier audit","Annuler"])!=0)return;
   }else{
    int choice=Choice("Pré-audit MAME • source",SelectionWarning+"\n\n"+lines.ToString("N0")+" ligne(s) • "+ids.Count.ToString("N0")+" jeu(x) distinct(s)\nSource : "+src+"\nMAME : "+version+mismatch+"\n\n"+display+WarningFor(lines,ids.Count,exe,version)+(saved!=null?"\nUn nouveau pré-audit remplacera le point de reprise existant.":""),["Auditer toutes les lignes","Auditer les non vérifiées ou modifiées","Annuler"]);
    if(choice<0||choice==2)return;mode=choice==1?"changed":"all";
   }
   var priorIds=ids.Take(prior).ToHashSet(StringComparer.OrdinalIgnoreCase);
   var checkpoint=new AuditResume{Source=src,Exe=exe,Version=version,Reference=catalog.Version,Ids=ids.ToList(),Done=prior,Mode=mode,Date=DateTime.Now.ToString("dd.MM.yyyy HH:mm")};
   state.PendingSourceAudit=checkpoint;Persist();UpdateAuditOptions();
   batch=await RunAuditBatch(exe,version,ids.Select(id=>(id,path:src)).ToList(),id=>mode=="changed"||priorIds.Contains(id),resume?"Reprise du pré-audit":"Pré-audit source","preaudit",token);
   if(batch.Completed)state.PendingSourceAudit=null;else{checkpoint.MarkInterrupted(batch.Run.Done);state.PendingSourceAudit=checkpoint;}
   Persist();UpdateAuditOptions();
  });
  RefreshRows();if(batch!=null)FinishAudit(batch,resume?"Reprise du pré-audit":"Pré-audit source",true);
 }
 async void Verify_Click(object sender,RoutedEventArgs e){
  if(cts!=null)return;var chosen=HighlightedRows();if(chosen.Count==0){LocalizedMessage.Show("Aucune ligne sélectionnée.\n\n"+SelectionWarning,"RomSelect");return;}
  var exe=MameTools.Find(state.MameFolder);if(exe==null){LocalizedMessage.Show("MAME local introuvable. Configure-le via MAME et référentiel.","RomSelect");return;}
  var ids=chosen.Select(x=>x.Id).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
  int choice=Choice("Dossier à vérifier",SelectionWarning+"\n\n"+DescribeLines(chosen)+"\n\nDestination : "+state.Destination+(state.NeoDestination!=""?"\nNeo Geo : "+state.NeoDestination:"")+"\nSource : "+state.Source,["Vérifier la destination","Vérifier la source","Annuler"]);if(choice<0||choice==2)return;
  bool destination=choice==0;bool matchingVersion=false;AuditBatch? batch=null;
  var targets=ids.Select(id=>(id,path:destination?DestinationFor(id):state.Source)).ToList();
  await Busy("Audit MAME...",async token=>{
   var version=await MameVersion(exe,token);matchingVersion=version==catalog.Version;
   if(version=="Inconnue"){LocalizedMessage.Show("Impossible de déterminer la version MAME.","Audit");return;}
   if(Choice("Confirmer l’audit",SelectionWarning+"\n\n"+chosen.Count.ToString("N0")+" lignes • "+ids.Count.ToString("N0")+" jeux distincts\nMAME : "+version+(!matchingVersion?" (différent du référentiel "+catalog.Version+")":"")+"\n"+string.Join("\n",targets.Take(15).Select(t=>t.id+" → "+(t.path==""?"Non configuré":t.path)))+WarningFor(chosen.Count,ids.Count,exe,version),["Vérifier ces lignes","Annuler"])!=0)return;
   batch=await RunAuditBatch(exe,version,targets,_=>false,"Audit MAME","audit",token);
  });
  RefreshRows();if(batch==null)return;FinishAudit(batch,"Audit MAME",true);if(!batch.Completed)return;var checks=batch.Results;var log=batch.Log;
  if(destination&&matchingVersion&&checks.Any(x=>x.Status=="Invalide")){
   List<ManifestFile> candidates=[];await Busy("Recherche des fichiers supprimables en sécurité...",async token=>{candidates=await Exporter.CleanupCandidates(checks,state.Source,index,token);});
   if(candidates.Count==0){LocalizedMessage.Show("Aucun fichier supprimable en sécurité. Les fichiers préexistants, partagés, modifiés ou non enregistrés par RomSelect 1.1/1.2/1.3/1.4 sont conservés.","Nettoyage");return;}
   var list=string.Join("\n",candidates.Select(x=>Path.Combine(x.Destination,x.Relative)));
   if(Choice("Nettoyage facultatif",$"{candidates.Count} fichier(s) créé(s) par RomSelect 1.1/1.2/1.3/1.4 et associé(s) uniquement aux jeux invalides :\n{list}\n\nLes ROMs source et fichiers partagés sont conservés.",["Conserver tous les fichiers","Supprimer les fichiers proposés"])!=1)return;
   if(Choice("Confirmer la suppression","Supprimer définitivement les "+candidates.Count+" fichiers de destination proposés ?",["Annuler","Confirmer la suppression"])!=1)return;
   await Busy("Nettoyage de la destination...",async token=>{var n=await Exporter.DeleteApproved(candidates,state.Source,log,token);Footer.Text=L.Display("Nettoyage : "+n+" fichier(s) supprimé(s).");RefreshRows();ReportDialog("Nettoyage terminé",Footer.Text,log,n==candidates.Count);});
  }
 }
 string DestinationFor(string id)=>Exporter.NeoGame(index.GetValueOrDefault(id))?(state.NeoDestination==""?(state.Destination==""?"":DefaultNeo):state.NeoDestination):state.Destination;
 void RefreshRows(){
  var source=new AuditCache.Snapshot(state.Source);var paths=rows.Select(r=>DestinationFor(Files.Id(r.File))).Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(x=>x,x=>new AuditCache.Snapshot(x),StringComparer.OrdinalIgnoreCase);
  var exe=MameTools.Find(state.MameFolder)??"";
  string Status(string id,string path,AuditCache.Snapshot snapshot){
   if(path==""||!audits.TryGetValue(AuditCache.Key(id,path),out var a))return "Non vérifiée";
   var fingerprint=snapshot.Fingerprint(id,index,exe,a.Version,catalog.Version);
   return fingerprint!=""&&a.Fingerprint==fingerprint?a.Status+(a.Version==catalog.Version?"":" (MAME "+a.Version+")"):"Non vérifiée";
  }
  bulk=true;try{foreach(var r in rows){
   var id=Files.Id(r.File);var path=DestinationFor(id);var snap=paths[path];
   var exact=snap.HasExact(r.File);
   var export=path==""?"Non configuré":!snap.Available?"Dossier absent":exact?(r.Entry.ForceReplace&&r.Selected?"Remplacement forcé":"Déjà présent"):snap.Has(id)?"Autre format présent":"Non exporté";
   if(!exact)r.Entry.ForceReplace=false;if((exact||snap.Has(id))&&r.Selected&&!r.Entry.ForceReplace)r.Selected=false;
   r.SetState(export,Status(id,state.Source,source),Status(id,path,snap));
  }}finally{bulk=false;}view?.Refresh();Counts();Detail(RomsGrid.SelectedItem as RomRow);
 }
 void Refresh_Click(object sender,RoutedEventArgs e){if(cts==null){RefreshRows();Persist();Footer.Text=L.Display("✓ États des destinations et audits actualisés.");}}
 void ClearAudit_Click(object sender,RoutedEventArgs e){RomsGrid.UnselectAll();Detail(null);}
 // Export selection has one source of truth: RomRow.Selected.
 // Never assign IsChecked (SetValue) on a recycled checkbox: that replaces its binding.
 static void SyncExportCheck(CheckBox box){
  var binding=box.GetBindingExpression(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty);
  if(binding==null){
   binding=BindingOperations.SetBinding(box,System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,new Binding(nameof(RomRow.Selected)){Mode=BindingMode.OneWay}) as BindingExpression;
  }
  binding?.UpdateTarget();
 }
 void ExportCheck_Click(object sender,RoutedEventArgs e){
  if(sender is not CheckBox box||box.DataContext is not RomRow r)return;
  try{
   if(cts!=null)return;
   if(r.Selected){r.Entry.ForceReplace=false;r.Selected=false;}
   else if(r.ExportState=="Autre format présent"){
    LocalizedMessage.Show("Une archive de ce jeu existe déjà dans un autre format (.zip/.7z). Renomme ou déplace manuellement cette archive avant de forcer le remplacement ; aucune conversion destructive automatique.","RomSelect");return;
   }
   else if(r.AlreadyExported){
    if(Choice("Forcer le remplacement",r.Title+"\n"+r.File+"\nCette ROM est déjà présente. La copie et ses dépendances seront proposées au remplacement après pré-audit et confirmation.",["Annuler","Sélectionner pour remplacement"])!=1)return;
    r.Entry.ForceReplace=true;r.Selected=true;
   }
   else {r.Entry.ForceReplace=false;r.Selected=true;}
   if(r.AlreadyExported&&r.ExportState!="Autre format présent"){
    r.SetState(r.Entry.ForceReplace?"Remplacement forcé":"Déjà présent",r.AuditSource,r.AuditDestination);view?.Refresh();Counts();
   }
   ScheduleSave();
  }finally{
   // A refresh may recycle the control. Update its CURRENT binding, not the old row.
   SyncExportCheck(box);
  }
 }
 async Task<AuditBatch> RunAuditBatch(string exe,string version,List<(string id,string path)> targets,Func<string,bool> useCache,string title,string prefix,CancellationToken token){
  var run=new AuditRun(targets.Count,TimingFor(exe,version));var checks=new List<AuditResult>();var log=Path.Combine(Files.LogDir,prefix+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".log");
  Directory.CreateDirectory(Files.LogDir);bool completed=false;AuditProgressPanel.Visibility=Visibility.Visible;AuditCancelButton.IsEnabled=true;
  void Render(){
   AuditProgressTitle.Text=L.Display(title)+$" • {run.Done:N0}/{run.Total:N0}";
   AuditProgressBar.Value=run.Total==0?0:run.Done*100.0/run.Total;
   AuditProgressCounters.Text=L.Display($"Valides : {run.Valid:N0}  |  Avertissements : {run.Warning:N0}  |  Invalides : {run.Invalid:N0}  |  Absentes : {run.Missing:N0}  |  Indéterminées : {run.Unknown:N0}");
   AuditProgressTiming.Text=L.Display("Écoulé : ")+L.Display(AuditRun.Duration(run.Elapsed.TotalSeconds))+L.Display("  •  Restant estimé (hors cache) : ")+(run.RemainingSeconds is double remaining?L.Display(AuditRun.Duration(remaining)):L.Display("calcul…"))+L.Display("  •  Vitesse MAME : ")+(run.PerMinute is double rate?$"{rate:N1}/min":L.Display("calcul…"))+L.Display($"  •  Cache : {run.Cached:N0}  •  Audits réels : {run.Live:N0}");
   AuditProgressCurrent.Text=run.Current;Progress.IsIndeterminate=false;Progress.Value=AuditProgressBar.Value;Footer.Text=token.IsCancellationRequested?L.Display("Interruption demandée…"):L.Display(title)+" • "+run.Done.ToString("N0")+" / "+run.Total.ToString("N0");
  }
  var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};timer.Tick+=(s,e)=>Render();timer.Start();Render();
  try{
   await using var sw=new StreamWriter(log);await sw.WriteLineAsync(title+" • MAME "+version+" • "+targets.Count+" jeux");
   try{
    // Snapshot the relevant folders in the background; no UI freezes while enumerating.
    var snapshots=await Task.Run(()=>targets.Select(t=>t.path).Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(p=>p,p=>new AuditCache.Snapshot(p),StringComparer.OrdinalIgnoreCase),token);
    foreach(var (id,path) in targets){token.ThrowIfCancellationRequested();run.Current=(index.GetValueOrDefault(id)?.Title??id)+" • "+id+" • "+path;Render();
     var work=await AuditOne(exe,version,path,id,snapshots[path],useCache(id),token);checks.Add(work.Result);run.Add(work);await sw.WriteLineAsync(id+" • "+path+" • "+work.Origin+" • "+work.Seconds.ToString("F2")+" s\n"+work.Result.Raw);await sw.FlushAsync();Render();
    }
    completed=true;
   }catch(OperationCanceledException) when(token.IsCancellationRequested){await sw.WriteLineAsync("Audit interrompu : "+run.Done+" jeux terminés.");}
   catch(Exception ex){await sw.WriteLineAsync("Erreur interrompant l’audit : "+ex.Message);LocalizedMessage.Show("Audit interrompu : "+ex.Message,"RomSelect");}
   await sw.WriteLineAsync(run.Summary);
  }finally{timer.Stop();AuditProgressPanel.Visibility=Visibility.Collapsed;Persist();}
  return new(checks,log,completed,run);
 }
 void FinishAudit(AuditBatch batch,string title,bool showReport){
  Footer.Foreground=Brush(batch.Completed?(state.Dark?"#79DCA4":"#16774B"):(state.Dark?"#F4C77F":"#98631D"));
  Footer.Text=(batch.Completed?"✓ ":"⚠ ")+L.Format(batch.Completed?"ZXPH0HPXZ terminé":"ZXPH0HPXZ interrompu",L.Display(title))+" — "+batch.Run.Done.ToString("N0")+"/"+batch.Run.Total.ToString("N0")+L.Display(" ; résultats conservés.");
  if(showReport)AuditReport(batch,title);
 }
 async Task<AuditWork> AuditOne(string exe,string version,string path,string id,AuditCache.Snapshot snapshot,bool useCache,CancellationToken token){
  if(!snapshot.Available)return new(new(id,path,"Indéterminé","Dossier indisponible : "+path),AuditOrigin.Skipped,0);
  var fingerprint=snapshot.Fingerprint(id,index,exe,version,catalog.Version);var key=AuditCache.Key(id,path);
  if(!snapshot.Has(id)){var absent=new AuditResult(id,path,"Absente","Archive .zip/.7z introuvable dans ce dossier : "+path);if(fingerprint!=""){var entry=new AuditEntry(id,path,fingerprint,version,absent.Status,absent.Raw);AuditCache.Save(entry);audits[key]=entry;}return new(absent,AuditOrigin.Skipped,0);}
  if(useCache&&index.ContainsKey(id)&&fingerprint!=""&&audits.TryGetValue(key,out var previous)&&previous.Version==version&&previous.Fingerprint==fingerprint&&previous.Status!="Indéterminé")return new(new(id,path,previous.Status,"Résultat en cache (fichiers inchangés)\n"+previous.Raw),AuditOrigin.Cache,0);
  var clock=Stopwatch.StartNew();var raw=await MameTools.RunAsync(exe,["-rompath",path,"-verifyroms",id],token);clock.Stop();var result=AuditResult.Parse(id,path,raw);
  if(fingerprint!=""){var entry=new AuditEntry(id,path,fingerprint,version,result.Status,raw);AuditCache.Save(entry);audits[key]=entry;}
  return new(result,AuditOrigin.Live,clock.Elapsed.TotalSeconds);
 }
 async void Update_Click(object sender,RoutedEventArgs e){
  if(cts!=null)return;var downloads=Updater.Downloads();string? latest=null;try{latest=Updater.FindLatest(downloads);}catch{}
  int c=Choice("Vérifier les mises à jour","Version actuelle : "+Updater.CurrentVersion+"\nTéléchargements : "+downloads+"\n"+(latest==null?"Aucun paquet plus récent détecté.": "Paquet détecté : "+Path.GetFileName(latest))+"\nSeuls les paquets RomSelect avec manifeste et SHA-256 sont acceptés.",latest!=null?["Rechercher la dernière version sur GitHub","Utiliser le paquet détecté","Choisir un fichier ZIP","URL HTTPS","Annuler"]:["Rechercher la dernière version sur GitHub","Choisir un fichier ZIP","URL HTTPS","Annuler"]);
  if(c<0)return;if(c==0){await CheckGitHubUpdate();return;}c--;string file="",url="";
  if(latest!=null&&c==0)file=latest;
  else if((latest!=null&&c==1)||(latest==null&&c==0)){var d=new OpenFileDialog{Title=L.Display("Paquet de mise à jour RomSelect"),Filter=L.Display("Paquets RomSelect (*.zip)|*.zip"),CheckFileExists=true};if(Directory.Exists(downloads))d.InitialDirectory=downloads;if(d.ShowDialog()!=true)return;file=d.FileName;}
  else if((latest!=null&&c==2)||(latest==null&&c==1)){
   var w=Dialog("URL directe de mise à jour");var p=new StackPanel{Margin=new Thickness(20)};p.Children.Add(new TextBlock{Text=L.Display("URL HTTPS directe d’un paquet RomSelect provenant d’une source de confiance."),TextWrapping=TextWrapping.Wrap});var box=new TextBox{Text=L.Display(Updater.PublishedUrl),Margin=new Thickness(0,10,0,10)};p.Children.Add(box);var b=new Button{Content=L.View("Télécharger")};b.Click+=(s,a)=>{url=box.Text.Trim();w.DialogResult=true;};p.Children.Add(b);p.Children.Add(new Button{Content=L.View("Annuler"),IsCancel=true});w.Content=L.View(p);if(w.ShowDialog()!=true||url=="")return;
  }else return;
  if(Choice("Source de mise à jour","Paquet : "+(url!=""?url:file)+"\nLe SHA-256 vérifie l’intégrité, pas l’identité de l’éditeur. Installe uniquement un paquet auquel tu fais confiance.",["Vérifier le paquet","Annuler"])!=0)return;
  (string Stage,UpdateManifest Manifest)? package=null;await Busy("Vérification du paquet de mise à jour...",async token=>{package=await Updater.Prepare(file,url,token);});
  if(package==null)return;InstallPreparedUpdate(package.Value);
 }
 void InstallPreparedUpdate((string Stage,UpdateManifest Manifest) update){
  if(Choice(L.Format("Installer RomSelect ZXPH0HPXZ",update.Manifest.Version),"L’application va se fermer puis redémarrer.\nLe catalogue, les sélections, les ROMs, les exports et MAME restent inchangés. L’exécutable actuel est mis en sauvegarde.",["Installer et redémarrer","Annuler"])!=0){Updater.Clean(update.Stage);return;}
  try{Persist();Updater.Launch(update.Stage,update.Manifest);Close();}catch(Exception ex){LocalizedMessage.Show(ex.Message,"Mise à jour");}
 }
 async void Mame_Click(object sender,RoutedEventArgs e){
  if(cts!=null)return;string operation="";
  var w=Dialog("Référentiel et MAME portable",650);
  var panel=new StackPanel{Margin=new Thickness(20)};
  panel.Children.Add(new TextBlock{Text=L.Display("MAME local"),FontSize=22,FontWeight=FontWeights.SemiBold});
  var p=new TextBox{Text=L.Display(state.MameFolder),IsReadOnly=true,Margin=new Thickness(0,12,0,3)};panel.Children.Add(p);
  var found=new TextBlock{Text=L.Display(MameTools.Find(state.MameFolder)??"Exécutable non trouvé"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};panel.Children.Add(found);
  var versionLabel=new TextBlock{Text=L.Display("Détection de version…"),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)};panel.Children.Add(versionLabel);
  async Task Detect(){var exe=MameTools.Find(state.MameFolder);if(exe==null){versionLabel.Text=L.Display("Aucun MAME détecté");return;}try{var ver=await MameVersion(exe,CancellationToken.None);versionLabel.Text=L.Display("MAME ")+L.Display(ver)+" • "+L.Display("Référentiel ")+catalog.Version+L.Display(ver==catalog.Version?"  ✓ Correspondance":"  ⚠ Versions différentes");versionLabel.Foreground=Brush(ver==catalog.Version?(state.Dark?"#79DCA4":"#16774B"):(state.Dark?"#F4C77F":"#98631D"));}catch(Exception ex){versionLabel.Text=L.Display("Version non détectée : "+ex.Message);}}
  w.Loaded+=async(s,e)=>await Detect();
  var choose=new Button{Content=L.View("Choisir le dossier MAME...")};choose.Click+=async(a,b)=>{var f=PickFolder("Dossier contenant mame.exe",state.MameFolder);if(f==null)return;state.MameFolder=f;p.Text=f;found.Text=L.Display(MameTools.Find(f)??"Exécutable non trouvé");Persist();RefreshRows();await Detect();};panel.Children.Add(choose);
  void Add(string label,string id){var b=new Button{Content=L.View(label)};b.Click+=(s,e)=>{operation=id;w.DialogResult=true;};panel.Children.Add(b);}
  Add("Actualiser le référentiel avec le MAME local","xml");Add("Importer un XML MAME existant...","import");Add("Télécharger MAME "+catalog.Version+" (référentiel)","matching");Add("Rechercher la dernière version officielle...","latest");
  panel.Children.Add(new TextBlock{Text=L.Display("Le téléchargement éventuel est confirmé séparément, vérifié par SHA-256 et extrait dans un dossier vide. Aucun MAME existant n'est écrasé."),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(3,14,3,0),Foreground=Brush(state.Dark?"#A9B8CE":"#62728A")});
  w.Content=L.View(panel);w.ShowDialog();
  if(operation=="xml"){
   var exe=MameTools.Find(state.MameFolder);if(exe==null){LocalizedMessage.Show("Aucun mame.exe trouvé dans ce dossier.");return;}
   await Busy("Génération XML par MAME...",async token=>{var c=await MameTools.CatalogAsync(exe,catalog,token);ApplyCatalog(c);});
  }else if(operation=="import"){
   var d=new OpenFileDialog{Filter=L.Display("XML MAME (*.xml)|*.xml"),Title=L.Display("Importer un référentiel MAME")};if(d.ShowDialog()!=true)return;
   await Busy("Analyse du XML MAME...",async token=>{var c=await Task.Run(()=>{using var f=File.OpenRead(d.FileName);return Files.ParseMameXml(f,catalog);},token);token.ThrowIfCancellationRequested();ApplyCatalog(c);});
  }else if(operation=="latest"||operation=="matching"){await DownloadMame(operation=="matching"?catalog.Version:"");}
 }
 async Task DownloadMame(string version){
  ReleaseInfo? release=null;await Busy("Recherche de la publication officielle...",async token=>{release=await MameTools.LatestAsync(token,version);Footer.Text=L.Display("Publication officielle : "+release.Name);});
  if(release==null)return;var rel=release;string dest=Path.Combine(AppContext.BaseDirectory,"MAME-"+rel.Tag);
  int choice=Choice("MAME officiel portable",rel.Name+"\n\nDossier proposé : "+dest+"\nLe téléchargement est vérifié SHA-256 et aucun dossier non vide ne sera écrasé.",["Télécharger dans ce dossier","Choisir un autre dossier parent","Annuler"]);
  if(choice==1){var root=PickFolder("Dossier parent pour MAME",AppContext.BaseDirectory);if(root==null)return;dest=Path.Combine(root,"MAME-"+rel.Tag);}else if(choice!=0)return;
  if(Choice("Confirmer le téléchargement","Extraire dans : "+dest,["Télécharger et extraire","Annuler"])!=0)return;
  await Busy("Téléchargement de MAME...",async token=>{
   var progress=new Progress<(long done,long total)>(q=>{Progress.IsIndeterminate=q.total<=0;if(q.total>0)Progress.Value=q.done*100.0/q.total;Footer.Text=L.Display("Téléchargement : ")+L.Size(Files.Size(q.done));});
   var exe=await MameTools.InstallAsync(rel,dest,progress,token);state.MameFolder=Path.GetDirectoryName(exe)!;Persist();RefreshRows();Footer.Text=L.Display("✓ MAME portable : "+exe);
   LocalizedMessage.Show("MAME extrait dans :\n"+dest+"\nLe référentiel peut être actualisé séparément.","MAME officiel");
  });
 }
 void ApplyCatalog(CatalogData c){if(c.Version!=catalog.Version&&LocalizedMessage.Show("Le nouveau référentiel est "+c.Version+" alors que le référentiel courant est "+catalog.Version+". Pour MAME4droid, utilise de préférence la même version que le moteur Android. Confirmer le changement ?","Version MAME",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes){Footer.Text=L.Display("Référentiel conservé : "+catalog.Version);return;}Files.SaveCatalog(c);catalog=c;index=Files.Index(catalog);Rebuild();Persist();Footer.Text=L.Display($"Référentiel {c.Version} chargé : {c.Machines.Count:N0} entrées (historique inclus).");}
}
