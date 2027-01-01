# NestPack

**Nest a whole app folder in one EXE.** Real WinUI 3 interface, 33 interface languages, AGPL-3.0-or-later, built-in security and responsibility notice.

NestPack is a Windows x64 single-file packager for Windows 10/11. Pick a folder containing the main program (a launcher or the app itself), and NestPack compresses the entire directory tree — main EXE, DLLs, plugins, resources, and empty folders — into one standalone `.exe` carrying your chosen icon and version information.

> **Real WinUI 3**: the interface uses native Windows App SDK / WinUI 3 controls (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, native pickers), not WPF or hand-drawn controls.

<!-- LANG_LINKS_START -->
**Languages / 语言:** [English](README.en.md) · [简体中文](README.md) · [繁體中文](docs/i18n/README.zh-Hant.md) · [日本語](docs/i18n/README.ja.md) · [한국어](docs/i18n/README.ko.md) · [Español](docs/i18n/README.es.md) · [Français](docs/i18n/README.fr.md) · [Deutsch](docs/i18n/README.de.md) · [Italiano](docs/i18n/README.it.md) · [Português (Brasil)](docs/i18n/README.pt-BR.md) · [Português (Portugal)](docs/i18n/README.pt-PT.md) · [Русский](docs/i18n/README.ru.md) · [Українська](docs/i18n/README.uk.md) · [Polski](docs/i18n/README.pl.md) · [Nederlands](docs/i18n/README.nl.md) · [Svenska](docs/i18n/README.sv.md) · [Dansk](docs/i18n/README.da.md) · [Norsk bokmål](docs/i18n/README.nb.md) · [Suomi](docs/i18n/README.fi.md) · [Čeština](docs/i18n/README.cs.md) · [Slovenčina](docs/i18n/README.sk.md) · [Magyar](docs/i18n/README.hu.md) · [Română](docs/i18n/README.ro.md) · [Български](docs/i18n/README.bg.md) · [Ελληνικά](docs/i18n/README.el.md) · [Türkçe](docs/i18n/README.tr.md) · [العربية](docs/i18n/README.ar.md) · [עברית](docs/i18n/README.he.md) · [हिन्दी](docs/i18n/README.hi.md) · [Bahasa Indonesia](docs/i18n/README.id.md) · [Bahasa Melayu](docs/i18n/README.ms.md) · [ไทย](docs/i18n/README.th.md) · [Tiếng Việt](docs/i18n/README.vi.md)

**Disclaimers / 安全声明:** [中文 / English](DISCLAIMER.md) · [繁體中文](docs/i18n/DISCLAIMER.zh-Hant.md) · [日本語](docs/i18n/DISCLAIMER.ja.md) · [한국어](docs/i18n/DISCLAIMER.ko.md) · [Español](docs/i18n/DISCLAIMER.es.md) · [Français](docs/i18n/DISCLAIMER.fr.md) · [Deutsch](docs/i18n/DISCLAIMER.de.md) · [Italiano](docs/i18n/DISCLAIMER.it.md) · [Português (Brasil)](docs/i18n/DISCLAIMER.pt-BR.md) · [Português (Portugal)](docs/i18n/DISCLAIMER.pt-PT.md) · [Русский](docs/i18n/DISCLAIMER.ru.md) · [Українська](docs/i18n/DISCLAIMER.uk.md) · [Polski](docs/i18n/DISCLAIMER.pl.md) · [Nederlands](docs/i18n/DISCLAIMER.nl.md) · [Svenska](docs/i18n/DISCLAIMER.sv.md) · [Dansk](docs/i18n/DISCLAIMER.da.md) · [Norsk bokmål](docs/i18n/DISCLAIMER.nb.md) · [Suomi](docs/i18n/DISCLAIMER.fi.md) · [Čeština](docs/i18n/DISCLAIMER.cs.md) · [Slovenčina](docs/i18n/DISCLAIMER.sk.md) · [Magyar](docs/i18n/DISCLAIMER.hu.md) · [Română](docs/i18n/DISCLAIMER.ro.md) · [Български](docs/i18n/DISCLAIMER.bg.md) · [Ελληνικά](docs/i18n/DISCLAIMER.el.md) · [Türkçe](docs/i18n/DISCLAIMER.tr.md) · [العربية](docs/i18n/DISCLAIMER.ar.md) · [עברית](docs/i18n/DISCLAIMER.he.md) · [हिन्दी](docs/i18n/DISCLAIMER.hi.md) · [Bahasa Indonesia](docs/i18n/DISCLAIMER.id.md) · [Bahasa Melayu](docs/i18n/DISCLAIMER.ms.md) · [ไทย](docs/i18n/DISCLAIMER.th.md) · [Tiếng Việt](docs/i18n/DISCLAIMER.vi.md)
<!-- LANG_LINKS_END -->

## Features

- **Real WinUI 3 desktop app**: self-contained Windows App SDK, Mica backdrop on Windows 11 (solid fallback on Windows 10), native title bar, follows system light/dark theme.
- **One folder to one EXE**: preserves directory structure and empty folders; gathers the main program, dependent DLLs, plugins, and resources.
- **Prepared once, then launched directly**: the native `C++` launcher extracts the payload to `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` on first run; later launches start the main program from that cache without extracting or re-verifying.
- **Choose any main program**: when a folder contains several `.exe` files, pick which one should start.
- **Icon and version information**: extracts the icon from the main program by default, accepts a custom `.ico`, and writes the app name and version into the generated executable's resources.
- **33 interface languages**: English, Simplified Chinese, Traditional Chinese, Japanese, Korean, Spanish, French, German, Italian, Portuguese (Brazil/Portugal), Russian, Ukrainian, Polish, Dutch, Swedish, Danish, Norwegian Bokmål, Finnish, Czech, Slovak, Hungarian, Romanian, Bulgarian, Greek, Turkish, Arabic, Hebrew, Hindi, Indonesian, Malay, Thai, and Vietnamese. **The default language is always Chinese or English**: Chinese Windows defaults to Simplified/Traditional Chinese, all other systems default to English; the other 31 languages can be selected manually under About → Interface language. Arabic switches to RTL.
- **Cache management**: inspect, open, delete, or clear prepared app caches without touching generated EXEs.
- **Command line**: the same `NestPack.exe` also packs from the CLI for CI use.
- **Hand-written SVG icon**: `assets/icon.svg` is a hand-drawn vector icon (no AI image generation); PNG/ICO files are rendered locally from it.
- **Security and responsibility notice**: shown on the Pack page and on About → Security & responsibility in 33 languages.

## How it works

1. **Pack**: NestPack scans the folder, builds a manifest (path, size, CRC32, SHA-256), compresses each file with raw Deflate, appends the payload to the native stub, and patches the icon and version resources.
2. **First launch**: the stub verifies and extracts the payload into `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, then atomically writes a `.ready` marker. Concurrent launches share a mutex and do not extract twice.
3. **Later launches**: when `.ready` exists, the stub starts the main program from the cache directory directly — no extraction and no repeated verification.

## Limits

- Windows 10/11 x64 only; 32-bit and ARM64 targets are not supported.
- Single-file limit: 2 GB; symbolic links and directory junctions are skipped.
- Generated EXEs are unsigned by default and may trigger Windows SmartScreen; sign them with your own certificate for public releases.
- The target machine must provide external runtime dependencies such as WebView2 Runtime or the VC++ runtime when the packed app needs them.
- Old cache folders stay until removed from the Cache page or deleted manually.

## Build

Requirements: .NET SDK 10, the `Microsoft.WindowsAppSDK` 2.7.2 and `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654 NuGet packages, and optionally MinGW-w64 to rebuild the `C++` launcher from source.

Run the one-step build script `pwsh -File build.ps1`; it restores the binary assets from their text `.b64` copies, rebuilds the native stub when MinGW is available, and runs `dotnet build` for the WinUI 3 interface. To build only the UI, run `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. The repository stores text files only; binary assets such as `app.ico`, `app-icon.png`, and `stub.exe` are restored automatically at build time.

CLI usage: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Security and disclaimer

NestPack only compresses and packages the files you choose. It does not scan, review, or endorse what you pack, and you are fully responsible for the programs you build and distribute. Only pack software you trust, comply with applicable laws, and scan and sign your builds before distribution. Generated EXEs are unsigned by default.

Read the full Chinese and English terms in [DISCLAIMER.md](DISCLAIMER.md). Localized README and disclaimer translations are available in the `docs/i18n` directory and are linked at the top of this file.

## License

NestPack is released under the **GNU Affero General Public License v3.0 or later (AGPL-3.0-or-later)**; see [LICENSE](LICENSE). Third-party components: the launcher embeds miniz (MIT); the interface uses Windows App SDK / WinUI 3 (MIT).

## Links

- Chinese documentation: [README.md](README.md)
- English documentation: [README.en.md](README.en.md)
- Security and disclaimer: [DISCLAIMER.md](DISCLAIMER.md)
- License: [LICENSE](LICENSE)
