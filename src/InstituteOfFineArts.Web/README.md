# InstituteOfFineArts.Web – cấu trúc thư mục

| Thư mục | Nội dung | Module | Phụ trách |
|---|---|---|---|
| `Program.cs` | Cấu hình DI, middleware, xác thực cookie, route Areas | – | BE |
| `Areas/Admin` | Controller + View phân hệ Quản trị viên: nhân viên, giáo viên, học viên, nhật ký, thư viện tiêu chí & ngưỡng | M03, M04, M17, M21 | BE + FE |
| `Areas/Staff` | Phân hệ Vận hành: cuộc thi (giải, ban giám khảo, tiêu chí), công bố kết quả, giải, triển lãm, bán tranh, dashboard tổng quan (trước đây Manager), Team | M05, M08, M09, M11 | BE + FE |
| `Areas/Teacher` | Phân hệ Giám khảo: chấm bài theo tiêu chí, xem cuộc thi / triển lãm | M07 | BE + FE |
| `Areas/Student` | Phân hệ Học viên: nộp bài nhiều ảnh, bảng điểm, triển lãm của tôi | M06 | BE + FE |
| `Controllers/` | Controller dùng chung: Home, Gallery, Competitions (M02), Account, PasswordReset (M01), Profile, Notifications, Files (tải ảnh), Reports, FinanceReports (M10), Charts, Error; `Controllers/Api` cho app mobile | M01, M02, M10 | BE |
| `Views/` | View dùng chung; `Shared/` chứa `_Layout.cshtml`, `_LayoutDashboard.cshtml`, `_RailNav` (menu theo vai trò), `_Alerts`, partial và view component dùng chung | – | FE |
| `Models/Entities` | Account, StaffProfile, StudentProfile, Competition, CompetitionAward, CompetitionJudge, GradingCriterion, CompetitionCriterion, Submission, SubmissionImage, Evaluation, JudgeEvaluation, JudgeScore, RatingThreshold, AwardIssued, Exhibition, ExhibitionEntry, Customer, AuditLog… (+ BaseEntity) | – | BE |
| `Models/Enums` | Role (ADMIN, STAFF, TEACHER, STUDENT), Gender, EnrollmentStatus, CompetitionStatus, TextType, Rating, ExhibitionStatus, EntryStatus, AuditCategory | – | BE |
| `ViewModels/` | `XxxFormVm` (dữ liệu nhập, có DataAnnotations), `XxxVm` (dữ liệu hiển thị) | – | BE + FE |
| `Data/` | `AppDbContext`, `Configurations/` (cấu hình EF từng bảng), `Migrations/` (dotnet ef), `Seed/` (DbSeeder) | – | BE |
| `Services/` | `Interfaces/` + `Implementations/`: luật nghiệp vụ BR-xx | – | BE |
| `Infrastructure/FileStorage` | `UploadOptions` và trả file ảnh (`ImageResponse`); lưu/đọc/xóa ảnh (`FileStorageService`) và thumbnail (`ThumbnailService`) nằm ở `Services/` | M06 | BE |
| `Infrastructure/Api`, `Email`, `Push` | JWT + cấu hình API mobile; SMTP và Firebase (tùy chọn) | M12, M22 | BE |
| `Infrastructure/Security` | Hàm lấy Id người dùng từ Claims, kiểm tra phiên (`SessionValidator`), giới hạn đăng nhập (`LoginRateLimit`) | M01 | BE |
| `Infrastructure/BackgroundJobs` | `StatusSync` – tự đổi trạng thái cuộc thi/triển lãm theo ngày; `DeadlineReminder` – nhắc hạn nộp; `Schedule` – xử lý các mốc timeline (công bố cuộc thi, nhắc chấm, tự công bố kết quả); `NotificationDelivery` – gửi e-mail, push; `ContentImage` – dọn ảnh mô tả không còn dùng | M05, M09 | BE |
| `Helpers/` | ImageValidator (JPG/PNG/WebP), GradingMath (điểm, ngưỡng, xếp hạng, trao giải), DateTimeHelper, CompetitionStatusResolver, RichText, RowVersion, SubmissionImagePolicy, RoleNames | – | BE |
| `Infrastructure/Audit`, `Infrastructure/Filters` | AuditEntry, `[AuditView]`, AuditActionFilter – nhật ký gắn theo đối tượng | M17 | BE |
| `Validation/` | Attribute tự viết: `[RichTextLength]`, `[StrongPassword]` | – | BE |
| `Exceptions/` | BusinessException, NotFoundException, ConcurrencyException | – | BE |
| `wwwroot/` | `css/`, `js/`, `img/` (ảnh giao diện), `lib/` (Bootstrap, Bootstrap Icons, jQuery, Chart.js, SweetAlert2, TinyMCE) | – | FE |
| `uploads/` | Ảnh dự thi lưu bằng File I/O – **không commit** | M06 | – |

Chi tiết thiết kế: `docs/plan/02_Kien_truc_Cong_nghe_CSDL.md` mục 4–5.
