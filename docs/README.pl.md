# RomSelect

[English](../README.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [العربية](README.ar.md) · [Русский](README.ru.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Polski](README.pl.md)

Bezpłatny menedżer kolekcji ROM MAME dla Windows 10/11 x64. Rozpoznaje archiwa, filtruje według gatunku i systemu, sprawdza z MAME oraz eksportuje gry i zależności bez zmiany źródła.

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.10

- Przeszukiwalna pomoc offline w 13 językach: polecenia, kolumny, filtry, audyty i eksport.
- Automatyczne sprawdzanie aktualizacji GitHub przy starcie, domyślnie aktywne i konfigurowalne; pobieranie i instalacja tylko po potwierdzeniu.
- Opcje tokena GitHub ukrywane dla publicznego repozytorium z wyjątkiem usuwania zapisanego tokena.
- Czytelne notatki Markdown, stałe informacje o wersji i rozmiarze, tłumaczenia z angielskim jako zapasowym.
- Dobrowolne wsparcie przez Ko-fi; GitHub po angielsku i dokumentacja wielojęzyczna.

## Zainstaluj / Aktualizacje

[Releases](https://github.com/NNCluber/RomSelect/releases)

Pobierz i uruchom instalator z Releases. Wybierz język i foldery lub pomiń konfigurację. MAME jest opcjonalne dla katalogu i wymagane do audytów.

Ustawienia → Aktualizacje → Sprawdź aktualizacje. Publiczne repozytorium nie wymaga konta; prywatne wymaga tokena odczytu. Można też wybrać ZIP bez rozpakowywania.

Ustawienia, katalog, wyniki audytów i poprzedni plik EXE zostają zachowane. Nie zawiera gier, BIOS ani MAME. Pliki bez podpisu; SHA-256 sprawdza integralność, nie tożsamość wydawcy.

## Pomoc

Ustawienia → Pomoc

- **Skanuj**
- **Przygotuj eksport...**
- **Linie audytu wstępnego (źródło)...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

Opracował NCluber z pomocą ChatGPT (OpenAI). Bezpłatne użycie; odsprzedaż i płatna redystrybucja zabronione. Patrz LICENSE.txt i THIRD-PARTY.md.

[LICENSE](../LICENSE.txt) · [Third-party information](../THIRD-PARTY.md)
