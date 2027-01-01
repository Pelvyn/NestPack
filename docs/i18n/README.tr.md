# YuvalıkPaketi

> Bu README sadece referans amacıyla İngilizceden makine çevirisidir; herhangi bir şey anlaşılmazsa, Çince ve İngilizce README'ler geçerlidir.

**Tüm uygulama klasörünü tek bir EXE içinde yerleştirin.** Gerçek WinUI 3 arayüzü, 33 arayüz dili, AGPL-3.0-veya-daha-yeni, yerleşik güvenlik ve sorumluluk bildirimi.

NestPack, Windows 10/11 için bir Windows x64 tek dosyalık paketleyicidir. Ana programı (bir başlatıcı veya uygulamanın kendisi) içeren bir klasör seçin ve NestPack tüm dizin ağacını — ana EXE, DLL'ler, eklentiler, kaynaklar ve boş klasörler — seçtiğiniz simge ve sürüm bilgilerini taşıyan tek bir bağımsız `.exe` dosyası haline getirir.

> **Gerçek WinUI 3**: arayüz, WPF veya elle çizilmiş kontroller yerine yerel Windows App SDK / WinUI 3 kontrolleri (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, yerel seçim araçları) kullanır.

## Özellikler

- **Gerçek WinUI 3 masaüstü uygulaması**: kendi başına çalışabilen Windows App SDK, Windows 11'de Mica arka plan (Windows 10'da katı yedek), yerel başlık çubuğu, sistemin açık/koyu temasını takip eder.
- **Bir klasör, bir EXE**: dizin yapısını ve boş klasörleri korur; ana programı, bağımlı DLL'leri, eklentileri ve kaynakları toplar.
- **Bir kez hazırlanır, sonra doğrudan başlatılır**: yerel `C++` başlatıcı, ilk çalıştırmada yükü `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`'e çıkarır; sonraki başlatmalar, ana programı bu önbellekten çıkarma veya yeniden doğrulama yapmadan başlatır.
- **Herhangi bir ana programı seçin**: Bir klasör birden fazla `.exe` dosyası içeriyorsa, hangisinin başlaması gerektiğini seçin.
- **Simge ve sürüm bilgisi**: Varsayılan olarak ana programdan simgeyi çıkarır, özel bir `.ico` kabul eder ve uygulama adını ve sürümünü oluşturulan yürütülebilir dosyanın kaynaklarına yazar.
- **33 arayüz dili**: İngilizce, Basitleştirilmiş Çince, Geleneksel Çince, Japonca, Korece, İspanyolca, Fransızca, Almanca, İtalyanca, Portekizce (Brezilya/Portekiz), Rusça, Ukraynaca, Lehçe, Felemenkçe, İsveççe, Danca, Norveç Bokmål, Fince, Çekçe, Slovakça, Macarca, Romence, Bulgarca, Yunanca, Türkçe, Arapça, İbranice, Hintçe, Endonezce, Malayca, Tayca ve Vietnamca. Varsayılan olarak Windows gösterim dilini takip eder ve Hakkında → Arayüz dili altında değiştirilebilir; Arapça sağdan sola (RTL) moda geçer.
- **Önbellek yönetimi**: oluşturulmuş EXE'lere dokunmadan hazırlanmış uygulama önbelleklerini inceleyin, açın, silin veya temizleyin.
- **Komut satırı**: Aynı `NestPack.exe` ayrıca CI kullanımı için CLI'dan paketler.
- **El yapımı SVG simgesi**: `assets/icon.svg` el çizimi bir vektör simgesidir (AI ile görüntü üretimi yok); PNG/ICO dosyaları yerel olarak bundan oluşturulur.
- **Güvenlik ve sorumluluk bildirimi**: Paket sayfasında ve Hakkında → Güvenlik & sorumluluk kısmında 33 dilde gösterilir.

## Nasıl çalışır

1. **Paketleme**: NestPack klasörü tarar, bir manifest (yol, boyut, CRC32, SHA-256) oluşturur, her dosyayı raw Deflate ile sıkıştırır, yükü yerel stub'a ekler ve simge ile sürüm kaynaklarını değiştirir.
2. **İlk başlatma**: stub yükü doğrular ve `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` dizinine çıkarır, ardından atomik olarak bir `.ready` işareti yazar. Eş zamanlı başlatmalar bir mutex paylaşır ve iki kez çıkartılmaz.
3. **Sonraki başlatmalar**: `.ready` mevcut olduğunda, stub ana programı önbellek dizininden doğrudan başlatır — çıkartma yok ve tekrar doğrulama yok.

## Sınırlar

- Sadece Windows 10/11 x64; 32-bit ve ARM64 hedefleri desteklenmiyor.
- Tek dosya sınırı: 2 GB; sembolik bağlantılar ve dizin kavşakları atlanır.
- Oluşturulan EXE'ler varsayılan olarak imzasızdır ve Windows SmartScreen'i tetikleyebilir; halka açık sürümler için kendi sertifikanızla imzalayın.
- Hedef makine, paketlenmiş uygulamanın ihtiyaç duyduğu durumlarda WebView2 Runtime veya VC runtime gibi harici çalışma zamanı bağımlılıklarını sağlamalıdır.
- Eski önbellek klasörleri, Önbellek sayfasından kaldırılana veya manuel olarak silinene kadar kalır.

## İnşa etmek

Gereksinimler: .NET SDK 10, `Microsoft.WindowsAppSDK` 2.7.2 ve `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654 NuGet paketleri ve isteğe bağlı olarak `C++` başlatıcısını kaynaktan yeniden derlemek için MinGW-w64.

Tek adımlı derleme betiğini `pwsh -File build.ps1` çalıştırın; bu, ikili varlıkları metin `.b64` kopyalarından geri yükler, MinGW mevcut olduğunda yerel stubu yeniden derler ve WinUI 3 arayüzü için `dotnet build`'yi çalıştırır. Sadece UI'yı derlemek için `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`'ü çalıştırın. Depo yalnızca metin dosyalarını depolar; `app.ico`, `app-icon.png` ve `stub.exe` gibi ikili varlıklar derleme sırasında otomatik olarak geri yüklenir.

CLI kullanımı: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Güvenlik ve feragat

NestPack yalnızca seçtiğiniz dosyaları sıkıştırır ve paketler. Paketlediğiniz şeyleri taramaz, incelemez veya onaylamaz ve oluşturduğunuz ve dağıttığınız programlardan tamamen siz sorumlusunuz. Sadece güvendiğiniz yazılımları paketleyin, geçerli yasalara uyun ve dağıtımdan önce yapılarını tarayın ve imzalayın. Oluşturulan EXE dosyaları varsayılan olarak imzasızdır.

[DISCLAIMER.md](../../DISCLAIMER.md) içinde tam Çince ve İngilizce terimleri okuyun. [DISCLAIMER.tr.md](DISCLAIMER.tr.md) içinde yerelleştirilmiş bir çeviri sağlanmıştır.

## Lisans

NestPack, **GNU Affero Genel Kamu Lisansı v3.0 veya daha sonraki sürümleri (AGPL-3.0-or-later)** altında yayınlanmıştır; bkz. [LICENSE](../../LICENSE). Üçüncü taraf bileşenler: başlatıcı miniz (MIT) içerir; arayüz Windows App SDK / WinUI 3 (MIT) kullanır.

## Bağlantılar

- Çince belgeler: [README.md](../../README.md)
- İngilizce belgeler: [README.en.md](../../README.en.md)
- Güvenlik ve feragatname: [DISCLAIMER.md](../../DISCLAIMER.md)
- Lisans: [LICENSE](../../LICENSE)

