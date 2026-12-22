# PHẦN 06 – BẢO MẬT

Trả lời một câu: **hệ thống bảo vệ form, file, API và bài nộp bằng gì, code nằm ở đâu, test nào chứng minh.**

Đường dẫn code tính từ `src/InstituteOfFineArts.Web/`. Test tính từ `tests/`.

## 1. Một request đi qua những lớp nào

```
Trình duyệt / app
  → HTTPS (HSTS khi chạy thật)
  → header bảo mật
  → chặn request quá lớn (413)
  → đọc cookie (web) hoặc JWT (app), kiểm tra tài khoản còn dùng được
  → kiểm tra vai trò [Authorize(Roles)]
  → giới hạn số lần gọi (429)
  → mã chống giả mạo form (chỉ web)
  → Controller → Service: kiểm tra chủ sở hữu, hạn nộp, trạng thái
  → EF Core (câu lệnh có tham số) → SQL Server
```

Trang nào quên ghi quyền thì mặc định **phải đăng nhập** (`FallbackPolicy` trong `Program.cs`).

## 2. Form

| Nguy cơ | Cách chặn | Code | Test |
|---|---|---|---|
| Trang khác gửi form thay người dùng (CSRF) | Mọi form POST phải kèm mã bí mật của phiên; thiếu mã → 400. Cookie `SameSite=Lax` | `AutoValidateAntiforgeryToken` trong `Program.cs` | `SecurityTests.ForgedForm_Refused` |
| Chèn script vào nội dung (XSS) | Razor tự mã hóa chữ. Ô soạn thảo chỉ giữ các thẻ được phép. Header CSP không cho script viết trong trang chạy | `Helpers/RichText.cs`, `Infrastructure/Security/SecurityHeaders.cs` | `SecurityTests.StoredScript_NeverRuns`, `RichTextTests` |
| Chèn câu lệnh SQL | EF Core gửi giá trị dưới dạng tham số, không nối chuỗi | `Services/` | `SecurityTests.SqlInjection_IsOnlyText` |
| Dữ liệu sai | Kiểm tra ở trình duyệt cho tiện, **kiểm tra lại ở server** mới là lớp quyết định | ViewModel + Service | test của từng service |
| Hai người cùng sửa | So `rowversion`; người lưu sau được báo tải lại trang | `Helpers/RowVersion` | `ExhibitionServiceTests.Update_OutdatedForm_Refused` |

## 3. File (ảnh bài dự thi)

1. Tối đa 5 ảnh, mỗi ảnh ≤ 10 MB; cả request quá lớn bị từ chối trước khi đọc.
2. Chỉ nhận JPG, PNG, WebP: đuôi file, kiểu file **và nội dung thật** phải khớp. File `.txt` đổi tên thành `.jpg` bị từ chối (`Helpers/ImageValidator.cs`).
3. Ảnh có quá 40 triệu điểm ảnh bị từ chối, để không làm đầy bộ nhớ khi giải nén.
4. Xóa thông tin ẩn trong ảnh (EXIF), gồm cả **vị trí GPS nơi chụp** (`Helpers/ImageMetadata.cs`).
5. Tên file lưu là mã ngẫu nhiên do server đặt, nên tên như `../../x.jpg` không có tác dụng.
6. Thư mục `uploads/` nằm ngoài `wwwroot`: không có địa chỉ trực tiếp. Ảnh chỉ ra ngoài qua `FilesController`, nơi kiểm tra ai được xem (BR-20).

Test: `SecurityTests.Upload_OnlyRealPictures`, `SecurityTests.PathTraversal_NotFound`, `ImageValidatorTests`, `ImageMetadataTests`, `SubmissionImagePolicyTests`.

## 4. API của app

| Việc | Cách làm |
|---|---|
| Đăng nhập | `POST /api/auth/login` trả về JWT. App giữ token trong kho khóa của điện thoại (`flutter_secure_storage`) |
| Token giả, bị sửa | Server ký bằng khóa bí mật (HMAC-SHA256). Sai chữ ký → 401 |
| Phân quyền | `[Authorize(Roles)]` như web; service kiểm tra chủ sở hữu: đổi số trong địa chỉ để xem bài người khác → 404 |
| CSRF | Không áp dụng: API không dùng cookie, trình duyệt không tự gửi token |
| Gọi quá nhiều | 600 lần/phút mỗi tài khoản, 1.200 lần/phút mỗi địa chỉ IP nếu chưa đăng nhập; gửi file 30 lần/phút (cả web) → 429 (`RequestRateLimit.cs`) |
| Lỗi | Trả JSON có thông báo, không lộ chi tiết lỗi của server |

**Vì sao JWT sống 7 ngày và không có refresh token?** Refresh token dùng khi server không kiểm tra lại JWT, nên phải cho JWT hết hạn thật nhanh.
Ở đây **mỗi request** đều kiểm tra tài khoản còn hoạt động và `security_stamp` chưa đổi (`SessionValidator.cs`).
Khóa tài khoản, đổi vai trò hay đổi mật khẩu thì token cũ mất hiệu lực ngay ở lần gọi tiếp theo. Cái giá là một câu truy vấn nhỏ theo khóa chính mỗi request.

Test: `SecurityTests.ApiToken_CannotBeForged`, `SessionSecurityTests`, `MobileApiTests.Refusals`, `RequestRateLimitTests`.

## 5. Bài nộp

- Chỉ học viên đang học, trong thời gian mở nộp, mỗi cuộc thi một bài (có ràng buộc UNIQUE trong CSDL).
- Chỉ chủ bài sửa / xóa được, và chỉ trước hạn. Giờ kiểm tra là **giờ của server**, đổi giờ máy tính hay điện thoại không có tác dụng.
- Giám khảo không mở được bài trước khi hết hạn nộp; chỉ giám khảo của cuộc thi đó chấm được; không thấy điểm của người khác trước khi công bố.
- Kết quả chỉ hiện sau khi công bố. Chỉ Staff / Admin loại bài, phải có lý do.
- Mọi thao tác ghi của Admin, Staff, Teacher có dòng trong nhật ký (ai, lúc nào, từ IP nào).

Test: `CompetitionFlowTests.Entry_EditDeleteAndDeadline`, `SubmissionServiceTests`, `EvaluationServiceTests`, `PagesTests.OtherAreasAreForbidden`.

## 6. Tài khoản và phiên đăng nhập

- Mật khẩu băm bằng BCrypt, không lưu và không ghi log mật khẩu.
- Sai 5 lần → tên đăng nhập đó bị chặn 15 phút; mỗi địa chỉ IP 20 lần đăng nhập/phút.
- Báo lỗi giống nhau cho "sai mật khẩu" và "không có tài khoản", để không dò được tên đăng nhập.
- Cookie `HttpOnly` (script không đọc được), `SameSite=Lax`, `Secure` khi chạy thật (chỉ gửi qua HTTPS). Hết hạn sau 30 phút không dùng.
- Liên kết đặt lại mật khẩu dùng một lần, có hạn; địa chỉ trang lấy từ cấu hình, không lấy từ request.

## 7. Header của mọi trang

| Header | Tác dụng |
|---|---|
| `Content-Security-Policy` | Chỉ chạy script là file của trang này; trang khác không nhúng được trang của mình |
| `X-Frame-Options: DENY` | Như trên, cho trình duyệt cũ |
| `X-Content-Type-Options: nosniff` | Trình duyệt không tự đoán kiểu file |
| `Referrer-Policy` | Trang khác không thấy địa chỉ đầy đủ người dùng vừa xem |
| `Permissions-Policy` | Trang web không dùng camera, micro, vị trí |
| `Strict-Transport-Security` | Khi chạy thật: trình duyệt luôn dùng HTTPS |

Test: `SecurityTests.HeadersAndCookies`.

## 8. Khóa bí mật

Mật khẩu SQL Server nằm trong `.env`, khóa Firebase và mật khẩu e-mail trong biến môi trường hoặc User Secrets, khóa ký JWT do server tự tạo trong `App_Data/`. Không file nào trong số này được đưa lên Git (`.gitignore`).

## 9. Giới hạn hiện tại

- Chưa có xác thực hai bước (2FA) và chưa quét virus cho file; ảnh được giải mã thử nên file không phải ảnh không qua được.
- Bộ đếm giới hạn nằm trong bộ nhớ của một server; chạy nhiều server thì cần bộ đếm dùng chung.
- Khi đứng sau proxy phải bật `ASPNETCORE_FORWARDEDHEADERS_ENABLED=true`, nếu không mọi người dùng bị tính là một địa chỉ IP.
