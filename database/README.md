# database – CSDL dùng để nộp bài

| File / thư mục | Nội dung | Khi nào có |
|---|---|---|
| `01_schema.sql` | Script tạo bảng, xuất từ EF Core migration: `dotnet ef migrations script --idempotent -o database/01_schema.sql --project src/InstituteOfFineArts.Web` | Đã xuất đủ 14 migration (24 bảng, 01/12/2026); xuất lại mỗi khi có migration mới và lần cuối Day 26 |
| `02_seed_data.sql` | Dữ liệu mẫu, xuất bằng `export.ps1` (không gồm thông báo, nhật ký, máy điện thoại, link đặt lại mật khẩu). Ảnh nằm trong `src/InstituteOfFineArts.Web/uploads`, phải nộp cùng. Ngày trong file là ngày thật lúc xuất (cuộc thi "Deadline Today" là ngày xuất); muốn có ngày tính lại theo hôm nay thì chạy app ở Development với CSDL trống để `DbSeeder` tạo lại | Sau lần seed cuối |
| `export.ps1` | `powershell -ExecutionPolicy Bypass -File database/export.ps1 -Backup` → `02_seed_data.sql` và `backups/IFA_DB.bak` | Mỗi lần seed lại trước khi nộp |
| `backups/` | File `.bak` (không đưa lên Git) – bản cuối `IFA_DB.bak` cho vào ZIP nộp | Hằng ngày / Day 26 |
| `seed-images/` | 33 ảnh mẫu JPG (800–1600px, ≤ 1MB) + `CREDITS.txt` ghi nguồn; `DbSeeder` chép vào `uploads/`. `nga/`: ~1.500 tranh lưu trữ (tải bằng script, xem README trong đó) | QA (task QA-01), Day 3–4 |

> CSDL do **EF Core Migrations** quản lý (`src/InstituteOfFineArts.Web/Data/Migrations/`). Thư mục này chỉ để nộp bài và backup – không sửa tay CSDL.

> **Chạy `01_schema.sql` trên máy khác:** tạo CSDL trước với collation tiếng Việt, rồi mới chạy script:
> ```sql
> CREATE DATABASE IFA_DB COLLATE Vietnamese_100_CI_AS_SC_UTF8;
> ```
> (Khi dùng `dotnet ef database update`, EF Core tự tạo CSDL với collation này.)
