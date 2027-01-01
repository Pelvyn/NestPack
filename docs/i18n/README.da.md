# NestPack

> Denne README er en maskinoversættelse fra engelsk kun til reference; hvis noget er uklart, har de kinesiske og engelske READMEs forrang.

**Indlejre en hel app-mappe i én EXE.** Ægte WinUI 3-interface, 33 grænsefladesprog, AGPL-3.0-eller-senere, indbygget sikkerheds- og ansvarsmeddelelse.

NestPack er en Windows x64 enkelt-fil pakkemager til Windows 10/11. Vælg en mappe, der indeholder hovedprogrammet (en launcher eller selve appen), og NestPack komprimerer hele mappestrukturen — hoved-EXE, DLL'er, plugins, ressourcer og tomme mapper — til én selvstændig `.exe` med dit valgte ikon og versionsoplysninger.

> **Ægte WinUI 3**: grænsefladen bruger native Windows App SDK / WinUI 3-kontroller (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, native pickere), ikke WPF eller håndtegnede kontroller.

## Funktioner

- **Ægte WinUI 3 desktop-app**: selvstændig Windows App SDK, Mica-baggrund på Windows 11 (solidt fallback på Windows 10), oprindelig titellinje, følger systemets lys/mørk tema.
- **En mappe til én EXE**: bevarer mappestrukturen og tomme mapper; samler hovedprogrammet, afhængige DLL'er, plugins og ressourcer.
- **Forberedt én gang, derefter lanceret direkte**: den native `C++` launcher udtrækker payloaden til `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` ved første kørsel; efterfølgende lanceringer starter hovedprogrammet fra den cache uden at udtrække eller genverificere.
- **Vælg et hvilket som helst hovedprogram**: når en mappe indeholder flere `.exe`-filer, vælg hvilken der skal starte.
- **Ikon- og versionsoplysninger**: henter som standard ikonet fra hovedprogrammet, accepterer en brugerdefineret `.ico`, og skriver app-navnet og versionen ind i den genererede eksekverbs ressourcer.
- **33 brugerfladesprog**: Engelsk, Forenklet kinesisk, Traditionelt kinesisk, Japansk, Koreansk, Spansk, Fransk, Tysk, Italiensk, Portugisisk (Brasilien/Portugal), Russisk, Ukrainsk, Polsk, Hollandsk, Svensk, Dansk, Norsk Bokmål, Finsk, Tjekkisk, Slovakisk, Ungarsk, Rumænsk, Bulgarsk, Græsk, Tyrkisk, Arabisk, Hebraisk, Hindi, Indonesisk, Malaysisk, Thai og Vietnamesisk. Følger som standard Windows-visningssprog og kan ændres under Om → Brugerfladesprog; Arabisk skifter til RTL.
- **Cachestyring**: inspicer, åbn, slet eller ryd forberedte app-caches uden at røre ved genererede EXE-filer.
- **Kommandolinje**: den samme `NestPack.exe` pakker også fra CLI til CI-brug.
- **Håndtegnet SVG-ikon**: `assets/icon.svg` er et håndtegnet vektorikon (ingen AI-billedgenerering); PNG/ICO-filer gengives lokalt fra det.
- **Sikkerheds- og ansvarsmeddelelse**: vist på Pakkesiden og på Om → Sikkerhed & ansvar på 33 sprog.

## Hvordan det fungerer

1. **Pak**: NestPack scanner mappen, bygger en manifestfil (sti, størrelse, CRC32, SHA-256), komprimerer hver fil med raw Deflate, tilføjer payloaden til den native stub og ændrer ikon- og versionsressourcerne.
2. **Første opstart**: stubben verificerer og udtrækker payloaden til `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, og skriver derefter atomisk en `.ready` marker. Samtidige opstarter deler en mutex og udtrækker ikke to gange.
3. **Senere opstarter**: når `.ready` findes, starter stubben hovedprogrammet fra cachedirectoryet direkte — ingen udpakning og ingen gentagen verifikation.

## Grænser

- Kun Windows 10/11 x64; 32-bit og ARM64 mål understøttes ikke.
- Enkeltfil-grænse: 2 GB; symbolske links og mappeforbindelser springes over.
- Genererede EXE-filer er som standard usignerede og kan udløse Windows SmartScreen; underskriv dem med dit eget certifikat til offentlige udgivelser.
- Målmaskinen skal levere eksterne runtime-afhængigheder såsom WebView2 Runtime eller VC-runtime, når den pakkede app har brug for dem.
- Gamle cache-mapper forbliver, indtil de fjernes fra Cache-siden eller slettes manuelt.

## Byg

Krav: .NET SDK 10, `Microsoft.WindowsAppSDK` 2.7.2 og `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654 NuGet-pakkerne, og valgfrit MinGW-w64 for at genopbygge `C++` launcher fra kildekode.

Kør det enkelttrins opbygningsscript `pwsh -File build.ps1`; det gendanner de binære filer fra deres tekstkopier `.b64`, genopbygger den native stub når MinGW er tilgængelig, og kører `dotnet build` for WinUI 3-grænsefladen. For kun at bygge brugergrænsefladen, kør `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Lageret gemmer kun tekstfiler; binære filer som `app.ico`, `app-icon.png` og `stub.exe` gendannes automatisk under byggetiden.

CLI-brug: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Sikkerhed og ansvarsfraskrivelse

NestPack komprimerer og pakker kun de filer, du vælger. Det scanner, gennemgår eller godkender ikke det, du pakker, og du er fuldt ansvarlig for de programmer, du bygger og distribuerer. Pak kun software, du har tillid til, overhold gældende love, og scan og signer dine builds inden distribution. Genererede EXE-filer er som standard usignerede.

Læs de fulde kinesiske og engelske vilkår i [DISCLAIMER.md](../../DISCLAIMER.md). En lokaliseret oversættelse er angivet i [DISCLAIMER.da.md](DISCLAIMER.da.md).

## Licens

NestPack udgives under **GNU Affero General Public License v3.0 eller senere (AGPL-3.0-or-later)**; se [LICENSE](../../LICENSE). Tredjepartskomponenter: launcher'en indlejrer miniz (MIT); interfacet bruger Windows App SDK / WinUI 3 (MIT).

## Links

- Kinesisk dokumentation: [README.md](../../README.md)
- Engelsk dokumentation: [README.en.md](../../README.en.md)
- Sikkerhed og ansvarsfraskrivelse: [DISCLAIMER.md](../../DISCLAIMER.md)
- Licens: [LICENSE](../../LICENSE)

