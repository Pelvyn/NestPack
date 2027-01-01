# NestPakk

> Denne README-en er en maskinoversettelse fra engelsk kun for referanse; hvis noe er uklart, gjelder de kinesiske og engelske README-ene.

**Pakk en hel app-mappe i én EXE.** Ekte WinUI 3-grensesnitt, 33 grensesnittspråk, AGPL-3.0-eller senere, innebygd sikkerhets- og ansvarsmerking.

NestPack er en Windows x64 enkeltfil-pakker for Windows 10/11. Velg en mappe som inneholder hovedprogrammet (en launcher eller selve appen), og NestPack komprimerer hele katalogtreet — hoved-EXE, DLL-er, plugins, ressurser og tomme mapper — til én frittstående `.exe` som bærer ditt valgte ikon og versjonsinformasjon.

> **Ekte WinUI 3**: grensesnittet bruker native Windows App SDK / WinUI 3-kontroller (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, native velgere), ikke WPF eller håndtegnede kontroller.

## Funksjoner

- **Ekte WinUI 3-skrivebordsapp**: selvstendig Windows App SDK, Mica-bakgrunn på Windows 11 (solid alternativ på Windows 10), innfødt tittellinje, følger systemets lys/mørk-tema.
- **Én mappe til én EXE**: bevarer mappestruktur og tomme mapper; samler hovedprogrammet, avhengige DLLer, plugins og ressurser.
- **Forberedt én gang, deretter startet direkte**: den innfødte `C++`-starteren pakker ut nyttelasten til `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` ved første kjøring; senere starter opp programmet fra den cachen uten å pakke ut eller verifisere på nytt.
- **Velg et hvilket som helst hovedprogram**: når en mappe inneholder flere `.exe`-filer, velg hvilken som skal starte.
- **Ikon- og versjonsinformasjon**: henter ikonet fra hovedprogrammet som standard, aksepterer en tilpasset `.ico`, og skriver app-navnet og versjon inn i den genererte kjørbare filens ressurser.
- **33 grensesnittspråk**: Engelsk, Forenklet kinesisk, Tradisjonell kinesisk, Japansk, Koreansk, Spansk, Fransk, Tysk, Italiensk, Portugisisk (Brasil/Portugal), Russisk, Ukrainsk, Polsk, Nederlandsk, Svensk, Dansk, Norsk Bokmål, Finsk, Tsjekkisk, Slovakisk, Ungarsk, Rumensk, Bulgarsk, Gresk, Tyrkisk, Arabisk, Hebraisk, Hindi, Indonesisk, Malaysisk, Thai, og Vietnamesisk. Følger Windows-visningsspråk som standard og kan byttes under Om → Grensesnittspråk; Arabisk bytter til RTL.
- **Cache-administrasjon**: inspiser, åpne, slette eller tømme ferdiglagrede app-cacher uten å berøre genererte EXE-er.
- **Kommandolinje**: den samme `NestPack.exe` pakker også fra CLI for CI-bruk.
- **Håndtegnet SVG-ikon**: `assets/icon.svg` er et håndtegnet vektorikon (ingen AI-bildegenerering); PNG/ICO-filer gjengis lokalt fra det.
- **Sikkerhets- og ansvarsmerknad**: vist på Pakk-siden og under Om → Sikkerhet & ansvar på 33 språk.

## Hvordan det fungerer

1. **Pakk**: NestPack skanner mappen, bygger en manifestfil (sti, størrelse, CRC32, SHA-256), komprimerer hver fil med rå Deflate, legger lastdataene til den native stuben, og oppdaterer ikon- og versjonsressursene.
2. **Første oppstart**: stuben verifiserer og pakker ut lastdataene til `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, og skriver deretter atomisk en `.ready`-markør. Samtidige oppstarter deler en mutex og pakker ikke ut flere ganger.
3. **Senere oppstarter**: når `.ready` eksisterer, starter stuben hovedprogrammet direkte fra cache-mappen — ingen utpakking og ingen gjentatt verifisering.

## Grenser

- Kun Windows 10/11 x64; 32-bit og ARM64 mål støttes ikke.
- Enkelfilgrense: 2 GB; symbolske lenker og katalogkoblinger blir hoppet over.
- Genererte EXE-filer er som standard usignerte og kan utløse Windows SmartScreen; signer dem med ditt eget sertifikat for offentlige utgivelser.
- Målmaskinen må tilby eksterne kjøretidsavhengigheter som WebView2 Runtime eller VC-runtime når den pakkede appen trenger dem.
- Gamle cache-mapper blir liggende til de fjernes fra Cache-siden eller slettes manuelt.

## Bygg

Krav: .NET SDK 10, `Microsoft.WindowsAppSDK` 2.7.2 og `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654 NuGet-pakker, og eventuelt MinGW-w64 for å bygge `C++`-starteren fra kildekoden.

Kjør ett-trinns bygge-skriptet `pwsh -File build.ps1`; det gjenoppretter de binære ressursene fra deres tekst `.b64` kopier, bygger på nytt den native stuben når MinGW er tilgjengelig, og kjører `dotnet build` for WinUI 3-grensesnittet. For å bygge kun brukergrensesnittet, kjør `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Lageret lagrer kun tekstfiler; binære ressurser som `app.ico`, `app-icon.png` og `stub.exe` gjenopprettes automatisk under bygging.

CLI-bruk: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Sikkerhet og ansvarsfraskrivelse

NestPack komprimerer og pakker bare filene du velger. Det skanner, vurderer eller godkjenner ikke hva du pakker, og du er fullt ansvarlig for programmene du bygger og distribuerer. Pakk kun programvare du stoler på, følg gjeldende lover, og skann og signer byggene dine før distribusjon. Genererte EXE-filer er som standard usignerte.

Les de fullstendige kinesiske og engelske vilkårene i [DISCLAIMER.md](../../DISCLAIMER.md). En lokalisert oversettelse er gitt i [DISCLAIMER.nb.md](DISCLAIMER.nb.md).

## Lisens

NestPack utgis under **GNU Affero General Public License v3.0 eller senere (AGPL-3.0-or-later)**; se [LICENSE](../../LICENSE). Tredjepartskomponenter: oppstarteren inneholder miniz (MIT); grensesnittet bruker Windows App SDK / WinUI 3 (MIT).

## Lenker

- Kinesisk dokumentasjon: [README.md](../../README.md)
- Engelsk dokumentasjon: [README.en.md](../../README.en.md)
- Sikkerhet og fraskrivelse: [DISCLAIMER.md](../../DISCLAIMER.md)
- Lisens: [LICENSE](../../LICENSE)

