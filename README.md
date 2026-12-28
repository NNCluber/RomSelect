# RomSelect

[English](README.md) · [Français](docs/README.fr.md) · [Deutsch](docs/README.de.md) · [Italiano](docs/README.it.md) · [Español](docs/README.es.md) · [Português](docs/README.pt.md) · [العربية](docs/README.ar.md) · [Русский](docs/README.ru.md) · [简体中文](docs/README.zh-Hans.md) · [繁體中文](docs/README.zh-Hant.md) · [日本語](docs/README.ja.md) · [한국어](docs/README.ko.md) · [Polski](docs/README.pl.md)

Free MAME ROM collection manager for Windows 10/11 x64. Identify archives, filter games by genre and system, audit with MAME and export selected ROMs and dependencies without changing the source.

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.10

- Searchable offline help in all 13 languages, including explanations of commands, columns, filters, audits and exports.
- Automatic GitHub update check at startup, enabled by default and configurable; no download or installation without confirmation.
- GitHub token controls are hidden for a public repository, except removal of a saved token.
- Readable Markdown release notes, fixed version and size information, localized notes with English fallback.
- Voluntary support via Ko-fi; English GitHub release notes and multilingual documentation.

## Install / Updates

[Releases](https://github.com/NNCluber/RomSelect/releases)

Download and run the setup executable from Releases. Choose language and folders, or skip initial configuration. MAME is optional for cataloguing and required for audits.

Use Settings → Updates → Check for updates. GitHub works without an account for a public repository; private access requires a read-only token. Alternatively select the update ZIP without extracting it.

Configuration, catalog, audit results and previous executable are retained. No games, BIOS or MAME are included. Executables are unsigned; SHA-256 checks integrity, not publisher identity.

## Help

Settings → Help

- **Scan**
- **Prepare export...**
- **Pre-audit lines (source)...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

Developed by NCluber with the assistance of ChatGPT (OpenAI). Free use; resale and paid redistribution prohibited. See LICENSE.txt and THIRD-PARTY.md.

[LICENSE](LICENSE.txt) · [Third-party information](THIRD-PARTY.md)
