# Deploy lên IIS

Một site IIS chạy cả API và giao diện Vue (API phục vụ thư mục `wwwroot`), nên không cần cấu hình CORS hay proxy.

## 1. Chuẩn bị server (làm một lần)

1. Cài **ASP.NET Core Hosting Bundle 9** (kèm .NET 9 runtime + IIS module), rồi chạy `iisreset`.
2. Cài MySQL 8 và tạo database `elearning` cùng user riêng (hoặc dùng MySQL có sẵn).
3. Tạo 2 thư mục:
   - `C:\inetpub\ELearning` : code của website.
   - `D:\ELearningData\uploads` : **nơi lưu file tài liệu và tệp đính kèm**, nằm ngoài website để publish không làm mất file.
4. Trong IIS Manager:
   - Tạo **Application Pool** (ví dụ `ELearning`), **.NET CLR version = No Managed Code**.
   - Tạo **Website** trỏ vào `C:\inetpub\ELearning`, dùng pool vừa tạo.
5. Cấp quyền ghi cho pool lên thư mục lưu file (PowerShell quản trị):
   ```powershell
   icacls "D:\ELearningData" /grant "IIS AppPool\ELearning:(OI)(CI)M"
   ```
   Thiếu quyền này, upload sẽ báo lỗi 500.

## 2. Build và publish (trên máy build)

```powershell
.\deploy\publish-iis.ps1 -Output .\publish
```
Script build Vue, publish API và copy giao diện vào `publish\wwwroot`. Sau đó copy toàn bộ nội dung `publish` vào `C:\inetpub\ELearning`.

Khi cập nhật bản mới: dừng website (hoặc đặt file `app_offline.htm`), copy đè, bật lại. **Không xóa** `appsettings.Production.json` trên server.

## 3. Cấu hình production trên server

Tạo `C:\inetpub\ELearning\appsettings.Production.json` từ file mẫu `src\ELearning.API\appsettings.Production.example.json`:

| Mục | Ý nghĩa |
|---|---|
| `ConnectionStrings:Default` | Chuỗi kết nối MySQL |
| `Database:ServerVersion` | Khớp loại MySQL, ví dụ `8.0.36-mysql` hoặc `10.11.0-mariadb` |
| `Jwt:Key` | Chuỗi ngẫu nhiên tối thiểu 32 ký tự, **không dùng giá trị mẫu** |
| `Storage:RootPath` | Thư mục lưu file, ví dụ `D:\ELearningData\uploads` |
| `Upload:MaxFileSizeMb` | Dung lượng tối đa mỗi lần upload (MB) |

Muốn đổi dung lượng upload tối đa, sửa **cả hai** nơi cho khớp: `Upload:MaxFileSizeMb` và `maxAllowedContentLength` (byte) trong `web.config`.

Có thể đặt biến môi trường thay cho file JSON (ví dụ `Storage__RootPath`, `Jwt__Key`, `ConnectionStrings__Default`) bằng Configuration Editor của IIS.

Lần chạy đầu API tự tạo bảng và dữ liệu mẫu (tài khoản mẫu trong README). **Đổi mật khẩu các tài khoản mẫu ngay.** Nếu dùng EF Migrations thì API tự `Migrate()` khi khởi động.

## 4. File được lưu ở đâu

- Thư mục `Storage:RootPath`, mỗi file mang tên ngẫu nhiên (ví dụ `a3f9...c1.pdf`).
- Tên gốc, mã `DOC-xxxxxx`, bộ phận, loại tài liệu... nằm trong MySQL.
- Tệp đính kèm kế hoạch đào tạo nằm chung thư mục.

**Sao lưu cả thư mục file lẫn database**, thiếu một bên sẽ mất liên kết giữa tài liệu và file.

## 5. Lỗi thường gặp

| Hiện tượng | Nguyên nhân / cách xử lý |
|---|---|
| 500.30 / 500.31 khi mở site | Chưa cài Hosting Bundle 9, hoặc pool đang để .NET CLR version khác `No Managed Code` |
| 404.13 khi upload file lớn | `maxAllowedContentLength` trong `web.config` nhỏ hơn dung lượng file |
| Upload báo lỗi 500 | Pool chưa có quyền ghi vào `Storage:RootPath` |
| Mở `/plans/3` hoặc `/view/5` bị 404 | Thiếu thư mục `wwwroot` (chưa copy giao diện vào) |
| Không đăng nhập được, báo lỗi kết nối | Sai `ConnectionStrings:Default` hoặc MySQL chưa mở cổng |
| Log chi tiết | Bật `stdoutLogEnabled="true"` trong `web.config` (phần `aspNetCore`) rồi xem thư mục `logs` |
