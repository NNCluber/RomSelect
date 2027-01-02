# RomSelect

[English](../README.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [العربية](README.ar.md) · [Русский](README.ru.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Polski](README.pl.md)

Бесплатный менеджер коллекций ROM MAME для Windows 10/11 x64. Определяет архивы, фильтрует по жанру и системе, проверяет с MAME и экспортирует игры и зависимости без изменения источника.

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.11

- Исправлено отображение состояния автоматической предварительной проверки во всех языках.
- Пересмотрены динамические сообщения проверки, хода выполнения и подтверждения, размеры загрузок и диалоги файлов.
- Дополнены недостающие ключи переводов для 13 языков; добавлены регрессионные тесты.

## Установить / Обновления

[Releases](https://github.com/NNCluber/RomSelect/releases)

Скачайте и запустите установщик из Releases. Выберите язык и папки или пропустите настройку. MAME нужен для проверки, но не для каталога.

Настройки → Обновления → Проверить обновления. Для публичного репозитория аккаунт не нужен; для частного нужен токен чтения. Можно выбрать ZIP без распаковки.

Настройки, каталог, результаты проверок и предыдущий EXE сохраняются. Игры, BIOS и MAME не включены. EXE без подписи; SHA-256 проверяет целостность, но не издателя.

## Справка

Настройки → Справка

- **Сканировать**
- **Подготовить экспорт...**
- **Строки предварительного аудита (источник)...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

Разработано NCluber при помощи ChatGPT (OpenAI). Бесплатное использование; перепродажа и платное распространение запрещены. См. LICENSE.txt и THIRD-PARTY.md.

[LICENSE](../LICENSE.txt) · [Third-party information](../THIRD-PARTY.md)
