# Đánh giá UI/UX – Institute of Fine Arts

Ngày đánh giá: 23/12/2026. Phạm vi: toàn bộ website (không gồm app di động). Trạng thái: **chỉ đánh giá, chưa sửa code**.

Tài liệu liên quan: [Hướng thiết kế](DESIGN_DIRECTION.md) · [Đề xuất cải thiện](UI_IMPROVEMENT_PROPOSAL.md) · [Lộ trình](IMPLEMENTATION_ROADMAP.md)

## 1. Kết luận

| Khu vực | Điểm có trọng số | Mức |
|---|---|---|
| A. Trang công khai | **6,05 / 10** | Needs Improvement |
| B. Khu quản trị (Admin, Staff, Teacher) | **7,60 / 10** | Good |

1. **Hai khu vực trông như hai sản phẩm.** Khu quản trị dùng một hệ màu, chữ và component thống nhất. Trang công khai nạp thêm một giao diện thứ hai đè lên hệ đó.
2. **Trang công khai chưa phục vụ tranh đủ tốt.** Danh sách tranh bị cắt thành hình vuông, trang chi tiết không phóng to được, còn banner trang chủ dùng tranh kinh điển thay vì tác phẩm của sinh viên.
3. **Luồng tốn công nhất ở khu quản trị là chấm bài.** Lưu xong, giám khảo ở lại bài cũ và phải tự quay về danh sách để tìm bài kế tiếp.
4. **Lỗi dễ sửa nhất mà ảnh hưởng rộng nhất là logo.** File nặng 3,13 MB, hiển thị ở cỡ 120×80 trên mọi trang công khai.

Không cần làm lại toàn bộ. Phần lớn giải pháp đã có sẵn trong dự án, chỉ chưa được dùng ở trang công khai.

## 2. Cách đánh giá và giới hạn

**Đã làm**
- Đọc view, layout, partial, CSS, JS và controller liên quan.
- Chạy một bản sao của website với dữ liệu mẫu trong database tạm. Database của nhóm không bị đụng tới.
- Chụp các trang chính ở 1440 px và 390 px. Trang chủ, danh sách tranh và chi tiết cuộc thi được kiểm tra thêm ở 768, 1024 và 1920 px.
- Đo dung lượng tải, tràn ngang, tương phản chữ, nhãn ô nhập, kích thước vùng bấm và thứ tự tiêu đề.
- Thử bàn phím, tùy chọn giảm chuyển động, lỗi đăng nhập, lỗi form nộp bài, trạng thái rỗng, trang 404 và trình phóng to tranh.

**Chưa làm, nên không kết luận**
- Chưa lưu điểm, tải ảnh lên, công bố kết quả hay ghi nhận bán tranh trên giao diện. Nhận xét về bước sau khi lưu điểm dựa trên code.
- Chưa thử trình đọc màn hình, điện thoại thật, Safari hay Firefox.
- Không phỏng vấn hoặc quan sát người dùng thật. Điểm số là đánh giá chuyên gia.
- Tương phản chữ đặt trên ảnh chưa đo được bằng script.

**Marketplace, giỏ hàng và thanh toán không tồn tại theo thiết kế.** Tài liệu nghiệp vụ loại bán hàng online và thanh toán khỏi phạm vi; tranh chỉ bán tại triển lãm. Ba mục này ghi N/A và không tính điểm. Phần tương đương được đánh giá là: danh sách tranh đang bán → chi tiết tranh → triển lãm.

## 3. Chấm điểm

| Tiêu chí | Trọng số | Công khai | Quy đổi | Quản trị | Quy đổi |
|---|---:|---:|---:|---:|---:|
| Visual Design | 20% | 6,0 | 1,200 | 8,5 | 1,700 |
| User Experience | 25% | 6,0 | 1,500 | 7,0 | 1,750 |
| Layout & Information Architecture | 15% | 6,0 | 0,900 | 8,0 | 1,200 |
| Component Consistency | 15% | 5,0 | 0,750 | 7,5 | 1,125 |
| Interaction & Animation | 10% | 6,0 | 0,600 | 7,5 | 0,750 |
| Responsive Design | 10% | 8,0 | 0,800 | 6,5 | 0,650 |
| Accessibility | 5% | 6,0 | 0,300 | 8,5 | 0,425 |
| **Tổng** | **100%** | | **6,05** | | **7,60** |

### Bằng chứng: trang công khai

| Tiêu chí | Điểm cộng | Điểm trừ |
|---|---|---|
| Visual 6,0 | Nền sáng, nhiều khoảng trống; nhãn tranh ở `/gallery` đẹp | Ba kiểu chữ trên một trang (Georgia, font hệ thống, General Sans); font Playfair Display được khai báo nhưng không có file; tranh bị cắt |
| UX 6,0 | Có tìm kiếm, bộ lọc, thời hạn, trạng thái rỗng; lỗi form nộp bài rõ | Không phóng to được tranh; thông tin mua tranh chỉ là liên kết chữ nhỏ; ô tìm kiếm trên đầu trang chỉ tìm cuộc thi |
| Layout & IA 6,0 | Menu ngắn, breadcrumb ở trang danh sách | Hai trang chi tiết cho cùng một cuộc thi; `/gallery` và `/gallery/all?Awarded=true` trùng mục đích |
| Consistency 5,0 | Bootstrap làm nền chung | Hai hệ token `--ifa-*` và `--art-*`; cùng một trạng thái có nhiều cách ghi; `.artwork-card` khai báo hai lần |
| Interaction 6,0 | Tôn trọng tùy chọn giảm chuyển động | Carousel tự chạy 3 giây và dải chữ chạy liên tục, đều không có nút dừng; rê chuột lên tranh lại làm tranh mờ đi |
| Responsive 8,0 | Không tràn ngang ở mọi cỡ đã đo | Trên điện thoại, bộ lọc chiếm gần hết màn hình đầu và nút đăng nhập chỉ là biểu tượng |
| Accessibility 6,0 | Ô nhập có nhãn; các nút đều có tên | Không có liên kết bỏ qua menu; tên sinh viên ở trang chủ chỉ đạt tương phản 3,54:1 (chuẩn 4,5:1); nhảy cấp tiêu đề |

### Bằng chứng: khu quản trị

| Tiêu chí | Điểm cộng | Điểm trừ |
|---|---|---|
| Visual 8,5 | Màu, chữ và khoảng cách thống nhất; màu vàng chỉ dành cho giải thưởng và việc cần chú ý | Dashboard Staff dài, biểu đồ Ratings chỉ dùng nửa chiều ngang |
| UX 7,0 | Khối "Needs attention" chỉ ra việc cần làm; bộ lọc đầy đủ | Chấm xong không có bài kế tiếp; nút lưu điểm nằm sâu; tóm tắt lỗi lặp "This field is required." sáu lần mà không nêu tên trường |
| Layout & IA 8,0 | Menu trái chia nhóm theo công việc; khác nhau theo vai trò | "By rating" trùng với bộ lọc Rating của Submissions; dashboard Admin lặp lại các mục của menu tài khoản |
| Consistency 7,5 | Nút, bảng, form, breadcrumb dùng chung | Trạng thái hiện nguyên tên enum (`CLOSED`, `STUDYING`) cạnh chữ thường ("Not evaluated") |
| Interaction 7,5 | Phóng to tranh; cập nhật trực tiếp không làm mất chữ đang gõ | Không thấy trạng thái "đang gửi" trên nút submit trong code |
| Responsive 6,5 | Không tràn trang; menu thu gọn được | Bảng phải cuộn ngang trên điện thoại, cột trạng thái bị khuất; form tạo cuộc thi dài 3605 px |
| Accessibility 8,5 | Các chữ đã đo đều đạt tương phản; có liên kết bỏ qua menu; viền focus rõ | Một số liên kết trong bảng thấp hơn 24 px |

## 4. Bằng chứng đo được

| Phép đo | Kết quả | Đánh giá |
|---|---|---|
| `wwwroot/img/logo.png` | 2752×1536 px, 3.133.374 byte, hiển thị 120×80 | Không đạt |
| Tải lần đầu `/` | 7.808 KB, 36 request | Quá nặng |
| Tải lần đầu `/gallery/all` | 4.264 KB, logo chiếm khoảng 72% | Quá nặng |
| Tải lần đầu `/gallery/competitions` | 4.572 KB | Quá nặng |
| Khung tranh ở `/gallery/all` (1440 px) | 260×260, `object-fit: cover`; tranh gốc có tỷ lệ 0,68 đến 1,69 | Tranh bị cắt |
| Nút lưu điểm, desktop | Cách đầu trang 1.712 px | Phải cuộn gần hai màn hình |
| Nút lưu điểm, điện thoại | Cách đầu trang 2.469 px | Phải cuộn gần ba màn hình |
| Danh sách bài trên điện thoại | Bảng đầu tiên bắt đầu ở 733 px; cột "Your grade" ở vị trí x = 497 trên màn hình 390 px | Trạng thái nằm ngoài màn hình |
| Dòng giới thiệu dưới "Featured Artworks" | Tâm chữ ở 350 px, tâm trang ở 720 px | Lệch trái |
| Inline style trong view | 65 chỗ | Khó bảo trì |

Bản đo chạy trên máy cục bộ. Dung lượng là số liệu so sánh được; thời gian tải thực tế còn tùy mạng.

## 5. Nguyên nhân gốc trong CSS

- **Hai giao diện chồng nhau.** `_Layout.cshtml` nạp `site.css` (token `--ifa-*`) rồi nạp tiếp `public-fe101.css` (token `--art-*`). File sau đè lên file trước.
- **Dư một dấu `}`** ở khoảng dòng 106 của `public-fe101.css`. Trình duyệt bỏ qua quy tắc `.dropdown-menu` ngay sau đó.
- **Font không tồn tại.** Tiêu đề yêu cầu Playfair Display nhưng dự án không có file font, nên máy hiển thị Georgia. Bodoni Moda có sẵn trong `wwwroot/lib/fonts` và được nạp ở mọi trang nhưng không dùng cho tiêu đề.
- **`.artwork-card` có hai bản.** Bản sau ép ảnh `object-fit: cover`.
- **Hai font trong dự án thiếu chữ tiếng Việt có dấu.** Thử với "Phố cổ Hà Nội – Nguyễn Thị Hưởng": Bodoni Moda tách dấu khỏi chữ; General Sans mượn font hệ thống cho các chữ thiếu nên nét hơi lệch. Dữ liệu mẫu viết không dấu nên lỗi này dễ bị bỏ sót.

![Thử font tiếng Việt](images/hien-trang-08-font-tieng-viet.jpg)
*Dòng trên: Bodoni Moda. Dòng dưới: General Sans.*

## 6. Đánh giá từng trang: khu công khai

| Trang | Làm tốt | Vấn đề chính |
|---|---|---|
| Homepage | Có số liệu, cuộc thi đang mở kèm số ngày còn lại | Banner không nói website làm gì, chỉ có tên trường và một nút; tranh Botticelli khiến người xem hiểu nhầm về tác phẩm; không có nút tham gia thi ở màn hình đầu |
| Competition Listing | Ảnh lớn, trạng thái, thời hạn | Bố cục trái phải xen kẽ khiến khó so sánh; cuộc thi chưa mở vẫn ghi "View Details & Submit" |
| Competition Detail | Bản `/gallery/competitions/{id}` có khung tóm tắt và nút nộp bài | Có hai bản thiết kế khác nhau; mốc đã qua tô hồng như lỗi; "NOW" gắn vào mốc đã qua gần nhất |
| Artwork Submission | Xem trước nhiều ảnh, chọn ảnh bìa, đếm ngược, lỗi rõ | Không kéo thả được; trường bắt buộc không được đánh dấu; hai trình soạn thảo làm form dài |
| Artwork Gallery | Lọc theo tình trạng bán, năm, giải | Cắt tranh; trên điện thoại bộ lọc đẩy tranh xuống cuối màn hình đầu |
| Artwork Detail | Tranh giữ đúng tỷ lệ; có giá, nơi bán, tranh liên quan | Không phóng to; khung bán tranh thiếu nút hành động |
| Exhibition | Thông tin ngày, nơi, tranh trưng bày đầy đủ | Nhảy cấp tiêu đề h1 → h3 |
| Marketplace, Shopping Cart, Checkout | N/A | Ngoài phạm vi theo tài liệu nghiệp vụ |
| User Profile | Dùng chung hệ component của khu quản trị | Không có vấn đề lớn trong phần đã xem |

![Trang chủ hiện tại](images/hien-trang-01-trang-chu.jpg)
*Hiện trạng: trang chủ. Các tranh hình đồi và mặt trời là ảnh giữ chỗ của dữ liệu mẫu, không tính là lỗi giao diện.*

![Danh sách tranh hiện tại](images/hien-trang-02-gallery-tranh-bi-cat.jpg)
*Hiện trạng: danh sách tranh trên desktop và điện thoại.*

![Chi tiết tranh hiện tại](images/hien-trang-03-chi-tiet-tranh.jpg)
*Hiện trạng: chi tiết tranh, không có phóng to.*

![Hai trang chi tiết cuộc thi](images/hien-trang-04-hai-trang-chi-tiet-cuoc-thi.jpg)
*Hiện trạng: `/competitions/{id}` (trái) và `/gallery/competitions/{id}` (phải), hai thiết kế cho cùng một loại trang.*

## 7. Đánh giá từng trang: khu quản trị

| Trang | Làm tốt | Vấn đề chính |
|---|---|---|
| Dashboard | Staff thấy ngay việc cần xử lý; Teacher thấy số bài còn phải chấm | Admin không có khối "Needs attention"; có ba mục trùng menu tài khoản |
| Competition Management | Mốc thời gian rõ, có giải thích | Form dài; tóm tắt lỗi không nêu tên trường |
| Submission Management | Lọc rất đầy đủ | Tám bộ lọc luôn mở; bảng khó đọc trên điện thoại |
| Artist (Student) Management | Danh sách và trạng thái rõ, có nhập CSV | Trạng thái viết hoa theo enum |
| Judge (Teacher) Management | Có trang Team và danh sách giám khảo trong cuộc thi | Không có vấn đề lớn trong phần đã xem |
| Judging & Scoring | Tranh cạnh form, có trọng số, điểm tổng, phóng to | Không có bài kế tiếp; nút lưu ở cuối form dài; điểm tổng nằm giữa form |
| Award Management | Danh sách gọn, màu riêng cho giải | Không có vấn đề lớn trong phần đã xem |
| Exhibition Management | Thang trạng thái và nút Accept / Reject ngay trên bài | Chưa kiểm tra được bước xác nhận |
| Artwork Management | Tình trạng bán hiển thị cùng tranh | Nhãn viết hoa lẫn viết thường |
| Order (Sales) Management | Tiền còn nợ sinh viên được nhấn rõ | Không có đơn hàng online, đúng với phạm vi |
| User & Role | Nhật ký thao tác, tài khoản theo vai trò | Vai trò hiển thị dạng enum |

![Màn hình chấm điểm](images/hien-trang-05-cham-diem.jpg)
*Hiện trạng: nút "Save my grade" nằm sau ba trình soạn thảo.*

![Khu quản trị trên điện thoại](images/hien-trang-06-dashboard-dien-thoai.jpg)
*Hiện trạng trên điện thoại: bài của giám khảo, bài của staff và form tạo cuộc thi.*

![Dashboard Staff](images/hien-trang-07-dashboard-staff.jpg)
*Hiện trạng: dashboard Staff, nên giữ.*

## 8. Chất lượng component

| Component | Công khai | Quản trị | Nhận xét |
|---|---|---|---|
| Button | Trung bình | Tốt | Công khai trộn nút vuông đen và nút bo tròn |
| Card | Yếu | Tốt | Thẻ tranh cắt ảnh và mờ khi rê chuột |
| Table | Không dùng nhiều | Tốt trên desktop | Yếu trên điện thoại |
| Form | Tốt | Khá | Lỗi tại trường rõ; phần tóm tắt lỗi thì không |
| Modal | Ít dùng | Tốt | Hộp xác nhận và trình phóng to tranh |
| Dropdown | Trung bình | Tốt | Mega menu trải hết chiều ngang nhưng chỉ có sáu liên kết |
| Tabs / bộ chọn | Ít dùng | Tốt | Bộ chọn khoảng thời gian rõ |
| Toast | Không có | Không có | Thông báo ngay trong trang là đủ, không cần thêm |
| Pagination | Đạt | Đạt | Không có vấn đề trong phần đã xem |
| Loading | Thiếu | Một phần | Biểu đồ có "Loading…"; nút submit thì không |
| Empty state | Tốt | Tốt | Có hướng dẫn |
| Status badge | Yếu | Trung bình | Một trạng thái có nhiều cách ghi |

## 9. Tương tác và chuyển động

| Hiệu ứng | Loại | Kết luận |
|---|---|---|
| Phóng to tranh | Hữu ích | Mở rộng ra trang công khai |
| Cập nhật trực tiếp khi có thay đổi | Hữu ích | Giữ |
| Thanh tiến độ chấm bài | Hữu ích | Đưa vào màn hình chấm |
| Dải chữ chạy đầu trang | Trang trí, gây phân tâm | Thay bằng một dòng tĩnh |
| Carousel 5 ảnh tự chạy | Trang trí, làm chậm trang | Thay bằng một tác phẩm |
| Làm mờ tranh khi rê chuột | Phản tác dụng | Bỏ |
| Chuyển trang, thẻ nghiêng 3D, hạt bay | Chưa có | Không thêm |

## 10. Những phần nên giữ

Hệ token `--ifa-*`, menu trái, khối "Needs attention", bảng số liệu, thang trạng thái, khung vàng cho tranh đoạt giải, nhãn tranh ở `/gallery`, trình phóng to, báo cáo, và việc toàn bộ font và thư viện nằm trong dự án.
