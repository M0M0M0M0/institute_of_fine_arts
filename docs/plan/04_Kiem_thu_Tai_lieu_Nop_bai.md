# PHẦN 04 – KIỂM THỬ, TÀI LIỆU, ĐÓNG GÓI & BẢO VỆ

**Dự án:** Institute of Fine Arts (Học viện Mỹ thuật) – eProject Aptech Semester 3
**Người phụ trách phần này:** QA (kiểm thử & tài liệu tổng hợp), BE1 duyệt
**Đối tượng đọc chính:** QA (kiểm thử thủ công, tài liệu tổng hợp); BE1, BE2, FE1, FE2 (tự test phần mình, viết tài liệu được giao, review)
**Stack:** .NET 10 · ASP.NET Core MVC (C#) · Entity Framework Core · SQL Server · Razor + Bootstrap 5 · File I/O lưu ảnh vào `uploads/`
**Mốc thời gian:** 4 tuần (Day 1 → Day 28) · **Chức năng xong: Day 17** · **Review & chỉnh sửa: Day 18–23** · **Code freeze: Day 24** · **Nộp bài: Day 28** (1 file ZIP, **chỉ được nộp 1 lần**)

> Quy ước dùng chung với các phần kế hoạch khác:
> - Vai trò: `ADMIN`, `STAFF`, `TEACHER`, `STUDENT`, `GUEST` (cập nhật 11/2026: bỏ `MANAGER` – gộp vào STAFF; thêm `TEACHER` = giám khảo).
> - Module: M01 Xác thực & tài khoản · M02 Trang chủ công khai · M03 Admin – quản lý nhân viên · M04 Admin – quản lý học viên · M05 Cuộc thi & giải thưởng · M06 Bài nộp · M07 Chấm bài (ban giám khảo) · M08 Trao giải (tự động) · M09 Triển lãm & bán tranh · M10 Báo cáo · M11 Tổng quan Staff & phân quyền · M17 Nhật ký · M21 Ban giám khảo & tiêu chí.
> - Thực thể: `Account`, `StaffProfile`, `StudentProfile`, `Competition`, `CompetitionAward`, `Submission`, `SubmissionImage`, `Evaluation`, `JudgeEvaluation`, `JudgeScore`, `CompetitionJudge`, `GradingCriterion`, `CompetitionCriterion`, `RatingThreshold`, `AwardIssued`, `Exhibition`, `ExhibitionEntry`, `ExhibitionInvitation`, `Customer`, `AuditLog` (+ `CompetitionMilestone`, `Notification`, `DeviceToken`, `PasswordResetToken`).
> - Xếp loại: `BEST`, `BETTER`, `GOOD`, `MODERATE`, `NORMAL` (suy ra từ điểm trung bình theo ngưỡng), `DISQUALIFIED`.
> - Trạng thái cuộc thi (tính từ ngày): `UPCOMING` (hôm nay < startDate), `ONGOING` (startDate ≤ hôm nay ≤ endDate), `CLOSED` (hôm nay > endDate, chưa công bố), `GRADED` (đã công bố kết quả: Staff bấm công bố hoặc hệ thống tự công bố vào ngày Results announcement).

---

## Mục lục

1. [Chiến lược kiểm thử](#1-chiến-lược-kiểm-thử)
2. [Hướng dẫn cho tester mới (QA)](#2-hướng-dẫn-cho-tester-mới-qa)
3. [Bộ test case mẫu (M01–M11)](#3-bộ-test-case-mẫu-m01m11)
4. [Kế hoạch dữ liệu mẫu (seed data)](#4-kế-hoạch-dữ-liệu-mẫu-seed-data)
5. [Unit Testing Check List & Final Check List](#5-unit-testing-check-list--final-check-list)
6. [Kế hoạch tài liệu](#6-kế-hoạch-tài-liệu)
7. [Gợi ý tài liệu "Algorithms"](#7-gợi-ý-tài-liệu-algorithms)
8. [Đóng gói & nộp bài](#8-đóng-gói--nộp-bài)
9. [Chuẩn bị demo / bảo vệ](#9-chuẩn-bị-demo--bảo-vệ)

---

## 1. Chiến lược kiểm thử

### 1.1. Các mức kiểm thử

| Mức | Ai làm | Công cụ | Phạm vi | Khi nào |
|---|---|---|---|---|
| **Unit test** | BE (FE hỗ trợ nếu có thời gian) | xUnit + Moq (+ EF Core InMemory cho dữ liệu giả) | Các service có logic quan trọng: `SubmissionService` (kiểm tra hạn nộp, quyền sở hữu), `FileStorageService` / `ImageValidator` (JPG/PNG/WebP, kích thước, tên file an toàn), `CompetitionService` (tính trạng thái, chặn xóa khi đã có bài nộp, ban giám khảo, tổng trọng số 100%), `EvaluationService` (chỉ giám khảo, điểm 0–100, bài nộp trễ → loại, bảng điểm), `GradingMath` / `CompetitionResultService` (trung bình, ngưỡng, xếp hạng đồng hạng, trao giải), `ExhibitionEntryService` (duyệt, bán tranh, trả tiền học viên), `CompetitionReportService` / `ExhibitionReportService` / `AccountReportService` (lọc theo khoảng ngày, tổng) | Viết song song khi code, `dotnet test` xanh 100% trước Day 24 (22/12/2026: 1.048 unit test, 57 test tích hợp và trình duyệt, 266 test app) |
| **Integration test** | BE | xUnit + `WebApplicationFactory` + SQL Server thật trong Docker (Testcontainers): `tests/InstituteOfFineArts.IntegrationTests`. Cần Docker đang chạy; tự tạo và tự xóa CSDL `IFA_TEST`, không đụng `IFA_DB` | Cả ứng dụng chạy thật: đi trọn luồng cuộc thi, triển lãm, tài khoản; phân quyền từng trang; API của app; các cách tấn công thường gặp | `dotnet test`, và GitHub Actions ở mỗi pull request |
| **Automation test (web)** | BE / QA | Playwright mở Microsoft Edge (`WebAutomationTests`). Đặt `IFA_SHOW_BROWSER=1` để xem trình duyệt tự chạy | Tạo cuộc thi → nộp bài → chấm → công bố → xem kết quả bằng chuột và bàn phím; mọi trang không lỗi script, không tràn ngang ở 375 px | Như trên |
| **Automation test (app)** | FE | `mobile/test/app_flow_test.dart` (mở mọi màn hình của từng vai trò với dữ liệu mẫu của API) và `mobile/integration_test/app_test.dart` (chạy trên điện thoại với server thật) | Đăng nhập, nộp bài, xem kết quả, đăng xuất; triển lãm, chấm bài, thu hồi giải | `flutter test`; `flutter test integration_test` khi cắm điện thoại |
| **System test (thủ công)** | **QA** (người làm chức năng tự test trước khi tạo PR) | Trình duyệt Chrome/Edge, file test case Excel/Google Sheets, Selenium IDE (tùy chọn) | Toàn bộ chức năng M01–M11 theo test case ở mục 3 | Mỗi module xong (BE/FE báo "Ready for test") → test trong 24 giờ; vòng test đầy đủ Day 17–19 |
| **UAT theo vai trò** | QA đóng vai STUDENT + GUEST, FE1 đóng vai STAFF, FE2 đóng vai ADMIN + TEACHER (2 giám khảo); BE1/BE2 quan sát | Kịch bản demo (mục 9) | Đi trọn luồng nghiệp vụ như người dùng thật | Day 19 (lần 1), Day 26 (lần 2 trên bản đóng gói) |
| **Regression** | QA | Selenium IDE (ghi/phát lại) + danh sách test case ưu tiên "Cao" | Chạy lại tất cả test case mức ưu tiên Cao + các bug đã sửa | Day 24 (trước code freeze) và Day 26 (trên máy sạch) |

### 1.2. Môi trường kiểm thử

| Thành phần | Cấu hình |
|---|---|
| Hệ điều hành | Windows 10/11 |
| .NET SDK | .NET 10 (kiểm tra bằng `dotnet --version`) |
| CSDL | SQL Server 2022 trở lên, Express hoặc Developer (hoặc Docker), database tên `IFA_DB` |
| Ứng dụng | Chạy bằng `dotnet run --project src/InstituteOfFineArts.Web` hoặc F5 trong Visual Studio, địa chỉ `http://localhost:5000` |
| Trình duyệt | Chrome (bản mới nhất) – chính; Edge – phụ; kiểm tra giao diện điện thoại bằng F12 → Toggle device toolbar |
| Thư mục ảnh | `uploads/` (trong thư mục project web, theo `Upload:RootPath`) |
| Dữ liệu | Chạy script seed (mục 4) để reset dữ liệu trước mỗi vòng test lớn |

> **Quy tắc vàng:** Test trên bản code mới nhất của nhánh `main` (hoặc `develop`) – trước khi test phải `git pull`, chạy lại app. Ghi rõ commit/ngày build vào file test.

### 1.3. Dữ liệu kiểm thử

- Dữ liệu seed chuẩn (mục 4) – dùng chung cho cả nhóm, KHÔNG sửa tay trong DB khi đang test.
- Bộ file test để trong `database/test-upload/` (không đưa lên Git – QA tự chuẩn bị theo bảng dưới):

| File | Mục đích |
|---|---|
| `ok_small.jpg` (~300 KB) | JPEG hợp lệ |
| `ok_upper.JPEG` | JPEG phần mở rộng viết hoa |
| `ok.png`, `ok.webp` | PNG / WebP hợp lệ (được chấp nhận từ 11/2026) |
| `big_12mb.jpg` (> 10 MB) | Kiểm tra giới hạn dung lượng (10 MB/ảnh) |
| `fake_jpg.jpg` (thực chất là file .txt đổi tên), `fake.png` (JPEG đổi đuôi .png) | Nội dung không khớp định dạng |
| `image.gif`, `doc.pdf` | Định dạng không được phép |
| 6 file `ok_1..6.jpg` | Quá 5 ảnh/bài |
| `empty.jpg` (0 byte) | File rỗng |
| `ten co dau & ky tu #lạ!.jpg` | Tên file có ký tự đặc biệt / tiếng Việt |
| `..%2F..%2Fevil.jpg` (đặt tên qua Postman: `../../evil.jpg`) | Path traversal |
| `xss.txt` chứa `<script>alert('XSS')</script>` và `' OR '1'='1` | Dán vào ô thơ/trích dẫn/tìm kiếm |

### 1.4. Tiêu chí vào / ra (Entry / Exit criteria)

| | Tiêu chí |
|---|---|
| **Vào (bắt đầu test một module)** | (1) Dev báo module "Ready for test" trên GitHub/nhóm chat; (2) App build & chạy được; (3) Dữ liệu seed đã nạp; (4) Test case của module đã được viết và BE review. |
| **Ra (kết thúc vòng test trước code freeze – Day 24)** | (1) 100% test case đã chạy; (2) ≥ 95% test case **Pass**; (3) **0 bug Critical, 0 bug High** đang mở; (4) Bug Medium/Low còn mở được ghi vào "Known issues" trong README; (5) Unit test chạy `dotnet test` xanh 100%. |
| **Ra (trước khi nộp – Day 27)** | Final Check List (mục 5.2) được tick đủ, cài lại trên máy sạch thành công. |

---

## 2. Hướng dẫn cho tester mới (QA)

### 2.1. Cách đọc yêu cầu (5 bước)

1. Mở đề bài `docs/requirements/VN_De bai - Hoc vien My thuat.docx`, tìm đoạn nói về vai trò bạn đang test (VD: "Khi đăng nhập với vai trò Học viên…").
2. Mỗi gạch đầu dòng = **1 chức năng**. Ghi lại vào sổ: *"Ai làm? Làm gì? Điều kiện gì?"*.
   - VD: "Thay đổi bài thiết kế … **với điều kiện chưa quá ngày kết thúc**" → Ai: STUDENT · Làm gì: sửa bài · Điều kiện: hôm nay ≤ endDate.
3. Với mỗi chức năng, tự hỏi 3 câu: **Trường hợp đúng?** (happy path) – **Trường hợp sai/thiếu dữ liệu?** – **Người không có quyền thì sao?**
4. Tìm các "từ khóa giới hạn": *trước hạn, sau hạn, chỉ, chỉ được, JPEG, đã bán, đã trả tiền…* → mỗi từ khóa là ít nhất 1 test case biên.
5. Chỗ nào không rõ → hỏi BE trên nhóm chat, **không tự đoán**. Ghi câu trả lời vào cột "Ghi chú".

### 2.2. Cách viết test case

**Template (file Excel `TestCases_FineArts.xlsx`, mỗi module 1 sheet hoặc 1 sheet chung):**

| ID | Module | Tiêu đề | Tiền điều kiện | Các bước | Dữ liệu | Kết quả mong đợi | Kết quả thực tế | Trạng thái | Người test | Ngày |
|---|---|---|---|---|---|---|---|---|---|---|
| TC-M06-03 | M06 | Upload file GIF bị từ chối | Đăng nhập `student01`; cuộc thi "Colors of Autumn" đang ONGOING | 1. Vào Cuộc thi → "Colors of Autumn" → Nộp bài<br>2. Chọn file<br>3. Nhập mô tả<br>4. Bấm "Submit" | `image.gif`; mô tả "Test" | Hiện lỗi "Only JPG, PNG or WebP images are allowed."; không có bài mới trong "My entries"; không có file mới trong `uploads/` | (điền khi test) | Pass / Fail / Blocked / Not run | QA | 20/xx |

**Quy tắc viết:**
- **ID:** `TC-Mxx-yy` (xx = mã module, yy = số thứ tự). Không đổi ID sau khi đã đặt.
- **Tiêu đề:** ngắn, nói rõ điều đang kiểm tra (động từ + đối tượng + điều kiện).
- **Các bước:** đánh số, mỗi bước = 1 hành động bấm/gõ. Người khác đọc phải làm lại được y hệt.
- **Kết quả mong đợi:** phải **kiểm chứng được** (thông báo gì, trang nào, dữ liệu thay đổi ra sao). Tránh viết "hoạt động bình thường".
- **Trạng thái:** `Pass` (đúng mong đợi) · `Fail` (sai → phải tạo bug, ghi số Issue vào cột Kết quả thực tế) · `Blocked` (không test được vì lỗi khác) · `Not run`.
- Fail thì **chụp màn hình** ngay (Win + Shift + S), lưu tên `TC-M06-03_fail.png`.

### 2.3. Cách báo bug (GitHub Issue)

Vào repo → tab **Issues** → **New issue** → dán template dưới đây. Gắn label: `bug`, mức độ (`critical`/`high`/`medium`/`low`), module (`M06`…). Assign cho BE (lỗi xử lý/dữ liệu) hoặc FE (lỗi giao diện).

```markdown
**Tiêu đề:** [M06] Upload file GIF vẫn được chấp nhận
<!-- Quy tắc: [Mã module] + Mô tả ngắn hiện tượng sai -->

**Test case liên quan:** TC-M06-03
**Môi trường:** Chrome 1xx, Windows 11, build ngày 20/xx (commit abc123)
**Tài khoản:** student01

**Bước tái hiện:**
1. Đăng nhập student01 / (mật khẩu test)
2. Vào Cuộc thi → "Colors of Autumn" → Nộp bài
3. Chọn file image.gif, nhập mô tả "Test"
4. Bấm "Submit"

**Kết quả mong đợi:** Báo lỗi "Only JPG, PNG or WebP images are allowed.", không lưu bài.
**Kết quả thực tế:** Bài được lưu, ảnh GIF hiển thị trong "My entries".
**Ảnh chụp / log:** (kéo thả ảnh vào đây; nếu có lỗi ở cửa sổ Output/console của Visual Studio thì copy 10–20 dòng)
**Mức độ:** High
**Tần suất:** Luôn luôn (3/3 lần)
```

### 2.4. Mức độ nghiêm trọng (Severity)

| Mức | Định nghĩa | Ví dụ | Thời hạn sửa |
|---|---|---|---|
| **Critical** | App sập, mất dữ liệu, lỗ hổng bảo mật, chặn luồng chính | Không đăng nhập được; STUDENT vào được trang ADMIN; upload được file `.exe`/`.cshtml`/path traversal | Trong ngày |
| **High** | Chức năng chính sai, không có cách vòng | Nộp bài sau hạn vẫn được; bán tranh không lưu khách hàng | ≤ 2 ngày |
| **Medium** | Chức năng phụ sai hoặc có cách vòng | Tìm kiếm không phân biệt dấu; phân trang sai | Trước code freeze nếu kịp |
| **Low** | Giao diện, chính tả, căn lề | Nút lệch, sai chính tả tiêu đề | Khi rảnh / ghi Known issues |

### 2.5. Vòng đời bug

```
 New ──► Assigned ──► In Progress ──► Fixed (Ready for retest) ──► Verified ──► Closed
  │                                        │
  │                                        └──► Reopened (retest vẫn lỗi) ──► Assigned
  └──► Rejected (không phải bug / trùng / do hiểu sai yêu cầu – phải ghi lý do)
```

| Bước | Ai | Việc cần làm trên GitHub |
|---|---|---|
| New | Tester | Tạo Issue theo template |
| Assigned | BE (lead) | Gán người sửa, gắn milestone "Week x" |
| In Progress → Fixed | Dev | Commit có ghi `Fixes #12`; comment "Fixed, ready for retest" |
| Verified / Reopened | Tester | Test lại đúng các bước; nếu OK comment "Verified on build …" rồi Close; nếu còn lỗi → Reopen + ảnh mới |
| Closed | Tester | Cập nhật trạng thái test case thành Pass |

---

## 3. Bộ test case mẫu (M01–M11)

> Ký hiệu cột **Ưu tiên**: C = Cao (bắt buộc chạy trong regression), T = Trung bình, Th = Thấp.
> Mật khẩu test chung: xem mục 4.5. Cột "Kết quả thực tế / Trạng thái / Người test / Ngày" để trống – điền vào file Excel khi chạy.
> Ngày "hôm nay" được ký hiệu **D**. Cuộc thi seed có ngày tương đối với D (mục 4.2).

### M01 – Xác thực & tài khoản (10 TC)

| ID | Tiêu đề | Tiền điều kiện | Các bước | Dữ liệu | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC-M01-01 | Đăng nhập đúng – STUDENT | Chưa đăng nhập | 1. Mở `/login` 2. Nhập user/pass 3. Bấm Đăng nhập | `student01` / mật khẩu đúng | Chuyển tới trang cuộc thi của học viên (`/student/competitions`); header hiện tên học viên & nút Đăng xuất | C |
| TC-M01-02 | Đăng nhập đúng – mỗi vai trò chuyển đúng trang | Chưa đăng nhập | Lặp TC-M01-01 với từng tài khoản | `admin01`, `staff01`, `teacher01` | ADMIN → `/admin`; STAFF → `/staff`; TEACHER → `/teacher`; `manager01` không còn tồn tại | C |
| TC-M01-03 | Sai mật khẩu | Chưa đăng nhập | Nhập user đúng, mật khẩu sai | `student01` / `sai123` | Ở lại `/login`, hiện "Invalid username or password." (không nói rõ sai cái nào) | C |
| TC-M01-04 | Tài khoản không tồn tại | Chưa đăng nhập | Nhập user lạ | `khongton tai` / bất kỳ | Thông báo lỗi giống TC-M01-03 | T |
| TC-M01-05 | Bỏ trống ô đăng nhập | Chưa đăng nhập | Bấm Đăng nhập khi để trống | (trống) | Báo bắt buộc nhập; không gửi form hoặc báo lỗi | T |
| TC-M01-06 | SQL injection ở ô đăng nhập | Chưa đăng nhập | Nhập chuỗi injection vào username | `' OR '1'='1' --` / `x` | Đăng nhập thất bại, không lỗi 500, không lộ thông báo SQL | C |
| TC-M01-07 | Tài khoản bị khóa không đăng nhập được | ADMIN đã khóa `student10` (active = 0) | Đăng nhập `student10` | mật khẩu đúng | Báo "Your account has been locked. Please contact the administrator."/lỗi đăng nhập; không vào được hệ thống | T |
| TC-M01-08 | Đăng xuất | Đang đăng nhập `staff01` | 1. Bấm Đăng xuất 2. Bấm nút Back của trình duyệt 3. Thử mở `/staff/submissions` | | Về trang chủ/login; Back không xem được dữ liệu đã đăng nhập; mở URL staff bị chuyển về `/login` | C |
| TC-M01-09 | Đổi mật khẩu | Đăng nhập `student02` | 1. Hồ sơ → Đổi mật khẩu 2. Nhập mật khẩu cũ sai → Lưu 3. Nhập đúng, mật khẩu mới + xác nhận → Lưu 4. Đăng xuất, đăng nhập bằng mật khẩu mới | | Bước 2 báo lỗi; bước 3 thành công; bước 4 đăng nhập được bằng mật khẩu mới, mật khẩu cũ không dùng được | T |
| TC-M01-10 | Mật khẩu được mã hóa trong DB | Có quyền mở SQL Server Management Studio (SSMS) | `SELECT username, password_hash FROM account` | | Cột password_hash là chuỗi BCrypt (bắt đầu `$2a$`/`$2b$`), không phải mật khẩu thô | C |

### M02 – Trang chủ công khai (11 TC)

| ID | Tiêu đề | Tiền điều kiện | Các bước | Dữ liệu | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC-M02-01 | GUEST xem trang chủ | Chưa đăng nhập | Mở `http://localhost:5000/` | Seed chuẩn | Hiện 4 khối: cuộc thi sắp diễn ra (UPCOMING), đang diễn ra (ONGOING), học viên đạt giải cuộc thi trước, tổng số bài nộp cuộc thi đang diễn ra | C |
| TC-M02-02 | Đếm số bài nộp đúng | Seed: "Colors of Autumn" ONGOING có 6 bài | So số hiển thị với `SELECT COUNT(*) FROM Submission WHERE competition_id = …` | | Hai con số bằng nhau | C |
| TC-M02-03 | Cập nhật số bài sau khi nộp mới | Ghi lại số bài hiện tại | 1. `student07` nộp 1 bài vào cuộc thi ONGOING 2. Đăng xuất, tải lại trang chủ | `ok_small.jpg` | Số bài tăng thêm 1 | T |
| TC-M02-04 | Danh sách đạt giải cuộc thi trước | Cuộc thi GRADED mới công bố gần nhất của seed ("Wildlife") đã trao giải | Xem khối "Featured Artworks / Latest award winners" | | Hiện đúng tên học viên, tên giải, tên cuộc thi theo bảng `AwardIssued` | T |
| TC-M02-05 | Tìm kiếm & xem chi tiết cuộc thi khi chưa đăng nhập | Chưa đăng nhập | 1. Mở `/competitions`, tìm "autumn", lọc trạng thái ONGOING 2. Bấm vào cuộc thi đó 3. Bấm vào 1 cuộc thi UPCOMING | | Danh sách chỉ hiện cuộc thi đã công bố (tóm tắt), kết quả lọc đúng; trang chi tiết cuộc thi đang mở hiện mô tả, thể lệ, ngày bắt đầu/kết thúc, giải thưởng; nút "Submit" yêu cầu đăng nhập; cuộc thi UPCOMING đã công bố hiện đầy đủ mô tả, thể lệ, giải và timeline (BR-29) | T |
| TC-M02-06 | Giao diện điện thoại | Chưa đăng nhập | F12 → Toggle device → iPhone 12 | | Menu thu gọn (hamburger), không tràn ngang, ảnh co giãn | Th |
| TC-M02-07 | Khách xem triển lãm | Có triển lãm UPCOMING, ONGOING, FINISHED, CANCELLED | Mở /exhibitions, đổi tab, tìm theo tên; mở một triển lãm |  | Đúng tab, thứ tự và từ khóa; triển lãm đã hủy hoặc không có → 404; tranh riêng tư chỉ được đếm, không hiện (BR-20, BR-56) | C |
| TC-M02-08 | Trang tranh hiện tình trạng bán | Tranh công khai đang bán / đã bán | Mở trang tranh khi chưa đăng nhập |  | Hiện triển lãm, giá, đã bán chưa và giá bán; không bao giờ có tên người mua (BR-56) | C |
| TC-M02-09 | Tìm và sắp xếp ở Gallery |  | Gõ tên tranh hoặc học viên; đổi thứ tự; sang trang 2 |  | Đúng tranh, đúng thứ tự; bộ lọc còn nguyên khi sang trang | T |
| TC-M02-10 | Địa chỉ không tồn tại | Chưa đăng nhập | Mở /nothing và /api/nothing |  | Trang 404 (API: JSON 404), không chuyển sang trang đăng nhập | T |
| TC-M02-11 | Trang công khai không bị cũ | Khách đang xem /exhibitions; staff01 | Staff tạo triển lãm; khách mở lại trang |  | Khách thấy triển lãm mới ngay; trang của người đã đăng nhập không bao giờ dùng chung | C |

### M03 – Admin quản lý nhân viên (6 TC)

| ID | Tiêu đề | Tiền điều kiện | Các bước | Dữ liệu | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC-M03-01 | Thêm nhân viên hợp lệ | Đăng nhập `admin01` | 1. Nhân viên → Thêm mới 2. Nhập thông tin đăng nhập, cá nhân, công việc (ngày vào làm, lớp, môn), ghi chú 3. Lưu | username `staff09`, vai trò STAFF, ngày vào làm 01/09/2025, lớp "Painting K12", môn "Watercolor" | Báo thành công; nhân viên mới có trong danh sách; đăng nhập được bằng `staff09` | C |
| TC-M03-02 | Trùng username | `staff01` đã tồn tại | Thêm mới với username `staff01` | | Báo "Username already exists"; không tạo bản ghi | C |
| TC-M03-03 | Bỏ trống trường bắt buộc / email sai định dạng | Đăng nhập `admin01` | Để trống họ tên; email `abc@` → Lưu | | Báo lỗi tại từng ô; dữ liệu đã nhập không bị mất | T |
| TC-M03-04 | Sửa thông tin nhân viên | Có `staff02` | Sửa lớp phụ trách → Lưu | "Animation K5" | Danh sách & chi tiết hiện giá trị mới | T |
| TC-M03-05 | Tìm kiếm nhân viên | Seed 2 STAFF, 3 TEACHER | Tìm theo tên một phần / theo môn | "Ngoc", "Watercolor" | Chỉ hiện các nhân viên khớp; không khớp → "No results found" | T |
| TC-M03-06 | Xóa giáo viên đã chấm bài / đang ở ban giám khảo | `teacher01` ở ban giám khảo và đã chấm bài | Bấm Xóa `teacher01` → xác nhận | | Không xóa cứng: tài khoản chỉ bị vô hiệu hóa (BR-04), có cảnh báo về ban giám khảo đang mở; phần chấm cũ vẫn còn tên người chấm | C |

### M04 – Admin quản lý học viên (5 TC)

| ID | Tiêu đề | Tiền điều kiện | Các bước | Dữ liệu | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC-M04-01 | Thêm học viên hợp lệ | Đăng nhập `admin01` | Học viên → Thêm → nhập thông tin đăng nhập, cá nhân, nhập học (ngày nhập học, lớp, khóa) → Lưu | `newstudent01` | Thành công; `newstudent01` đăng nhập được với vai trò STUDENT | C |
| TC-M04-02 | Ngày sinh không hợp lệ | Đăng nhập `admin01` | Nhập ngày sinh ở tương lai → Lưu | 01/01/2099 | Báo lỗi ngày sinh | Th |
| TC-M04-03 | Sửa & tìm học viên | Có `student03` | Sửa số điện thoại; sau đó tìm theo mã/tên | | Lưu đúng; tìm ra đúng học viên | T |
| TC-M04-04 | Xóa học viên đã có bài nộp | `student01` có Submission | Xóa → xác nhận | | Chặn xóa hoặc vô hiệu hóa (soft delete); không để lại bài nộp "mồ côi" gây lỗi 500 ở trang staff | C |
| TC-M04-05 | STAFF chỉ được XEM học viên | Đăng nhập `staff01` | Mở danh sách học viên; thử mở URL `/admin/students/new` | | Xem được thông tin cá nhân & nhập học; không có nút Thêm/Sửa/Xóa; URL admin → 403 | C |

### M05 – Cuộc thi & giải thưởng (19 TC)

| ID | Tiêu đề | Tiền điều kiện | Các bước | Dữ liệu | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC-M05-01 | Tạo cuộc thi hợp lệ kèm giải, ban giám khảo, tiêu chí | Đăng nhập `staff01` | 1. Cuộc thi → New 2. Nhập tên, mô tả, thể lệ và sáu mốc timeline: công bố D+1, mở nộp D+3, đóng nộp D+20, bắt đầu chấm D+21, kết thúc chấm D+28, công bố kết quả D+30 3. Thêm 3 giải (Nhất/Nhì/Ba) 4. Tích `teacher01`, `teacher02`, chọn trưởng ban 5. Chọn 3 tiêu chí 50% / 30% / 20% 6. Lưu | "Spring Garden 2027" | Lưu thành công; UPCOMING; 3 giải, 2 giám khảo, 3 tiêu chí, đủ sáu mốc hiện ở trang chi tiết (Staff); lịch sử cuộc thi có dòng "Created the competition" | C |
| TC-M05-02 | Ngày kết thúc trước ngày bắt đầu | Đăng nhập `staff01` | Nhập start D+10, end D+5 → Lưu | | Báo "End date must be on or after the start date"; không lưu | C |
| TC-M05-03 | Trạng thái tính đúng theo ngày | Seed đủ 3 loại | Xem danh sách cuộc thi | | UPCOMING / ONGOING / CLOSED / GRADED khớp bảng mục 4.2; cuộc thi có endDate = D vẫn là ONGOING | C |
| TC-M05-04 | Sửa cuộc thi | Cuộc thi UPCOMING | Sửa thể lệ & thêm 1 giải → Lưu | | Chi tiết hiển thị nội dung mới | T |
| TC-M05-05 | Xóa cuộc thi CHƯA có bài nộp | Cuộc thi UPCOMING "Family Portrait" (0 bài) | Xóa → xác nhận | | Xóa thành công; các `CompetitionAward` của nó cũng bị xóa | T |
| TC-M05-06 | Xóa cuộc thi ĐÃ có bài nộp | "Colors of Autumn" có 6 bài | Xóa → xác nhận | | **Bị chặn**: "A competition with submissions cannot be deleted"; dữ liệu và file ảnh còn nguyên | C |
| TC-M05-07 | Tìm kiếm cuộc thi theo tên/trạng thái | Seed chuẩn | Lọc trạng thái CLOSED; tìm "autumn" | | Kết quả đúng | T |
| TC-M05-09 | Tổng trọng số khác 100% / trùng tiêu chí | `staff01`, form cuộc thi | Tiêu chí 40% + 40% + 10%; hoặc chọn 1 tiêu chí 2 lần → Lưu | | "The weights of the criteria must add up to exactly 100 %." / "This criterion is already on the list."; không lưu | C |
| TC-M05-13 | Timeline – sáu mốc cố định | `staff01`, form tạo cuộc thi | 1. Để trống một mốc → Lưu 2. Bắt đầu chấm = ngày đóng nộp, không chọn giờ → Lưu 3. Kết thúc chấm trước bắt đầu chấm → Lưu 4. Công bố kết quả = ngày kết thúc chấm, không chọn giờ → Lưu 5. Công bố hoặc mở nộp = hôm qua → Lưu 6. Mốc tự đặt = hôm qua → Lưu 7. Nhập đúng thứ tự → Lưu 8. Sửa cuộc thi đang chạy, giữ nguyên các ngày đã qua → Lưu | Công bố D+1, mở D+5, đóng D+10, chấm D+11 → D+13, kết quả D+15 | Sáu mốc luôn có sẵn, không xóa được. 1–4. Báo lỗi tại dòng đó, không lưu, giữ dữ liệu đã nhập 5–6. "The earliest date is today" tại dòng đó; lịch không cho chọn ngày này 7. Lưu được; trang cuộc thi hiện đủ mốc theo thứ tự 8. Lưu được (BR-29) | C |
| TC-M05-14 | Ngày công bố cuộc thi | Cuộc thi có Competition announced D+2, mở nộp D+5 | 1. Khách, học viên và giáo viên ngoài ban mở trang / API 2. Đợi đến ngày công bố 3. Sửa ngày công bố thành ngày sau đó | | 1. Không có trong danh sách, 404; Staff và giám khảo vẫn thấy 2. Hiện đầy đủ tên, ngày, mô tả, thể lệ, giải và timeline; học viên được báo "New competition" một lần 3. Bị từ chối "The competition is already public…" (BR-29) | C |
| TC-M05-18 | Timeline – giờ phút | `staff01`, form tạo cuộc thi | 1. Chọn ngày, để trống mọi ô giờ → Lưu 2. Công bố và mở nộp = hôm nay, không giờ → Lưu 3. Đóng nộp = một giờ đã qua của hôm nay → Lưu; công bố = một giờ đã qua của hôm nay → Lưu 4. Công bố + mở nộp sau 2 phút, đóng nộp sau 4 phút, bắt đầu chấm cùng giờ đóng nộp, kết thúc chấm và kết quả sau 6 phút → Lưu; giám khảo chấm hết trong lúc đó | | 1. Mốc mở đầu là 00:00, đóng nộp và kết thúc chấm là 23:59 2. Công khai ngay, mốc công bố và mở nộp lưu đúng giờ lúc bấm Lưu, học viên nộp được 3. Cả hai lần báo "This time has already passed…" 4. Đúng giờ từng mốc: trang và app đang mở tự cập nhật, cuộc thi tự mở, tự đóng, tự công bố kết quả (BR-06, BR-29) | C |
| TC-M05-15 | Khoảng chấm bài và tự công bố | Cuộc thi CLOSED có ban giám khảo | 1. Grading starts = D+1: giám khảo lưu điểm 2. Đã qua ngày Grading ends (để qua ngày): giám khảo lưu điểm; Staff lùi ngày 3. Đến ngày Results announcement mà còn bài chưa chấm 4. Chấm xong, chờ job | | 1–2. Bị từ chối "Grading starts on…" / "Grading ended on…"; lùi ngày thì chấm được; giám khảo và Staff nhận thông báo 3. Không công bố, Staff nhận "Results could not be published" một lần 4. Tự công bố, giải được trao, trang ghi "(automatically)" (BR-08, BR-29) | C |
| TC-M05-12 | Rich text Description / Rules | `staff01`, form sửa cuộc thi "Colors of Autumn" (đang mở, chi tiết đã công khai) | Trong Description: thêm tiêu đề "Theme", 1 chữ đậm, danh sách 2 dòng, 1 link; trong Rules: danh sách đánh số và 1 bảng → Lưu. Mở trang Staff, trang công khai `/gallery/competitions/{id}`, danh sách `/gallery/competitions`, app mobile. Thử gửi thẳng `<script>alert(1)</script>` và `<img src=x onerror=alert(1)>` (sửa ô ẩn bằng DevTools) | | Định dạng hiện đúng trên mọi trang và app; danh sách cuộc thi chỉ hiện chữ thuần, không có thẻ; link mở tab mới; `<script>`, `<img>`, `onerror` bị loại, không có hộp thoại alert; đếm ký tự "n / 4000" dưới ô | T |
| TC-M05-11 | Timeline – mốc tự đặt | `staff01`, form sửa cuộc thi "Colors of Autumn" | 1. Bấm "+" sau "Submissions open", nhập "Workshop" 2. Bấm "Add milestone", nhập "Award ceremony" (ngày sau Results announcement, nội dung "Main hall, 17:00") 3. Thêm 1 mốc thiếu tên → Lưu; sửa lại → Lưu 4. Đổi ngày "Workshop" sang khoảng chấm bài; mở trang công khai `/competitions/{id}` và app mobile 5. Kéo "Workshop" lên trên "Submissions close" → Lưu; sửa ngày theo gợi ý → Lưu; thử lại bằng phím mũi tên trên tay cầm | | Mốc tự xếp vào đúng vị trí theo ngày; mốc thiếu tên bị báo lỗi tại dòng đó; sau khi lưu, timeline hiện theo thứ tự ngày cùng sáu mốc cố định, mốc hiện tại có nhãn "Now"; lịch sử cuộc thi ghi "Milestone added: …"; 5. mốc ở lại nơi thả, ô ngày báo đỏ kèm khoảng ngày hợp lệ, không lưu được; sửa ngày xong thì hết đỏ và lưu được (BR-29) | T |
| TC-M05-16 | Trưởng ban giám khảo | `staff01`, form tạo và sửa cuộc thi | 1. Tích 1 người, không chọn Chair 2. Tích 2 người, chọn Chair trong hai người, lưu; đổi Chair sang người kia 3. Bỏ tích người đang là Chair (còn 1 người) 4. Xem ô Chair của người chưa tích 5. Tắt JavaScript: chọn Chair là người không tích → Lưu 6. Gửi `ChairId` không tồn tại 7. Tích 2 người, không chọn Chair → Lưu (tạo) 8. Sửa: ban 3 người, bỏ tích người đang là Chair, không chọn Chair mới → Lưu; mở cuộc thi cũ có ban 2 người chưa có Chair → Lưu | | 1. Người đó tự là Chair 2. Lưu đúng; đổi Chair có ghi lịch sử 3. Người còn lại tự là Chair 4. Bị khóa; bỏ tích thì bỏ chọn Chair 5–6. Bị từ chối "The chair must be on the jury." ngay dưới bảng Jury, giữ dữ liệu đã nhập, ban cũ không đổi 7–8. Bị từ chối "Please choose the chair of the jury.", giữ dữ liệu đã nhập; chọn Chair rồi lưu thì được (BR-25) | C |
| TC-M05-17 | Tiêu chí để trống phần trăm | `staff01`, form cuộc thi | 1. Chọn 3 tiêu chí, để trống % → Lưu → "Go back" 2. Lưu lại → "Share and save" 3. Nhập 40% cho một tiêu chí, để trống hai tiêu chí → Lưu 4. Nhập 60% + 40%, thêm tiêu chí thứ ba để trống → Lưu 5. Tắt JavaScript, để trống % → Lưu | | 1. Hộp xác nhận nêu số sẽ chia; quay lại thì chưa lưu 2. Lưu 33.34 / 33.33 / 33.33 (tổng đúng 100) 3. Chia đều phần còn lại: 30 / 30 4. Bị từ chối, không còn phần để chia 5. Form trả về với số đã chia kèm thông báo, bấm lưu lần nữa thì lưu (BR-26) | T |
| TC-M05-10 | Khóa tiêu chí; bỏ giám khảo đã chấm | Cuộc thi CLOSED có ban ≥ 2 người, một giám khảo X đã chấm ít nhất một bài (seed: "City at Night", X = trưởng ban) | 1. Sửa trọng số → Lưu 2. Bỏ X khỏi ban (X là trưởng ban thì chọn người khác làm trưởng ban) → Lưu 3. Thêm lại X → Lưu | | 1. Bị từ chối, báo rõ lý do 2. Lưu được; phần chấm của X ẩn đi, kết quả các bài chỉ tính từ giám khảo còn lại 3. Phần chấm cũ của X được tính lại, không phải chấm lại (BR-25) | C |
| TC-M05-08 | XSS trong mô tả cuộc thi | Đăng nhập `staff01` | (a) Mô tả = `<script>alert('XSS')</script>` gửi thẳng (không qua trình soạn thảo); (b) mô tả = `<p>Hi</p><script>alert(1)</script>`; (c) bấm nút ảnh, chọn logo nhà tài trợ; gửi thẳng thêm `<img src="https://x.y/a.png">` → Lưu → mở trang chi tiết (cả khi GUEST) | | Không có hộp thoại alert. (a) hiện nguyên chữ đã mã hóa; (b) thẻ `<script>` bị loại, còn "Hi"; (c) logo hiện, ảnh của trang khác bị loại (BR-50) | C |
| TC-M05-19 | Sắp xếp danh sách của Staff | staff01 | Đổi cách sắp xếp ở Competitions, Entries, Exhibitions |  | Đúng thứ tự; bộ lọc còn nguyên | T |

### M06 – Bài nộp (17 TC)

| ID | Tiêu đề | Tiền điều kiện | Các bước | Dữ liệu | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC-M06-01 | Nộp bài hợp lệ nhiều ảnh | `student01`; "Colors of Autumn" ONGOING; chưa nộp | 1. Cuộc thi → Nộp bài 2. Chọn 2 ảnh, chọn ảnh thứ 2 làm ảnh đại diện; bấm chọn file lần nữa, thêm ảnh thứ 3; thử Remove một ảnh rồi thêm lại 3. Nhập thơ/trích dẫn/câu chuyện + mô tả 4. Nộp | `ok_small.jpg`, `ok.png`, `ok.webp`, thơ 4 câu | Thành công; bài có trong "My entries" với ảnh đại diện đúng; 3 file mới trong `uploads/` với **tên do hệ thống sinh** (Guid, đúng đuôi) + 3 thumbnail `.jpg` | C |
| TC-M06-02 | JPEG phần mở rộng viết hoa | Như trên (cuộc thi ONGOING khác) | Nộp | `ok_upper.JPEG` | Được chấp nhận | T |
| TC-M06-03 | File GIF bị từ chối | Như TC-M06-01 | Nộp | `image.gif` | "Only JPG, PNG or WebP images are allowed."; không lưu bài, không có file mới | C |
| TC-M06-04 | File giả (đổi đuôi) | Như trên | Nộp | `fake_jpg.jpg`, `fake.png` | Bị từ chối "The file is not a valid JPG, PNG or WebP image." (magic bytes không khớp đuôi) | C |
| TC-M06-05 | File quá lớn / quá 5 ảnh | Như trên | Nộp | `big_12mb.jpg`; 6 ảnh | "Images must be 10 MB or smaller."; "An entry can have at most 5 pictures of the artwork."; tổng request > 51 MB: trang lỗi 413 (không phải trang trắng/500); không có file mới | C |
| TC-M06-06 | File rỗng / không chọn file | Như trên | Nộp không chọn file; nộp `empty.jpg` | | Báo "Please choose an image file." | T |
| TC-M06-07 | Tên file có ký tự lạ/tiếng Việt | Như trên | Nộp | `ten co dau & ky tu #lạ!.jpg` | Lưu thành công, ảnh hiển thị đúng (vì tên file lưu là Guid) | T |
| TC-M06-08 | Path traversal qua tên file | Postman, có cookie phiên `student01` | Gửi multipart với `filename="../../evil.jpg"` (nội dung JPEG thật) | | Không có file nào được ghi ra ngoài `uploads/`; tên lưu là Guid hoặc request bị từ chối | C |
| TC-M06-09 | Nộp bài ngay trước hạn (đúng ngày end date) | Cuộc thi "Deadline Today" có endDate = D | Nộp lúc trong ngày D | `ok_small.jpg` | **Được chấp nhận** (hạn tính hết 23:59:59 ngày end date) | C |
| TC-M06-10 | Nộp bài sau hạn | Cuộc thi CLOSED (endDate = D-1) | 1. Mở trang cuộc thi 2. Thử mở trực tiếp URL `/student/submissions/new?competitionId=…` và POST bằng Postman | | Nút Nộp bị ẩn/khóa; POST trực tiếp bị từ chối "The submission deadline has passed."; không có bài mới | C |
| TC-M06-11 | Nộp vào cuộc thi UPCOMING | Cuộc thi UPCOMING | Thử nộp (qua URL trực tiếp) | | Bị từ chối "The competition has not started yet." | T |
| TC-M06-12 | Sửa bài trước hạn (thêm/xóa ảnh, đổi ảnh đại diện + thơ) | `student01` có bài 3 ảnh ở cuộc thi ONGOING | Bài của tôi → Sửa → xóa 1 ảnh, thêm 1 ảnh, chọn ảnh khác làm đại diện, sửa thơ → Lưu; thử xóa hết ảnh | | Ảnh mới hiển thị, ảnh đại diện đúng; file ảnh bị xóa không còn trong `uploads/`; thơ mới được lưu; xóa hết ảnh bị từ chối | C |
| TC-M06-13 | Sửa/xóa bài sau hạn | `student02` có bài ở cuộc thi CLOSED | Mở bài → tìm nút Sửa/Xóa; thử POST trực tiếp `/student/submissions/{id}/edit` và `/delete` | | Không có nút; request trực tiếp bị từ chối; dữ liệu không đổi | C |
| TC-M06-14 | Sửa/xóa bài của người khác (IDOR) | `student01` đăng nhập; biết id bài của `student03` | Đổi id trên URL `/student/submissions/{id}/edit` | id bài của student03 | Trang 404; không xem/sửa được bài người khác | C |
| TC-M06-15 | Rich text bài dự thi và nhận xét | `student01` có bài ở cuộc thi đang mở; `teacher01` là giám khảo một cuộc thi CLOSED | Học viên sửa bài: bài thơ có 2 dòng (Shift+Enter), 1 chữ nghiêng, 1 chữ đậm; mô tả có danh sách → Lưu (không chọn ảnh mới). Giáo viên chấm: "Positive points" có chữ đậm và danh sách → Lưu. Mở chi tiết bài ở cả 3 vai trò và app mobile | | Lưu được khi không chọn thêm ảnh; bài thơ giữ xuống dòng và định dạng; nhận xét hiện đúng định dạng, mở lại form vẫn giữ; báo cáo / Excel chỉ có chữ thuần; dưới mỗi ô có "n / 2000" hoặc "n / 4000 characters" | T |
| TC-M06-16 | Học viên không còn STUDYING | `admin01` đổi trạng thái học của `student07` thành SUSPENDED; cuộc thi ONGOING; trước đó cho `student02` nộp một bài ở "Colors of Autumn" rồi đổi `student02` thành SUSPENDED | 1. `student07` nộp bài mới 2. `student02` (SUSPENDED, đã có bài ở cuộc thi ONGOING) mở bài → sửa 3. Đổi lại STUDYING, nộp lại | | 1. Bị từ chối "Only students who are currently studying can submit a new entry. Please contact the office." 2. Vẫn xem và sửa được bài cũ 3. Nộp được (BR-04a) | T |
| TC-M06-17 | Ảnh không giữ vị trí chụp | Ảnh JPEG chụp bằng điện thoại (EXIF có GPS) | Nộp ảnh, tải ảnh đã lưu |  | Không còn EXIF/GPS; hình không đổi, chiều xoay đúng | C |

> Bổ sung (không đánh số riêng, gộp vào TC-M06-01 khi chạy): XSS/SQL trong ô thơ/trích dẫn – xem TC-M07-12. Một học viên chỉ được 1 bài/1 cuộc thi (BR-15) – nộp lần 2 phải báo "You have already submitted to this competition. Use Edit instead.".

### M07 – Chấm bài theo tiêu chí – ban giám khảo (12 TC) (cập nhật 11/2026)

| ID | Tiêu đề | Tiền điều kiện | Các bước | Dữ liệu | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC-M07-01 | Giám khảo xem bài cần chấm | Đăng nhập `teacher01`, là giám khảo "City at Night" (CLOSED) | Dashboard → "Grade N left" | | Chỉ thấy cuộc thi mình là giám khảo; ảnh thu nhỏ, tên học viên, ngày nộp; mở bài xem các ảnh, tải ảnh gốc | C |
| TC-M07-02 | Chấm theo tiêu chí | Giám khảo của một cuộc thi CLOSED, bài mình chưa chấm (seed: "City at Night", tiêu chí 40% / 35% / 25%) | Nhập điểm từng tiêu chí 80 / 90 / 70, điểm mạnh → Lưu | | "Evaluation saved."; tổng của giám khảo = Σ điểm × trọng số = 81.00; tiến độ của mình tăng 1; bài **chưa** có kết quả khi giám khảo khác chưa chấm | C |
| TC-M07-03 | Kết quả khi đủ ban | Cuộc thi CLOSED có ban đúng 2 giám khảo (Staff chọn ban trên form cuộc thi); giám khảo 1 tổng 84; ngưỡng BETTER 80, BEST 90 | Giám khảo 2 chấm tổng 91 → Lưu | | Kết quả bài 87.50 – BETTER; thẻ "entries not graded yet" trên dashboard Staff giảm 1 | C |
| TC-M07-04 | Điểm sai / thiếu | Như TC-M07-02 | Bỏ trống một tiêu chí; nhập 101; nhập 80.555 | | Báo lỗi tại đúng dòng tiêu chí; không lưu | C |
| TC-M07-05 | Bài nộp sau hạn không được chấm | Bài "Sunset Bridge" (Hometown Landscapes) của seed; Admin mở lại kết quả cuộc thi này trước (TC-M08-10) | 1. Giám khảo mở bài 2. Gửi điểm thẳng (Postman) 3. Staff mở chi tiết bài | | 1. Không có form chấm, báo "…not graded: the staff disqualify it." 2. Bị từ chối cùng lý do 3. Staff loại bài được | C |
| TC-M07-06 | Giám khảo không loại bài; Staff loại trước khi công bố | Cuộc thi CLOSED, bài chưa chấm | 1. Giám khảo mở form chấm 2. Gửi `disqualified = true` thẳng qua API 3. Staff mở chi tiết bài → "Disqualify this entry", để trống lý do → nhập lý do | "Copied work" | 1. Không có ô "Disqualify" 2. Bị từ chối "Only the staff can disqualify an entry…" 3. Lần đầu báo lỗi; sau đó bài DISQUALIFIED, rời bảng xếp hạng, giám khảo không phải chấm nữa, học viên chưa được báo | C |
| TC-M07-07 | Chấm độc lập | "City at Night": trưởng ban (xem ban ở trang cuộc thi; tùy có tải dữ liệu lưu trữ hay không) đã chấm 3 bài | Một giám khảo khác trong ban mở bài đó | | Thấy trưởng ban "đã chấm" nhưng không thấy điểm/nhận xét của người đó | C |
| TC-M07-08 | Không lộ bài trước hạn nộp | Cuộc thi ONGOING có `teacher01` là giám khảo | `teacher01` mở trực tiếp `/teacher/submissions/{id}`, `/files/submissions/{id}`, API `/api/staff/submissions/{id}` | | 404 cho cả 3 | C |
| TC-M07-09 | Giáo viên ngoài ban giám khảo | Một cuộc thi CLOSED; Staff bỏ một giáo viên khỏi ban (xem ban ở trang cuộc thi – ban của dữ liệu mẫu khác nhau tùy có tải dữ liệu lưu trữ hay không) | Giáo viên đó mở URL bài, ảnh, form chấm của cuộc thi | | 404; dashboard không có cuộc thi đó | C |
| TC-M07-10 | STAFF / STUDENT không chấm được | `staff01`, `student01` | Mở `/teacher/evaluations/{id}`; PUT `/api/staff/submissions/{id}/evaluation` | | 403 Forbidden | C |
| TC-M07-11 | Lọc bài theo xếp loại | Seed có đủ 6 loại | Staff lọc BEST; lọc DISQUALIFIED | | Chỉ hiện bài đúng loại | C |
| TC-M07-12 | XSS / SQL trong ô thơ & nhận xét | `student04` nộp bài với thơ = `<script>alert(1)</script>` và trích dẫn = `'; DROP TABLE Submission; --`; giám khảo nhập nhận xét = `<b>bold</b>` | Giám khảo mở bài; student xem bảng điểm (web và app) | | Không có alert; `<script>` không chạy (hiện dạng chữ đã mã hóa); chuỗi SQL hiện nguyên văn; `<b>` là thẻ được phép nên "bold" hiện **đậm** (BR-50); bảng `submission` vẫn còn; không lỗi 500 | C |

### M08 – Công bố & trao giải tự động (10 TC) (cập nhật 11/2026)

| ID | Tiêu đề | Tiền điều kiện | Các bước | Dữ liệu | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC-M08-01 | Xem trước xếp hạng | Cuộc thi CLOSED, mọi bài đã được cả ban chấm | `staff01` mở chi tiết cuộc thi | | "Ranking preview": hạng, bài, học viên, điểm trung bình, xếp loại, giải dự kiến | C |
| TC-M08-02 | Công bố – tự trao giải | Như trên; giải Nhất (1), Nhì (1) | Nhập nhận xét → "Publish results" | | GRADED; giải trao đúng 2 bài điểm cao nhất; hiện ở trang chủ & "Awards" của học viên; mọi học viên đã nộp nhận thông báo kết quả, người đạt giải nhận thêm "You received an award". Làm lại trên app: nhập nhận xét chung khi công bố | C |
| TC-M08-03 | Đồng điểm đồng giải | Hai bài cùng 92.50, một bài 88.00 | Mở trang cuộc thi (web, app) → Công bố | | Trước khi công bố có cảnh báo "2 entries share place 1…" trên trang và trong hộp xác nhận; chấm xong, sau khi job chạy (10 phút) Staff nhận thông báo "Equal scores: more awards than planned" một lần. Hai bài cùng nhận giải Nhất (đủ giá trị), bài 88 nhận giải Nhì; RPT-03 cộng đủ 2 giải Nhất | C |
| TC-M08-04 | Chưa chấm xong / chưa có ban | Còn bài thiếu phần chấm; cuộc thi không có giám khảo | Bấm công bố | | "N submissions have not been graded by the whole jury yet." / "This competition has no jury yet…" | C |
| TC-M08-05 | Không trao tay | `staff01` | Mở `/staff/awards/new`; gọi API `POST /api/staff/awarding/competitions/{id}/awards` | | Trang 404; API bị từ chối "Awards are given automatically…" | T |
| TC-M08-06 | Thu hồi giải khi vi phạm | Giải đã trao (GRADED) | 1. Mở "Edit issued award": sửa ghi chú → Lưu (làm cả với người nhận không phải bài BEST) 2. Thu hồi không nhập lý do 3. Thu hồi có lý do | | 1. Lưu được; giải và bài nhận giải chỉ xem, không chọn lại được (BR-32) 2. Bị từ chối 3. Giải bị xóa, suất để trống, nhật ký cuộc thi có dòng "Revoked … (lý do)" | C |
| TC-M08-07 | STUDENT xem giải & bảng điểm | Đăng nhập `student05`, bài thuộc cuộc thi GRADED | Bài của tôi → chi tiết; Giải thưởng → chọn cuộc thi | | Thấy bảng điểm (tiêu chí × giám khảo, trung bình, tổng, xếp loại, nhận xét); danh sách người đạt giải; học viên khác mở URL bài này không thấy điểm | T |
| TC-M08-08 | Giải chỉ theo thứ hạng điểm | Cuộc thi CLOSED đã chấm xong; bài cao nhất có điểm thấp (xếp loại NORMAL) | Xem "Ranking preview" → "Publish results" | Bài cao nhất 42.00, bài thứ hai 38.00 | Bài 42.00 nhận giải Nhất, bài 38.00 nhận giải Nhì; xếp loại vẫn NORMAL (BR-30) | T |
| TC-M08-09 | Loại bài sau công bố | Cuộc thi GRADED, bài đang có giải và có đề xuất triển lãm PENDING | 1. Staff (chi tiết bài) hoặc Admin (Published results) bấm "Disqualify", để trống lý do 2. Nhập lý do | "Copied work" | 1. Bị từ chối 2. Bài DISQUALIFIED, giải bị thu hồi (suất trống), bài rời gallery và trang công khai, đề xuất PENDING bị từ chối, học viên được báo, có nhật ký (BR-32) | C |
| TC-M08-10 | Admin mở lại kết quả | Cuộc thi GRADED, có một bài BEST đang có đề xuất triển lãm PENDING và một tranh ACCEPTED (chuẩn bị: học viên có bài BEST đề xuất tranh vào "Saigon Spring Exhibition"; seed có sẵn tranh ACCEPTED ở đó) | 1. `admin01` → Published results → "Reopen results" kèm lý do 2. `teacher01` sửa điểm 3. `staff01` công bố lại | | 1. Cuộc thi về CLOSED, giải bị gỡ, học viên không thấy kết quả, ban giám khảo được báo 2. Sửa được 3. Giải trao lại theo xếp hạng mới; bài đã bị loại sau công bố vẫn DISQUALIFIED; Staff không có nút mở lại (BR-32). Trong lúc mở lại, duyệt đề xuất bị từ chối; bài bị loại khi chấm lại thì các entry PENDING/ACCEPTED thành WITHDRAWN, học viên được báo; chỉ tụt xếp loại thì tranh ở lại (BR-40) | C |

### M09 – Triển lãm & bán tranh (15 TC)

| ID | Tiêu đề | Tiền điều kiện | Các bước | Dữ liệu | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC-M09-01 | Tạo triển lãm | Đăng nhập `staff01` | Triển lãm → Thêm: tên, địa điểm, ngày bắt đầu/kết thúc, mô tả → Lưu | "Hanoi Spring Exhibition" | Lưu thành công; STUDENT thấy trong "Upcoming Exhibitions" | C |
| TC-M09-02 | Gửi tranh BEST đi triển lãm với giá học viên đưa | Bài BEST của `student01` | Chọn bài → Gửi triển lãm → chọn triển lãm → nhập giá học viên đề xuất → Lưu | Giá $200.00 | Tạo `ExhibitionEntry` trạng thái PENDING (Staff thêm từ kho: ACCEPTED), chưa trả tiền. Làm lại trên app: Staff bấm Accept / Reject → duyệt được | C |
| TC-M09-03 | Giá không hợp lệ | Như trên | Nhập giá âm / chữ / để trống | `-5`, `abc` | Báo lỗi; không lưu | T |
| TC-M09-04 | Gửi một tranh tới nhiều triển lãm (BR-43) | Tranh đã gửi triển lãm A; triển lãm B trùng ngày với A, C không trùng | 1. Gửi lại tới A 2. Gửi tới B và C khi A còn PENDING 3. Duyệt ở A 4. Gửi tranh tới một triển lãm khác trùng ngày với A | | 1. Báo "already been sent to this exhibition" 2. Gửi được cả hai 3. Đề xuất ở B thành WITHDRAWN (kèm lý do), ở C vẫn PENDING 4. Bị từ chối vì trùng thời gian | C |
| TC-M09-05 | Đánh dấu ĐÃ BÁN kèm khách hàng | Entry ACCEPTED, triển lãm đã bắt đầu (seed: tranh UNSOLD ở "Young Artists Exhibition" – bán muộn) | Mở entry → "Sold" → nhập giá bán, ngày bán, chọn khách hàng → Lưu | Giá bán $250.00 | `status = SOLD`, `sold_price`, `sold_date`, khách hàng lưu đúng; hiện "Not paid to student"; các entry khác của tranh thành WITHDRAWN. Làm lại trên app: bán với giá có số lẻ ($180.50) dưới giá đề xuất rồi ghi nhận trả tiền → lưu được, đúng $180.50 | C |
| TC-M09-06 | Bán nhưng thiếu giá bán/khách hàng | Entry ACCEPTED (hoặc UNSOLD như TC-M09-05) | "Sold", để trống giá bán → Lưu | | Báo lỗi bắt buộc | C |
| TC-M09-07 | Cập nhật ĐÃ TRẢ TIỀN cho học viên | Entry SOLD, chưa trả | "Paid to student": số tiền = giá bán, ngày trả → Lưu; sau đó đăng nhập `student01` xem "My artworks on show" | | Học viên thấy: giá, đã bán, giá khách trả, **đã được trả tiền** | C |
| TC-M09-08 | Không cho "Paid to student" khi chưa bán | Entry chưa bán | Gọi thẳng `POST /staff/exhibition-entries/{id}/paid` | | Báo lỗi "Not sold yet" | C |
| TC-M09-09 | Xóa entry / hủy giao dịch bán | (a) entry SOLD đã trả; (b) entry SOLD chưa trả; (c) entry ACCEPTED của triển lãm chưa bắt đầu | (a) Staff xóa; Admin "Void a sale" (b) Admin "Void a sale" có lý do (c) Staff xóa, có lý do | | (a) Cả hai bị chặn (b) Entry về ACCEPTED hoặc UNSOLD, học viên được báo, có nhật ký (c) Xóa được, học viên được báo kèm lý do | T |
| TC-M09-10 | Hủy triển lãm | Triển lãm chưa bắt đầu, có tranh PENDING, ACCEPTED, REJECTED; một triển lãm đang diễn ra | 1. Hủy không có lý do 2. Hủy có lý do 3. Sửa triển lãm vừa hủy 4. Hủy triển lãm đang diễn ra | | 1. Bị từ chối 2. CANCELLED; tranh PENDING/ACCEPTED thành WITHDRAWN, REJECTED giữ nguyên, học viên được báo 3. Bị từ chối 4. Bị từ chối (BR-42) | C |
| TC-M09-11 | Không ghi đè thay đổi của người khác | Entry PENDING (seed: đề xuất PENDING ở "Saigon Spring Exhibition", của học viên đã đề xuất); một triển lãm UPCOMING; hai trình duyệt | (a) `staff01` mở trang entry; học viên của đề xuất đó đổi giá; `staff01` bấm Accept (b) Hai Staff cùng mở form sửa triển lãm, cả hai bấm Lưu (c) Hai Staff cùng sửa ghi chú một giải đã trao | | Người thao tác sau trên trang cũ bị từ chối "Someone else changed this record at the same moment. Reload the page and try again."; dữ liệu của người trước còn nguyên; tải lại rồi làm lại thì được (BR-46, BR-52) | C |
| TC-M09-12 | Mời học viên vào triển lãm | `staff02`, triển lãm "Saigon Spring Exhibition"; tranh của cuộc thi đã công bố chưa gửi | 1. Không chọn tranh → gửi 2. Hạn trả lời = ngày bắt đầu → gửi 3. Chọn 2 tranh, nhập lời nhắn → gửi 4. Mở lại form 5. Thu hồi một lời mời | | 1–2. Báo lỗi, giữ dữ liệu đã nhập 3. Hai học viên nhận thông báo và e-mail; lời mời hiện trên trang triển lãm "Waiting for an answer" 4. Hai tranh không còn trong danh sách 5. "Withdrawn", học viên được báo; làm lại trên app (BR-51) | C |
| TC-M09-13 | Học viên trả lời lời mời | `student03` có lời mời tranh "Morning Mist Over the Hills" | 1. Mở từ thông báo (web, app) 2. Đồng ý không nhập giá 3. Đồng ý giá $220 4. Mở lại lời mời 5. Học viên khác mở địa chỉ đó; lời mời khác: từ chối kèm lý do; lời mời quá hạn | | 2. Báo lỗi giá 3. Tranh vào triển lãm ACCEPTED giá $220, Staff đã mời được báo 4. Chỉ xem 5. 404; Staff thấy "Declined" và lý do; quá hạn không trả lời được (BR-51) | C |
| TC-M09-14 | App: Staff thêm tranh và mời học viên | App, staff; triển lãm UPCOMING | Mở triển lãm → Add from the pool; Invite students |  | Hai nút hiện cho đến khi triển lãm bắt đầu; tranh vào triển lãm; lời mời được gửi | C |
| TC-M09-15 | App: dán giá có dấu phẩy | App, form nhập giá | Dán $1,250.50 → gửi | $1,250.50 | Gửi đúng 1250.50 | T |

### M10 – Báo cáo (5 TC)

| ID | Tiêu đề | Tiền điều kiện | Các bước | Dữ liệu | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC-M10-01 | Báo cáo bài BEST theo cuộc thi trong khoảng ngày | Đăng nhập `staff01`; seed có bài BEST rải rác ngày | Báo cáo → chọn cuộc thi "Hometown Landscapes", xếp loại BEST, từ ngày A đến ngày B → Xem | A, B bao quanh 2 trong 3 bài BEST | Hiện đúng 2 bài; tổng số đúng; khớp câu SQL kiểm tra | C |
| TC-M10-02 | Biên khoảng ngày (bao gồm 2 đầu) | Bài nộp đúng ngày A và đúng ngày B | Lọc A→B | | Cả 2 bài nằm trong kết quả (lọc từ 00:00 ngày A đến 23:59:59 ngày B) | C |
| TC-M10-03 | Từ ngày > Đến ngày | | Nhập A sau B | | Báo lỗi khoảng ngày | T |
| TC-M10-04 | Không có dữ liệu | | Chọn khoảng ngày năm 2000 | | Hiện "No data", không lỗi | T |
| TC-M10-05 | Báo cáo bán tranh | Seed 3 tranh đã bán (chạy trên dữ liệu mẫu không có kho lưu trữ) | Báo cáo triển lãm → xem tổng doanh thu, đã trả/chưa trả học viên | | Tổng tiền = tổng soldPrice; số chưa trả khớp seed (1) | T |

### M11 – Tổng quan Staff (thay Manager), nhật ký & phân quyền chung (20 TC) (cập nhật 11/2026)

| ID | Tiêu đề | Tiền điều kiện | Các bước | Dữ liệu | Kết quả mong đợi | Ưu tiên |
|---|---|---|---|---|---|---|
| TC-M11-01 | Staff xem học viên & Team | Đăng nhập `staff01` | Mở Students, Team | | Xem được; **không** có nút Thêm/Sửa/Xóa tài khoản (việc của Admin) | C |
| TC-M11-02 | Dashboard Staff | `staff01` | Mở `/staff`; đổi "This month" / "This year" | | Thẻ "Needs attention", số liệu, so sánh kỳ trước, biểu đồ; bấm cột biểu đồ mở cuộc thi | C |
| TC-M11-03 | Staff xem bảng điểm 1 bức tranh | `staff01` | Mở chi tiết 1 bài đã chấm đủ | | Thấy bảng điểm, xếp loại, nhận xét; không có nút chấm | T |
| TC-M11-04 | Lịch sử cuộc thi | `staff01` sửa ngày kết thúc 1 cuộc thi | Mở mục History của cuộc thi | | Dòng "<tên> (Staff) Edited the competition …" + "End date: cũ → mới" | T |
| TC-M11-05 | TEACHER không vào khu Staff/Admin | `teacher01` | POST `/staff/competitions/{id}/edit`, mở `/admin/staff` | | 403 | C |
| TC-M11-06 | STUDENT truy cập URL của STAFF/TEACHER/ADMIN | `student01` | Mở `/staff/submissions`, `/teacher`, `/admin/staff` | | 403 (trang "You do not have permission to view this page.") cho cả 3 URL; `/manager` → 404 | C |
| TC-M11-09 | Lịch sử đăng nhập tài khoản | Đăng nhập sai 1 lần bằng `teacher01` | `admin01` mở Staff → `teacher01` → tab "Login history" | | Thấy "Signed in", "Signed out", "Sign-in refused" kèm IP | T |
| TC-M11-10 | Nhật ký lọc theo cuộc thi | `admin01` | Audit log → lọc Kind = Grading; bấm "Competition #3" | | Chỉ các dòng chấm bài; sau khi bấm chỉ các dòng của cuộc thi 3 | T |
| TC-M11-07 | GUEST truy cập trang cần đăng nhập | Chưa đăng nhập | Mở `/student/submissions` | | Chuyển về `/login`; sau đăng nhập quay lại đúng trang | C |
| TC-M11-08 | STUDENT xem tranh triển lãm & nhận xét của mình | `student01` | Mở "My results" và "My artworks on show" | | Thấy xếp loại + nhận xét tất cả bài đã nộp; thấy giá, đã bán chưa, đã trả tiền chưa, khách trả bao nhiêu; **chỉ** dữ liệu của chính mình (trang "Best works" thì thấy của mọi người) | C |
| TC-M11-11 | ADMIN xem bài dự thi (chỉ đọc) | `admin01`; một bài của cuộc thi ONGOING và một bài đã công bố | Mở `/admin/submissions/{id}`, tải ảnh; mở `/staff/submissions`, `/teacher/evaluations/{id}`; xem Audit log | | Xem và tải được, bài đã chấm đủ có bảng điểm; không có nút sửa / chấm; khu Staff, Teacher → 403; nhật ký có dòng mở bài của `admin01` (BR-20, BR-48) | T |
| TC-M11-12 | Thông báo | `student01`, `student02` có bài ở cuộc thi sắp công bố; app mobile đã đăng nhập | 1. `staff01` công bố 2. Bấm chuông, mở thông báo, "Mark all as read" 3. Trên app: bấm thông báo | | 1. Mỗi người chỉ có thông báo của mình, đúng bảng BA 4.6c 2. Mở đúng trang; số chưa đọc về 0 3. Mở đúng màn hình, app không lỗi. Chưa cấu hình e-mail / push thì chuông vẫn có (BR-53, BR-54) | T |
| TC-M11-13 | Thông báo của cuộc thi đã xóa | `student02`, có thông báo "New competition" của một cuộc thi chưa có bài | 1. Staff xóa cuộc thi → học viên xem chuông, trang thông báo, app 2. Mở chuông trước, Staff xóa cuộc thi, rồi bấm thông báo đó 3. Mở thông báo cũ của một đề xuất triển lãm đã bị xóa (web, app) 4. Bấm push cũ của cuộc thi đã xóa | | 1. Thông báo của cuộc thi đó không còn, thông báo khác giữ nguyên 2. Về trang thông báo, báo "This notification is no longer available." 3. Đánh dấu đã đọc, báo "This exhibition entry is no longer available.", không ra trang 404 4. Màn hình báo không còn, "Go back" quay lại (BR-11, BR-53) | C |
| TC-M11-14 | CSRF: form giả từ trang khác | Đang đăng nhập | Gửi POST không có mã chống giả mạo |  | 400, dữ liệu không đổi | C |
| TC-M11-15 | Header bảo mật và cookie |  | Xem header của mọi trang; xem cookie đăng nhập |  | Có CSP, nosniff, chặn nhúng khung, Referrer-Policy; cookie đăng nhập là HttpOnly | C |
| TC-M11-16 | JWT giả hoặc sửa |  | Gọi API với token sửa nội dung, chữ ký khác, thuật toán none |  | 401 | C |
| TC-M11-17 | Dò mật khẩu |  | Đăng nhập sai liên tục một tài khoản |  | Bị chặn 15 phút, kể cả khi nhập đúng | C |
| TC-M11-18 | Gửi quá nhiều | Đang đăng nhập | Hơn 30 form có file trong một phút; hơn 600 lần gọi API trong một phút |  | 429; tài khoản khác không bị ảnh hưởng | T |
| TC-M11-19 | Khóa tài khoản khi đang dùng app | App đang đăng nhập | Admin khóa tài khoản hoặc đổi vai trò, học viên đổi mật khẩu |  | Lần gọi API tiếp theo bị 401, app về trang đăng nhập | C |
| TC-M11-20 | Chuyển hướng sau đăng nhập |  | Mở /login?returnUrl=https://evil.example và đăng nhập |  | Không rời khỏi trang web | C |

### Tổng hợp số lượng

| Module | M01 | M02 | M03 | M04 | M05 | M06 | M07 | M08 | M09 | M10 | M11 | **Tổng** |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Số TC | 10 | 11 | 6 | 5 | 19 | 17 | 12 | 10 | 15 | 5 | 20 | **130** |
| Người chạy chính | QA | QA | QA | QA | QA | QA | QA | QA | QA | QA | QA | QA: 130 |

> Kết quả nằm trong `docs/testing/TestCases_FineArts.xlsx`: **Pass** với người test **Auto** là case đã có test tự động chứng minh (cột "Kết quả thực tế" ghi tên test); **Not run** là case còn phần phải thử tay, cột đó ghi rõ còn phần nào.

> Sau khi QA chạy xong một vòng, **người làm chức năng** (BE/FE phụ trách module) chạy lại các TC ưu tiên Cao của module mình để kiểm tra chéo.

### Gợi ý Selenium IDE cho người mới (regression)

1. Cài extension **Selenium IDE** trên Chrome → mở → "Record a new test in a new project" → nhập `http://localhost:5000`.
2. Thực hiện TC (VD: TC-M01-01) bằng tay; Selenium ghi lại các bước. Bấm Stop.
3. Thêm lệnh kiểm tra: chuột phải phần tử → *Selenium IDE → Assert → Text*.
4. Lưu project `FineArts_Regression.side` vào repo thư mục `docs/testing/selenium/`.
5. Đặt tên test trùng ID test case. Trước code freeze, bấm **Run all tests** – ghi kết quả vào Excel.
6. Ưu tiên ghi: TC-M01-01/03/08, TC-M06-01/03/10/13, TC-M07-02/08, TC-M08-02/09/10, TC-M09-05/07/11, TC-M11-06.

---

## 4. Kế hoạch dữ liệu mẫu (seed data)

### 4.1. Tài khoản

| Vai trò | Số lượng | Username | Ghi chú |
|---|---|---|---|
| ADMIN | 1 | `admin01` | |
| STAFF | 2 | `staff01`, `staff02` | Vận hành: tạo cuộc thi, công bố, triển lãm (cập nhật 11/2026) |
| TEACHER | 3 | `teacher01`, `teacher02`, `teacher03` | Giám khảo; mỗi cuộc thi mẫu có ban 2–3 người, có bài đã chấm theo tiêu chí |
| STUDENT | 10 | `student01` … `student10` | `student10` bị khóa (active = 0) để test TC-M01-07 và đã thôi học (DROPPED); `student09` đang bảo lưu (SUSPENDED) nên không nộp bài được (BR-04a); `student07` chưa nộp bài nào |
| **Tổng** | **16** | | (+ học viên của dữ liệu lưu trữ) |

### 4.2. Cuộc thi (ngày tính tương đối so với ngày chạy seed **D**)

> Gợi ý cho BE: viết seed trong `Data/Seed/DbSeeder.cs`, ngày tháng dùng `DateTimeHelper.Today.AddDays(± n)` để trạng thái luôn đúng mỗi khi reset DB.

| # | Tên cuộc thi | startDate | endDate | Trạng thái | Giải thưởng | Bài nộp | Ghi chú |
|---|---|---|---|---|---|---|---|
| 1 | Hometown Landscapes | D-60 | D-30 | GRADED | First, Second, Third | 8 | Đã chấm và công bố (có 1 bài nộp trễ → DISQUALIFIED); 3 bài BEST nhận First, Second, Third theo xếp hạng điểm (trao tự động – BR-30); "Banyan Tree" bị loại sau khi công bố |
| 2 | Wildlife | D-45 | D-15 | GRADED | First, Second, Third, Honorable Mention | 6 | Đã chấm và công bố; đủ 4 hạng giải theo xếp hạng (First, Second: BEST; Third và 1 Honorable Mention: BETTER; 1 Honorable Mention: GOOD) |
| 3 | City at Night | D-25 | D-1 | CLOSED | First, Second | 5 | Trưởng ban đã chấm 3/5 bài, chưa bài nào có kết quả – để demo chấm bài |
| 4 | Colors of Autumn | D-10 | D+10 | ONGOING | First, Second, Third | 6 | Dùng test sửa/xóa bài, xóa cuộc thi bị chặn; mô tả có logo nhà tài trợ (BR-50) |
| 5 | Deadline Today | D-7 | **D** | ONGOING | First | 2 | Test biên nộp đúng ngày end date |
| 6 | Lunar New Year 2027 | D+5 | D+30 | UPCOMING | First, Second, Third | 0 | Đã công bố nên hiện đầy đủ mô tả, thể lệ, giải (BR-29) |
| 7 | Family Portrait | D+15 | D+45 | UPCOMING | First | 0 | Test xóa cuộc thi chưa có bài; đã công bố nên hiện đầy đủ (BR-29) |

**Tổng bài nộp: 27** (thêm 1 bài trễ hạn đã nằm trong cuộc thi #1). Xếp loại phân bố cho cuộc thi #1–#2 (14 bài): BEST 5, BETTER 4, GOOD 1, MODERATE 1, NORMAL 1, DISQUALIFIED 2 (1 nộp trễ, 1 bị loại sau công bố) – giải trao tự động theo xếp hạng điểm, không cần BEST (BR-30). `student07` không nộp bài nào; `student01` chưa nộp "Colors of Autumn" (để chạy TC-M06-01).

**Timeline:** mọi cuộc thi mẫu có đủ sáu mốc (BR-29): công bố trước ngày mở 14 ngày (muộn nhất là D), bắt đầu chấm ngày sau hạn nộp, kết thúc chấm 30 ngày sau hạn nộp (cuộc thi đã công bố: ngày trước khi công bố), công bố kết quả ngày sau đó, và mốc tự đặt "Award ceremony".

### 4.3. Triển lãm & bán tranh

| Triển lãm | Thời gian | Entry | Đã bán | Đã trả học viên |
|---|---|---|---|---|
| Young Artists Exhibition (Hanoi) | D-20 → D-5 (đã diễn ra) | 5 | 3 | 2 (1 chưa trả – test TC-M09-07) |
| Saigon Spring Exhibition | D+20 → D+27 (sắp tới) | 3 | 0 | 0 |
| Open Air Art Week (Da Nang) | D+12 → D+16 (**đã hủy**) | 2 (WITHDRAWN) | 0 | 0 |
| **Customer** | 3 khách hàng (tên/SĐT/email giả, VD `khachhang1@example.com`) | | | |

> Chi tiết: triển lãm Hanoi gồm 5 tranh (BEST/BETTER) của cuộc thi #1 (3 SOLD – tranh của `student01` chưa trả tiền, 2 UNSOLD); triển lãm Saigon gồm 3 tranh của cuộc thi #2 (2 ACCEPTED, 1 PENDING), mô tả có logo nhà tài trợ; triển lãm Da Nang bị hủy nên 2 tranh của nó (2 tranh UNSOLD ở Hanoi) là WITHDRAWN. `student03` có lời mời đang chờ cho tranh "Morning Mist Over the Hills" ở triển lãm Saigon (BR-51). Ba bài dự thi có 3 ảnh: bài đầu của cuộc thi #1, #3, #4. Bài BEST của `student01` ở cuộc thi #2 chưa gửi triển lãm nào – dùng cho TC-M09-02.

### 4.4. Ảnh mẫu & bản quyền

- Có **33 ảnh JPG** (27 bài nộp + dự phòng), kích thước 800–1600 px, ≤ 1 MB/ảnh. Đặt trong `database/seed-images/` và copy sang `uploads/` khi seed. Tên file phải trùng tên trong `Data/Seed/DbSeeder.SampleData.cs` (ví dụ `river-of-my-childhood.jpg`).
- **Kho tranh cũ (tùy chọn)**: chạy `database/seed-images/nga/fetch-images.ps1` để tải ~1.500 tranh CC0 của National Gallery of Art; lần chạy sau seeder thêm 25 cuộc thi đã công bố của hai năm trước cùng 80 học viên cũ (`Data/Seed/DbSeeder.Archive.cs`). Không tải thì bước này được bỏ qua. Các số ở mục 4.2–4.3 là của 7 cuộc thi mẫu, không tính kho này.
- **Khi chưa có ảnh**: seeder tự vẽ ảnh trừu tượng theo chủ đề cuộc thi bằng SkiaSharp (`Data/Seed/SampleArtwork.cs`) – không vướng bản quyền. Có ảnh thật trong `database/seed-images/` thì seeder dùng ảnh thật.
- Nguồn ưu tiên (theo thứ tự):
  1. **Tự vẽ/tự tạo** (vẽ tay chụp lại, vẽ bằng Paint/Krita/Canva bản free) – an toàn nhất.
  2. **Unsplash** (unsplash.com/license), **Pexels** (pexels.com/license), **Pixabay** – giấy phép free, cho phép dùng không cần xin phép.
- **Bắt buộc ghi nguồn**: file `database/seed-images/CREDITS.txt` theo mẫu: `fileName | nguồn | tác giả | link | giấy phép`. Đưa đoạn "Nguồn ảnh" vào User Guide.
- KHÔNG dùng ảnh lấy từ Google Images, Pinterest, tranh của họa sĩ nổi tiếng còn bản quyền, ảnh có logo/thương hiệu, ảnh có khuôn mặt người thật dễ nhận diện.
- Thơ/trích dẫn mẫu: **tiếng Anh**, tự viết (2–4 câu) hoặc trích tác phẩm đã thuộc phạm vi công cộng (ví dụ William Blake, Emily Dickinson) – ghi tên tác giả. Thêm 2–3 bài có thơ tiếng Việt có dấu để kiểm tra lưu & hiển thị Unicode.
- Tên người mẫu: tiếng Việt **không dấu** (ví dụ Nguyen Minh Khoa); tên cuộc thi, giải, lớp, khóa học, triển lãm: tiếng Anh.

### 4.5. Danh sách tài khoản test (đưa vào README.txt & Installation Guide)

| Vai trò | Username | Mật khẩu | Dùng để demo |
|---|---|---|---|
| ADMIN | `admin01` | `Admin@123` | Quản lý nhân viên, học viên |
| STAFF | `staff01` | `Staff@123` | Cuộc thi (giải, ban giám khảo, tiêu chí), công bố kết quả, triển lãm, dashboard, báo cáo (gồm phần Manager cũ) |
| STAFF | `staff02` | `Staff@123` | |
| TEACHER | `teacher01` | `Teacher@123` | Giám khảo: chấm bài theo tiêu chí |
| TEACHER | `teacher02`, `teacher03` | `Teacher@123` | Giám khảo |
| STUDENT | `student01` | `Student@123` | Nộp/sửa bài, xem kết quả, tranh triển lãm |
| STUDENT | `student02` … `student08` | `Student@123` | |
| STUDENT (bảo lưu) | `student09` | `Student@123` | Đăng nhập được, không nộp bài được (BR-04a) |
| STUDENT (bị khóa) | `student10` | `Student@123` | Test tài khoản bị khóa |
| SQL Server | Windows Authentication (mặc định trong `appsettings.json`); nếu dùng tài khoản SQL thì đặt bằng User Secrets – ghi lại trong README | – | Kết nối DB |

> Đây là mật khẩu **test** chỉ dùng cho bản nộp bài; mật khẩu lưu trong DB dạng BCrypt (seed mã hóa bằng `BCrypt.Net.BCrypt.HashPassword` trong `Data/Seed/DbSeeder.Accounts.cs`).

---

## 5. Unit Testing Check List & Final Check List

### 5.1. Unit Testing Check List (tài liệu nộp – BE1/BE2 điền, QA trình bày)

Mẫu bảng cho tài liệu Word:

| STT | Lớp / Phương thức | Mô tả kiểm tra | Dữ liệu vào | Kết quả mong đợi | Kết quả | Người test | Ngày |
|---|---|---|---|---|---|---|---|

Checklist nội dung tối thiểu:

**A. Unit test (xUnit + Moq)**
- [ ] `SubmissionService.CreateAsync` – từ chối khi hôm nay > endDate
- [ ] `SubmissionService.CreateAsync` – chấp nhận khi hôm nay = endDate
- [ ] `SubmissionService.CreateAsync` – từ chối khi cuộc thi UPCOMING
- [ ] `SubmissionService.UpdateAsync/DeleteAsync` – từ chối khi quá hạn
- [ ] `SubmissionService.UpdateAsync/DeleteAsync` – từ chối khi không phải chủ bài (IDOR)
- [ ] `ImageValidator` / `FileStorageService.SaveSubmissionImageAsync` – chỉ chấp nhận JPG/PNG/WebP thật (đuôi + content-type + magic bytes + giải mã)
- [ ] `FileStorageService.SaveSubmissionImageAsync` – từ chối file rỗng / > 10 MB; `SubmissionService` – 1 đến 5 ảnh, ảnh đại diện
- [ ] `EvaluationService` – chỉ giám khảo, điểm 0–100, đủ tiêu chí, loại bài cần lý do, kết quả khi đủ ban, bảng điểm đúng người xem
- [ ] `GradingMath` / `CompetitionResultService` – trung bình, ngưỡng, xếp hạng đồng hạng, trao giải (vượt số suất khi đồng điểm), không làm tròn trước khi so
- [ ] `CompetitionService` – ban giám khảo, trưởng ban phải thuộc ban và bắt buộc khi từ 2 giám khảo, tổng trọng số 100%, khóa tiêu chí khi đã chấm; `CriterionWeights` – chia đều % để trống, tổng đúng 100
- [ ] `FileStorageService.SaveSubmissionImageAsync` – tên lưu là Guid, đường dẫn chuẩn hóa nằm trong `uploads/`
- [ ] `FileStorageService.Delete` – xóa file cũ khi thay ảnh
- [ ] `CompetitionStatusResolver.Resolve` – trả đúng UPCOMING/ONGOING/CLOSED (3 test biên)
- [ ] `CompetitionService.DeleteAsync` – ném lỗi khi đã có Submission
- [ ] `CompetitionService.CreateAsync` / `UpdateAsync` – endDate < startDate bị từ chối
- [ ] `EvaluationService.SaveAsync` – bài nộp trễ chỉ được loại (DISQUALIFIED)
- [ ] `CompetitionResultService.PublishAsync` / `AwardIssuedService` – trao tự động theo xếp hạng, bài DISQUALIFIED không nhận giải, điểm thấp vẫn nhận giải theo thứ hạng, trao tay bị từ chối, thu hồi chỉ sau công bố và bắt buộc lý do
- [ ] `ExhibitionEntryRules` – nhiều đề xuất cùng lúc, chặn trùng thời gian, duyệt / bán thì rút entry khác; `ExhibitionService.CancelAsync`; `VoidSaleAsync`
- [ ] `CompetitionSchedule` / `ScheduleService` – sáu mốc cố định bắt buộc và thứ tự, gợi ý cho cuộc thi cũ, ẩn trước ngày công bố, khoảng chấm bài, nhắc, tự công bố, mở lại gỡ mốc
- [ ] `NotificationService` – đúng người nhận, đúng kênh, lỗi e-mail / push không làm hỏng thao tác (BR-53)
- [ ] `ExhibitionEntryService.MarkSoldAsync` – bắt buộc soldPrice > 0 và Customer
- [ ] `ExhibitionEntryService.MarkPaidAsync` – chặn khi chưa bán
- [ ] `CompetitionReportService` – RPT-01 bao gồm 2 đầu khoảng ngày
- [ ] `ResultCorrectionService` – loại bài sau công bố, mở lại kết quả (bắt buộc lý do, thu hồi giải, báo người liên quan)
- [ ] `RowVersion` – sửa trên bản đã cũ bị từ chối (triển lãm, giá tranh, duyệt / bán / trả, giải đã trao, phần chấm) (BR-52)
- [ ] `AuthService` / phiên đăng nhập – khóa, đổi role, đổi mật khẩu chấm dứt phiên; chặn sau 5 lần sai (BR-05)
- [ ] `StaffService.CreateAsync` / `StudentService.CreateAsync` – trùng username bị từ chối; mật khẩu được mã hóa BCrypt

**B. Kiểm tra mức màn hình/đơn vị giao diện (QA)**
- [ ] Mỗi form: trường bắt buộc có dấu `*` và thông báo lỗi bằng **tiếng Anh** thống nhất
- [ ] Mỗi form: nhập sai không làm mất dữ liệu đã gõ
- [ ] Mỗi danh sách: phân trang, tìm kiếm, "No results found"
- [ ] Mỗi nút Xóa: có hộp thoại xác nhận
- [ ] Mỗi trang: tiêu đề đúng, menu đúng vai trò
- [ ] Ảnh hiển thị đúng, có ảnh thay thế khi file bị thiếu
- [ ] Kết quả `dotnet test`: tất cả xanh – chụp màn hình đính kèm

### 5.2. Final Check List (trước khi nộp – Day 27, 2 người ký)

**Mã nguồn**
- [ ] Code freeze Day 24 đã tuân thủ; chỉ sửa bug Critical/High sau đó
- [ ] Mọi class/method/khối code có comment (yêu cầu spec: *every code block must have comments*)
- [ ] Không còn code chết, `Console.WriteLine` debug, TODO chưa xử lý
- [ ] `dotnet build -c Release` thành công; `dotnet test` xanh
- [ ] Không có mật khẩu cá nhân thật trong code; chỉ tài khoản test

**Chức năng**
- [ ] 113/113 test case đã chạy; ≥ 95% Pass; 0 bug Critical/High mở
- [ ] Đã chạy UAT theo 5 vai trò (ADMIN, STAFF, TEACHER, STUDENT, GUEST)
- [ ] Regression Selenium chạy lại sau lần sửa cuối

**Cơ sở dữ liệu**
- [ ] File `.bak` restore được trên máy khác
- [ ] Script `.sql` (schema + seed) chạy được trên DB trống
- [ ] Ảnh seed có trong ZIP và khớp đường dẫn trong DB

**Tài liệu**
- [ ] Đủ 13 tài liệu bắt buộc + User Guide + Installation Guide (mục 6)
- [ ] Báo cáo dự án có synopsis, code, documentation; mục lục cập nhật số trang
- [ ] Ảnh chụp màn hình rõ nét, có chú thích
- [ ] Đã xuất PDF + giữ bản .docx

**Đóng gói**
- [ ] Cấu trúc ZIP đúng mục 8.1; tên ZIP đúng quy tắc
- [ ] README.txt có tài khoản đăng nhập & các bước chạy
- [ ] Phiếu phản hồi (Feedback form) đã điền
- [ ] Đã giải nén & cài lại thành công trên **máy sạch**
- [ ] Kiểm tra chéo bởi 2 người (mục 8.3) – ký tên & ngày

---

## 6. Kế hoạch tài liệu

### 6.1. Nguyên tắc chung

- Công cụ: **Microsoft Word / WPS Writer** (file .docx, xuất thêm PDF), **draw.io (diagrams.net)** cho ERD/flowchart/sơ đồ, **Excel** cho Task Sheet & test case, Snipping Tool cho ảnh màn hình.
- Định dạng thống nhất: font Times New Roman 13 (hoặc Calibri 12), heading dùng Style Heading 1/2/3 (để tạo mục lục tự động), lề 2.5 cm, đánh số trang, header ghi "Institute of Fine Arts – eProject".
- Ngôn ngữ: bản nộp bằng **tiếng Anh** (team nước ngoài chấm); nháp viết tiếng Việt, dịch sang tiếng Anh khi chốt (Day 25–27). Ảnh chụp màn hình lấy từ giao diện tiếng Anh. Thuật ngữ vai trò/thực thể giữ nguyên tiếng Anh như mục quy ước.
- Tất cả tài liệu lưu trong repo thư mục `docs/` (nháp) → bản cuối ghép thành **Project Report** (có Synopsis + toàn bộ tài liệu + phụ lục code chính).
- Quy trình: **người được giao viết nháp → người review góp ý (comment trong Word) → người viết sửa → QA ghép vào Project Report**.

### 6.2. Bảng phân công & hạn

| # | Tài liệu | Nội dung cần có (dàn ý) | Viết nháp | Review | Hạn nháp | Hạn chốt | Công cụ |
|---|---|---|---|---|---|---|---|
| 1 | **Certificate of Completion** | Tên dự án, tên nhóm/khóa/nhóm, thành viên + mã HV, giảng viên hướng dẫn, ngày, chữ ký (theo mẫu trung tâm) | QA | BE1 | Day 25 | Day 26 | Word |
| 2 | **Table of Contents** | Mục lục tự động (References → Table of Contents), cập nhật cuối cùng | QA | BE1 | Day 26 | Day 27 | Word |
| 3 | **Problem Definition** | 1. Giới thiệu khách hàng 2. Hiện trạng (quản lý giấy tờ, khó tra cứu) 3. Vấn đề cần giải quyết 4. Giải pháp đề xuất (website) 5. Phạm vi (trong/ngoài phạm vi) 6. Đối tượng người dùng (5 vai trò) | BE2 | BE1 | Day 2 | Day 3 | Word |
| 4 | **Customer Requirement Specification (CRS)** | 1. Mục đích 2. Mô tả vai trò 3. Yêu cầu chức năng theo module M01–M11, M17, M21 (bảng: mã YC, mô tả, vai trò, ưu tiên) 4. Yêu cầu phi chức năng (bảo mật, hiệu năng, upload JPG/PNG/WebP, 1–5 ảnh mỗi bài, ≤ 10 MB và ≤ 40 megapixel mỗi ảnh, trình duyệt) 5. Yêu cầu tài chính (giá giải, giá học viên, giá bán) 6. Sơ đồ Use Case 7. Ràng buộc & giả định | BE2 | BE1 | Day 3 | Day 4 | Word + draw.io |
| 5 | **Project Plan** | 1. Mục tiêu 2. Thành viên & vai trò 3. Mốc (Sprint 1–3 xong chức năng Day 17, review & chỉnh sửa Day 18–23, code freeze Day 24, nộp Day 28) 4. Gantt chart 5. Rủi ro & phương án 6. Công cụ & môi trường 7. Lịch status report (Day 7 và Day 25) | QA | BE1 | Day 2 | Day 3 | Word + Excel (Gantt) |
| 6 | **E-R Diagrams** | 1. ERD mức khái niệm (các thực thể chính) 1b. danh sách đủ **24 bảng** (file 02 mục 6.2) 2. ERD vật lý (bảng, PK/FK, kiểu dữ liệu) 3. Từ điển dữ liệu (bảng: cột, kiểu, null, mô tả) 4. Giải thích quan hệ (1-n, 1-1) | BE2 (vẽ theo schema đã có) | BE1 | Day 4 | Day 6 (cập nhật lại Day 24 nếu đổi) | draw.io + Word |
| 7 | **Algorithms** | Xem mục 7: pseudo-code + flowchart 5 thuật toán chính | BE1 (pseudo-code) + QA (vẽ flowchart) | BE1 | Day 13 | Day 16 | draw.io + Word |
| 8 | **GUI Standards Document** | 1. Bảng màu, font, logo 2. Bố cục chung (header/menu/footer) 3. Quy chuẩn nút (màu theo hành động: Lưu = primary, Xóa = danger) 4. Quy chuẩn form (nhãn, `*`, thông báo lỗi) 5. Bảng/phân trang 6. Thông báo (alert success/error) 7. Responsive Bootstrap 5 | FE1 | FE2 | Day 4 | Day 6 | Word |
| 9 | **Interface Design Document** | Mỗi màn hình: tên, vai trò truy cập, URL, ảnh chụp/wireframe, mô tả các trường & nút, điều hướng; sơ đồ sitemap theo vai trò | FE2 (QA chụp màn hình) | FE1 | Day 9 (wireframe) | Day 25 (ảnh thật) | Word + draw.io |
| 10 | **Task Sheet** | Bảng: STT, công việc, module, người làm, ngày bắt đầu, ngày kết thúc dự kiến/thực tế, trạng thái, ghi chú – lấy từ `docs/Phan_cong_task.xlsx`, cập nhật cuối mỗi sprint | QA (xuất từ Phan_cong_task.xlsx) | BE1 | Day 2 (tạo) | Cập nhật Day 5, 11, 17, chốt Day 27 | Excel |
| 11 | **Project Review and Monitoring Report** | Mỗi kỳ: tiến độ % theo module, việc đã xong, việc đang làm, khó khăn & cách xử lý, kế hoạch kỳ tới, minh chứng (ảnh, script) – dùng làm nội dung 2 email STATUS | QA (số liệu từ Kanban & Phan_cong_task.xlsx) | BE1 | Day 7 (kỳ 1), Day 24 (kỳ 2) | Day 7, Day 25 | Word |
| 12 | **Unit Testing Check List** | Mục 5.1 + kết quả `dotnet test` + bảng tổng hợp test case Pass/Fail | QA (trình bày) + BE1, BE2 (unit test) | BE1 | Day 19 | Day 24 | Word + Excel |
| 13 | **Final Check List** | Mục 5.2, tick & ký | QA | BE1 | Day 26 | Day 27 | Word |
| 14 | **User Guide (Hướng dẫn sử dụng)** | 1. Giới thiệu 2. Đăng nhập/đăng xuất 3. Hướng dẫn theo vai trò (GUEST, STUDENT, STAFF, TEACHER, ADMIN) – mỗi chức năng: mục đích, các bước, ảnh chụp 4. Câu hỏi thường gặp & lỗi thường gặp 5. Nguồn ảnh | FE1 (GUEST, STUDENT, STAFF) + FE2 (ADMIN, TEACHER) | QA (làm thử theo hướng dẫn) | Day 18 | Day 25 | Word |
| 15 | **Installation Guide (Hướng dẫn cài đặt)** | 1. Yêu cầu hệ thống (.NET 10 SDK, SQL Server, SSMS) 2. Restore DB từ `.bak` hoặc chạy `.sql` 3. Cấu hình `appsettings.json` (chuỗi kết nối) 4. Copy thư mục ảnh `uploads/` 5. Chạy ứng dụng (`dotnet run --project src/InstituteOfFineArts.Web`, hoặc bản publish `dotnet InstituteOfFineArts.Web.dll`) 6. Truy cập `http://localhost:5000` 7. **Bảng tài khoản đăng nhập** (mục 4.5) 8. **Tùy chọn** (không cần để chạy và demo): e-mail (SMTP) và push Firebase – cách cấu hình bằng User Secrets; không cấu hình thì hệ thống vẫn chạy đủ. **Bản publish (Production) bắt buộc đặt `Email:AppBaseUrl`** (địa chỉ trang, thiếu thì không khởi động) và không tự chạy migration / dữ liệu mẫu 9. Lỗi thường gặp (cổng 5000 bận, TCP/IP SQL Server chưa bật, sai mật khẩu `sa`) | BE2 | QA (cài thử trên máy sạch) | Day 24 | Day 26 (sau test máy sạch) | Word |
| — | **Project Report (bản ghép)** | Bìa → Certificate → Mục lục → **Synopsis** (1–2 trang) → tài liệu 3–13 → User Guide → Installation Guide → Phụ lục: code chính có comment | QA | BE1 | Day 26 | **Day 27** | Word → PDF |

> Ghi nhớ yêu cầu spec: *mọi khối code phải có comment; phải giải thích logic chương trình; báo cáo hoàn chỉnh gồm synopsis, mã nguồn và tài liệu.* BE1, BE2, FE1, FE2 tự rà comment code Day 18–24; QA kiểm tra ngẫu nhiên 10 file (có XML comment `///` cho class/method public không) và ghi vào Final Check List.

### 6.3. Hướng dẫn chụp ảnh màn hình (cho QA)

1. Dùng dữ liệu seed đẹp (không có chữ "test", "asdf").
2. Trình duyệt 100% zoom, cửa sổ 1366×768 hoặc 1920×1080, ẩn bookmark bar.
3. Đặt tên: `Mxx_<vai trò>_<màn hình>.png` (VD `M06_STUDENT_nop_bai.png`), lưu vào `docs/screenshots/Mxx/`.
4. Chèn vào Word kèm chú thích "Hình x: …" (References → Insert Caption).

---

## 7. Gợi ý tài liệu "Algorithms"

Cấu trúc mỗi thuật toán: **(1) Mục đích · (2) Đầu vào / Đầu ra · (3) Pseudo-code · (4) Flowchart (draw.io) · (5) Vị trí trong code (class/method)**.

### 7.1. Tính trạng thái cuộc thi

```
FUNCTION getStatus(competition, today)
    // Đầu vào: startDate, endDate của cuộc thi; ngày hiện tại
    IF today < competition.startDate THEN RETURN "UPCOMING"
    ELSE IF today <= competition.endDate THEN RETURN "ONGOING"   // ngày end date vẫn còn hạn
    ELSE RETURN "CLOSED"   // GRADED chỉ đặt khi công bố (Staff hoặc tự động theo mốc Results announcement)
END FUNCTION
```
Vị trí: `CompetitionStatusResolver.Resolve()`.

### 7.2. Kiểm tra hạn nộp (nộp / sửa / xóa bài)

```
FUNCTION canModifySubmission(student, competition, submission?, now)
    status ← getStatus(competition, now.date)
    IF status = "UPCOMING" THEN THROW "The competition has not started yet"
    IF status <> "ONGOING" THEN THROW "The submission deadline has passed."
    IF submission ≠ null AND submission.student ≠ student THEN THROW NotFound       // chống IDOR: trả 404
    IF submission = null AND student.status ≠ STUDYING THEN THROW "Only students who are currently studying can submit a new entry..."   // BR-04a
    RETURN true
END FUNCTION
```
Vị trí: `SubmissionService.CreateAsync/UpdateAsync/DeleteAsync()` – gọi **ở server**, không chỉ ẩn nút ở giao diện.

### 7.3. Upload file an toàn (File I/O)

```
FUNCTION storeImage(multipartFile)
    IF file is empty THEN THROW "Please choose an image"
    IF file.size > 10 MB THEN THROW "Images must be 10 MB or smaller"
    ext ← lowercase(extension(file.originalName))
    format ← format of ext in {jpg/jpeg → JPEG, png → PNG, webp → WEBP}   ELSE THROW "Only JPG, PNG or WebP images are allowed"
    IF file.contentType NOT IN contentTypes(format) THEN THROW "Only JPG, PNG or WebP images are allowed"
    IF magicBytes(file) ≠ magicBytes(format) THEN THROW "The file is not a valid JPG, PNG or WebP image"
    IF decode(file).format ≠ format THEN THROW "The file is not a valid JPG, PNG or WebP image"
    newName ← Guid.NewGuid() + extension(format)        // bỏ hoàn toàn tên gốc → chống path traversal & ký tự lạ
    target ← normalize(uploadDir / newName)
    IF target NOT startsWith uploadDir THEN THROW "Invalid file path"
    copy(file → target)                          // FileStream + IFormFile.CopyToAsync
    RETURN newName                               // lưu tên này vào Submission.imagePath
END FUNCTION

FUNCTION replaceImage(entry, oldName, newFile)          // BR-18: file mới → lưu DB → mới xóa file cũ
    newName ← storeImage(newFile)
    TRY
        entry.imagePath ← newName;  SAVE entry
    CATCH
        delete(uploadDir / newName)                      // DB lỗi: bỏ file mới, file cũ còn nguyên
        RETHROW
    delete(uploadDir / oldName) IF exists
END FUNCTION
```
Vị trí: `ImageValidator`, `FileStorageService`, `SubmissionService.UpdateAsync()`.

### 7.4. Chấm theo tiêu chí, xếp loại, trao giải, chọn bài gửi triển lãm

```
FUNCTION judgeTotal(scores, weights)                     // một giám khảo: điểm 0–100 từng tiêu chí, tổng trọng số 100%
    RETURN Σ (score[i] × weight[i]) / 100
END FUNCTION

FUNCTION entryResult(entry, jury, thresholds)            // BR-22, BR-27, BR-28
    IF not every judge graded entry THEN RETURN none     // chưa có kết quả (xét trước)
    IF any judge of the jury disqualified entry THEN RETURN "DISQUALIFIED" (lý do: gộp lý do của các giám khảo đó)
    average ← mean of judgeTotal of every judge          // decimal đủ độ chính xác, KHÔNG làm tròn
    RETURN rating of the highest threshold ≤ average     // 90 BEST, 80 BETTER, 65 GOOD, 50 MODERATE, còn lại NORMAL
END FUNCTION

FUNCTION publish(competition)                            // trong một transaction, khóa dòng cuộc thi (BR-08)
    REQUIRE CLOSED, có ban giám khảo, mọi bài đã được mọi giám khảo chấm
    ranked ← entries not DISQUALIFIED ORDER BY average DESC, hạng kiểu "dense" (đồng điểm đồng hạng)
    place ← 1
    FOR EACH award ORDER BY award.rank                   // BR-30, BR-31
        given ← 0
        WHILE given < award.quantity AND place exists
            group ← entries of rank place
            give award to every entry of group           // không tách nhóm đồng hạng, có thể vượt quantity
            given ← given + size(group);  place ← place + 1
    competition.status ← GRADED;  thông báo cho học viên
END FUNCTION

FUNCTION listCandidatesForExhibition(exhibition)         // BR-40, BR-43
    RETURN submissions WHERE competition GRADED AND rating IN {"BEST", "BETTER"}
                       AND không có entry SOLD
                       AND chưa từng gửi tới exhibition này
                       AND không có entry ACCEPTED ở triển lãm trùng ngày với exhibition
END FUNCTION
```
Vị trí: `GradingMath`, `JuryResults`, `CompetitionResultService.PublishAsync()`, `ExhibitionEntryRules`.

### 7.5. Duyệt, bán tranh & trả tiền học viên

```
FUNCTION accept(entry)                                   // khóa dòng bài dự thi trước khi đọc
    REQUIRE entry PENDING AND exhibition UPCOMING
    REQUIRE tranh chưa SOLD AND không ACCEPTED ở triển lãm trùng ngày
    entry.status ← ACCEPTED
    other PENDING entries of the painting, exhibition overlaps → WITHDRAWN (kèm lý do)
    SAVE; báo học viên
END FUNCTION

FUNCTION markSold(entry, soldPrice, soldDate, customer)
    REQUIRE entry ACCEPTED (hoặc UNSOLD – bán muộn) AND exhibition đã bắt đầu
    IF soldPrice ≤ 0 OR customer missing THEN THROW
    IF soldDate ngoài khoảng ngày triển lãm OR soldDate > today THEN THROW
    entry ← SOLD, soldPrice, soldDate, customer
    other PENDING / ACCEPTED entries of the painting → WITHDRAWN
    SAVE; báo học viên
END FUNCTION

FUNCTION markPaidToStudent(entry, amount, paidDate)
    REQUIRE entry SOLD AND chưa trả
    IF amount ≠ entry.soldPrice OR paidDate < soldDate THEN THROW     // trả đủ một lần (BR-45)
    entry.paidToStudent ← true; paidAmount; paidDate;  SAVE; báo học viên
END FUNCTION

FUNCTION voidSale(entry, reason)                         // chỉ ADMIN
    REQUIRE entry SOLD AND chưa trả AND reason ≠ ""
    entry.status ← exhibition đã kết thúc ? UNSOLD : ACCEPTED;  xóa giá bán, ngày bán, khách mua
    SAVE; ghi nhật ký; báo học viên
END FUNCTION
```
Vị trí: `ExhibitionEntryService`, `ExhibitionEntryRules`.

### 7.6. (Phụ) Báo cáo theo khoảng ngày

```
FUNCTION reportBest(competitionId, fromDate, toDate, grade = "BEST")
    IF fromDate > toDate THEN THROW "Invalid date range"
    RETURN submissions WHERE competition = competitionId
                       AND submittedAt >= fromDate 00:00:00
                       AND submittedAt <  (toDate + 1 day) 00:00:00     // bao gồm trọn ngày cuối
                       AND evaluation.grade = grade
END FUNCTION
```

---

## 8. Đóng gói & nộp bài

### 8.1. Cấu trúc thư mục ZIP chuẩn

```
<Batch>_<Group>_InstituteOfFineArts/
├── README.txt                      ← đọc đầu tiên: giới thiệu, yêu cầu, các bước chạy, TÀI KHOẢN ĐĂNG NHẬP, tài khoản DB
├── SourceCode/
│   └── institute-of-fine-arts/     ← solution .NET (.sln, src/, tests/) + mobile/ (app Flutter) – KHÔNG kèm bin/, obj/, .vs/, mobile/build/
│       └── src/InstituteOfFineArts.Web/uploads/   ← ảnh seed (để app hiển thị ngay sau khi chạy)
├── Database/
│   ├── IFA_DB.bak              ← bản backup SQL Server
│   ├── 01_schema.sql               ← tạo bảng
│   ├── 02_seed_data.sql            ← dữ liệu mẫu
│   └── seed-images/ + CREDITS.txt  ← ảnh mẫu & nguồn ảnh
├── Documentation/
│   ├── ProjectReport_InstituteOfFineArts.pdf   ← bản ghép đầy đủ (có Synopsis)
│   ├── ProjectReport_InstituteOfFineArts.docx
│   ├── 01_CertificateOfCompletion.docx … 13_FinalCheckList.docx
│   ├── UserGuide.pdf
│   ├── InstallationGuide.pdf
│   ├── ERD.drawio (+ .png)
│   └── TestCases_FineArts.xlsx, Phan_cong_task.xlsx
├── Screenshots/                    ← ảnh màn hình theo vai trò (Mxx_ROLE_screen.png)
└── Feedback/
    └── eProject_Feedback_Form.xls  ← phiếu phản hồi (mẫu .xls) đã điền
```

### 8.2. Quy tắc đặt tên ZIP

- Mẫu: **`<Batch>_<Group>_<ProjectTitle>.zip`** – không dấu, không khoảng trắng.
- Ví dụ: `T1.2409.E1_Group3_InstituteOfFineArts.zip` (thay bằng mã khóa và số nhóm thật của lớp).
- Dung lượng: cố gắng < 100 MB (nén ảnh seed; dùng dữ liệu mẫu không có kho lưu trữ).
- **Không đưa vào ZIP:** `bin/`, `obj/`, `.vs/`, `mobile/build/`, `.env`, `App_Data/` (khóa JWT), `mail-pickup/`, `logs/`, `.claude/`, `.impeccable/`, `PRODUCT.md`, `DESIGN.md`, `skills-lock.json`, `*.csproj.user`, các file `.bak` cũ trong `database/backups/` (chỉ giữ `IFA_DB.bak`), `google-services.json`, file khóa Firebase.

### 8.3. Checklist kiểm tra chéo 2 người (Day 27)

Người A (QA) đóng gói, người B (FE2) kiểm tra **trên máy khác**; sau đó đổi vai với Documentation.

| # | Mục kiểm tra | Người A | Người B |
|---|---|---|---|
| 1 | Tên ZIP đúng quy tắc | [ ] | [ ] |
| 2 | Giải nén không lỗi, đủ 5 thư mục + README.txt | [ ] | [ ] |
| 3 | README có tài khoản 4 vai trò (ADMIN, STAFF, TEACHER, STUDENT) + tài khoản DB + bước chạy | [ ] | [ ] |
| 4 | Restore `.bak` thành công **hoặc** chạy 2 file `.sql` thành công | [ ] | [ ] |
| 5 | App chạy, đăng nhập được 4 vai trò (+ xem được như GUEST) | [ ] | [ ] |
| 6 | Ảnh seed hiển thị (không ảnh vỡ) | [ ] | [ ] |
| 7 | Nộp thử 1 bài 2 ảnh (JPG + PNG) → thành công | [ ] | [ ] |
| 8 | Đủ 13 tài liệu + User Guide + Installation Guide, mở được | [ ] | [ ] |
| 9 | PDF báo cáo có mục lục đúng số trang, có Synopsis | [ ] | [ ] |
| 10 | Feedback form đã điền | [ ] | [ ] |
| 11 | Không có file rác (`.vs`, `bin`, `obj`, `~$*.docx`, `Thumbs.db`) | [ ] | [ ] |
| 12 | Tiêu đề email nộp bắt đầu bằng `PROJECT SUBMISSION:` | [ ] | [ ] |
| Ký tên / ngày | | | |

### 8.4. Test cài đặt lại trên máy sạch (Day 26)

1. Dùng máy của FE2 hoặc QA **chưa từng chạy dự án** (hoặc tạo user Windows mới / máy ảo).
2. Chỉ cài theo đúng **Installation Guide** – không hỏi BE. Ghi lại mọi bước bị vướng.
3. Bấm giờ: mục tiêu ≤ 30 phút từ giải nén đến đăng nhập được.
4. Chạy 10 test case ưu tiên Cao (TC-M01-01, TC-M02-01, TC-M05-06, TC-M06-01, TC-M06-03, TC-M06-10, TC-M07-02, TC-M09-05, TC-M09-07, TC-M11-06).
5. Bước nào vướng → sửa Installation Guide/README ngay, đóng gói lại, lặp lại bước 1–4.

### 8.5. Lịch nộp liên quan

| Ngày | Việc |
|---|---|
| Day 7 | Email `STATUS:` lần 1 + Project Review & Monitoring Report kỳ 1 + ZIP minh chứng |
| Day 24 | Code freeze; regression; Unit Testing Check List chốt |
| Day 25 | Email `STATUS:` lần 2 (3 ngày trước khi kết thúc) + Report kỳ 2; User Guide chốt |
| Day 26 | Test máy sạch; Installation Guide & Certificate chốt; ghép Project Report |
| Day 27 | Final Check List; đóng gói ZIP; kiểm tra chéo 2 người |
| **Day 28** | **Nộp ZIP duy nhất** (`PROJECT SUBMISSION:`) – nộp buổi sáng, không để sát giờ |

---

## 9. Chuẩn bị demo / bảo vệ

### 9.1. Kịch bản demo (≈ 15 phút)

| Thời gian | Phần | Người trình bày | Nội dung / thao tác | Tài khoản |
|---|---|---|---|---|
| 0:00–1:30 | Mở đầu | BE1 | Giới thiệu nhóm, bài toán (quản lý giấy → website), kiến trúc (ASP.NET Core MVC + Razor + EF Core + SQL Server), ERD 1 slide | — |
| 1:30–3:00 | GUEST – Trang chủ | BE2 | Cuộc thi sắp/đang diễn ra, số bài nộp, danh sách đạt giải; xem chi tiết cuộc thi | (không đăng nhập) |
| 3:00–5:30 | STUDENT | FE1 | Đăng nhập → xem cuộc thi "Colors of Autumn" → nộp 3 ảnh (JPG/PNG/WebP) + thơ → sửa bài (xóa 1 ảnh, đổi ảnh đại diện) → **thử nộp file GIF / file đổi đuôi (bị chặn)** → **cuộc thi đã kết thúc: không có nút sửa** → xem bảng điểm & nhận xét các giám khảo → xem tranh triển lãm (đã bán, đã được trả tiền) | `student01` |
| 5:30–9:00 | STAFF | BE1 | Tạo cuộc thi + giải + ban giám khảo + tiêu chí (tổng 100%) → **thử xóa cuộc thi có bài (bị chặn)** → xem xếp hạng dự kiến "City at Night" (chấm đủ cả ban ở phần TEACHER trước) → công bố (hệ thống tự trao giải) → xem lịch sử cuộc thi → gửi tranh BEST đi triển lãm với giá học viên → đánh dấu đã bán + khách hàng → đã trả tiền → báo cáo BEST theo khoảng ngày | `staff01` |
| 9:00–10:30 | ADMIN | FE2 | Thêm nhân viên/học viên, tìm kiếm, khóa tài khoản | `admin01` |
| 10:30–12:00 | TEACHER | QA | Dashboard giám khảo → chấm "City at Night" theo tiêu chí (tổng tính ngay) → thấy ai trong ban đã chấm (không thấy điểm) → **mở link bài của cuộc thi đang mở (404)** | `teacher01` và một giám khảo khác trong ban |
| 12:00–13:30 | Bảo mật & chất lượng | QA + BE1 | STUDENT mở URL `/staff/...` → 403; mật khẩu BCrypt trong DB; upload đổi tên Guid; `dotnet test` xanh; số liệu test (113 TC) | — |
| 13:30–15:00 | Kết luận | BE1 | Hạn chế & hướng phát triển (thanh toán online, triển khai lên cloud); cảm ơn | — |

**Chuẩn bị trước buổi demo:** reset DB bằng seed; mở sẵn 3 trình duyệt/tab ẩn danh cho 3 vai trò; tắt thông báo Windows; zoom trình duyệt 110–125%; có **video quay sẵn demo** (OBS/Xbox Game Bar) phòng khi máy lỗi; kiểm tra máy chiếu.

### 9.2. Câu hỏi hay bị hỏi & gợi ý trả lời

| # | Câu hỏi | Ai trả lời | Gợi ý trả lời |
|---|---|---|---|
| 1 | Làm sao chặn nộp bài sau hạn? Nếu học viên sửa HTML/gửi request trực tiếp thì sao? | BE1 | Kiểm tra ở **service phía server** (`SubmissionService` dùng `CompetitionStatusResolver.IsOpenForSubmission`) so ngày hiện tại với endDate, không chỉ ẩn nút; đã test bằng Postman (TC-M06-10/13). |
| 2 | Ảnh lưu ở đâu? Vì sao không lưu vào DB? | BE1 | Lưu file bằng File I/O vào `uploads/`, DB chỉ lưu tên file → DB nhẹ, đúng yêu cầu đề "phải dùng File I/O". |
| 3 | Làm sao biết file đúng là ảnh JPG/PNG/WebP? | BE1 / QA | Kiểm tra 4 lớp: phần mở rộng, content-type, magic bytes (`FF D8 FF` / `89 50 4E 47` / `RIFF…WEBP`), SkiaSharp giải mã đúng định dạng; giới hạn 10 MB/ảnh, 5 ảnh/bài. |
| 4 | Chống path traversal / trùng tên file thế nào? | BE1 | Bỏ tên gốc, đặt tên Guid; chuẩn hóa đường dẫn và kiểm tra nằm trong `uploads/`. |
| 5 | Phân quyền làm thế nào? | BE1 | Cookie Authentication + `[Authorize(Roles = ...)]` theo Area: phân theo URL `/admin/**`, `/staff/**`, `/teacher/**`, `/student/**` + kiểm tra chủ sở hữu bài và ban giám khảo trong service (cả file ảnh và API mobile). |
| 6 | Mật khẩu lưu thế nào? | BE2 | Băm BCrypt (thư viện BCrypt.Net-Next) trước khi lưu; khi đăng nhập dùng `BCrypt.Verify`; không lưu mật khẩu thô. |
| 7 | Chống SQL injection, XSS? | BE1 / FE1 | EF Core/LINQ tự tham số hóa câu lệnh; Razor tự mã hóa HTML khi hiển thị; rich text được lọc phía server (BR-50); đã test TC-M01-06, TC-M05-08, TC-M07-12. |
| 8 | Vì sao không cho xóa cuộc thi đã có bài nộp? | BE1 | Tránh mất bài và kết quả chấm/giải của học viên; tính toàn vẹn dữ liệu (khóa ngoại). |
| 9 | Trạng thái cuộc thi lưu trong DB hay tính? | BE2 | Cả hai: khi đọc luôn tính lại từ startDate/endDate (`CompetitionStatusResolver`) nên không sai lệch; job chạy nền (`StatusSyncBackgroundService`) đồng bộ cột status mỗi giờ để lọc/báo cáo nhanh; riêng GRADED do Staff công bố hoặc job lịch tự công bố vào ngày Results announcement. |
| 10 | Bài nộp trễ xử lý thế nào? | BE1 | Hệ thống **chặn** nộp/sửa/xóa sau hạn nộp (kiểm tra ở server – BR-13, BR-14), nên không có bài trễ. Xếp loại DISQUALIFIED dùng khi bài vi phạm thể lệ (hoặc dữ liệu cũ có ngày nộp sau hạn; ứng dụng không có chức năng nhập bù). |
| 11 | Quy trình bán tranh & trả tiền học viên? | BE1 / FE1 | ExhibitionEntry: giá học viên → đánh dấu đã bán + giá bán + Customer → đánh dấu đã trả học viên (chỉ khi đã bán). |
| 12 | Nhóm kiểm thử thế nào? | QA | 113 test case thủ công M01–M11, báo bug bằng GitHub Issues, regression bằng Selenium IDE, unit test xUnit/Moq cho service chính, test cài đặt trên máy sạch. |
| 13 | Phân công công việc trong nhóm? | QA | Trình bày Task Sheet: BE1 + FE1 phần nghiệp vụ khó (nộp bài, chấm, trao giải, bán tranh), BE2 + FE2 phần quản lý & trang xem (Admin, trang chủ, báo cáo, tổng quan), QA kiểm thử & tài liệu; BE1 review mọi PR. |
| 14 | Nếu có thêm thời gian sẽ làm gì? | FE2 | Thanh toán online, tùy chọn tắt từng loại thông báo, triển khai lên cloud. (E-mail, push, xuất PDF/Excel, quên mật khẩu trên app đã làm.) |
| 15 | Chỉ ra đoạn code có comment / giải thích thuật toán X | Người được hỏi | Mở `FileStorageService`/`SubmissionService`, đọc comment; đối chiếu tài liệu Algorithms. |

> **Luyện tập:** Diễn tập đầy đủ 2 lần (Day 26 và Day 27), bấm giờ. Mỗi người phải tự trả lời được ít nhất 5 câu trong bảng trên — BE2 luyện câu 6, 9; QA luyện câu 3, 12, 13.
