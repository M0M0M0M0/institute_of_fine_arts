# Institute of Fine Arts – eProject Sem 3

Website (kèm app mobile Flutter) quản lý cuộc thi vẽ tranh của Học viện Mỹ thuật: học viên nộp tranh
(1–5 ảnh JPG/PNG/WebP + thơ/trích dẫn), ban giám khảo chấm theo tiêu chí, hệ thống xếp hạng và trao giải,
nhân viên đưa tranh đi triển lãm và bán.

> **Trạng thái:** đủ chức năng bắt buộc; đang trong giai đoạn review & cải tiến (11/2026: vai trò Teacher, ban giám khảo,
> chấm theo tiêu chí, trao giải tự động, nhiều ảnh, nhật ký theo đối tượng, vòng đời triển lãm, thông báo, app mobile).
> Kế hoạch đầy đủ: [`docs/plan/00_TONG_QUAN.md`](docs/plan/00_TONG_QUAN.md) · nghiệp vụ: [`docs/plan/01_Phan_tich_nghiep_vu_BA.md`](docs/plan/01_Phan_tich_nghiep_vu_BA.md)

## Công nghệ
.NET 10 · ASP.NET Core MVC (C#) · Razor + Bootstrap 5.3 · Entity Framework Core 10 + SQL Server (`IFA_DB`) ·
Cookie Authentication + BCrypt (JWT cho app mobile) · SkiaSharp (ảnh) · HtmlSanitizer (rich text) ·
ClosedXML / QuestPDF (xuất báo cáo) · MailKit, Firebase (tùy chọn) · Serilog · xUnit + Moq · Flutter (app mobile)

## Cài đặt lần đầu (mỗi thành viên)
1. Cài **.NET SDK 10**, **Git**, **Visual Studio Community** (chọn workload *ASP.NET and web development*)
   hoặc VS Code + C# Dev Kit, và **một trong hai**:
   - **SQL Server** (Developer/Express) + **SSMS** cài trên máy, hoặc
   - **Docker Desktop** để chạy SQL Server trong Docker – xem mục [SQL Server bằng Docker](#sql-server-bằng-docker) bên dưới.
2. Cài công cụ EF Core (1 lần):
   ```powershell
   dotnet tool install --global dotnet-ef
   ```
3. Mở `InstituteOfFineArts.sln` bằng Visual Studio (hoặc chạy `dotnet restore` ở thư mục gốc).
4. Chuỗi kết nối mặc định dùng **Windows Authentication** tới `localhost` (xem `src/InstituteOfFineArts.Web/appsettings.json`).
   - SQL Server Express: đổi `Server=localhost\SQLEXPRESS`.
   - Dùng tài khoản SQL: không ghi mật khẩu vào file, đặt bằng User Secrets:
     ```powershell
     dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=IFA_DB;User Id=<user>;Password=<mật khẩu>;TrustServerCertificate=True" --project src/InstituteOfFineArts.Web
     ```
5. Tạo CSDL (ở môi trường Development ứng dụng cũng tự chạy migration khi khởi động):
   ```powershell
   dotnet ef database update --project src/InstituteOfFineArts.Web
   ```
6. Chạy ứng dụng: **F5** trong Visual Studio, hoặc
   ```powershell
   dotnet run --project src/InstituteOfFineArts.Web
   ```
   Mở http://localhost:5000

## SQL Server bằng Docker
Dùng khi máy **không cài SQL Server**. Chỉ CSDL chạy trong Docker, ứng dụng web vẫn chạy bằng F5 / `dotnet run`.

1. Mở Docker Desktop, chờ biểu tượng chuyển sang "Engine running".
2. Tạo file `.env` từ mẫu rồi **đổi mật khẩu** (tối thiểu 8 ký tự, có chữ hoa, chữ thường, số, ký hiệu). File `.env` không đưa lên Git.
   ```powershell
   Copy-Item .env.example .env
   ```
3. Khởi động SQL Server (lần đầu tải image khoảng 1,5 GB):
   ```powershell
   docker compose up -d
   ```
   Kiểm tra: `docker compose ps` thấy `ifa-sqlserver` ở trạng thái **healthy** là được.
4. Chạy ứng dụng như bình thường (F5 / `dotnet run`). **Không cần User Secrets**: ở môi trường Development, ứng dụng tự đọc `MSSQL_SA_PASSWORD` và `SQL_PORT` trong chính file `.env` này để kết nối tới SQL Server trong Docker, rồi tự tạo CSDL `IFA_DB` và dữ liệu mẫu.
   ```powershell
   dotnet run --project src/InstituteOfFineArts.Web
   ```
   - Muốn dùng chuỗi kết nối khác (SQL Server cài trên máy, máy chủ khác…): đặt User Secrets hoặc biến môi trường `ConnectionStrings__DefaultConnection` – hai cách này luôn được ưu tiên hơn `.env`.
   - Không có file `.env` → ứng dụng dùng chuỗi Windows Authentication trong `appsettings.json` như mục trên.

| Việc | Lệnh |
|---|---|
| Tắt SQL Server (giữ dữ liệu) | `docker compose stop` |
| Bật lại | `docker compose start` |
| Xem log khi lỗi | `docker compose logs sqlserver` |
| Xóa sạch CSDL để seed lại từ đầu | `docker compose down -v` rồi `docker compose up -d` |
| Kết nối bằng SSMS / Azure Data Studio | Server `localhost,1433`, SQL Server Authentication, user `sa`, mật khẩu trong `.env`, chọn *Trust server certificate* |

> Máy đã có SQL Server dùng cổng 1433 thì đổi `SQL_PORT` trong `.env` (ví dụ `1434`); ứng dụng tự đọc cổng này, khi dùng SSMS thì kết nối `localhost,1434`.
> Script `scripts/backup-db.cmd` dùng cho SQL Server cài trên máy; với Docker, backup bằng SSMS (Tasks → Back Up) hoặc chép volume.

## Lệnh thường dùng
| Việc | Lệnh |
|---|---|
| Build | `dotnet build` |
| Chạy test (cần Docker đang chạy cho test tích hợp) | `dotnet test` |
| Chỉ unit test (không cần Docker) | `dotnet test tests/InstituteOfFineArts.Tests` |
| Xem trình duyệt tự chạy | `$env:IFA_SHOW_BROWSER=1; dotnet test tests/InstituteOfFineArts.IntegrationTests --filter WebAutomationTests` |
| Test app | `cd mobile; flutter test` |
| Chạy cả website bằng Docker | `docker compose --profile web up -d --build` – xem [`docs/plan/07_Trien_khai.md`](docs/plan/07_Trien_khai.md) |
| Tạo migration mới (chỉ BE) | `dotnet ef migrations add <TenMigration> --project src/InstituteOfFineArts.Web` |
| Cập nhật CSDL | `dotnet ef database update --project src/InstituteOfFineArts.Web` |
| Xuất script SQL để nộp | `dotnet ef migrations script --idempotent -o database/01_schema.sql --project src/InstituteOfFineArts.Web` |

## Cấu trúc thư mục
```
institute-of-fine-arts/
├── InstituteOfFineArts.sln
├── src/InstituteOfFineArts.Web/    ← project ASP.NET Core MVC (xem README.md bên trong để biết từng thư mục)
├── tests/InstituteOfFineArts.Tests/← unit test (xUnit + Moq)
├── tests/InstituteOfFineArts.IntegrationTests/ ← test cả website với SQL Server thật và trình duyệt
├── mobile/                         ← app Flutter (khách, học viên, staff, giám khảo) dùng API /api/... – xem mobile/README.md
├── database/                       ← script SQL + backup + ảnh mẫu để nộp bài
├── scripts/                        ← backup, restore CSDL, chế độ demo
├── docs/                           ← đề bài, kế hoạch, tài liệu nộp, test case, phân công
└── .github/                        ← mẫu Issue (bug/task) & Pull Request, chạy test tự động (GitHub Actions)
```

## Quy ước làm việc
- Nhánh: `main` (bản nộp) ← `develop` (tích hợp, web và mobile) ← `feature/Mxx-ten-ngan`. Không push thẳng vào `main`. Các nhánh `feature/mobile-api`, `feature/mobile-app`, `feature/ui-motion-artwork` đã gộp vào `develop`, không dùng nữa.
- **Mọi khối code phải có comment** (yêu cầu của đề bài): `///` cho class/method, `//` cho từng khối xử lý.
- Chỉ **BE** tạo migration để tránh xung đột.
- Cuối ngày: push code + chạy `scripts/backup-db.cmd`.

## Chế độ demo (trình bày sản phẩm)

```powershell
powershell -ExecutionPolicy Bypass -File scripts/demo.ps1 -Reset
```

Chạy web bằng profile `demo` (chỉ môi trường Development) với CSDL riêng `IFA_DEMO` và thư mục ảnh riêng `uploads-demo`, không đụng tới dữ liệu thường. `-Reset` tạo lại dữ liệu demo theo ngày hôm nay (khoảng 3 phút); bỏ `-Reset` để chạy tiếp dữ liệu đang có. Điện thoại nối qua adb gọi được web ở `http://localhost:5000` (`-Phone` để nối lại).

## Tài khoản demo
Chỉ dùng cho môi trường Development – dữ liệu mẫu do `DbSeeder` tạo khi CSDL trống (xóa CSDL để seed lại).

| Vai trò | Username | Mật khẩu | Dùng để |
|---|---|---|---|
| ADMIN | `admin01` | `Admin@123` | Tài khoản nhân viên, giáo viên, học viên; nhật ký; thư viện tiêu chí & ngưỡng xếp loại |
| STAFF | `staff01`, `staff02` | `Staff@123` | Vận hành: cuộc thi (giải, ban giám khảo, tiêu chí), công bố kết quả, triển lãm, bán tranh, dashboard, báo cáo |
| TEACHER | `teacher01` … `teacher03` | `Teacher@123` | Giám khảo: chấm bài theo tiêu chí các cuộc thi mình trong ban |
| STUDENT | `student01` … `student10` | `Student@123` | Nộp bài, xem bảng điểm, giải, triển lãm (`student09` đang bảo lưu nên không nộp bài được; `student10` bị khóa để test) |

> Từ 11/2026 không còn vai trò MANAGER (`manager01`): phần xem tổng quan của Manager thuộc STAFF.
