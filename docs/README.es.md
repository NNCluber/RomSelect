# RomSelect

[English](../README.md) · [Français](README.fr.md) · [Deutsch](README.de.md) · [Italiano](README.it.md) · [Español](README.es.md) · [Português](README.pt.md) · [العربية](README.ar.md) · [Русский](README.ru.md) · [简体中文](README.zh-Hans.md) · [繁體中文](README.zh-Hant.md) · [日本語](README.ja.md) · [한국어](README.ko.md) · [Polski](README.pl.md)

Gestor gratuito de colecciones de ROM de MAME para Windows 10/11 x64. Identifica archivos, filtra por género y sistema, audita con MAME y exporta juegos y dependencias sin modificar el origen.

[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support-72a4f2?logo=kofi)](https://ko-fi.com/M6F12DAJCX)

## RomSelect 1.10

- Ayuda sin conexión en 13 idiomas con búsqueda y explicaciones de comandos, columnas, filtros, auditorías y exportaciones.
- Búsqueda automática de actualizaciones de GitHub al iniciar, habilitada por defecto y configurable; sin descarga ni instalación sin confirmación.
- Opciones de token de GitHub ocultas para repositorios públicos, salvo la eliminación del token guardado.
- Notas Markdown legibles, versión y tamaño fijos, traducciones con inglés como alternativa.
- Apoyo voluntario por Ko-fi; GitHub en inglés y documentación multilingüe.

## Instalar / Actualizaciones

[Releases](https://github.com/NNCluber/RomSelect/releases)

Descarga y ejecuta el instalador desde Releases. Elige idioma y carpetas, o pospone la configuración. MAME es opcional para el catálogo y necesario para auditorías.

Configuración → Actualizaciones → Buscar actualizaciones. No se necesita cuenta para repositorios públicos; los privados requieren token de lectura. También puedes elegir el ZIP sin extraerlo.

Se conservan configuración, catálogo, auditorías y ejecutable anterior. No incluye juegos, BIOS ni MAME. Ejecutables sin firma; SHA-256 verifica integridad, no identidad del editor.

## Ayuda

Configuración → Ayuda

- **Escanear**
- **Preparar exportación...**
- **Líneas de auditoría previa (fuente)...**

## .NET 8 · C# · WPF · SQLite

```powershell
dotnet publish .\src\RomSelect.csproj -c Release -r win-x64 --self-contained true
```

Desarrollado por NCluber con ChatGPT (OpenAI). Uso gratuito; prohibida la reventa y redistribución de pago. Consulta LICENSE.txt y THIRD-PARTY.md.

[LICENSE](../LICENSE.txt) · [Third-party information](../THIRD-PARTY.md)
