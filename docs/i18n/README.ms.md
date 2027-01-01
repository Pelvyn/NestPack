# NestPack

> README ini adalah terjemahan mesin dari bahasa Inggeris untuk rujukan sahaja; jika ada yang tidak jelas, README dalam bahasa Cina dan Inggeris adalah yang diutamakan.

**Pacakkan seluruh folder aplikasi dalam satu EXE.** Antara muka WinUI 3 sebenar, 33 bahasa antara muka, AGPL-3.0-atau-kemudian, notis keselamatan dan tanggungjawab terbina dalam.

NestPack adalah pembungkus fail tunggal Windows x64 untuk Windows 10/11. Pilih folder yang mengandungi program utama (pelancar atau aplikasi itu sendiri), dan NestPack memampatkan seluruh pokok direktori — EXE utama, DLL, pemalam, sumber, dan folder kosong — menjadi satu `.exe` berdiri sendiri yang membawa ikon dan maklumat versi pilihan anda.

> **Real WinUI 3**: antara muka menggunakan kawalan SDK Aplikasi Windows asli / WinUI 3 (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, pemilih asli), bukan WPF atau kawalan yang dilukis tangan.

## Ciri-ciri

- **Apl desktop WinUI 3 Sebenar**: SDK Apl Windows yang berdiri sendiri, latar Mica pada Windows 11 (cadangan pepejal pada Windows 10), bar tajuk asli, mengikuti tema cahaya/gelap sistem.
- **Satu folder kepada satu EXE**: mengekalkan struktur direktori dan folder kosong; mengumpulkan program utama, DLL bergantung, pemalam, dan sumber.
- **Disediakan sekali, kemudian dilancarkan terus**: pelancar `C++` asli mengekstrak muatan ke `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` pada kali pertama digunakan; pelancaran kemudian memulakan program utama dari cache itu tanpa mengekstrak atau mengesahkan semula.
- **Pilih mana-mana program utama**: apabila sebuah folder mengandungi beberapa fail `.exe`, pilih yang mana satu harus dimulakan.
- **Maklumat ikon dan versi**: mengekstrak ikon daripada program utama secara lalai, menerima `.ico` tersuai, dan menulis nama aplikasi serta versi ke dalam sumber yang dijana oleh fail boleh laksana.
- **33 bahasa antara muka**: Bahasa Inggeris, Cina Ringkas, Cina Tradisional, Jepun, Korea, Sepanyol, Perancis, Jerman, Itali, Portugis (Brazil/Portugal), Rusia, Ukraine, Poland, Belanda, Sweden, Denmark, Norway Bokmål, Finland, Czech, Slovak, Hungary, Romania, Bulgaria, Yunani, Turki, Arab, Ibrani, Hindi, Indonesia, Melayu, Thai, dan Vietnam. Mengikuti bahasa paparan Windows secara lalai dan boleh ditukar di bawah Mengenai → Bahasa antara muka; Arab bertukar ke RTL.
- **Pengurusan cache**: periksa, buka, padam, atau bersihkan cache aplikasi yang disediakan tanpa menyentuh EXE yang dijana.
- **Baris perintah**: `NestPack.exe` yang sama juga membungkus dari CLI untuk kegunaan CI.
- **Ikon SVG tulisan tangan**: `assets/icon.svg` adalah ikon vektor hasil lukisan tangan (tiada penjanaan imej AI); fail PNG/ICO dipaparkan secara tempatan daripadanya.
- **Notis keselamatan dan tanggungjawab**: dipaparkan di halaman Pack dan pada About → Security & responsibility dalam 33 bahasa.

## Bagaimana ia berfungsi

1. **Pek**: NestPack mengimbas folder, membina manifest (laluan, saiz, CRC32, SHA-256), memampatkan setiap fail dengan Deflate mentah, menambah beban muatan kepada stub asli, dan menampal ikon serta sumber versi.
2. **Pelancaran pertama**: stub memeriksa dan mengekstrak beban muatan ke dalam `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, kemudian secara atomik menulis penanda `.ready`. Pelancaran serentak berkongsi mutex dan tidak mengekstrak dua kali.
3. **Pelancaran seterusnya**: apabila `.ready` wujud, stub memulakan program utama dari direktori cache secara terus — tiada pengekstrakan dan tiada pengesahan berulang.

## Had

- Hanya Windows 10/11 x64; sasaran 32-bit dan ARM64 tidak disokong.
- Had fail tunggal: 2 GB; pautan simbolik dan persimpangan direktori diabaikan.
- EXE yang dijana tidak ditandatangani secara lalai dan mungkin mencetuskan Windows SmartScreen; tandatangani dengan sijil anda sendiri untuk pelepasan awam.
- Mesin sasaran mesti menyediakan kebergantungan runtime luaran seperti WebView2 Runtime atau VC runtime apabila aplikasi yang dibungkus memerlukannya.
- Folder cache lama kekal sehingga dikeluarkan dari halaman Cache atau dipadam secara manual.

## Bina

Keperluan: .NET SDK 10, pakej NuGet `Microsoft.WindowsAppSDK` 2.7.2 dan `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654, dan secara pilihan MinGW-w64 untuk membina semula pelancar `C++` daripada sumber.

Jalankan skrip bina satu langkah `pwsh -File build.ps1`; ia memulihkan aset binari dari salinan teks mereka `.b64`, membina semula stub asli apabila MinGW tersedia, dan menjalankan `dotnet build` untuk antara muka WinUI 3. Untuk membina hanya UI, jalankan `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Repositori hanya menyimpan fail teks; aset binari seperti `app.ico`, `app-icon.png`, dan `stub.exe` dipulihkan secara automatik semasa masa binaan.

Penggunaan CLI: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Keselamatan dan penafian

NestPack hanya memampatkan dan membungkus fail yang anda pilih. Ia tidak mengimbas, menyemak, atau menyokong apa yang anda bungkus, dan anda bertanggungjawab sepenuhnya terhadap program yang anda bina dan edarkan. Hanya bungkus perisian yang anda percayai, patuhi undang-undang yang berkenaan, serta imbas dan tandatangani binaan anda sebelum pengedaran. EXE yang dijana tidak ditandatangani secara lalai.

Baca terma penuh dalam bahasa Cina dan Inggeris di [DISCLAIMER.md](../../DISCLAIMER.md). Terjemahan yang dilokalkan disediakan di [DISCLAIMER.ms.md](DISCLAIMER.ms.md).

## Lesen

NestPack dikeluarkan di bawah **Lesen Awam Am GNU Affero v3.0 atau yang lebih baru (AGPL-3.0-or-later)**; lihat [LICENSE](../../LICENSE). Komponen pihak ketiga: pelancar menyematkan miniz (MIT); antara muka menggunakan Windows App SDK / WinUI 3 (MIT).

## Pautan

- Dokumentasi Cina: [README.md](../../README.md)
- Dokumentasi Inggeris: [README.en.md](../../README.en.md)
- Keselamatan dan penafian: [DISCLAIMER.md](../../DISCLAIMER.md)
- Lesen: [LICENSE](../../LICENSE)

