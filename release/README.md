# Publication RomSelect

Le workflow `.github/workflows/publish.yml` s'exécute sous Windows pour la compilation,
puis sous Linux pour publier la Release. Le workflow ne dispose en règle générale que
d'un accès en lecture ; seul le job de publication dispose de `contents: write`.
Aucun jeton personnel ni mot de passe n'est nécessaire.

Pour une nouvelle version :
1. Mettre à jour le projet `src/RomSelect.csproj`, la version de l'Updater, les textes
   de l'application et la documentation (FR, EN), les notes de version et les tests.
2. Mettre à jour `release/version.json` en dernier, dans le même commit de publication
   que les changements associés. Le push sur main déclenche la chaîne.
3. Vérifier l'exécution dans Actions. La publication ne se produit que si la
   compilation, les tests et la vérification des empreintes sont réussis.
4. Les quatre assets : Setup, ZIP de mise à jour, LISEZMOI et SHA256SUMS.
   Si une release du même tag existe déjà, aucun fichier n'est remplacé.
   En cas de draft incomplète, la revoir manuellement plutôt que l'écraser.
5. Tester l'interface Windows et le parcours d'installation et de mise à jour
   sur une machine de test : la chaîne vérifie la compilation et la compatibilité
   du paquet, pas le comportement graphique complet.

L'installateur est le même binaire que RomSelect.exe, renommé en RomSelect_Setup_<version>.exe.
Le ZIP garde le manifeste et l'arborescence historique de mise à jour.
Les fichiers recompilés peuvent avoir des empreintes différentes de ceux générés précédemment.
Les téléchargements d'un dépôt privé nécessitent les droits d'accès à ce dépôt.
Ne jamais embarquer de jeton GitHub dans RomSelect.
