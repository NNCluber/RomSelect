# RomSelect

[English](../README.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [العربية](README.ar.md) · [Русский](README.ru.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Polski](README.pl.md)

Windows 10/11 x64 向けの無料 MAME ROM コレクション管理ツール。アーカイブを識別し、ジャンルやシステムで絞り込み、MAME で監査し、元のファイルを変更せずゲームと依存関係を出力します。

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.10

- 13 言語の検索可能なオフラインヘルプ。操作、列、フィルター、監査、エクスポートを説明します。
- 起動時の GitHub 更新確認を既定で有効にし、設定で変更可能。確認なしにダウンロードやインストールは行いません。
- 公開リポジトリでは保存済みトークンの削除を除き、GitHub トークン設定を非表示にします。
- 読みやすい Markdown リリースノート、バージョンとサイズの固定表示、英語フォールバック付き翻訳。
- Ko-fi による任意の支援、英語の GitHub と多言語ドキュメント。

## インストール / アップデート

[Releases](https://github.com/NNCluber/RomSelect/releases)

Releases からセットアップをダウンロードして実行します。言語とフォルダーを選ぶか設定をスキップします。カタログは MAME 不要、監査には必要です。

設定 → 更新 → 更新を確認。公開リポジトリはアカウント不要、非公開の場合は読み取りトークンが必要です。更新 ZIP を展開せず選択することもできます。

設定、カタログ、監査結果、以前の実行ファイルは保持されます。ゲーム、BIOS、MAME は含まれません。実行ファイルは未署名で、SHA-256 は完全性を確認しますが発行者の身元は保証しません。

## ヘルプ

設定 → ヘルプ

- **スキャン**
- **エクスポートを準備しています...**
- **事前監査行 (ソース)...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

NCluber が ChatGPT (OpenAI) の助けを借りて開発。無料利用可、転売・有償再配布は禁止。LICENSE.txt と THIRD-PARTY.md を参照。

[LICENSE](../LICENSE.txt) · [Third-party information](../THIRD-PARTY.md)
