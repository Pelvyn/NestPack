# NestPack

> Questo README è una traduzione automatica dall'inglese a solo scopo di riferimento; se qualcosa non è chiaro, prevalgono i README in cinese e in inglese.

**Incorpora un'intera cartella dell'app in un solo EXE.** Interfaccia WinUI 3 reale, 33 lingue dell'interfaccia, AGPL-3.0-o-successiva, avviso di sicurezza e responsabilità integrato.

NestPack è un pacchettizzatore a file singolo per Windows x64 per Windows 10/11. Scegli una cartella contenente il programma principale (un launcher o l'app stessa), e NestPack comprime l'intero albero delle directory — EXE principali, DLL, plugin, risorse e cartelle vuote — in un unico `.exe` autonomo con l'icona e le informazioni sulla versione che hai scelto.

> **Real WinUI 3**: l'interfaccia utilizza i controlli nativi di Windows App SDK / WinUI 3 (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, selettori nativi), non controlli WPF o disegnati a mano.

## Funzionalità

- **Vera app desktop WinUI 3**: App SDK Windows autonoma, sfondo Mica su Windows 11 (fallback solido su Windows 10), barra del titolo nativa, segue il tema chiaro/scuro di sistema.
- **Una cartella per un EXE**: preserva la struttura delle directory e le cartelle vuote; raccoglie il programma principale, le DLL dipendenti, i plugin e le risorse.
- **Preparato una volta, quindi avviato direttamente**: il launcher nativo `C++` estrae il payload in `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` alla prima esecuzione; i successivi avvii lanciano il programma principale dalla cache senza estrarre o verificare nuovamente.
- **Scegli un programma principale qualsiasi**: quando una cartella contiene diversi file `.exe`, scegli quale dovrebbe avviarsi.
- **Icona e informazioni sulla versione**: estrae l'icona dal programma principale per impostazione predefinita, accetta un `.ico` personalizzato e scrive il nome dell'app e la versione nelle risorse dell'eseguibile generato.
- **33 lingue dell'interfaccia**: inglese, cinese semplificato, cinese tradizionale, giapponese, coreano, spagnolo, francese, tedesco, italiano, portoghese (Brasile/Portogallo), russo, ucraino, polacco, olandese, svedese, danese, norvegese Bokmål, finlandese, ceco, slovacco, ungherese, rumeno, bulgaro, greco, turco, arabo, ebraico, hindi, indonesiano, malese, tailandese e vietnamita. Segue la lingua di visualizzazione di Windows per impostazione predefinita e può essere cambiata in Informazioni → Lingua dell'interfaccia; l'arabo passa a destra a sinistra (RTL).
- **Gestione della cache**: ispeziona, apri, elimina o svuota le cache preparate dell'app senza toccare gli EXE generati.
- **Linea di comando**: lo stesso `NestPack.exe` effettua anche il packaging dalla CLI per l'uso in CI.
- **Icona SVG disegnata a mano**: `assets/icon.svg` è un'icona vettoriale disegnata a mano (nessuna generazione di immagini tramite AI); i file PNG/ICO vengono creati localmente da essa.
- **Avviso di sicurezza e responsabilità**: mostrato nella pagina Pack e in About → Sicurezza & responsabilità in 33 lingue.

## Come funziona

1. **Pacchetto**: NestPack scansiona la cartella, crea un manifesto (percorso, dimensione, CRC32, SHA-256), comprime ogni file con Deflate grezzo, aggiunge il payload allo stub nativo e modifica le risorse di icona e versione.
2. **Primo avvio**: lo stub verifica ed estrae il payload in `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, poi scrive in modo atomico un marker `.ready`. Avvii concorrenti condividono un mutex e non estraggono due volte.
3. **Avvii successivi**: quando `.ready` esiste, lo stub avvia direttamente il programma principale dalla directory cache — senza estrazione e senza verifiche ripetute.

## Limiti

- Solo Windows 10/11 x64; i target a 32 bit e ARM64 non sono supportati.
- Limite per singolo file: 2 GB; i collegamenti simbolici e le giunzioni di directory vengono saltati.
- Gli EXE generati non sono firmati di default e possono attivare Windows SmartScreen; firmateli con il vostro certificato per le versioni pubbliche.
- La macchina target deve fornire le dipendenze runtime esterne come WebView2 Runtime o il runtime VC quando l'app pacchettizzata ne ha bisogno.
- Le vecchie cartelle della cache rimangono fino a che non vengono rimosse dalla pagina Cache o eliminate manualmente.

## Costruire

Requisiti: .NET SDK 10, i pacchetti NuGet `Microsoft.WindowsAppSDK` 2.7.2 e `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654, e facoltativamente MinGW-w64 per ricostruire il launcher `C++` dal sorgente.

Esegui lo script di build in un passaggio `pwsh -File build.ps1`; esso ripristina le risorse binarie dalle loro copie di testo `.b64`, ricostruisce lo stub nativo quando MinGW è disponibile ed esegue `dotnet build` per l'interfaccia WinUI 3. Per costruire solo l'interfaccia utente, esegui `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Il repository contiene solo file di testo; le risorse binarie come `app.ico`, `app-icon.png` e `stub.exe` vengono ripristinate automaticamente durante la build.

Uso della CLI: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Sicurezza e disclaimer

NestPack comprime e pacchetta solo i file che scegli. Non scansiona, rivede né approva ciò che impacchetti, e sei pienamente responsabile dei programmi che crei e distribuisci. Impacchetta solo software di cui ti fidi, rispetta le leggi applicabili e scansiona e firma i tuoi build prima della distribuzione. Gli EXE generati sono privi di firma per impostazione predefinita.

Leggi i termini completi in cinese e inglese in [DISCLAIMER.md](../../DISCLAIMER.md). Una traduzione localizzata è fornita in [DISCLAIMER.it.md](DISCLAIMER.it.md).

## Licenza

NestPack è rilasciato sotto la **Licenza Pubblica Generica Affero GNU v3.0 o successiva (AGPL-3.0-or-later)**; vedi [LICENSE](../../LICENSE). Componenti di terze parti: il launcher incorpora miniz (MIT); l'interfaccia utilizza Windows App SDK / WinUI 3 (MIT).

## Collegamenti

- Documentazione cinese: [README.md](../../README.md)
- Documentazione inglese: [README.en.md](../../README.en.md)
- Sicurezza e disclaimer: [DISCLAIMER.md](../../DISCLAIMER.md)
- Licenza: [LICENSE](../../LICENSE)

