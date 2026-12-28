# RomSelect

[English](../README.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [العربية](README.ar.md) · [Русский](README.ru.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Polski](README.pl.md)

Gestore gratuito di raccolte ROM MAME per Windows 10/11 x64. Identifica archivi, filtra per genere e sistema, verifica con MAME ed esporta giochi e dipendenze senza modificare i sorgenti.

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.10

- Guida offline ricercabile in 13 lingue, con spiegazioni di comandi, colonne, filtri, audit ed esportazioni.
- Ricerca automatica degli aggiornamenti GitHub all’avvio, attiva per impostazione predefinita e configurabile; nessun download o installazione senza conferma.
- Opzioni del token GitHub nascoste per repository pubblici, tranne la rimozione del token salvato.
- Note Markdown leggibili, versione e dimensione sempre visibili, traduzioni con inglese come lingua di riserva.
- Supporto facoltativo su Ko-fi; GitHub in inglese e documentazione multilingue.

## Installa / Aggiornamenti

[Releases](https://github.com/NNCluber/RomSelect/releases)

Scarica ed esegui il setup da Releases. Scegli lingua e cartelle oppure salta la configurazione. MAME è facoltativo per il catalogo e necessario per gli audit.

Configurazione → Aggiornamenti → Verifica aggiornamenti. Nessun account per repository pubblici; token di sola lettura per quelli privati. In alternativa seleziona lo ZIP senza estrarlo.

Configurazione, catalogo, risultati e precedente eseguibile conservati. Nessun gioco, BIOS o MAME incluso. Eseguibili non firmati; SHA-256 verifica l’integrità, non l’identità dell’editore.

## Guida

Impostazioni → Guida

- **Scansiona**
- **Prepara esportazione...**
- **Linee di pre-audit (fonte)...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

Sviluppato da NCluber con ChatGPT (OpenAI). Uso gratuito; rivendita e redistribuzione a pagamento vietate. Vedi LICENSE.txt e THIRD-PARTY.md.

[LICENSE](../LICENSE.txt) · [Third-party information](../THIRD-PARTY.md)
