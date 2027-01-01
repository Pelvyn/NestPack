# NestPack

> Acest README este o traducere automată din engleză doar pentru referință; dacă ceva nu este clar, prevalează README-urile în chineză și engleză.

**Include un întreg folder de aplicație într-un singur fișier EXE.** Interfață reală WinUI 3, 33 de limbi de interfață, AGPL-3.0-sau-ulterior, notificare de securitate și responsabilitate integrată.

NestPack este un program de ambalare Windows x64 cu un singur fișier pentru Windows 10/11. Alegeți un folder care conține programul principal (un launcher sau aplicația însăși), iar NestPack va comprima întregul arbore de directoare — EXE-ul principal, DLL-urile, plugin-urile, resursele și folderele goale — într-un singur `.exe` independent care poartă pictograma și informațiile de versiune alese de dumneavoastră.

> **Real WinUI 3**: interfața folosește controale native Windows App SDK / WinUI 3 (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, selectori nativi), nu controale WPF sau desenate manual.

## Caracteristici

- **Adevărata aplicație desktop WinUI 3**: SDK Windows App autonom, fundal Mica pe Windows 11 (fallback solid pe Windows 10), bară de titlu nativă, urmează tema luminoasă/întunecată a sistemului.
- **Un singur folder pentru un singur EXE**: păstrează structura directoarelor și folderele goale; adună programul principal, DLL-urile dependente, pluginurile și resursele.
- **Pregătită o dată, apoi lansată direct**: launcher-ul nativ `C++` extrage payload-ul în `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` la prima rulare; lansările ulterioare pornesc programul principal din acel cache fără a extrage sau a re-verifica.
- **Alege orice program principal**: când un folder conține mai multe fișiere `.exe`, alege care ar trebui să pornească.
- **Informații despre pictogramă și versiune**: extrage implicit pictograma din programul principal, acceptă un `.ico` personalizat și scrie numele aplicației și versiunea în resursele executabilului generat.
- **33 de limbi de interfață**: Engleză, Chineză simplificată, Chineză tradițională, Japoneză, Coreeană, Spaniolă, Franceză, Germană, Italiană, Portugheză (Brazilia/Portugalia), Rusă, Ucraineană, Poloneză, Olandeză, Suedeză, Daneză, Norvegiană Bokmål, Finlandeză, Cehă, Slovacă, Maghiară, Română, Bulgară, Greacă, Turcă, Arabă, Ebraică, Hindi, Indoneziană, Malayeză, Thailandeză și Vietnameză. Urmează limba de afișare a Windows în mod implicit și poate fi schimbată din Despre → Limba interfeței; Arabă trece la RTL.
- **Gestionarea cache-ului**: inspectați, deschideți, ștergeți sau goliți cache-urile aplicațiilor pregătite fără a atinge EXE-urile generate.
- **Linie de comandă**: același `NestPack.exe` de asemenea împachetează de la CLI pentru utilizarea în CI.
- **Pictogramă SVG scrisă de mână**: `assets/icon.svg` este o pictogramă vectorială desenată manual (fără generare de imagini AI); fișierele PNG/ICO sunt generate local din aceasta.
- **Notificare de securitate și responsabilitate**: afișată pe pagina Pachetului și la Despre → Securitate și responsabilitate în 33 de limbi.

## Cum funcționează

1. **Pachetare**: NestPack scanează folderul, construiește un manifest (cale, dimensiune, CRC32, SHA-256), comprimă fiecare fișier cu Deflate pur, adaugă payload-ul la stub-ul nativ și modifică iconița și resursele de versiune.
2. **Prima lansare**: stub-ul verifică și extrage payload-ul în `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, apoi scrie atomic un marker `.ready`. Lansările concomitente împart un mutex și nu extrag de două ori.
3. **Lansări ulterioare**: când `.ready` există, stub-ul pornește programul principal direct din directorul cache — fără extragere și fără verificare repetată.

## Limite

- Doar Windows 10/11 x64; țintele pe 32 de biți și ARM64 nu sunt acceptate.
- Limita pentru fișier unic: 2 GB; legăturile simbolice și joncțiunile de directoare sunt sărite.
- EXE-urile generate nu sunt semnate implicit și pot declanșa Windows SmartScreen; semnați-le cu propriul certificat pentru versiuni publice.
- Mașina țintă trebuie să furnizeze dependențele externe de runtime precum WebView2 Runtime sau runtime-ul VC atunci când aplicația împachetată are nevoie de ele.
- Folderele vechi de cache rămân până sunt eliminate de pe pagina de Cache sau șterse manual.

## Construiește

Cerințe: .NET SDK 10, pachetele NuGet `Microsoft.WindowsAppSDK` 2.7.2 și `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654, și opțional MinGW-w64 pentru a reconstrui launcher-ul `C++` din sursă.

Rulează scriptul de construire într-un singur pas `pwsh -File build.ps1`; acesta restaurează resursele binare din copiile lor text `.b64`, reconstruiește stub-ul nativ când MinGW este disponibil și rulează `dotnet build` pentru interfața WinUI 3. Pentru a construi doar interfața, rulează `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Repositorul stochează doar fișiere text; resursele binare precum `app.ico`, `app-icon.png` și `stub.exe` sunt restaurate automat la timpul de construire.

Utilizare CLI: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Securitate și avertisment

NestPack comprimă și împachetează doar fișierele pe care le alegeți. Nu scanează, nu revizuiește și nu susține ceea ce împachetați, iar dvs. sunteți pe deplin responsabil pentru programele pe care le creați și le distribuiți. Împachetați doar software-ul în care aveți încredere, respectați legile aplicabile și scanați și semnați creațiile înainte de distribuire. Fișierele EXE generate nu sunt semnate în mod implicit.

Citiți termenii compleți în chineză și engleză în [DISCLAIMER.md](../../DISCLAIMER.md). O traducere localizată este oferită în [DISCLAIMER.ro.md](DISCLAIMER.ro.md).

## Licență

NestPack este lansat sub **Licența Publică Generală GNU Affero v3.0 sau ulterior (AGPL-3.0-or-later)**; vezi [LICENSE](../../LICENSE). Componente terțe: lansatorul încorporează miniz (MIT); interfața folosește Windows App SDK / WinUI 3 (MIT).

## Linkuri

- Documentație chineză: [README.md](../../README.md)
- Documentație în engleză: [README.en.md](../../README.en.md)
- Securitate și avertisment: [DISCLAIMER.md](../../DISCLAIMER.md)
- Licență: [LICENSE](../../LICENSE)

