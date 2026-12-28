# RomSelect

[English](../README.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [العربية](README.ar.md) · [Русский](README.ru.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Polski](README.pl.md)

Gestionnaire gratuit de collections de ROMs MAME pour Windows 10/11 x64. Identifiez les archives, filtrez par genre et système, auditez avec MAME et exportez les jeux et leurs dépendances sans modifier la source.

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.10

- Aide consultable hors connexion dans les 13 langues, avec recherche et explications des commandes, colonnes, filtres, audits et exports.
- Recherche automatique des mises à jour GitHub au démarrage, activée par défaut et configurable ; aucun téléchargement ou installation sans confirmation.
- Options du jeton GitHub masquées pour un dépôt public, sauf suppression d’un jeton enregistré.
- Notes Markdown lisibles, versions et taille fixes, notes traduites avec repli sur l’anglais.
- Soutien facultatif via Ko-fi ; GitHub en anglais et documentation multilingue.

## Installer / Mises à jour

[Releases](https://github.com/NNCluber/RomSelect/releases)

Téléchargez et lancez l’installateur depuis Releases. Choisissez la langue et les dossiers, ou ignorez la configuration initiale. MAME est facultatif pour le catalogue et requis pour les audits.

Configuration → Mises à jour → Vérifier les mises à jour. Aucun compte pour un dépôt public ; un jeton de lecture est requis pour un dépôt privé. Vous pouvez aussi choisir le ZIP sans le décompresser.

La configuration, le catalogue, les audits et l’exécutable précédent sont conservés. Aucun jeu, BIOS ou MAME inclus. Exécutables non signés ; SHA-256 contrôle l’intégrité, pas l’identité de l’éditeur.

## Aide

Configuration → Aide

- **Scanner**
- **Préparer l'export...**
- **Pré-auditer les lignes (source)...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

Développé par NCluber avec l’assistance de ChatGPT (OpenAI). Utilisation gratuite, revente et redistribution payante interdites. Voir LICENSE.txt et THIRD-PARTY.md.

[LICENSE](../LICENSE.txt) · [Third-party information](../THIRD-PARTY.md)
