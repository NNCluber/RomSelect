using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace RomSelect;
public partial class MainWindow {
 bool ConfigureGitHubToken(){
  var w=Dialog("Accès GitHub");var panel=new StackPanel{Margin=new Thickness(20)};
  panel.Children.Add(new TextBlock{Text=L.Display("Dépôt : ")+GitHubUpdates.Repository,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,8)});
  panel.Children.Add(new TextBlock{Text=L.Display("Crée un jeton GitHub fine-grained limité à ce dépôt : Contents (Read-only). Choisis une date d’expiration. Ne partage jamais le jeton."),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,12)});
  var open=new Button{Content=L.View("Ouvrir la création du jeton GitHub")};open.Click+=(s,e)=>{try{Process.Start(new ProcessStartInfo(GitHubUpdates.TokenSettings){UseShellExecute=true});}catch{LocalizedMessage.Show("Impossible d’ouvrir GitHub.","GitHub");}};panel.Children.Add(open);
  panel.Children.Add(new TextBlock{Text=L.Display("Colle le jeton ici (masqué) :"),Margin=new Thickness(0,10,0,4)});
  var input=new PasswordBox{FlowDirection=FlowDirection.LeftToRight,MinHeight=34,Padding=new Thickness(8),Margin=new Thickness(0,0,0,8),MaxLength=1024};
  input.SetResourceReference(Control.BackgroundProperty,"Surface");input.SetResourceReference(Control.ForegroundProperty,"Ink");input.SetResourceReference(Control.BorderBrushProperty,"Line");panel.Children.Add(input);
  panel.Children.Add(new TextBlock{Text=L.Display("Le jeton est enregistré uniquement dans le Gestionnaire d’identifiants Windows de cet utilisateur."),TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,12)});
  var note=new TextBlock{TextWrapping=TextWrapping.Wrap};note.SetResourceReference(TextBlock.ForegroundProperty,"BadText");panel.Children.Add(note);
  var save=new Button{Content=L.View("Enregistrer le jeton"),IsDefault=true,Style=(Style)FindResource("Primary")};
  save.Click+=(s,e)=>{try{GitHubCredential.Save(input.Password.Trim());input.Clear();w.DialogResult=true;}catch(Exception ex){note.Text=L.Display(ex.Message);}};panel.Children.Add(save);
  panel.Children.Add(new Button{Content=L.View("Annuler"),IsCancel=true});w.Content=panel;
  var result=w.ShowDialog()==true;input.Clear();return result;
 }
 void ForgetGitHubToken(){
  if(Choice("Accès GitHub","Supprimer uniquement le jeton enregistré sur ce PC ? Le jeton reste révocable sur GitHub.",["Supprimer le jeton","Annuler"])!=0)return;
  try{GitHubCredential.Forget();LocalizedMessage.Show("Jeton GitHub supprimé de Windows.","GitHub");}catch(Exception ex){LocalizedMessage.Show(ex.Message,"GitHub");}
 }
 readonly CancellationTokenSource startupUpdateCancellation=new();
 bool startupCheckStarted,githubFlowBusy;
 Version? lastOfferedRelease;
 RepositoryAccess repositoryAccess=RepositoryAccess.Unknown;
 async Task StartupUpdateCheckAsync(){
  if(startupCheckStarted||!state.AutoCheckUpdates)return;
  startupCheckStarted=true;
  var ct=startupUpdateCancellation.Token;
  try{
   await Task.Delay(1500,ct);
   if(!state.AutoCheckUpdates)return;
   var result=await GitHubUpdates.LatestPreferredAsync(GitHubCredential.Read,ct);
   repositoryAccess=result.Token==null?RepositoryAccess.Public:RepositoryAccess.Restricted;
   if(result.Release.Version<=Version.Parse(Updater.CurrentVersion))return;
   // Never interrupt a wizard, manual check, audit, export or another modal window.
   while(IsLoaded&&state.AutoCheckUpdates&&(cts!=null||githubFlowBusy||!IsActive))await Task.Delay(500,ct);
   if(!IsLoaded||!state.AutoCheckUpdates||ct.IsCancellationRequested||lastOfferedRelease==result.Release.Version)return;
   githubFlowBusy=true;
   try{await OfferGitHubUpdate(result.Release,result.Token);}finally{githubFlowBusy=false;}
  }catch(Exception){/* Startup discovery is best-effort and never blocks normal use. */}
 }
 async Task CheckGitHubUpdate(){
  if(githubFlowBusy)return;
  githubFlowBusy=true;
  try{await CheckGitHubUpdateCore();}finally{githubFlowBusy=false;}
 }
 async Task CheckGitHubUpdateCore(){
  string? credential=null;
  GitHubRelease? release=null;
  GitHubAccessException? denied=null;
  await Busy("Recherche de la dernière version GitHub...",async ct=>{
   try{var result=await GitHubUpdates.LatestPreferredAsync(GitHubCredential.Read,ct);release=result.Release;credential=result.Token;}
   catch(GitHubAccessException ex){ct.ThrowIfCancellationRequested();denied=ex;}
  });
  if(release==null&&denied!=null){
   if(Choice("Accès GitHub",denied.Message,["Configurer l’accès GitHub","Annuler"])!=0)return;
   if(!ConfigureGitHubToken())return;
   await Busy("Recherche de la dernière version GitHub...",async ct=>{
    credential=GitHubCredential.Read();
    if(credential!=null)release=await GitHubUpdates.LatestAsync(credential,ct);
   });
  }
  if(release==null)return;
  repositoryAccess=credential==null?RepositoryAccess.Public:RepositoryAccess.Restricted;
  var rel=release;
  if(rel.Version<=Version.Parse(Updater.CurrentVersion)){
   Footer.SetResourceReference(TextBlock.ForegroundProperty,"GoodText");Footer.Text=L.Display("✓ RomSelect est à jour.");
   LocalizedMessage.Show(L.Display("RomSelect est à jour.")+"\n"+L.Display("Version installée : ")+Updater.CurrentVersion+"\n"+L.Display("Dernière version GitHub : ")+rel.Version,"GitHub");return;
  }
  await OfferGitHubUpdate(rel,credential);
 }
 async Task OfferGitHubUpdate(GitHubRelease rel,string? credential){
  lastOfferedRelease=rel.Version;
  if(!ShowGitHubRelease(rel))return;
  (string Stage,UpdateManifest Manifest)? package=null;
  await Busy("Téléchargement de la mise à jour GitHub...",async ct=>{
   var progress=new Progress<(long Done,long Total)>(p=>{if(ct.IsCancellationRequested)return;Progress.IsIndeterminate=false;Progress.Value=p.Done*100.0/p.Total;Footer.Text=L.Display("Téléchargement : ")+L.Size(Files.Size(p.Done))+" / "+L.Size(Files.Size(p.Total));});
   package=await Updater.PrepareGitHub(rel,credential,progress,ct);
  });
  if(package!=null)InstallPreparedUpdate(package.Value);
 }
}
