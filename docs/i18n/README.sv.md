# NestPack

> Denna README är en maskinöversättning från engelska endast som referens; om något är oklart gäller de kinesiska och engelska README-filerna.

**Inbädda en hel app-mapp i en EXE.** Verklig WinUI 3-gränssnitt, 33 gränssnittsspråk, AGPL-3.0-eller senare, inbyggd säkerhets- och ansvarsnotis.

NestPack är en Windows x64-enfilspackare för Windows 10/11. Välj en mapp som innehåller huvudprogrammet (en startare eller själva appen), och NestPack komprimerar hela katalogträdet — huvud-EXE, DLL:er, plugins, resurser och tomma mappar — till en fristående `.exe` som bär din valda ikon och versionsinformation.

> **Äkta WinUI 3**: gränssnittet använder inbyggda Windows App SDK / WinUI 3-kontroller (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, inbyggda väljare), inte WPF eller handritade kontroller.

## Funktioner

- **Äkta WinUI 3-skrivbordsapp**: självständig Windows App SDK, Mica-bakgrund på Windows 11 (solid fallback på Windows 10), ursprunglig titellist, följer systemets ljusa/mörka tema.
- **En mapp till en EXE**: bevarar mappstruktur och tomma mappar; samlar huvudprogrammet, beroende DLL:er, plugins och resurser.
- **Förberedd en gång, sedan startad direkt**: den ursprungliga `C++`-startaren extraherar payloaden till `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` vid första körning; senare startar den huvudprogrammet från den cachen utan att extrahera eller verifiera igen.
- **Välj vilket huvudprogram som helst**: när en mapp innehåller flera `.exe`-filer, välj vilken som ska starta.
- **Ikon- och versionsinformation**: hämtar ikonen från huvudprogrammet som standard, accepterar en anpassad `.ico`, och skriver appnamn och version i den genererade exekverbara filens resurser.
- **33 gränssnittsspråk**: Engelska, Förenklad kinesiska, Traditionell kinesiska, Japanska, Koreanska, Spanska, Franska, Tyska, Italienska, Portugisiska (Brasilien/Portugal), Ryska, Ukrainska, Polska, Nederländska, Svenska, Danska, Norska Bokmål, Finska, Tjeckiska, Slovakiska, Ungerska, Rumänska, Bulgarska, Grekiska, Turkiska, Arabiska, Hebreiska, Hindi, Indonesiska, Malayiska, Thailändska och Vietnamesiska. Följer Windows visningsspråk som standard och kan bytas under Om → Gränssnittsspråk; Arabiska byter till RTL.
- **Cache-hantering**: inspektera, öppna, ta bort eller rensa förberedda appcacher utan att röra de genererade EXE-filerna.
- **Kommandorad**: samma `NestPack.exe` paketerar också från CLI för CI-användning.
- **Handritad SVG-ikon**: `assets/icon.svg` är en handritad vektorikon (ingen AI-bildgenerering); PNG/ICO-filer renderas lokalt från den.
- **Säkerhets- och ansvarsinformation**: visas på Pack-sidan och på Om → Säkerhet & ansvar på 33 språk.

## Hur det fungerar

1. **Paket**: NestPack skannar mappen, skapar en manifestfil (sökväg, storlek, CRC32, SHA-256), komprimerar varje fil med raw Deflate, bifogar nyttolasten till det inbyggda stubbprogrammet och patchar ikonen och versionsresurserna.
2. **Första start**: stubben verifierar och extraherar nyttolasten till `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, och skriver sedan atomiskt en `.ready`-markör. Samtidiga startförsök delar en mutex och extraherar inte två gånger.
3. **Senare starter**: När `.ready` existerar startar stubben huvudprogrammet direkt från cachekatalogen — ingen extraktion och ingen upprepad verifiering.

## Gränser

- Endast Windows 10/11 x64; 32-bitars och ARM64-mål stöds inte.
- Begränsning för enskild fil: 2 GB; symboliska länkar och kataloganslutningar hoppas över.
- Genererade EXE-filer är som standard osignerade och kan utlösa Windows SmartScreen; signera dem med ditt eget certifikat för offentliga versioner.
- Målmaskinen måste tillhandahålla externa runtimeberoenden som WebView2 Runtime eller VC-runtime när den paketerade appen behöver dem.
- Gamla cachemappar finns kvar tills de tas bort från Cache-sidan eller raderas manuellt.

## Bygg

Krav: .NET SDK 10, `Microsoft.WindowsAppSDK` 2.7.2 och `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654 NuGet-paket, och valfritt MinGW-w64 för att bygga om `C++`-startprogrammet från källkod.

Kör skriptet för enkelstegsbygge `pwsh -File build.ps1`; det återställer de binära tillgångarna från deras textbaserade `.b64` kopior, bygger om den inhemska stubben när MinGW är tillgängligt, och kör `dotnet build` för WinUI 3-gränssnittet. För att bara bygga användargränssnittet, kör `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Förvaret lagrar endast textfiler; binära tillgångar som `app.ico`, `app-icon.png` och `stub.exe` återställs automatiskt vid byggtid.

CLI-användning: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Säkerhet och ansvarsfriskrivning

NestPack komprimerar och paketerar endast de filer du väljer. Det skannar, granskar eller godkänner inte vad du paketerar, och du är fullt ansvarig för de program du skapar och distribuerar. Packa endast programvara du litar på, följ gällande lagar och skanna och signera dina byggnader innan distribution. Genererade EXE-filer är som standard osignerade.

Läs de fullständiga kinesiska och engelska villkoren i [DISCLAIMER.md](../../DISCLAIMER.md). En lokaliserad översättning finns i [DISCLAIMER.sv.md](DISCLAIMER.sv.md).

## Licens

NestPack släpps under **GNU Affero General Public License v3.0 eller senare (AGPL-3.0-or-later)**; se [LICENSE](../../LICENSE). Tredjepartskomponenter: startprogrammet inkluderar miniz (MIT); gränssnittet använder Windows App SDK / WinUI 3 (MIT).

## Länkar

- Kinesisk dokumentation: [README.md](../../README.md)
- Engelsk dokumentation: [README.en.md](../../README.en.md)
- Säkerhet och ansvarsfriskrivning: [DISCLAIMER.md](../../DISCLAIMER.md)
- Licens: [LICENSE](../../LICENSE)

