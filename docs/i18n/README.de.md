# NestPack

> Dieses README ist eine maschinelle Übersetzung aus dem Englischen nur zu Referenzzwecken; wenn etwas unklar ist, haben die chinesischen und englischen READMEs Vorrang.

**Verschachteln Sie einen gesamten App-Ordner in einer EXE.** Echte WinUI 3-Oberfläche, 33 Benutzeroberflächensprachen, AGPL-3.0-oder-später, integrierte Sicherheits- und Haftungshinweise.

NestPack ist ein Windows x64 Einzel-Datei-Programmpacker für Windows 10/11. Wählen Sie einen Ordner, der das Hauptprogramm (einen Launcher oder die App selbst) enthält, und NestPack komprimiert den gesamten Verzeichnisbaum – Haupt-EXE, DLLs, Plugins, Ressourcen und leere Ordner – in eine einzelne `.exe`-Datei, die Ihr gewähltes Symbol und Ihre Versionsinformationen enthält.

> **Echtes WinUI 3**: Die Schnittstelle verwendet native Windows App SDK / WinUI 3-Steuerelemente (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, native Auswahlelemente), nicht WPF oder selbst gezeichnete Steuerelemente.

## Funktionen

- **Echte WinUI 3 Desktop-App**: eigenständiges Windows App SDK, Mica-Hintergrund auf Windows 11 (stabile Alternative auf Windows 10), native Titelleiste, folgt dem Systemlicht-/Dunkelmodus.
- **Ein Ordner zu einer EXE**: behält Verzeichnisstruktur und leere Ordner; sammelt das Hauptprogramm, abhängige DLLs, Plugins und Ressourcen.
- **Einmal vorbereitet, dann direkt gestartet**: Der native `C++`-Launcher extrahiert die Nutzlast beim ersten Start nach `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`; spätere Starts starten das Hauptprogramm aus diesem Cache, ohne erneut zu extrahieren oder zu überprüfen.
- **Wähle ein Hauptprogramm**: Wenn ein Ordner mehrere `.exe`-Dateien enthält, wähle aus, welche gestartet werden soll.
- **Symbol- und Versionsinformationen**: Extrahiert standardmäßig das Symbol aus dem Hauptprogramm, akzeptiert ein benutzerdefiniertes `.ico` und schreibt den App-Namen und die Version in die Ressourcen der generierten ausführbaren Datei.
- **33 Schnittstellensprachen**: Englisch, Vereinfachtes Chinesisch, Traditionelles Chinesisch, Japanisch, Koreanisch, Spanisch, Französisch, Deutsch, Italienisch, Portugiesisch (Brasilien/Portugal), Russisch, Ukrainisch, Polnisch, Niederländisch, Schwedisch, Dänisch, Norwegisches Bokmål, Finnisch, Tschechisch, Slowakisch, Ungarisch, Rumänisch, Bulgarisch, Griechisch, Türkisch, Arabisch, Hebräisch, Hindi, Indonesisch, Malaiisch, Thailändisch und Vietnamesisch. Standardmäßig folgt es der Anzeigesprache von Windows und kann unter „Info → Schnittstellensprache“ gewechselt werden; Arabisch wechselt auf RTL.
- **Cache-Verwaltung**: vorbereitete App-Caches überprüfen, öffnen, löschen oder leeren, ohne generierte EXEs zu berühren.
- **Befehlszeile**: dasselbe `NestPack.exe` packt auch über die CLI für die Nutzung in CI.
- **Handgezeichnetes SVG-Symbol**: `assets/icon.svg` ist ein handgezeichnetes Vektor-Symbol (keine KI-Bilderzeugung); PNG/ICO-Dateien werden lokal aus ihm gerendert.
- **Sicherheits- und Verantwortlichkeits-Hinweis**: wird auf der Pack-Seite und unter Über → Sicherheit & Verantwortung in 33 Sprachen angezeigt.

## Wie es funktioniert

1. **Pack**: NestPack scannt den Ordner, erstellt ein Manifest (Pfad, Größe, CRC32, SHA-256), komprimiert jede Datei mit rohem Deflate, hängt die Nutzlast an den nativen Stub an und patcht das Symbol- und Versionsressourcen.
2. **Erster Start**: Der Stub überprüft und extrahiert die Nutzlast in `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` und schreibt anschließend atomar einen `.ready`-Marker. Gleichzeitige Starts teilen einen Mutex und extrahieren nicht zweimal.
3. **Spätere Starts**: Wenn `.ready` existiert, startet der Stub das Hauptprogramm direkt aus dem Cache-Verzeichnis – keine Extraktion und keine wiederholte Überprüfung.

## Grenzen

- Nur Windows 10/11 x64; 32-Bit- und ARM64-Ziele werden nicht unterstützt.
- Einzeldatei-Limit: 2 GB; symbolische Links und Verzeichnisverknüpfungen werden übersprungen.
- Generierte EXEs sind standardmäßig nicht signiert und können Windows SmartScreen auslösen; signieren Sie sie mit Ihrem eigenen Zertifikat für öffentliche Veröffentlichungen.
- Die Zielmaschine muss externe Laufzeitabhängigkeiten wie WebView2 Runtime oder die VC-Laufzeit bereitstellen, wenn die gepackte App sie benötigt.
- Alte Cache-Ordner bleiben bestehen, bis sie auf der Cache-Seite entfernt oder manuell gelöscht werden.

## Bauen

Anforderungen: .NET SDK 10, die `Microsoft.WindowsAppSDK` 2.7.2- und `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654-NuGet-Pakete und optional MinGW-w64, um den `C++`-Launcher aus dem Quellcode neu zu erstellen.

Führen Sie das einstufige Build-Skript `pwsh -File build.ps1` aus; es stellt die Binärressourcen aus ihren Text-`.b64`-Kopien wieder her, baut das native Stub neu, wenn MinGW verfügbar ist, und führt `dotnet build` für die WinUI 3-Oberfläche aus. Um nur die Benutzeroberfläche zu bauen, führen Sie `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64` aus. Das Repository speichert nur Textdateien; Binärressourcen wie `app.ico`, `app-icon.png` und `stub.exe` werden während des Build-Vorgangs automatisch wiederhergestellt.

CLI-Nutzung: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Sicherheit und Haftungsausschluss

NestPack komprimiert und paketiert nur die Dateien, die Sie auswählen. Es durchsucht, überprüft oder unterstützt nicht, was Sie paketieren, und Sie sind voll verantwortlich für die Programme, die Sie erstellen und vertreiben. Packen Sie nur Software, der Sie vertrauen, halten Sie sich an geltende Gesetze und scannen und signieren Sie Ihre Builds vor der Verteilung. Generierte EXEs sind standardmäßig nicht signiert.

Lesen Sie die vollständigen chinesischen und englischen Bedingungen in [DISCLAIMER.md](../../DISCLAIMER.md). Eine lokalisierte Übersetzung wird in [DISCLAIMER.de.md](DISCLAIMER.de.md) bereitgestellt.

## Lizenz

NestPack wird unter der **GNU Affero General Public License v3.0 oder später (AGPL-3.0-or-later)** veröffentlicht; siehe [LICENSE](../../LICENSE). Drittanbieter-Komponenten: Der Launcher integriert miniz (MIT); die Benutzeroberfläche verwendet Windows App SDK / WinUI 3 (MIT).

## Links

- Chinesische Dokumentation: [README.md](../../README.md)
- Englische Dokumentation: [README.en.md](../../README.en.md)
- Sicherheit und Haftungsausschluss: [DISCLAIMER.md](../../DISCLAIMER.md)
- Lizenz: [LICENSE](../../LICENSE)

