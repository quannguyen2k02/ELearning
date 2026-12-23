# Hệ thống E-Learning cơ bản

ASP.NET Core 9 Web API (Clean Architecture) + Vue 3 (Vite).
Ba phân hệ: **Tài liệu**, **Hồ sơ nhân viên**, **Kế hoạch đào tạo**.

## Giao diện

Header gồm 2 tầng: tầng trên là thương hiệu và tiện ích (ngôn ngữ, người dùng, đổi mật khẩu, đăng xuất), tầng dưới là menu ngang. Mọi hộp thoại (xác nhận, nhập liệu, thông báo, đổi mật khẩu...) dùng chung một kiểu qua `components/DialogHost.vue` và `composables/dialog.js` (`confirmDialog`, `promptDialog`, `alertDialog`); không dùng `alert / confirm / prompt` của trình duyệt.

Bộ giao diện dùng một hệ thống màu và chữ thống nhất (xanh ngọc, font Be Vietnam Pro tải từ Google Fonts; không có mạng sẽ dùng font hệ thống). Hai điểm nhấn: tab Tổng quan / Chuyên môn kiểu bìa kẹp hồ sơ, và **dải tiến độ phân đoạn** (mỗi đoạn là một kế hoạch nhỏ: xanh = xong, đỏ = quá hạn, rỗng = chưa làm). Mỗi loại file có ô màu riêng, các trang có trạng thái rỗng hướng dẫn, và dùng tốt trên điện thoại. Không thêm thư viện giao diện nào.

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

## Đa ngôn ngữ

Giao diện hỗ trợ tiếng Việt, English và 简体中文; đổi ngôn ngữ bằng ô chọn ở thanh bên (hoặc ở trang đăng nhập), lựa chọn được nhớ trong trình duyệt. Chuỗi dịch nằm ở `client/src/i18n/locales/{vi,en,zh}.js`; thêm ngôn ngữ mới bằng cách tạo file cùng bộ khóa và khai báo trong `client/src/i18n/index.js`. Lưu ý: thông báo lỗi do API trả về vẫn bằng tiếng Việt.

## Deploy API lên IIS

- Cài ASP.NET Core Hosting Bundle 9; Application Pool để *No Managed Code*.
- Đổi thư mục lưu file sang ổ khác: đặt `Storage:RootPath` (ví dụ `E:\\ELearningData\\uploads`) trong `appsettings.Production.json` (mẫu: `src/ELearning.API/appsettings.Production.example.json`), rồi cấp quyền: `icacls "E:\ELearningData" /grant "IIS AppPool\<tên pool>:(OI)(CI)M"`.
- Giới hạn upload: sửa cả `Upload:MaxFileSizeMb` và `maxAllowedContentLength` (byte) trong `web.config` cho khớp (mặc định 3 GB).

### Deploy cả giao diện Vue lên IIS (một cổng, ví dụ 8075)

API tự phục vụ giao diện nếu có thư mục `wwwroot`, nên chỉ cần một site IIS. Vue gọi `/api` cùng cổng nên không cần CORS hay reverse proxy.

1. Build giao diện: `cd client && npm install && npm run build`.
2. Chép toàn bộ nội dung `client/dist` vào `src/ELearning.API/wwwroot` (thư mục này đã được `.gitignore`).
3. Publish API (`dotnet publish -c Release` hoặc Publish trong Visual Studio); `wwwroot` được đóng gói theo.
4. Site IIS trỏ vào thư mục publish, binding cổng 8075. Mở `http://<máy>:8075/` là vào giao diện, `http://<máy>:8075/api/...` là API.

Mỗi lần sửa giao diện cần build lại và chép lại `dist` trước khi publish.

### Đặt giao diện Vue ở port riêng, tách khỏi API

Cách này cho Vue gọi **thẳng** API (không qua proxy), phù hợp khi upload file lớn.

1. Trên API (IIS), khai báo origin của giao diện trong `appsettings.Production.json`, ví dụ `"Cors": { "Origins": [ "http://10.69.230.66:8080" ] }` (đúng giao thức, IP và port), rồi restart site API.
2. Trong `client`, sao chép `.env.production.example` thành `.env.production`, sửa `VITE_API_URL` thành địa chỉ API (ví dụ `http://10.69.230.66:8075`), rồi `npm run build`.
3. Tạo site IIS mới, port riêng (ví dụ 8080), trỏ vào thư mục chứa nội dung `client/dist`. Cài module **URL Rewrite**; file `web.config` đi kèm (từ `client/public`) lo việc trả về `index.html` cho mọi đường dẫn của Vue Router.
4. Khi **không** đặt `VITE_API_URL`, giao diện vẫn gọi `/api` cùng origin như trước (dùng với proxy của Vite hoặc khi API tự phục vụ `wwwroot`).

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
- Tài liệu chia 2 phần lớn: **Tổng quan** và **Chuyên môn** (2 tab ở đầu trang). Mỗi tài liệu được chọn loại khi đẩy lên. Bấm tab nào thì hiện tài liệu loại đó của **bộ phận mình**; **Admin** thấy tài liệu của tất cả bộ phận (có thể lọc theo bộ phận).
- Tài liệu được tổ chức theo **thư mục phân cấp** (giống folder của Windows): mỗi thư mục có thể chứa tài liệu và thư mục con, không giới hạn độ sâu. Manager / Admin tạo, đổi tên, xóa thư mục; chỉ xóa được thư mục rỗng. Điều hướng bằng breadcrumb, bấm thư mục để mở.
- Tra cứu (theo tên hoặc mã) chỉ trong phạm vi tài liệu nội bộ của bộ phận mình và trong tab đang chọn; Admin tra cứu được tất cả bộ phận. Quy tắc này được kiểm tra ở API, không chỉ ở giao diện.
- Bấm tên tài liệu hoặc nút **Xem** để mở ở **tab mới**: PDF, video, âm thanh, ảnh, txt do trình duyệt hiển thị; **csv / xlsx / xlsm** mở bằng trang xem bảng của hệ thống (`/view/:id`, nhiều sheet, tối đa 15 MB và 2000 dòng đầu). `.xls` cũ, Word, PowerPoint trình duyệt không hiển thị được nên chỉ tải về.
- Mọi người dùng đã đăng nhập đều đẩy được tài liệu (PDF, video, Excel, Word, PowerPoint, ảnh, âm thanh, txt, zip...). Chỉ nhận đuôi file trong allowlist (`Application/Common/Models/FileTypes.cs`).
- Mỗi lần đẩy lên sinh **mã mới** `DOC-000001...`; **tên hiển thị = tên nhập + ngày đẩy lên** (VD `Quy trình an toàn - 2026-12-03`) nên không trùng với bản cũ.
- Tìm theo **tên hoặc mã**, lọc theo bộ phận và loại file. Một bộ phận có nhiều tài liệu.
- Xem trực tiếp PDF / video / ảnh / âm thanh (video hỗ trợ tua), tải về các loại còn lại.

**Hồ sơ nhân viên**: mã NV, họ tên, bộ phận, chức vụ (Manager / IDL / Mentor / Admin), ngày sinh, giới tính, điện thoại, email, địa chỉ, ngày vào làm. Admin thêm / sửa / vô hiệu hóa / đặt lại mật khẩu.

**Kế hoạch đào tạo**
1. Người giao (Admin / Manager / Mentor) giao cho nhân viên **cấp dưới** một kế hoạch gồm nhiều **kế hoạch nhỏ**, mỗi cái có **D.D (deadline)**.
2. Nhân viên được giao tự đánh dấu từng kế hoạch nhỏ hoàn thành / chưa. Khi hoàn thành có thể **ghi chú** và **đính kèm tệp** (cả hai không bắt buộc; tối đa 5 tệp mỗi lần, 50 MB mỗi tệp, 10 tệp mỗi kế hoạch nhỏ; sau khi hoàn thành vẫn sửa ghi chú / thêm / xóa tệp được cho tới khi bị đánh giá).
3. Kế hoạch nhỏ **quá hạn** thì nhân viên không đánh dấu được nữa; mentor **đặt lại D.D mới** (lưu lịch sử đổi hạn, kèm lý do).
4. Kế hoạch lớn cũng có **D.D riêng**; D.D của mọi kế hoạch nhỏ không được vượt quá D.D của kế hoạch lớn. Mentor có thể **gia hạn** D.D kế hoạch lớn (lùi ra xa hơn, trước khi đánh giá). Muốn gia hạn kế hoạch nhỏ vượt mốc cũ thì gia hạn kế hoạch lớn trước. Mọi lần gia hạn đều lưu lịch sử.
5. **Chấm đỏ** ở menu "Kế hoạch đào tạo" hiện với nhân viên được giao khi còn kế hoạch chưa hoàn thành hoặc có việc quá hạn (tự cập nhật mỗi 60 giây và mỗi lần chuyển trang; rê chuột để xem nội dung).
6. Sau khi kế hoạch đã giao, **mentor (người giao) hoặc Admin** có thể **thêm / sửa / xóa kế hoạch nhỏ** (D.D vẫn không vượt quá D.D kế hoạch lớn; phải còn ít nhất 1 kế hoạch nhỏ; đổi D.D được lưu lịch sử).
7. Mentor **đánh giá từng kế hoạch nhỏ** (Đạt / Không đạt, Không đạt bắt buộc có lý do) sau khi nhân viên hoàn thành; được đánh giá lại cho tới khi kế hoạch lớn kết thúc. Nhân viên bỏ hoàn thành thì đánh giá cũ bị xóa.
8. **Không cần đánh giá kế hoạch lớn**: khi mọi kế hoạch nhỏ đã hoàn thành và đều Đạt thì kế hoạch lớn tự động **Pass**. Mọi kế hoạch nhỏ xong nhưng chưa đánh giá hết / có việc Không đạt thì ở trạng thái *Chờ đánh giá*.
9. Mentor có thể **đánh Fail kế hoạch lớn bất cứ lúc nào** (kèm lý do bắt buộc), kể cả khi nhân viên chưa hoàn thành hoặc kế hoạch nhỏ chưa quá hạn. Sau Pass / Fail kế hoạch bị khóa, không sửa được.

## Phân quyền (theo bộ phận và cấp bậc)

Cấp bậc: **Admin > Manager > Mentor > IDL**. Cấp trên giao kế hoạch cho cấp dưới, cấp dưới không giao được cho cấp trên (cũng không giao cho người cùng cấp).

| Chức năng | Admin | Manager | Mentor | IDL |
|---|:-:|:-:|:-:|:-:|
| Xem / tìm / tải tài liệu | mọi bộ phận | chỉ bộ phận mình | chỉ bộ phận mình | chỉ bộ phận mình |
| Thêm tài liệu | mọi bộ phận | chỉ bộ phận mình | chỉ bộ phận mình | chỉ bộ phận mình |
| Xóa tài liệu | mọi bộ phận | chỉ bộ phận mình | | |
| Xem hồ sơ nhân viên | tất cả | chỉ bộ phận mình | | |
| Sửa hồ sơ nhân viên, quản lý bộ phận | ✔ | | | |
| Xem kế hoạch đào tạo | tất cả | mọi kế hoạch của bộ phận mình | kế hoạch mình giao + được giao | kế hoạch được giao |
| Giao kế hoạch | cho Manager / Mentor / IDL (mọi bộ phận) | cho Mentor / IDL cùng bộ phận | cho IDL cùng bộ phận | |
| Gia hạn D.D, đánh giá Pass/Fail, xóa | mọi kế hoạch | kế hoạch mình giao | kế hoạch mình giao | |
| Hoàn thành kế hoạch nhỏ (+ ghi chú, tệp) | chỉ người được giao | chỉ người được giao | chỉ người được giao | chỉ người được giao |

Danh sách kế hoạch có phân trang (10 dòng/trang), lọc theo trạng thái và khoảng **ngày giao**; riêng Admin có thêm lọc theo **bộ phận**.

Bộ phận của người dùng được lưu trong JWT khi đăng nhập, nên nếu Admin chuyển nhân viên sang bộ phận khác thì người đó cần đăng nhập lại để quyền mới có hiệu lực.

Giả định: bộ phận của một kế hoạch là bộ phận của **nhân viên được giao**. Quy tắc nằm ở `DocumentService.Visible`, `EmployeeService.ListAsync`, `TrainingPlanService.Visible`.

## API chính

```
POST   /api/auth/login                      GET /api/auth/me
GET    /api/documents?category=Overview|Professional&keyword=&departmentId=&kind=&page=
GET    /api/documents/browse?category=&folderId=&departmentId=&keyword=&kind=&page=   (nội dung thư mục + breadcrumb)
POST   /api/documents/folders               PUT/DELETE /api/documents/folders/{id}    (Manager/Admin)
POST   /api/documents          (multipart: Title, Description, DepartmentId, Category, FolderId?, File)
GET    /api/documents/{id}/file?download=true|false
DELETE /api/documents/{id}
GET/POST/PUT/DELETE /api/departments            (chỉ Admin)
GET/POST/PUT /api/employees   PUT /api/employees/{id}/active   POST /api/employees/{id}/reset-password
GET    /api/training-plans?status=&departmentId=&from=&to=&page=&pageSize=   (trả về dạng phân trang)
GET    /api/training-plans/notifications   (số kế hoạch chưa xong / quá hạn của tôi, cho chấm đỏ)
PUT    /api/training-plans/{id}/deadline                    { newDeadline, reason }   (gia hạn kế hoạch lớn)
GET    /api/training-plans/assignees   (Mentor: nhân viên cùng bộ phận; Admin: tất cả)
GET    /api/training-plans/{id}    POST /api/training-plans
PUT    /api/training-plans/{id}/tasks/{taskId}/completion   (multipart: Completed, Note?, Files?)
GET    /api/training-plans/{id}/tasks/{taskId}/attachments/{attachmentId}   (?download=true)
DELETE /api/training-plans/{id}/tasks/{taskId}/attachments/{attachmentId}
PUT    /api/training-plans/{id}/tasks/{taskId}/deadline     { newDeadline, reason }
POST   /api/training-plans/{id}/tasks                      { title, description, deadline }   (mentor thêm kế hoạch nhỏ)
PUT    /api/training-plans/{id}/tasks/{taskId}             { title, description, deadline }   (mentor sửa)
DELETE /api/training-plans/{id}/tasks/{taskId}                                               (mentor xóa)
POST   /api/training-plans/{id}/tasks/{taskId}/evaluation  { passed, comment }                (đánh giá kế hoạch nhỏ)
POST   /api/training-plans/{id}/fail                       { reason }                         (đánh Fail kế hoạch lớn)
```
OpenAPI JSON (môi trường Development): `/openapi/v1.json`.

## Cấu hình & lưu ý khi đưa lên thực tế

- `appsettings.json`: **đổi `Jwt:Key`** (≥ 32 ký tự, lưu bằng user-secrets / biến môi trường), `Storage:RootPath`, `Upload:MaxFileSizeMb`, `Cors:Origins`.
- Chưa có migration thì API tạo bảng bằng `EnsureCreated`. Khi đã có migration, API tự `Migrate()` lúc khởi động.
- Tạo migration (Visual Studio – Package Manager Console): đặt **ELearning.API** làm Startup Project, chọn **Default project = ELearning.Infrastructure**, rồi chạy `Add-Migration Init`. Hoặc dùng CLI từ thư mục gốc:
  `dotnet ef migrations add Init --project src/ELearning.Infrastructure --startup-project src/ELearning.API`
  Nếu đã chạy API trước đó (bảng tạo bằng EnsureCreated), hãy xóa database `elearning` rồi chạy lại để migration tạo bảng từ đầu.
- **Cập nhật schema (thêm D.D cho kế hoạch lớn):** bảng `TrainingPlans` có thêm cột `Deadline` và bảng mới `PlanDeadlineChanges`. Tạo migration mới: `Add-Migration AddPlanDeadline` (Default project = ELearning.Infrastructure, Startup = ELearning.API). Với dữ liệu kế hoạch đã có, gán D.D = hạn xa nhất của các kế hoạch nhỏ:
  `UPDATE TrainingPlans p SET Deadline = (SELECT MAX(t.Deadline) FROM TrainingTasks t WHERE t.PlanId = p.Id) WHERE p.Deadline < '2000-01-01';`
- **Cập nhật schema:** cột `CompletionNote` ở `TrainingTasks` và bảng mới `TaskAttachments` (cùng cột `Deadline` / bảng `PlanDeadlineChanges` ở bản trước). Chạy `Add-Migration AddCompletionNoteAndAttachments`.
- **Cập nhật schema (loại tài liệu):** thêm cột `Category` ở bảng `Documents`, tài liệu đã có tự nhận giá trị mặc định `Overview` (Tổng quan) khi chạy migration. Chạy `Add-Migration AddDocumentCategory`.
- Trang xem csv/xlsx mở ở đường dẫn `/view/{id}`: khi deploy, web server phải trả `index.html` cho mọi đường dẫn của SPA (Nginx: `try_files $uri /index.html;`).
- `Database:ServerVersion` trong `appsettings.json` phải khớp loại MySQL bạn dùng (vd `8.0.36-mysql`, `10.11.0-mariadb`).
- File lưu trên đĩa (`uploads/`). Muốn dùng S3 / Azure Blob: viết lớp mới implement `IFileStorage`.
- Thẻ `<video>` / link tải không gửi được header `Authorization`, nên endpoint `/api/documents/{id}/file` nhận token qua `?access_token=`. Token nằm trong URL có thể bị lưu vào log; nếu cần chặt hơn, đổi sang cấp URL tải có hạn ngắn.
- Tìm kiếm dùng `LIKE`; collation mặc định của MySQL 8 (`utf8mb4_0900_ai_ci`) không phân biệt hoa/thường và dấu.
- Chưa có unit test.
 
## Upload tài liệu lớn

- API đọc multipart theo dạng **stream** (`MultipartReader`), ghi thẳng vào kho lưu trữ, không tạo file tạm. Vì vậy các trường văn bản (`Title`, `Description`, `DepartmentId`, `Category`, `FolderId`) **phải đứng trước** trường `File` trong form. Giao diện đã append `File` cuối cùng.
- Số lượt upload chạy đồng thời được giới hạn (rate limiter "uploads"), các lượt dư sẽ xếp hàng; hết hàng đợi trả HTTP 429:
  - `Upload:MaxConcurrent` (mặc định 2)
  - `Upload:QueueLimit` (mặc định 20)
- Giao diện hiện thanh tiến trình trên cùng và vòng quay khi API chưa trả về kịp.
