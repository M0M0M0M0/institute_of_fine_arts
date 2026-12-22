# PHẦN 07 – TRIỂN KHAI VÀ TỐC ĐỘ

## 1. Chạy cả website bằng Docker

Máy chỉ cần Docker, không cần cài .NET hay SQL Server.

```
Trình duyệt / app  ──HTTPS──▶  https (Caddy)  ──▶  web (ASP.NET Core)  ──▶  sqlserver
                              cổng 80, 443         không mở ra ngoài       chỉ mở cho chính máy đó
```

| Container | Việc |
|---|---|
| `sqlserver` | Cơ sở dữ liệu |
| `web` | Website và API, tạo từ `Dockerfile`; chạy bằng tài khoản thường, không phải root |
| `https` | Caddy: nhận HTTPS, tự xin và tự gia hạn chứng chỉ, chuyển request cho `web` |

### Các bước

1. `Copy-Item .env.example .env` rồi điền:

   | Biến | Giá trị |
   |---|---|
   | `MSSQL_SA_PASSWORD` | Mật khẩu SQL Server |
   | `ADMIN_PASSWORD` | Mật khẩu của quản trị viên đầu tiên (≥ 10 ký tự) |
   | `SITE_ADDRESS` | Tên miền đã trỏ về máy chủ, ví dụ `ifa.example.com`; để `localhost` khi thử trên máy mình |
   | `MSSQL_PID` | `Express` khi dùng thật (miễn phí); `Developer` chỉ được dùng để phát triển |
   | `SMTP_*` | Máy chủ e-mail; để trống thì e-mail được ghi ra file |

2. `docker compose --profile web up -d --build`
3. Mở `https://<SITE_ADDRESS>`, đăng nhập bằng `admin` và `ADMIN_PASSWORD`, đổi mật khẩu rồi tạo các tài khoản khác.

Lần đầu, web tự tạo các bảng và tài khoản `admin`. Với `localhost`, trình duyệt cảnh báo chứng chỉ vì đó là chứng chỉ tự ký; có tên miền thật thì không còn.

**Muốn thử với dữ liệu mẫu:** đặt `WEB_ENVIRONMENT=Development` trước lần chạy đầu tiên (tài khoản `student01`, `staff01`… như README). Không dùng chế độ này cho máy chủ thật.

### Cập nhật, xem log, dừng

| Việc | Lệnh |
|---|---|
| Lên bản mới | `git pull`, sao lưu (mục 2), rồi `docker compose --profile web up -d --build` |
| Quay lại bản cũ | `git checkout <bản cũ>`, khôi phục bản sao lưu làm trước khi nâng cấp, rồi chạy lại lệnh `up` |
| Xem log | `docker compose --profile web logs web --tail 100` |
| Dừng, giữ dữ liệu | `docker compose --profile web stop` |

App mobile trỏ tới máy chủ khi build: `flutter build apk --dart-define=API_BASE_URL=https://<SITE_ADDRESS>`.

## 2. Sao lưu

```bash
scripts/docker-backup.sh                  # tạo backups/ifa_<ngày>_<giờ>.bak và uploads_<ngày>_<giờ>.tar.gz
scripts/docker-restore.sh 20261222_0200   # thay dữ liệu hiện tại bằng bản đó
```

Trên máy chủ, đặt lịch mỗi đêm bằng cron: `0 2 * * * /opt/ifa/scripts/docker-backup.sh`. Giữ 14 ngày. Nên chép thư mục `backups/` sang máy khác: máy hỏng thì bản sao lưu nằm trên chính nó cũng mất.

(Máy phát triển chạy SQL Server cài trực tiếp dùng `scripts/backup-db.cmd`.)

## 3. Tốc độ: đo trước, tối ưu sau

Đo ngày 22/12/2026 trên máy phát triển, bản Release, 1.517 bài dự thi. Cột "một người" là thời gian giữa của 40 lần tải liên tiếp; "20 người" là số trang phục vụ được mỗi giây khi 20 máy cùng tải.

| Trang (khách) | Một người, trước → sau | 20 người, trước → sau | Dung lượng, trước → sau |
|---|---|---|---|
| Trang chủ `/` | 43,1 → 0,9 ms | 247 → 5.173 trang/giây | 30,6 → 6,2 KB |
| Tất cả tranh `/gallery/all` | 25,5 → 0,8 ms | 489 → 3.641 trang/giây | 35,5 → 6,5 KB |
| Phân loại Landscape `/gallery/subject/Landscape` | 33,7 → 0,8 ms | 320 → 3.641 trang/giây | 36,1 → 6,7 KB |
| Cuộc thi `/gallery/competitions` | 5,7 → 0,7 ms | 1.575 → 3.711 trang/giây | 28,3 → 6,0 KB |
| Triển lãm `/exhibitions` | 10,0 → 0,7 ms | 1.466 → 3.718 trang/giây | 19,5 → 5,0 KB |
| API trang chủ `/api/home` | 16,3 → 0,6 ms | 662 → 3.869 trang/giây | 1,0 → 0,4 KB |
| API danh sách cuộc thi `/api/competitions` | 4,4 → 0,7 ms | 2.437 → 3.830 trang/giây | 7,3 → 1,3 KB |
| API tranh `/api/gallery` | 15,9 → 0,6 ms | 590 → 3.843 trang/giây | 2,2 → 0,6 KB |

Trang của người đã đăng nhập không dùng bộ nhớ tạm: 11–36 ms mỗi trang, không trang nào cần sửa.

**Đã làm gì**

1. **Giữ trang công khai trong bộ nhớ cho khách** (Output Cache, `Infrastructure/Caching/PublicPageCache.cs`). 100 khách cùng mở trang chủ thì chỉ truy vấn CSDL một lần. Không sợ trang cũ: mỗi lần lưu dữ liệu, `LiveSignals` xóa bộ nhớ này rồi mới báo các trang đang mở tải lại. Tối đa giữ 60 giây. Người đã đăng nhập luôn nhận trang mới.
2. **Nén khi gửi** (Response Compression, Brotli): trang nhẹ hơn khoảng 5 lần. Bản `publish` cũng nén sẵn CSS và JS: Bootstrap từ 227 KB còn 22 KB.

**Đã xem xét nhưng không làm:** thêm cột phân loại tranh vào CSDL. Trang phân loại đọc tiêu đề và mô tả của khoảng 160 tranh công khai, chỉ chậm hơn trang "All Artworks" 3–8 ms, và nay đã có bộ nhớ tạm. Khi có vài chục nghìn tranh công khai thì nên làm bảng phân loại riêng.

## 4. Giới hạn hiện tại

- Một máy chủ. Muốn chạy nhiều máy `web` thì bộ nhớ tạm, giới hạn số lần gọi và SignalR cần dùng chung Redis.
- Web kết nối SQL Server bằng tài khoản `sa`. Máy chủ thật nên tạo tài khoản riêng chỉ có quyền trên `IFA_DB`.
