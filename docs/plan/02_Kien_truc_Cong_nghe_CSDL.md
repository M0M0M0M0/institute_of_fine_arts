# 02 – Kiến trúc, Công nghệ & Thiết kế CSDL

> Phần 2 của bộ kế hoạch eProject **Institute of Fine Arts**. Đọc cùng: `01_Phan_tich_nghiep_vu_BA.md` (nguồn chuẩn của luật nghiệp vụ), `03_...` (tiến độ), `04_...` (kiểm thử & tài liệu).
>
> **Công nghệ đã chốt (theo yêu cầu giảng viên): .NET** – ASP.NET Core MVC (.NET 10 LTS) + Entity Framework Core + SQL Server.
> Tên chuẩn dùng chung: vai trò `ADMIN`, `STAFF`, `TEACHER`, `STUDENT` (+ `GUEST`) – từ 11/2026 bỏ `MANAGER` (gộp vào STAFF), thêm `TEACHER` (giám khảo); entity chính `Account`, `StaffProfile`, `StudentProfile`, `Competition`, `CompetitionAward`, `Submission`, `Evaluation`, `AwardIssued`, `Exhibition`, `ExhibitionEntry`, `Customer` + (11/2026) `SubmissionImage`, `CompetitionJudge`, `GradingCriterion`, `CompetitionCriterion`, `JudgeEvaluation`, `JudgeScore`, `RatingThreshold`, `AuditLog` + (12/2026) `ExhibitionInvitation`; module M01–M11 (+ M12+ tùy chọn, M21 ban giám khảo & tiêu chí).
>
> **Cập nhật 19–20/11/2026:** vai trò (TEACHER thay MANAGER), nhật ký gắn theo đối tượng, ban giám khảo, chấm theo tiêu chí có trọng số, trao giải tự động, nhiều ảnh JPG/PNG/WebP. Nguồn chuẩn của luật là BA (01) mục 4.

## Mục lục
1. [Phân tích yêu cầu công nghệ & lý do chọn ASP.NET Core](#1-phân-tích-yêu-cầu-công-nghệ--lý-do-chọn-aspnet-core)
2. [Tech stack chính (bắt buộc)](#2-tech-stack-chính-bắt-buộc)
3. [Công nghệ tùy chọn (100% miễn phí)](#3-công-nghệ-tùy-chọn-100-miễn-phí)
4. [Kiến trúc tổng thể & xử lý File I/O](#4-kiến-trúc-tổng-thể--xử-lý-file-io)
5. [Cấu trúc solution / thư mục](#5-cấu-trúc-solution--thư-mục)
6. [Thiết kế cơ sở dữ liệu](#6-thiết-kế-cơ-sở-dữ-liệu)
7. [Bảo mật](#7-bảo-mật)
8. [Bảng URL / route theo module](#8-bảng-url--route-theo-module)
9. [Quy ước code, cấu hình, xử lý lỗi, logging, validation](#9-quy-ước-code-cấu-hình-xử-lý-lỗi-logging-validation)
10. [Môi trường phát triển & setup – Git – backup](#10-môi-trường-phát-triển--setup--git--backup)
11. [Seed data & script backup/restore](#11-seed-data--script-backuprestore)

---

## 1. Phân tích yêu cầu công nghệ & lý do chọn ASP.NET Core

### 1.1. Những gì đề bài & đặc tả bắt buộc
| # | Nguồn | Yêu cầu |
|---|---|---|
| R1 | Đặc tả – Phần mềm | Dùng 1 hoặc kết hợp: HTML/Java editor, Dreamweaver/JavaScript, j2sdk / **.Net** / J2EE, JSP/Servlets, EJB/Struts, JDBC, **SQL Server 2000 (hoặc mới hơn)** / Oracle 9i / MS Access |
| R2 | Đề bài – Ghi chú | “Để tải lên, chỉnh sửa, tải xuống ảnh/tranh **phải dùng File I/O**” |
| R3 | Đề bài | Website có 4 phân hệ: Manager, Administrator, Staff, Student + trang chủ công khai |
| R4 | Đặc tả – Standards plan | Mọi khối code phải có chú thích; giải thích logic; tài liệu đầy đủ |
| R5 | Giảng viên | **Bắt buộc làm bằng .NET** |

### 1.2. Bảng đối chiếu: Yêu cầu ↔ Công nghệ dùng ↔ Thỏa mãn thế nào
| Yêu cầu | Công nghệ dùng | Thỏa mãn thế nào |
|---|---|---|
| .Net (R1, R5) | **ASP.NET Core MVC trên .NET 10 (LTS)**, ngôn ngữ C# | Đúng nền tảng .NET; .NET 10 là bản hỗ trợ dài hạn mới nhất, máy nhóm đã có SDK 10 |
| SQL Server 2000 hoặc mới hơn (R1) | **SQL Server 2022 trở lên** (đã dùng 2022 và 2025) + EF Core provider `Microsoft.EntityFrameworkCore.SqlServer` | “Hoặc mới hơn” ✔ |
| JavaScript / HTML editor (R1) | Razor View (`.cshtml`) + HTML5 + Bootstrap 5 + JavaScript | ✔ |
| File I/O (R2) | `System.IO` (`FileStream`, `File`, `Directory`, `Path`) + `IFormFile.CopyToAsync` | Ảnh lưu thành file trên ổ đĩa, đọc/ghi/xóa bằng File I/O; CSDL chỉ lưu đường dẫn |
| 4 phân hệ (R3) | **Areas** (`Admin`, `Staff`, `Teacher`, `Student`) + Cookie Authentication + `[Authorize(Roles = ...)]` | Mỗi phân hệ một Area riêng, phân quyền rõ ràng; phần "Manager" của đề bài nằm trong Area `Staff` (BA A-23) |
| Comment & tài liệu (R4) | XML doc comment `///` + comment trong từng khối code | Quy ước mục 9.2 |

### 1.3. Vì sao ASP.NET Core MVC (mà không phải Web Forms, Razor Pages hay Web API + SPA)?
| Lựa chọn | Nhận xét | Kết luận |
|---|---|---|
| **ASP.NET Core MVC** | Mô hình Model–View–Controller rõ ràng, đúng nội dung học Sem 3, render HTML phía server (đơn giản cho FE), hỗ trợ Areas cho 4 phân hệ | **Chọn** |
| ASP.NET Web Forms (.NET Framework) | Công nghệ cũ, chỉ chạy trên .NET Framework 4.x, không còn phát triển | Không dùng |
| Razor Pages | Đơn giản nhưng ít phù hợp khi nhiều phân hệ và nhiều luồng nghiệp vụ | Không dùng |
| Web API + React/Angular | Phải làm 2 dự án, FE phải học thêm framework JS, tốn thời gian với 4 tuần | Không dùng |

### 1.4. Vì sao Cookie Authentication tự viết thay vì ASP.NET Core Identity?
| | Cookie Authentication + bảng `account` riêng | ASP.NET Core Identity |
|---|---|---|
| CSDL | Dùng đúng bảng `account` đã thiết kế (mục 6) | Tự sinh ~7 bảng `AspNet*`, phải map lại thiết kế |
| Độ khó | Dễ hiểu, ít “phép màu”, nhóm tự giải thích được khi bảo vệ | Nhiều cấu hình ẩn |
| Tính năng cần | Đăng nhập, đăng xuất, phân quyền theo vai trò, khóa tài khoản, đổi mật khẩu → đủ | Thừa (2FA, external login…) |
| Kết luận | **Chọn** – mật khẩu băm bằng **BCrypt.Net-Next** | Không dùng |

---

## 2. Tech stack chính (bắt buộc)

| Lớp | Công nghệ | Phiên bản | Ghi chú |
|---|---|---|---|
| Nền tảng | **.NET SDK** | **10.0** (LTS) | Bất kỳ SDK 10.0.x (từ 10.0.100) |
| Ngôn ngữ | **C#** | 14 | Bật `Nullable`, `ImplicitUsings` |
| Web | **ASP.NET Core MVC** (Kestrel) | 10.0 | Controller + Razor View, Areas |
| View | **Razor** (`.cshtml`) + Tag Helpers | 10.0 | `_Layout.cshtml`, partial view, view component |
| UI | **Bootstrap** (có sẵn trong template) + Bootstrap Icons | 5.3.3 / 1.11.3 | Đặt trong `wwwroot/lib/` (không phụ thuộc Internet khi demo) |
| Soạn thảo rich text | **TinyMCE** (tự host, giấy phép GPL) – web; `flutter_quill` + `flutter_widget_from_html_core` – app mobile | 7.9.1 / 11.6 | Lọc lại ở server bằng HtmlSanitizer (BR-50) |
| Validation phía client | jQuery + jQuery Validation Unobtrusive | có sẵn trong template | Hiện lỗi ngay trên form |
| ORM | **Entity Framework Core** + `Microsoft.EntityFrameworkCore.SqlServer` | 10.0.x | Code-First, LINQ |
| Migration | **EF Core Migrations** (`dotnet-ef`) | 10.0.x | Thay cho việc chạy tay script SQL |
| Tên bảng/cột | `EFCore.NamingConventions` (`UseSnakeCaseNamingConvention`) | 10.0.x | Giữ đúng tên `snake_case` như thiết kế mục 6 |
| Xác thực | **Cookie Authentication** (có sẵn trong ASP.NET Core) | 10.0 | Claims: Id, tên, vai trò |
| Mật khẩu | **BCrypt.Net-Next** | 4.2.x | MIT |
| Ảnh thu nhỏ | **SkiaSharp** | 4.x | MIT, chạy tốt trên Windows |
| Logging | `ILogger<T>` (có sẵn) + **Serilog.AspNetCore** (ghi file) | 10.0.x | Apache 2.0 |
| CSDL | **SQL Server** Developer/Express + **SSMS** | 2022 (16.x) / 2025 (17.x) | |
| Test | **xUnit** + **Moq** + `Microsoft.EntityFrameworkCore.InMemory` | 2.9 / 4.21 / 10.0.14 | Unit test Service |
| Quản lý mã nguồn | Git + GitHub (private repo) | | |
| IDE | **Visual Studio Community** (workload *ASP.NET and web development*) hoặc VS Code + C# Dev Kit | bản mới nhất hỗ trợ .NET 10 | |

### 2.1. Các gói NuGet (file `InstituteOfFineArts.Web.csproj`, rút gọn)
```xml
<!-- Project web ASP.NET Core MVC chạy trên .NET 10 -->
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <!-- EF Core cho SQL Server + công cụ migration -->
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="10.0.14" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="10.0.14" PrivateAssets="all" />
    <PackageReference Include="Microsoft.EntityFrameworkCore.Tools" Version="10.0.14" PrivateAssets="all" />
    <!-- Giữ tên bảng/cột dạng snake_case -->
    <PackageReference Include="EFCore.NamingConventions" Version="10.0.1" />
    <!-- Băm mật khẩu BCrypt -->
    <PackageReference Include="BCrypt.Net-Next" Version="4.2.0" />
    <!-- Tạo ảnh thu nhỏ -->
    <PackageReference Include="SkiaSharp" Version="4.154.0" />
    <!-- Ghi log ra file -->
    <PackageReference Include="Serilog.AspNetCore" Version="10.0.0" />
    <!-- Đăng nhập app mobile bằng JWT -->
    <PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="10.0.14" />
    <!-- Lọc HTML của rich text (BR-50) -->
    <PackageReference Include="HtmlSanitizer" Version="11.0.26" />
    <!-- Xuất Excel / PDF (M14) -->
    <PackageReference Include="ClosedXML" Version="0.105.1" />
    <PackageReference Include="QuestPDF" Version="2026.9.1" />
    <!-- E-mail và push thông báo (M12) – tùy chọn khi chạy -->
    <PackageReference Include="MailKit" Version="4.18.2" />
    <PackageReference Include="FirebaseAdmin" Version="3.7.1" />
    <!-- Nâng gói phụ của SqlClient lên bản đã vá lỗ hổng (bản mặc định 9.0.11 bị cảnh báo NU1903) -->
    <PackageReference Include="System.Security.Cryptography.Pkcs" Version="10.0.14" />
  </ItemGroup>
</Project>
```
> Phiên bản trên là bản đang dùng (30/11/2026). File `global.json` yêu cầu .NET SDK 10.0.100 trở lên trong dòng 10.0 (`rollForward: latestFeature`), không dùng SDK 11, để máy nào cài .NET 10 cũng build được (sửa 17/12/2026).

---

## 3. Công nghệ tùy chọn (100% miễn phí)

Mức độ khó: ⭐ dễ · ⭐⭐ trung bình · ⭐⭐⭐ khó. Khuyến nghị: **Nên dùng** / **Tùy chọn** (Day 19–23 nếu đã sửa xong góp ý review) / **Bỏ qua**.

### 3.1. Thư viện backend
| Công nghệ | Mục đích | Lợi ích | Độ khó | Khuyến nghị |
|---|---|---|---|---|
| **EF Core Migrations** | Quản lý phiên bản schema | 4 máy có CSDL giống hệt; xuất được script SQL để nộp | ⭐ | **Nên dùng** (đã đưa vào stack chính) |
| **BackgroundService** (có sẵn) | Đồng bộ trạng thái cuộc thi UPCOMING→ONGOING→CLOSED, triển lãm UPCOMING→ONGOING→FINISHED, entry ACCEPTED→UNSOLD | Thể hiện “tự động hóa quy trình”, trang chủ luôn đúng | ⭐ | **Nên dùng** |
| **SkiaSharp** | Tạo thumbnail khi upload | Trang danh sách tải nhanh | ⭐ | **Nên dùng** |
| **Serilog.AspNetCore** | Ghi log ra file `logs/` | Dễ tìm lỗi khi demo | ⭐ | **Nên dùng** |
| **ClosedXML** (MIT) | Xuất báo cáo Excel (M14) | Giảng viên hay hỏi “xuất Excel được không” | ⭐⭐ | **Tùy chọn** – ưu tiên làm trước PDF |
| **QuestPDF** (Community License – miễn phí cho cá nhân/dự án học tập) | Xuất báo cáo PDF | Báo cáo đẹp | ⭐⭐ | **Tùy chọn** |
| **MailKit** (MIT) + **Mailtrap** (sandbox) | Email thông báo (M12) | Điểm cộng | ⭐⭐ | **Tùy chọn** |
| **FluentValidation** | Validate phức tạp | DataAnnotations đã đủ cho dự án | ⭐⭐ | **Bỏ qua** |
| **AutoMapper** | Map Entity ↔ ViewModel | Bản mới đã đổi giấy phép; viết hàm map tay dễ hiểu hơn | ⭐⭐ | **Bỏ qua** – map tay trong service (`Select(...)`) |
| **ASP.NET Core Identity** | Quản lý người dùng | Xem mục 1.4 | ⭐⭐⭐ | **Bỏ qua** |
| Repository pattern riêng | Bọc DbContext | `DbContext` đã là Unit of Work + Repository | ⭐⭐ | **Bỏ qua** – Service dùng `AppDbContext` trực tiếp |
| Swagger | Tài liệu REST API | API (`/api/...`) chỉ phục vụ app mobile của nhóm, liệt kê ở mục 8 | ⭐ | **Bỏ qua** |
| **Docker** (`docker-compose.yml`) | Chạy SQL Server 2022 trong container | Thành viên không cài SQL Server vẫn có CSDL giống hệt nhau bằng 1 lệnh; ứng dụng web vẫn chạy ngoài Docker | ⭐ | **Tùy chọn** – dùng khi máy không cài SQL Server (hướng dẫn trong README) |

### 3.2. Thư viện frontend (đặt trong `wwwroot/lib/`)
| Công nghệ | Mục đích | Độ khó | Khuyến nghị |
|---|---|---|---|
| **Chart.js** 4.4.7 | Biểu đồ dashboard Staff | ⭐ | **Nên dùng** |
| **SweetAlert2** 11.x | Hộp thoại xác nhận xóa, thông báo | ⭐ | **Nên dùng** |
| **DataTables** 2.x (bản Bootstrap 5) | Sắp xếp/tìm kiếm phía client cho bảng nhỏ | ⭐ | **Tùy chọn** – bảng chính vẫn phân trang phía server |
| Toastr | Thông báo góc màn hình | ⭐ | **Bỏ qua** (Bootstrap Toast đủ dùng) |

### 3.3. Công cụ nhóm / thiết kế / kiểm thử
| Công cụ | Mục đích | Khuyến nghị |
|---|---|---|
| **GitHub** (private repo) + **GitHub Projects** (Kanban) | Lưu code, Pull Request, giao task | **Nên dùng** |
| **draw.io** | ERD, Use Case, sơ đồ kiến trúc, flowchart | **Nên dùng** |
| **Figma (Free)** | Wireframe giao diện | **Tùy chọn** |
| **xUnit + Moq** | Unit test Service (luật hạn nộp, chấm bài, bán tranh) | **Nên dùng** |
| **Selenium IDE** (extension trình duyệt) | Ghi lại thao tác test giao diện – tester không cần biết code | **Nên dùng** |
| **SonarQube for IDE** | Bắt lỗi code ngay trong IDE | **Nên dùng** |
| Postman | Thử request tải file | **Tùy chọn** |

### 3.4. Tóm tắt khuyến nghị
- **Dùng ngay từ Sprint 1:** EF Core Migrations, EFCore.NamingConventions, BCrypt.Net-Next, BackgroundService, SkiaSharp, Serilog, Chart.js, SweetAlert2, GitHub + Projects, draw.io, xUnit + Moq, Selenium IDE, SonarQube for IDE.
- **Tùy chọn (Day 19–23):** ClosedXML (Excel) → QuestPDF (PDF) → MailKit + Mailtrap → DataTables, Figma, Postman.
- **Bỏ qua:** FluentValidation, AutoMapper, ASP.NET Core Identity, Repository pattern riêng, Swagger.
- **Docker:** chỉ dùng để chạy SQL Server khi máy không cài (`docker-compose.yml`), không đóng gói ứng dụng web.

---

## 4. Kiến trúc tổng thể & xử lý File I/O

### 4.1. Kiến trúc phân lớp (MVC, render phía server)

```mermaid
flowchart TB
    subgraph Client["Trình duyệt / app mobile (Guest / Student / Staff / Teacher / Admin)"]
        B["HTML + Bootstrap 5 + JS<br/>Chart.js, SweetAlert2"]
    end

    subgraph App["ASP.NET Core MVC (Kestrel)"]
        MW["Middleware pipeline<br/>(ExceptionHandler, StaticFiles, Routing,<br/>Authentication, Authorization)"]
        C["Controller<br/>(Areas: Admin, Staff, Teacher, Student + Controllers chung + API)"]
        V["Razor View (.cshtml)<br/>+ ViewModel"]
        S["Service<br/>(luật nghiệp vụ, transaction)"]
        FS["FileStorageService<br/>(System.IO – File I/O)"]
        DBC["AppDbContext<br/>(EF Core)"]
        E["Entity / Enum"]
        BG["Job nền: StatusSync (trạng thái theo ngày),<br/>DeadlineReminder (nhắc hạn nộp),<br/>Schedule (mốc timeline: báo, nhắc chấm, tự công bố),<br/>NotificationDelivery (e-mail, push)"]
    end

    DB[("SQL Server<br/>IFA_DB")]
    UP[["Thư mục uploads/<br/>(ảnh JPG/PNG/WebP + thumbnail JPEG)"]]

    B -- "HTTP request" --> MW --> C
    C -- "gọi" --> S
    S --> DBC --> E
    DBC -- "ADO.NET (SqlClient)" --> DB
    S --> FS --> UP
    C -- "ViewModel" --> V -- "HTML" --> B
    BG --> S
```

**Quy tắc phụ thuộc (bắt buộc):**
| Lớp | Được gọi | KHÔNG được |
|---|---|---|
| Controller (web) | Service, ViewModel | Truy cập `AppDbContext` trực tiếp; chứa luật nghiệp vụ; đưa Entity thẳng ra form (dùng ViewModel) |
| Controller API (`Controllers/Api`) | Service; `AppDbContext` **chỉ để đọc** dữ liệu ra DTO | Ghi dữ liệu bằng `AppDbContext` (mọi thao tác ghi nghiệp vụ đi qua Service, cùng luật với web) |
| Service | `AppDbContext`, `IFileStorageService`, Service khác | Biết về `HttpContext`, `ViewBag`, `TempData` |
| `AppDbContext` / Entity | – | Chứa luật nghiệp vụ |

Tất cả Service đăng ký bằng **Dependency Injection**: `Program.cs` gọi `AddApplicationServices()` (`Infrastructure/DependencyInjection`), tự đăng ký scoped mọi lớp `XxxService` trong `Services/Implementations` với interface `IXxxService`; Controller nhận qua constructor.

### 4.2. Luồng một request điển hình – Học viên nộp tranh

```mermaid
sequenceDiagram
    autonumber
    actor St as Student
    participant Auth as Authentication/Authorization
    participant C as Student/SubmissionsController
    participant S as SubmissionService
    participant FS as FileStorageService
    participant DB as SQL Server (EF Core)
    participant Disk as uploads/

    St->>Auth: POST /student/submissions/new (multipart, anti-forgery token)
    Auth->>Auth: Kiểm tra cookie đăng nhập + vai trò STUDENT + token
    Auth->>C: chuyển tiếp request
    C->>C: ModelState.IsValid (SubmissionFormVm: Title, TextType, TextContent, Description, 1–5 ảnh, ảnh đại diện)
    C->>S: CreateAsync(form, currentStudentId)
    S->>DB: Lấy Competition; kiểm tra start_date ≤ now ≤ end_date (BR-13)
    S->>DB: Kiểm tra học viên đang STUDYING (BR-04a) và chưa nộp cuộc thi này (BR-15)
    loop từng ảnh (1–5)
    S->>FS: SaveSubmissionImageAsync(file, competitionId)
    FS->>FS: Kiểm tra đuôi/MIME/magic bytes/giải mã/kích thước
    FS->>Disk: Ghi file {Guid}.{jpg|png|webp} + thumbnail .jpg (FileStream)
    FS-->>S: StoredImage(relativePath, thumbPath, size)
    end
    S->>DB: SaveChangesAsync() – INSERT submission + submission_image
    alt Lỗi lưu CSDL
        S->>FS: Delete – dọn mọi file vừa ghi
    end
    S-->>C: Id bài mới
    C-->>St: RedirectToAction("Details") + TempData "Your entry has been submitted."
```

### 4.3. Thiết kế xử lý file (File I/O) – đáp ứng yêu cầu bắt buộc của đề bài

**Cấu trúc thư mục lưu trữ (ngoài `wwwroot`, không commit lên Git):**
```
src/InstituteOfFineArts.Web/uploads/       ← Upload:RootPath (cấu hình trong appsettings.json)
├── submissions/
│   └── {competitionId}/
│       └── 3f2a9c1e-....jpg               ← ảnh gốc, tên Guid
├── thumbnails/
│   └── {competitionId}/
│       └── 3f2a9c1e-....jpg               ← ảnh thu nhỏ 400px (SkiaSharp)
├── competitions/
│   └── {competitionId}/cover-{Guid}.jpg   ← ảnh bìa cuộc thi
└── content/
    └── {Guid}.jpg                         ← ảnh chèn trong mô tả cuộc thi / triển lãm (BR-50); ảnh không còn dùng được job ContentImage dọn
```

**Quy tắc:**
| Hạng mục | Quy tắc |
|---|---|
| Định dạng (BR-16) | **JPG/JPEG, PNG, WebP**: đuôi file **và** `ContentType` **và** magic bytes (`FF D8 FF` / `89 50 4E 47 0D 0A 1A 0A` / `RIFF….WEBP`) cùng một định dạng **và** SkiaSharp giải mã ra đúng định dạng đó (chặn file đổi đuôi) – `Helpers/ImageValidator` |
| Kích thước (BR-17) | Tối đa **10 MB/ảnh** (`Upload:MaxFileSizeBytes`), **1–5 ảnh/bài**: giới hạn request = 5 × 10 MB + 1 MB (cấu hình chung trong `Program.cs`: Kestrel, IIS, `FormOptions`); cạnh ngắn < 600 px → chỉ **cảnh báo** |
| Đặt tên | Không dùng tên file người dùng để lưu. Lưu `Guid.NewGuid() + đuôi theo định dạng đã kiểm tra`; thumbnail luôn `.jpg` (làm phẳng trên nền trắng); tên gốc lưu cột `original_file_name` (chỉ để hiển thị) |
| Đường dẫn trong CSDL | Lưu **đường dẫn tương đối** so với `Upload:RootPath`, ví dụ `submissions/12/3f2a...jpg` |
| Ghi file | `await using var fs = new FileStream(tempPath, FileMode.CreateNew)` → `await file.CopyToAsync(fs)` → `File.Move(tempPath, target)` |
| Nhiều ảnh (BR-18) | Mỗi ảnh một dòng `submission_image` (thứ tự, ảnh đại diện); ảnh đại diện được chép sang các cột ảnh của `submission` để danh sách, gallery, báo cáo vẫn dùng 1 ảnh |
| Sửa ảnh | Ghi các file mới → `SaveChangesAsync()` thành công → mới xóa file của ảnh bị bỏ (`File.Delete`). Nếu lưu CSDL lỗi (hoặc một ảnh bị từ chối) → xóa các file mới đã ghi |
| Xóa bài | Xóa bản ghi → sau khi lưu thành công xóa mọi file gốc + thumbnail của bài |
| Tải xuống / hiển thị | Ảnh **không** đặt trong `wwwroot`. Truy cập qua `FilesController` `GET /files/submissions/{id}` (ảnh đại diện), `GET /files/submission-images/{imageId}` (từng ảnh) và `/thumb` → kiểm tra quyền → mở `FileStream`, content-type theo đuôi file; `?download=true` thì trả kèm tên file. API mobile: `/api/submissions/{id}/image`, `/api/submission-images/{imageId}` |
| Quyền xem ảnh (BR-20) | Guest/Student khác: chỉ ảnh bài **BEST hoặc đạt giải của cuộc thi đã GRADED**. Student: ảnh của mình. Staff, Admin: tất cả (Admin chỉ đọc, có ghi nhật ký). **Teacher: chỉ cuộc thi mình là giám khảo, khi đã qua hạn nộp** (`SubmissionImagePolicy`) |
| Chống path traversal | Đường dẫn luôn tạo từ dữ liệu trong DB, không nhận path từ URL; kiểm tra `Path.GetFullPath(target).StartsWith(rootFullPath)` |
| Khởi động | `Directory.CreateDirectory(root)` khi ứng dụng chạy |
| Backup | Thư mục `uploads/` được nén cùng file `.bak` hằng ngày (mục 11.2) |

**Snippet minh họa (rút gọn từ `FileStorageService`, có comment theo quy ước):**
```csharp
/// <summary>
/// Lưu một ảnh (JPG/PNG/WebP) của bài dự thi xuống đĩa bằng File I/O.
/// </summary>
/// <param name="file">File người dùng tải lên</param>
/// <param name="competitionId">Id cuộc thi – dùng làm thư mục con</param>
/// <returns>Thông tin file đã lưu (đường dẫn tương đối, kích thước)</returns>
public async Task<StoredImage> SaveSubmissionImageAsync(IFormFile file, long competitionId)
{
    // 1. Kiểm tra file hợp lệ: đuôi, MIME, magic bytes, giải mã, kích thước (≤ 10 MB)
    var check = await ImageValidator.ValidateAsync(file, _options.MaxFileSizeBytes);

    // 2. Tạo tên file ngẫu nhiên (đuôi theo định dạng đã kiểm tra), KHÔNG dùng tên gốc
    var fileName = $"{Guid.NewGuid()}{check.Extension}";
    var dir = Path.Combine(_rootPath, "submissions", competitionId.ToString());
    var target = Path.GetFullPath(Path.Combine(dir, fileName));

    // 3. Đảm bảo đường dẫn đích vẫn nằm trong thư mục gốc uploads/
    if (!target.StartsWith(_rootPath, StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Invalid file path");

    // 4. Tạo thư mục nếu chưa có rồi ghi file xuống đĩa bằng FileStream
    Directory.CreateDirectory(dir);
    await using (var stream = new FileStream(target, FileMode.CreateNew))
    {
        await file.CopyToAsync(stream);
    }

    // 5. Tạo thumbnail phục vụ trang danh sách (lỗi thumbnail không làm hỏng lần nộp)
    var thumbPath = await _thumbnails.CreateAsync(target, competitionId, fileName);

    // 6. Trả về đường dẫn tương đối để lưu vào CSDL
    var relative = Path.GetRelativePath(_rootPath, target).Replace('\\', '/');
    return new StoredImage(relative, thumbPath, file.Length);
}
```

```csharp
/// <summary>
/// Trả ảnh bài dự thi về trình duyệt (đọc file bằng File I/O).
/// Quyền xem được kiểm tra trong ImageAccessService.GetSubmissionImageAsync() (SubmissionImagePolicy).
/// </summary>
[HttpGet("files/submissions/{id:long}")]
public async Task<IActionResult> Submission(long id, bool download = false)
{
    // Lấy thông tin file sau khi đã kiểm tra quyền của người xem
    var image = await _access.GetSubmissionImageAsync(id, User, thumbnail: false, download);
    if (image == null) return NotFound();   // không có quyền hoặc không tồn tại: cùng 404

    // Mở luồng đọc file từ ổ đĩa (FileStream)
    var stream = _storage.OpenRead(image.RelativePath);

    // Content-type theo đuôi file (image/jpeg, image/png, image/webp)
    var type = ImageValidator.ContentTypeOf(image.RelativePath);

    // download = true → trình duyệt tải về với tên gốc; ngược lại hiển thị trực tiếp
    return download
        ? File(stream, type, image.DownloadName)
        : File(stream, type);
}
```

### 4.4. Luật nghiệp vụ cốt lõi (đặt trong Service – phải có unit test)
Mã luật lấy **đúng theo tài liệu BA** (`01_Phan_tich_nghiep_vu_BA.md`, mục 4). Bảng dưới chỉ ra luật nào được hiện thực ở đâu.

| Mã BA | Luật (tóm tắt) | Hiện thực |
|---|---|---|
| BR-01 | `username`, `email`, `student_code`, `staff_code` duy nhất | UNIQUE trong DB + kiểm tra ở `StaffService`, `StudentService` |
| BR-02 | Mật khẩu 8–72 ký tự, có chữ và số; lưu BCrypt | `StrongPasswordAttribute` trên form + `BCrypt.Net.BCrypt` (BCrypt.Net-Next) |
| BR-03 | 1 Account = 1 role; không tự đổi role; không khóa/xóa ADMIN cuối cùng, không tự xóa mình | `StaffService`, `StudentService` |
| BR-04, BR-05 | Account đã phát sinh dữ liệu → **không xóa cứng**, chỉ `active = 0`; account bị khóa không đăng nhập được | `StaffService`, `StudentService` + `AuthService` (đăng nhập) |
| BR-06 | `start_date < end_date` (ngày kèm giờ); không chọn giờ: mở 00:00, hạn nộp **23:59:59** | `CompetitionTime`, `CompetitionFormVm.Validate` + `CompetitionService` + CHECK |
| BR-07 | Trạng thái **UPCOMING / ONGOING / CLOSED tính từ ngày** (không nhập tay); **GRADED** chỉ khi công bố (Staff, hoặc tự động theo mốc) | `CompetitionStatusResolver` (dùng khi đọc) + `StatusSyncBackgroundService` (đồng bộ cột `status`) |
| BR-08 | Công bố (→ GRADED) chỉ khi đang CLOSED, **có ban giám khảo** và **mọi bài đã được mọi giám khảo chấm**; tính lại kết quả, tự trao giải | `CompetitionResultService.PublishAsync()` |
| BR-09 | Nên có ≥ 1 CompetitionAward (chỉ cảnh báo, không chặn); `rank ≥ 1`, `prize_value ≥ 0` (bỏ trống = 0), `quantity ≥ 1` | `CompetitionService` + CHECK |
| BR-10 | Không có bản nháp; hiện công khai từ ngày Competition announced (BR-29), sớm nhất là hôm nay. Đã có bài: không sửa `start_date` và `title`, chỉ **gia hạn** `end_date`; GRADED: chỉ xem | `CompetitionService` |
| BR-11 | Chỉ xóa cuộc thi khi **chưa có Submission** (xóa kèm CompetitionAward) | `CompetitionService` + FK CASCADE award |
| BR-13, BR-14 | Chỉ nộp/sửa/thay ảnh/xóa khi cuộc thi **ONGOING** (kiểm tra ở server); quá hạn → từ chối. DISQUALIFIED dùng cho bài vi phạm thể lệ hoặc dữ liệu cũ có ngày nộp sau hạn (không có chức năng nhập bù) | `SubmissionService`, `EvaluationService` |
| BR-15 | Mỗi học viên **tối đa 1 bài / 1 cuộc thi** | UNIQUE (`competition_id`, `student_id`) |
| BR-16..BR-18 | JPG/PNG/WebP (đuôi + MIME + magic bytes + giải mã), ≤ 10 MB/ảnh, 1–5 ảnh/bài, lưu `uploads/submissions/{competitionId}/{uuid}.{ext}`; thêm/bỏ ảnh → ghi file mới rồi mới xóa file cũ; xóa bài → xóa mọi file | `ImageValidator`, `FileStorageService`, `SubmissionService` |
| BR-19 | Bắt buộc `title` ≤ 150, ảnh, `description` ≤ 2000, `text_content` ≤ 4000 (ký tự chữ, không tính thẻ – BR-50) + `text_type` ∈ POEM/QUOTATION/STORY/OTHER | `SubmissionFormVm` (DataAnnotations) + CHECK |
| BR-20 | Học viên chỉ xem/sửa/xóa/tải bài của mình; Teacher chỉ bài cuộc thi mình chấm, sau hạn nộp (404 nếu không); ảnh luôn đi qua controller kiểm tra quyền | `SubmissionImagePolicy`, `ImageAccessService`, `StaffSubmissionService(judgeId)`, `EvaluationService.GetPageAsync` |
| BR-21 | Chỉ chấm khi cuộc thi **CLOSED**; chỉ giám khảo của cuộc thi; sửa/xóa phần chấm khi **chưa GRADED** | `EvaluationService` |
| BR-22 | **Mỗi giám khảo chấm mỗi bài 1 lần**; kết quả (`evaluation`) chỉ có khi mọi giám khảo đã chấm = trung bình điểm tổng | UNIQUE `judge_evaluation(submission_id, judge_id)`, UNIQUE `evaluation.submission_id`; `JuryResults` |
| BR-23 | Điểm 0–100 (2 số lẻ) cho mọi tiêu chí; tổng = Σ điểm × trọng số / 100 tính lại ở server; giám khảo không loại bài: chỉ Staff/Admin loại (lý do bắt buộc, sau đóng nộp hoặc sau công bố) | `EvaluationService`, `ResultCorrectionService`, `GradingMath`, CHECK `judge_score`, `judge_evaluation` |
| BR-24 | Bảng điểm: chủ bài + giám khảo sau GRADED, Staff / Admin (web) khi bài đã chấm đủ | `EvaluationService.GetScoreSheetAsync()` |
| BR-25, BR-26 | Ban giám khảo (TEACHER active, đúng 1 trưởng ban, phải thuộc ban); tiêu chí không trùng, trọng số > 0, tổng 100%, để trống thì chia đều phần còn lại sau khi xác nhận (`CriterionWeights`); khóa tiêu chí khi đã chấm; bỏ giám khảo đã chấm thì giữ `judge_evaluation` nhưng chỉ tính các giám khảo đang trong ban (`JuryResults`), thêm lại thì tính lại; thành viên cũ bị khóa vẫn hợp lệ khi lưu form | `CompetitionService` (Jury) + `jury-rows.js`, `criteria-rows.js` + `JuryResults` + CHECK `competition_criterion.weight_percent` |
| BR-29 | Sáu mốc cố định bắt buộc, theo thứ tự (ẩn trước ngày công bố, khoảng nộp, khoảng chấm bài, tự công bố kết quả); mốc tự đặt ≤ 12, chỉ để thông tin; khóa khi GRADED | `CompetitionSchedule` (`WhereAnnounced`, `GradingBlockedReason`), `CompetitionService`, `EvaluationService`, `ScheduleService` + `ScheduleBackgroundService` (10 phút), `CompetitionTimeline` |
| BR-50 | Rich text lọc khi lưu, khi hiển thị và khi API trả về; giới hạn tính theo ký tự chữ | `RichText` (HtmlSanitizer) |
| BR-53, BR-54 | Thông báo: chuông lưu ngay, e-mail và push chạy nền; push tùy chọn, chỉ tài khoản active | `NotificationService`, `NotificationDeliveryBackgroundService`, `PushService` |
| BR-27, BR-28 | Ngưỡng xếp loại chung (giảm dần, 0–100); so sánh bằng `decimal` đầy đủ, chỉ làm tròn khi hiển thị | `GradingMath`, `GradingCriterionService`, bảng `rating_threshold` |
| BR-30, BR-31 | Trao giải tự động khi công bố: xếp hạng dense theo trung bình, mỗi giải lấy hạng tiếp theo đến đủ `quantity` (không tách nhóm đồng hạng), đủ giá trị mỗi người; bài DISQUALIFIED không xếp hạng; **tối đa 1 giải / học viên / cuộc thi** | `GradingMath.Awards`, `CompetitionResultService` + UNIQUE `award_issued.submission_id` |
| BR-32, BR-33 | Xếp hạng dự kiến trước khi công bố; giải chỉ công khai khi GRADED; Staff chỉ sửa ngày/ghi chú, thu hồi phải ghi lý do (suất để trống) | `CompetitionResultService.GetRankingAsync`, `AwardIssuedService` |
| BR-48, BR-49 | Nhật ký mọi thay đổi + lượt mở/tải bài của Staff/Teacher/Admin, gắn cuộc thi / triển lãm / bài / tài khoản | `AuditActionFilter`, `AuditTargetService`, `AuditLogService` |
| BR-40 | Mọi bài có kết quả của cuộc thi **GRADED** (mọi xếp loại, trừ DISQUALIFIED) được gửi triển lãm | `ExhibitionEntryRules` |
| BR-41 | `asking_price` > 0 do học viên quyết định, NULL = chỉ trưng bày (BR-55); Staff không nhập giá | `ExhibitionEntryRules` + CHECK |
| BR-55 | Kho tranh: `submission.exhibition_offer` (NONE/DISPLAY/SALE) + `offer_price`; Staff thêm từ kho → ACCEPTED | `ExhibitionOfferService` + CHECK |
| BR-42 | Chỉ gửi tới triển lãm **UPCOMING**; trạng thái triển lãm tính tự động UPCOMING/ONGOING/FINISHED, hoặc CANCELLED (hủy trước khi bắt đầu, có lý do, entry PENDING/ACCEPTED → WITHDRAWN); chỉ xóa triển lãm khi chưa có entry | `ExhibitionService` + CHECK `CK_exhibition_cancel` |
| BR-43 | Đề xuất tới nhiều triển lãm cùng lúc; không gửi tới triển lãm trùng thời gian với nơi tranh đã ACCEPTED; không gửi 2 lần tới cùng triển lãm; đã SOLD thì không gửi nữa; duyệt → rút đề xuất trùng thời gian, bán → rút mọi entry khác (WITHDRAWN); Admin hủy bán chưa trả | `ExhibitionEntryRules` dưới `SubmissionWriteLock` + UNIQUE (`submission_id`, `exhibition_id`) |
| BR-44 | SOLD bắt buộc `sold_price` > 0, `sold_date` (trong khoảng ngày triển lãm), `customer_id`; bán muộn từ UNSOLD | CHECK + `ExhibitionEntryService` |
| BR-45 | Trả toàn bộ tiền cho học viên: `paid_to_student = 1`, `paid_amount` **bằng đúng** `sold_price`, `paid_date ≥ sold_date`; chỉ khi SOLD | CHECK + `ExhibitionEntryService` |
| BR-46 | Học viên sửa giá/rút đề xuất chỉ khi entry **PENDING**; mọi lần sửa dựa trên bản đang xem | `StudentExhibitionEntryService`, `ExhibitionEntryService`, `RowVersion` |
| BR-52 | Không ghi đè thay đổi của người khác: form web gửi `Version`, app gửi `rowVersion`; bản cũ → web báo lỗi, API 409; lưu cùng lúc → EF Core kiểm tra `row_version` | `RowVersion.EnsureUnchanged` / `Matches`, `ConcurrencyException`, cột `row_version` của `exhibition`, `exhibition_entry`, `exhibition_invitation`, `judge_evaluation`, `award_issued` |
| BR-47 | Tiền USD `DECIMAL(18,2)`, không âm | CHECK |

**Trạng thái hiển thị của Submission** (SUBMITTED / LOCKED / EVALUATED / AWARDED / DISQUALIFIED – BA mục 4.7b) **được suy ra** từ dữ liệu (cuộc thi, Evaluation, AwardIssued) → **không lưu cột `status`** trong bảng `submission`.

---

---

## 5. Cấu trúc solution / thư mục

```
institute-of-fine-arts/                         ← thư mục gốc repo
├── InstituteOfFineArts.sln                     ← mở bằng Visual Studio
├── README.md, .gitignore, .editorconfig
├── src/
│   └── InstituteOfFineArts.Web/                ← project ASP.NET Core MVC
│       ├── Program.cs                          ← cấu hình DI, middleware, xác thực, route
│       ├── appsettings.json                    ← chuỗi kết nối, cấu hình upload
│       ├── appsettings.Development.json
│       ├── Areas/
│       │   ├── Admin/   {Controllers, Views}   ← M03, M04, dashboard Admin, nhật ký, thư viện tiêu chí & ngưỡng
│       │   ├── Staff/   {Controllers, Views}   ← M05, M08, M09, M11 (dashboard tổng quan), xem học viên, Team
│       │   ├── Teacher/ {Controllers, Views}   ← M07 chấm bài theo tiêu chí, xem cuộc thi/triển lãm (11/2026)
│       │   └── Student/ {Controllers, Views}   ← M06, kết quả, triển lãm của học viên
│       ├── Controllers/                        ← HomeController, GalleryController, CompetitionsController (M02), AccountController (M01),
│       │                                          PasswordResetController, ProfileController, NotificationsController, FilesController,
│       │                                          ReportsController + FinanceReportsController (M10), ChartsController, ErrorController, Api/ (app mobile)
│       ├── Views/
│       │   ├── Home/, Competitions/, Gallery/, Account/, PasswordReset/, Profile/, Notifications/, Reports/, FinanceReports/, Error/
│       │   └── Shared/                         ← _Layout.cshtml, _LayoutDashboard.cshtml, _LayoutAuth.cshtml, _RailNav, _Alerts, Components/ (NotificationBell, CompetitionTimeline)
│       ├── Models/
│       │   ├── Entities/                       ← entity + BaseEntity (CreatedAt/UpdatedAt)
│       │   └── Enums/                          ← Role, Gender, EnrollmentStatus, CompetitionStatus, TextType,
│       │                                          Rating, ExhibitionStatus, EntryStatus, AuditCategory, InvitationStatus, MilestoneType
│       ├── ViewModels/                         ← *FormVm (dữ liệu nhập, có DataAnnotations), *Vm (hiển thị), PagedResult
│       ├── Data/
│       │   ├── AppDbContext.cs
│       │   ├── Configurations/                 ← IEntityTypeConfiguration<T>: khóa, CHECK, index cho từng bảng
│       │   ├── Migrations/                     ← sinh bởi dotnet ef
│       │   └── Seed/                           ← DbSeeder (Accounts, SampleData, Grading, Archive) + SampleArtwork; chạy ở môi trường Development
│       ├── Services/
│       │   ├── Interfaces/                     ← IAuthService, IProfileService, IStaffService, IStudentService, ICompetitionService,
│       │   │                                      ICompetitionAwardService, IFileStorageService, ISubmissionService, IPublicSiteService, IArtworkCatalogService,
│       │   │                                      IStaffSubmissionService, IEvaluationService, IAwardIssuedService, ICompetitionResultService,
│       │   │                                      IStudentResultService, IExhibitionService, IExhibitionEntryService,
│       │   │                                      ICustomerService, ICompetitionReportService, IExhibitionReportService, IAccountReportService,
│       │   │                                      IStaffDashboardService, ITeacherDashboardService, IResultCorrectionService, INotificationService,
│       │   │                                      IGradingCriterionService, IAuditLogService, IAuditTargetService, IAdminDashboardService, IChartDataService,
│       │   │                                      IDeadlineReminderService, IEmailService, IPushService, IImageAccessService, IThumbnailService, IWatermarkService,
│       │   │                                      IPasswordResetService, IReportExportService, IScheduleService, IStatusSyncService, IStudentCompetitionService,
│       │   │                                      IStudentExhibitionService, IStudentExhibitionEntryService, IStudentImportService,
│       │   │                                      IExhibitionInvitationService, IContentImageService
│       │   └── Implementations/
│       ├── Infrastructure/
│       │   ├── FileStorage/                    ← UploadOptions (FileStorageService, ThumbnailService ở Services/)
│       │   ├── Audit/, Filters/                ← AuditEntry, [AuditView], AuditActionFilter (nhật ký)
│       │   ├── Security/                       ← ClaimsPrincipal extensions (lấy Id người dùng), SessionValidator, LoginRateLimit
│       │   ├── Api/, Email/, Push/             ← JWT + cấu hình API, SMTP, Firebase (tùy chọn)
│       │   └── BackgroundJobs/                 ← StatusSync, DeadlineReminder, Schedule (chạy đúng giờ của mốc kế tiếp, chậm nhất 10 phút một lần), NotificationDelivery (+ hàng đợi), ContentImage (dọn ảnh mô tả không còn dùng)
│       ├── Helpers/                            ← ImageValidator, GradingMath, DateTimeHelper, CompetitionStatusResolver, RichText, RowVersion, RoleNames…
│       ├── Validation/                         ← attribute tự viết: [RichTextLength], [StrongPassword]
│       ├── Exceptions/                         ← BusinessException, NotFoundException, ConcurrencyException
│       ├── wwwroot/                            ← css/, js/, img/ (ảnh giao diện), lib/ (bootstrap, bootstrap-icons, chart.js, sweetalert2, tinymce, jquery…)
│       └── uploads/                            ← ảnh dự thi (File I/O) – KHÔNG commit
├── tests/
│   └── InstituteOfFineArts.Tests/              ← xUnit: Services/, Helpers/, Api/, Controllers/
├── mobile/                                     ← app Flutter (Student, Teacher, Staff, khách)
├── database/                                   ← 01_schema.sql, backups/, seed-images/; 02_seed_data.sql xuất ở Day 26 (để nộp)
├── scripts/                                    ← backup-db.cmd, restore-db.cmd
└── docs/                                       ← kế hoạch, tài liệu nộp, test case, phân công
```

**Quy ước tên lớp:** `XxxController`, `IXxxService` / `XxxService`, `XxxFormVm` (dữ liệu nhập), `XxxVm` (dữ liệu hiển thị), `XxxConfiguration` (cấu hình EF), `XxxException`.

---

## 6. Thiết kế cơ sở dữ liệu

- **Tên CSDL:** `IFA_DB` · **Collation:** `Vietnamese_100_CI_AS_SC_UTF8` – dữ liệu chính là tiếng Anh nhưng collation UTF-8 này vẫn sắp xếp/tìm kiếm tiếng Anh bình thường và lưu đúng nội dung tiếng Việt người dùng nhập; mọi cột chữ dùng `NVARCHAR`.
- **Quy ước:** tên bảng/cột `snake_case` số ít, khóa chính `id BIGINT IDENTITY(1,1)`, khóa ngoại `<bảng>_id`, thời gian `DATETIME2(0)`, tiền `DECIMAL(18,2)` (USD – BR-47), cờ `BIT`.
- **Enum:** lưu dạng `VARCHAR` + `CHECK` constraint (C#: enum + `.HasConversion<string>()` trong EF Core) – dễ đọc trong SSMS, không cần bảng lookup.
- **Giá trị mặc định** (trạng thái, số lượng, cờ…) do ứng dụng gán khi tạo; CSDL chỉ có DEFAULT ở các cột ghi rõ bên dưới. **UNIQUE** trong các bảng dưới đây là *unique index* (`UX_…`).
- **Audit:** mọi bảng có `created_at DATETIME2(0) NOT NULL DEFAULT SYSDATETIME()` và `updated_at DATETIME2(0) NULL` (gán tự động trong `AppDbContext.SaveChangesAsync` cho mọi entity kế thừa `BaseEntity`).
- **Quan hệ người dùng:** `account` (đăng nhập + thông tin cá nhân chung + role) 1–1 `staff_profile` (ADMIN, STAFF, TEACHER – đều là nhân sự học viện; tên bảng giữ nguyên, dùng chung cho Staff và Teacher) hoặc 1–1 `student_profile` (STUDENT).

### 6.1. ERD (Mermaid)

```mermaid
erDiagram
    account ||--o| staff_profile : "có hồ sơ NV"
    account ||--o| student_profile : "có hồ sơ HV"
    staff_profile ||--o{ competition : "tạo"
    competition ||--|{ competition_award : "có các giải"
    competition ||--o{ submission : "nhận bài"
    student_profile ||--o{ submission : "nộp"
    submission ||--o| evaluation : "được chấm"
    staff_profile ||--o{ evaluation : "chấm"
    competition_award ||--o{ award_issued : "được trao"
    submission ||--o| award_issued : "đạt giải"
    staff_profile ||--o{ award_issued : "ghi nhận"
    exhibition ||--o{ exhibition_entry : "trưng bày"
    submission ||--o{ exhibition_entry : "được gửi"
    customer ||--o{ exhibition_entry : "mua"
    staff_profile ||--o{ exhibition : "quản lý"
    account ||--o{ exhibition_entry : "đề xuất"
    exhibition ||--o{ exhibition_invitation : "lời mời"
    submission ||--o{ exhibition_invitation : "được mời"
    exhibition_entry |o--o| exhibition_invitation : "từ lời mời"
    competition ||--o{ competition_judge : "ban giám khảo"
    staff_profile ||--o{ competition_judge : "là giám khảo"
    competition ||--|{ competition_criterion : "chấm theo"
    grading_criterion ||--o{ competition_criterion : "được chọn"
    submission ||--o{ judge_evaluation : "mỗi giám khảo chấm"
    staff_profile ||--o{ judge_evaluation : "chấm"
    judge_evaluation ||--|{ judge_score : "điểm từng tiêu chí"
    competition_criterion ||--o{ judge_score : "của tiêu chí"
    submission ||--|{ submission_image : "1-5 ảnh"
    competition ||--o{ competition_milestone : "mốc timeline"
    account ||--o{ notification : "nhận"
    account ||--o{ device_token : "máy nhận push"
    account ||--o{ password_reset_token : "đặt lại mật khẩu"
    account |o--o{ audit_log : "thực hiện"

    account {
        bigint id PK
        varchar username UK
        varchar password_hash
        nvarchar full_name
        varchar email UK
        varchar phone
        date date_of_birth
        char gender
        nvarchar address
        varchar role "ADMIN STAFF TEACHER STUDENT"
        bit active
        varchar security_stamp
        datetime2 last_login_at
    }
    staff_profile {
        bigint id PK
        bigint account_id FK,UK
        varchar staff_code UK
        nvarchar position
        date joined_date
        nvarchar classes_in_charge
        nvarchar subjects_in_charge
        nvarchar qualification
        nvarchar notes
    }
    student_profile {
        bigint id PK
        bigint account_id FK,UK
        varchar student_code UK
        date enrollment_date
        nvarchar course_name
        nvarchar class_name
        varchar enrollment_status
        nvarchar notes
    }
    competition {
        bigint id PK
        varchar code UK
        nvarchar title
        nvarchar description
        nvarchar rules
        datetime2 start_date
        datetime2 end_date "han nop"
        varchar status "UPCOMING ONGOING CLOSED GRADED"
        datetime2 published_at
        bigint published_by FK
        varchar cover_image_path
        nvarchar result_remarks
        bigint created_by FK
    }
    competition_award {
        bigint id PK
        bigint competition_id FK
        nvarchar award_name
        int rank_no
        decimal prize_value
        nvarchar prize_description
        int quantity
    }
    submission {
        bigint id PK
        bigint competition_id FK
        bigint student_id FK
        nvarchar title
        varchar image_path
        varchar thumbnail_path
        nvarchar original_file_name
        bigint file_size
        varchar text_type
        nvarchar text_content
        nvarchar description
        datetime2 submitted_at
        nvarchar disqualified_reason
        datetime2 disqualified_at
    }
    evaluation {
        bigint id PK
        bigint submission_id FK,UK
        bigint evaluated_by FK
        varchar rating
        decimal total_score
        nvarchar positive_points
        nvarchar negative_points
        nvarchar improvement_areas
        datetime2 evaluated_at
    }
    award_issued {
        bigint id PK
        bigint competition_award_id FK
        bigint submission_id FK,UK
        bigint issued_by FK
        date issued_date
        nvarchar remarks
        rowversion row_version
    }
    exhibition {
        bigint id PK
        nvarchar name
        nvarchar description
        nvarchar venue
        nvarchar city
        date start_date
        date end_date
        varchar status "UPCOMING ONGOING FINISHED CANCELLED"
        datetime2 cancelled_at
        nvarchar cancel_reason
        bigint created_by FK
        rowversion row_version
    }
    exhibition_entry {
        bigint id PK
        bigint exhibition_id FK
        bigint submission_id FK
        decimal asking_price
        varchar status "PENDING ACCEPTED REJECTED SOLD UNSOLD WITHDRAWN"
        nvarchar reject_reason
        decimal sold_price
        date sold_date
        bigint customer_id FK
        bit paid_to_student
        decimal paid_amount
        date paid_date
        bigint proposed_by FK
        bigint reviewed_by FK
        nvarchar notes
        rowversion row_version
    }
    competition_judge {
        bigint id PK
        bigint competition_id FK
        bigint judge_id FK
        bit is_chair
    }
    grading_criterion {
        bigint id PK
        nvarchar name UK
        nvarchar description
        bit active
    }
    competition_criterion {
        bigint id PK
        bigint competition_id FK
        bigint criterion_id FK
        decimal weight_percent
        int sort_order
    }
    judge_evaluation {
        bigint id PK
        bigint submission_id FK
        bigint judge_id FK
        bit disqualified
        decimal total_score
        nvarchar positive_points
        nvarchar negative_points
        nvarchar improvement_areas
        rowversion row_version
    }
    judge_score {
        bigint id PK
        bigint judge_evaluation_id FK
        bigint competition_criterion_id FK
        decimal score
        nvarchar comment
    }
    submission_image {
        bigint id PK
        bigint submission_id FK
        varchar image_path
        varchar content_type
        int sort_order
        bit is_cover
    }
    rating_threshold {
        bigint id PK
        varchar rating UK
        decimal min_score
    }
    customer {
        bigint id PK
        nvarchar full_name
        varchar email
        varchar phone
        nvarchar address
        nvarchar notes
    }
    competition_milestone {
        bigint id PK
        bigint competition_id FK
        varchar type
        date date
        nvarchar title
        nvarchar content
        int sort_order
    }
    notification {
        bigint id PK
        bigint account_id FK
        nvarchar title
        nvarchar message
        varchar link
        bit is_read
    }
    device_token {
        bigint id PK
        bigint account_id FK
        varchar token UK
        varchar platform
        datetime2 last_seen_at
    }
    password_reset_token {
        bigint id PK
        bigint account_id FK
        char token_hash UK
        datetime2 expires_at
        datetime2 used_at
    }
    audit_log {
        bigint id PK
        bigint account_id FK
        varchar action
        varchar category
        nvarchar summary
        bigint competition_id
        bigint exhibition_id
        bigint submission_id
        bigint target_account_id
        nvarchar details
        varchar ip_address
    }
```

> Mọi bảng có thêm `created_at`, `updated_at` (không vẽ trong ERD cho gọn). ERD chính thức để nộp: vẽ lại bằng **draw.io** từ chính file `database/01_schema.sql` (xuất từ EF Core migration).

### 6.2. Chi tiết từng bảng

#### 6.2.1. `account` – Tài khoản đăng nhập + thông tin cá nhân chung (Entity `Account`)
| Cột | Kiểu SQL Server | Null | Ràng buộc / Mặc định | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY(1,1) | ✘ | **PK** | |
| username | VARCHAR(50) | ✘ | **UNIQUE** | Tên đăng nhập |
| password_hash | VARCHAR(100) | ✘ | | BCrypt (60 ký tự) |
| full_name | NVARCHAR(100) | ✘ | | |
| email | VARCHAR(100) | ✘ | **UNIQUE** | |
| phone | VARCHAR(20) | ✔ | | |
| date_of_birth | DATE | ✔ | | |
| gender | CHAR(1) | ✔ | CHECK (`M`,`F`,`O`) | |
| address | NVARCHAR(255) | ✔ | | |
| role | VARCHAR(20) | ✘ | CHECK (`ADMIN`,`STAFF`,`TEACHER`,`STUDENT`) | 1 tài khoản 1 role (BR-03); migration 11/2026 đổi MANAGER → STAFF |
| active | BIT | ✘ | (ứng dụng đặt = 1) | `0` = khóa/vô hiệu hóa (BR-04, BR-05) – thay cho xóa cứng |
| security_stamp | VARCHAR(36) | ✘ | DEFAULT chuỗi ngẫu nhiên (`NEWID()`, bỏ dấu `-`) | Đổi khi khóa, đổi role, đổi mật khẩu → mọi phiên cũ hết hiệu lực (BR-05) |
| last_login_at | DATETIME2(0) | ✔ | | `AuthService` cập nhật khi đăng nhập thành công |
| created_at / updated_at | DATETIME2(0) | ✘ / ✔ | DEFAULT SYSDATETIME() | Audit |

Index: `UX_account_username`, `UX_account_email`, `IX_account_role`.

#### 6.2.2. `staff_profile` – Thông tin công việc của nhân sự (Entity `StaffProfile`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| account_id | BIGINT | ✘ | **FK → account(id)**, **UNIQUE** | 1–1 |
| staff_code | VARCHAR(20) | ✘ | **UNIQUE** | VD: `NV0001` |
| position | NVARCHAR(100) | ✔ | | Giảng viên, Trưởng bộ môn… |
| joined_date | DATE | ✘ | | Ngày vào làm |
| classes_in_charge | NVARCHAR(255) | ✔ | | Lớp phụ trách (chuỗi, VD “HH01, HH02”) |
| subjects_in_charge | NVARCHAR(255) | ✔ | | Môn phụ trách |
| qualification | NVARCHAR(255) | ✔ | | Trình độ |
| notes | NVARCHAR(MAX) | ✔ | | Ghi chú (đề bài yêu cầu) |
| created_at / updated_at | DATETIME2(0) | | | |

> Lớp/môn lưu dạng chuỗi để đơn giản (đề bài không yêu cầu quản lý lớp/môn). Mở rộng M12 có thể tách bảng `class_room`, `subject`.

#### 6.2.3. `student_profile` – Thông tin nhập học (Entity `StudentProfile`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| account_id | BIGINT | ✘ | **FK → account(id)**, **UNIQUE** | |
| student_code | VARCHAR(20) | ✘ | **UNIQUE** | VD: `HV0001` |
| enrollment_date | DATE | ✘ | | Ngày nhập học |
| course_name | NVARCHAR(100) | ✘ | | Khóa: Hội họa, Hoạt hình… |
| class_name | NVARCHAR(50) | ✔ | | |
| enrollment_status | VARCHAR(20) | ✘ | CHECK (`STUDYING`,`GRADUATED`,`SUSPENDED`,`DROPPED`) | |
| notes | NVARCHAR(MAX) | ✔ | | |
| created_at / updated_at | DATETIME2(0) | | | |

Index: `IX_student_profile_class_name`.

#### 6.2.4. `competition` – Cuộc thi (Entity `Competition`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| code | VARCHAR(20) | ✘ | **UNIQUE** | VD: `CT2026-01` |
| title | NVARCHAR(200) | ✘ | | |
| description | NVARCHAR(MAX) | ✔ | | Chi tiết – HTML đã lọc từ trình soạn thảo rich text (BR-50), ≤ 4000 ký tự chữ; dữ liệu cũ có thể là chữ thường |
| rules | NVARCHAR(MAX) | ✔ | | Thể lệ/điều kiện – như `description` |
| start_date | DATETIME2(0) | ✘ | | Mở nhận bài từ lúc này (không chọn giờ: 00:00) |
| end_date | DATETIME2(0) | ✘ | CHECK (`end_date >= start_date`) (BR-06) | **Hạn nộp** (không chọn giờ: 23:59:59) |
| status | VARCHAR(20) | ✘ | CHECK (`UPCOMING`,`ONGOING`,`CLOSED`,`GRADED`) | UPCOMING/ONGOING/CLOSED **tính từ ngày** (BR-07), `StatusSyncBackgroundService` chỉ đồng bộ cột; **GRADED** khi Staff công bố hoặc hệ thống tự công bố vào ngày Results announcement (BR-08, BR-29) |
| published_at | DATETIME2(0) | ✔ | | Thời điểm công bố kết quả |
| published_by | BIGINT | ✔ | **FK → staff_profile(id)** | Staff công bố |
| cover_image_path | VARCHAR(500) | ✔ | | Ảnh bìa (File I/O) |
| result_remarks | NVARCHAR(MAX) | ✔ | | Nhận xét chung về cuộc thi |
| created_by | BIGINT | ✘ | **FK → staff_profile(id)** | |
| created_at / updated_at | DATETIME2(0) | | | |

Index: `IX_competition_status_dates (status, start_date, end_date)`.

#### 6.2.5. `competition_award` – Giải thưởng dự kiến của cuộc thi (Entity `CompetitionAward`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| competition_id | BIGINT | ✘ | **FK → competition(id)** ON DELETE CASCADE | |
| award_name | NVARCHAR(100) | ✘ | UNIQUE (`competition_id`, `award_name`) | Giải Nhất, Nhì, Khuyến khích… |
| rank_no | INT | ✘ | CHECK (≥ 1) (BR-09) | 1 = cao nhất (thuộc tính C# `Rank`, map sang cột `rank_no` – tránh trùng hàm `RANK` của SQL) |
| prize_value | DECIMAL(18,2) | ✘ | CHECK (≥ 0) | **Giá trị giải (yêu cầu tài chính)** |
| prize_description | NVARCHAR(500) | ✔ | | Hiện vật, giấy khen… |
| quantity | INT | ✘ | CHECK (> 0) | Số suất |
| created_at / updated_at | DATETIME2(0) | | | |

#### 6.2.6. `submission` – Bài dự thi (Entity `Submission`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| competition_id | BIGINT | ✘ | **FK → competition(id)** | |
| student_id | BIGINT | ✘ | **FK → student_profile(id)** | |
| title | NVARCHAR(150) | ✘ | | Tên tranh (BR-19) |
| image_path | VARCHAR(500) | ✘ | | Đường dẫn tương đối của **ảnh đại diện** (JPG/PNG/WebP); mọi ảnh ở `submission_image` |
| thumbnail_path | VARCHAR(500) | ✔ | | |
| original_file_name | NVARCHAR(255) | ✘ | | Chỉ để hiển thị/tải xuống |
| file_size | BIGINT | ✘ | CHECK (> 0) | byte |
| text_type | VARCHAR(20) | ✘ | CHECK (`POEM`,`QUOTATION`,`STORY`,`OTHER`) | Loại phần chữ kèm (BR-19) |
| text_content | NVARCHAR(MAX) | ✘ | | Thơ/trích dẫn/câu chuyện – HTML đã lọc (BR-50), ≤ 4000 ký tự chữ (migration `RichTextFields`) |
| description | NVARCHAR(MAX) | ✘ | | Vì sao sáng tác, vì sao xứng đáng nhất… – HTML đã lọc (BR-50), ≤ 2000 ký tự chữ |
| submitted_at | DATETIME2(0) | ✘ | DEFAULT SYSDATETIME() | Ngày đăng |
| disqualified_reason | NVARCHAR(1000) | ✔ | | Lý do Staff/Admin loại bài **sau khi công bố** (BR-32); có giá trị thì kết quả luôn DISQUALIFIED, kể cả khi công bố lại (migration `PostPublishCorrections`) |
| disqualified_at | DATETIME2(0) | ✔ | | Thời điểm loại bài sau công bố |
| exhibition_offer | VARCHAR(10) | ✘ | DEFAULT `NONE`, CHECK (`NONE`,`DISPLAY`,`SALE`) | Lựa chọn của học viên cho triển lãm (BR-55) |
| offer_price | DECIMAL(18,2) | ✔ | CHECK: có và > 0 khi `SALE`, NULL khi khác | Giá khi cho bán (BR-55) |
| created_at / updated_at | DATETIME2(0) | | | `updated_at` = lần sửa gần nhất |

> Không có cột `status`: trạng thái hiển thị (SUBMITTED/LOCKED/EVALUATED/AWARDED/DISQUALIFIED) được suy ra (mục 4.4).

Ràng buộc/Index: **UNIQUE (`competition_id`, `student_id`)** (BR-15), `IX_submission_competition_submitted (competition_id, submitted_at)` (phục vụ báo cáo theo khoảng ngày), `IX_submission_student`.

#### 6.2.7. `evaluation` – Kết quả chấm của bài (Entity `Evaluation`)

> Từ 11/2026 `evaluation` là **kết quả cuối** của bài, do hệ thống ghi khi **mọi giám khảo** đã chấm (`JuryResults`): `rating` suy ra từ ngưỡng, `total_score DECIMAL(9,4)` = trung bình ban, `evaluated_by` = trưởng ban; DISQUALIFIED thì `negative_points` = lý do của giám khảo. Phần chấm của từng giám khảo ở `judge_evaluation`. Nhờ vậy giải, triển lãm, gallery, báo cáo, biểu đồ vẫn đọc 1 dòng/bài.
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| submission_id | BIGINT | ✘ | **FK → submission(id)**, **UNIQUE** | 1 kết quả / bài (BR-22) |
| evaluated_by | BIGINT | ✘ | **FK → staff_profile(id)** | Trưởng ban (hoặc giám khảo đầu tiên) |
| total_score | DECIMAL(9,4) | ✔ | | Trung bình ban, cắt 4 số lẻ (null khi loại / chấm kiểu cũ) |
| rating | VARCHAR(20) | ✘ | CHECK (`BEST`,`BETTER`,`GOOD`,`MODERATE`,`NORMAL`,`DISQUALIFIED`) | Xuất sắc nhất → Bị loại |
| positive_points | NVARCHAR(MAX) | ✔ | | Chỉ dữ liệu cũ (chấm một người); từ khi có ban giám khảo để trống – nhận xét đọc từ `judge_evaluation` (`JudgeComments`) |
| negative_points | NVARCHAR(MAX) | ✔ | | Lý do khi DISQUALIFIED (gộp lý do của các giám khảo, cắt ở 2000 ký tự); ngoài ra như trên |
| improvement_areas | NVARCHAR(MAX) | ✔ | | Chỉ dữ liệu cũ, như `positive_points` |
| evaluated_at | DATETIME2(0) | ✘ | DEFAULT SYSDATETIME() | |
| created_at / updated_at | DATETIME2(0) | | | |

Index: `IX_evaluation_rating (rating)` (lọc theo xếp loại – yêu cầu đề bài).
```sql
-- BR-23: bài bị loại phải có lý do (ghi vào negative_points)
CONSTRAINT CK_evaluation_dq_reason CHECK (rating <> 'DISQUALIFIED' OR negative_points IS NOT NULL)
```

#### 6.2.8. `award_issued` – Giải đã trao (Entity `AwardIssued`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| competition_award_id | BIGINT | ✘ | **FK → competition_award(id)** | Giải nào (suy ra cuộc thi nào) |
| submission_id | BIGINT | ✘ | **FK → submission(id)**, **UNIQUE** | Bài nào (suy ra học viên nào) – UNIQUE ⇒ **tối đa 1 giải / học viên / cuộc thi** (BR-31, hệ quả BR-15) |
| issued_by | BIGINT | ✘ | **FK → staff_profile(id)** | |
| issued_date | DATE | ✘ | DEFAULT CAST(SYSDATETIME() AS DATE) | |
| remarks | NVARCHAR(MAX) | ✔ | | Nhận xét khi trao giải / nhận xét về cuộc thi |
| row_version | ROWVERSION | | | Chống ghi đè đồng thời (review B2) |
| created_at / updated_at | DATETIME2(0) | | | |

> Từ 11/2026 `award_issued` do `CompetitionResultService.PublishAsync` tạo khi công bố, theo xếp hạng (`GradingMath.Awards`, BR-30, BR-31 – đồng hạng có thể vượt `quantity`). `AwardIssuedService` chỉ sửa ngày/ghi chú và thu hồi (bắt buộc lý do, ghi `audit_log` – BR-33).

#### 6.2.9. `exhibition` – Triển lãm (Entity `Exhibition`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| name | NVARCHAR(200) | ✘ | | |
| description | NVARCHAR(MAX) | ✔ | | |
| venue | NVARCHAR(255) | ✘ | | Địa điểm |
| city | NVARCHAR(100) | ✘ | | Tỉnh/thành (triển lãm trong nước) |
| organizer | NVARCHAR(200) | ✔ | | Đơn vị tổ chức |
| start_date | DATE | ✘ | | |
| end_date | DATE | ✘ | CHECK (`end_date >= start_date`) | |
| status | VARCHAR(20) | ✘ | CHECK (`UPCOMING`,`ONGOING`,`FINISHED`,`CANCELLED`) | Tính tự động theo ngày (BR-42), `StatusSyncBackgroundService` đồng bộ; `CANCELLED` khi Staff hủy |
| cancelled_at | DATETIME2(0) | ✔ | CHECK `CK_exhibition_cancel` | Lúc hủy (chỉ khi chưa bắt đầu) |
| cancel_reason | NVARCHAR(500) | ✔ | Bắt buộc khi `CANCELLED` | Lý do hủy, gửi cho học viên |
| created_by | BIGINT | ✘ | **FK → staff_profile(id)** | Staff |
| row_version | ROWVERSION | | | Chống ghi đè đồng thời (review B2) |
| created_at / updated_at | DATETIME2(0) | | | |

#### 6.2.10. `exhibition_entry` – Tranh gửi triển lãm & bán tranh (Entity `ExhibitionEntry`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| exhibition_id | BIGINT | ✘ | **FK → exhibition(id)** | |
| submission_id | BIGINT | ✘ | **FK → submission(id)** | Bài có kết quả của cuộc thi GRADED, không bị loại (BR-40) |
| asking_price | DECIMAL(18,2) | ✔ | CHECK (NULL hoặc > 0); CHECK: SOLD/UNSOLD phải có giá | **Giá do học viên quyết định** (BR-41); NULL = chỉ trưng bày, không bán (BR-55) |
| status | VARCHAR(20) | ✘ | CHECK (`PENDING`,`ACCEPTED`,`REJECTED`,`SOLD`,`UNSOLD`,`WITHDRAWN`) | HV đề xuất → `PENDING`; Staff thêm từ kho hoặc HV đồng ý lời mời → `ACCEPTED`; triển lãm kết thúc không bán → `UNSOLD`; triển lãm hủy / duyệt ở nơi trùng thời gian / bán ở nơi khác / chưa duyệt khi bắt đầu → `WITHDRAWN` |
| reject_reason | NVARCHAR(500) | ✔ | | Bắt buộc khi `REJECTED` hoặc `WITHDRAWN` |
| sold_price | DECIMAL(18,2) | ✔ | CHECK (> 0) | **Giá bán thực tế** (mặc định = `asking_price`) |
| sold_date | DATE | ✔ | | Trong khoảng ngày triển lãm (BR-44) |
| customer_id | BIGINT | ✔ | **FK → customer(id)** | Người mua |
| paid_to_student | BIT | ✘ | | Đã trả tiền cho học viên chưa (BR-45) |
| paid_amount | DECIMAL(18,2) | ✔ | CHECK (≥ 0) | Số tiền đã trả, **bằng đúng** `sold_price` (BR-45) |
| paid_date | DATE | ✔ | CHECK (`paid_date >= sold_date`) | |
| proposed_by | BIGINT | ✘ | **FK → account(id)** | Người tạo entry (học viên hoặc staff) |
| reviewed_by | BIGINT | ✔ | **FK → staff_profile(id)** | Staff duyệt/từ chối/ghi nhận bán |
| notes | NVARCHAR(500) | ✔ | | Ghi chú; hủy giao dịch bán ghi thêm "Sale voided on …: lý do" |
| row_version | ROWVERSION | | | Chống ghi đè đồng thời (review B2, BR-46) |
| created_at / updated_at | DATETIME2(0) | | | |

CHECK nghiệp vụ (BR-44, BR-45) – trạng thái thanh toán `paymentStatus` (N/A → UNPAID → PAID) **suy ra**, không lưu:
```sql
-- Đã bán thì bắt buộc có giá bán, ngày bán và khách hàng
CONSTRAINT CK_entry_sold CHECK (status <> 'SOLD' OR (sold_price IS NOT NULL AND sold_date IS NOT NULL AND customer_id IS NOT NULL)),
-- Chỉ được đánh dấu đã trả tiền cho học viên khi tranh đã bán, phải có số tiền và ngày trả
CONSTRAINT CK_entry_paid CHECK (paid_to_student = 0 OR (status = 'SOLD' AND paid_amount IS NOT NULL AND paid_date IS NOT NULL)),
-- Từ chối hoặc rút ra thì phải có lý do
CONSTRAINT CK_entry_reject CHECK (status NOT IN ('REJECTED','WITHDRAWN') OR reject_reason IS NOT NULL)
```
```sql
-- TC-M09-04: một bài chỉ gửi một lần tới cùng một triển lãm
CREATE UNIQUE INDEX UX_entry_submission_exhibition ON exhibition_entry (submission_id, exhibition_id);
-- BR-43 (29/11/2026): "không được duyệt ở hai triển lãm trùng thời gian" và "đã SOLD thì không gửi nữa" không viết
-- được bằng index → ExhibitionEntryRules kiểm tra trong transaction khóa dòng submission (SubmissionWriteLock)
```
Index: `IX_entry_exhibition_status (exhibition_id, status)`. (Vì UNIQUE ở trên, tranh đã REJECTED / WITHDRAWN ở một triển lãm không đề xuất lại được tới chính triển lãm đó.)

#### 6.2.11. `customer` – Khách mua tranh (Entity `Customer`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| full_name | NVARCHAR(100) | ✘ | | |
| email | VARCHAR(100) | ✔ | | |
| phone | VARCHAR(20) | ✔ | | |
| address | NVARCHAR(255) | ✔ | | |
| notes | NVARCHAR(500) | ✔ | | |
| created_at / updated_at | DATETIME2(0) | | | |

Index: `IX_customer_phone`.

#### 6.2.12. Bảng thêm từ 11/2026 – ban giám khảo, chấm theo tiêu chí, nhiều ảnh, nhật ký

**`competition_judge`** – ban giám khảo (Entity `CompetitionJudge`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| competition_id | BIGINT | ✘ | **FK → competition(id)** ON DELETE CASCADE | |
| judge_id | BIGINT | ✘ | **FK → staff_profile(id)** RESTRICT | Tài khoản TEACHER |
| is_chair | BIT | ✘ | | Trưởng ban (tối đa 1) |

Index: **UNIQUE (`competition_id`, `judge_id`)**, `IX_competition_judge_judge`.

**`grading_criterion`** – thư viện tiêu chí, Admin quản lý (Entity `GradingCriterion`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| name | NVARCHAR(100) | ✘ | **UNIQUE** | VD Colour, Composition, Light and shadow |
| description | NVARCHAR(500) | ✔ | | Giám khảo cần nhìn gì |
| active | BIT | ✘ | DEFAULT 1 | 0 = ẩn (không xóa tiêu chí đã dùng) |

**`competition_criterion`** – tiêu chí của cuộc thi (Entity `CompetitionCriterion`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| competition_id | BIGINT | ✘ | **FK → competition(id)** CASCADE | |
| criterion_id | BIGINT | ✘ | **FK → grading_criterion(id)** RESTRICT | |
| weight_percent | DECIMAL(5,2) | ✘ | CHECK `> 0 AND <= 100` | Tổng 100% kiểm tra ở service (nhiều dòng) |
| sort_order | INT | ✘ | | Thứ tự hiển thị |

Index: **UNIQUE (`competition_id`, `criterion_id`)**.

**`judge_evaluation`** – phần chấm của một giám khảo cho một bài (Entity `JudgeEvaluation`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| submission_id | BIGINT | ✘ | **FK → submission(id)** CASCADE | |
| judge_id | BIGINT | ✘ | **FK → staff_profile(id)** RESTRICT | |
| disqualified | BIT | ✘ | | Giám khảo loại bài |
| total_score | DECIMAL(5,2) | ✔ | CHECK 0–100 | Σ điểm × trọng số / 100 (null khi loại) |
| positive_points / negative_points / improvement_areas | NVARCHAR(MAX) | ✔ | CHECK: loại → có `negative_points`, không có `total_score` | Nhận xét chung của giám khảo |
| evaluated_at | DATETIME2(0) | ✘ | DEFAULT SYSDATETIME() | |
| row_version | ROWVERSION | | | Chống ghi đè đồng thời (review B2) |

Index: **UNIQUE (`submission_id`, `judge_id`)** (BR-22), `IX_judge_evaluation_judge`.

**`judge_score`** – điểm từng tiêu chí (Entity `JudgeScore`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| judge_evaluation_id | BIGINT | ✘ | **FK → judge_evaluation(id)** CASCADE | |
| competition_criterion_id | BIGINT | ✘ | **FK → competition_criterion(id)** NO ACTION | |
| score | DECIMAL(5,2) | ✘ | CHECK `0..100` | |
| comment | NVARCHAR(1000) | ✔ | | Nhận xét riêng tiêu chí |

Index: **UNIQUE (`judge_evaluation_id`, `competition_criterion_id`)**.

**`rating_threshold`** – ngưỡng xếp loại chung (Entity `RatingThreshold`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| rating | VARCHAR(20) | ✘ | **UNIQUE**, CHECK (`BEST`,`BETTER`,`GOOD`,`MODERATE`) | Dưới MODERATE = NORMAL |
| min_score | DECIMAL(5,2) | ✘ | CHECK 0–100 | Mặc định 90 / 80 / 65 / 50; giảm dần (service) |

**`submission_image`** – các ảnh của bài (Entity `SubmissionImage`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| submission_id | BIGINT | ✘ | **FK → submission(id)** CASCADE | |
| image_path / thumbnail_path | VARCHAR(500) | ✘ / ✔ | | Đường dẫn tương đối |
| original_file_name | NVARCHAR(255) | ✘ | | |
| file_size | BIGINT | ✘ | | ≤ 10 MB |
| content_type | VARCHAR(20) | ✘ | CHECK (`image/jpeg`,`image/png`,`image/webp`) | |
| sort_order | INT | ✘ | | |
| is_cover | BIT | ✘ | | Đúng 1 ảnh đại diện / bài (service); chép sang các cột ảnh của `submission` |

Index `IX_submission_image_order` (`submission_id`, `sort_order`).

**`audit_log`** – nhật ký (Entity `AuditLog`): `account_id` (FK SET NULL), `username`, `action`, **`category`** (`LOGIN`,`ACCOUNT`,`COMPETITION`,`SUBMISSION`,`GRADING`,`AWARD`,`EXHIBITION`,`SALE`,`OTHER`), **`summary`** (câu mô tả), `entity`, `entity_id`, **`competition_id`**, **`exhibition_id`**, **`submission_id`**, **`target_account_id`** (không FK – nhật ký còn sau khi xóa đối tượng), `details` (≤ 1000, có "Changes: cũ → mới"), `ip_address`. Index theo (`competition_id`, `created_at`), (`exhibition_id`, …), (`submission_id`, …), (`target_account_id`, …), (`account_id`, …), `IX_audit_log_created_at` (`created_at`), `IX_audit_log_username_action` (`username`, `action`, `created_at` – chặn đăng nhập sai, BR-05).

**`competition_milestone`** – mốc timeline của cuộc thi (Entity `CompetitionMilestone`, BR-29, migration `CompetitionTimeline`, `MilestoneTypes`)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| competition_id | BIGINT | ✘ | **FK → competition(id)** ON DELETE CASCADE | Index `(competition_id, date, sort_order)` |
| type | VARCHAR(20) | ✘ | CHECK (`OTHER`,`ANNOUNCED`,`GRADING_START`,`GRADING_END`,`RESULTS`), mặc định `OTHER`; UNIQUE `UX_competition_milestone_type (competition_id, type)` với `type <> 'OTHER'` | Mốc cố định nào (hệ thống làm gì vào ngày đó); `OTHER` = mốc tự đặt |
| date | DATETIME2(0) | ✘ | | Ngày giờ của mốc (không chọn giờ: 00:00; `GRADING_END`: 23:59:59) |
| title | NVARCHAR(100) | ✘ | | Vd "Award ceremony"; mốc cố định lấy tên cố định |
| content | NVARCHAR(1000) | ✔ | | Nội dung, tùy chọn |
| sort_order | INT | ✘ | | Thứ tự trong cùng ngày |
| created_at, updated_at | DATETIME2(0) | | | |

Mốc "Submissions open / close" và "Results published" **không lưu** trong bảng này: chúng lấy từ `competition.start_date`, `end_date`, `published_at` (`Helpers/CompetitionTimeline`), nên không thể lệch với trạng thái cuộc thi.

**`notification`** – thông báo trong hệ thống (Entity `Notification`, BR-53)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| account_id | BIGINT | ✘ | **FK → account(id)** CASCADE | Người nhận |
| title | NVARCHAR(150) | ✘ | | Tiếng Anh |
| message | NVARCHAR(1000) | ✘ | | |
| link | VARCHAR(255) | ✔ | | URL tương đối khi bấm vào |
| is_read | BIT | ✘ | | |
| created_at, updated_at | DATETIME2(0) | | | |

Index `IX_notification_account_read` (`account_id`, `is_read`, `created_at`).

**`device_token`** – máy nhận push của app mobile (Entity `DeviceToken`, BR-54)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| account_id | BIGINT | ✘ | **FK → account(id)** CASCADE | Tài khoản đang đăng nhập trên máy; index `IX_device_token_account` |
| token | VARCHAR(512) | ✘ | **UNIQUE** `UX_device_token_token` | Token FCM; đăng nhập tài khoản khác thì chuyển sang tài khoản đó |
| platform | VARCHAR(20) | ✘ | | `android` / `ios` |
| last_seen_at | DATETIME2(0) | ✘ | | Quá 60 ngày không đăng ký lại thì không gửi (`Push:StaleAfterDays`) |
| created_at, updated_at | DATETIME2(0) | | | |

**`password_reset_token`** – liên kết đặt lại mật khẩu (Entity `PasswordResetToken`, F-M16-01)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| account_id | BIGINT | ✘ | **FK → account(id)** CASCADE | |
| token_hash | CHAR(64) | ✘ | **UNIQUE** `UX_password_reset_token_hash` | SHA-256 (hex) của token gửi qua e-mail; không lưu token gốc |
| expires_at | DATETIME2 | ✘ | | Hết hạn |
| used_at | DATETIME2 | ✔ | | Đã dùng thì không dùng lại được |
| created_at, updated_at | DATETIME2(0) | | | |

#### `exhibition_invitation` – Lời mời đưa tranh vào triển lãm (Entity `ExhibitionInvitation`, BR-51, 12/2026)
| Cột | Kiểu | Null | Ràng buộc | Ghi chú |
|---|---|---|---|---|
| id | BIGINT IDENTITY | ✘ | **PK** | |
| exhibition_id | BIGINT | ✘ | **FK → exhibition(id)** ON DELETE CASCADE | |
| submission_id | BIGINT | ✘ | **FK → submission(id)** | Tranh được mời |
| invited_by | BIGINT | ✘ | **FK → staff_profile(id)** | Staff mời |
| message | NVARCHAR(500) | ✔ | | Lời nhắn |
| respond_by | DATE | ✘ | | Hạn trả lời |
| status | VARCHAR(20) | ✘ | CHECK (`PENDING`,`ACCEPTED`,`DECLINED`,`WITHDRAWN`,`EXPIRED`) | |
| responded_at | DATETIME2 | ✔ | | Lúc học viên trả lời |
| decline_reason | NVARCHAR(300) | ✔ | | |
| entry_id | BIGINT | ✔ | **FK → exhibition_entry(id)** ON DELETE SET NULL | Tranh trong triển lãm khi đồng ý |
| row_version | ROWVERSION | | | |
| created_at, updated_at | DATETIME2(0) | | | |

Unique có điều kiện `UX_invitation_pending (submission_id, exhibition_id) WHERE status = 'PENDING'`; index `IX_invitation_exhibition_status`.

CSDL hiện có **24 bảng** (gồm `password_reset_token`, `audit_log`, `notification`, `device_token`).

### 6.3. Trích đoạn script tạo bảng (mẫu – 2 bảng)

> Schema được tạo bằng **EF Core Code-First Migrations**. Script SQL dưới đây là **minh họa rút gọn** để đọc: trong `database/01_schema.sql` thật (xuất bằng `dotnet ef migrations script`), UNIQUE là **unique index** (`UX_…`) và DEFAULT không đặt tên riêng (quy ước ở mục 6.2).
```sql
-- =============================================================
-- 01_schema.sql : Tạo toàn bộ bảng cho IFA_DB (sinh từ EF Core migrations)
-- =============================================================

-- Bảng tài khoản đăng nhập (dùng chung cho mọi role)
CREATE TABLE account (
    id             BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_account PRIMARY KEY,
    username       VARCHAR(50)   NOT NULL CONSTRAINT UX_account_username UNIQUE,
    password_hash  VARCHAR(100)  NOT NULL,              -- BCrypt hash, không lưu mật khẩu thô
    full_name      NVARCHAR(100) NOT NULL,              -- NVARCHAR để lưu Unicode (người dùng có thể nhập tiếng Việt có dấu)
    email          VARCHAR(100)  NOT NULL CONSTRAINT UX_account_email UNIQUE,
    phone          VARCHAR(20)   NULL,
    date_of_birth  DATE          NULL,
    gender         CHAR(1)       NULL CONSTRAINT CK_account_gender CHECK (gender IN ('M','F','O')),
    address        NVARCHAR(255) NULL,
    role           VARCHAR(20)   NOT NULL CONSTRAINT CK_account_role
                       CHECK (role IN ('ADMIN','STAFF','TEACHER','STUDENT')),
    active         BIT           NOT NULL,              -- 0 = khóa (BR-04)
    security_stamp VARCHAR(36)   NOT NULL DEFAULT LOWER(REPLACE(CONVERT(VARCHAR(36), NEWID()), '-', '')),  -- BR-05
    last_login_at  DATETIME2(0)  NULL,
    created_at     DATETIME2(0)  NOT NULL CONSTRAINT DF_account_created DEFAULT SYSDATETIME(),
    updated_at     DATETIME2(0)  NULL
);

-- Bảng bài dự thi: mỗi học viên chỉ 1 bài cho 1 cuộc thi (BR-15); trạng thái hiển thị được suy ra, không lưu
CREATE TABLE submission (
    id                 BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_submission PRIMARY KEY,
    competition_id     BIGINT        NOT NULL CONSTRAINT FK_submission_competition REFERENCES competition(id),
    student_id         BIGINT        NOT NULL CONSTRAINT FK_submission_student REFERENCES student_profile(id),
    title              NVARCHAR(150) NOT NULL,          -- BR-19: ≤ 150 ký tự
    image_path         VARCHAR(500)  NOT NULL,          -- đường dẫn tương đối trong uploads/
    thumbnail_path     VARCHAR(500)  NULL,
    original_file_name NVARCHAR(255) NOT NULL,
    file_size          BIGINT        NOT NULL CONSTRAINT CK_submission_size CHECK (file_size > 0),
    text_type          VARCHAR(20)   NOT NULL CONSTRAINT CK_submission_text_type
                           CHECK (text_type IN ('POEM','QUOTATION','STORY','OTHER')),
    text_content       NVARCHAR(MAX)  NOT NULL,         -- thơ/trích dẫn/câu chuyện (HTML, ≤ 4000 ký tự chữ)
    description        NVARCHAR(MAX)  NOT NULL,         -- vì sao sáng tác tranh này (HTML, ≤ 2000 ký tự chữ)
    submitted_at       DATETIME2(0)  NOT NULL CONSTRAINT DF_submission_submitted DEFAULT SYSDATETIME(),
    disqualified_reason NVARCHAR(1000) NULL,             -- loại bài sau công bố (BR-32)
    disqualified_at    DATETIME2(0)  NULL,
    created_at         DATETIME2(0)  NOT NULL CONSTRAINT DF_submission_created DEFAULT SYSDATETIME(),
    updated_at         DATETIME2(0)  NULL,
    CONSTRAINT UX_submission_competition_student UNIQUE (competition_id, student_id)
);
-- Index phục vụ báo cáo "bài nộp trong khoảng thời gian cho 1 cuộc thi"
CREATE INDEX IX_submission_competition_submitted ON submission (competition_id, submitted_at);
```

**Thứ tự tạo bảng (11 bảng gốc):** `account` → `staff_profile` → `student_profile` → `customer` → `competition` → `competition_award` → `submission` → `evaluation` → `award_issued` → `exhibition` → `exhibition_entry`; các bảng thêm sau do migration tạo.

**Quản lý schema:** chỉ thay đổi CSDL bằng migration (`dotnet ef migrations add <Ten>` → `dotnet ef database update`). Không sửa tay bảng trong SSMS; migration đã merge vào `develop` thì không sửa, muốn đổi thì tạo migration mới.

### 6.4. Truy vấn báo cáo mẫu (M10)
```sql
-- Báo cáo: bài nộp của 1 cuộc thi trong khoảng thời gian, lọc theo xếp loại (VD: BEST)
SELECT s.id, sp.student_code, a.full_name, s.title, s.submitted_at,
       e.rating, e.total_score
FROM submission s
JOIN student_profile sp ON sp.id = s.student_id          -- lấy mã học viên
JOIN account a          ON a.id  = sp.account_id          -- lấy họ tên
LEFT JOIN evaluation e  ON e.submission_id = s.id         -- bài chưa chấm vẫn hiện
WHERE s.competition_id = @competitionId
  AND s.submitted_at BETWEEN @fromDate AND @toDate
  AND (@rating IS NULL OR e.rating = @rating)
ORDER BY s.submitted_at;
```
Các báo cáo khác: số bài nộp theo cuộc thi; phân bố xếp loại; danh sách đạt giải theo cuộc thi; doanh thu triển lãm (tổng `sold_price`, đã trả/chưa trả học viên).

---

## 7. Bảo mật

### 7.1. Tổng quan
| Hạng mục | Thiết kế |
|---|---|
| Xác thực | **Cookie Authentication**: `GET/POST /login`, `POST /logout`. `AuthService` đọc bảng `account` theo `username`, so mật khẩu bằng `BCrypt.Verify`; tài khoản `active = 0` không đăng nhập được (BR-05) |
| Claims trong cookie và JWT | `NameIdentifier` (account id), `Name` (username), `GivenName` (họ tên), `Role` (ADMIN/STAFF/TEACHER/STUDENT), id hồ sơ, `security_stamp` (mỗi request so với CSDL – `SessionValidator`) |
| Mật khẩu (BR-02) | **BCrypt** (`BCrypt.Net.BCrypt.HashPassword`, work factor 11). Không bao giờ lưu/ghi log mật khẩu thô |
| Chính sách mật khẩu | 8–72 ký tự, có chữ và số (BR-02; `[StrongPassword]` trên mọi form đặt mật khẩu) |
| Sau đăng nhập | Chuyển trang theo vai trò: ADMIN→`/admin`, STAFF→`/staff`, TEACHER→`/teacher`, STUDENT→`/student/competitions`; cập nhật `last_login_at`; ghi nhật ký đăng nhập (cả đăng nhập sai, cả từ app) |
| Phân quyền | `[Authorize(Roles = "STAFF")]` đặt ở **base controller của từng Area** (ví dụ `StaffBaseController`); trang công khai dùng `[AllowAnonymous]` |
| Phân quyền theo dữ liệu (ownership) | Học viên chỉ xem/sửa **bài của chính mình**: Service so sánh chủ bài với hồ sơ của người đăng nhập, sai → trả **404** như bài không tồn tại (BR-20, không lộ là bài có tồn tại). Giáo viên ngoài ban giám khảo cũng nhận 404. Không tin Id trên URL |
| Mặc định từ chối | `FallbackPolicy` = phải đăng nhập: trang không có `[AllowAnonymous]` đều yêu cầu đăng nhập |
| CORS | Chỉ cho `/api/...`: mở mọi nguồn (API dùng JWT trong header, không dùng cookie) |
| Anti-forgery (CSRF) | Bật toàn cục: `options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute())`; form dùng Tag Helper `asp-action` tự chèn token |
| Cookie | `HttpOnly`, `SameSite=Lax`, hết hạn sau **30 phút** không hoạt động (`SlidingExpiration = true`) |
| Ghi nhớ đăng nhập | Tùy chọn (checkbox, cookie 7 ngày) |
| XSS | Razor tự mã hóa HTML khi dùng `@Model.X`; **cấm** `@Html.Raw` với dữ liệu người dùng. Riêng rich text (thơ, mô tả, nhận xét – BR-50) hiện bằng `RichText.Show` / `RichText.ToHtml`, luôn lọc lại bằng HtmlSanitizer khi hiển thị; API trả rich text qua `RichText.ToHtml` |
| SQL Injection | Chỉ dùng LINQ / `ExecuteSqlInterpolated` (tham số hóa) – cấm nối chuỗi SQL |
| Upload | Mục 4.3 (JPG/PNG/WebP, 10 MB/ảnh, 1–5 ảnh/bài, Guid, chống path traversal) |
| Trang lỗi | `app.UseExceptionHandler("/error/500")` + `app.UseStatusCodePagesWithReExecute("/error/{0}")` – không lộ chi tiết lỗi |

### 7.2. Ma trận phân quyền URL
| Mẫu URL | GUEST | STUDENT | STAFF | TEACHER | ADMIN |
|---|:-:|:-:|:-:|:-:|:-:|
| `/`, `/about`, `/contact`, `/faq`, `/competitions/**`, `/gallery/**`, `/exhibitions/**` (trang công khai) | ✔ | ✔ | ✔ | ✔ | ✔ |
| `/login`, `/forgot-password`, `/reset-password`, `/css/**`, `/js/**`, `/img/**`, `/lib/**`, `/error/**` | ✔ | ✔ | ✔ | ✔ | ✔ |
| `/files/**` (ảnh – kiểm tra quyền chi tiết trong `SubmissionImagePolicy`) | ✔* | ✔* | ✔ | ✔* | ✔ |
| `/profile/**` (hồ sơ cá nhân, đổi mật khẩu), `/notifications/**` | | ✔ | ✔ | ✔ | ✔ |
| `/student/**` | | ✔ | | | |
| `/staff/**` | | | ✔ | | |
| `/teacher/**` (chỉ cuộc thi mình là giám khảo – kiểm tra ở Service) | | | | ✔ | |
| `/reports`, `/reports/rpt-07` | | | ✔ | | ✔ |
| `/reports/rpt-01` … `rpt-06`, `/charts/**` | | | ✔ | | |
| `/api/**` (app mobile, JWT – vai trò từng API ở mục 8) | công khai một phần | ✔ | ✔ | ✔ | chỉ xem ảnh, kết quả |
| `/admin/**` | | | | | ✔ |

(*) chỉ ảnh công khai / ảnh của mình; TEACHER: ảnh cuộc thi mình chấm, sau hạn nộp. Mỗi phân hệ là một vai trò riêng (Admin quản lý tài khoản, không chấm bài; Staff vận hành, không chấm; Teacher chấm).

```csharp
// ===== Program.cs (trích) – cấu hình xác thực & phân quyền =====

// Đăng nhập bằng cookie; chuyển về /login nếu chưa đăng nhập, /error/403 nếu sai quyền
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.LogoutPath = "/logout";
        options.AccessDeniedPath = "/error/403";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(30);   // hết hạn sau 30 phút không hoạt động
        options.SlidingExpiration = true;
        options.Cookie.HttpOnly = true;
    });

// Bật kiểm tra anti-forgery token cho mọi form POST
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

// ...
app.UseAuthentication();   // đọc cookie → User
app.UseAuthorization();    // kiểm tra [Authorize(Roles = ...)]

// Route cho Areas (Admin, Staff, Teacher, Student) đặt trước route mặc định
app.MapControllerRoute("areas", "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}");
```

```csharp
/// <summary>
/// Controller gốc của phân hệ Staff: mọi controller trong Area Staff kế thừa lớp này
/// nên chỉ người dùng có vai trò STAFF mới truy cập được.
/// </summary>
[Area("Staff")]
[Authorize(Roles = "STAFF")]
public abstract class StaffBaseController : Controller
{
}
```

### 7.3. Tài khoản seed mặc định (CHỈ môi trường Development/demo)
| Username | Role | Ghi chú |
|---|---|---|
| `admin01` | ADMIN | |
| `staff01`, `staff02` | STAFF | Vận hành (manager01 cũ đã bỏ, 11/2026) |
| `teacher01` … `teacher03` | TEACHER | Giám khảo các cuộc thi mẫu |
| `student01` … `student10` | STUDENT | `student10` bị khóa để test |

- Mật khẩu demo ghi trong `README.md` và tài liệu cài đặt (xem docs/plan/04 mục 4.5).
- `DbSeeder` băm mật khẩu bằng BCrypt ngay khi tạo dữ liệu – **không** phải tự gõ hash.

---

## 8. Bảng URL / route theo module

Quy ước: danh sách `GET /xxx?keyword=&page=&size=`; form tạo `GET` + `POST /xxx/new`; form sửa `GET` + `POST /xxx/{id}/edit`; xóa `POST /xxx/{id}/delete` (form có CSRF, không dùng GET để xóa). Sau POST thành công → **redirect** (PRG pattern) + thông báo qua `TempData`.

> Hiện thực trong ASP.NET Core: mỗi vai trò là một **Area** (`Areas/Admin`, `Areas/Staff`, `Areas/Teacher`, `Areas/Student`); URL đặt bằng **attribute routing** (`[Route("staff/competitions")]`, `[HttpGet("{id}/edit")]`…) để giữ đúng bảng dưới. Form POST luôn có anti-forgery token (`asp-action` tự chèn).

### M01 – Auth
| Method | URL | Role | Mô tả |
|---|---|---|---|
| GET | `/login` | Guest | Form đăng nhập |
| POST | `/login` | Guest | `AccountController` kiểm tra mật khẩu, tạo cookie đăng nhập |
| POST | `/logout` | Đã đăng nhập | Đăng xuất |
| GET/POST | `/profile` | Đã đăng nhập | Xem/sửa thông tin cá nhân (không đổi role) |
| GET/POST | `/profile/change-password` | Đã đăng nhập | Đổi mật khẩu |
| GET/POST | `/forgot-password`, `/reset-password` | Guest | Quên / đặt lại mật khẩu qua e-mail (M16) |
| GET | `/notifications`; POST `/notifications/{id}/read`, `/notifications/read-all` | Đã đăng nhập | Thông báo (M12) |
| GET | `/error/403`, `/error/404`, `/error/413` (file quá lớn), `/error/500` | Tất cả | Trang lỗi |

### M02 – Public home
| Method | URL | Role | Mô tả |
|---|---|---|---|
| GET | `/` | Tất cả | Trang chủ: cuộc thi sắp diễn ra, đang diễn ra (kèm **tổng số bài đã nộp**), học viên đạt giải cuộc thi trước, triển lãm sắp tới |
| GET | `/competitions`, `/competitions/search` | Tất cả | Danh sách và tìm kiếm cuộc thi (lọc theo trạng thái) |
| GET | `/competitions/{id}` | Tất cả | Chi tiết, thể lệ, giải thưởng |
| GET | `/gallery/competitions`, `/gallery/competitions/{id}`, `/gallery/competitions/{id}/artworks` | Tất cả | Trang cuộc thi chính (tab Đang mở / Đã qua / Tất cả), chi tiết + người đạt giải, tranh công khai của cuộc thi |
| GET | `/gallery`, `/gallery/all`, `/gallery/new`, `/gallery/{subject\|style\|medium}/{category}`, `/gallery/artworks/{id}` | Tất cả | `/gallery`: tranh đạt giải; các trang còn lại: tranh BEST hoặc đạt giải của cuộc thi GRADED |
| GET | `/exhibitions`, `/exhibitions/{id}` | Tất cả | Danh sách triển lãm (tab + tìm kiếm), chi tiết + tranh công khai; triển lãm đã hủy trả 404 |
| GET | `/about`, `/contact`, `/faq`, `/privacy` | Tất cả | Trang tĩnh (triển lãm sắp tới nằm trên trang chủ) |
| GET | `/files/submissions/{id}` , `/files/submissions/{id}/thumb` | Theo quyền | Stream ảnh đại diện (File I/O); `?download=true` để tải về |
| GET | `/files/submission-images/{imageId}`, `/files/submission-images/{imageId}/thumb` | Theo quyền | Từng ảnh của bài |
| GET | `/files/competitions/{id}/cover` | Tất cả | Ảnh bìa cuộc thi |
| GET | `/files/content/{name}` | Tất cả | Ảnh trong mô tả cuộc thi / triển lãm (BR-50) |
| POST | `/staff/content-images` | STAFF | Tải ảnh từ trình soạn thảo, trả địa chỉ ảnh (BR-50) |

### M03 – Admin quản lý nhân sự (Staff/Teacher/Admin)
| Method | URL | Role | Mô tả |
|---|---|---|---|
| GET | `/admin` | ADMIN | Dashboard (số NV, HV, cuộc thi) |
| GET | `/admin/staff` | ADMIN | Danh sách + tìm kiếm (tên, mã, môn, role) |
| GET/POST | `/admin/staff/new` | ADMIN | Thêm nhân sự (account + staff_profile trong 1 transaction) |
| GET | `/admin/staff/{id}` | ADMIN | Chi tiết |
| GET/POST | `/admin/staff/{id}/edit` | ADMIN | Sửa |
| POST | `/admin/staff/{id}/lock`, `/unlock` | ADMIN | Khóa/mở tài khoản (`active`) – không khóa ADMIN cuối cùng (BR-03) |
| POST | `/admin/staff/{id}/reset-password` | ADMIN | Đặt lại mật khẩu |
| POST | `/admin/staff/{id}/delete` | ADMIN | Xóa cứng chỉ khi chưa phát sinh dữ liệu, ngược lại chuyển `active = 0` (BR-04) |

### M04 – Admin quản lý học viên
| Method | URL | Role | Mô tả |
|---|---|---|---|
| GET | `/admin/students` | ADMIN | Danh sách + tìm kiếm (tên, mã, lớp, khóa, trạng thái) |
| GET/POST | `/admin/students/new` | ADMIN | Thêm học viên (account + student_profile) |
| GET | `/admin/students/{id}` | ADMIN | Chi tiết |
| GET/POST | `/admin/students/{id}/edit` | ADMIN | Sửa |
| POST | `/admin/students/{id}/lock`, `/unlock`, `/reset-password`, `/delete` | ADMIN | Khóa / mở / reset / xóa (BR-04) |
| GET/POST | `/admin/students/import`, POST `/admin/students/import/confirm`, GET `/admin/students/import/template.csv` | ADMIN | Nhập học viên từ CSV (xem trước rồi xác nhận) |

### M05 – Cuộc thi & giải thưởng (Staff)
| Method | URL | Role | Mô tả |
|---|---|---|---|
| GET | `/staff` | STAFF | Dashboard Staff (bài chờ chấm, cuộc thi sắp hết hạn) |
| GET | `/staff/students`, `/staff/students/{id}`, `/staff/students/{id}/history` | STAFF | Xem thông tin và hồ sơ học tập của học viên (chỉ đọc) |
| GET | `/staff/competitions` | STAFF | Danh sách + tìm kiếm |
| GET/POST | `/staff/competitions/new` | STAFF | Tạo cuộc thi (+ ảnh bìa); không chọn trạng thái – tính từ ngày (BR-07) |
| GET | `/staff/competitions/{id}` | STAFF | Chi tiết + danh sách giải + số bài |
| GET/POST | `/staff/competitions/{id}/edit` | STAFF | Sửa (đã có bài: không sửa tên, chỉ gia hạn `end_date`; GRADED: chỉ xem – BR-10) |
| POST | `/staff/competitions/{id}/delete` | STAFF | Xóa – chỉ khi chưa có bài (BR-11) |
| POST | `/staff/competitions/{id}/publish` | STAFF | **Công bố kết quả** CLOSED → GRADED, chỉ khi có ban giám khảo và 100% bài đã được cả ban chấm (BR-08) |
| GET/POST | `/staff/competitions/{id}/awards/new` | STAFF | Thêm giải dự kiến |
| GET/POST | `/staff/competitions/{id}/awards/{awardId}/edit`, POST `/delete` | STAFF | Sửa / xóa giải |

### M06 – Bài dự thi (Student)
| Method | URL | Role | Mô tả |
|---|---|---|---|
| GET | `/student` | STUDENT | Dashboard học viên |
| GET | `/student/competitions` , `/student/competitions/{id}` | STUDENT | Cuộc thi sắp/đang diễn ra + giải, thể lệ |
| GET | `/student/submissions` | STUDENT | Bài của tôi (tìm theo tên, cuộc thi) |
| GET/POST | `/student/submissions/new?competitionId=` | STUDENT | Nộp bài: 1–5 ảnh JPG/PNG/WebP + thơ/trích dẫn + mô tả (BR-13, BR-15..19) |
| GET | `/student/submissions/{id}` | STUDENT | Chi tiết bài + kết quả chấm (nếu có) |
| GET/POST | `/student/submissions/{id}/edit` | STUDENT | Đổi ảnh/nội dung – chỉ khi ONGOING (BR-13) |
| POST | `/student/submissions/{id}/delete` | STUDENT | Xóa bài + file – chỉ khi ONGOING (BR-13, BR-18) |
| GET | `/student/results` | STUDENT | Xếp loại & nhận xét mọi bài đã tham gia (chỉ cuộc thi GRADED – BR-24) |
| GET | `/student/awards` | STUDENT | Giải đã trao theo cuộc thi |
| GET | `/student/best` | STUDENT | Tất cả bài BEST (mọi HV, cuộc thi GRADED) + nhận xét của giám khảo, không tên, không điểm (BR-24) |
| GET | `/student/exhibitions`, `/student/exhibitions/{id}` | STUDENT | Triển lãm + tranh của tôi ở triển lãm đó |
| GET | `/student/exhibition-entries`, `/{id}` | STUDENT | Tất cả tranh đã gửi triển lãm kèm trạng thái |
| GET/POST | `/student/exhibition-entries/new?exhibitionId=` | STUDENT | Gửi tranh (cuộc thi GRADED, không bị loại) + `asking_price` → entry `PENDING` (BR-40..43) |
| GET | `/student/invitations/{id}`, POST `/accept`, `/decline` | STUDENT (own) | Xem và trả lời lời mời triển lãm (BR-51) |
| GET/POST | `/student/exhibition-entries/{id}/edit`, POST `/delete` | STUDENT | Sửa giá / rút đề xuất – chỉ khi `PENDING` (BR-46) |

### M07 – Chấm bài (Teacher – ban giám khảo; Staff chỉ xem) (cập nhật 11/2026)
| Method | URL | Role | Mô tả |
|---|---|---|---|
| GET | `/staff/submissions`, `/staff/submissions/{id}` | STAFF | Tất cả bài (lọc cuộc thi / trạng thái / chấm / xếp loại / ngày nộp); chi tiết kèm bảng điểm, lịch sử bài |
| GET | `/teacher` | TEACHER | Dashboard giám khảo |
| GET | `/teacher/submissions`, `/teacher/submissions/{id}` | TEACHER | Bài của cuộc thi mình là giám khảo, sau hạn nộp (404 nếu không) |
| GET/POST | `/teacher/evaluations/{id}` | TEACHER | Chấm theo tiêu chí (điểm + nhận xét) hoặc loại bài – chỉ khi CLOSED (BR-21..23) |
| POST | `/teacher/evaluations/{id}/delete` | TEACHER | Xóa phần chấm của mình – khi CLOSED |

### M08 – Trao giải (tự động khi công bố; Staff sửa/thu hồi) (cập nhật 11/2026)
| Method | URL | Role | Mô tả |
|---|---|---|---|
| GET | `/staff/awards` | STAFF | Danh sách giải đã trao, lọc theo cuộc thi |
| GET/POST | `/staff/awards/{id}/edit` | STAFF | Sửa ngày trao, ghi chú (người nhận do điểm quyết định) |
| POST | `/staff/awards/{id}/delete` | STAFF | Thu hồi – bắt buộc lý do, suất để trống (BR-33) |
| GET | `/staff/competitions/{id}` | STAFF | Ban giám khảo, tiêu chí, xếp hạng dự kiến / đã công bố |
| POST | `/staff/competitions/{id}/publish` | STAFF | Công bố → tính lại kết quả, **tự trao giải**, `GRADED` (BR-08, BR-30, BR-31) |

### M09 – Triển lãm & bán tranh (Staff)
| Method | URL | Role | Mô tả |
|---|---|---|---|
| GET | `/staff/exhibitions` | STAFF | CRUD + tìm kiếm triển lãm |
| GET/POST | `/staff/exhibitions/new`, `/{id}`, `/{id}/edit`, `/{id}/delete` | STAFF | Thêm/sửa/xóa triển lãm |
| POST | `/staff/exhibitions/{id}/cancel` | STAFF | Hủy triển lãm chưa bắt đầu (lý do bắt buộc) → CANCELLED, entry PENDING/ACCEPTED → WITHDRAWN (BR-42) |
| GET | `/staff/exhibition-entries?exhibitionId=`, `/{id}` | STAFF | Tranh của triển lãm + giá + trạng thái |
| GET | `/staff/submissions/by-rating` | STAFF | Tìm bài theo xếp loại bất kỳ (mặc định BEST) của cuộc thi CLOSED hoặc GRADED; bài của cuộc thi GRADED không bị loại thì gửi triển lãm được (BR-40) |
| GET/POST | `/staff/exhibitions/{id}/pool` | STAFF | Kho tranh: lọc, phân trang, tích chọn → thêm vào triển lãm `ACCEPTED` (BR-55) |
| GET, POST | `/student/exhibition-offers`, `/student/exhibition-offers/{submissionId}` | STUDENT | Cấu hình tranh cho triển lãm: không cho / chỉ trưng bày / bán với giá (BR-55) |
| GET/POST | `/staff/exhibitions/{id}/invitations/new`, POST `/staff/invitations/{id}/withdraw` | STAFF | Mời học viên vào triển lãm, thu hồi lời mời (BR-51) |
| POST | `/staff/exhibition-entries/{id}/accept` | STAFF | Duyệt đề xuất PENDING → `ACCEPTED` |
| POST | `/staff/exhibition-entries/{id}/reject` | STAFF | Từ chối → `REJECTED` + `reject_reason` |
| POST | `/staff/exhibition-entries/{id}/sold` | STAFF | ACCEPTED → `SOLD`: khách hàng (chọn/tạo mới), `sold_price`, `sold_date` (BR-44) |
| POST | `/staff/exhibition-entries/{id}/paid` | STAFF | Ghi nhận trả tiền: `paid_amount`, `paid_date` (BR-45) |
| POST | `/staff/exhibition-entries/{id}/unsold` , `/delete` | STAFF | Đánh dấu `UNSOLD` (`StatusSyncBackgroundService` cũng tự làm khi triển lãm FINISHED) / xóa entry chưa bán, trước khi triển lãm bắt đầu (lý do bắt buộc, báo học viên) |
| GET/POST | `/admin/sales`, `/admin/sales/{entryId}/void` | ADMIN | Hủy giao dịch bán chưa trả học viên (lý do bắt buộc) → ACCEPTED / UNSOLD (BR-43) |
| GET/POST | `/staff/customers`, `/staff/customers/new`, `/{id}/edit`… | STAFF | Quản lý khách hàng |
| GET | `/teacher/exhibitions`, `/teacher/exhibitions/{id}` | TEACHER | Xem triển lãm (dùng chung view, không có nút sửa) |

### M10 – Báo cáo
| Method | URL | Role | Mô tả |
|---|---|---|---|
| GET | `/reports` | STAFF, ADMIN | Danh sách báo cáo (SCR-33) |
| GET | `/reports/rpt-01` … `/reports/rpt-06` | STAFF | Chạy báo cáo theo BA mục 7, tham số lọc trên query string |
| GET | `/reports/rpt-07` | STAFF, ADMIN | Thống kê tài khoản |
| GET | `/reports/rpt-01/export` … `/reports/rpt-07/export` | như trên | Xuất Excel / PDF (`?format=`) |
| GET | `/charts/submissions-by-competition`, `/charts/ratings`, `/charts/sales-by-exhibition` | STAFF | Dữ liệu JSON cho biểu đồ dashboard (M15) |

### M11 – Tổng quan (trước đây Manager; từ 11/2026 trong Area Staff) + M17, M21
| Method | URL | Role | Mô tả |
|---|---|---|---|
| GET | `/staff?period=month\|year\|all` | STAFF | Dashboard: việc chờ, số liệu, so sánh kỳ trước, biểu đồ Chart.js |
| GET | `/staff/team`, `/staff/team/{id}` | STAFF | Xem nhân viên, giáo viên |
| GET | `/staff/competitions/{id}/history`, `/staff/exhibitions/{id}/history` | STAFF | Lịch sử đầy đủ của cuộc thi / triển lãm (lọc loại việc, người) |
| GET | `/admin/audit-log?Category=&CompetitionId=&ExhibitionId=` | ADMIN | Nhật ký toàn hệ thống |
| GET | `/admin/staff/{id}?tab=logins\|activity\|changes`, `/admin/students/{id}?tab=…` | ADMIN | Lịch sử tài khoản |
| GET/POST | `/admin/results`, `/admin/results/{id}`, POST `/admin/results/{id}/reopen`, POST `/admin/results/entries/{submissionId}/disqualify` | ADMIN | Kết quả đã công bố: mở lại kết quả, loại bài (bắt buộc lý do – BR-32) |
| GET | `/admin/submissions/{id}` | ADMIN | Xem bài dự thi, chỉ đọc, có ghi nhật ký (BR-20, BR-48) |
| POST | `/staff/submissions/{id}/disqualify` | STAFF | Loại bài sau công bố (bắt buộc lý do – BR-32) |
| GET/POST | `/admin/grading`, `/admin/grading/criteria/**`, `/admin/grading/thresholds` | ADMIN | Thư viện tiêu chí, ngưỡng xếp loại |

### M12+ – Tùy chọn
| Tính năng | URL gợi ý |
|---|---|
| Thông báo: chuông, email (MailKit) và push (Firebase) | Chuông: `/notifications`, `/{id}/read`, `/read-all`; app: `/api/devices`. E-mail và push không có URL. Dòng `notification` lưu trong request; e-mail và push đưa vào hàng đợi trong bộ nhớ (`NotificationDeliveryQueue`, `Channel<T>`) và job nền `NotificationDeliveryBackgroundService` gửi lần lượt, mỗi lô dùng chung một kết nối SMTP (tối đa 50 thư mỗi kết nối). Thư còn trong hàng đợi khi tắt ứng dụng thì bỏ (thông báo trong ứng dụng vẫn còn). |
| Xuất PDF/Excel, biểu đồ | Xem M10 |
| Thư viện tranh công khai, quên mật khẩu, nhập CSV | Xem M02, M01, M04 |

### API cho app mobile (`/api/...`, JWT; với thao tác cần `rowVersion` (BR-52), thiếu hoặc sai → 409)
| Method | URL | Vai trò | Mô tả |
|---|---|---|---|
| POST / GET | `/api/auth/login` / `/api/auth/me` | Guest / đã đăng nhập | Đăng nhập lấy JWT (7 ngày); thông tin tài khoản |
| POST | `/api/auth/forgot-password` | Guest | Xin link đặt lại mật khẩu từ app, luôn trả cùng một câu (M16) |
| GET | `/api/home`, `/api/competitions`, `/api/competitions/{id}`, `/api/competitions/{id}/awards` | Tất cả | Trang chủ, cuộc thi, người đạt giải (đã công bố) |
| GET | `/api/gallery`, `/api/gallery/categories`, `/api/gallery/artworks/{id}` | Tất cả | Kho tranh công khai |
| GET / POST | `/api/notifications`, `/api/notifications/unread-count` / `/api/notifications/{id}/read`, `/api/notifications/read-all` | Đã đăng nhập | Thông báo của mình; đánh dấu đọc trả thêm `unavailableReason` khi trang đích không còn (BR-53) |
| POST/DELETE | `/api/devices` | Đã đăng nhập | Đăng ký / hủy token push của máy (BR-54) |
| GET | `/api/submissions/{id}/image`, `/api/submission-images/{id}` | Theo quyền (BR-20) | Ảnh bài dự thi (ảnh đại diện, từng ảnh) |
| GET/POST | `/api/my/submissions`, `/api/competitions/{id}/my-submission`, `/api/competitions/{id}/submissions` | STUDENT | Bài của tôi; nộp bài |
| GET/PUT/DELETE | `/api/submissions/{id}` | STUDENT (own) | Chi tiết (kèm bảng điểm sau công bố), sửa, xóa |
| GET | `/api/student/dashboard`, `/api/student/exhibitions`, `/api/student/exhibitions/{id}`, `/api/student/eligible-submissions` | STUDENT | Tổng quan; triển lãm; tranh đủ điều kiện gửi |
| GET/POST | `/api/student/invitations`, `/{id}`, POST `/{id}/accept`, `/{id}/decline`; `/api/staff/exhibitions/{id}/invitations`, `/invitation-candidates`, POST `/api/staff/invitations/{id}/withdraw` | STUDENT (own) / STAFF | Lời mời triển lãm (BR-51) |
| GET/POST/PUT/DELETE | `/api/student/exhibition-entries`, `/api/student/exhibition-entries/{id}` | STUDENT (own) | Đề xuất, sửa giá, rút |
| GET | `/api/staff/competitions`, `/api/staff/competitions/{id}/submissions`, `/api/staff/submissions/{id}` | TEACHER (cuộc thi mình chấm, sau hạn), STAFF (kết quả đã công bố) | Danh sách và chi tiết bài để chấm |
| PUT/DELETE | `/api/staff/submissions/{id}/evaluation` | TEACHER | Lưu / xóa phần chấm của mình |
| GET | `/api/staff/dashboard`, `/api/staff/customers`, `/api/staff/eligible-submissions` | STAFF | Việc chờ; khách mua; tranh đủ điều kiện gửi |
| GET/POST | `/api/staff/awarding/competitions`, `/api/staff/awarding/competitions/{id}`, `/api/staff/awarding/competitions/{id}/candidates`, POST `/api/staff/awarding/competitions/{id}/publish` | STAFF | Xếp hạng dự kiến; công bố (`resultRemarks`: nhận xét chung; không gửi thì giữ nhận xét lần trước, chuỗi rỗng thì xóa) |
| PUT/DELETE/POST | `/api/staff/awarding/awards/{id}`, POST `/api/staff/awarding/awards/{id}/revoke` | STAFF | Sửa ghi chú, xóa giải, thu hồi (có lý do) |
| GET/POST/PUT/DELETE | `/api/staff/exhibitions`, `/api/staff/exhibitions/{id}`, POST `/api/staff/exhibitions/{id}/cancel`, `/api/staff/exhibitions/{id}/finish`; GET/POST `/api/staff/exhibitions/{id}/pool` | STAFF | Triển lãm; thêm tranh từ kho (BR-55) |
| GET/PUT | `/api/student/exhibition-offers`, `/api/student/exhibition-offers/{submissionId}` | STUDENT | Cấu hình tranh cho triển lãm (BR-55) |
| GET/POST/PUT | `/api/staff/exhibition-entries`, `/api/staff/exhibition-entries/{id}`, POST `/api/staff/exhibition-entries/{id}/review`, `/api/staff/exhibition-entries/{id}/sell`, `/api/staff/exhibition-entries/{id}/pay` | STAFF | Duyệt, bán, trả tiền (mọi lệnh ghi kèm `rowVersion`, thiếu hoặc cũ → 409) |

> Giữ để app cũ không lỗi: `GET /api/competitions/{id}/result-adjustment` (luôn trống). Các API chỉ còn để trả lỗi rõ ràng: trao tay (`POST /api/staff/awarding/competitions/{id}/awards` → từ chối, giải do hệ thống trao), phát thưởng (`PUT /api/staff/awarding/awards/{id}/delivery`) , sửa giao dịch bán (`PUT /api/staff/exhibition-entries/{id}/sale`) và sửa điểm sau công bố (`PUT /api/staff/awarding/submissions/{id}/adjust-evaluation`) → 409.

---

## 9. Quy ước code, cấu hình, xử lý lỗi, logging, validation

### 9.1. Quy ước đặt tên (theo chuẩn C#)
| Đối tượng | Quy ước | Ví dụ |
|---|---|---|
| Namespace | PascalCase theo thư mục | `InstituteOfFineArts.Web.Services.Implementations` |
| Class, method, property | PascalCase | `SubmissionService`, `CreateAsync`, `EndDate` |
| Interface | Tiền tố `I` | `ISubmissionService` |
| Method bất đồng bộ | Hậu tố `Async` | `GetByIdAsync` |
| Biến cục bộ, tham số | camelCase | `competitionId` |
| Field private | `_camelCase` | `_dbContext` |
| Hằng số | PascalCase | `MaxImageSizeBytes` |
| View | trùng tên action | `Views/Submissions/Create.cshtml` |
| Bảng/cột SQL | `snake_case` (tự sinh bởi `UseSnakeCaseNamingConvention`) | `submission.submitted_at` |

### 9.2. Quy ước comment – BẮT BUỘC (đặc tả: “Mọi code block phải có comment”)
- Mọi **class** và **method public** có XML doc comment `/// <summary>…</summary>` (kèm `<param>`, `<returns>` nếu có).
- Mỗi **khối xử lý** trong method (kiểm tra điều kiện, gọi CSDL, ghi file, vòng lặp…) có 1 dòng `//` giải thích **vì sao**, không chỉ “làm gì”.
- Razor View: đầu file có `@* Mô tả trang, vai trò được xem *@`; các khối lớn (form, bảng) có comment.
- Code review từ chối Pull Request thiếu comment.

### 9.3. Cấu hình `appsettings.json`
```json
{
  // Chuỗi kết nối: mặc định dùng Windows Authentication trên máy local
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=IFA_DB;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  },
  // Cấu hình lưu ảnh bằng File I/O
  "Upload": {
    "RootPath": "uploads",
    "MaxFileSizeBytes": 10485760,      // 10 MB mỗi ảnh (BR-17); tối đa 40 megapixel (ImageValidator.MaxPixels)
    "ThumbnailWidth": 400,
    "PublicWatermark": false          // true = in tên học viện lên ảnh công khai (F-M13-02)
  },
  // Push Firebase: tùy chọn, để trống là tắt (BR-54)
  "Push": { "ServiceAccountPath": "", "StaleAfterDays": 60 },
  "Logging": { "LogLevel": { "Default": "Information", "Microsoft.AspNetCore": "Warning" } },
  "AllowedHosts": "*"
}
```
- **Khóa cấu hình khác** (User Secrets hoặc biến môi trường, không ghi vào file đưa lên Git):

  | Khóa | Ý nghĩa |
  |---|---|
  | `Email:Host` và `Email:Port`, `Email:UseStartTls`, `Email:UserName`, `Email:Password`, `Email:FromAddress`, `Email:FromName` | SMTP; không có `Email:Host` thì thư ghi ra file `.eml` (`Email:PickupDirectory`) |
  | `Email:AppBaseUrl` | Địa chỉ công khai của trang, dùng trong link đặt lại mật khẩu. **Ngoài môi trường Development bắt buộc có**, thiếu thì ứng dụng không khởi động |
  | `Notifications:BaseUrl` | Địa chỉ dùng cho link trong e-mail thông báo; để trống thì dùng `Email:AppBaseUrl` |
  | `Jwt:SigningKey` (base64, ≥ 32 byte), `Jwt:LifetimeDays` (7) | Ký JWT của app; không cấu hình thì tự tạo khóa lưu ở `App_Data/` |
  | `Push:ServiceAccountPath` | File key Firebase (BR-54) |

- **Chạy bản publish (Production):** migration và dữ liệu mẫu **không** tự chạy (chỉ Development); tạo CSDL bằng `.bak`, hoặc `01_schema.sql` **rồi** `02_seed_data.sql` (không có dữ liệu mẫu thì không có tài khoản nào để đăng nhập, vì hệ thống không cho tự đăng ký).
- **SQL Server Express:** đổi `Server=localhost\\SQLEXPRESS`.
- **Dùng tài khoản SQL (không dùng Windows Authentication):** không ghi mật khẩu vào file; dùng **User Secrets**:
  ```powershell
  dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=IFA_DB;User Id=ifa_app;Password=<mật khẩu>;TrustServerCertificate=True" --project src/InstituteOfFineArts.Web
  ```
- Múi giờ: lưu thời gian theo giờ của học viện (Asia/Ho_Chi_Minh – `DateTimeHelper.Now`) để các mốc đúng giờ.
- Ngôn ngữ & định dạng: giao diện **tiếng Anh**; văn hóa cố định `en-US` (`UseRequestLocalization` trong `Program.cs`) để số thập phân, ngày, tiền (USD) không phụ thuộc ngôn ngữ Windows của máy chạy. Giao diện tiếng Việt (M19) đã bỏ.

### 9.4. Xử lý lỗi toàn cục
| Loại lỗi | Cách xử lý |
|---|---|
| `BusinessException` (vi phạm luật nghiệp vụ, ví dụ "The submission deadline has passed") | Controller bắt, thêm vào `ModelState` hoặc `TempData["Error"]`, hiển thị lại form |
| `NotFoundException` | Trả `NotFound()` → trang 404 |
| `ConcurrencyException` (bản đang xem đã cũ – BR-52) | Web: như `BusinessException`, yêu cầu tải lại; API: 409 |
| Không đủ quyền | Sai vai trò: `[Authorize]` → trang 403; không phải dữ liệu của mình: 404 |
| File quá lớn | Bắt lỗi giới hạn request → trang 413; từng ảnh > 10 MB → "Images must be 10 MB or smaller" |
| Lỗi không lường trước | `UseExceptionHandler("/error/500")` → trang 500 thân thiện; chi tiết ghi vào log |

### 9.5. Validation
- **Phía server:** DataAnnotations trên ViewModel (`[Required]`, `[StringLength]`, `[EmailAddress]`, `[Range]`) + attribute tự viết (`[RichTextLength]`, `[StrongPassword]`) + `IValidatableObject` cho luật nhiều ô (ngày bắt đầu / kết thúc); file ảnh kiểm tra bằng `ImageValidator` trong service; controller luôn kiểm tra `ModelState.IsValid`.
- **Phía client:** jQuery Validation Unobtrusive (có sẵn) hiện lỗi ngay khi nhập; **không thay** cho kiểm tra phía server.
- Thông báo lỗi **tiếng Anh**, ghi trực tiếp trong attribute (`ErrorMessage = "Please enter a title"`); văn bản đi qua `IStringLocalizer<SharedResource>` (khóa là câu tiếng Anh); giao diện tiếng Việt (M19) đã bỏ.
- Luật liên quan nhiều bảng (hạn nộp, 1 bài/cuộc thi, trao giải theo xếp hạng điểm…) kiểm tra trong **Service**.

### 9.6. Logging
- Dùng `ILogger<T>` inject vào Service/Controller; Serilog ghi ra `logs/ifa-<ngày>.log` (giữ 7 ngày).
- Ghi log: đăng nhập thất bại, lỗi lưu file, lỗi không lường trước, thao tác quan trọng (công bố kết quả, bán tranh).
- **Không** ghi mật khẩu, nội dung cookie, chuỗi kết nối.

---

## 10. Môi trường phát triển & setup – Git – backup

### 10.1. Phần mềm cần cài (tất cả miễn phí)
| Phần mềm | Ai cài | Ghi chú |
|---|---|---|
| **.NET SDK 10** | Cả nhóm | `dotnet --version` → 10.x |
| **Visual Studio Community** (workload *ASP.NET and web development*) **hoặc** VS Code + C# Dev Kit | Cả nhóm | Tester có thể chỉ cần VS Code |
| Công cụ EF Core | BE, FE | `dotnet tool install --global dotnet-ef` |
| **SQL Server 2022/2025 Developer** (hoặc Express) + **SSMS** – hoặc **Docker Desktop** chạy `docker-compose.yml` | Cả nhóm | Mặc định dùng Windows Authentication; dùng Docker thì không cần User Secrets: ở Development ứng dụng tự đọc `.env` (README) |
| Git for Windows + tài khoản GitHub | Cả nhóm | |
| Trình duyệt Chrome/Edge + **Selenium IDE** | Tester | |
| draw.io Desktop, WPS/Word | Docs | |
| SonarQube for IDE | Dev | Extension của Visual Studio / VS Code |

### 10.2. Setup từng bước (ngày 1)
**Lead Backend (1 lần):**
1. Tạo solution (đã làm sẵn trong repo – xem `README.md`): `dotnet new mvc`, `dotnet new xunit`, `dotnet new sln`.
2. Thêm các gói NuGet ở mục 2.1.
3. Tạo `AppDbContext`, các entity (ban đầu 11, nay 24 bảng), cấu hình EF; tạo migration đầu tiên: `dotnet ef migrations add InitialCreate`.
4. Tạo repo GitHub private, push nhánh `main` và `develop`, bật **branch protection** cho `main` (cấm push thẳng, bắt buộc 1 review); `develop` theo bảng nhánh bên dưới (từ 20/11/2026 trưởng nhóm commit thẳng).
5. Tạo GitHub Project (Kanban: *Backlog → To do → In progress → Review → Done*) và issue theo module M01–M11.

**Mỗi thành viên:**
1. Cài phần mềm ở mục 10.1.
2. `git clone <repo>` → `git checkout develop`.
3. Tạo CSDL và bảng (EF Core tự tạo database `IFA_DB` nếu chưa có):
   ```powershell
   dotnet ef database update --project src/InstituteOfFineArts.Web
   ```
4. Chạy ứng dụng: bấm **F5** trong Visual Studio, hoặc:
   ```powershell
   dotnet run --project src/InstituteOfFineArts.Web
   ```
   Ở môi trường Development, `DbSeeder` tự thêm dữ liệu mẫu và chép ảnh mẫu vào `uploads/` nếu CSDL còn trống.
5. Mở địa chỉ hiện trong cửa sổ console (`http://localhost:5000`), đăng nhập bằng tài khoản seed (mục 7.3).

### 10.3. Git branching
```mermaid
gitGraph
    commit id: "init"
    branch develop
    checkout develop
    commit id: "skeleton + InitialCreate"
    branch feature/M01-auth
    commit id: "login + role redirect"
    checkout develop
    merge feature/M01-auth
    branch feature/M06-submission-upload
    commit id: "upload images"
    commit id: "edit/delete"
    checkout develop
    merge feature/M06-submission-upload
    checkout main
    merge develop tag: "v0.2"
    checkout develop
    branch fix/M07-rating-validation
    commit id: "fix"
    checkout develop
    merge fix/M07-rating-validation
    checkout main
    merge develop tag: "v1.0-final"
```
| Nhánh | Mục đích | Quy tắc |
|---|---|---|
| `main` | Bản ổn định để demo/nộp | Chỉ merge từ `develop` cuối mỗi sprint, gắn tag `v0.x` |
| `develop` | Tích hợp hằng ngày (web và mobile) | Merge qua Pull Request, Lead review; từ 20/11/2026 trưởng nhóm commit thẳng lên đây |
| `feature/Mxx-mo-ta` | Mỗi task 1 nhánh | Tạo từ `develop`, sống ≤ 2–3 ngày |
| `fix/Mxx-mo-ta` | Sửa lỗi do tester báo | Gắn số issue |
| `docs/...` | Tài liệu (thành viên docs) | |

Quy tắc: `git pull origin develop` mỗi sáng trước khi code; **không** commit `bin/`, `obj/`, `uploads/`, mật khẩu, file `.bak`; **migration đã merge thì không sửa** – muốn đổi schema thì tạo migration mới; chỉ **1 người (BE) tạo migration** tại một thời điểm để tránh xung đột `AppDbContextModelSnapshot.cs`, tạo xong báo nhóm trên chat.

### 10.4. Phân vai kỹ thuật gợi ý
| Thành viên | Phạm vi kỹ thuật |
|---|---|
| BE1 (trưởng nhóm) | Kiến trúc, xác thực/phân quyền, Entity + EF Core migration (chỉ BE1 tạo migration), FileStorageService, Service có luật nghiệp vụ (cuộc thi, nộp bài, chấm, trao giải, bán tranh), review mọi Pull Request |
| BE2 (đang học) | Dữ liệu mẫu, CRUD Admin, StatusSyncBackgroundService, Service chỉ đọc (bài nộp, kết quả, trang chủ, báo cáo, tổng quan), triển lãm, khách mua |
| FE1 | `_Layout`, Bootstrap, site.css, View cho phần của BE1, JS xem trước ảnh / đếm ngược |
| FE2 | Khung Area, `_RailNav`, partial dùng chung, View cho phần của BE2, Chart.js |
| QA | Test case, Selenium IDE, báo lỗi bằng GitHub Issue, trang lỗi, trang giới thiệu, CSS in (`@media print` trong site.css) |

### 10.5. Backup hằng ngày (đặc tả yêu cầu)
| Thứ cần backup | Cách | Tần suất | Người phụ trách |
|---|---|---|---|
| Mã nguồn | `git push` lên GitHub (là backup ngoài máy) | Mỗi ngày làm việc | Từng thành viên |
| CSDL `IFA_DB` | `scripts/backup-db.cmd` (BACKUP DATABASE … `.bak`) | 1 lần/ngày, 22:00 (Task Scheduler) | Thành viên docs (máy demo) |
| Thư mục `uploads/` | Nén `.zip` cùng tên ngày | Cùng lúc với CSDL | |
| Tài liệu Word/ERD | Thư mục `docs/` trong Git + Google Drive | Mỗi ngày | Thành viên docs |
| Lưu giữ | Giữ 7 bản gần nhất trên máy + chép bản cuối tuần lên Google Drive/USB | | |

> SQL Server **Express không có SQL Server Agent** → dùng **Windows Task Scheduler** gọi `backup-db.cmd`.

---

## 11. Seed data & script backup/restore

### 11.1. Chiến lược seed
| Cách | Dùng khi | Quyết định |
|---|---|---|
| **`DbSeeder` (C#)** chạy lúc khởi động ở môi trường Development | Dữ liệu demo cố định, mọi máy giống nhau | **Chọn** – áp dụng migration (`Database.MigrateAsync()`); bảng `account` trống thì thêm tài khoản, chưa có cuộc thi thì thêm dữ liệu nghiệp vụ, có ảnh kho lưu trữ (`database/seed-images/nga`) thì thêm kho lưu trữ, cuối cùng thêm ban giám khảo và phần chấm; mật khẩu băm bằng BCrypt trong code |
| `HasData()` trong EF Core | Dữ liệu tĩnh ít thay đổi | Không dùng (khó với dữ liệu có ngày tương đối và mật khẩu băm) |
| Script `02_seed_data.sql` | Nộp bài / cài trên máy chấm | Xuất bằng `database/export.ps1` sau lần seed cuối |

- Ngày tháng trong seed tính **tương đối theo ngày chạy** (`DateTimeHelper.Today.AddDays(-5)`…) để cuộc thi “đang diễn ra / sắp diễn ra” luôn đúng khi demo.
- `DbSeeder` chép ảnh mẫu từ `database/seed-images/` vào `uploads/submissions/...` nếu chưa có; đường dẫn trong dữ liệu phải khớp tên file.
- Chi tiết số lượng và tài khoản: **docs/plan/04 mục 4** (16 tài khoản, 7 cuộc thi, 27 bài nộp…).

**Nội dung dữ liệu mẫu:** số lượng và tài khoản theo **docs/plan/04 mục 4** (16 tài khoản, 7 cuộc thi, 27 bài nộp, đánh giá đủ 6 xếp loại, giải đã trao, 3 triển lãm / 10 tranh, 1 lời mời triển lãm, 3 khách mua). Không ghi số liệu ở đây để tránh lệch giữa hai tài liệu.


**Reset dữ liệu dev:**
```powershell
# Xóa CSDL rồi tạo lại từ migration; lần chạy kế tiếp DbSeeder sẽ thêm lại dữ liệu mẫu
dotnet ef database drop --force --project src/InstituteOfFineArts.Web
dotnet ef database update --project src/InstituteOfFineArts.Web
```
Xóa thêm thư mục `uploads/` để seeder chép lại ảnh.

**Xuất script SQL để nộp (Day 26):**
```powershell
# Script tạo toàn bộ bảng từ các migration
dotnet ef migrations script --idempotent --output database/01_schema.sql --project src/InstituteOfFineArts.Web
```

### 11.2. Script backup – `scripts/backup-db.cmd`
Nội dung đầy đủ xem trực tiếp file `scripts/backup-db.cmd` trong repo (không chép lại ở đây để tránh lệch). Script: sao lưu `IFA_DB` bằng `sqlcmd` (Windows Authentication) vào `D:\ifa-backup\IFA_DB_<ngày>.bak`, nén thư mục `src/InstituteOfFineArts.Web/uploads` (đường dẫn tính từ vị trí script) thành `uploads_<ngày>.zip`, rồi chỉ giữ 7 ngày gần nhất. Khôi phục: `scripts/restore-db.cmd`.

> SQL Server **Express không hỗ trợ `COMPRESSION`** → bỏ tùy chọn này nếu dùng Express. Tài khoản Windows chạy script cần quyền ghi vào `D:\ifa-backup` (và dịch vụ SQL Server cần quyền ghi vào thư mục đó).

**Lên lịch (chạy 1 lần, PowerShell):**
```powershell
# Tạo tác vụ chạy backup-db.cmd lúc 22:00 mỗi ngày
schtasks /Create /TN "IFA Daily Backup" /TR "D:\ProjectSem3\institute-of-fine-arts\scripts\backup-db.cmd" /SC DAILY /ST 22:00
```

### 11.3. Script restore – `scripts/restore-db.cmd`
```bat
@echo off
REM ==========================================================
REM restore-db.cmd : Khôi phục IFA_DB từ file .bak
REM Cách dùng: restore-db.cmd D:\ifa-backup\IFA_DB_20261029_2200.bak
REM ==========================================================
setlocal
set SERVER=localhost
set DB=IFA_DB
set BAK=%~1

REM --- Bắt buộc truyền đường dẫn file .bak ---
if "%BAK%"=="" ( echo Thieu duong dan file .bak & exit /b 1 )

REM --- Đưa DB về SINGLE_USER để ngắt kết nối của ứng dụng, restore, rồi mở lại MULTI_USER ---
sqlcmd -S %SERVER% -E -b -Q "ALTER DATABASE [%DB%] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; RESTORE DATABASE [%DB%] FROM DISK = N'%BAK%' WITH REPLACE, CHECKSUM; ALTER DATABASE [%DB%] SET MULTI_USER;"
if errorlevel 1 ( echo [LOI] Restore that bai & exit /b 1 )

echo [OK] Da khoi phuc %DB%. Nho giai nen file uploads_*.zip tuong ung vao thu muc uploads.
endlocal
```
> Restore sang máy khác: dùng thêm `WITH MOVE 'IFA_DB' TO '...mdf', MOVE 'IFA_DB_log' TO '...ldf'` nếu đường dẫn data khác; sau đó tạo lại user `ifa_app` (`ALTER USER ifa_app WITH LOGIN = ifa_app`). **Bản backup và bản zip ảnh phải cùng mốc thời gian** để đường dẫn trong DB khớp file trên đĩa.

---

## Phụ lục – Bảng tra nhanh tên chuẩn (dùng chung cho các phần kế hoạch 01/03/04)
| Entity (C#) | Bảng (SQL) | Enum liên quan |
|---|---|---|
| `Account` | `account` | `Role`: ADMIN, STAFF, TEACHER, STUDENT · `Gender`: M, F, O · cờ `active` |
| `StaffProfile` | `staff_profile` | – |
| `StudentProfile` | `student_profile` | `EnrollmentStatus`: STUDYING, GRADUATED, SUSPENDED, DROPPED |
| `Competition` | `competition` | `CompetitionStatus`: UPCOMING, ONGOING, CLOSED (tính từ ngày), GRADED (Staff công bố hoặc hệ thống tự công bố theo mốc Results announcement) |
| `CompetitionAward` | `competition_award` | – |
| `Submission` | `submission` | `TextType`: POEM, QUOTATION, STORY, OTHER · trạng thái hiển thị suy ra: SUBMITTED, LOCKED, EVALUATED, AWARDED, DISQUALIFIED |
| `Evaluation` | `evaluation` | `Rating`: BEST, BETTER, GOOD, MODERATE, NORMAL, DISQUALIFIED |
| `AwardIssued` | `award_issued` | – |
| `Exhibition` | `exhibition` | `ExhibitionStatus`: UPCOMING, ONGOING, FINISHED, CANCELLED |
| `ExhibitionInvitation` | `exhibition_invitation` | `InvitationStatus`: PENDING, ACCEPTED, DECLINED, WITHDRAWN, EXPIRED |
| `ExhibitionEntry` | `exhibition_entry` | `EntryStatus`: PENDING, ACCEPTED, REJECTED, SOLD, UNSOLD, WITHDRAWN · `paymentStatus` suy ra: N/A, UNPAID, PAID |
| `Customer` | `customer` | – |
| `CompetitionJudge`, `GradingCriterion`, `CompetitionCriterion`, `JudgeEvaluation`, `JudgeScore`, `RatingThreshold` | `competition_judge`, `grading_criterion`, `competition_criterion`, `judge_evaluation`, `judge_score`, `rating_threshold` | `Rating` |
| `SubmissionImage`, `CompetitionMilestone` | `submission_image`, `competition_milestone` | – |
| `AuditLog` | `audit_log` | `AuditCategory` |
| `Notification`, `DeviceToken`, `PasswordResetToken` | `notification`, `device_token`, `password_reset_token` | – |
