# RomSelect

[English](../README.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [العربية](README.ar.md) · [Русский](README.ru.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Polski](README.pl.md)

Gestor gratuito de coleções de ROMs MAME para Windows 10/11 x64. Identifica arquivos, filtra por género e sistema, audita com MAME e exporta jogos e dependências sem modificar a origem.

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.10

- Ajuda offline pesquisável em 13 idiomas, com explicações sobre comandos, colunas, filtros, auditorias e exportações.
- Pesquisa automática de atualizações GitHub ao iniciar, ativada por padrão e configurável; sem transferência ou instalação sem confirmação.
- Opções de token GitHub ocultas em repositórios públicos, salvo remoção de token guardado.
- Notas Markdown legíveis, versões e tamanho fixos, traduções com inglês como alternativa.
- Apoio voluntário via Ko-fi; GitHub em inglês e documentação multilingue.

## Instalar / Atualizações

[Releases](https://github.com/NNCluber/RomSelect/releases)

Transfira e execute o instalador de Releases. Escolha idioma e pastas ou ignore a configuração inicial. MAME é opcional para o catálogo e necessário para auditorias.

Configuração → Atualizações → Procurar atualizações. Repositórios públicos dispensam conta; privados exigem token de leitura. Também pode selecionar o ZIP sem extrair.

Configuração, catálogo, auditorias e executável anterior são mantidos. Não inclui jogos, BIOS ou MAME. Executáveis não assinados; SHA-256 verifica integridade, não identidade do editor.

## Ajuda

Configurações → Ajuda

- **Verificar**
- **Preparar exportação...**
- **Linhas de pré-auditoria (fonte)...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

Desenvolvido por NCluber com ChatGPT (OpenAI). Uso gratuito; revenda e redistribuição paga proibidas. Veja LICENSE.txt e THIRD-PARTY.md.

[LICENSE](../LICENSE.txt) · [Third-party information](../THIRD-PARTY.md)
