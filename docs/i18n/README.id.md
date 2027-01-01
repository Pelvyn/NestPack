# NestPack

> README ini adalah terjemahan mesin dari bahasa Inggris hanya untuk referensi; jika ada yang tidak jelas, README bahasa Cina dan Inggris yang berlaku.

**Sarangkan seluruh folder aplikasi dalam satu EXE.** Antarmuka WinUI 3 nyata, 33 bahasa antarmuka, AGPL-3.0-or-later, pemberitahuan keamanan dan tanggung jawab bawaan.

NestPack adalah pengemas berkas tunggal Windows x64 untuk Windows 10/11. Pilih folder yang berisi program utama (peluncur atau aplikasi itu sendiri), dan NestPack akan mengompres seluruh pohon direktori — EXE utama, DLL, plugin, sumber daya, dan folder kosong — menjadi satu `.exe` mandiri yang membawa ikon dan informasi versi yang Anda pilih.

> **Real WinUI 3**: antarmuka menggunakan kontrol Windows App SDK / WinUI 3 asli (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, pemilih asli), bukan kontrol WPF atau yang digambar sendiri.

## Fitur

- **Aplikasi desktop WinUI 3 asli**: Windows App SDK yang mandiri, latar belakang Mica di Windows 11 (cadangan solid di Windows 10), bilah judul asli, mengikuti tema terang/gelap sistem.
- **Satu folder menjadi satu EXE**: mempertahankan struktur direktori dan folder kosong; mengumpulkan program utama, DLL yang tergantung, plugin, dan sumber daya.
- **Disiapkan sekali, kemudian dijalankan langsung**: peluncur `C++` asli mengekstrak payload ke `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` saat pertama kali dijalankan; peluncuran berikutnya memulai program utama dari cache itu tanpa mengekstrak atau memverifikasi ulang.
- **Pilih program utama mana pun**: ketika sebuah folder berisi beberapa file `.exe`, pilih yang mana yang harus dijalankan terlebih dahulu.
- **Informasi ikon dan versi**: mengekstrak ikon dari program utama secara default, menerima `.ico` khusus, dan menulis nama aplikasi serta versi ke dalam sumber daya file eksekusi yang dihasilkan.
- **33 bahasa antarmuka**: Inggris, Mandarin Sederhana, Mandarin Tradisional, Jepang, Korea, Spanyol, Prancis, Jerman, Italia, Portugis (Brasil/Portugal), Rusia, Ukraina, Polandia, Belanda, Swedia, Denmark, Norwegia Bokmål, Finlandia, Ceko, Slowakia, Hungaria, Rumania, Bulgaria, Yunani, Turki, Arab, Ibrani, Hindi, Indonesia, Melayu, Thai, dan Vietnam. Secara default mengikuti bahasa tampilan Windows dan dapat diubah di Tentang → Bahasa antarmuka; Arab beralih ke RTL.
- **Manajemen cache**: periksa, buka, hapus, atau bersihkan cache aplikasi yang dipersiapkan tanpa menyentuh EXE yang dihasilkan.
- **Baris perintah**: `NestPack.exe` yang sama juga membuat paket dari CLI untuk penggunaan CI.
- **Ikon SVG buatan tangan**: `assets/icon.svg` adalah ikon vektor buatan tangan (tidak menggunakan generasi gambar AI); file PNG/ICO dihasilkan secara lokal darinya.
- **Pemberitahuan keamanan dan tanggung jawab**: ditampilkan di halaman Pack dan di Tentang → Keamanan & tanggung jawab dalam 33 bahasa.

## Bagaimana cara kerjanya

1. **Pack**: NestPack memindai folder, membuat manifest (path, ukuran, CRC32, SHA-256), mengompres setiap file dengan Deflate mentah, menambahkan payload ke stub asli, dan memperbarui ikon serta sumber daya versi.
2. **Peluncuran pertama**: stub memverifikasi dan mengekstrak payload ke `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, kemudian secara atomik menulis penanda `.ready`. Peluncuran bersamaan berbagi mutex dan tidak mengekstrak dua kali.
3. **Peluncuran berikutnya**: ketika `.ready` ada, stub langsung menjalankan program utama dari direktori cache — tanpa ekstraksi dan tanpa verifikasi ulang.

## Batas

- Hanya Windows 10/11 x64; target 32-bit dan ARM64 tidak didukung.
- Batas file tunggal: 2 GB; tautan simbolik dan sambungan direktori dilewati.
- EXE yang dihasilkan tidak ditandatangani secara default dan mungkin memicu Windows SmartScreen; tandatangani dengan sertifikat Anda sendiri untuk rilis publik.
- Mesin target harus menyediakan dependensi runtime eksternal seperti WebView2 Runtime atau VC runtime ketika aplikasi yang dikemas membutuhkannya.
- Folder cache lama tetap ada sampai dihapus dari halaman Cache atau dihapus secara manual.

## Bangun

Persyaratan: .NET SDK 10, paket NuGet `Microsoft.WindowsAppSDK` 2.7.2 dan `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654, dan opsional MinGW-w64 untuk membangun kembali peluncur `C++` dari sumber.

Jalankan skrip build satu langkah `pwsh -File build.ps1`; skrip ini mengembalikan aset biner dari salinan teksnya `.b64`, membangun kembali stub native saat MinGW tersedia, dan menjalankan `dotnet build` untuk antarmuka WinUI 3. Untuk hanya membangun UI, jalankan `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Repositori hanya menyimpan file teks; aset biner seperti `app.ico`, `app-icon.png`, dan `stub.exe` dipulihkan secara otomatis saat build.

Penggunaan CLI: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Keamanan dan penyangkalan

NestPack hanya mengompres dan mengemas file yang Anda pilih. NestPack tidak memindai, meninjau, atau menyetujui apa yang Anda kemas, dan Anda sepenuhnya bertanggung jawab atas program yang Anda buat dan distribusikan. Hanya kemas perangkat lunak yang Anda percayai, patuhi hukum yang berlaku, dan pindai serta tandatangani build Anda sebelum distribusi. EXE yang dihasilkan tidak ditandatangani secara default.

Baca seluruh istilah dalam bahasa Cina dan Inggris di [DISCLAIMER.md](../../DISCLAIMER.md). Terjemahan yang dilokalisasi disediakan di [DISCLAIMER.id.md](DISCLAIMER.id.md).

## Lisensi

NestPack dirilis di bawah **GNU Affero General Public License v3.0 atau yang lebih baru (AGPL-3.0-or-later)**; lihat [LICENSE](../../LICENSE). Komponen pihak ketiga: launcher menyertakan miniz (MIT); antarmuka menggunakan Windows App SDK / WinUI 3 (MIT).

## Tautan

- Dokumentasi bahasa Mandarin: [README.md](../../README.md)
- Dokumentasi bahasa Inggris: [README.en.md](../../README.en.md)
- Keamanan dan penyangkalan: [DISCLAIMER.md](../../DISCLAIMER.md)
- Lisensi: [LICENSE](../../LICENSE)

