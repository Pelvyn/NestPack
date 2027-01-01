# NestPack

> Ten plik README jest tłumaczeniem maszynowym z języka angielskiego wyłącznie w celach informacyjnych; jeśli cokolwiek jest niejasne, pierwszeństwo mają README w języku chińskim i angielskim.

**Zagnieźdź cały folder aplikacji w jednym pliku EXE.** Prawdziwy interfejs WinUI 3, 33 języki interfejsu, AGPL-3.0 lub późniejsza, wbudowane informacje o bezpieczeństwie i odpowiedzialności.

NestPack to pakowacz pojedynczych plików dla Windows x64 na Windows 10/11. Wybierz folder zawierający główny program (launcher lub samą aplikację), a NestPack skompresuje cały drzewo katalogów — główny plik EXE, DLL, wtyczki, zasoby i puste foldery — do jednego samodzielnego `.exe` z wybraną ikoną i informacjami o wersji.

> **Prawdziwe WinUI 3**: interfejs wykorzystuje natywne kontrolki Windows App SDK / WinUI 3 (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, natywne selektory), a nie WPF ani ręcznie rysowane kontrolki.

## Funkcje

- **Prawdziwa aplikacja desktopowa WinUI 3**: samodzielny Windows App SDK, tło Mica w Windows 11 (solidny odpowiednik w Windows 10), natywna belka tytułowa, dostosowuje się do systemowego motywu jasnego/ciemnego.
- **Jeden folder do jednego EXE**: zachowuje strukturę katalogów i puste foldery; gromadzi główny program, zależne DLL, wtyczki i zasoby.
- **Przygotowane raz, potem uruchamiane bezpośrednio**: natywny launcher `C++` wyodrębnia dane do `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` przy pierwszym uruchomieniu; kolejne uruchomienia startują główny program z tego cache bez wyodrębniania lub ponownego weryfikowania.
- **Wybierz dowolny główny program**: gdy folder zawiera kilka plików `.exe`, wybierz, który powinien się uruchamiać.
- **Informacje o ikonie i wersji**: domyślnie pobiera ikonę z głównego programu, akceptuje niestandardowy `.ico` i zapisuje nazwę aplikacji oraz wersję w zasobach wygenerowanego pliku wykonywalnego.
- **33 języki interfejsu**: angielski, chiński uproszczony, chiński tradycyjny, japoński, koreański, hiszpański, francuski, niemiecki, włoski, portugalski (Brazylia/Portugalia), rosyjski, ukraiński, polski, niderlandzki, szwedzki, duński, norweski bokmål, fiński, czeski, słowacki, węgierski, rumuński, bułgarski, grecki, turecki, arabski, hebrajski, hindi, indonezyjski, malajski, tajski i wietnamski. Domyślnie podąża za językiem wyświetlania systemu Windows i można go zmienić w menu Informacje → Język interfejsu; arabski przełącza się na układ od prawej do lewej (RTL).
- **Zarządzanie pamięcią podręczną**: przeglądaj, otwieraj, usuwaj lub czyść przygotowane pamięci podręczne aplikacji bez dotykania wygenerowanych plików EXE.
- **Wiersz poleceń**: to samo `NestPack.exe` pakuje również z CLI do użytku w CI.
- **Ręcznie rysowana ikona SVG**: `assets/icon.svg` to ręcznie narysowana ikona wektorowa (bez generowania obrazów AI); pliki PNG/ICO są renderowane lokalnie z niej.
- **Informacja o bezpieczeństwie i odpowiedzialności**: wyświetlana na stronie Pack oraz w sekcji O programie → Bezpieczeństwo i odpowiedzialność w 33 językach.

## Jak to działa

1. **Pakowanie**: NestPack skanuje folder, tworzy manifest (ścieżka, rozmiar, CRC32, SHA-256), kompresuje każdy plik za pomocą surowego Deflate, dołącza dane do natywnego stubu i modyfikuje zasoby ikon i wersji.
2. **Pierwsze uruchomienie**: stub weryfikuje i wypakowuje dane do `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, a następnie atomowo zapisuje znacznik `.ready`. Równoczesne uruchomienia współdzielą mutex i nie wykonują podwójnego wypakowania.
3. **Kolejne uruchomienia**: gdy istnieje `.ready`, stub uruchamia główny program bezpośrednio z katalogu cache — bez wypakowywania i bez powtórnej weryfikacji.

## Granice

- Tylko Windows 10/11 x64; cele 32-bitowe i ARM64 nie są obsługiwane.
- Limit pojedynczego pliku: 2 GB; dowiązania symboliczne i punkty połączeń katalogów są pomijane.
- Generowane pliki EXE są domyślnie niepodpisane i mogą wywołać ostrzeżenie Windows SmartScreen; podpisz je własnym certyfikatem w przypadku publicznych wydań.
- Maszyna docelowa musi zapewnić zewnętrzne zależności środowiska uruchomieniowego, takie jak WebView2 Runtime lub środowisko VC runtime, gdy spakowana aplikacja ich potrzebuje.
- Stare foldery pamięci podręcznej pozostają do momentu usunięcia ich ze strony Cache lub ręcznego skasowania.

## Budować

Wymagania: .NET SDK 10, pakiety NuGet `Microsoft.WindowsAppSDK` 2.7.2 i `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654 oraz opcjonalnie MinGW-w64 do przebudowania launchera `C++` ze źródeł.

Uruchom jednokrokowy skrypt budowania `pwsh -File build.ps1`; przywraca on binarne zasoby z ich tekstowych kopii `.b64`, przebudowuje natywny stub, gdy dostępny jest MinGW, i uruchamia `dotnet build` dla interfejsu WinUI 3. Aby zbudować jedynie interfejs użytkownika, uruchom `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Repozytorium przechowuje wyłącznie pliki tekstowe; zasoby binarne, takie jak `app.ico`, `app-icon.png` i `stub.exe`, są przywracane automatycznie w czasie budowania.

Użycie CLI: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Bezpieczeństwo i zastrzeżenie

NestPack kompresuje i pakuje tylko pliki, które wybierzesz. Nie skanuje, nie przegląda ani nie popiera tego, co pakujesz, i jesteś w pełni odpowiedzialny za programy, które tworzysz i rozpowszechniasz. Pakuj tylko oprogramowanie, któremu ufasz, przestrzegaj obowiązujących przepisów i skanuj oraz podpisuj swoje kompilacje przed dystrybucją. Generowane pliki EXE są domyślnie niepodpisane.

Przeczytaj pełne warunki w języku chińskim i angielskim w [DISCLAIMER.md](../../DISCLAIMER.md). Lokalizowane tłumaczenie jest dostępne w [DISCLAIMER.pl.md](DISCLAIMER.pl.md).

## Licencja

NestPack jest wydany na podstawie **GNU Affero General Public License v3.0 lub nowszej (AGPL-3.0-or-later)**; patrz [LICENSE](../../LICENSE). Komponenty firm trzecich: program uruchamiający zawiera miniz (MIT); interfejs korzysta z Windows App SDK / WinUI 3 (MIT).

## Linki

- Chińska dokumentacja: [README.md](../../README.md)
- Angielska dokumentacja: [README.en.md](../../README.en.md)
- Bezpieczeństwo i zastrzeżenia: [DISCLAIMER.md](../../DISCLAIMER.md)
- Licencja: [LICENSE](../../LICENSE)

