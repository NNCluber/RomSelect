using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
namespace RomSelect;
public static class HelpTips {
 static readonly Dictionary<string,string> Tips=new(StringComparer.OrdinalIgnoreCase){
 ["✓"]="Cases d’export : cocher les ROMs à copier ; orange si déjà exportées. Pour un audit manuel, surligner les lignes.",
 ["Nom du jeu / système"]="Nom officiel de la machine ou du jeu selon le référentiel MAME.",
 ["Fichier ROM"]="Nom de l’archive ZIP ou 7z dans le dossier source.",
 ["État export"]="Présence de l’archive dans la destination associée : déjà présente, non exportée, autre format ou remplacement.",
 ["Audit source"]="Résultat du dernier audit MAME compatible avec les fichiers source. Ne garantit pas la jouabilité.",
 ["Audit destination"]="Résultat du dernier audit dans le dossier d’export associé.",
 ["Année"]="Année de sortie ou de fabrication renseignée dans le référentiel.",
 ["Fabricant"]="Fabricant ou éditeur indiqué par MAME.",
 ["Système"]="Famille de machines : Neo Geo, MAME/autre ou inconnue.",
 ["Type"]="Catégorie du référentiel : jeu/machine, clone, BIOS, périphérique ou non identifié.",
 ["Émulation"]="Qualité du pilote MAME : bonne, imparfaite, préliminaire ou inconnue. Cela ne confirme pas l’intégrité de l’archive.",
 ["Présence source"]="Présent : trouvé au scan ; absent : archive non retrouvée ; historique/importé : présence non confirmée.",
 ["Taille"]="Taille compressée de l’archive source.",
 ["SearchBox"]="Rechercher par nom du jeu, fichier ROM, fabricant ou parent.",
 ["TypeFilter"]="Filtrer par catégorie de machine, clone, BIOS ou périphérique.",
 ["StatusFilter"]="Filtrer selon la qualité de l’émulation déclarée par MAME.",
 ["PlatformFilter"]="Filtrer les jeux Neo Geo, les autres systèmes ou les systèmes inconnus.",
 ["YearFilter"]="Filtrer par année ou fragment d’année.",
 ["PresenceFilter"]="Filtrer selon la présence physique constatée au dernier scan du dossier source.",
 ["ExportFilter"]="Filtrer selon l’état du fichier dans le dossier d’export.",
 ["AuditFilter"]="Filtrer les résultats du contrôle MAME de la source.",
 ["SourceBox"]="Dossier des archives originales. Les exports ne modifient jamais les ROMs source.",
 ["DestinationBox"]="Dossier principal où les archives seront copiées. Neo Geo peut utiliser une destination distincte.",
 ["Scanner"]="Relire les fichiers du dossier source et actualiser le catalogue sans perdre l’historique.",
 ["Parcourir..."]="Choisir un dossier. Le dossier concerné est indiqué dans la section.",
 ["Importer une liste..."]="Importer des noms et sélections depuis un fichier TXT ou XLSX, sans modifier les ROMs.",
 ["Ouvrir le dossier"]="Ouvrir le dossier indiqué dans l’Explorateur Windows.",
 ["Préparer l'export..."]="Résoudre les parents, BIOS et périphériques des cases cochées, puis prévisualiser la copie.",
 ["Sélection uniquement"]="Afficher seulement les cases d’export cochées.",
 ["Masquer BIOS / périph."]="Masquer ces dépendances dans le tableau, sans les exclure de la résolution des dépendances à l’export.",
 ["Cocher les lignes filtrées"]="Cocher toutes les lignes visibles qui ne sont pas déjà exportées.",
 ["Décocher les lignes filtrées"]="Retirer les cases visibles de la sélection d’export.",
 ["Pré-auditer les lignes (source)..."]="Vérifier les lignes surlignées dans le dossier source, indépendamment des cases d’export.",
 ["Reprendre l’audit..."]="Reprendre le dernier pré-audit manuel interrompu ; vérifier à nouveau les fichiers modifiés et réutiliser les résultats encore compatibles.",
 ["Effacer lignes d’audit"]="Désélectionner les lignes surlignées. Les cases d’export et les anciens résultats ne sont pas modifiés.",
 ["Vérifier les lignes avec MAME..."]="Vérifier réellement les lignes surlignées dans la source ou la destination choisie.",
 ["Signification des statuts"]="Afficher les explications des niveaux de qualité MAME.",
 ["Interrompre l’audit"]="Interrompre le traitement en cours. Les résultats déjà terminés restent enregistrés.",
 ["Annuler"]="Abandonner cette action ou interrompre le traitement en cours, sans supprimer les fichiers source.",
 ["Fermer"]="Fermer cette fenêtre et revenir au programme.",
 ["Ouvrir le journal"]="Afficher le détail complet de l’opération dans le journal texte.",
 ["Ouvrir le dossier des journaux"]="Ouvrir le dossier contenant les journaux de RomSelect.",
 ["Ouvrir le dossier de destination"]="Afficher les ROMs exportées dans l’Explorateur Windows.",
 ["Historique des exports"]="Consulter les journaux des opérations précédentes.",
 ["Dossier Neo Geo..."]="Choisir une destination séparée pour Neo Geo et ses dépendances.",
 ["Actualiser les états"]="Relire la présence des exports et vérifier si les anciens résultats d’audit sont encore compatibles.",
 ["Pré-auditer avant l’export"]="Contrôler automatiquement les jeux cochés avant la prévisualisation, avec réutilisation des résultats compatibles.",
 ["Vérifier les mises à jour..."]="Chercher un ZIP plus récent dans Téléchargements, parcourir un fichier ou saisir une URL HTTPS.",
 ["Choisir le dossier MAME..."]="Sélectionner le dossier contenant l’exécutable MAME local.",
 ["Actualiser le référentiel avec le MAME local"]="Générer les métadonnées et dépendances à partir de l’exécutable choisi.",
 ["Importer un XML MAME existant..."]="Importer les métadonnées d’un fichier XML MAME déjà disponible.",
 ["Rechercher la dernière version officielle..."]="Chercher les publications du dépôt officiel MAME ; demander confirmation avant téléchargement.",
 ["Lancer la copie"]="Copier les fichiers de la prévisualisation après confirmations éventuelles.",
 ["Exclure les ROMs non validées"]="Retirer de cet export les jeux non validés et recalculer les dépendances. Ne supprime aucun fichier.",
 ["Conserver toute la sélection"]="Poursuivre la préparation même pour les jeux non validés.",
 ["Vérifier ces lignes"]="Lancer MAME pour les jeux et le dossier indiqués.",
 ["Pré-auditer ces lignes"]="Lancer une vérification réelle de toutes les lignes surlignées.",
 ["Auditer les non vérifiées ou modifiées"]="Réutiliser uniquement les résultats compatibles ; auditer les autres jeux.",
 ["Vérifier la destination"]="Contrôler les ROMs dans leur dossier d’export associé.",
 ["Vérifier la source"]="Contrôler les ROMs originales dans le dossier source.",
 ["Installer et redémarrer"]="Remplacer le programme par le paquet contrôlé, sauvegarder l’ancien binaire et redémarrer.",
 ["Installer"]="Installer le programme dans le dossier choisi, sans toucher aux ROMs.",
 ["Configuration"]="Ouvrir les paramètres généraux, MAME, exports, audits et mises à jour."
 };
 public static void Register(){
  EventManager.RegisterClassHandler(typeof(Control),FrameworkElement.LoadedEvent,new RoutedEventHandler(Loaded),true);
 }
 static void Loaded(object sender,RoutedEventArgs e){
  if(sender is not Control c||!ReferenceEquals(e.OriginalSource,c))return;
  if(c is not (ButtonBase or ComboBox or TextBox or TabItem))return;
  ToolTipService.SetInitialShowDelay(c,700);ToolTipService.SetShowOnDisabled(c,true);ToolTipService.SetShowDuration(c,15000);
  if(c.ToolTip!=null)return;
  var label=c is ContentControl cc?cc.Content as string:null;
  if(c is HeaderedContentControl hc&&hc.Header is string head)label=head;
  if(Tips.TryGetValue(c.Name,out var description)||label!=null&&Tips.TryGetValue(L.Source(label),out description)){c.ToolTip=L.View(description);return;}
  if(c is ButtonBase&&label!=null&&label.Length>0)c.ToolTip=L.View("Action : "+label+". Les éventuelles conséquences sont précisées dans la fenêtre.");
 }
}
