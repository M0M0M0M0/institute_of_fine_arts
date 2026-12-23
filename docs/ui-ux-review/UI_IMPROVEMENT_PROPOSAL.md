# Đề xuất cải thiện UI/UX – Institute of Fine Arts

Trạng thái: **đề xuất, chờ phê duyệt. Chưa có dòng code nào được sửa.** Căn cứ: [Đánh giá](UI_UX_AUDIT.md) và [Hướng thiết kế](DESIGN_DIRECTION.md).

## 1. Tóm tắt

- 18 đề xuất: 2 mục P0, 9 mục P1, 5 mục P2, 2 mục P3.
- Tổng công sức ước lượng: 21,5 ngày công FE và 1,5 ngày công BE, chưa tính kiểm thử.
- Không đề xuất nào cần đổi database. Ba mục cần sửa controller hoặc logic hiển thị: U04, U06, U14.
- Toàn bộ giao diện web nằm trong `src/`. Duyệt bất kỳ mục nào cũng có nghĩa là cho phép sửa view, CSS hoặc JS trong thư mục đó.

Mức ưu tiên: **P0** ảnh hưởng mọi trang hoặc chức năng cốt lõi; **P1** cản trở công việc chính hoặc gây hiểu nhầm; **P2** nên làm; **P3** hoàn thiện. Không phát hiện lỗi nào khiến một luồng bị chặn hoàn toàn.

## 2. Bảng vấn đề

| Mã | Trang | Vấn đề hiện tại | Mức độ | Giải pháp đề xuất | Nguồn tham khảo |
|---|---|---|---|---|---|
| U01 | Mọi trang công khai | Logo 3,13 MB cho khung 120×80; trang chủ dùng ảnh gốc thay vì ảnh thu nhỏ | P0 | Dùng logo SVG hoặc PNG đã thu nhỏ; ảnh trong lưới dùng bản `/thumb` | Không cần thư viện |
| U02 | Gallery, Homepage | Tranh bị cắt thành hình vuông và mờ đi khi rê chuột; dư dấu `}` làm mất kiểu menu | P0 | Giữ đúng tỷ lệ trên nền đá; bỏ hiệu ứng mờ; xóa dấu dư | `.artwork-frame` có sẵn; React Bits Masonry |
| U03 | Toàn bộ khu công khai | Hai hệ giao diện chồng nhau, ba kiểu chữ, font thiếu file và thiếu dấu tiếng Việt | P1 | Gộp về token `--ifa-*`; một font serif có tiếng Việt cho tiêu đề | Hướng A |
| U04 | Competition Detail | Hai trang, hai thiết kế cho cùng một cuộc thi | P1 | Giữ `/gallery/competitions/{id}`, trang cũ chuyển hướng về đó | Stripe DetailPage |
| U05 | Artwork Detail | Không phóng to được; khung bán tranh thiếu nút | P1 | Dùng lại trình phóng to; thêm nút chính "See the exhibition" | Aceternity Lens; Motion Primitives Morphing Dialog |
| U06 | Judging & Scoring | Lưu xong ở lại bài cũ; nút lưu cách đầu trang 1.712 px | P1 | Thanh cố định cuối màn hình có điểm tổng, "Save" và "Save and grade next" | Aceternity Stateful Button; Linear |
| U07 | Cả hai khu vực | Một trạng thái có nhiều cách ghi; hiện nguyên tên enum | P1 | Một bảng nhãn, một partial cho badge | Cult UI Halo Badge (chỉ tham khảo hình thức) |
| U08 | Homepage | Banner dùng tranh kinh điển, tự chạy; không nói website làm gì | P1 | Một tác phẩm đoạt giải của sinh viên, một câu giới thiệu, hai nút | Apple; Aceternity Focus Cards |
| U09 | Khu công khai | Không có liên kết bỏ qua menu; chữ tương phản 3,54:1; nội dung tự chạy không dừng được | P1 | Bổ sung bốn điểm tiếp cận cơ bản | Dashboard hiện tại |
| U10 | Submissions, Entries, Gallery trên điện thoại | Bộ lọc chiếm hết màn hình đầu; cột trạng thái bị khuất | P1 | Bộ lọc thu vào khay; mỗi dòng bảng thành một mục có trạng thái | Bootstrap Offcanvas; Cult UI Family Drawer |
| U11 | Các form dài | Tóm tắt lỗi lặp một câu sáu lần, không nêu trường; nút gửi không báo đang xử lý | P1 | Tóm tắt có tên trường và liên kết; nút chuyển sang "Saving…" | Aceternity Stateful Button |
| U12 | Header | Ô tìm kiếm chỉ tìm cuộc thi; đăng nhập chỉ là biểu tượng; mega menu chỉ có sáu liên kết | P2 | Tìm cả tranh; ghi chữ "Log in"; menu nhỏ | Animate UI Navigation Menu |
| U13 | Competition Listing | Bố cục xen kẽ trái phải; nút ghi sai với cuộc thi chưa mở | P2 | Lưới thẻ có cùng thứ tự thông tin; nút theo trạng thái | Behance |
| U14 | Mốc thời gian cuộc thi | Mốc đã qua tô hồng như lỗi; "NOW" gắn vào mốc đã qua | P2 | Mốc đã qua màu trung tính kèm dấu tích; làm nổi mốc kế tiếp | Aceternity Timeline |
| U15 | Artwork Submission | Không kéo thả; không đánh dấu trường bắt buộc | P2 | Vùng thả ảnh; nhãn "Required"; chia ba phần rõ ràng | Không tìm thấy mẫu phù hợp trong các nguồn đã đọc |
| U16 | Admin Dashboard | Ba mục trùng menu tài khoản; không có việc cần chú ý | P2 | Bỏ My profile, Change password, Log out; giữ Import students | Khối "Needs attention" của Staff |
| U17 | Khu công khai | Thiếu phản hồi nhẹ khi thao tác | P3 | Viền thẻ khi rê chuột hoặc focus, ảnh mờ dần khi mở trình phóng to | Motion Primitives; Animate UI Image Zoom |
| U18 | Các view công khai | 65 inline style; khung bản đồ trống ở Contact | P3 | Chuyển vào class; thay khung trống bằng địa chỉ và liên kết bản đồ | Không cần |

## 3. Mockup

Tất cả hình dưới đây là **đề xuất, không phải giao diện đã triển khai**. Tên, giá và ngày chỉ để minh họa.

![Mockup trang chủ](images/mockup-01-trang-chu.jpg)
*MOCKUP – trang chủ: U02, U03, U08.*

![Mockup chi tiết tranh](images/mockup-02-chi-tiet-tranh.jpg)
*MOCKUP – chi tiết tranh: U05.*

![Mockup chấm điểm](images/mockup-03-cham-diem.jpg)
*MOCKUP – chấm điểm: U06. Hình đã lược bỏ thanh công cụ soạn thảo và ghi chú từng tiêu chí; cả hai vẫn được giữ, ở dạng thu gọn.*

![Mockup danh sách trên điện thoại](images/mockup-04-danh-sach-dien-thoai.jpg)
*MOCKUP – danh sách bài trên điện thoại: U07, U10.*

## 4. Chi tiết từng đề xuất

### U01 (P0) – Mọi trang công khai

| | |
|---|---|
| **Vì sao cần đổi** | Logo chiếm khoảng 72% dung lượng của `/gallery/all`. |
| **Lợi ích cho người dùng** | Trang mở nhanh hơn, nhất là trên mạng di động. |
| **Thay đổi cụ thể** | Thay `logo.png` bằng `wordmark-ink.svg` (8 KB, có sẵn) hoặc bản PNG 240×160. Đổi `src` ở lưới tranh trang chủ. Tải chậm các ảnh dưới màn hình đầu. |
| **Component tham khảo** | Không cần. Đây là tối ưu tài nguyên. |
| **Công nghệ** | Razor, file ảnh |
| **Độ khó** | Dễ · FE 0,25 ngày |
| **Ảnh hưởng Backend / Database** | Không |
| **Hoàn thành khi** | Logo dưới 30 KB; `/gallery/all` tải lần đầu dưới 1,5 MB |

### U02 (P0) – Gallery, Homepage

| | |
|---|---|
| **Vì sao cần đổi** | Website mỹ thuật mà không cho xem trọn tranh là hỏng ở chức năng cốt lõi. |
| **Lợi ích cho người dùng** | Người xem đánh giá đúng bố cục của tác phẩm; sinh viên thấy bài của mình được tôn trọng. |
| **Thay đổi cụ thể** | Gộp hai khai báo `.artwork-card` thành một, dùng `object-fit: contain`. Sửa cú pháp quanh dòng 106 của `public-fe101.css`. |
| **Component tham khảo** | [React Bits Masonry](https://reactbits.dev/components/masonry): lấy ý tưởng giữ tỷ lệ, không lấy hiệu ứng bay vào. |
| **Công nghệ** | CSS |
| **Độ khó** | Dễ · FE 0,5 ngày |
| **Ảnh hưởng Backend / Database** | Không |
| **Hoàn thành khi** | Tranh dọc 0,68 và tranh ngang 1,69 đều hiện trọn vẹn ở 390 và 1440 px |

### U03 (P1) – Toàn bộ khu công khai

| | |
|---|---|
| **Vì sao cần đổi** | Đây là gốc của phần lớn lỗi thiếu nhất quán. Sửa từng trang mà không gộp thì lỗi sẽ quay lại. |
| **Lợi ích cho người dùng** | Website và khu quản trị trông như một sản phẩm; tên có dấu hiển thị đúng. |
| **Thay đổi cụ thể** | Chuyển biến `--art-*` thành bí danh của `--ifa-*`, rồi thay dần từng nhóm: nút, thẻ, tiêu đề, form. Xóa quy tắc trùng sau mỗi nhóm. |
| **Component tham khảo** | Không cần component. Tham khảo cách Stripe dùng một bộ quy tắc chung. |
| **Công nghệ** | CSS, file font đặt trong dự án |
| **Độ khó** | Trung bình · FE 4 ngày |
| **Ảnh hưởng Backend / Database** | Không |
| **Hoàn thành khi** | Chỉ còn một bộ token; chuỗi "Phố cổ Hà Nội – Nguyễn Thị Hưởng" hiển thị liền nét |

### U04 (P1) – Competition Detail

| | |
|---|---|
| **Vì sao cần đổi** | Người dùng thấy trang khác nhau tùy liên kết họ bấm; nhóm phải sửa mọi thứ hai lần. |
| **Lợi ích cho người dùng** | Một nơi duy nhất cho thể lệ, thời hạn, kết quả và nút nộp bài. |
| **Thay đổi cụ thể** | Đưa phần còn thiếu của trang cũ (kết quả, người thắng, mốc thời gian) sang trang giữ lại. Đổi mọi liên kết, sau đó thêm chuyển hướng 301. |
| **Component tham khảo** | [Stripe Apps patterns](https://docs.stripe.com/stripe-apps/patterns): thông tin chính bên trái, tóm tắt và hành động bên phải. |
| **Công nghệ** | Razor, Bootstrap grid |
| **Độ khó** | Trung bình · FE 1,5 ngày, BE 0,25 ngày |
| **Ảnh hưởng Backend / Database** | Có, nhỏ: một dòng chuyển hướng và có thể thêm trường vào ViewModel. DB: không |
| **Hoàn thành khi** | Không còn liên kết nào tới trang cũ; URL cũ vẫn mở được |

### U05 (P1) – Artwork Detail

| | |
|---|---|
| **Vì sao cần đổi** | Đây là trang quyết định người xem có muốn mua tranh hay không. |
| **Lợi ích cho người dùng** | Xem được nét cọ, và biết rõ bước tiếp theo: đến triển lãm nào, khi nào, ở đâu. |
| **Thay đổi cụ thể** | Bọc ảnh bằng `.artwork-frame[data-zoom]`. Khung bán tranh có giá, ngày, địa chỉ, câu "Sold at the exhibition, not online" và một nút. Tranh dài thì thông tin neo ở đầu cột. |
| **Component tham khảo** | [Aceternity Lens](https://ui.aceternity.com/components/lens), [Motion Primitives](https://motion-primitives.com/docs/morphing-dialog): lấy ý tưởng xem gần. Dự án đã có mã tương đương. |
| **Công nghệ** | Razor, `site.js` mục 4 |
| **Độ khó** | Dễ · FE 1 ngày |
| **Ảnh hưởng Backend / Database** | Không. Mọi dữ liệu đã có trong trang |
| **Hoàn thành khi** | Phóng to dùng được bằng chuột, chạm và phím; nút hiện khi tranh đang bán |

### U06 (P1) – Judging & Scoring

| | |
|---|---|
| **Vì sao cần đổi** | Giám khảo lặp lại thao tác này cho từng bài. Muốn sang bài kế phải tải lại ba trang: danh sách, chi tiết, form chấm. |
| **Lợi ích cho người dùng** | Chấm liền mạch, luôn thấy điểm tổng và số bài còn lại. |
| **Thay đổi cụ thể** | Thanh dưới `position: sticky`. Ô Strengths mở sẵn; hai ô không bắt buộc và ghi chú từng tiêu chí thu gọn. Cảnh báo khi rời trang mà chưa lưu. Danh sách có nút "Grade" đi thẳng tới form. |
| **Component tham khảo** | [Aceternity Stateful Button](https://ui.aceternity.com/components/stateful-button) cho trạng thái đang lưu; [Linear](https://linear.app) cho cách làm việc tuần tự. |
| **Công nghệ** | Razor, CSS sticky, vanilla JS, Bootstrap Collapse |
| **Độ khó** | Trung bình · FE 1,5 ngày, BE 1 ngày |
| **Ảnh hưởng Backend / Database** | Có: tìm bài chưa chấm kế tiếp trong cùng cuộc thi và chuyển hướng tới đó. DB: không |
| **Hoàn thành khi** | Chấm xong bài 1, một lần bấm là tới bài 2; hết bài thì về danh sách kèm thông báo |

### U07 (P1) – Cả hai khu vực

| | |
|---|---|
| **Vì sao cần đổi** | "Open", "ONGOING", "Open now" và "Open for entries" đang cùng chỉ một trạng thái. |
| **Lợi ích cho người dùng** | Đọc nhanh, không phải đoán các nhãn có khác nhau không. |
| **Thay đổi cụ thể** | Cuộc thi: Upcoming, Open for entries, Closed, Results published. Dùng chữ thường kiểu câu. Áp dụng cả cho vai trò, xếp hạng, tình trạng tranh. |
| **Component tham khảo** | [Cult UI](https://cult-ui.com/docs/components): không cần lấy mã, dự án đã có `.tag-*`. |
| **Công nghệ** | Razor partial và một helper hiển thị |
| **Độ khó** | Dễ · FE 1 ngày |
| **Ảnh hưởng Backend / Database** | Không đổi nghiệp vụ. Có một helper C# chỉ để hiển thị |
| **Hoàn thành khi** | Tìm trong view không còn chỗ in thẳng tên enum |

### U08 (P1) – Homepage

| | |
|---|---|
| **Vì sao cần đổi** | Màn hình đầu chưa trả lời được: đây là gì, tranh của ai, tôi làm gì tiếp. |
| **Lợi ích cho người dùng** | Khách hiểu trong vài giây; sinh viên tìm thấy cuộc thi đang mở ngay. |
| **Thay đổi cụ thể** | Bỏ carousel và dải chữ chạy. Đưa "Enter a competition" lên ngay dưới banner. Sửa dòng chữ lệch tâm ở "Featured Artworks". |
| **Component tham khảo** | [Apple](https://www.apple.com): một thông điệp, tối đa hai nút. [Focus Cards](https://ui.aceternity.com/components/focus-cards): không làm mờ các tranh còn lại. |
| **Công nghệ** | Razor, CSS |
| **Độ khó** | Trung bình · FE 1,5 ngày |
| **Ảnh hưởng Backend / Database** | Không. Tranh lấy từ danh sách người thắng đã có trong trang chủ |
| **Hoàn thành khi** | Màn hình đầu ở 1440 và 390 px có câu giới thiệu và cả hai nút |

### U09 (P1) – Khu công khai

| | |
|---|---|
| **Vì sao cần đổi** | Người dùng bàn phím phải đi qua cả menu ở mỗi trang; chữ xám nhạt khó đọc. |
| **Lợi ích cho người dùng** | Dùng được bằng bàn phím, đọc rõ hơn cho mọi người. |
| **Thay đổi cụ thể** | Chép liên kết bỏ qua menu và viền focus từ khu quản trị. Đổi `#888` sang `#625D53`. Sửa thứ tự tiêu đề. Nếu giữ carousel thì thêm nút dừng. |
| **Component tham khảo** | Khu quản trị của chính dự án đã làm đúng. |
| **Công nghệ** | HTML, CSS |
| **Độ khó** | Dễ · FE 1 ngày |
| **Ảnh hưởng Backend / Database** | Không |
| **Hoàn thành khi** | Chữ đạt tối thiểu 4,5:1; đi hết trang chủ bằng phím Tab luôn thấy vị trí |

### U10 (P1) – Submissions, Entries, Gallery trên điện thoại

| | |
|---|---|
| **Vì sao cần đổi** | Bảng ở trang Entries bắt đầu tại 733 px, và trạng thái nằm ngoài màn hình 390 px. |
| **Lợi ích cho người dùng** | Mở trang là thấy ngay bài nào cần xử lý. |
| **Thay đổi cụ thể** | Giữ ô tìm kiếm và hai nút lọc nhanh; còn lại vào `.offcanvas-lg`, kèm số bộ lọc đang bật. Dưới 768 px, bảng hiển thị dạng danh sách. Desktop giữ nguyên. |
| **Component tham khảo** | [Bootstrap Offcanvas](https://getbootstrap.com/docs/5.3/components/offcanvas/), có sẵn trong dự án. |
| **Công nghệ** | Razor, CSS, Bootstrap |
| **Độ khó** | Trung bình · FE 2,5 ngày |
| **Ảnh hưởng Backend / Database** | Không |
| **Hoàn thành khi** | Ở 390 px thấy ít nhất hai bài kèm trạng thái mà không cuộn ngang |

### U11 (P1) – Các form dài

| | |
|---|---|
| **Vì sao cần đổi** | Form tạo cuộc thi dài 1.796 px, người dùng phải tự dò lỗi. |
| **Lợi ích cho người dùng** | Sửa lỗi nhanh hơn, tránh bấm gửi hai lần. |
| **Thay đổi cụ thể** | Script dùng chung đọc nhãn của từng trường lỗi để dựng danh sách liên kết. Khóa nút sau khi form hợp lệ. |
| **Component tham khảo** | [Stateful Button](https://ui.aceternity.com/components/stateful-button), viết lại bằng vài dòng JS. |
| **Công nghệ** | Vanilla JS, jQuery Validation có sẵn |
| **Độ khó** | Dễ · FE 1 ngày |
| **Ảnh hưởng Backend / Database** | Không |
| **Hoàn thành khi** | Bỏ trống sáu mốc thì thấy sáu tên mốc, bấm vào là tới trường đó |

### U12 (P2) – Header

| | |
|---|---|
| **Vì sao cần đổi** | Khách gõ tên tranh vào ô tìm kiếm chính sẽ không thấy kết quả. |
| **Lợi ích cho người dùng** | Tìm đúng thứ cần và nhận ra nút đăng nhập. |
| **Thay đổi cụ thể** | Bước 1: đổi nhãn và menu. Bước 2, tùy chọn: thêm nhóm kết quả tranh vào trang tìm kiếm. |
| **Component tham khảo** | [Animate UI primitives](https://animate-ui.com/docs/primitives), chỉ tham khảo hành vi menu. |
| **Công nghệ** | Razor, CSS |
| **Độ khó** | Dễ · FE 0,5 ngày; bước 2 thêm BE 1 ngày |
| **Ảnh hưởng Backend / Database** | Bước 1 không. Bước 2 có |
| **Hoàn thành khi** | Bước 1: trên điện thoại đọc được chữ "Log in" |

### U13 (P2) – Competition Listing

| | |
|---|---|
| **Vì sao cần đổi** | Khó so sánh thời hạn giữa các cuộc thi. |
| **Lợi ích cho người dùng** | Quét nhanh cuộc thi nào còn mở và còn bao lâu. |
| **Thay đổi cụ thể** | Mỗi thẻ: ảnh, trạng thái, số ngày còn lại, tên, số bài. Sắp mở thì ghi "See the details". Bỏ câu trích dở dang "Our sponsor:". |
| **Component tham khảo** | [Behance](https://www.behance.net/galleries/illustration): lưới đều kèm nút lọc. |
| **Công nghệ** | Razor, Bootstrap grid |
| **Độ khó** | Dễ · FE 1 ngày |
| **Ảnh hưởng Backend / Database** | Không |
| **Hoàn thành khi** | Tám cuộc thi hiện trong hai hàng ở 1440 px |

### U14 (P2) – Mốc thời gian cuộc thi

| | |
|---|---|
| **Vì sao cần đổi** | Lễ trao giải ngày 19/12 vẫn ghi NOW vào ngày 23/12. |
| **Lợi ích cho người dùng** | Biết đúng cuộc thi đang ở đâu và sắp tới là gì. |
| **Thay đổi cụ thể** | Đổi màu `.timeline-item.is-past`. Đổi nhãn "NOW" thành "Latest", thêm "Next" cho mốc kế tiếp. |
| **Component tham khảo** | [Aceternity](https://ui.aceternity.com/components), chỉ tham khảo thứ bậc. |
| **Công nghệ** | CSS, `CompetitionTimeline.cs` |
| **Độ khó** | Dễ · FE 0,25 ngày, BE 0,25 ngày |
| **Ảnh hưởng Backend / Database** | Có, nhỏ: logic hiển thị. DB: không |
| **Hoàn thành khi** | Không mốc nào đã qua còn ghi NOW |

### U15 (P2) – Artwork Submission

| | |
|---|---|
| **Vì sao cần đổi** | Đây là hành động quan trọng nhất của sinh viên, thường làm sát hạn. |
| **Lợi ích cho người dùng** | Ít sai sót, tự tin khi gửi. |
| **Thay đổi cụ thể** | Bọc ô chọn file bằng vùng thả và giữ `<input type=file>` thật. Ba phần: Pictures, About the painting, Accompanying text. Không tách thành nhiều trang. |
| **Component tham khảo** | Tự làm trên `upload-preview.js` sẵn có. |
| **Công nghệ** | HTML Drag and Drop, vanilla JS |
| **Độ khó** | Trung bình · FE 1,5 ngày |
| **Ảnh hưởng Backend / Database** | Không |
| **Hoàn thành khi** | Vẫn nộp được khi tắt kéo thả và khi chỉ dùng bàn phím |

### U16 (P2) – Admin Dashboard

| | |
|---|---|
| **Vì sao cần đổi** | Chỗ quan trọng nhất đang dành cho chức năng ít dùng. |
| **Lợi ích cho người dùng** | Admin thấy ngay phần có ích. |
| **Thay đổi cụ thể** | Trước mắt chỉ gỡ mục trùng. Khối cảnh báo cho Admin để sau, vì cần chọn số liệu và có thể cần BE. |
| **Component tham khảo** | Component sẵn có trong dự án. |
| **Công nghệ** | Razor |
| **Độ khó** | Dễ · FE 0,5 ngày |
| **Ảnh hưởng Backend / Database** | Không ở bước này |
| **Hoàn thành khi** | Mỗi chức năng tài khoản chỉ còn một lối vào |

### U17 (P3) – Khu công khai

| | |
|---|---|
| **Vì sao cần đổi** | Giúp nhận ra phần nào bấm được. Không làm nếu các mục trên chưa xong. |
| **Lợi ích cho người dùng** | Cảm giác phản hồi rõ hơn. |
| **Thay đổi cụ thể** | Hai hiệu ứng 150–250 ms bằng CSS. Không đếm số, không nghiêng 3D. |
| **Component tham khảo** | [Motion Primitives](https://motion-primitives.com), [Animate UI](https://animate-ui.com/docs/primitives). |
| **Công nghệ** | CSS transition |
| **Độ khó** | Dễ · FE 1 ngày |
| **Ảnh hưởng Backend / Database** | Không |
| **Hoàn thành khi** | Tắt hoàn toàn khi chọn giảm chuyển động |

### U18 (P3) – Các view công khai

| | |
|---|---|
| **Vì sao cần đổi** | Khó bảo trì, và khung trống trông như trang bị lỗi. |
| **Lợi ích cho người dùng** | Contact có thông tin dùng được. |
| **Thay đổi cụ thể** | Làm cùng lúc với U03 cho từng view. Giữ lại các giá trị động bắt buộc phải inline. |
| **Component tham khảo** | Không cần. |
| **Công nghệ** | Razor, CSS |
| **Độ khó** | Dễ · FE 1 ngày |
| **Ảnh hưởng Backend / Database** | Không |
| **Hoàn thành khi** | Không còn khung trống ở Contact |

## 5. Kết quả nghiên cứu thư viện

React Bits, Aceternity UI, Motion Primitives, Cult UI, Animate UI và Libraries.dev đều dành cho React. Phần lớn còn cần Tailwind hoặc Motion. **Không nên cài thư viện nào vào dự án Razor này.** Chỉ lấy ý tưởng và viết lại bằng CSS, JS thuần hoặc Bootstrap.

| Component | Nguồn | Mục đích | Giá trị | Dùng ở đâu | Chi phí viết lại | Kết luận |
|---|---|---|---|---|---|---|
| Masonry | [React Bits](https://reactbits.dev/components/masonry) | Lưới ảnh nhiều tỷ lệ | Xem trọn tranh | Gallery | Thấp nếu dùng khung cố định và `contain` | Lấy ý tưởng |
| Lens | [Aceternity](https://ui.aceternity.com/components/lens) | Kính lúp khi rê chuột | Xem chi tiết | Artwork Detail | Trung bình | Không cần, đã có trình phóng to và dùng được trên màn hình chạm |
| Stateful Button | [Aceternity](https://ui.aceternity.com/components/stateful-button) | Nút có trạng thái đang xử lý | Tránh gửi hai lần | Form, chấm điểm | Thấp | Nên làm |
| Focus Cards | [Aceternity](https://ui.aceternity.com/components/focus-cards) | Làm mờ thẻ không được chọn | Thấp | – | Thấp | Không dùng, vì làm mờ tranh khác |
| Timeline | [Aceternity](https://ui.aceternity.com/components) | Trình bày theo mốc | Thứ bậc rõ | Competition Detail | Thấp | Chỉ chỉnh bản có sẵn |
| Morphing Dialog | [Motion Primitives](https://motion-primitives.com/docs/morphing-dialog) | Ảnh nhỏ mở thành khung lớn | Giữ ngữ cảnh | Trình phóng to | Cao nếu làm đủ | Chỉ dùng hiệu ứng mờ dần |
| Image Comparison | [Motion Primitives](https://motion-primitives.com/docs/image-comparison) | So hai ảnh bằng thanh trượt | Thấp với dữ liệu hiện có | – | Trung bình | Không dùng |
| Family Drawer, Side Panel | [Cult UI](https://cult-ui.com/docs/components) | Khay nội dung phụ | Giải phóng màn hình | Bộ lọc điện thoại | Thấp với Offcanvas | Dùng Bootstrap Offcanvas |
| Counting Number, Tilt, Particles | [Animate UI](https://animate-ui.com/docs/primitives) | Trang trí | Thấp | – | Thấp đến trung bình | Không dùng |
| Liquid Metal, Border beam | [Libraries.dev](https://libraries.dev) | Hiệu ứng nền và viền | Thấp | – | Cao | Không dùng |

Mức độ nghiên cứu: các trang trên được đọc ở phần mô tả và ví dụ, không chạy thử mã nguồn. Animate UI chỉ đọc danh mục.

## 6. Những việc không nên làm

- Chuyển sang React, Tailwind hoặc cài các thư viện trên.
- Thêm giỏ hàng hay thanh toán online, vì trái với phạm vi đã chốt.
- Làm lại khu quản trị.
- Thêm chế độ tối, chuyển trang có hiệu ứng, cuộn song song hoặc con trỏ tùy chỉnh.

