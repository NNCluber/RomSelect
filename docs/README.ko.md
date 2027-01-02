# RomSelect

[English](../README.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [العربية](README.ar.md) · [Русский](README.ru.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Polski](README.pl.md)

Windows 10/11 x64용 무료 MAME ROM 컬렉션 관리자입니다. 압축 파일을 식별하고 장르와 시스템으로 필터링하며, MAME으로 검사하고 원본을 수정하지 않고 게임과 종속성을 내보냅니다.

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.11

- 지원되는 모든 언어에서 자동 사전 검사의 활성화/비활성화 표시를 수정했습니다.
- 동적 검사, 진행 및 확인 메시지, 다운로드 크기와 파일 대화 상자 레이블을 개선했습니다.
- 13개 언어의 누락된 번역 키를 보완하고 회귀 테스트를 추가했습니다.

## 설치 / 업데이트

[Releases](https://github.com/NNCluber/RomSelect/releases)

Releases에서 설치 프로그램을 다운로드해 실행합니다. 언어와 폴더를 선택하거나 설정을 건너뜁니다. 카탈로그에는 MAME이 선택 사항이며 검사에는 필요합니다.

설정 → 업데이트 → 업데이트 확인. 공개 저장소는 계정이 필요 없고 비공개 저장소는 읽기 전용 토큰이 필요합니다. 압축을 풀지 않고 업데이트 ZIP을 선택할 수도 있습니다.

설정, 카탈로그, 검사 결과 및 이전 실행 파일은 유지됩니다. 게임, BIOS 또는 MAME은 포함되지 않습니다. 실행 파일은 서명되지 않았으며 SHA-256은 무결성만 확인합니다.

## 도움말

설정 → 도움말

- **스캔**
- **내보내기 준비...**
- **사전 감사 라인(출처)...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

NCluber가 ChatGPT (OpenAI)의 도움으로 개발했습니다. 무료 이용 가능, 재판매 및 유료 재배포 금지. LICENSE.txt 및 THIRD-PARTY.md 참조.

[LICENSE](../LICENSE.txt) · [Third-party information](../THIRD-PARTY.md)
