# Hệ thống E-Learning cơ bản

ASP.NET Core 9 Web API (Clean Architecture) + Vue 3 (Vite).
Ba phân hệ: **Tài liệu**, **Hồ sơ nhân viên**, **Kế hoạch đào tạo**.

## Cấu trúc

```
ELearning.sln
src/
  ELearning.Domain/          Entities, Enums, quy tắc nghiệp vụ (TrainingPlan/TrainingTask). Không phụ thuộc gì.
  ELearning.Application/     Service nghiệp vụ, DTO, interface (IAppDbContext, IFileStorage, ITokenService...).
  ELearning.Infrastructure/  EF Core (MySQL / Pomelo), JWT, băm mật khẩu PBKDF2, lưu file cục bộ, seed dữ liệu.
  ELearning.API/             Controllers, JWT auth, xử lý lỗi toàn cục, Program.cs.
client/                      Vue 3 + Vite + Pinia + Vue Router + Axios
```

Phụ thuộc: `API → Application, Infrastructure`; `Infrastructure → Application → Domain`.

## Chạy thử

Yêu cầu: .NET 9 SDK, Node 20+, MySQL 8 (có sẵn `docker-compose.yml`, xem mục Docker bên dưới).

```bash
# 0) MySQL (port 3306, DB elearning, user elearning / elearning_pw)
docker compose up -d

# 1) API  (http://localhost:5080)
cd src/ELearning.API
dotnet run

# 2) Frontend  (http://localhost:5173, tự proxy /api sang :5080)
cd client
npm install
npm run dev
```

Lần chạy đầu API tự tạo bảng trong MySQL và dữ liệu mẫu. Chuỗi kết nối nằm ở `ConnectionStrings:Default` trong `appsettings.json`. Mật khẩu mọi tài khoản mẫu: `Password@123`

| Mã NV   | Chức vụ | Ghi chú                             |
|---------|---------|-------------------------------------|
| ADMIN01 | Admin   | Quản lý nhân viên, bộ phận          |
| MGR01   | Manager | Thêm / xóa tài liệu                 |
| MEN01   | Mentor  | Giao kế hoạch, đặt lại D.D, đánh giá |
| IDL01   | IDL     | Nhân viên thực hiện kế hoạch        |
| IDL02   | IDL     |                                     |

## Chạy API bằng Docker

```bash
cp .env.example .env        # sửa JWT_KEY và mật khẩu MySQL
docker compose up -d --build
```

- `mysql`: MySQL 8.4 (có healthcheck), dữ liệu ở volume `mysql_data`.
- `api`: build từ `Dockerfile` (multi-stage, chạy non-root), cổng `http://localhost:5080`. Chờ MySQL healthy rồi mới khởi động; lần đầu tự tạo bảng + dữ liệu mẫu.
- File tài liệu tải lên nằm ở volume `uploads_data` (`/data/uploads`), nên không mất khi tạo lại container.
- Cấu hình truyền qua biến môi trường kiểu `Jwt__Key`, `ConnectionStrings__Default`... (ghi đè `appsettings.json`).
- Frontend vẫn chạy `npm run dev` (proxy `/api` → `localhost:5080`).
- Chỉ chạy DB để dev API ngoài Docker: `docker compose up -d mysql`.

## Quy tắc nghiệp vụ đã cài

**Tài liệu**
- Manager / Admin đẩy tài liệu (PDF, video, Excel, Word, PowerPoint, ảnh, âm thanh, txt, zip...). Chỉ nhận đuôi file trong allowlist (`Application/Common/Models/FileTypes.cs`).
- Mỗi lần đẩy lên sinh **mã mới** `DOC-000001...`; **tên hiển thị = tên nhập + ngày đẩy lên** (VD `Quy trình an toàn - 2026-12-03`) nên không trùng với bản cũ.
- Tìm theo **tên hoặc mã**, lọc theo bộ phận và loại file. Một bộ phận có nhiều tài liệu.
- Xem trực tiếp PDF / video / ảnh / âm thanh (video hỗ trợ tua), tải về các loại còn lại.

**Hồ sơ nhân viên**: mã NV, họ tên, bộ phận, chức vụ (Manager / IDL / Mentor / Admin), ngày sinh, giới tính, điện thoại, email, địa chỉ, ngày vào làm. Admin thêm / sửa / vô hiệu hóa / đặt lại mật khẩu.

**Kế hoạch đào tạo**
1. Mentor giao cho nhân viên một kế hoạch gồm nhiều **kế hoạch nhỏ**, mỗi cái có **D.D (deadline)**.
2. Nhân viên được giao tự đánh dấu từng kế hoạch nhỏ hoàn thành / chưa.
3. Kế hoạch nhỏ **quá hạn** thì nhân viên không đánh dấu được nữa; mentor **đặt lại D.D mới** (lưu lịch sử đổi hạn, kèm lý do).
4. Khi mọi kế hoạch nhỏ hoàn thành, kế hoạch chuyển sang *Chờ đánh giá*; mentor đánh giá **Pass / Fail** (kèm nhận xét). Sau đó khóa, không sửa được.

## Phân quyền

| Chức năng | Admin | Manager | Mentor | IDL |
|---|:-:|:-:|:-:|:-:|
| Xem / tìm / tải tài liệu | ✔ | ✔ | ✔ | ✔ |
| Thêm / xóa tài liệu | ✔ | ✔ | | |
| Xem hồ sơ nhân viên | ✔ | ✔ | ✔ | |
| Sửa hồ sơ nhân viên, bộ phận | ✔ | | | |
| Giao kế hoạch, đặt lại D.D, đánh giá | ✔ (kế hoạch bất kỳ) | | ✔ (kế hoạch mình giao) | |
| Xem kế hoạch đào tạo | tất cả | tất cả | của mình giao + được giao | được giao |
| Đánh dấu hoàn thành kế hoạch nhỏ | chỉ người được giao | | | |

Các giả định mình đã chọn (dễ đổi trong `*Controller.cs` / `TrainingPlanService.Visible`): mọi người đăng nhập xem được tài liệu của mọi bộ phận; IDL là nhân viên thực hiện đào tạo.

## API chính

```
POST   /api/auth/login                      GET /api/auth/me
GET    /api/documents?keyword=&departmentId=&kind=&page=
POST   /api/documents          (multipart: Title, Description, DepartmentId, File)
GET    /api/documents/{id}/file?download=true|false
DELETE /api/documents/{id}
GET/POST/PUT/DELETE /api/departments
GET/POST/PUT /api/employees   PUT /api/employees/{id}/active   POST /api/employees/{id}/reset-password
GET    /api/training-plans    GET /api/training-plans/{id}    POST /api/training-plans
PUT    /api/training-plans/{id}/tasks/{taskId}/completion   { completed }
PUT    /api/training-plans/{id}/tasks/{taskId}/deadline     { newDeadline, reason }
POST   /api/training-plans/{id}/evaluation                  { passed, comment }
```
OpenAPI JSON (môi trường Development): `/openapi/v1.json`.

## Cấu hình & lưu ý khi đưa lên thực tế

- `appsettings.json`: **đổi `Jwt:Key`** (≥ 32 ký tự, lưu bằng user-secrets / biến môi trường), `Storage:RootPath`, `Upload:MaxFileSizeMb`, `Cors:Origins`.
- Chưa có migration thì API tạo bảng bằng `EnsureCreated`. Khi đã có migration, API tự `Migrate()` lúc khởi động.
- Tạo migration (Visual Studio – Package Manager Console): đặt **ELearning.API** làm Startup Project, chọn **Default project = ELearning.Infrastructure**, rồi chạy `Add-Migration Init`. Hoặc dùng CLI từ thư mục gốc:
  `dotnet ef migrations add Init --project src/ELearning.Infrastructure --startup-project src/ELearning.API`
  Nếu đã chạy API trước đó (bảng tạo bằng EnsureCreated), hãy xóa database `elearning` rồi chạy lại để migration tạo bảng từ đầu.
- `Database:ServerVersion` trong `appsettings.json` phải khớp loại MySQL bạn dùng (vd `8.0.36-mysql`, `10.11.0-mariadb`).
- File lưu trên đĩa (`uploads/`). Muốn dùng S3 / Azure Blob: viết lớp mới implement `IFileStorage`.
- Thẻ `<video>` / link tải không gửi được header `Authorization`, nên endpoint `/api/documents/{id}/file` nhận token qua `?access_token=`. Token nằm trong URL có thể bị lưu vào log; nếu cần chặt hơn, đổi sang cấp URL tải có hạn ngắn.
- Tìm kiếm dùng `LIKE`; collation mặc định của MySQL 8 (`utf8mb4_0900_ai_ci`) không phân biệt hoa/thường và dấu.
- Chưa có unit test.
