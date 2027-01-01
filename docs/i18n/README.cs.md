# NestPack

> Tento README je strojový překlad z angličtiny pouze pro referenci; pokud je něco nejasné, platí čínské a anglické README.

**Nasypte celou složku aplikace do jednoho EXE.** Skutečné rozhraní WinUI 3, 33 jazyků rozhraní, AGPL-3.0-nebo-později, vestavěné bezpečnostní a odpovědnostní oznámení.

NestPack je balíčkovač pro Windows x64 s jediným souborem pro Windows 10/11. Vyberte složku obsahující hlavní program (spouštěč nebo samotnou aplikaci) a NestPack zkomprimuje celý adresářový strom — hlavní EXE, DLL, pluginy, zdroje a prázdné složky — do jednoho samostatného `.exe` s vámi vybranou ikonou a informacemi o verzi.

> **Skutečné WinUI 3**: rozhraní používá nativní ovládací prvky Windows App SDK / WinUI 3 (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, nativní výběry), nikoli ovládací prvky WPF nebo ručně kreslené ovládací prvky.

## Funkce

- **Skutečná desktopová aplikace WinUI 3**: samostatný Windows App SDK, Mica pozadí na Windows 11 (pevná záloha na Windows 10), nativní lišta titulů, následuje systémové světlé/tmavé téma.
- **Jedna složka pro jeden EXE**: zachovává strukturu adresářů a prázdné složky; shromažďuje hlavní program, závislé DLL, pluginy a zdroje.
- **Připraveno jednou, pak spuštěno přímo**: nativní spouštěč `C++` při prvním spuštění extrahuje obsah do `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`; pozdější spuštění startuje hlavní program z této cache bez extrahování nebo opětovného ověřování.
- **Vyberte jakýkoli hlavní program**: když složka obsahuje několik souborů `.exe`, vyberte, který z nich by měl být spuštěn.
- **Ikona a informace o verzi**: ve výchozím nastavení načte ikonu z hlavního programu, přijímá vlastní `.ico` a zapisuje název aplikace a verzi do prostředků vytvořeného spustitelného souboru.
- **33 uživatelských rozhraní jazyků**: angličtina, zjednodušená čínština, tradiční čínština, japonština, korejština, španělština, francouzština, němčina, italština, portugalština (Brazílie/Portugalsko), ruština, ukrajinština, polština, nizozemština, švédština, dánština, norsky Bokmål, finština, čeština, slovenština, maďarština, rumunština, bulharština, řečtina, turečtina, arabština, hebrejština, hindština, indonéština, malajština, thajština a vietnamština. Ve výchozím nastavení následuje jazyk zobrazení Windows a lze jej přepnout v části O aplikaci → Jazyk rozhraní; arabština se přepíná na RTL.
- **Správa mezipaměti**: prohlížet, otevírat, mazat nebo vymazat připravené cache aplikací, aniž byste se dotkli generovaných EXE souborů.
- **Příkazový řádek**: stejný `NestPack.exe` také balí z CLI pro použití v CI.
- **Ručně kreslená SVG ikona**: `assets/icon.svg` je ručně kreslená vektorová ikona (žádná generace obrázků AI); soubory PNG/ICO jsou z ní vykreslovány lokálně.
- **Oznámení o bezpečnosti a odpovědnosti**: zobrazuje se na stránce Pack a v sekci O aplikaci → Bezpečnost a odpovědnost ve 33 jazycích.

## Jak to funguje

1. **Balíček**: NestPack prohledá složku, vytvoří manifest (cesta, velikost, CRC32, SHA-256), každý soubor zkomprimuje pomocí surového Deflate, připojí payload k nativnímu stubu a upraví ikonu a verzi zdrojů.
2. **První spuštění**: stub ověří a extrahuje payload do `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, poté atomicky zapíše marker `.ready`. Současná spuštění sdílejí mutex a neextrahují dvakrát.
3. **Další spuštění**: pokud `.ready` existuje, stub spustí hlavní program přímo z cache adresáře — žádná extrakce a žádné opakované ověřování.

## Limity

- Pouze Windows 10/11 x64; 32bitové a ARM64 cíle nejsou podporovány.
- Limit pro jednotlivé soubory: 2 GB; symbolické odkazy a spojení adresářů jsou přeskočeny.
- Generované EXE soubory jsou ve výchozím nastavení nepodepsané a mohou aktivovat Windows SmartScreen; pro veřejná vydání je podepište vlastním certifikátem.
- Cílový počítač musí poskytovat externí runtime závislosti, jako je WebView2 Runtime nebo VC runtime, pokud je balená aplikace potřebuje.
- Staré složky mezipaměti zůstávají, dokud nejsou odstraněny na stránce Mezipaměť nebo smazány ručně.

## Stavět

Požadavky: .NET SDK 10, balíčky NuGet `Microsoft.WindowsAppSDK` 2.7.2 a `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654, a volitelně MinGW-w64 pro přestavbu spouštěče `C++` ze zdrojového kódu.

Spusťte jednorázový skript sestavení `pwsh -File build.ps1`; ten obnoví binární soubory ze svých textových `.b64` kopií, znovu sestaví nativní stub, když je k dispozici MinGW, a spustí `dotnet build` pro rozhraní WinUI 3. Chcete-li sestavit pouze uživatelské rozhraní, spusťte `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Repozitář uchovává pouze textové soubory; binární soubory jako `app.ico`, `app-icon.png` a `stub.exe` jsou automaticky obnoveny při sestavení.

Použití CLI: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Bezpečnost a prohlášení

NestPack pouze komprimuje a balí soubory, které vyberete. Neskenuje, nepřezkoumává ani neschvaluje, co balíte, a jste plně odpovědní za programy, které vytváříte a distribuujete. Balte pouze software, jemuž důvěřujete, dodržujte platné zákony a před distribucí své sestavy skenujte a podepište. Vygenerované EXE soubory jsou ve výchozím nastavení nepodepsané.

Přečtěte si úplné čínské a anglické podmínky v [DISCLAIMER.md](../../DISCLAIMER.md). Lokalizovaný překlad je uveden v [DISCLAIMER.cs.md](DISCLAIMER.cs.md).

## Licence

NestPack je vydán pod **GNU Affero General Public License v3.0 nebo pozdější (AGPL-3.0-or-later)**; viz [LICENSE](../../LICENSE). Komponenty třetích stran: spouštěč obsahuje miniz (MIT); rozhraní používá Windows App SDK / WinUI 3 (MIT).

## Odkazy

- Čínská dokumentace: [README.md](../../README.md)
- Anglická dokumentace: [README.en.md](../../README.en.md)
- Bezpečnost a prohlášení: [DISCLAIMER.md](../../DISCLAIMER.md)
- Licence: [LICENSE](../../LICENSE)

