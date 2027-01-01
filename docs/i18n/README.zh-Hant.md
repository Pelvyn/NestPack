# 巢裝

> 本自述文件為英語機器翻譯版本，僅供參考；如有不清楚之處，以中文與英文自述文件為準。

**將整個應用程式資料夾打包成一個 EXE。** 真正的 WinUI 3 介面，33 種介面語言，AGPL-3.0 或更新版本，內建安全與責任通知。

NestPack 是一款適用於 Windows 10/11 的 Windows x64 單文件打包工具。選擇一個包含主程序（啟動器或應用程式本身）的資料夾，NestPack 將整個目錄樹——主 EXE、DLL、插件、資源以及空資料夾——壓縮成一個獨立的 `.exe`，並帶有您選擇的圖示和版本信息。

> **真正的 WinUI 3**：介面使用原生 Windows App SDK / WinUI 3 控制項（`NavigationView`、`InfoBar`、`ContentDialog`、`ProgressBar`、原生選擇器），而非 WPF 或手繪控制項。

## 功能

- **真正的 WinUI 3 桌面應用程式**：獨立的 Windows App SDK，在 Windows 11 上使用 Mica 背景（在 Windows 10 上使用固定替代方案），原生標題列，遵循系統亮/暗主題。
- **一個資料夾對應一個 EXE**：保留目錄結構和空資料夾；收集主程式、依賴的 DLL、外掛程式和資源。
- **準備一次，然後直接啟動**：原生 `C++` 啟動程式會在首次執行時將有效負載提取到 `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`；之後的啟動會從該快取啟動主程式，無需再次提取或驗證。
- **選擇任何主要程式**：當資料夾中包含多個 `.exe` 檔案時，選擇哪一個應該啟動。
- **圖示和版本資訊**：預設從主程式提取圖示，接受自訂 `.ico`，並將應用程式名稱和版本寫入生成的可執行檔資源中。
- **33 種介面語言**：英語、簡體中文、繁體中文、日語、韓語、西班牙語、法語、德語、義大利語、葡萄牙語（巴西/葡萄牙）、俄語、烏克蘭語、波蘭語、荷蘭語、瑞典語、丹麥語、挪威書面語、芬蘭語、捷克語、斯洛伐克語、匈牙利語、羅馬尼亞語、保加利亞語、希臘語、土耳其語、阿拉伯語、希伯來語、印地語、印尼語、馬來語、泰語和越南語。預設會跟隨 Windows 顯示語言，並可於「關於」→「介面語言」中切換；阿拉伯語會切換為從右到左顯示 (RTL)。
- **快取管理**：檢查、打開、刪除或清除已準備的應用程式快取，而不影響生成的 EXE 檔。
- **命令列**：相同的 `NestPack.exe` 也可從 CLI 打包以供 CI 使用。
- **手繪 SVG 圖示**：`assets/icon.svg` 是手繪的向量圖示（無 AI 生成圖像）；PNG/ICO 檔案是從它本地渲染的。
- **安全與責任注意事項**：在打包頁面以及「關於 → 安全與責任」中以 33 種語言顯示。

## 它是如何運作的

1. **打包**：NestPack 掃描資料夾，建立清單（路徑、大小、CRC32、SHA-256），使用原始 Deflate 壓縮每個檔案，將有效載荷附加到原生 stub，並修改圖示和版本資源。
2. **首次啟動**：啟動程序會驗證並將有效載荷解壓到 `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`，然後原子地寫入 `.ready` 標記。並行啟動會共享互斥鎖，並且不會重複解壓。
3. **後續啟動**：當 `.ready` 存在時，啟動程式會直接從快取目錄啟動主程式 — 無需解壓縮，也無需重複驗證。

## 限制

- 僅支援 Windows 10/11 x64；不支援 32 位元和 ARM64 目標。
- 單一檔案限制：2 GB；符號連結和目錄交接點會被跳過。
- 生成的 EXE 預設未簽章，可能會觸發 Windows SmartScreen；若要公開發行，請使用自己的憑證簽章。
- 目標機器必須提供外部執行時依賴，例如當打包應用需要時的 WebView2 Runtime 或 VC 執行時。
- 舊的快取資料夾會保留，直到從快取頁面移除或手動刪除。

## 建造

需求：.NET SDK 10、`Microsoft.WindowsAppSDK` 2.7.2 和 `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654 NuGet 套件，以及可選的 MinGW-w64 以從原始碼重新構建 `C++` 啟動器。

運行一步構建腳本 `pwsh -File build.ps1`；它會從文本 `.b64` 副本還原二進位資產，當 MinGW 可用時重新構建原生存根，並運行 `dotnet build` 用於 WinUI 3 介面。若只想構建 UI，請運行 `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`。此存儲庫僅存放文本檔案；二進位資產如 `app.ico`、`app-icon.png` 和 `stub.exe` 會在構建時自動還原。

CLI 使用方法: `NestPack.exe pack <source-folder> -o <output.exe> [options]`。

## 安全與免責聲明

NestPack 僅壓縮和打包您選擇的檔案。它不會掃描、審查或認可您打包的內容，您對自己建立和分發的程式負全責。僅打包您信任的軟體，遵守適用法律，並在分發前掃描和簽署您的建置。生成的 EXE 預設為未簽署。

請閱讀[DISCLAIMER.md](../../DISCLAIMER.md)中的完整中文和英文條款。[DISCLAIMER.zh-Hant.md](DISCLAIMER.zh-Hant.md)中提供了本地化翻譯。

## 許可證

NestPack 以 **GNU Affero 通用公共授權第 3.0 版或更新版本 (AGPL-3.0-or-later)** 發布；見 [LICENSE](../../LICENSE)。第三方組件：啟動器內嵌 miniz (MIT)；介面使用 Windows App SDK / WinUI 3 (MIT)。

## 連結

- 中文文件：[README.md](../../README.md)
- 英文文件：[README.en.md](../../README.en.md)
- 安全性與免責聲明：[DISCLAIMER.md](../../DISCLAIMER.md)
- 許可證：[LICENSE](../../LICENSE)

