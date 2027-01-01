# Fészkelőcsomag

> Ez a README gépi fordítás angolról csak tájékoztatásul; ha bármi nem világos, a kínai és angol README-k az irányadóak.

**Csomagolj egy egész alkalmazásmappát egyetlen EXE-be.** Valódi WinUI 3 felület, 33 felhasználói nyelv, AGPL-3.0-vagy-újabb, beépített biztonsági és felelősségvállalási értesítés.

A NestPack egy Windows x64 egydokumentumos csomagoló Windows 10/11-hez. Válassz ki egy mappát, amely tartalmazza a fő programot (egy indítót vagy magát az alkalmazást), és a NestPack az egész könyvtárfát — a fő EXE-t, DLL-eket, bővítményeket, erőforrásokat és üres mappákat — egyetlen önálló `.exe`-ba tömöríti, amely a választott ikont és verzióinformációkat hordozza.

> **Valódi WinUI 3**: a felület natív Windows App SDK / WinUI 3 vezérlőket használ (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, natív kiválasztók), nem WPF vagy kézzel rajzolt vezérlőket.

## Jellemzők

- **Valódi WinUI 3 asztali alkalmazás**: önálló Windows App SDK, Mica hátterű Windows 11-en (tömörített tartalék Windows 10-en), natív címsor, követi a rendszer világos/sötét témáját.
- **Egy mappa egy EXE-re**: megtartja a könyvtárszerkezetet és az üres mappákat; összegyűjti a főprogramot, a függő DLL-eket, a bővítményeket és az erőforrásokat.
- **Egyszer előkészítve, majd közvetlenül indítva**: a natív `C++` indító az első futtatáskor kicsomagolja a terhelést `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`-re; későbbi indítások a főprogramot ebből a cache-ből indítják anélkül, hogy kicsomagolnák vagy újra ellenőriznék.
- **Válasszon bármilyen fő programot**: amikor egy mappa több `.exe` fájlt tartalmaz, válassza ki, melyik indítson.
- **Ikon és verzió információ**: alapértelmezés szerint a fő programból nyeri ki az ikont, elfogad egy egyéni `.ico`-t, és beírja az alkalmazás nevét és verzióját a létrehozott végrehajtható fájl erőforrásaiba.
- **33 felhasználói felület nyelv**: angol, egyszerűsített kínai, hagyományos kínai, japán, koreai, spanyol, francia, német, olasz, portugál (Brazília/Portugália), orosz, ukrán, lengyel, holland, svéd, dán, norvég Bokmål, finn, cseh, szlovák, magyar, román, bolgár, görög, török, arab, héber, hindi, indonéz, maláj, thai és vietnami. Alapértelmezés szerint a Windows megjelenítési nyelvét követi, és az About → Felhasználói felület nyelv menüpont alatt állítható át; az arab jobbról balra (RTL) vált.
- **Gyorsítótár-kezelés**: ellenőrizze, nyissa meg, törölje vagy ürítse a kész alkalmazásgyorsítótárakat anélkül, hogy a generált EXE-fájlokhoz nyúlna.
- **Parancssor**: ugyanaz a `NestPack.exe` CLI-ből is csomagol CI használatra.
- **Kézzel rajzolt SVG ikon**: a `assets/icon.svg` kézzel rajzolt vektorgrafikus ikon (nincs AI képgenerálás); a PNG/ICO fájlok lokálisan vannak renderelve belőle.
- **Biztonsági és felelősségi közlemény**: a Pack oldalon és a Névjegy → Biztonság és felelősség menüpontban 33 nyelven jelenik meg.

## Hogyan működik

1. **Csomagolás**: A NestPack beolvassa a mappát, létrehoz egy manifestet (útvonal, méret, CRC32, SHA-256), a fájlokat raw Deflate algoritmussal tömöríti, hozzáfűzi a payloadot a natív stubhoz, és módosítja az ikont és a verzióforrásokat.
2. **Első indítás**: a stub ellenőrzi és kibontja a payloadot a `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` helyre, majd atomikusan ír egy `.ready` jelzőt. A párhuzamos indítások osztoznak egy mutexen és nem bontanak ki kétszer.
3. **Későbbi indítások**: amikor a `.ready` létezik, a stub közvetlenül a gyorsítótár könyvtárból indítja a fő programot — nincs kibontás és nincs ismételt ellenőrzés.

## Korlátok

- Csak Windows 10/11 x64; 32 bites és ARM64 célpontok nem támogatottak.
- Egylétes fájl mérete: 2 GB; a szimbolikus linkek és a könyvtárcsomópontok kihagyásra kerülnek.
- Az előállított EXE fájlok alapértelmezés szerint aláíratlanok, és előfordulhat, hogy a Windows SmartScreen figyelmezteti; a nyilvános kiadásokhoz saját tanúsítványoddal írd alá őket.
- A célgépen biztosítani kell a külső futtatási függőségeket, például a WebView2 Runtime-ot vagy a VC runtime-ot, ha a csomagolt alkalmazásnak szüksége van rájuk.
- A régi gyorsítótár-mappák megmaradnak, amíg el nem távolítják őket a Gyorsítótár oldalon vagy kézzel törlik.

## Épít

Követelmények: .NET SDK 10, a `Microsoft.WindowsAppSDK` 2.7.2 és `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654 NuGet csomagok, valamint opcionálisan MinGW-w64 a `C++` indító újrafordításához forrásból.

Futtassa az egylépéses build szkriptet `pwsh -File build.ps1`; ez visszaállítja a bináris fájlokat a szöveges `.b64` másolataikból, újraépíti a natív stubot, ha a MinGW rendelkezésre áll, és futtatja a `dotnet build`-t a WinUI 3 felülethez. Ha csak a felületet szeretné buildelni, futtassa a `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`-at. A tárhely csak szöveges fájlokat tárol; a bináris erőforrások, mint például `app.ico`, `app-icon.png` és `stub.exe`, a build során automatikusan visszaállnak.

CLI használata: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Biztonság és felelősségkizárás

A NestPack csak az általad kiválasztott fájlokat tömöríti és csomagolja. Nem vizsgálja, nem értékeli, és nem hagyja jóvá, amit csomagolsz, és teljes felelősséged a programokért, amelyeket létrehozol és terjesztesz. Csak olyan szoftvert csomagolj, amiben megbízol, tartsd be az alkalmazandó törvényeket, és ellenőrizd és írd alá a buildjeidet a terjesztés előtt. A generált EXE-k alapértelmezés szerint nincsenek aláírva.

Olvassa el a teljes kínai és angol feltételeket a [DISCLAIMER.md](../../DISCLAIMER.md)-ban. Egy lokalizált fordítás megtalálható a [DISCLAIMER.hu.md](DISCLAIMER.hu.md)-ban.

## Engedély

A NestPack a **GNU Affero General Public License v3.0 vagy későbbi (AGPL-3.0-or-later)** licenc alatt került kiadásra; lásd [LICENSE](../../LICENSE). Harmadik féltől származó összetevők: a launcher beágyazza a miniz-t (MIT); a felület a Windows App SDK / WinUI 3-at használja (MIT).

## Linkek

- Kínai dokumentáció: [README.md](../../README.md)
- Angol dokumentáció: [README.en.md](../../README.en.md)
- Biztonság és felelősségkizárás: [DISCLAIMER.md](../../DISCLAIMER.md)
- Licenc: [LICENSE](../../LICENSE)

