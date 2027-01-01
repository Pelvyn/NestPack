# NestPakket

> Deze README is een machinale vertaling uit het Engels ter referentie; als iets onduidelijk is, prevaleren de Chinese en Engelse READMEs.

**Pakket een volledige app-map in één EXE.** Echte WinUI 3-interface, 33 interface-talen, AGPL-3.0-of-later, ingebouwde beveiligings- en verantwoordelijksheidsmelding.

NestPack is een Windows x64 single-file packager voor Windows 10/11. Kies een map die het hoofdprogramma bevat (een launcher of de app zelf), en NestPack comprimeert de volledige directorystructuur — hoofd-EXE, DLL's, plugins, bronnen en lege mappen — in één zelfstandige `.exe` met het door jou gekozen pictogram en versie-informatie.

> **Echte WinUI 3**: de interface gebruikt native Windows App SDK / WinUI 3-besturingselementen (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, native selectievakjes), niet WPF of handgetekende besturingselementen.

## Functies

- **Echte WinUI 3 desktop-app**: zelfstandige Windows App SDK, Mica-achtergrond op Windows 11 (solide fallback op Windows 10), native titelbalk, volgt het lichte/donkere thema van het systeem.
- **Één map naar één EXE**: behoudt de mappenstructuur en lege mappen; verzamelt het hoofdprogramma, afhankelijke DLL's, plug-ins en bronnen.
- **Eenmalig voorbereid, daarna direct gestart**: de native `C++`-launcher pakt de payload bij de eerste uitvoering uit naar `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`; latere starts starten het hoofdprogramma vanuit die cache zonder opnieuw uit te pakken of te verifiëren.
- **Kies een hoofdprogramma**: wanneer een map verschillende `.exe`-bestanden bevat, kies welke moet starten.
- **Pictogram- en versie-informatie**: extraheert standaard het pictogram uit het hoofdprogramma, accepteert een aangepast `.ico` en schrijft de app-naam en versie in de bronnen van het gegenereerde uitvoerbare bestand.
- **33 interface-talen**: Engels, Vereenvoudigd Chinees, Traditioneel Chinees, Japans, Koreaans, Spaans, Frans, Duits, Italiaans, Portugees (Brazilië/Portugal), Russisch, Oekraïens, Pools, Nederlands, Zweeds, Deens, Noors Bokmål, Fins, Tsjechisch, Slowaaks, Hongaars, Roemeens, Bulgaars, Grieks, Turks, Arabisch, Hebreeuws, Hindi, Indonesisch, Maleis, Thai en Vietnamees. Volgt standaard de weergavetaal van Windows en kan worden gewijzigd via Over → Interface-taal; Arabisch schakelt over naar RTL.
- **Cachebeheer**: inspecteer, open, verwijder of wis voorbereide app-caches zonder de gegenereerde EXE-bestanden aan te raken.
- **Opdrachtregel**: dezelfde `NestPack.exe` pakt ook vanaf de CLI voor CI-gebruik.
- **Met de hand getekend SVG-pictogram**: `assets/icon.svg` is een met de hand getekend vectorpictogram (geen AI-beeldgeneratie); PNG/ICO-bestanden worden lokaal hiervan gerenderd.
- **Beveiligings- en verantwoordelijksheidsmelding**: weergegeven op de Pak-pagina en op Over → Beveiliging & verantwoordelijkheid in 33 talen.

## Hoe het werkt

1. **Verpakken**: NestPack scant de map, maakt een manifest (pad, grootte, CRC32, SHA-256), comprimeert elk bestand met raw Deflate, voegt de payload toe aan de native stub en wijzigt het pictogram en de versiebronnen.
2. **Eerste uitvoering**: de stub controleert en extraheert de payload naar `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, en schrijft vervolgens atomair een `.ready`-markering. Gelijktijdige uitvoeringen delen een mutex en extraheren niet twee keer.
3. **Latere uitvoeringen**: wanneer `.ready` bestaat, start de stub het hoofdprogramma direct vanuit de cachemap — geen extractie en geen herhaalde verificatie.

## Beperkingen

- Alleen Windows 10/11 x64; 32-bit en ARM64 doelen worden niet ondersteund.
- Limiet per enkel bestand: 2 GB; symbolische links en directory-juncties worden overgeslagen.
- Gegenereerde EXE-bestanden zijn standaard niet ondertekend en kunnen Windows SmartScreen activeren; onderteken ze met uw eigen certificaat voor publieke releases.
- De doelmachine moet externe runtime-afhankelijkheden leveren zoals WebView2 Runtime of de VC runtime wanneer de verpakte app deze nodig heeft.
- Oude cache-mappen blijven bestaan totdat ze worden verwijderd van de Cache-pagina of handmatig worden verwijderd.

## Bouwen

Vereisten: .NET SDK 10, de `Microsoft.WindowsAppSDK` 2.7.2 en `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654 NuGet-pakketten, en optioneel MinGW-w64 om de `C++`-launcher vanaf de bron opnieuw te bouwen.

Voer het één-staps buildscript `pwsh -File build.ps1` uit; het herstelt de binaire bestanden vanuit hun tekstuele `.b64` kopieën, bouwt de native stub opnieuw wanneer MinGW beschikbaar is, en voert `dotnet build` uit voor de WinUI 3-interface. Om alleen de UI te bouwen, voer `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64` uit. De repository slaat alleen tekstbestanden op; binaire bestanden zoals `app.ico`, `app-icon.png` en `stub.exe` worden automatisch hersteld tijdens het bouwen.

CLI-gebruik: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Beveiliging en disclaimer

NestPack comprimeert en verpakt alleen de bestanden die u kiest. Het scant, beoordeelt of ondersteunt niet wat u verpakt, en u bent volledig verantwoordelijk voor de programma's die u bouwt en distribueert. Verpak alleen software die u vertrouwt, houd u aan de toepasselijke wetten en scan en onderteken uw builds voordat u ze distribueert. De gegenereerde EXE-bestanden zijn standaard niet ondertekend.

Lees de volledige Chinese en Engelse voorwaarden in [DISCLAIMER.md](../../DISCLAIMER.md). Een gelokaliseerde vertaling wordt verstrekt in [DISCLAIMER.nl.md](DISCLAIMER.nl.md).

## Vergunning

NestPack wordt uitgebracht onder de **GNU Affero General Public License v3.0 of later (AGPL-3.0-of-later)**; zie [LICENSE](../../LICENSE). Componenten van derden: de launcher bevat miniz (MIT); de interface gebruikt Windows App SDK / WinUI 3 (MIT).

## Links

- Chinese documentatie: [README.md](../../README.md)
- Engelse documentatie: [README.en.md](../../README.en.md)
- Beveiliging en disclaimer: [DISCLAIMER.md](../../DISCLAIMER.md)
- Licentie: [LICENSE](../../LICENSE)

