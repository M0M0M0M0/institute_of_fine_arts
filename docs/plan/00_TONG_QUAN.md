# KẾ HOẠCH DỰ ÁN – INSTITUTE OF FINE ARTS (Học viện Mỹ thuật)

> eProject Semester 3 · 4 tuần (28 ngày) · chức năng xong trong ~2,5 tuần · Nhóm 5 người
> Đây là file tổng quan, nên **đọc file này trước**, rồi mới đến 5 file chi tiết bên dưới.
>
> **Cập nhật 30/10/2026:** theo yêu cầu của giảng viên, dự án chuyển từ Java/Spring Boot sang **.NET (ASP.NET Core MVC)**. Toàn bộ kế hoạch, khung project và tài liệu đã được cập nhật theo.

---

## 1. Bộ kế hoạch gồm những file nào

| File | Nội dung | Ai đọc kỹ nhất |
|---|---|---|
| [01_Phan_tich_nghiep_vu_BA.md](01_Phan_tich_nghiep_vu_BA.md) | Phân tích nghiệp vụ: phạm vi, ma trận phân quyền, **danh sách chức năng F-Mxx-yy**, **quy tắc nghiệp vụ BR-xx**, use case, user story, báo cáo RPT-01..07, màn hình SCR-01..67, giả định & câu hỏi DOUBT, bảng truy vết 35 yêu cầu đề bài | Cả nhóm (BE1, BE2 đọc toàn bộ) |
| [02_Kien_truc_Cong_nghe_CSDL.md](02_Kien_truc_Cong_nghe_CSDL.md) | Lý do chọn công nghệ, tech stack, công nghệ optional (free), kiến trúc, xử lý File I/O, cấu trúc solution, **thiết kế CSDL 24 bảng**, bảo mật, bảng URL, quy ước code, setup môi trường, seed & backup | BE1, BE2, FE1, FE2 |
| [03_Ke_hoach_Tien_do_Phan_cong.md](03_Ke_hoach_Tien_do_Phan_cong.md) | Quy trình các giai đoạn, Scrum-lite 3 sprint + giai đoạn review, **lịch theo ngày Day 1–28**, Gantt, phân công từng người, mốc, 2 lần STATUS, rủi ro, Git cho người mới, checklist ngày nộp | Cả nhóm |
| [04_Kiem_thu_Tai_lieu_Nop_bai.md](04_Kiem_thu_Tai_lieu_Nop_bai.md) | Chiến lược test, hướng dẫn tester mới, **130 test case**, dữ liệu mẫu, Unit Testing / Final Check List, kế hoạch 13 tài liệu bắt buộc, gợi ý Algorithms, đóng gói ZIP, kịch bản demo | QA (và cả nhóm phần tài liệu được giao) |
| [05_Thiet_ke_lai_Mobile.md](05_Thiet_ke_lai_Mobile.md) | Thiết kế app mobile Flutter: vai trò, màn hình, hệ thiết kế, API bổ sung (giá trị cộng thêm, M22) | BE1, FE1 |
| [06_Bao_mat.md](06_Bao_mat.md) | Bảo mật: form, file, API, bài nộp được bảo vệ bằng gì, code ở đâu, test nào chứng minh | Cả nhóm |
| [07_Trien_khai.md](07_Trien_khai.md) | Chạy cả website bằng Docker, HTTPS, sao lưu; tốc độ đo được trước và sau khi tối ưu | BE1 |

---

## 2. Công nghệ đã chốt

**Đề bài yêu cầu gì?** Đặc tả cho phép dùng một hoặc kết hợp các công nghệ sau:
- j2sdk (hoặc mới hơn) / .Net / J2EE
- JSP / Servlets, EJB / Struts
- JDBC / JDBC Driver
- SQL Server 2000 (hoặc mới hơn) / Oracle / MS Access

Đề bài **bắt buộc dùng File I/O** cho việc tải lên, sửa và tải xuống tranh.

**Chọn: ASP.NET Core MVC (.NET 10) + Entity Framework Core + SQL Server.** Lý do:
- Giảng viên yêu cầu làm bằng **.NET**; đặc tả cũng cho phép .Net và SQL Server (“hoặc mới hơn”).
- ASP.NET Core MVC đúng mô hình MVC học ở Sem 3; mỗi phân hệ (Admin, Staff, Teacher, Student) là một **Area** riêng (từ 11/2026: phần Manager của đề bài gộp vào Staff, Teacher là ban giám khảo).
- Máy đã có sẵn .NET SDK 10 và SQL Server.

| Lớp | Công nghệ |
|---|---|
| Backend | ASP.NET Core MVC (.NET 10, C#), Cookie Authentication + BCrypt, DataAnnotations validation |
| Giao diện | Razor View (`.cshtml`) + Bootstrap 5.3 + JavaScript (jQuery Validation có sẵn) |
| CSDL | SQL Server (Developer/Express) + SSMS, tên DB **`IFA_DB`**, truy cập bằng **Entity Framework Core**, tạo bảng bằng **EF Core Migrations** |
| Upload ảnh | `System.IO` (File I/O – `FileStream`): lưu vào `uploads/submissions/{competitionId}/{guid}.{jpg/png/webp}`; DB chỉ lưu đường dẫn |
| Build & chạy | `dotnet build` / `dotnet run`, hoặc F5 trong Visual Studio Community |

**Công nghệ optional, 100% miễn phí** (chi tiết ở mục 3 của file 02):
- **Nên dùng:** EFCore.NamingConventions (giữ tên bảng snake_case), BackgroundService (tự đổi trạng thái cuộc thi), SkiaSharp (ảnh thu nhỏ), Serilog (ghi log), Chart.js (biểu đồ dashboard), SweetAlert2, GitHub Projects, draw.io, xUnit + Moq, Selenium IDE (để QA ghi lại test), SonarQube for IDE.
- **Làm nếu còn thời gian (Day 19–23, sau khi sửa xong góp ý review):** ClosedXML (xuất Excel), QuestPDF (xuất PDF), MailKit + Mailtrap (gửi email thông báo), DataTables.

> Lý do không dùng ASP.NET Core Identity, AutoMapper, Repository riêng… và phiên bản từng gói: xem mục 1–3 của file 02.

---

## 3. Các quyết định thống nhất giữa 4 phần

Phần BA (file 01) là **nguồn chuẩn cho quy tắc nghiệp vụ**. Nếu các file khác ghi khác, làm theo bảng dưới đây.

| Chủ đề | Quyết định |
|---|---|
| Vai trò | `ADMIN`, `STAFF` (vận hành, gồm phần "Manager" của đề bài; không chấm), `TEACHER` (giám khảo), `STUDENT` (+ `GUEST` chưa đăng nhập). Người làm cả vận hành và chấm dùng 2 tài khoản; mọi thao tác ghi nhật ký (cập nhật 11/2026) |
| Thực thể / bảng | Account, StaffProfile, StudentProfile, Competition, CompetitionAward, Submission, Evaluation (kết quả của bài), AwardIssued, Exhibition, ExhibitionEntry, Customer + (11/2026) SubmissionImage, CompetitionJudge, GradingCriterion, CompetitionCriterion, JudgeEvaluation, JudgeScore, RatingThreshold, CompetitionMilestone, Notification, DeviceToken, PasswordResetToken, AuditLog, ExhibitionInvitation (24 bảng) |
| Trạng thái cuộc thi | `UPCOMING` → `ONGOING` → `CLOSED` được tính theo ngày giờ (không chọn giờ thì mở lúc 00:00, hạn nộp là 23:59:59). Trạng thái `GRADED` chỉ có khi Staff bấm **công bố kết quả** hoặc hệ thống tự công bố vào ngày Results announcement (BR-08, BR-29) và mọi bài đã được **cả ban giám khảo** chấm; Admin có thể mở lại kết quả (về `CLOSED`, có lý do) |
| Nộp bài | Mỗi học viên **1 bài/1 cuộc thi**, **1–5 ảnh** của cùng tác phẩm, **JPG/PNG/WebP** (kiểm tra đuôi file, MIME, magic bytes, giải mã), **tối đa 10 MB/ảnh**. Chỉ được nộp, sửa, xóa khi cuộc thi đang `ONGOING`; quá hạn thì server từ chối |
| Chấm bài | Chỉ **TEACHER trong ban giám khảo** của cuộc thi, chỉ khi `CLOSED`; điểm 0–100 từng **tiêu chí có trọng số** (tổng 100%) + nhận xét; điểm bài = trung bình ban; giám khảo không thấy điểm nhau trước khi công bố. Teacher chỉ thấy bài sau hạn nộp |
| Xếp loại | `BEST`, `BETTER`, `GOOD`, `MODERATE`, `NORMAL` suy ra từ điểm theo **ngưỡng** Admin đặt (mặc định 90/80/65/50); `DISQUALIFIED` khi giám khảo loại bài. Học viên thấy bảng điểm đầy đủ sau `GRADED` |
| Trao giải | **Tự động khi công bố**, theo xếp hạng điểm (không cần BEST); đồng điểm đồng giải, nhận đủ giá trị; mỗi học viên tối đa 1 giải/cuộc thi. Staff chỉ thu hồi khi có vi phạm |
| Tranh triển lãm | Chỉ nhận bài `BEST`/`BETTER` của cuộc thi đã `GRADED`. Trạng thái: `PENDING` (học viên đề xuất giá `asking_price`) → `ACCEPTED`/`REJECTED` (Staff duyệt; nếu Staff tự tạo thì vào thẳng `ACCEPTED`) → `SOLD`/`UNSOLD`; `WITHDRAWN` khi triển lãm hủy, tranh được duyệt ở nơi trùng thời gian hoặc đã bán ở nơi khác. Triển lãm: `UPCOMING`/`ONGOING`/`FINISHED`, hoặc `CANCELLED` khi Staff hủy. Khi SOLD phải có giá bán, ngày bán và khách mua. Trả học viên 100% tiền bán, ghi vào `paid_to_student`, `paid_amount`, `paid_date` |
| Ngôn ngữ | **Giao diện, thông báo, dữ liệu mẫu và comment trong code: tiếng Anh** (team nước ngoài chấm). Tiền tệ **USD**. Tên người mẫu tiếng Việt không dấu. Giao diện tiếng Việt (M19) đã bỏ. Tài liệu hiện viết tiếng Việt, dịch sang tiếng Anh khi chốt |
| Tài khoản | Chỉ Admin tạo tài khoản. Tài khoản đã có dữ liệu thì **khóa** (`active = 0`), không xóa hẳn |
| Dữ liệu mẫu | Theo **file 04 mục 4**: 16 tài khoản, 7 cuộc thi, 27 bài nộp, 3 triển lãm/10 tranh, 1 lời mời triển lãm, 3 khách mua. Bảng seed ở file 02 chỉ là bản tối thiểu |
| CRS | **Day 2** chốt nội dung yêu cầu (file 03). Tài liệu CRS hoàn chỉnh: nháp Day 3, bản chốt **Day 4** (file 04) |

---

## 4. Nhóm & phân vai

| Mã | Người | Vai trò chính |
|---|---|---|
| **BE1** | Bạn (trưởng nhóm) | Kiến trúc, CSDL, đăng nhập, File I/O, cuộc thi, nộp bài, chấm bài, trao giải, bán tranh; review & gộp mọi PR; gửi email STATUS / DOUBT / nộp bài |
| **BE2** | Thành viên backend (đang học) | Dữ liệu mẫu, quản lý nhân viên & học viên, các trang chỉ đọc, triển lãm, khách mua, trang chủ, báo cáo, tổng quan (trước đây Manager) – chủ yếu CRUD, BE1 kèm |
| **FE1** | Thành viên frontend | Layout chung, GUI Standards, màn hình cho phần của BE1 |
| **FE2** | Thành viên frontend | Khung Area & menu, màn hình cho phần của BE2, Interface Design |
| **QA** | Thành viên kiểm thử (đang học) | Ảnh mẫu, test case, 3 vòng kiểm thử, chụp màn hình, tài liệu tổng hợp; khi rảnh làm trang FE nhỏ (trang lỗi, trang giới thiệu, CSS in). **Không nằm trên đường găng** |

Chi tiết từng task: `docs/Phan_cong_task.xlsx`. Ai viết tài liệu nào: file 04 mục 6.2.


---

## 5. Lộ trình (tóm tắt): chức năng xong Day 17, review Day 18–23, nộp Day 28

> **Thực tế (07/12/2026):** lịch dưới đây là lịch gốc. Giai đoạn sửa sau review kéo dài đến 07/12/2026 (task REV-14..REV-16 trong `docs/Phan_cong_task.xlsx`); ngày nộp chính thức theo lịch của lớp.

| Giai đoạn | Mục tiêu | Mốc |
|---|---|---|
| **Sprint 1 (Day 1–5)**<br>Phân tích & nền tảng | Day 1 kickoff → Day 2 BA, chốt CRS → Day 2–3 email **DOUBT:** nếu cần → Day 3 ERD + tầng dữ liệu → Day 4: tài khoản mẫu, layout, khung Area → Day 5 xong **đăng nhập/phân quyền** + dữ liệu mẫu | **MS1 – Day 5** (tag v0.1) |
| **Sprint 2 (Day 6–11)**<br>Tài khoản, cuộc thi, nộp bài | BE1: File I/O, cuộc thi & giải thưởng, **nộp bài**; BE2: quản lý nhân viên & học viên, danh sách bài nộp; QA kiểm thử vòng 1. **Day 7 gửi STATUS #1** | **MS3 – Day 11** (v0.2) |
| **Sprint 3 (Day 12–17)**<br>Chấm bài, giải, triển lãm | BE1: chấm bài → trao giải & công bố (**Day 15 chạy trọn luồng cuộc thi → nộp → chấm → trao giải**) → đề xuất & bán tranh; BE2: triển lãm, khách mua, kết quả học viên, trang chủ, báo cáo, tổng quan; QA kiểm thử vòng 2 | **MS5 – Day 17: đủ chức năng** (v0.9) |
| **Review & thay đổi (Day 18–23)** | **Day 18 review toàn hệ thống** → ghi danh sách thay đổi → Day 19–23 sửa theo góp ý + kiểm thử vòng 3; tùy chọn (M12+) chỉ khi đã sửa xong | **MS5b – Day 18** |
| **Phát hành (Day 24–28)** | **Day 24 code freeze 18:00** (v1.0-rc) → **Day 25 STATUS #2** → Day 26 cài thử máy sạch, ghép tài liệu, backup DB bản cuối → Day 27 Final Check List, đóng gói → **Day 28 nộp PROJECT SUBMISSION (chỉ 1 lần)** | v1.0 |

### Việc cần làm ngay (Day 1)
1. BE1 tạo repo GitHub (nhánh `main`, `develop`) và bảng GitHub Projects. Mời cả nhóm vào.
2. Cả nhóm cài .NET SDK 10, Visual Studio Community (hoặc VS Code + C# Dev Kit), công cụ `dotnet-ef`, SQL Server + SSMS, Git. Làm theo mục 10 của file 02.
3. Cả nhóm đọc đề tiếng Việt và file 01. Ghi lại thắc mắc. BE1 lọc thắc mắc và gửi email **DOUBT:** (có sẵn câu hỏi mẫu ở mục 10 của file 01).
4. QA bắt đầu sưu tầm ảnh mẫu có giấy phép free (hoặc tự vẽ) và đọc bộ test case (`docs/testing/TestCases_FineArts.xlsx`).

---

## 6. Thứ tự làm và lý do

```
Phân tích BA  →  ERD/CSDL  →  Khung project + Đăng nhập/phân quyền (M01)
   →  Dữ liệu gốc (M03, M04, M05)  →  Nộp bài bằng File I/O (M06)
   →  Chấm bài (M07)  →  Trao giải (M08)  →  Triển lãm & bán tranh (M09)
   →  Báo cáo, tổng quan Staff, trang chủ (M10, M11, M02)  →  Optional (M12+)  →  (11/2026) ban giám khảo, tiêu chí, trao giải tự động, nhiều ảnh (M21)
```

- Mỗi bước dùng dữ liệu do bước trước tạo ra:
  - Không có cuộc thi thì không có bài nộp.
  - Không có bài nộp thì không có gì để chấm.
  - Không có kết quả chấm thì không trao giải hay gửi triển lãm được.
- **Luồng lõi** (cuộc thi → nộp bài → chấm → trao giải) phải chạy được ở Day 15. Đây là phần giám khảo chú ý nhiều nhất.
- Chỉ làm tính năng optional khi các chức năng bắt buộc đã xong và đã qua test.

---

## 7. Lưu ý quan trọng từ đề bài

- **Mọi khối code phải có comment.** Logic chương trình phải được giải thích trong tài liệu.
- Upload, sửa và tải ảnh **bắt buộc dùng File I/O**.
- Gửi **2 email STATUS** (Day 7 và Day 25). Tiêu đề email bắt đầu bằng `STATUS:`, `DOUBT:` hoặc `PROJECT SUBMISSION:`.
- Bộ tài liệu cần đủ **13 mục** (danh sách ở mục 6 của file 04), kèm hướng dẫn sử dụng và tài khoản đăng nhập.
- **Backup mỗi ngày**: push code lên GitHub và tạo file `.bak` cho DB.
- **Chỉ được nộp 1 lần.** Tên file ZIP theo dạng `Batch_Group_ProjectTitle`. Hai người kiểm tra chéo trước khi nộp.
