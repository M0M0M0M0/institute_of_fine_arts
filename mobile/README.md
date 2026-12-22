# fine_arts_mobile – app Flutter của Institute of Fine Arts

App cho **khách, học viên, giáo viên (giám khảo), nhân viên (Staff)**, dùng API `/api/...` của chính web app
(`src/InstituteOfFineArts.Web`). Quản trị viên (Admin) dùng web. App không có luật nghiệp vụ riêng: mọi thao tác ghi đi qua API.

Thiết kế và danh sách màn hình: [`docs/plan/05_Thiet_ke_lai_Mobile.md`](../docs/plan/05_Thiet_ke_lai_Mobile.md) ·
API: [`docs/plan/02`](../docs/plan/02_Kien_truc_Cong_nghe_CSDL.md) mục 8 · chức năng: F-M22-01.

## Chạy

1. Chạy web app trước (xem README ở thư mục gốc) – API ở `http://localhost:5000`.
2. Trong thư mục `mobile/`:
   ```powershell
   flutter pub get
   ```
   ```powershell
   flutter run -d chrome
   ```
   Máy Android thật hoặc máy khác: trỏ tới địa chỉ LAN của máy chạy web app. Web app mặc định chỉ nghe `localhost`, nên chạy nó với `--urls http://0.0.0.0:5000` (`dotnet run --project src/InstituteOfFineArts.Web --urls http://0.0.0.0:5000`) và cho phép cổng 5000 qua Windows Firewall; điện thoại và máy tính phải cùng một mạng.
   ```powershell
   flutter run --dart-define=API_BASE_URL=http://<ip-máy-chạy-web>:5000
   ```

Đăng nhập bằng tài khoản demo trong README ở thư mục gốc.

## Kiểm tra

```powershell
flutter analyze
```
```powershell
flutter test
```

Test trên điện thoại với server thật (đăng nhập, nộp bài, xem kết quả, xóa bài vừa nộp, đăng xuất):

```bash
flutter test integration_test --dart-define=API_BASE_URL=http://<IP máy chạy web>:5000
```

## Cấu trúc

| Thư mục | Nội dung |
|---|---|
| `lib/app` | Theme, router (go_router), khung điều hướng theo vai trò |
| `lib/core` | Gọi API (dio + JWT), lưu token, định dạng, rich text, push |
| `lib/features` | Màn hình theo chức năng: guest, home, competitions, gallery, submissions, grading, awarding, exhibitions, notifications, account… |
| `lib/shared` | Widget dùng chung |
| `test` | Widget test và unit test |

## Push (tùy chọn)

Push dùng Firebase Cloud Messaging, **tắt** khi chưa cấu hình (không cần để chạy và demo). Cần `android/app/google-services.json`
trên máy build và file key service account ở server (`Push:ServiceAccountPath`). Hai file này **không bao giờ** đưa lên Git.
