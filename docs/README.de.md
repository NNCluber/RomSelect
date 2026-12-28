# RomSelect

[English](../README.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [العربية](README.ar.md) · [Русский](README.ru.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Polski](README.pl.md)

Kostenloser MAME-ROM-Sammlungsmanager für Windows 10/11 x64. Archive identifizieren, nach Genre und System filtern, mit MAME prüfen und Spiele samt Abhängigkeiten exportieren, ohne die Quelle zu verändern.

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.10

- Durchsuchbare Offline-Hilfe in 13 Sprachen mit Erklärungen zu Befehlen, Spalten, Filtern, Prüfungen und Exporten.
- Automatische GitHub-Updatesuche beim Start, standardmäßig aktiviert und abschaltbar; kein Download oder Installation ohne Bestätigung.
- GitHub-Token-Optionen bei öffentlichen Repositories ausgeblendet, außer zum Entfernen gespeicherter Token.
- Lesbare Markdown-Versionshinweise, feste Versions- und Größenanzeige, Übersetzungen mit Englisch als Rückfall.
- Freiwillige Unterstützung über Ko-fi; GitHub auf Englisch und mehrsprachige Dokumentation.

## Installieren / -Updates

[Releases](https://github.com/NNCluber/RomSelect/releases)

Setup aus Releases herunterladen und starten. Sprache und Ordner wählen oder Einrichtung überspringen. MAME ist für Prüfungen erforderlich, für den Katalog optional.

Einstellungen → Updates → Nach Updates suchen. Öffentliche Repositories benötigen kein Konto; private ein Lesetoken. Alternativ Update-ZIP ohne Entpacken wählen.

Einstellungen, Katalog, Prüfergebnisse und vorherige EXE bleiben erhalten. Keine Spiele, BIOS oder MAME enthalten. EXE nicht signiert; SHA-256 prüft Integrität, nicht Herausgeberidentität.

## Hilfe

Einstellungen → Hilfe

- **Scannen**
- **Export vorbereiten...**
- **Vorprüfungslinien (Quelle)...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

Entwickelt von NCluber mit ChatGPT (OpenAI). Kostenlose Nutzung; Weiterverkauf und entgeltliche Weitergabe verboten. Siehe LICENSE.txt und THIRD-PARTY.md.

[LICENSE](../LICENSE.txt) · [Third-party information](../THIRD-PARTY.md)
