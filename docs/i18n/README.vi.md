# NestPack

> README này là bản dịch máy từ tiếng Anh chỉ để tham khảo; nếu có điều gì không rõ, README tiếng Trung và tiếng Anh sẽ được ưu tiên.

**Nhúng toàn bộ thư mục ứng dụng vào một file EXE.** Giao diện WinUI 3 thực, 33 ngôn ngữ giao diện, AGPL-3.0-hoặc-mới hơn, thông báo bảo mật và trách nhiệm tích hợp sẵn.

NestPack là một trình đóng gói đơn tệp Windows x64 cho Windows 10/11. Chọn một thư mục chứa chương trình chính (một trình khởi chạy hoặc chính ứng dụng), và NestPack sẽ nén toàn bộ cây thư mục — EXE chính, DLL, plugin, tài nguyên và các thư mục trống — thành một tệp `.exe` độc lập mang biểu tượng và thông tin phiên bản bạn chọn.

> **Real WinUI 3**: giao diện sử dụng các điều khiển gốc của Windows App SDK / WinUI 3 (`NavigationView`, `InfoBar`, `ContentDialog`, `ProgressBar`, các bộ chọn gốc), không phải WPF hay các điều khiển vẽ tay.

## Tính năng

- **Ứng dụng WinUI 3 dành cho máy tính để bàn thực sự**: ứng dụng Windows App SDK độc lập, nền Mica trên Windows 11 (dự phòng rắn trên Windows 10), thanh tiêu đề gốc, tuân theo chủ đề sáng/tối của hệ thống.
- **Một thư mục tương ứng với một tệp EXE**: giữ nguyên cấu trúc thư mục và các thư mục trống; tập hợp chương trình chính, các DLL phụ thuộc, plugin và tài nguyên.
- **Chuẩn bị một lần, sau đó khởi chạy trực tiếp**: trình khởi chạy `C++` gốc giải nén payload vào `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\` trong lần chạy đầu tiên; các lần khởi chạy sau sẽ bắt đầu chương trình chính từ bộ nhớ đệm đó mà không cần giải nén hoặc xác minh lại.
- **Chọn bất kỳ chương trình chính nào**: khi một thư mục chứa nhiều tệp `.exe`, hãy chọn tệp nào sẽ khởi động.
- **Thông tin biểu tượng và phiên bản**: trích xuất biểu tượng từ chương trình chính theo mặc định, chấp nhận `.ico` tùy chỉnh, và ghi tên ứng dụng cùng phiên bản vào các tài nguyên của tệp thực thi được tạo ra.
- **33 ngôn ngữ giao diện**: Tiếng Anh, Tiếng Trung Giản thể, Tiếng Trung Phồn thể, Tiếng Nhật, Tiếng Hàn, Tiếng Tây Ban Nha, Tiếng Pháp, Tiếng Đức, Tiếng Ý, Tiếng Bồ Đào Nha (Brazil/Bồ Đào Nha), Tiếng Nga, Tiếng Ukraina, Tiếng Ba Lan, Tiếng Hà Lan, Tiếng Thụy Điển, Tiếng Đan Mạch, Tiếng Na Uy Bokmål, Tiếng Phần Lan, Tiếng Séc, Tiếng Slovakia, Tiếng Hungary, Tiếng Romania, Tiếng Bulgaria, Tiếng Hy Lạp, Tiếng Thổ Nhĩ Kỳ, Tiếng Ả Rập, Tiếng Do Thái, Tiếng Hindi, Tiếng Indonesia, Tiếng Mã Lai, Tiếng Thái và Tiếng Việt. Mặc định tuân theo ngôn ngữ hiển thị của Windows và có thể chuyển đổi trong Giới thiệu → Ngôn ngữ giao diện; Tiếng Ả Rập chuyển sang RTL.
- **Quản lý bộ nhớ đệm**: kiểm tra, mở, xóa hoặc làm sạch bộ nhớ đệm ứng dụng đã chuẩn bị mà không chạm tới các tệp EXE đã tạo.
- **Dòng lệnh**: cùng `NestPack.exe` cũng đóng gói từ CLI để sử dụng CI.
- **Biểu tượng SVG vẽ tay**: `assets/icon.svg` là một biểu tượng vector vẽ tay (không tạo hình ảnh bằng AI); các tệp PNG/ICO được tạo ra cục bộ từ nó.
- **Thông báo về bảo mật và trách nhiệm**: được hiển thị trên trang Gói và trên About → Bảo mật & trách nhiệm bằng 33 ngôn ngữ.

## Cách thức hoạt động

1. **Đóng gói**: NestPack quét thư mục, xây dựng một bản kê khai (đường dẫn, kích thước, CRC32, SHA-256), nén từng tệp bằng Deflate thô, nối tải trọng vào stub gốc và chỉnh sửa biểu tượng cùng tài nguyên phiên bản.
2. **Lần khởi chạy đầu tiên**: stub xác minh và giải nén payload vào `%LOCALAPPDATA%\NestPack\Cache\<fingerprint>\`, sau đó ghi nguyên tử một dấu hiệu `.ready`. Các lần khởi chạy đồng thời chia sẻ một mutex và không giải nén hai lần.
3. **Khởi chạy sau**: khi `.ready` tồn tại, stub sẽ khởi động chương trình chính trực tiếp từ thư mục cache — không giải nén và không kiểm tra lại.

## Giới hạn

- Chỉ hỗ trợ Windows 10/11 x64; các mục tiêu 32-bit và ARM64 không được hỗ trợ.
- Giới hạn tập tin đơn: 2 GB; các liên kết tượng trưng và điểm nối thư mục sẽ bị bỏ qua.
- Các file EXE được tạo ra mặc định không ký và có thể kích hoạt Windows SmartScreen; hãy ký chúng bằng chứng chỉ của bạn cho các bản phát hành công khai.
- Máy đích phải cung cấp các phụ thuộc thời gian chạy bên ngoài như WebView2 Runtime hoặc VC runtime khi ứng dụng đóng gói cần chúng.
- Các thư mục cache cũ vẫn tồn tại cho đến khi bị xóa khỏi trang Cache hoặc bị xóa thủ công.

## Xây dựng

Yêu cầu: .NET SDK 10, các gói NuGet `Microsoft.WindowsAppSDK` 2.7.2 và `Microsoft.Windows.SDK.BuildTools` 10.0.26100.4654, và tùy chọn MinGW-w64 để xây dựng lại trình khởi chạy `C++` từ mã nguồn.

Chạy tập lệnh build một bước `pwsh -File build.ps1`; nó khôi phục các tài sản nhị phân từ các bản sao văn bản `.b64` của chúng, xây dựng lại stub gốc khi MinGW có sẵn, và chạy `dotnet build` cho giao diện WinUI 3. Để chỉ xây dựng giao diện người dùng, chạy `dotnet build src/NestPack.Gui/NestPack.Gui.csproj -c Debug -p:Platform=x64`. Kho lưu trữ chỉ lưu các tệp văn bản; các tài sản nhị phân như `app.ico`, `app-icon.png`, và `stub.exe` được khôi phục tự động trong thời gian build.

Cách sử dụng CLI: `NestPack.exe pack <source-folder> -o <output.exe> [options]`.

## Bảo mật và từ chối trách nhiệm

NestPack chỉ nén và đóng gói các tệp mà bạn chọn. Nó không quét, xem xét hoặc xác nhận những gì bạn đóng gói, và bạn hoàn toàn chịu trách nhiệm về các chương trình mà bạn xây dựng và phân phối. Chỉ đóng gói phần mềm mà bạn tin tưởng, tuân thủ các luật áp dụng, và quét cũng như ký các bản build của bạn trước khi phân phối. Các tệp EXE được tạo ra mặc định không được ký.

Đọc toàn bộ điều khoản bằng tiếng Trung và tiếng Anh trong [DISCLAIMER.md](../../DISCLAIMER.md). Một bản dịch địa phương được cung cấp trong [DISCLAIMER.vi.md](DISCLAIMER.vi.md).

## Giấy phép

NestPack được phát hành theo **Giấy phép Công cộng Tổng hợp GNU Affero phiên bản 3.0 hoặc mới hơn (AGPL-3.0-or-later)**; xem [LICENSE](../../LICENSE). Các thành phần bên thứ ba: trình khởi chạy nhúng miniz (MIT); giao diện sử dụng Windows App SDK / WinUI 3 (MIT).

## Liên kết

- Tài liệu bằng tiếng Trung: [README.md](../../README.md)
- Tài liệu bằng tiếng Anh: [README.en.md](../../README.en.md)
- Bảo mật và từ chối trách nhiệm: [DISCLAIMER.md](../../DISCLAIMER.md)
- Giấy phép: [LICENSE](../../LICENSE)

