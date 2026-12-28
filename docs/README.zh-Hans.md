# RomSelect

[English](../README.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [العربية](README.ar.md) · [Русский](README.ru.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Polski](README.pl.md)

Windows 10/11 x64 免费 MAME ROM 收藏管理器。识别压缩包，按类型和系统筛选，使用 MAME 检查并导出游戏及依赖项，不修改源文件。

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.10

- 支持 13 种语言的可搜索离线帮助，解释命令、表格列、筛选、检查和导出。
- 启动时自动检查 GitHub 更新，默认启用且可关闭；未经确认不会下载或安装。
- 公开仓库隐藏 GitHub 令牌设置，已保存令牌的删除选项除外。
- 清晰显示 Markdown 发行说明，固定显示版本及大小，支持本地化说明和英语回退。
- 通过 Ko-fi 自愿支持开发；GitHub 使用英语并提供多语言文档。

## 安装 / 更新

[Releases](https://github.com/NNCluber/RomSelect/releases)

从 Releases 下载并运行安装程序。选择语言及目录，或跳过设置。目录浏览不需要 MAME，检查时需要。

设置 → 更新 → 检查更新。公开仓库无需账户，私有仓库需要只读令牌。也可选择更新 ZIP，无需解压。

保留设置、目录、检查记录及旧程序。不包含游戏、BIOS 或 MAME。程序未签名，SHA-256 验证完整性而非发布者身份。

## 帮助

设置 → 帮助

- **扫描**
- **准备出口...**
- **预审核线（来源）...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

由 NCluber 在 ChatGPT（OpenAI）协助下开发。免费使用，禁止转售及付费分发。参见 LICENSE.txt 和 THIRD-PARTY.md。

[LICENSE](../LICENSE.txt) · [Third-party information](../THIRD-PARTY.md)
