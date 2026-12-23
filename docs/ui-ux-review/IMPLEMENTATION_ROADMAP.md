# Lộ trình triển khai UI/UX – Institute of Fine Arts

Trạng thái: **đề xuất, chờ phê duyệt**. Mã U01–U18 xem trong [Đề xuất cải thiện](UI_IMPROVEMENT_PROPOSAL.md).

## 1. Chọn quy mô trước

Kế hoạch gốc bắt đầu ngày 02/11/2026, nên 28 ngày ban đầu đã qua tại thời điểm viết (23/12/2026). Tài liệu này đưa ra hai phương án, tính từ ngày được duyệt.

| | Phương án gọn (khuyến nghị) | Phương án đầy đủ |
|---|---|---|
| Thời gian | 5 ngày làm việc | 28 ngày (4 tuần) |
| Nội dung | U01, U02, U05, U06, U07, U09, U11 | U01–U18 |
| FE | 6,25 ngày công | 21,5 ngày công |
| BE | 1 ngày công | 1,5 ngày công |
| QA (ước lượng) | 2 ngày công | 5 ngày công |
| Phù hợp khi | Sắp nộp bài hoặc bảo vệ | Còn ít nhất bốn tuần |

**Vì sao chọn phương án gọn:** bảy mục này sửa những điểm người chấm và người dùng dễ gặp nhất, còn việc gộp giao diện (U03) thì chạm vào mọi trang công khai ngay sát hạn nộp. Nếu phương án gọn xong sớm, làm tiếp U08 rồi U10.

Các số ngày công là ước lượng, chưa được nhóm xác nhận.

## 2. Phân loại

| Nhóm | Hạng mục |
|---|---|
| **Cải thiện ngay** | U01 logo, U02 cắt tranh, U05 phóng to và nút triển lãm, U07 nhãn trạng thái, U09 tiếp cận, U11 lỗi form |
| **Tái sử dụng** | Token `--ifa-*`, `.artwork-frame`, `.wall-label`, trình phóng to, liên kết bỏ qua menu, `.tag-*`, Bootstrap Offcanvas và Collapse |
| **Thiết kế lại** | U03 giao diện công khai, U04 trang chi tiết cuộc thi, U06 màn hình chấm, U08 trang chủ, U10 danh sách trên điện thoại, U13 danh sách cuộc thi |
| **Không nên thay đổi** | Khu quản trị nói chung, dashboard Staff và Teacher, báo cáo, biểu đồ, database, Bootstrap 5, Razor |
| **Để sau eProject** | Tìm tranh từ header (U12 bước 2), khối cảnh báo cho Admin, U17, chế độ tối, bán hàng online |

## 3. Phương án gọn: 5 ngày

| Ngày | FE1 (công khai) | FE2 (quản trị) | BE | QA |
|---|---|---|---|---|
| 1 | U01, U02 | U07 | BE2: bài chưa chấm kế tiếp (U06) | Chốt danh sách kiểm tra, chụp hiện trạng |
| 2 | U05 | U06 | BE1: review | Kiểm U01, U02, U07 |
| 3 | U09 | U06 | Sửa theo review | Kiểm U05 |
| 4 | Sửa lỗi | U11 | – | Kiểm U06, U09 |
| 5 | Kiểm thử hồi quy, cập nhật ảnh trong tài liệu | Như FE1 | BE1: duyệt gộp code | Kiểm U11, kiểm thử hồi quy |

**Nếu chỉ có hai ngày:** U01, U02, U05 và phần thanh lưu cố định của U06, không cần BE.

## 4. Phương án đầy đủ: 28 ngày

| Tuần | Mục tiêu | FE1 | FE2 | BE1 / BE2 | QA |
|---|---|---|---|---|---|
| 1 (ngày 1–7) | Sửa nhanh và dựng nền | U01, U02, bắt đầu U03 | U07, U11, U09 | BE2: U06 | Danh sách kiểm tra, kiểm từng mục |
| 2 (ngày 8–14) | Trang quan trọng | Xong U03, U05 | U06, U04 | BE1: chuyển hướng U04 | Kiểm luồng chấm điểm |
| 3 (ngày 15–21) | Bố cục và điện thoại | U08, U13, U12 bước 1 | U10, U15 | BE1: U14 | Kiểm trên điện thoại thật |
| 4 (ngày 22–28) | Hoàn thiện và khóa | U18, U14, U17 nếu còn giờ | U16, hỗ trợ sửa lỗi | Review, sửa lỗi | Hồi quy, cập nhật tài liệu |

- **Ngày 22:** ngừng nhận thay đổi thiết kế.
- **Ngày 24:** khóa code, chỉ sửa lỗi.
- **Cắt khi trễ, theo thứ tự:** U17, U18, U16, U15, U13. Không cắt U01, U02, U05, U06.

## 5. Phụ thuộc và rủi ro

| Rủi ro | Cách giảm |
|---|---|
| U03 làm hỏng trang khác vì CSS dùng chung | Mỗi lần gộp chỉ một nhóm component; so ảnh trước và sau của mọi trang công khai |
| Kiểm thử trình duyệt hỏng do đổi HTML | Giữ các id và thuộc tính `data-*` như `#score-0`, `#reset-form`, `data-stat`; chạy lại bộ kiểm thử sau mỗi mục |
| U06 chuyển sai bài kế tiếp | Kiểm thử: hết bài, bài vừa bị loại, giám khảo khác chấm cùng lúc |
| Trang công khai có bộ nhớ đệm đầu ra | Khởi động lại hoặc xóa bộ nhớ đệm trước khi kiểm tra |
| Ảnh trong báo cáo và hướng dẫn sử dụng bị cũ | Tính sẵn thời gian chụp lại trong ngày cuối |
| Font serif mới thiếu dấu tiếng Việt | Thử chuỗi mẫu trước khi gộp U03 |

U03 nên xong trước U08, U13 và U18. U07 nên xong trước U10 và U13.

## 6. Kiểm tra trước khi coi một mục là xong

- Xem ở 390, 768 và 1440 px, không tràn ngang.
- Dùng được chỉ bằng bàn phím, luôn thấy vị trí focus.
- Chữ đạt tương phản 4,5:1.
- Đúng ở trạng thái rỗng, lỗi và dữ liệu dài, gồm cả tên có dấu tiếng Việt.
- Bộ kiểm thử tự động chạy qua.

## 7. Cần quyết định

1. **Quy mô:** phương án gọn hay đầy đủ. Khuyến nghị: gọn.
2. **Hướng thiết kế:** A, B hoặc C. Khuyến nghị: A. Phương án gọn không phụ thuộc quyết định này.
3. **Phạm vi sửa code:** cho phép sửa view, CSS và JS trong `src/`; riêng U06 cần cho phép sửa backend. Nếu không, U06 chỉ làm thanh lưu cố định và nút "Grade" đi thẳng tới form.
4. **Font (chỉ khi làm U03):** cho phép thêm file Playfair Display vào dự án.
