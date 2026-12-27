# RomSelect

Gestionnaire de collections de ROMs MAME pour Windows 10/11 x64.
Développé par **NCluber** avec l'aide de ChatGPT (OpenAI).

## Version 1.9.0
Recherche GitHub anonyme prioritaire, sans compte ni jeton pour un dépôt public.
Le jeton enregistré est utilisé uniquement lorsque l’accès anonyme est refusé.

## Version 1.8.0
Recherche, téléchargement et installation de la dernière Release stable depuis GitHub.
Le jeton fine-grained en lecture seule (dépôt RomSelect, Contents: Read-only) est
stocké uniquement dans le Gestionnaire d’identifiants Windows de l’utilisateur.
Voir la documentation de la Release pour la procédure. Aucun jeton dans le code.

## Version 1.7.0
Correction du lien GitHub dans À propos : https://github.com/NNCluber/RomSelect.
Le crédit développeur NCluber est inchangé. Les [Releases](https://github.com/NNCluber/RomSelect/releases)
sont générées par GitHub Actions ; le dépôt reste privé.

## Version 1.6.0
Catalogue et identification des ROMs, genres et sous-genres, filtre Arcade,
sélection, dépendances, audits MAME, destination Neo Geo séparée, 13 langues.

## Compilation
Installer le SDK .NET 8 et utiliser :
```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

Le binaire est autonome. MAME doit être obtenu séparément pour effectuer les audits.
Aucune ROM, BIOS ni donnée personnelle n'est distribuée.

## Droits et sources
© 2026 NCluber. Utilisation gratuite ; revente et redistribution payante interdites.
Voir LICENSE.txt pour les conditions. Ceci n'est pas une licence open source standard.

Projet indépendant de MAME et d'OpenAI. Les composants et données tiers conservent
leurs licences et leurs droits propres. Voir THIRD-PARTY.md.
