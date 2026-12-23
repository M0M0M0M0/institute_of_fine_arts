# Hướng thiết kế – Institute of Fine Arts

Trạng thái: **đề xuất, chờ phê duyệt**. Căn cứ: [Đánh giá UI/UX](UI_UX_AUDIT.md).

## 1. Khuyến nghị

Chọn **hướng A, Gallery Wall**: tranh nằm trên nền trung tính như treo trong phòng trưng bày, chữ và nút lùi lại phía sau. Khu quản trị giữ nguyên thiết kế hiện tại.

![Ba hướng thiết kế](images/mockup-05-ba-huong-thiet-ke.jpg)
*MOCKUP – đề xuất, chưa triển khai. Cùng một bức tranh trong ba hướng.*

## 2. So sánh ba hướng

| | A. Gallery Wall | B. Dark Showcase | C. Swiss Editorial |
|---|---|---|---|
| Nhận diện | Phòng trưng bày, nhãn tranh, khung vàng cho giải thưởng | Phòng tối, tranh phát sáng, gần ArtStation | Tạp chí thiết kế, chữ lớn, lưới chặt |
| Nền / chữ | `#FFFFFF`, `#E6E3D9` / `#2B2924` | `#14171A` / `#EEF0F1` | `#F2F3F1` / `#2B2924` |
| Màu nhấn | Xanh mực `#0B2A33`; vàng `#7A5B2E` chỉ cho giải thưởng | Xanh ngọc `#4FB3A5` | Xanh lam `#1F3FBF` |
| Chữ | Serif cho tiêu đề công khai, General Sans cho giao diện | General Sans toàn bộ | General Sans đậm, cỡ rất lớn |
| Bố cục | Một tác phẩm lớn, sau đó là lưới giữ đúng tỷ lệ tranh | Lưới ảnh dày, ít chữ | Lưới 12 cột, chữ dẫn dắt |
| Component | Nút bo tròn, trường góc 3 px, khung tranh nền đá | Nút góc 6 px, thẻ không viền | Góc vuông, đường kẻ dày |
| Chuyển động | Mờ dần 150–250 ms, phóng to tranh | Phóng ảnh khi rê chuột, lightbox | Gần như không có |
| Ưu điểm | Dùng lại token và component sẵn có; hợp với học viện | Tranh số và ảnh nổi bật | Cá tính, tải nhẹ |
| Nhược điểm | Cần chọn ảnh tốt, nếu không sẽ trống | Phải làm lại màu cho mọi trang công khai; tranh giấy nền trắng bị chói; lệch với khu quản trị | Chữ lấn át tranh; khó với tên tranh dài |
| Mức phù hợp | **Cao** | Trung bình | Trung bình |
| Công sức (ước lượng) | Thấp đến trung bình | Cao | Trung bình đến cao |

## 3. Vì sao chọn A

- **Dự án đã có sẵn khoảng nửa ngôn ngữ này**: token màu, `.artwork-frame`, `.wall-label`, `.is-awarded` và trình phóng to đang chạy ở `/gallery` và khu quản trị.
- **Sửa đúng nguyên nhân gốc.** Hai giao diện chồng nhau được gộp về một, thay vì thêm giao diện thứ ba.
- **Ít rủi ro.** Không thêm framework, không đổi cấu trúc trang quản trị, ít ảnh hưởng tới kiểm thử tự động.

## 4. Học gì từ các nguồn tham khảo

| Nguồn | Áp dụng | Không áp dụng |
|---|---|---|
| [Apple](https://www.apple.com) | Một thông điệp, một ảnh lớn, tối đa hai nút ở đầu trang | Hiệu ứng cuộn dài |
| [Behance](https://www.behance.net/galleries/illustration) | Danh mục dạng nút lọc phía trên lưới tác phẩm | Lưới cắt ảnh về một tỷ lệ |
| [ArtStation](https://www.artstation.com) | Tác phẩm chiếm phần lớn màn hình | Nền tối, mật độ ảnh quá cao |
| [Stripe Apps](https://docs.stripe.com/stripe-apps/patterns) | Danh sách → chi tiết, bộ lọc gọn, trạng thái rỗng có bước kế tiếp | Mặt nạ màu gradient |
| [Linear](https://linear.app) | Khu quản trị yên tĩnh, tập trung vào một việc | Giao diện tối |

Behance và ArtStation chỉ được xem ở trang danh sách.

## 5. Quy tắc của hướng A

### Màu

| Vai trò | Giá trị | Token hiện có |
|---|---|---|
| Nền trang | `#FFFFFF` | – |
| Nền phân đoạn | `#EAF0F3` | mist |
| Nền sau tranh | `#E6E3D9` | stone |
| Hành động chính | `#0B2A33` | ink |
| Chữ | `#2B2924`; phụ `#625D53` | text, muted |
| Giải thưởng | `#A8814A`; chữ `#7A5B2E` | gilt |
| Đang mở / sắp mở | `#2F6B4F` / `#2C5D8A` | ongoing, upcoming |
| Cảnh báo / lỗi | `#7D5700` / `#A23B2A` | warning, danger |

Màu vàng chỉ dùng cho giải thưởng. Không dùng nó để trang trí.

### Chữ

- **Giao diện, nút, form, khu quản trị:** General Sans như hiện tại.
- **Tiêu đề công khai và tên tranh:** một font serif duy nhất, từ 20 px trở lên.
- **Font serif đề xuất: Playfair Display**, đặt trong dự án. CSS hiện tại đã gọi tên font này nhưng thiếu file. Cần tải bản có bộ chữ tiếng Việt và thử lại bằng chuỗi ở phần 5 của bản đánh giá trước khi dùng.
- **Không dùng Bodoni Moda cho nội dung người dùng nhập**, vì font này vỡ dấu tiếng Việt. Ghi chú trong `site.css` cũng cho biết nhóm từng bỏ nó ở màn hình làm việc vì khó đọc.

Mockup dùng Bodoni Moda vì đây là font serif duy nhất có sẵn trong dự án. Sản phẩm thật sẽ có nét chữ khác một chút.

### Tranh

- Luôn giữ đúng tỷ lệ gốc bằng `object-fit: contain` trên nền đá. Chỉ ảnh bìa cuộc thi được phép cắt.
- Không làm mờ, xoay, đổi màu hay đặt chữ lên tranh.
- Dưới mỗi tranh có cùng thứ tự: tên tranh, sinh viên, giải thưởng hoặc giá.

### Chuyển động

- 150–250 ms, chỉ dùng độ mờ và dịch chuyển nhỏ.
- Không có thứ gì tự chạy quá 5 giây mà thiếu nút dừng.
- Tắt khi người dùng chọn giảm chuyển động, như hiện nay.

## 6. Không thay đổi

Màu và bố cục khu quản trị, menu trái, báo cáo, biểu đồ, Bootstrap 5, kiến trúc Razor.
