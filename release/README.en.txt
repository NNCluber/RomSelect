RomSelect 1.11 (1.11.0) — MAME ROM manager
Developer: NCluber • Created with the help of ChatGPT (OpenAI).
Copyright © 2026 NCluber. Free use; no resale or paid redistribution.
Source repository: https://github.com/NNCluber/RomSelect (public).
Independent of MAME and OpenAI.

Requirements: Windows 10/11 x64 desktop; self-contained C#/.NET 8/WPF/SQLite.
No separate .NET installation or administrator privileges needed for per-user installation.
ROMs, BIOS and MAME executables are not supplied. Local MAME is needed to audit ROMs.

Installation: launch RomSelect_Setup_1.11.exe, choose language, installation type, folder
and shortcuts. Configure ROM source, export and MAME folders, or skip. Export is created
when copying. The executable is not digitally signed.
Update: use RomSelect_Update_1.11.zip through Configuration > Updates > Check for updates; do not extract
manually. Version, SHA-256 and size are checked; publisher authenticity is not.
Settings, catalog, selections, logs and audit history are retained.

1.11.0
- Fixed the automatic pre-audit enabled/disabled label in every supported language.
- Reviewed dynamic audit, progress and confirmation messages, download sizes and file-dialog labels.
- Completed missing translation keys across all 13 languages; added localization regression tests.

1.10.0
- Searchable offline help in all 13 languages, including explanations of commands, columns, filters, audits and exports.
- Automatic GitHub update check at startup, enabled by default and configurable; no download or installation without confirmation.
- GitHub token controls are hidden for a public repository, except removal of a saved token.
- Readable Markdown release notes, fixed version and size information, localized notes with English fallback.
- Voluntary support via Ko-fi; English GitHub release notes and multilingual documentation.
https://ko-fi.com/M6F12DAJCX

1.9: Try GitHub anonymously first. No account or token is needed for a public
repository. If access is denied, use the saved Windows credential or offer token
configuration. Network or invalid metadata errors do not prompt for a token.

1.8: Check and download the latest stable GitHub release from the application.
Open Configuration > Updates > Check for updates > Check for the latest version on GitHub.
For the private NNCluber/RomSelect repository, create a fine-grained personal access
token restricted to RomSelect, Repository permissions: Contents (Read-only), with
an expiry date. Metadata read permission is automatic.
https://github.com/settings/personal-access-tokens/new
Save the token in Configuration > Updates > Configure GitHub access. It is masked
and stored in this user's Windows Credential Manager, not in the source or settings.
Never share it. Remove it locally or revoke it separately on GitHub.
The application compares versions, shows release notes, asks before downloading
and installing, verifies the GitHub asset size and SHA-256 and the update manifest,
and does not forward credentials to download redirects. Local ZIP remains available.
The executable is not digitally signed. A checksum verifies integrity, not publisher
identity. No background download is performed.

1.7: Correct the GitHub source repository link in About. Developer credit NCluber
is unchanged. Releases are published on GitHub; the repository remains private.

1.6: Genre and Subgenre columns and filters, row details and Arcade games only option.
Subgenre choices follow the selected genre. The built-in normalized factual classification
contains 50,368 machine IDs from CatVer 0.289; 12,365 qualify as conventional arcade
under RomSelect's rules. This is not a count of unique games or installed ROMs.
Arcade-only hides gambling, pinball, mechanical/reward machines, home consoles, computers,
devices and unclassified entries, independently of emulation/audit quality.
Neo Geo arcade games are included unless separately filtered. Export dependencies are
still resolved normally; filters do not change checked export selections.
Unknown clones may inherit their parent's category; BIOS/device dependencies do not.
Open Configuration > MAME > Update genres to download the category data, import a local
catver.ini, or restore the built-in classification. Local imports infer arcade from
category only. The built-in/downloaded classification also uses Non Mechanical Arcade.
Different MAME and genre reference versions are flagged. Categories are indicative.
Credit: progetto-SNAPS / AntoPISA and contributors, https://www.progettosnaps.net/catver/
Source: https://github.com/AntoPISA/MAME_SupportFiles
The original INI files are not redistributed. Original third-party rights remain intact.
The new labels are translated in the 13 supported languages; translations are machine
generated and may need polishing.

Operation: scan/import ROM archives, check boxes for export, highlight rows for manual
audit. Orange checkboxes indicate an existing export and require explicit replacement.
Automatic and manual MAME audits, results, pause/resume and logs; separate Neo Geo export.
Dependencies include parents, BIOS, devices and CHD. Source files are never deleted.
Good/imperfect/preliminary mean emulation quality; best available is not a guarantee
of playability. Verify the export destination as well.

Settings are in %LOCALAPPDATA%\RomSelect, including optional genre cache genres.tsv.gz.
Uninstall via Windows Apps or remove the portable executable; user data is retained.
1.5: language selection, logo, gear and credits. 1.4.1: recycled checkbox visual fix.
1.4: grouped configuration and tooltips. 1.3: improved audits and resume.
Third-party .NET/WPF/SQLite/MAME/catalog rights and licenses remain applicable.
