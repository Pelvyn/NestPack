# NestPakkaus

> Tämä README on konekäännös englannista vain viitteeksi; jos jokin on epäselvää, kiinalaiset ja englanninkieliset README-tiedostot ovat ensisijaisia.

**Sijoita koko sovelluskansio yhteen EXE-tiedostoon.** Todellinen WinUI 3 -käyttöliittymä, 33 käyttöliittymäkieltä, AGPL-3.0-tai-uudempi, sisäänrakennettu tietoturva ja vastuullisuusilmoitus.

NestPack on Windows x64 -yksittäistiedostopaketti Windows 10/11:lle. Valitse kansio, joka sisältää pääohjelman (käynnistäjän tai itse sovelluksen), ja NestPack pakkaa koko hakemistorakenteen — pää-EXE:n, DLL:t, lisäosat, resurssit ja tyhjät kansiot — yhdeksi itsenäiseksi `.exe`, joka sisältää valitsemasi kuvakkeen ja version tiedot.

> **Aito WinUI 3**: käyttöliittymä käyttää alkuperäisiä Windows App SDK / WinUI 3 -ohjaimia (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, alkuperäiset valitsimet), ei WPF- tai käsinpiirrettyjä ohjaimia.

## Ominaisuudet

- **Aito WinUI 3 -työpöytäsovellus**: itsenäinen Windows App SDK, Mica-taustaelementti Windows 11:ssä (kiinteä vararakenne Windows 10:ssä), natiivi otsikkorivi, seuraa järjestelmän vaaleaa/tummaa teemaa.
- **Yksi kansio yhteen EXE-tiedostoon**: säilyttää kansiorakenteen ja tyhjät kansiot; kerää pääohjelman, riippuvat DLL-tiedostot, lisäosat ja resurssit.
- **Valmisteltu kerran, sitten suoraan käynnistettävä**: natiivinen `C++`-käynnistäjä purkaa sisällön `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` ensimmäisellä käynnistyskerralla; myöhemmät käynnistykset avaavat pääohjelman suoraan kyseisestä välimuistista ilman purkamista tai uudelleenvarmennusta.
- **Valitse mikä tahansa pääohjelma**: kun kansio sisältää useita `.exe`-tiedostoja, valitse, mikä niistä käynnistyy.
- **Kuva- ja versiotiedot**: poimii kuvakkeen pääohjelmasta oletuksena, hyväksyy mukautetun `.ico`-tiedoston ja kirjoittaa sovelluksen nimen ja version luotuun suoritettavaan tiedostoon.
- **33 käyttöliittymäkieltä**: englanti, yksinkertaistettu kiina, perinteinen kiina, japani, korea, espanja, ranska, saksa, italia, portugali (Brasilia/Portugali), venäjä, ukraina, puola, hollanti, ruotsi, tanska, norja (Bokmål), suomi, tsekki, slovakki, unkari, romania, Bulgaria, kreikka, turkki, arabia, heprea, hindi, indonesia, malaiji, thai ja vietnami. Se seuraa oletuksena Windowsin näyttökieltä, ja sen voi vaihtaa kohdassa Tietoja → Käyttöliittymän kieli; arabia vaihtuu oikealta vasemmalle.
- **Välimuistin hallinta**: tarkastella, avata, poistaa tai tyhjentää valmiit sovellusvälimuistit koskematta luotuihin EXE-tiedostoihin.
- **Komentorivi**: sama `NestPack.exe` pakkaa myös komentoriviltä CI-käyttöä varten.
- **Käsin piirretty SVG-ikoni**: `assets/icon.svg` on käsin piirretty vektori-ikoni (ei AI-kuvageneraatiota); PNG/ICO-tiedostot luodaan siitä paikallisesti.
- **Tietoturva- ja vastuuvastuun ilmoitus**: näytetään Pakkaa-sivulla ja Tietoja → Tietoturva & vastuu -kohdassa 33 kielellä.

## Kuinka se toimii

1. **Pakkaus**: NestPack skannaa kansion, luo manifestin (polku, koko, CRC32, SHA-256), pakkaa jokaisen tiedoston raw Deflate -menetelmällä, liittää hyötykuorman natiivistubiin ja muokkaa kuvaketta ja versiota-resursseja.
2. **Ensimmäinen käynnistys**: stub tarkistaa ja purkaa hyötykuorman kohteeseen `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, sitten kirjoittaa atomisesti `.ready`-merkin. Samanaikaiset käynnistykset jakavat mutexin, eivätkä pura kahdesti.
3. **Myöhemmät käynnistykset**: kun `.ready` on olemassa, stub käynnistää pääohjelman välimuistikansiosta suoraan — ei purkua eikä toistuvia tarkistuksia.

## Rajat

- Vain Windows 10/11 x64; 32-bittiset ja ARM64-kohteet eivät ole tuettuja.
- Yksitiedostorajoitus: 2 GB; symboliset linkit ja hakemistojunctionit ohitetaan.
- Luodut EXE-tiedostot ovat oletuksena allekirjoittamattomia ja voivat laukaista Windows SmartScreenin; allekirjoita ne omalla varmenteellasi julkisia julkaisuja varten.
- Kohdekoneen on tarjottava ulkoiset ajonaikaiset riippuvuudet, kuten WebView2 Runtime tai VC-runtime, kun pakatussa sovelluksessa niitä tarvitaan.
- Vanhat välimuistikansiot pysyvät paikallaan, kunnes ne poistetaan Välimuisti-sivulta tai manuaalisesti.

## Rakentaa

Vaatimukset: .NET SDK 10, `Microsoft.WindowsAppSDK` 2.7.2 ja `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654 NuGet-paketit sekä valinnaisesti MinGW-w64 `C++`-käynnistäjän uudelleenkokoamiseen lähdekoodista.

Suorita yksivaiheinen rakennusskripti `pwsh -File build.ps1`; se palauttaa binääritiedostot niiden tekstimuotoisista `.b64` kopioista, rakentaa natiivin stubin uudelleen, kun MinGW on saatavilla, ja suorittaa `dotnet build` WinUI 3 -käyttöliittymää varten. Rakentaaksesi vain käyttöliittymän, suorita `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Repositorio säilyttää vain tekstimuotoisia tiedostoja; binääritiedostot kuten `app.ico`, `app-icon.png` ja `stub.exe` palautetaan automaattisesti rakennusajan aikana.

Komentorivin käyttö: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Turvallisuus ja vastuuvapaus

NestPack pakkaa ja pakkaa vain ne tiedostot, jotka valitset. Se ei tarkista, arvioi tai tue pakkaamiasi tiedostoja, ja olet täysin vastuussa rakentamistasi ja jakamistasi ohjelmista. Pakkaa vain luotettavaa ohjelmistoa, noudata sovellettavia lakeja, ja tarkista ja allekirjoita rakennuksesi ennen jakelua. Luodut EXE-tiedostot ovat oletuksena allekirjoittamattomia.

Lue täydelliset kiinan- ja englanninkieliset ehdot kohdassa [DISCLAIMER.md](../../DISCLAIMER.md). Paikallinen käännös on saatavilla kohdassa [DISCLAIMER.fi.md](DISCLAIMER.fi.md).

## Lisenssi

NestPack julkaistaan **GNU Affero General Public License v3.0 tai uudemman (AGPL-3.0-or-later)** ehtojen mukaisesti; katso [LICENSE](../../LICENSE). Kolmannen osapuolen komponentit: käynnistäjä sisältää miniz (MIT); käyttöliittymä käyttää Windows App SDK:ta / WinUI 3:ta (MIT).

## Linkit

- Kiinalainen dokumentaatio: [README.md](../../README.md)
- Englanninkielinen dokumentaatio: [README.en.md](../../README.en.md)
- Turvallisuus ja vastuuvapauslauseke: [DISCLAIMER.md](../../DISCLAIMER.md)
- Lisenssi: [LICENSE](../../LICENSE)

