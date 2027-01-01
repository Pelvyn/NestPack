# NestPack

> Tento README je strojový preklad z angličtiny iba na referenciu; ak je niečo nejasné, prednosť majú čínske a anglické README súbory.

**Zabaliť celú aplikáciu do jednej EXE.** Skutočné rozhranie WinUI 3, 33 jazykov rozhrania, AGPL-3.0 alebo novšia, zabudované bezpečnostné a zodpovednostné upozornenie.

NestPack je balíčkovač pre Windows x64 v jednom súbore pre Windows 10/11. Vyberte priečinok obsahujúci hlavnú aplikáciu (spúšťač alebo samotnú aplikáciu) a NestPack komprimuje celý strom priečinkov — hlavnú EXE, DLL, pluginy, zdroje a prázdne priečinky — do jedného samostatného `.exe` nesúceho vybranú ikonu a informácie o verzii.

> **Skutočný WinUI 3**: rozhranie používa natívne ovládacie prvky Windows App SDK / WinUI 3 (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, natívne výbery), nie WPF alebo ručne kreslené ovládacie prvky.

## Funkcie

- **Skutočná WinUI 3 desktopová aplikácia**: samostatný Windows App SDK, Mica pozadie vo Windows 11 (pevná náhrada vo Windows 10), natívny titulkový panel, sleduje systémovú svetlú/tmavú tému.
- **Jeden priečinok na jeden EXE**: zachováva štruktúru adresárov a prázdne priečinky; zhromažďuje hlavný program, závislé DLL, pluginy a zdroje.
- **Pripravené raz, potom spustené priamo**: natívny `C++` spúšťač extrahuje obsah do `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` pri prvom spustení; neskôr spustenie začne hlavný program z tejto cache bez ďalšieho extrahovania alebo overovania.
- **Vyberte akýkoľvek hlavný program**: keď priečinok obsahuje niekoľko `.exe` súborov, vyberte, ktorý by sa mal spustiť.
- **Informácie o ikone a verzii**: predvolene extrahuje ikonu z hlavného programu, akceptuje vlastný `.ico` a zapisuje názov aplikácie a verziu do zdrojov vytvoreného spustiteľného súboru.
- **33 používateľské rozhrania**: angličtina, zjednodušená čínština, tradičná čínština, japončina, kórejčina, španielčina, francúzština, nemčina, taliančina, portugalčina (Brazília/Portugalsko), ruština, ukrajinčina, poľština, holandčina, švédčina, dánčina, nórčina Bokmål, fínčina, čeština, slovenčina, maďarčina, rumunčina, bulharčina, gréčtina, turečtina, arabčina, hebrejčina, hindčina, indonézština, malajčina, thajčina a vietnamčina. Predvolene sa používa jazyk zobrazenia systému Windows a možno ho zmeniť v časti O programe → Jazyk rozhrania; arabčina prepína na RTL.
- **Správa cache**: skontrolujte, otvorte, vymažte alebo vyprázdnite pripravené cache aplikácií bez zásahu do generovaných EXE súborov.
- **Príkazový riadok**: ten istý `NestPack.exe` tiež balí z CLI pre použitie v CI.
- **Ručne kreslená SVG ikona**: `assets/icon.svg` je ručne kreslená vektorová ikona (žiadne generovanie obrázkov AI); súbory PNG/ICO sa z nej lokálne renderujú.
- **Oznámenie o bezpečnosti a zodpovednosti**: zobrazuje sa na stránke Pack a na About → Security & responsibility v 33 jazykoch.

## Ako to funguje

1. **Balík**: NestPack skenuje priečinok, vytvára manifest (cesta, veľkosť, CRC32, SHA-256), komprimuje každý súbor pomocou raw Deflate, pripája payload k natívnemu stubu a upravuje ikonu a verziu zdrojov.
2. **Prvé spustenie**: stub overí a extrahuje payload do `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, potom atomicky zapíše marker `.ready`. Súčasné spustenia zdieľajú mutex a neextrahujú dvakrát.
3. **Neskoršie spustenia**: keď `.ready` existuje, stub spustí hlavnú aplikáciu priamo z cache adresára — žiadna extrakcia a žiadne opakované overovanie.

## Limity

- Iba Windows 10/11 x64; 32-bitové a ARM64 cieľové platformy nie sú podporované.
- Limit jedného súboru: 2 GB; symbolické odkazy a priečinkové spojenia sa preskočia.
- Generované EXE sú predvolene nepodpísané a môžu spustiť Windows SmartScreen; pre verejné vydania ich podpíšte vlastným certifikátom.
- Cieľový počítač musí poskytovať externé bežiace závislosti, ako napríklad WebView2 Runtime alebo VC runtime, keď ich zabalená aplikácia potrebuje.
- Staré cache priečinky zostávajú, kým nebudú odstránené na stránke Cache alebo manuálne vymazané.

## Stavať

Požiadavky: .NET SDK 10, NuGet balíky `Microsoft.WindowsAppSDK` 2.7.2 a `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654, a voliteľne MinGW-w64 na opätovnú zostavu spúšťača `C++` zo zdrojového kódu.

Spustite jednotný skript na zostavenie `pwsh -File build.ps1`; obnoví binárne súbory zo svojich textových kópií `.b64`, znovu zostaví natívny stub, keď je k dispozícii MinGW, a spustí `dotnet build` pre rozhranie WinUI 3. Ak chcete zostaviť iba používateľské rozhranie, spustite `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Repozitár uchováva len textové súbory; binárne súbory ako `app.ico`, `app-icon.png` a `stub.exe` sa obnovujú automaticky počas zostavovania.

Použitie CLI: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Bezpečnosť a zrieknutie sa zodpovednosti

NestPack iba komprimuje a balí súbory, ktoré si vyberiete. Neskúma, nereviduje ani neodporúča to, čo balíte, a ste plne zodpovední za programy, ktoré vytvárate a distribuujete. Balte iba softvér, ktorému dôverujete, dodržujte platné zákony a skontrolujte a podpíšte svoje zostavy pred distribúciou. Generované EXE sú štandardne nepodpísané.

Prečítajte si úplné čínske a anglické podmienky v [DISCLAIMER.md](../../DISCLAIMER.md). Lokalizovaný preklad je uvedený v [DISCLAIMER.sk.md](DISCLAIMER.sk.md).

## Licencia

NestPack je vydaný pod **GNU Affero General Public License v3.0 alebo novšou (AGPL-3.0-or-later)**; pozri [LICENSE](../../LICENSE). Komponenty tretích strán: spúšťač obsahuje miniz (MIT); rozhranie používa Windows App SDK / WinUI 3 (MIT).

## Odkazy

- Čínska dokumentácia: [README.md](../../README.md)
- Anglická dokumentácia: [README.en.md](../../README.en.md)
- Bezpečnosť a zrieknutie sa zodpovednosti: [DISCLAIMER.md](../../DISCLAIMER.md)
- Licencia: [LICENSE](../../LICENSE)

