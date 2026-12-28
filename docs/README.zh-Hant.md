# RomSelect

[English](../README.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [العربية](README.ar.md) · [Русский](README.ru.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Polski](README.pl.md)

Windows 10/11 x64 免費 MAME ROM 收藏管理員。辨識封存檔，按類型和系統篩選，使用 MAME 檢查並匯出遊戲及相依項目，不修改來源。

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.10

- 支援 13 種語言的可搜尋離線說明，解釋命令、表格欄位、篩選、檢查及匯出。
- 啟動時自動檢查 GitHub 更新，預設啟用且可關閉；未經確認不會下載或安裝。
- 公開儲存庫隱藏 GitHub 權杖設定，已儲存權杖的刪除選項除外。
- 清楚顯示 Markdown 版本說明，固定顯示版本及大小，提供本地化文字與英文備用。
- 透過 Ko-fi 自願支持開發；GitHub 使用英文並提供多語文件。

## 安裝 / 更新

[Releases](https://github.com/NNCluber/RomSelect/releases)

從 Releases 下載並執行安裝程式。選擇語言及資料夾，或略過設定。瀏覽目錄不需要 MAME，檢查時需要。

設定 → 更新 → 檢查更新。公開儲存庫無需帳號，私人儲存庫需要唯讀權杖。亦可選擇更新 ZIP，無需解壓縮。

保留設定、目錄、檢查紀錄及舊程式。不包含遊戲、BIOS 或 MAME。程式未簽章，SHA-256 驗證完整性而非發布者身分。

## 說明

設定 → 說明

- **掃描**
- **準備出口...**
- **預審核線（資料來源）...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

由 NCluber 在 ChatGPT（OpenAI）協助下開發。免費使用，禁止轉售及付費散布。請參閱 LICENSE.txt 與 THIRD-PARTY.md。

[LICENSE](../LICENSE.txt) · [Third-party information](../THIRD-PARTY.md)
