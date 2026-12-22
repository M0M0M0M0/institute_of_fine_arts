# PHẦN 1 – PHÂN TÍCH NGHIỆP VỤ (Business Analysis)

**Dự án:** Institute of Fine Arts – Website quản lý cuộc thi vẽ tranh, bài dự thi, chấm bài, trao giải, triển lãm & bán tranh
**Loại dự án:** eProject – Aptech Semester 3
**Nhóm:** 5 thành viên (2 Backend – BE1 kiêm trưởng nhóm, 2 Frontend, 1 QA; xem file 03 mục 0)
**Thời gian:** 4 tuần (28 ngày)
**Công nghệ (đã chốt theo yêu cầu giảng viên):** .NET 10 – ASP.NET Core MVC (C#), Entity Framework Core, Razor + Bootstrap 5, SQL Server. Upload/Download ảnh bằng **File I/O (`System.IO`)** vào thư mục `uploads/`.
**Tài liệu nguồn** (trong `docs/requirements/`): `EN_Institute of Fine Arts.doc` (bản gốc tiếng Anh), `VN_De bai - Hoc vien My thuat.docx` (bản dịch), `VN_Dac ta du an.docx` (đặc tả eProject).

> **Cập nhật 19–20/11/2026 (thay đổi lớn, đã chốt với nhóm):**
> - **Vai trò:** bỏ MANAGER (gộp phần xem tổng quan vào STAFF); thêm **TEACHER** = giáo viên chuyên môn, người chấm bài trong **ban giám khảo**. STAFF = người vận hành, **không chấm bài**. Một người làm cả hai việc dùng hai tài khoản riêng, mọi thao tác được ghi nhật ký.
> - **Ban giám khảo** cho từng cuộc thi; **chấm theo tiêu chí có trọng số** (điểm 0–100 từng tiêu chí, nhận xét riêng); điểm của bài = trung bình ban giám khảo; xếp loại suy ra từ điểm theo **ngưỡng** do Admin đặt.
> - **Trao giải tự động** theo xếp hạng điểm khi công bố (đồng hạng nhận cùng giải); Staff chỉ công bố và thu hồi giải khi có vi phạm.
> - **Ảnh:** JPG/PNG/WebP, tối đa **10 MB/ảnh**, **1–5 ảnh/bài** (cùng một tác phẩm).
> - **Nhật ký** gắn với từng cuộc thi / triển lãm / bài / tài khoản.
> Các mục bị ảnh hưởng ghi chú "(cập nhật 11/2026)".

> Tài liệu này là đầu vào cho: Phần 2 (Thiết kế CSDL/kiến trúc), Phần 3 (Kế hoạch & phân công), Phần 4 (Kiểm thử). Mọi tên Role, Entity, mã Module (M01–M11), mã chức năng (F-Mxx-yy), quy tắc (BR-xx), màn hình (SCR-xx), báo cáo (RPT-xx) trong tài liệu này là **chuẩn chung** cho cả dự án.

---

## Mục lục

1. [Tóm tắt bài toán, mục tiêu & phạm vi](#1-tóm-tắt-bài-toán-mục-tiêu--phạm-vi)
2. [Stakeholders, Actors & Ma trận phân quyền](#2-stakeholders-actors--ma-trận-phân-quyền)
3. [Danh sách chức năng (M01–M11, M12+, M21–M22)](#3-danh-sách-chức-năng)
4. [Quy tắc nghiệp vụ (BR-xx) & vòng đời trạng thái](#4-quy-tắc-nghiệp-vụ-business-rules)
5. [Use case chính](#5-use-case-chính)
6. [User stories & Acceptance criteria](#6-user-stories--acceptance-criteria)
7. [Danh sách báo cáo](#7-danh-sách-báo-cáo)
8. [Yêu cầu phi chức năng](#8-yêu-cầu-phi-chức-năng)
9. [Danh sách màn hình](#9-danh-sách-màn-hình-screen-list)
10. [Điểm mơ hồ, giả định & câu hỏi DOUBT](#10-điểm-mơ-hồ-giả-định--câu-hỏi-doubt)
11. [Glossary Anh – Việt](#11-glossary-anh--việt)
12. [Phụ lục: Truy vết yêu cầu đề bài → chức năng](#12-phụ-lục-ma-trận-truy-vết-yêu-cầu-traceability)

---

## 1. Tóm tắt bài toán, mục tiêu & phạm vi

### 1.1 Tóm tắt bài toán

"Institute of Fine Arts" là học viện đào tạo hội họa, hoạt hình. Trong khóa học, học viện tổ chức **các cuộc thi vẽ tranh**; **mọi học viên** phải tham gia, sáng tác tranh trên máy tính và nộp dưới dạng **file JPEG**, kèm phần chữ (thơ, trích dẫn, câu chuyện, mô tả). Quá hạn nộp → bài không được chấp nhận, học viên **bị loại**. Sau hạn nộp, giáo viên **đánh giá/xếp loại** bài theo sự sáng tạo + phần chữ, chọn bài tốt nhất để **trao giải**. Trong hệ thống: giáo viên trong **ban giám khảo** (role TEACHER) chấm điểm từng tiêu chí, xếp loại và giải được tính từ điểm (cập nhật 11/2026). Thỉnh thoảng học viện đưa các bức tranh đẹp nhất đi **triển lãm**, tranh được **bán theo giá do học viên đặt**, tiền bán được **trả lại cho học viên**.

**Hiện trạng:** quản lý bằng giấy bút → tra cứu chậm; mỗi khi học viên muốn đổi tranh, nhân viên phải tìm hồ sơ rồi sửa thủ công.

**Giải pháp:** Website (kèm app mobile) của học viện cho phép công bố cuộc thi, học viên tự upload/download/sửa/xóa tranh, ban giám khảo chấm bài online theo tiêu chí, hệ thống tự xếp hạng và trao giải, nhân viên quản lý triển lãm, bán tranh và báo cáo.

### 1.2 Mục tiêu nghiệp vụ

| Mã | Mục tiêu | Chỉ số đo (KPI gợi ý) |
|---|---|---|
| G1 | Số hóa toàn bộ quy trình cuộc thi (công bố → nộp bài → chấm → trao giải) | 100% bài nộp qua website, 0 hồ sơ giấy |
| G2 | Học viên tự phục vụ: nộp, sửa, xóa, tải bài trước hạn | Nhân viên không phải sửa hồ sơ thay học viên |
| G3 | Tự động chặn bài nộp trễ, đảm bảo công bằng | 0 bài được nhận sau hạn |
| G4 | Giảm thời gian chấm & tra cứu | Tìm 1 bài / 1 học viên < 5 giây (tìm kiếm, lọc) |
| G5 | Minh bạch kết quả: xếp loại, nhận xét, giải thưởng hiển thị cho học viên | Học viên xem được kết quả ngay khi công bố |
| G6 | Quản lý tài chính: giá trị giải, giá đề xuất, giá bán, trạng thái trả tiền cho học viên | Không có tranh đã bán mà chưa ghi nhận trả tiền quá hạn |
| G7 | Báo cáo phục vụ quản lý (bài nộp theo kỳ/xếp loại, giải thưởng, doanh thu triển lãm) | Có ≥ 5 báo cáo, lọc theo tham số |

### 1.3 Phạm vi

**In-scope (trong phạm vi):**

| # | Hạng mục |
|---|---|
| 1 | Đăng nhập/đăng xuất, phân quyền 4 role ADMIN, STAFF, TEACHER, STUDENT + khách GUEST (cập nhật 11/2026: bỏ MANAGER, thêm TEACHER) |
| 2 | Trang chủ công khai: cuộc thi sắp/đang diễn ra, tổng bài nộp cuộc thi đang diễn ra, học viên đạt giải cuộc thi trước |
| 3 | Admin quản lý nhân viên (STAFF, TEACHER, ADMIN) và học viên: CRUD + tìm kiếm; Admin quản lý thư viện tiêu chí chấm và ngưỡng xếp loại |
| 4 | Staff quản lý cuộc thi + giải thưởng định nghĩa (CompetitionAward) + ban giám khảo + tiêu chí chấm và trọng số |
| 5 | Student nộp/sửa/xóa/tìm/tải bài dự thi (Submission) bằng File I/O: 1–5 ảnh JPG/PNG/WebP của cùng tác phẩm |
| 6 | Teacher (ban giám khảo) chấm bài: điểm 0–100 từng tiêu chí + nhận xét; kết quả = trung bình ban, xếp loại BEST/BETTER/GOOD/MODERATE/NORMAL theo ngưỡng, hoặc DISQUALIFIED |
| 7 | Trao giải (AwardIssued): hệ thống tự trao theo xếp hạng điểm khi Staff công bố; Staff thu hồi khi có vi phạm |
| 8 | Staff quản lý triển lãm (Exhibition); quản lý tranh gửi triển lãm (ExhibitionEntry), bán tranh, khách mua (Customer), trả tiền cho học viên |
| 9 | Staff xem tổng quan toàn bộ dữ liệu (dashboard, biểu đồ, báo cáo) – phần trước đây của Manager; nhật ký hoạt động gắn theo cuộc thi / triển lãm / bài / tài khoản |
| 10 | Báo cáo & thống kê (lọc theo cuộc thi, khoảng thời gian, xếp loại...) |
| 11 | Giao diện responsive (Bootstrap 5), **tiếng Anh** (ngôn ngữ chính – sản phẩm được team nước ngoài chấm); giao diện tiếng Việt đã bỏ (M19) |

**Out-of-scope (ngoài phạm vi):**

| # | Hạng mục | Lý do |
|---|---|---|
| 1 | Thanh toán online (cổng VNPay/PayPal…) khi bán tranh | Đề bài chỉ yêu cầu *ghi nhận* giá bán, khách mua, đã trả tiền hay chưa |
| 2 | Quản lý lớp học, thời khóa biểu, điểm danh, học phí | Đề bài chỉ nhắc "lớp/môn phụ trách" như thông tin mô tả |
| 3 | Học viên tự đăng ký tài khoản công khai | Tài khoản do Admin cấp (giả định A-01); có thể là M12 Could |
| 4 | API công khai cho bên thứ ba | Có app mobile Flutter (giá trị cộng thêm) dùng API riêng của hệ thống, không mở cho bên thứ ba |
| 5 | Lưu ảnh trên cloud (S3…) | Đề bài bắt buộc File I/O → lưu ổ đĩa cục bộ `uploads/`. (Push cho app mobile dùng Firebase là phần **tùy chọn**, tắt mặc định; không cấu hình thì hệ thống vẫn chạy đủ – BR-54) |
| 6 | Chỉnh sửa ảnh online (crop, filter) | Học viên vẽ trên máy riêng rồi nộp ảnh (JPG/PNG/WebP) |
| 7 | Bán tranh online cho khách (giỏ hàng) | Việc bán diễn ra tại triển lãm, hệ thống chỉ ghi nhận |
| 8 | Triển lãm ngoài nước | Đề bài: "triển lãm trong nước" |

---

## 2. Stakeholders, Actors & Ma trận phân quyền

### 2.1 Stakeholders

| Stakeholder | Vai trò | Quan tâm chính |
|---|---|---|
| Ban lãnh đạo học viện (2 nhà sáng lập) | Khách hàng / Sponsor | Tự động hóa, báo cáo, uy tín học viện |
| Quản trị viên (Admin) | Người dùng | Quản lý tài khoản nhân viên, giáo viên, học viên; thư viện tiêu chí chấm, ngưỡng xếp loại; nhật ký |
| Nhân viên vận hành (Staff) | Người dùng | Tạo cuộc thi, chọn ban giám khảo và tiêu chí, công bố kết quả, triển lãm, bán tranh, xem tổng quan & báo cáo (gồm phần trước đây của Manager) |
| Giáo viên / giám khảo (Teacher) | Người dùng | Chấm bài theo tiêu chí cho các cuộc thi mình trong ban giám khảo |
| Học viên (Student) | Người dùng | Nộp bài dễ dàng, xem kết quả, nhận tiền bán tranh |
| Khách (Guest) | Người dùng ẩn danh | Xem thông tin cuộc thi, học viên đạt giải |
| Khách mua tranh (Customer) | Đối tượng dữ liệu (không đăng nhập) | Thông tin được lưu khi mua tranh |
| Nhóm eProjects (Aptech) | Người chấm/hướng dẫn | Tài liệu đầy đủ, đúng hạn, trả lời DOUBT |

### 2.2 Actors

| Mã Role | Tên | Mô tả | Cách có tài khoản |
|---|---|---|---|
| GUEST | Khách | Chưa đăng nhập, chỉ xem trang chủ & trang công khai | – |
| STUDENT | Học viên | Xem cuộc thi, nộp/sửa/xóa bài, xem kết quả, giải, triển lãm của mình | Admin tạo (M04) |
| STAFF | Nhân viên vận hành | Xem học viên, quản lý cuộc thi (ban giám khảo, tiêu chí, giải), công bố kết quả, thu hồi giải, triển lãm, bán tranh, dashboard & báo cáo. **Không chấm bài.** | Admin tạo (M03) |
| TEACHER | Giáo viên / giám khảo | Chấm bài các cuộc thi mình trong ban giám khảo (chỉ thấy bài sau hạn nộp); xem cuộc thi, triển lãm (read-only) | Admin tạo (M03) |
| ADMIN | Quản trị viên | Quản lý tài khoản & hồ sơ nhân viên, học viên; thư viện tiêu chí, ngưỡng xếp loại; nhật ký; xem bài dự thi (chỉ đọc); sửa sai sau công bố (loại bài, mở lại kết quả); hủy giao dịch bán chưa trả | Tạo sẵn bằng script seed; Admin có thể tạo thêm Admin |
| SYSTEM | Hệ thống (actor phụ) | Tự tính trạng thái cuộc thi theo ngày, chặn nộp trễ, tính điểm trung bình / xếp loại / xếp hạng, tự trao giải khi công bố, ghi log | – |

> Mỗi Account có **đúng 1 role** (giả định A-02). Account của ADMIN/STAFF/TEACHER có StaffProfile (hồ sơ nhân viên dùng chung); Account của STUDENT có StudentProfile. Một người vừa vận hành vừa chấm bài dùng **hai tài khoản** (một STAFF, một TEACHER) – không xử lý đặc biệt trong phân quyền, mọi thao tác (đăng nhập, xem bài, sửa cuộc thi, chấm) được ghi nhật ký để truy vết (chốt 19/11/2026).

### 2.3 Ma trận phân quyền chi tiết (Role × Chức năng)

Ký hiệu: **C** = Create, **R** = Read/xem, **U** = Update, **D** = Delete, **S** = Search/lọc, **–** = không có quyền, **(own)** = chỉ dữ liệu của chính mình, **(pub)** = chỉ dữ liệu đã công bố.

| Đối tượng / Chức năng | GUEST | STUDENT | STAFF | TEACHER | ADMIN |
|---|---|---|---|---|---|
| Trang chủ công khai (M02) | R | R | R | R | R |
| Đăng nhập, đổi mật khẩu, hồ sơ cá nhân (M01) | Đăng nhập | R/U (own) | R/U (own) | R/U (own) | R/U (own) |
| Account + StaffProfile (nhân viên, giáo viên) (M03) | – | – | R, S (trang Team) | – | C, R, U, D, S |
| Account + StudentProfile (học viên) (M04) | – | R/U hạn chế (own) | R, S | – | C, R, U, D, S |
| Reset mật khẩu / khóa tài khoản | – | – | – | – | U |
| Competition (M05) | R, S (pub, tóm tắt) | R (sắp tới, đang diễn ra); S ở trang công khai | C, R, U, D, S; công bố kết quả | R, S | R, S (trang công khai); R kết quả đã công bố (`/admin/results`), **mở lại kết quả** |
| CompetitionAward – giải định nghĩa (M05) | R (pub) | R | C, R, U, D | R | R (trang công khai) |
| Ban giám khảo, tiêu chí & trọng số của cuộc thi (M21) | – | – | C, R, U, D | R | R (qua bảng điểm của bài) |
| Thư viện tiêu chí (M21) | – | – | R | R | C, R, U, D |
| Ngưỡng xếp loại (M21) | – | – | – | – | R, U |
| Submission – bài dự thi (M06) | R (ảnh + tên tranh của bài đạt giải/BEST đã công bố), không có phần chữ và nhận xét | C (chỉ khi đang STUDYING), R, U, D, S (own); R (ảnh bài BEST/đạt giải đã công bố; nhận xét của bài BEST; không có điểm) | R, S, tải ảnh (cả khi ONGOING); loại bài sau công bố | R, S, tải ảnh: **chỉ cuộc thi mình là giám khảo, sau hạn nộp** | R, tải ảnh (chỉ đọc, mọi bài, có ghi nhật ký – chốt 29/11/2026); loại bài sau công bố |
| Chấm bài của giám khảo (M07) | – | – | – (không chấm) | C, R, U, D (own, khi CLOSED) | – |
| Bảng điểm đầy đủ & kết quả (M07) | – | R (own, sau khi công bố) | R (khi bài đã chấm đủ) | R (cuộc thi mình chấm, sau khi công bố) | R (web, khi bài đã chấm đủ – BR-24) |
| AwardIssued – giải đã trao (M08) | R (pub: tên HV, giải, cuộc thi) | R, S (pub) | R, S, U (ngày/ghi chú), D (thu hồi); hệ thống tự tạo khi công bố | R (pub) | R (kết quả đã công bố) |
| Exhibition – triển lãm (M09) | R (sắp tới – Should) | R, S | C, R, U, D, S, hủy (khi chưa bắt đầu) | R, S | R (trang công khai) |
| ExhibitionInvitation – lời mời triển lãm (M09, BR-51) | – | R, U (đồng ý / từ chối) (own) | C, R, D (thu hồi), S | – | R (nhật ký) |
| ExhibitionEntry – tranh gửi triển lãm (M09) | – | C (đề xuất), R, S, U (giá), D (khi PENDING) (own) | C, R, U, D (có lý do), S | – | U (hủy giao dịch bán chưa trả HV) |
| Customer – khách mua (M09) | – | – | C, R, U, D (khi chưa mua tranh), S | – | – |
| Báo cáo & thống kê (M10) | – | – | R (RPT-01..07) | – | R (RPT-07) |
| Dashboard tổng quan (M11) | – | – | R | R (dashboard giám khảo) | R (dashboard admin) |
| Nhật ký hoạt động (M17) | – | – | R (lịch sử cuộc thi, triển lãm, bài) | – | R (tất cả, lịch sử tài khoản) |

> **Nguyên tắc:** Quyền được kiểm tra ở **cả hai lớp**: URL (`[Authorize(Roles = ...)]` theo từng Area `/admin/**`, `/staff/**`, `/teacher/**`, `/student/**`) và tầng service (quyền sở hữu với dữ liệu "own"; với TEACHER: thuộc ban giám khảo và cuộc thi đã qua hạn nộp – áp dụng cả cho trang, file ảnh và API mobile).

---

## 3. Danh sách chức năng

Độ ưu tiên MoSCoW: **Must** = đề bài yêu cầu trực tiếp; **Should** = bổ sung hợp lý, nên có; **Could** = có thì tốt, làm khi còn thời gian; **Won't** = không làm lần này.

### M01 – Xác thực & tài khoản

| ID | Chức năng | Mô tả | Actor | MoSCoW |
|---|---|---|---|---|
| F-M01-01 | Đăng nhập | Đăng nhập bằng username + mật khẩu; chuyển hướng về dashboard theo role | Tất cả | Must |
| F-M01-02 | Đăng xuất | Hủy session, quay về trang chủ | Tất cả (đã đăng nhập) | Must |
| F-M01-03 | Phân quyền theo role | Chặn truy cập URL không đúng role (403), menu hiển thị theo role | SYSTEM | Must |
| F-M01-04 | Đổi mật khẩu | Nhập mật khẩu cũ, mới, xác nhận | Tất cả (đã đăng nhập) | Should |
| F-M01-05 | Xem/cập nhật hồ sơ cá nhân | Xem thông tin của mình; sửa SĐT, địa chỉ (không sửa role, họ tên, mã HV) | Tất cả (đã đăng nhập) | Should |
| F-M01-06 | Chặn tài khoản bị khóa | Account `active = false` không đăng nhập được, thông báo rõ | SYSTEM | Must |
| F-M01-07 | Trang lỗi thân thiện | 403/404/500, quá dung lượng upload | SYSTEM | Should |

### M02 – Trang chủ công khai

| ID | Chức năng | Mô tả | Actor | MoSCoW |
|---|---|---|---|---|
| F-M02-01 | Cuộc thi sắp diễn ra | Danh sách Competition trạng thái UPCOMING (tên, ngày bắt đầu/kết thúc) | GUEST + tất cả | Must |
| F-M02-02 | Cuộc thi đang diễn ra | Danh sách Competition ONGOING + số ngày còn lại | GUEST + tất cả | Must |
| F-M02-03 | Tổng số bài nộp của cuộc thi đang diễn ra | Đếm Submission theo từng cuộc thi ONGOING | GUEST + tất cả | Must |
| F-M02-04 | Học viên đạt giải cuộc thi trước | Danh sách AwardIssued của cuộc thi được **công bố gần nhất** (tên HV, giải, tên tranh) | GUEST + tất cả | Must |
| F-M02-05 | Xem chi tiết cuộc thi (công khai) | Mô tả, thể lệ, giải thưởng; nút "Log in to submit" | GUEST + tất cả | Should |
| F-M02-06 | Triển lãm sắp tới | Danh sách Exhibition UPCOMING | GUEST + tất cả | Should |
| F-M02-07 | Gallery tranh đạt giải | Ảnh thumbnail các tranh đạt giải (đã công bố) | GUEST + tất cả | Could |
| F-M02-08 | Giới thiệu học viện / liên hệ / FAQ / quyền riêng tư | Trang tĩnh (không có nội dung mua bán online – tranh chỉ bán tại triển lãm) | GUEST | Could |
| F-M02-09 | Triển lãm công khai và thông tin bán tranh | Danh sách triển lãm (đang và sắp diễn ra / đã qua / tất cả; tìm theo tên, địa điểm, thành phố), chi tiết triển lãm (ngày, địa điểm, tranh); trang tranh và Gallery hiện trạng thái bán (BR-56); tìm kiếm Gallery theo tên tranh, học viên, cuộc thi, lọc giải, năm, đang bán / đã bán, sắp xếp | GUEST + tất cả | Should |

### M03 – Admin: quản lý nhân viên

| ID | Chức năng | Mô tả | Actor | MoSCoW |
|---|---|---|---|---|
| F-M03-01 | Thêm nhân viên / giáo viên | Tạo Account (username, mật khẩu, email, role STAFF/TEACHER/ADMIN) + StaffProfile: thông tin cá nhân (họ tên, giới tính, ngày sinh, SĐT, địa chỉ), công việc (mã NV, ngày vào làm, lớp phụ trách, môn phụ trách, chức vụ), ghi chú | ADMIN | Must |
| F-M03-02 | Sửa nhân viên | Sửa mọi thông tin (trừ username) | ADMIN | Must |
| F-M03-03 | Xóa nhân viên | Xóa cứng nếu chưa có dữ liệu liên quan; nếu đã có (cuộc thi, chấm bài, ban giám khảo…) → vô hiệu hóa (BR-04) | ADMIN | Must |
| F-M03-04 | Tìm kiếm & danh sách nhân viên | Lọc theo tên, mã NV, role, môn, lớp, trạng thái; phân trang | ADMIN | Must |
| F-M03-05 | Xem chi tiết nhân viên | Toàn bộ thông tin đăng nhập (không hiện mật khẩu), cá nhân, công việc, ghi chú | ADMIN | Must |
| F-M03-06 | Reset mật khẩu nhân viên | Đặt mật khẩu tạm | ADMIN | Should |
| F-M03-07 | Khóa / mở khóa tài khoản | Đổi `active` | ADMIN | Should |

### M04 – Admin: quản lý học viên

| ID | Chức năng | Mô tả | Actor | MoSCoW |
|---|---|---|---|---|
| F-M04-01 | Thêm học viên | Account (role STUDENT) + StudentProfile: cá nhân (họ tên, giới tính, ngày sinh, SĐT, email, địa chỉ), nhập học (mã HV, ngày nhập học, khóa học, lớp, trạng thái học) | ADMIN | Must |
| F-M04-02 | Sửa học viên | | ADMIN | Must |
| F-M04-03 | Xóa học viên | Xóa cứng nếu chưa có bài nộp; ngược lại vô hiệu hóa (BR-04) | ADMIN | Must |
| F-M04-04 | Tìm kiếm & danh sách học viên | Lọc theo tên, mã HV, lớp, khóa, ngày nhập học, trạng thái | ADMIN | Must |
| F-M04-05 | Xem chi tiết học viên | | ADMIN | Must |
| F-M04-06 | Staff xem thông tin học viên | Danh sách + chi tiết (cá nhân + nhập học), read-only | STAFF | Must |
| F-M04-09 | Lịch sử tài khoản | Trang chi tiết tài khoản có 3 tab: lịch sử đăng nhập (gồm đăng nhập sai, web + app), hoạt động của tài khoản, thay đổi trên tài khoản | ADMIN | Should (cập nhật 11/2026) |
| F-M04-07 | Reset mật khẩu / khóa học viên | | ADMIN | Should |
| F-M04-08 | Import học viên từ file CSV | Nhập hàng loạt: tải file mẫu, xem trước, xác nhận; file ≤ 1 MB, tối đa 500 dòng | ADMIN | Could (đã làm) |

### M05 – Cuộc thi & giải thưởng

| ID | Chức năng | Mô tả | Actor | MoSCoW |
|---|---|---|---|---|
| F-M05-01 | Tạo cuộc thi | Tên, mô tả (nêu chủ đề), ngày bắt đầu, ngày kết thúc (hạn nộp), thể lệ/điều kiện, ảnh banner (tùy chọn), người tạo | STAFF | Must |
| F-M05-02 | Sửa cuộc thi | Theo BR-10 (giới hạn sửa khi đã có bài nộp) | STAFF | Must |
| F-M05-03 | Xóa cuộc thi | Chỉ khi chưa có Submission (BR-11) | STAFF | Must |
| F-M05-04 | Tìm kiếm & danh sách cuộc thi | Staff: lọc theo tên, trạng thái, khoảng ngày; sắp xếp. Công khai: lọc theo tên và trạng thái – trang chính `/gallery/competitions` (tab Đang mở / Đã qua / Tất cả, phân trang) và trang gọn `/competitions/search`. Trang cuộc thi của học viên chỉ liệt kê cuộc thi sắp tới và đang diễn ra (không tìm kiếm); cuộc thi đã kết thúc xem ở trang công khai | STAFF, TEACHER, ADMIN, STUDENT, GUEST (pub, tóm tắt) | Must |
| F-M05-05 | Xem chi tiết cuộc thi | Thông tin, thể lệ, giải, số bài nộp, trạng thái | Tất cả đã đăng nhập | Must |
| F-M05-06 | Quản lý giải thưởng định nghĩa (CompetitionAward) | Thêm/sửa/xóa giải cho cuộc thi: tên giải (Nhất, Nhì, Ba, Khuyến khích…), thứ hạng, giá trị (tiền), số lượng, mô tả phần thưởng; nhập ngay trên form tạo/sửa cuộc thi | STAFF | Must |
| F-M05-07 | Tự động xác định trạng thái | UPCOMING/ONGOING/CLOSED theo ngày giờ hệ thống; GRADED khi công bố kết quả (BR-07) | SYSTEM | Must |
| F-M05-08 | Công bố kết quả cuộc thi | Chuyển CLOSED → GRADED khi mọi bài đã được **cả ban giám khảo** chấm (BR-08); hệ thống tính lại kết quả, **tự trao giải** theo xếp hạng (BR-30); kết quả hiển thị cho học viên & trang chủ. Trước khi công bố Staff xem "Ranking preview" | STAFF | Must |
| F-M05-09 | Student xem cuộc thi sắp tới / đang diễn ra | Kèm giải thưởng, chi tiết, thể lệ | STUDENT | Must |
| F-M05-12 | Soạn Description / Rules bằng rich text (cập nhật 11/2026) | Form tạo / sửa cuộc thi dùng trình soạn thảo TinyMCE (tự host, giấy phép GPL): đoạn văn, tiêu đề, đậm / nghiêng / gạch chân / gạch ngang, danh sách, trích dẫn, link, bảng, ảnh (tải lên, kèm mô tả ảnh); đếm ký tự dưới ô. Nội dung hiện có định dạng trên trang cuộc thi công khai, gallery, trang Staff / Teacher / học viên và app mobile; thẻ / danh sách / kết quả tìm kiếm hiện đoạn trích chữ thuần (BR-50) | STAFF (sửa); tất cả (xem) | Should |
| F-M05-11 | Timeline cuộc thi (cập nhật 30/11/2026) | Sáu **mốc cố định**, bắt buộc, theo thứ tự trên form cuộc thi; hệ thống tự xử lý theo ngày, có thể kèm giờ phút (BR-29): công bố cuộc thi, mở nộp bài (ngày bắt đầu), đóng nộp bài (ngày kết thúc), bắt đầu chấm, kết thúc chấm, công bố kết quả. Ngoài ra Staff chèn **mốc tự đặt** (tên, ngày, giờ, nội dung) vào vị trí bất kỳ bằng nút "+" hoặc "Add milestone" (hội thảo, lễ trao giải…), chỉ để thông tin. Timeline hiện trên trang cuộc thi công khai, gallery, trang cuộc thi của Staff / Teacher / học viên và app mobile; mốc hiện tại được đánh dấu "Now" | STAFF (sửa), SYSTEM; tất cả (xem) | Should |

### M06 – Bài dự thi (Student)

| ID | Chức năng | Mô tả | Actor | MoSCoW |
|---|---|---|---|---|
| F-M06-01 | Nộp bài (upload) | Chọn cuộc thi ONGOING, upload **1–5 ảnh** JPG/PNG/WebP của cùng tác phẩm (File I/O; app chụp trực tiếp hoặc chọn ảnh có sẵn), chọn ảnh đại diện, nhập tiêu đề, mô tả (vì sao vẽ, vì sao xứng đáng nhất), thơ/trích dẫn/câu chuyện | STUDENT | Must |
| F-M06-02 | Sửa nội dung bài | Sửa tiêu đề, mô tả, thơ/trích dẫn/câu chuyện khi chưa quá hạn | STUDENT | Must |
| F-M06-03 | Thay / thêm / xóa ảnh | Thêm ảnh, xóa từng ảnh, đổi ảnh đại diện (luôn còn 1–5 ảnh) khi chưa quá hạn; file cũ bị xóa sau khi lưu | STUDENT | Must |
| F-M06-04 | Xóa bài | Xóa Submission + file ảnh khi chưa quá hạn | STUDENT | Must |
| F-M06-05 | Danh sách & tìm kiếm bài của tôi | Lọc theo cuộc thi, tiêu đề, khoảng ngày nộp, xếp loại | STUDENT | Must |
| F-M06-06 | Xem chi tiết & tải ảnh (download) | Xem các ảnh (ảnh lớn + dải ảnh nhỏ, zoom), tải file gốc qua File I/O | STUDENT (own), STAFF, TEACHER (giám khảo, sau hạn nộp), ADMIN (chỉ đọc) | Must |
| F-M06-07 | Xem xếp loại & nhận xét các bài của tôi | Sau khi công bố: **bảng điểm đầy đủ** – điểm từng tiêu chí của từng giám khảo, trung bình, tổng, xếp loại, nhận xét riêng của từng giám khảo | STUDENT | Must |
| F-M06-08 | Xem tất cả bài BEST | Các bài xếp loại BEST (của mọi HV, cuộc thi đã GRADED; bài đạt giải mà không BEST xem ở gallery công khai) **kèm nhận xét** của từng giám khảo trong ban (điểm mạnh, điểm cần cải thiện), **không hiện tên giám khảo và không hiện điểm** (chốt 29/11/2026, đúng đề bài "along with remarks") | STUDENT | Must |
| F-M06-09 | Xem giải thưởng đã trao theo cuộc thi | Danh sách AwardIssued theo cuộc thi | STUDENT | Must |
| F-M06-10 | Cảnh báo hạn nộp | Hiển thị đếm ngược, thông báo "Deadline passed" | STUDENT | Should |

### M07 – Chấm bài / Đánh giá (ban giám khảo – TEACHER) (cập nhật 11/2026)

| ID | Chức năng | Mô tả | Actor | MoSCoW |
|---|---|---|---|---|
| F-M07-01 | Danh sách bài nộp theo cuộc thi | Lọc theo cuộc thi, trạng thái chấm (chưa/đã), xếp loại, tên/mã HV, ngày nộp. TEACHER chỉ thấy cuộc thi mình là giám khảo, sau hạn nộp | STAFF, TEACHER | Must |
| F-M07-02 | Xem chi tiết bài | Ảnh, tiêu đề, mô tả, thơ/trích dẫn, ngày nộp, ngày sửa cuối, cuộc thi, học viên | STAFF, TEACHER | Must |
| F-M07-03 | Chấm bài (giám khảo) | Mỗi tiêu chí của cuộc thi: điểm 0–100 (tối đa 2 số lẻ) + nhận xét riêng; điểm tổng có trọng số tính ngay khi nhập; nhận xét chung: điểm mạnh, điểm yếu, cần cải thiện. Hoặc **loại bài** (DISQUALIFIED) kèm lý do | TEACHER | Must |
| F-M07-04 | Sửa phần chấm của mình | Khi cuộc thi chưa GRADED (BR-21) | TEACHER | Must |
| F-M07-05 | Xóa phần chấm của mình | Khi cuộc thi còn CLOSED | TEACHER | Must |
| F-M07-06 | Tìm kiếm bài theo xếp loại | Tìm bài theo xếp loại (BEST, BETTER…) để chọn tranh gửi triển lãm | STAFF | Must |
| F-M07-07 | Hồ sơ học tập học viên | Lịch sử toàn bộ bài + đánh giá + giải của 1 học viên | STAFF | Must |
| F-M07-08 | Gợi ý DISQUALIFIED tự động | Bài có `submittedAt` > hạn (dữ liệu cũ hoặc nhập thẳng vào CSDL – BR-14) được hệ thống đề xuất loại, giám khảo chỉ được loại | SYSTEM | Should |
| F-M07-09 | Tiến độ chấm | "18/25 graded" cho mỗi cuộc thi; mỗi giám khảo xem tiến độ của mình và ai trong ban đã chấm bài nào (không thấy điểm của người khác) | STAFF, TEACHER | Should |
| F-M07-10 | Tự tính kết quả | Khi mọi giám khảo đã chấm 1 bài: điểm = trung bình điểm tổng của các giám khảo; xếp loại theo ngưỡng; 1 giám khảo loại → bài DISQUALIFIED | SYSTEM | Must (cập nhật 11/2026) |
| F-M07-11 | Bảng điểm minh bạch | Sau công bố: bảng tiêu chí × giám khảo + trung bình, nhận xét từng giám khảo; chỉ chủ bài, giám khảo cuộc thi đó, Staff và Admin xem được (BR-24) | STUDENT (own), TEACHER, STAFF, ADMIN | Must (cập nhật 11/2026) |

### M08 – Trao giải (tự động từ điểm – cập nhật 11/2026)

| ID | Chức năng | Mô tả | Actor | MoSCoW |
|---|---|---|---|---|
| F-M08-01 | Trao giải tự động | Khi công bố: xếp hạng bài theo điểm trung bình (đồng điểm = đồng hạng "1, 1, 2"), mỗi giải theo thứ hạng nhận các hạng tiếp theo đến đủ số suất (BR-30, BR-31) | SYSTEM | Must |
| F-M08-02 | Sửa giải đã trao | Chỉ ngày trao và ghi chú (người nhận do điểm quyết định) | STAFF | Must |
| F-M08-03 | Thu hồi (xóa) giải đã trao | Khi có vi phạm, bắt buộc lý do, ghi nhật ký; suất đó để trống | STAFF | Must |
| F-M08-04 | Tìm kiếm danh sách giải đã trao | Lọc theo cuộc thi, học viên, giải, khoảng ngày | STAFF, STUDENT (pub) | Must |
| F-M08-06 | Xem trước xếp hạng | Bảng xếp hạng và giải dự kiến trước khi công bố | STAFF | Must (cập nhật 11/2026) |
| F-M08-05 | Đánh dấu đã phát thưởng | Ghi nhận phần thưởng (tiền/hiện vật) đã giao cho HV. **Chưa làm** (không có cột lưu; ngoài phạm vi bản này) | STAFF | Won't (bản này) |

### M09 – Triển lãm & bán tranh

| ID | Chức năng | Mô tả | Actor | MoSCoW |
|---|---|---|---|---|
| F-M09-01 | Quản lý triển lãm (CRUD) | Tên, địa điểm, thành phố (trong nước), ngày bắt đầu/kết thúc, ban tổ chức, mô tả | STAFF | Must |
| F-M09-02 | Tìm kiếm triển lãm | Theo tên hoặc địa điểm, thành phố, khoảng ngày, trạng thái; sắp xếp | STAFF, TEACHER, STUDENT | Must |
| F-M09-03 | Student xem triển lãm sắp tới | Chi tiết triển lãm | STUDENT | Must |
| F-M09-04 | Student đề xuất gửi tranh đến triển lãm | Chọn bài đủ điều kiện (BR-40) + nhập giá đề xuất → ExhibitionEntry PENDING | STUDENT | Must |
| F-M09-05 | Staff gửi/duyệt tranh đến triển lãm | Duyệt đề xuất (ACCEPTED/REJECTED) hoặc thêm tranh **từ kho** (học viên đã đồng ý trước – BR-55): chỉ tích chọn, không nhập giá; tranh khác thì mời (BR-51) | STAFF | Must |
| F-M09-06 | Cập nhật trạng thái bán | Đánh dấu SOLD: giá bán, ngày bán, khách mua; hoặc UNSOLD khi triển lãm kết thúc | STAFF | Must |
| F-M09-07 | Quản lý khách mua (Customer) | Họ tên, SĐT, email, địa chỉ | STAFF | Must |
| F-M09-08 | Ghi nhận trả tiền cho học viên | `paidToStudent`, số tiền trả, ngày trả | STAFF | Must |
| F-M09-09 | Danh sách & tìm kiếm tranh triển lãm (CRUD entry) | Lọc theo triển lãm, trạng thái, đã trả tiền, học viên | STAFF | Must |
| F-M09-10 | Student xem tranh đã gửi triển lãm của mình | Giá đề xuất, trạng thái, đã bán?, giá khách trả, đã nhận tiền? | STUDENT | Must |
| F-M09-11 | Xem danh sách tranh đã đưa đi triển lãm | Kèm chi tiết (trước đây là chức năng của Manager) | STAFF | Must |
| F-M09-12 | Student rút đề xuất | Xóa entry khi còn PENDING | STUDENT | Should |
| F-M09-13 | Hủy triển lãm | Chỉ khi triển lãm chưa bắt đầu, bắt buộc lý do; triển lãm thành CANCELLED (chỉ xem); tranh PENDING/ACCEPTED thành WITHDRAWN, học viên được báo (BR-42) | STAFF | Should |
| F-M09-15 | Mời học viên đưa tranh vào triển lãm (12/2026) | Staff chọn một hay nhiều tranh (mọi xếp loại, trừ bài bị loại) cho triển lãm chưa bắt đầu, kèm lời nhắn và hạn trả lời; học viên đồng ý (nhập giá, tranh được duyệt ngay) hoặc từ chối; Staff thu hồi được lời mời chưa trả lời (BR-51). Web và app | STAFF, STUDENT (own) | Could (đã làm) |
| F-M09-16 | Kho tranh triển lãm (12/2026) | Học viên cấu hình từng tranh (không cho / chỉ trưng bày / bán với giá); Staff thêm tranh từ kho vào triển lãm không cần mời (BR-55). Web và app | STUDENT (own), STAFF | Should (đã làm) |
| F-M09-14 | Hủy giao dịch bán | Bán nhầm hoặc khách trả lại tranh, khi **chưa trả tiền** cho học viên; bắt buộc lý do, ghi nhật ký; tranh về ACCEPTED (triển lãm còn diễn ra) hoặc UNSOLD (đã kết thúc), học viên được báo (BR-43) | ADMIN | Should |

### M10 – Báo cáo & thống kê

| ID | Chức năng | Mô tả | Actor | MoSCoW |
|---|---|---|---|---|
| F-M10-01 | RPT-01 Bài nộp theo khoảng thời gian, cuộc thi, xếp loại | Đúng ví dụ đề bài | STAFF | Must |
| F-M10-02 | RPT-02 Thống kê tham gia & xếp loại theo cuộc thi | | STAFF | Must |
| F-M10-03 | RPT-03 Giải thưởng đã trao | Kèm tổng giá trị giải (Financial) | STAFF | Must |
| F-M10-04 | RPT-04 Tranh triển lãm & doanh thu bán tranh | Giá đề xuất, giá bán (Financial) | STAFF | Must |
| F-M10-05 | RPT-05 Công nợ trả tiền cho học viên | Tranh đã bán chưa trả tiền HV | STAFF | Should |
| F-M10-06 | RPT-06 Hồ sơ thành tích học viên | | STAFF | Should |
| F-M10-07 | RPT-07 Thống kê tài khoản | Số NV/GV/HV theo role, trạng thái, lớp | ADMIN, STAFF | Could |
| F-M10-08 | In báo cáo | CSS print-friendly (nút In trình duyệt) | STAFF | Should |

### M11 – Dashboard tổng quan (trước đây "Manager dashboard"; từ 11/2026 thuộc STAFF)

> Đề bài có vai trò Manager "xem toàn bộ". Nhóm gộp vai trò này vào STAFF (người vận hành) vì Manager trước đây gần như trùng với Staff, và tách phần chuyên môn sang TEACHER (chốt 16/11/2026). Mọi yêu cầu "Manager xem" của đề bài được STAFF đáp ứng.

| ID | Chức năng | Mô tả | Actor | MoSCoW |
|---|---|---|---|---|
| F-M11-01 | Dashboard tổng quan | "Needs attention" (bài chờ chấm, cuộc thi đã đóng, đề xuất triển lãm, tiền chưa trả), số HV, NV/GV, cuộc thi theo trạng thái, bài nộp, giải đã trao, tranh đã bán; lọc kỳ tháng/năm có so sánh kỳ trước; biểu đồ | STAFF | Must |
| F-M11-02 | Xem học viên & nhân viên | Danh sách + chi tiết, tìm kiếm (read-only; trang Team cho nhân viên, giáo viên) | STAFF | Must |
| F-M11-03 | Xem các cuộc thi đã tổ chức | Kèm ban giám khảo, tiêu chí, xếp hạng | STAFF, TEACHER | Must |
| F-M11-04 | Xem giải đã trao | | STAFF | Must |
| F-M11-05 | Xem tất cả bài nộp theo cuộc thi | Xem ảnh, tải ảnh | STAFF | Must |
| F-M11-06 | Xem xếp loại/nhận xét/bảng điểm của 1 bức tranh | | STAFF | Must |
| F-M11-07 | Xem tranh đã đưa đi triển lãm | (= F-M09-11) | STAFF | Must |
| F-M11-08 | Quản lý triển lãm sắp tới | (= F-M09-01) | STAFF | Must |
| F-M11-09 | Dashboard giám khảo | Cuộc thi đã đóng mình chấm + tiến độ, cuộc thi sắp đóng | TEACHER | Must (cập nhật 11/2026) |

### M12+ – Chức năng bổ sung (value-add, tùy chọn)

| ID | Module | Chức năng | Mô tả | MoSCoW |
|---|---|---|---|---|
| F-M12-01 | M12 Thông báo | Email theo bảng ở mục 4.6c (cuộc thi mới, nhắc hạn, kết quả, giải, tranh đã bán, hủy bán, bài bị loại). Thông báo trong ứng dụng được lưu ngay; e-mail và push gửi **chạy nền** sau đó, người dùng không phải chờ (cập nhật 29/11/2026) | MailKit (SMTP); chưa cấu hình SMTP thì e-mail ghi ra file `.eml` | Could (đã làm) |
| F-M12-02 | M12 Thông báo | Thông báo trong hệ thống (chuông, trang `/notifications`, app mobile) | Bảng `notification`; sự kiện và kênh ở mục 4.6c | Could (đã làm) |
| F-M12-03 | M12 Thông báo | Push tới app mobile (Firebase Cloud Messaging) | **Tùy chọn, tắt mặc định**: chỉ bật khi cấu hình file key; không cấu hình thì chuông và e-mail vẫn chạy (BR-54) | Could (đã làm) |
| F-M13-01 | M13 Ảnh | Tạo thumbnail khi upload (SkiaSharp, File I/O) | Dùng cho danh sách, gallery | Could (đã làm) |
| F-M13-02 | M13 Ảnh | Watermark tên học viện khi hiển thị công khai | Chống sao chép; **tắt mặc định** (`Upload:PublicWatermark = false`) nên ảnh công khai là ảnh gốc (A-20) | Could (đã làm, tắt) |
| F-M14-01 | M14 Xuất báo cáo | Xuất PDF (QuestPDF) / Excel (ClosedXML) | Cả 7 báo cáo | Could (đã làm) |
| F-M15-01 | M15 Biểu đồ | Dashboard Chart.js: bài nộp theo cuộc thi, tỉ lệ xếp loại, doanh thu | Dashboard Staff | Could (đã làm) |
| F-M16-01 | M16 Quên mật khẩu | Gửi link reset qua email: link dùng một lần, hết hạn sau 30 phút; tối đa 3 yêu cầu mỗi giờ cho một tài khoản | Web (`/forgot-password`) và app (xin link trong app, đặt mật khẩu mới trên web) | Could (đã làm) |
| F-M17-01 | M17 Audit log | Nhật ký: ai, làm gì, lúc nào (đăng nhập, chấm bài, xóa, bán tranh); **gắn theo đối tượng**: tab lịch sử trên trang cuộc thi, triển lãm, bài dự thi; tab đăng nhập / hoạt động / thay đổi trên trang tài khoản; ghi cả lượt Staff/Teacher/Admin mở, tải bài; câu mô tả dễ đọc, ghi rõ trường thay đổi (cũ → mới) | | Should (đã làm) |
| F-M18-01 | M18 Phân trang & lọc nâng cao | Phân trang, sắp xếp mọi danh sách (`Skip/Take` trong EF Core) | Phân trang và lọc mọi danh sách chính | Could (đã làm) |
| F-M19-01 | M19 Đa ngôn ngữ | Thêm giao diện tiếng Việt bên cạnh tiếng Anh mặc định, nút chuyển ngôn ngữ (ASP.NET Core Localization – file `.resx`) | **Đã bỏ**: giao diện chỉ tiếng Anh. Code còn giữ `IStringLocalizer` + `SharedResource.resx` (khóa là câu tiếng Anh), không có bản tiếng Việt | Won't (bản này) |
| F-M20-01 | M20 Tự đăng ký học viên | Đăng ký + Admin duyệt | | Won't (lần này) |
| F-M21-01 | M21 Ban giám khảo & tiêu chí | Chọn giám khảo (TEACHER, bắt buộc có trưởng ban khi từ 2 người) và tiêu chí + % trọng số khi tạo/sửa cuộc thi | STAFF | Must (cập nhật 11/2026) |
| F-M21-02 | M21 Thư viện tiêu chí | Thêm/sửa/ẩn tiêu chí (tên, mô tả); tiêu chí đã dùng chỉ ẩn, không xóa | ADMIN | Must (cập nhật 11/2026) |
| F-M21-03 | M21 Ngưỡng xếp loại | Điểm tối thiểu cho BEST/BETTER/GOOD/MODERATE (dưới = NORMAL), chung toàn hệ thống | ADMIN | Must (cập nhật 11/2026) |
| F-M22-01 | M22 App mobile | Flutter: học viên nộp bài (nhiều ảnh), xem kết quả & bảng điểm; giám khảo chấm theo tiêu chí; Staff công bố kết quả (hệ thống tự trao giải), thu hồi giải, triển lãm | | Could (đã làm) |

---

## 4. Quy tắc nghiệp vụ (Business Rules)

### 4.1 Tài khoản & bảo mật

| Mã | Quy tắc |
|---|---|
| BR-01 | `username` và `email` là duy nhất trong toàn hệ thống. `studentCode`, `staffCode` duy nhất. |
| BR-02 | Mật khẩu 8–72 ký tự (BCrypt chỉ dùng 72 byte đầu), có chữ và số; lưu dạng băm **BCrypt**, không bao giờ hiển thị/ghi log. |
| BR-03 | Mỗi Account có đúng **1 role** (ADMIN, STAFF, TEACHER, STUDENT). Không ai tự đổi role của mình. Không xóa/khóa được tài khoản ADMIN cuối cùng và không tự xóa chính mình. Người vừa vận hành vừa chấm bài dùng hai tài khoản (STAFF + TEACHER); truy vết bằng nhật ký (BR-48). |
| BR-04 | Xóa Account/Profile: nếu đã phát sinh dữ liệu nghiệp vụ (Submission, Evaluation, Competition, AwardIssued, ExhibitionEntry; với Staff: đã gửi lời mời triển lãm – `exhibition_invitation`, BR-51; với giáo viên: có tên trong ban giám khảo hoặc đã chấm bài – `competition_judge`, `judge_evaluation`) → **không xóa cứng**, chỉ vô hiệu hóa (`active = false`). Nếu chưa phát sinh → được xóa cứng (sau xác nhận). |
| BR-04a | (Chốt 29/11/2026) Chỉ học viên có tài khoản active **và** trạng thái học `STUDYING` mới **nộp bài mới**. Học viên SUSPENDED / DROPPED / GRADUATED không nộp bài mới, không nhận thông báo cuộc thi mới và nhắc hạn nộp; bài đã nộp trước đó vẫn được chấm, trao giải, gửi triển lãm và nhận tiền bán tranh bình thường. "Học viên active" trong báo cáo (RPT-02, BR-12) = tài khoản active và `STUDYING`. |
| BR-05 | Account bị khóa không đăng nhập được; dữ liệu lịch sử vẫn hiển thị trong báo cáo. Khóa/mở khóa, đổi role hoặc đổi mật khẩu (kể cả đặt lại qua "Quên mật khẩu") **chấm dứt ngay mọi phiên đang mở** của tài khoản – cookie web (kể cả "Ghi nhớ đăng nhập") và JWT của app – qua `security_stamp`; người tự đổi mật khẩu giữ lại phiên hiện tại. Tài khoản bị khóa không nhận push. Sai mật khẩu 5 lần trong 15 phút (tính từ lần đăng nhập đúng gần nhất) thì tạm chặn đăng nhập tên đó 15 phút, cả web và app; mỗi IP tối đa 20 lần thử đăng nhập/phút. (Rà soát 26/11/2026) |

### 4.2 Cuộc thi (Competition)

| Mã | Quy tắc |
|---|---|
| BR-06 | `startDate` < `endDate` (ngày kèm giờ phút); không mốc nào mới đặt hoặc vừa sửa được ở **quá khứ**, tính tới từng phút (BR-29), và giờ đóng nộp phải sau thời điểm lưu. Giờ là tùy chọn: không chọn thì mở lúc **00:00**, hạn nộp là **23:59:59** của ngày đó; mốc mở đầu đặt **hôm nay** mà không chọn giờ thì tính là **ngay lúc lưu**, theo giờ máy chủ (Asia/Ho_Chi_Minh). |
| BR-07 | Trạng thái cuộc thi được **tính tự động** (không nhập tay), trừ GRADED: **UPCOMING** khi now < startDate; **ONGOING** khi startDate ≤ now ≤ hạn nộp; **CLOSED** khi now > hạn nộp và chưa công bố; **GRADED** khi staff bấm "Publish results" hoặc hệ thống tự công bố theo mốc Results announcement (BR-29) (cột `status` = GRADED, `published_at`, `published_by`); Admin mở lại kết quả thì về CLOSED (BR-32). |
| BR-08 | Chỉ công bố kết quả (→ GRADED) khi cuộc thi đã CLOSED, **có ban giám khảo** và **100% bài nộp đã được mọi giám khảo chấm**. Khi công bố, hệ thống tính lại kết quả theo ngưỡng hiện tại và tự trao giải (BR-30). Công bố là **một thao tác trọn vẹn** (cập nhật 29/11/2026): tính lại kết quả, trao giải và chuyển GRADED nằm trong một transaction, cuộc thi bị khóa trong lúc đó; bấm Publish lần hai (hai Staff, hoặc web và app cùng lúc) phải chờ lần đầu xong rồi bị từ chối "already published"; giám khảo lưu hoặc xóa phần chấm đúng lúc đó cũng phải chờ, sau đó bị từ chối vì đã GRADED. Thông báo cho học viên chỉ gửi sau khi công bố đã lưu xong. Sau GRADED, kết quả (bảng điểm, xếp loại, nhận xét, giải) hiển thị cho học viên và trang chủ. **Tự công bố** (chốt 30/11/2026): đến ngày của mốc Results announcement, job chạy 10 phút một lần công bố với cùng điều kiện như trên; `published_by` để trống, giải ghi người trao là Staff tạo cuộc thi, lịch sử cuộc thi ghi "published automatically". Chỉ áp dụng cho cuộc thi có tích tự công bố (BR-29). Chưa đủ điều kiện thì **không** công bố, báo mọi Staff (một lần) và tự công bố khi ban chấm xong. Staff vẫn công bố sớm hơn được. |
| BR-09 | Mỗi cuộc thi **nên** có ≥ 1 CompetitionAward trước khi bắt đầu: hệ thống chỉ **cảnh báo**, không chặn lưu và không chặn công bố (công bố khi không có giải thì không ai nhận giải). Mỗi CompetitionAward có `rank` (1 = cao nhất), `prizeValue` ≥ 0 (USD; bỏ trống = giải không có tiền, lưu 0 và không hiện số tiền), `quantity` ≥ 1. |
| BR-10 | **Không có trạng thái nháp**: cuộc thi hiện trên trang công khai từ ngày Competition announced (BR-29); chọn hôm nay thì công khai ngay khi lưu. Khi cuộc thi đã có Submission: không được sửa `startDate` và **tên cuộc thi** (học viên đã nộp theo tên đó); được **gia hạn** `endDate` (chỉ kéo dài, không rút ngắn) **chỉ khi chưa có giám khảo nào chấm bài nào** (kể cả phần chấm riêng `judge_evaluation`, chưa cần cả ban chấm xong) – gia hạn đưa cuộc thi về ONGOING và cho học viên thay ảnh, nên sau phần chấm đầu tiên thì không gia hạn nữa (tránh điểm gắn với tranh đã bị thay); được sửa mô tả/thể lệ. Khi đã GRADED: chỉ xem (trừ sửa sai sau công bố, BR-32). |
| BR-11 | Chỉ xóa cuộc thi khi **chưa có Submission nào** (xóa kèm CompetitionAward). Xóa cuộc thi thì xóa luôn các thông báo dẫn tới cuộc thi đó (chuông, trang thông báo, app), trong cùng một lần lưu; e-mail và push đã gửi không thu hồi được. |
| BR-12 | "Mọi học viên phải tham gia": hệ thống không bắt buộc kỹ thuật, nhưng báo cáo RPT-02 liệt kê học viên **chưa nộp bài** để nhắc nhở. Học viên không nộp = không có kết quả (coi như bị loại, không tạo Evaluation). |
| BR-25 | **Ban giám khảo** (cập nhật 11/2026): mỗi cuộc thi có các giám khảo là tài khoản TEACHER đang hoạt động, **luôn có đúng 1 trưởng ban khi đã có ban** (chốt 30/11/2026): 1 người thì người đó tự là trưởng ban; từ 2 người mà chưa chọn thì bị từ chối "Please choose the chair of the jury."; cuộc thi cũ có ban từ 2 người chưa có trưởng ban phải chọn khi sửa lần tới. **Trưởng ban phải là một giám khảo trong ban**: chọn người ngoài ban hoặc không tồn tại thì bị từ chối "The chair must be on the jury." (trước đây bị bỏ qua âm thầm), kể cả khi bỏ tích người đang là trưởng ban mà vẫn chọn họ; bỏ trưởng ban mà còn đúng 1 người thì người đó tự là trưởng ban. Trên form, ô Chair bị khóa với người chưa tích "On the jury", bỏ tích thì bỏ chọn Chair; tắt JavaScript thì server vẫn kiểm tra. Cuộc thi lưu được khi chưa có ban (hiện cảnh báo) nhưng không chấm, không công bố được. Thêm giám khảo khi đang chấm thì các bài phải chờ người mới chấm xong mới có kết quả. **Bỏ giám khảo** (cập nhật 29/11/2026): được bỏ bất kỳ lúc nào trước khi công bố, kể cả người đã chấm (nghỉ việc, bị khóa…). Phần chấm của người đó **vẫn lưu trong hệ thống** nhưng ẩn và **không tính**: kết quả chỉ tính từ các giám khảo đang trong ban, bảng điểm chỉ hiện họ. Thêm lại đúng giám khảo đó thì phần chấm cũ được tính lại, không phải chấm lại. Thành viên đã có trong ban mà bị khóa sau đó vẫn hợp lệ khi lưu form (để Staff mở form và bỏ họ ra); thành viên mới phải là TEACHER đang hoạt động. Không đổi role của giáo viên đang ở ban của cuộc thi chưa GRADED (phải bỏ khỏi ban trước); khi khóa tài khoản giáo viên như vậy, hệ thống nhắc Admin các ban còn chờ người này. Mọi thay đổi ban giám khảo khi đang chấm đều tính lại kết quả các bài (BR-22). |
| BR-26 | **Tiêu chí & trọng số**: chọn ≥ 1 tiêu chí từ thư viện, không trùng (cuộc thi **lưu được** khi chưa có tiêu chí – hiện cảnh báo – nhưng không chấm được, nên khi đã có bài thì cũng không công bố được vì BR-08); mỗi trọng số > 0, tối đa 2 số lẻ; **tổng đúng 100%** (kiểm tra ở service). **Chọn tiêu chí mà để trống %** (chốt 30/11/2026) không bị chặn: form hỏi xác nhận rồi **chia đều phần còn lại của 100%** cho các tiêu chí để trống (2 số lẻ, tổng đúng 100; ví dụ 3 tiêu chí: 33.34 / 33.33 / 33.33); không còn phần nào để chia thì bị từ chối; tắt JavaScript thì form trả về với số đã chia để kiểm tra và lưu lại. Không đổi tiêu chí / trọng số khi cuộc thi đã có bài được chấm. Tiêu chí đã được dùng không bị xóa, chỉ ẩn. |
| BR-29 | **Timeline: sáu mốc cố định hệ thống tự xử lý** (chốt 30/11/2026), bắt buộc nhập, theo đúng thứ tự: (1) **Competition announced** – trước ngày này chỉ Staff và ban giám khảo thấy cuộc thi (trang công khai, học viên, giáo viên ngoài ban, API, ảnh bìa: không thấy / 404); từ ngày này mọi người thấy **đầy đủ** tên, ảnh bìa, ngày, mô tả, thể lệ, giải và timeline (đề bài: học viên xem cuộc thi sắp tới kèm giải, chi tiết, thể lệ – chốt 02/12/2026); học viên được báo "New competition" vào ngày công bố. (2) **Submissions open** và (3) **Submissions close** = ngày bắt đầu / kết thúc của cuộc thi (BR-06, BR-07, BR-10), không lưu thành mốc riêng. (4) **Grading starts** và (5) **Grading ends** – giám khảo chỉ lưu / xóa phần chấm trong khoảng này (từ lúc bắt đầu đến hết lúc kết thúc); Staff lùi mốc kết thúc để mở lại. (6) **Results announcement** – tự công bố (BR-08) nếu ô **"Publish the results automatically at this time"** được tích (mặc định **có tích**; cột `competition.auto_publish`). Staff bỏ tích thì mốc này chỉ là ngày dự kiến: hệ thống không tự công bố, không báo "chưa đủ điều kiện", chỉ công bố khi Staff bấm "Publish results"; tích lại thì tự công bố ở lần chạy kế tiếp. **Giờ phút là tùy chọn**: không chọn thì mốc mở đầu (công bố, mở nộp, bắt đầu chấm, công bố kết quả, mốc tự đặt) tính từ 00:00, mốc kết thúc (đóng nộp, kết thúc chấm) tính đến 23:59:59. Thứ tự: công bố ≤ mở nộp < đóng nộp ≤ bắt đầu chấm < kết thúc chấm ≤ công bố kết quả. Hệ thống xử lý **đúng giờ của mốc** và báo các trang, app đang mở. **Ngày sớm nhất là hôm nay**: không chọn được ngày đã qua ("The earliest date is today"), giờ đóng nộp phải sau thời điểm lưu; khi sửa chỉ xét ngày **vừa đổi**, ngày đã qua mà giữ nguyên vẫn lưu được; lịch trên form chỉ cho chọn ngày hợp lệ (từ hôm nay và không trước mốc liền trước), server vẫn kiểm tra. Cuộc thi đã công khai thì không ẩn lại được; đã có bài được chấm thì không dời ngày bắt đầu chấm về sau. **Mốc tự đặt** – Staff chèn vào vị trí bất kỳ, chỉ để thông tin, tự xếp theo ngày; kéo thả được bằng tay cầm (chuột, cảm ứng, hoặc phím mũi tên lên / xuống): mốc ở lại nơi được thả, ngày không hợp vị trí mới thì ô ngày báo đỏ kèm khoảng ngày hợp lệ và không lưu được cho đến khi sửa (server cũng kiểm tra), các mốc tự đặt cùng ngày giữ thứ tự đã kéo: tên (≤ 100 ký tự), ngày (trong khoảng 1 năm trước ngày bắt đầu đến 1 năm sau ngày kết thúc – giới hạn này áp cho cả các mốc cố định), nội dung tùy chọn (≤ 1000 ký tự); tối đa 12 mốc tự đặt. Không sửa khi đã GRADED. **Cuộc thi cũ** chưa có các mốc này chạy như trước (công khai ngay, chấm ngay sau hạn nộp, Staff công bố tay) cho đến khi sửa: form gợi ý ngày công bố (= ngày tạo, không sau ngày mở nộp) và bắt đầu chấm (= ngày sau khi đóng nộp), hai mốc còn lại phải nhập. Mở lại kết quả (BR-32) **gỡ** hai mốc Grading ends và Results announcement để ban chấm lại; Staff nhập lại khi sửa cuộc thi, hoặc công bố tay. Thêm / sửa / xóa mốc được ghi vào lịch sử cuộc thi. |

### 4.3 Bài dự thi (Submission) & File I/O

| Mã | Quy tắc |
|---|---|
| BR-13 | Chỉ được **nộp/sửa/thay ảnh/xóa** bài khi cuộc thi đang **ONGOING** (now ≤ hạn nộp). Kiểm tra ở **server** tại thời điểm request (không tin client): là lúc server xử lý request, **sau khi đã nhận xong toàn bộ file** – bài bắt đầu tải lên trước 23:59:59 nhưng tải xong sau đó là trễ (cập nhật 29/11/2026). |
| BR-14 | Sau hạn nộp hệ thống **từ chối** mọi upload/sửa/xóa (thông báo "The submission deadline has passed"). Bài nộp trễ không được tạo → học viên đó bị loại. Xếp loại **DISQUALIFIED** được dùng khi: (a) bài có `submittedAt` > hạn nộp (trường hợp dữ liệu cũ hoặc nhập thẳng vào CSDL – ứng dụng không có chức năng nhập bù; chỉ xét `submittedAt` – thời điểm nộp, không đổi khi sửa – không xét `updatedAt`, vốn đổi theo mọi lần ghi dòng `submission`); (b) bài vi phạm thể lệ (đạo văn, sai chủ đề, nội dung không phù hợp). Bài nộp trễ **không được chấm**: giám khảo chỉ thấy thông báo, Staff loại bài (BR-23). |
| BR-15 | **Mỗi học viên chỉ có tối đa 1 bài dự thi / 1 cuộc thi** (unique `studentId + competitionId`). Muốn đổi tranh → dùng chức năng sửa/thay ảnh. |
| BR-16 | Chấp nhận ảnh **JPG/JPEG, PNG, WebP** (cập nhật 11/2026): đuôi file, content-type **và** magic bytes phải cùng một định dạng (`FF D8 FF` / `89 50 4E 47 0D 0A 1A 0A` / `RIFF….WEBP`), SkiaSharp đọc được kích thước – file đổi đuôi giả bị chặn. Áp dụng cho ảnh bài dự thi và ảnh bìa cuộc thi. |
| BR-17 | Dung lượng tối đa **10 MB/ảnh** (`Upload:MaxFileSizeBytes`); một lần nộp tối đa 5 ảnh → giới hạn request 51 MB. Kích thước tối thiểu khuyến nghị 600 px cạnh ngắn (cảnh báo, không chặn). Tối đa **40 megapixel/ảnh** (ví dụ 8000×5000): bộ nhớ để giải mã tính theo số pixel chứ không theo dung lượng file, nên ảnh nén cực nhỏ nhưng khổ khổng lồ bị từ chối (rà soát 26/11, A6). |
| BR-18 | Mỗi bài có **1–5 ảnh của cùng một tác phẩm** (góc chụp, ánh sáng, cận cảnh) – vẫn giữ BR-15 (1 bài/1 cuộc thi). Một ảnh là **ảnh đại diện** (dùng cho danh sách, gallery, báo cáo). File lưu bằng File I/O tại `uploads/submissions/{competitionId}/{guid}.{jpg/png/webp}`, thumbnail luôn JPEG (nền trắng) tại `uploads/thumbnails/...`; tên file gốc chỉ lưu trong DB – **không dùng tên file người dùng làm đường dẫn** (chống path traversal). Thêm/xóa ảnh → ghi file mới trước, lưu DB, rồi mới xóa file cũ; xóa bài → xóa mọi file. |
| BR-19 | Bắt buộc: tiêu đề (≤ 150 ký tự), ít nhất 1 ảnh, mô tả (≤ 2000 ký tự). Phần chữ đi kèm (thơ/trích dẫn/câu chuyện) bắt buộc ít nhất 1 trường (≤ 4000 ký tự), chọn loại `textType` = POEM / QUOTATION / STORY / OTHER. |
| BR-20 | Học viên chỉ xem/sửa/xóa/tải **bài của mình**. STAFF xem & tải mọi bài (cả khi ONGOING). ADMIN xem & tải mọi bài, chỉ đọc (xử lý khiếu nại, sửa sai sau công bố – chốt 29/11/2026), mỗi lượt mở/tải được ghi nhật ký (BR-48). **TEACHER chỉ xem/tải bài của cuộc thi mình là giám khảo và chỉ khi cuộc thi đã qua hạn nộp** (CLOSED/GRADED) – kể cả giám khảo cũng không thấy bài trước hạn (chống lộ bài); ngoài ra trả 404. GUEST/STUDENT khác chỉ thấy bài BEST hoặc bài đạt giải của cuộc thi đã GRADED (không thấy điểm). Download ảnh luôn đi qua controller (kiểm tra quyền), không phơi thư mục `uploads/` trực tiếp. |
| BR-50 | **Rich text được lọc phía server** (cập nhật 11/2026): các ô chữ dài soạn bằng trình soạn thảo rich text (web: TinyMCE; app: thanh định dạng) và lưu dạng HTML – Description / Rules / nhận xét kết quả của cuộc thi, mô tả và thơ / trích dẫn / câu chuyện của bài dự thi, 3 ô nhận xét của giám khảo, mô tả triển lãm, ghi chú của giải đã trao. Các ô ngắn (tên, lý do loại / thu hồi, nhận xét từng tiêu chí, ghi chú khách hàng, nội dung mốc timeline) vẫn là chữ thường. Giới hạn độ dài của từng ô (BR-19, …) tính theo **số ký tự chữ**, không tính thẻ; khi lưu **và** khi hiển thị, server chỉ giữ các thẻ `p, br, h2–h4, strong/b, em/i, u, s, ul, ol, li, blockquote, a, table, thead, tbody, tr, th, td` và thuộc tính `href, title, colspan, rowspan`; **ảnh** (`img` với `src, alt, width`, ví dụ logo nhà tài trợ) chỉ được giữ trong Description / Rules của cuộc thi và mô tả triển lãm, và chỉ khi là ảnh STAFF tải lên từ trình soạn thảo (`POST /staff/content-images`, JPG / PNG / WebP ≤ 10 MB, xem tại `/files/content/{guid}`) – ảnh của trang khác hay `data:` luôn bị loại; ảnh không còn nội dung nào dùng bị xóa sau 7 ngày (chạy mỗi ngày một lần); app hiện ảnh và giữ ảnh khi sửa triển lãm nhưng không thêm ảnh mới; link chỉ nhận `http`, `https`, `mailto` và luôn mở tab mới (`rel="noopener noreferrer nofollow"`). Mọi thứ khác (`<script>`, `<style>`, `<iframe>`, `<img>` khác, thuộc tính `on…`, `style`, link `javascript:`) bị loại (thư viện HtmlSanitizer, `Helpers/RichText`). Description / Rules tối đa **4000 ký tự chữ** và 20 000 ký tự HTML; các ô khác giữ giới hạn cũ tính theo chữ, HTML tối đa 5 lần cộng 1000; ô chỉ có định dạng mà không có chữ được lưu là rỗng. Nội dung cũ là chữ thường vẫn hiển thị đúng (mỗi dòng trống tách một đoạn) và được mở trong trình soạn thảo dưới dạng đoạn văn; lưu lại mà không sửa thì không ghi "Description changed". Thẻ cuộc thi, gallery, API rút gọn và báo cáo chỉ dùng **chữ thuần** (bỏ thẻ). Chữ có dấu `<` mà không phải thẻ của trình soạn thảo được lưu ở dạng mã hóa (không mất chữ, không thành thẻ). API trả mọi trường rich text qua bộ lọc này. (Rà soát 26/11/2026) |

> Mã BR-34 → BR-39 để trống (chưa dùng). BR-51 (lời mời triển lãm) nằm ở mục 4.6. BR-25, BR-26 (ban giám khảo, tiêu chí) và BR-29 (timeline) nằm ở mục 4.2; BR-50 (rich text) nằm ở mục 4.3.

### 4.4 Chấm bài (Evaluation)

| Mã | Quy tắc |
|---|---|
| BR-21 | Chỉ chấm được khi cuộc thi **CLOSED** (sau hạn nộp – đúng đề bài "sau hạn nộp mới đánh giá") và trong khoảng Grading starts – Grading ends (BR-29). Giám khảo sửa/xóa phần chấm của mình khi cuộc thi chưa GRADED. **Chỉ giám khảo của cuộc thi** được chấm (STAFF không chấm). |
| BR-22 | (cập nhật 11/2026) **Mỗi giám khảo chấm mỗi bài một lần** (`judge_evaluation`, unique bài + giám khảo), chấm độc lập: trong lúc chấm không thấy điểm/nhận xét của giám khảo khác, chỉ thấy ai đã chấm. **Kết quả của bài** (`evaluation`) chỉ có khi **mọi** giám khảo (đang trong ban) đã chấm: điểm = **trung bình điểm tổng** của các giám khảo; xếp loại suy ra theo ngưỡng (BR-27). Kết quả được tính lại mỗi khi phần chấm hoặc ban giám khảo thay đổi: bài chưa đủ người chấm thì mất kết quả cho đến khi đủ; ban không còn ai thì mọi kết quả do ban tính đều bị xóa. Trước khi công bố, giám khảo **không thấy kết quả của ban** (xếp loại, điểm trung bình, lý do loại của người khác) ở cả web và app, và không lọc theo xếp loại; chỉ thấy phần chấm của mình và ai đã chấm. Sau GRADED thì thấy bảng điểm đầy đủ (BR-24). **Xung đột:** nếu phần chấm đã bị đổi ở cửa sổ khác sau khi trang được mở, lần lưu bị từ chối và yêu cầu tải lại. |
| BR-23 | Giám khảo cho **điểm 0–100 (tối đa 2 số lẻ) cho mọi tiêu chí** của cuộc thi, kèm nhận xét riêng từng tiêu chí (tùy chọn) và nhận xét chung: `positivePoints` bắt buộc, `negativePoints`, `improvementAreas` khuyến nghị. Điểm tổng của giám khảo = Σ(điểm × trọng số)/100, hệ thống tính lại ở server. **Giám khảo không loại bài** (cập nhật 21/12/2026): chỉ **Staff hoặc Admin** loại bài (DISQUALIFIED), bắt buộc lý do, sau khi đóng nộp (CLOSED) hoặc sau khi công bố (GRADED). Loại trước khi công bố: bài rời bảng xếp hạng, ban giám khảo không phải chấm bài đó nữa, học viên chưa được báo (thấy lý do khi công bố). Loại sau khi công bố: thu hồi giải, rời trang công khai và triển lãm, học viên được báo (BR-32). Phần loại bài của giám khảo trong dữ liệu cũ vẫn được tính. |
| BR-24 | Học viên chỉ thấy kết quả của mình **sau khi cuộc thi GRADED**: bảng điểm đầy đủ (điểm từng tiêu chí của từng giám khảo, trung bình, tổng, xếp loại, nhận xét từng giám khảo). Bảng điểm chỉ dành cho chủ bài, giám khảo của cuộc thi (sau GRADED) và STAFF / ADMIN trên web (khi bài đã được chấm đủ; app mobile của Staff chỉ hiện kết quả đã công bố); học viên khác và khách không thấy điểm, kể cả với tranh đã công khai. Ngoại lệ duy nhất: trang "Best works" (F-M06-08) cho học viên xem nhận xét chữ của giám khảo về bài BEST, không tên, không điểm (chốt 29/11/2026). |
| BR-27 | **Ngưỡng xếp loại** chung toàn hệ thống, Admin cấu hình (mặc định BEST ≥ 90, BETTER ≥ 80, GOOD ≥ 65, MODERATE ≥ 50, dưới đó NORMAL); mỗi ngưỡng 0–100, giảm dần nghiêm ngặt. Đổi ngưỡng không đổi kết quả của cuộc thi đã GRADED. |
| BR-28 | **Không làm tròn trước khi so sánh**: điểm trung bình dùng để xếp loại và xếp hạng được tính đủ độ chính xác (`decimal`) từ điểm gốc (`judge_score`), không từ cột đã lưu; chỉ làm tròn 2 chữ số khi hiển thị, theo quy tắc **0,5 làm tròn lên** (`MidpointRounding.AwayFromZero`). Ví dụ: trung bình 89,995 hiển thị 90.00 nhưng xếp loại BETTER (BEST từ 90); hai bài cùng hiển thị 90.00 vẫn có thể khác hạng. `judge_evaluation.total_score` (2 số lẻ) và `evaluation.total_score` (4 số lẻ, **cắt** chứ không làm tròn, để số hiển thị 2 chữ số luôn trùng với bảng xếp hạng) chỉ để hiển thị và báo cáo. |

### 4.5 Trao giải (AwardIssued)

| Mã | Quy tắc |
|---|---|
| BR-30 | (cập nhật 11/2026) **Giải do hệ thống trao khi công bố**, theo xếp hạng điểm trung bình (không còn yêu cầu xếp loại BEST). Xếp hạng **dense**: điểm bằng nhau = cùng hạng ("1, 1, 2"). Các giải xét theo `rank` (1 = cao nhất); mỗi giải nhận các hạng tiếp theo cho đến khi đủ `quantity` người. Bài DISQUALIFIED không bao giờ được xếp hạng / trao giải. Staff không chọn người thắng bằng tay. **Chỉ xét thứ hạng điểm** (chốt 30/11/2026, bỏ điểm sàn của giải): bài điểm cao nhất nhận giải Nhất dù điểm thấp hay xếp loại nào; ngưỡng điểm (BR-27) chỉ dùng để xếp loại BEST … NORMAL, không quyết định giải. |
| BR-31 | Một nhóm đồng hạng **không bị tách**: số người nhận một giải có thể **vượt `quantity`** khi bằng điểm; trước khi công bố, web và app **cảnh báo** Staff giải nào vượt, bao nhiêu người và thêm bao nhiêu tiền (không chặn); khi mọi bài đã chấm xong, Staff còn được báo một lần bằng thông báo. Mỗi người đồng giải nhận **đủ giá trị giải** (không chia). Mỗi học viên nhận **tối đa 1 giải / 1 cuộc thi** (unique `submissionId` trong AwardIssued). |
| BR-32 | Giải chỉ hiển thị công khai khi cuộc thi GRADED. Trước khi công bố Staff xem **bảng xếp hạng dự kiến**. Sau công bố: kết quả chấm khóa (chỉ xem); giải đã trao chỉ sửa được ngày trao (sau ngày kết thúc cuộc thi, không ở tương lai) và ghi chú. **Sửa sai sau công bố** (chốt 29/11/2026), mọi thao tác bắt buộc lý do và ghi nhật ký: (a) **Loại bài sau công bố** – Staff hoặc Admin, khi phát hiện vi phạm (đạo văn…): bài thành DISQUALIFIED (lý do lưu ở `submission.disqualified_reason`, vẫn giữ khi công bố lại), giải bị thu hồi (suất để trống), bài rời gallery và trang công khai, không gửi triển lãm được nữa, các đề xuất triển lãm PENDING/ACCEPTED bị từ chối (tranh đã SOLD giữ nguyên; tranh UNSOLD của triển lãm đã qua vẫn ghi nhận được bán muộn, vì việc bán đã diễn ra tại triển lãm), học viên được thông báo; (b) **Mở lại kết quả** – chỉ Admin, khi chấm nhầm: cuộc thi về CLOSED, các giải do công bố trao bị gỡ, hai mốc Grading ends và Results announcement bị gỡ (BR-29), giám khảo được sửa điểm, ban giám khảo được thông báo, học viên đang giữ giải được báo giải bị gỡ tạm (chuông, e-mail, push), các học viên khác được báo kết quả đang xem lại; Staff công bố lại (giải trao lại theo xếp hạng mới). Không còn cách "sửa trong CSDL" cho kết quả. |
| BR-33 | Staff **thu hồi giải** khi có vi phạm (xóa AwardIssued) **chỉ khi GRADED** (trước đó là "xóa giải", nhật ký `AwardRemoved`, vì công bố sẽ trao lại theo xếp hạng), bắt buộc có lý do; lý do lưu trong nhật ký (`audit_log`, action `AwardRevoked`). Suất bị thu hồi **để trống** (không tự dời cho bài kế tiếp). Giá trị giải lấy từ `CompetitionAward.prizeValue` (Financial). |

### 4.6 Triển lãm & bán tranh (Exhibition, ExhibitionEntry, Customer)

| Mã | Quy tắc |
|---|---|
| BR-40 | (chốt 14/12/2026) Mọi Submission **đã có kết quả của cuộc thi đã công bố (GRADED)**, với **bất kỳ xếp loại nào**, đều gửi / được mời / được thêm vào triển lãm; chỉ **bài bị loại (DISQUALIFIED)** thì không. Xếp loại chỉ là danh hiệu, học viên và Staff tự quyết tranh nào đem triển lãm. Điều kiện được kiểm tra lại **lúc duyệt** (cuộc thi đang mở lại kết quả thì chưa duyệt được). **Sau khi mở lại và công bố lại kết quả**: tranh bị loại thì các entry PENDING/ACCEPTED thành WITHDRAWN (lý do: bài bị loại), học viên được báo; tranh đã SOLD giữ nguyên; xếp loại thấp hơn không làm rút tranh. Trong lúc mở lại, tranh đã ACCEPTED vẫn bán được (việc bán diễn ra tại triển lãm). |
| BR-41 | Giá bán đề xuất (`askingPrice`) **do học viên quyết định** (> 0 USD), hoặc để trống khi học viên chọn **chỉ trưng bày, không bán** (BR-55). Staff không nhập giá: tranh Staff thêm từ kho lấy giá học viên đã đặt; học viên được báo. |
| BR-42 | Chỉ gửi tranh tới triển lãm **UPCOMING** (chưa bắt đầu); chỉ duyệt đề xuất trước ngày bắt đầu. Exhibition: `startDate` ≤ `endDate`; trạng thái tính tự động UPCOMING / ONGOING / FINISHED, hoặc **CANCELLED** khi Staff hủy. Chỉ xóa triển lãm khi chưa có ExhibitionEntry; ngày kết thúc không được ở quá khứ khi tạo hoặc dời ngày; triển lãm đã kết thúc và có tranh thì khóa ngày. **Kết thúc triển lãm** (app Staff, `POST /api/staff/exhibitions/{id}/finish`): sau ngày kết thúc, mọi tranh ACCEPTED chưa bán thành UNSOLD ngay (trên web việc này do job hằng ngày làm). **Hủy triển lãm** (chốt 29/11/2026): chỉ khi chưa bắt đầu, bắt buộc lý do; triển lãm đã hủy chỉ xem, không sửa; tranh PENDING/ACCEPTED của nó thành WITHDRAWN (lý do = lý do hủy), tranh REJECTED giữ nguyên; học viên được báo. |
| BR-43 | (Chốt 29/11/2026 – triển lãm là sự kiện thực tế, một bức tranh chỉ treo ở một nơi tại một thời điểm.) Một Submission **được đề xuất tới nhiều triển lãm cùng lúc**. **Không** gửi được tới triển lãm có thời gian **trùng** (chung ít nhất một ngày) với một triển lãm mà tranh **đã được duyệt** (ACCEPTED); không gửi lại tới cùng một triển lãm (TC-M09-04); tranh đã **SOLD** không gửi triển lãm nào nữa. Khi một đề xuất được **duyệt**, các đề xuất PENDING khác của tranh ở triển lãm **trùng thời gian** thành **WITHDRAWN** (các đề xuất không trùng giữ nguyên). Khi tranh **bán được**, mọi entry PENDING/ACCEPTED khác của tranh thành WITHDRAWN. Học viên được báo mỗi lần, kèm lý do. **Vòng đời:** khi triển lãm kết thúc, job trạng thái chuyển ACCEPTED chưa bán → UNSOLD; đề xuất còn PENDING khi triển lãm đã bắt đầu thành WITHDRAWN ("The exhibition started before this proposal was reviewed"). **Hủy giao dịch bán** (Admin, chốt 29/11/2026): chỉ khi **chưa trả tiền** cho học viên, bắt buộc lý do, ghi nhật ký; tranh về ACCEPTED (triển lãm còn diễn ra) hoặc UNSOLD (đã kết thúc), xóa giá bán / ngày bán / khách mua; các entry đã WITHDRAWN vì lần bán đó giữ nguyên. Đã trả tiền thì **không hủy được**. |
| BR-44 | Đánh dấu SOLD bắt buộc: `soldPrice` > 0, `soldDate` (trong khoảng ngày triển lãm, không ở tương lai), Customer. `soldPrice` mặc định = `askingPrice`, có thể khác (ghi lại giá thực tế khách trả). **Bán muộn:** entry UNSOLD (job đã chuyển khi triển lãm kết thúc) vẫn ghi nhận bán được, với `soldDate` trong khoảng ngày triển lãm, trừ khi tranh đã bán ở nơi khác hoặc đang được duyệt ở một triển lãm đã bắt đầu. Đổi ngày triển lãm không được làm `soldDate` rơi ra ngoài khoảng, cũng không được làm tranh đã duyệt ở đây trùng thời gian với một triển lãm khác mà tranh cũng đã được duyệt. |
| BR-45 | **Toàn bộ tiền bán tranh trả cho học viên** (không trích hoa hồng – giả định A-10). **Trả đủ một lần:** khi trả, `paidAmount` **phải bằng** `soldPrice` (không cho trả thiếu), `paidToStudent = true`, `paidDate` ≥ `soldDate` và không ở tương lai. Chỉ ghi nhận trả tiền khi entry SOLD; đã trả thì không ghi nhận lại (chống bấm lặp). |
| BR-46 | Học viên sửa giá/rút đề xuất chỉ khi entry còn PENDING. Sau ACCEPTED, mọi thay đổi do STAFF. Staff xóa entry (chỉ trước khi triển lãm bắt đầu) phải ghi lý do, học viên được báo (trừ tranh đã REJECTED: không báo lại). Mọi lần sửa và duyệt đều dựa trên bản đang xem: ai lưu sau trên một bản cũ (ví dụ Staff duyệt khi học viên vừa đổi giá) bị từ chối và phải tải lại (cột `row_version`, BR-52). |
| BR-51 | **Lời mời triển lãm** (01/12/2026): Staff mời tranh được phép gửi (BR-40, BR-43) của học viên có tài khoản đang hoạt động vào triển lãm **chưa bắt đầu**, tối đa 50 tranh một lần (form mời lọc theo tên tranh, học viên – tên hoặc mã – và cuộc thi; sắp theo điểm trung bình của ban giám khảo, điểm hiện chính, xếp loại hiện kèm; 20 tranh một trang, gửi lời mời cho các tranh đã chọn trong trang), kèm lời nhắn (≤ 500 ký tự) và hạn trả lời (từ hôm nay đến trước ngày bắt đầu). Mỗi tranh chỉ có một lời mời đang chờ cho một triển lãm; đã từ chối thì không mời lại tranh đó vào triển lãm đó, quá hạn thì mời lại được. Học viên **đồng ý** = nhập giá (BR-41), tranh thành ACCEPTED ngay (đề xuất PENDING trùng thời gian thành WITHDRAWN – BR-43); **từ chối** kèm lý do tùy chọn. Trạng thái: PENDING, ACCEPTED, DECLINED, WITHDRAWN, EXPIRED. Lời mời hết hiệu lực khi quá hạn, triển lãm bắt đầu hoặc bị hủy, tranh đã bán / đã gửi triển lãm này / được duyệt ở nơi trùng lịch / bị loại – xét lại mỗi lần xem và khi trả lời (cả đồng ý lẫn từ chối). Staff xóa triển lãm chưa có tranh thì lời mời đang chờ bị xóa theo, học viên được báo. |
| BR-47 | Tiền tệ **USD**, kiểu `DECIMAL(18,2)` (2 chữ số thập phân), không âm; hiển thị dạng `$1,250.00`. |

### 4.6b Nhật ký hoạt động (cập nhật 11/2026)

| Mã | Quy tắc |
|---|---|
| BR-48 | Mọi thao tác thay đổi dữ liệu (web + API mobile), đăng nhập / đăng nhập sai / đăng xuất, và lượt STAFF / TEACHER / ADMIN **mở hoặc tải bài dự thi** đều được ghi `audit_log`; lượt mở lại cùng bài trong 10 phút chỉ tính một lần. Không bao giờ ghi mật khẩu hay **nguyên nội dung form**; chỉ ghi phần mô tả việc đã làm: các trường thay đổi và lý do ở các thao tác bắt buộc lý do (BR-49). |
| BR-49 | Mỗi dòng nhật ký gắn với **đối tượng và đối tượng cha**: cuộc thi, triển lãm, bài dự thi, tài khoản bị tác động; có loại việc (đăng nhập, tài khoản, cuộc thi, bài dự thi, chấm, giải, triển lãm, bán) và câu mô tả dễ đọc; sửa cuộc thi / triển lãm / ngưỡng ghi rõ trường thay đổi (cũ → mới). Dữ liệu cá nhân (email, SĐT, địa chỉ, ngày sinh của tài khoản, học viên, khách hàng) **không** được ghi giá trị vào nhật ký, chỉ ghi là đã sửa hồ sơ (ngoại lệ: hủy giao dịch bán ghi **tên** khách mua, vì thao tác này xóa khách mua khỏi tranh). Nhật ký hiện trên trang của chính đối tượng (tab lịch sử) và trang nhật ký Admin (lọc theo loại việc, cuộc thi, triển lãm). Nhật ký không sửa được. |
| BR-52 | **Không ghi đè thay đổi của người khác**: sửa triển lãm, tranh gửi triển lãm, phần chấm và giải đã trao luôn dựa trên bản đang xem (cột `row_version`). Trên web, trang sửa triển lãm, sửa giá tranh, sửa giải đã trao, form chấm và mọi nút xử lý tranh của Staff (duyệt, từ chối, bán, không bán được, trả tiền, xóa) gửi kèm version của trang; trang đã cũ bị từ chối với thông báo tải lại. API trả 409 (thiếu version cũng bị từ chối) với các thao tác sửa, duyệt, bán, trả tiền, chấm và thu hồi giải; các thao tác chỉ dựa vào trạng thái (xóa, hủy, kết thúc triển lãm, học viên rút đề xuất) kiểm tra trạng thái hiện tại thay cho version. Service chỉ bỏ qua kiểm tra version khi được gọi từ bên trong hệ thống (job, seed), nơi không có trang nào đang mở. Hai lần lưu đúng cùng lúc cũng chỉ một lần thành công (SQL Server kiểm tra `row_version` khi ghi). |

### 4.6c Thông báo (M12) (bổ sung 30/11/2026)

| Mã | Quy tắc |
|---|---|
| BR-53 | Mỗi sự kiện ở bảng dưới tạo một dòng thông báo (chuông) cho từng người nhận, lưu ngay trong thao tác; lỗi khi báo **không** làm hỏng thao tác chính. E-mail và push gửi **chạy nền** sau đó; tắt ứng dụng thì phần chưa gửi bị bỏ, thông báo trong chuông vẫn còn. Người dùng chỉ xem và đánh dấu đọc thông báo của mình; chưa có tùy chọn tắt từng loại. Mở thông báo mà trang đích không còn (cuộc thi đã xóa, đề xuất triển lãm đã rút hoặc bị xóa) hoặc không còn xem được (không còn trong ban giám khảo, đã đổi vai trò) thì thông báo được đánh dấu đã đọc và báo "This competition is no longer available." / "This exhibition entry is no longer available." / "This page is no longer available." – web về trang thông báo, app báo ngay tại danh sách; mở từ push thì màn hình báo không còn và có nút Go back. |
| BR-54 | **Push là tùy chọn**: chỉ gửi khi đã cấu hình Firebase, chỉ tới tài khoản **đang hoạt động** và máy đã đăng nhập trong 60 ngày; nội dung thông báo (tên tranh, số tiền…) khi đó đi qua dịch vụ của Google. Đăng xuất hoặc hết phiên thì app hủy token của máy. Mọi chức năng bắt buộc chạy được khi không có Firebase và không có Internet. |
| BR-55 | **Kho tranh triển lãm** (chốt 14/12/2026): với mỗi tranh đưa triển lãm được (BR-40), học viên chọn: **Not offered** (mặc định – Staff phải mời, BR-51), **chỉ trưng bày, không bán**, hoặc **bán với giá X** (> 0 USD). Tranh có chọn khác "Not offered" vào **kho**; Staff duyệt kho của một triển lãm chưa bắt đầu (lọc tên tranh, học viên, cuộc thi; sắp theo điểm; 20 tranh/trang), tích chọn và thêm tối đa 50 tranh một lần: tranh thành ACCEPTED ngay, giá theo lựa chọn của học viên, học viên được báo. Tranh trong kho không xuất hiện ở danh sách mời; tranh có lời mời đang chờ không xuất hiện ở kho. Đổi lựa chọn chỉ áp dụng cho lần thêm sau. Khi học viên tự đề xuất hoặc đồng ý lời mời cũng chọn được "chỉ trưng bày". Tranh chỉ trưng bày (không có giá) không ghi nhận bán, hết triển lãm vẫn ACCEPTED (không thành UNSOLD). |
| BR-56 | **Thông tin bán công khai**: khách chỉ thấy tranh ACCEPTED, SOLD hoặc UNSOLD của triển lãm không bị hủy. Tranh đang bán: hiện giá chào khi triển lãm chưa kết thúc. Tranh đã bán: hiện giá bán và ngày bán. Không bao giờ hiện người mua, việc trả tiền cho học viên và ghi chú của Staff. Trang triển lãm chỉ hiện ảnh tranh công khai theo BR-20; các tranh còn lại chỉ được đếm. |

| Sự kiện | Người nhận | Chuông | E-mail | Push |
|---|---|:-:|:-:|:-:|
| Nhắc hạn nộp (1 ngày trước hạn, mỗi cuộc thi một lần) | Học viên active và STUDYING **chưa nộp** cuộc thi đó | ✔ | ✔ | ✔ |
| Cuộc thi đến ngày Competition announced: báo "New competition" vào ngày đó | Học viên active và STUDYING | ✔ | ✔ | ✔ |
| Nhắc chấm bài (1 ngày trước Grading ends, mỗi ngày kết thúc một lần) | Giám khảo active **còn bài chưa chấm** | ✔ | ✔ | ✔ |
| Hết hạn chấm mà chưa xong | Giám khảo còn bài chưa chấm; mọi Staff active | ✔ | ✔ | ✔ |
| Đến ngày công bố kết quả nhưng chưa đủ điều kiện | Mọi Staff active | ✔ | ✔ | ✔ |
| Mọi bài đã chấm xong, đồng điểm làm giải vượt số suất (BR-31; báo lại khi số liệu đổi) | Mọi Staff active | ✔ | ✔ | ✔ |
| Công bố kết quả | Mọi học viên đã nộp cuộc thi đó | ✔ | ✔ | ✔ |
| Được trao giải (cả khi công bố lại sau khi mở lại) | Học viên nhận giải | ✔ | ✔ | ✔ |
| Admin mở lại kết quả: giải bị gỡ tạm | Học viên đang giữ giải | ✔ | ✔ | ✔ |
| Admin mở lại kết quả: kết quả đang xem lại | Các học viên khác đã nộp cuộc thi đó | ✔ | – | ✔ |
| Đề xuất triển lãm được duyệt / bị từ chối (kèm lý do) | Học viên của tranh | ✔ | – | ✔ |
| Staff thêm tranh từ kho vào triển lãm (kèm giá, hoặc "chỉ trưng bày" – BR-55) | Học viên của tranh | ✔ | – | ✔ |
| Mời tranh vào triển lãm (kèm lời nhắn, hạn trả lời – BR-51) | Học viên của tranh | ✔ | ✔ | ✔ |
| Học viên đồng ý / từ chối lời mời | Staff đã mời | ✔ | – | ✔ |
| Lời mời bị thu hồi, triển lãm bị hủy hoặc bị xóa | Học viên của tranh | ✔ | – | ✔ |
| Tranh bị rút khỏi triển lãm – WITHDRAWN (kèm lý do) | Học viên của tranh | ✔ | – | ✔ |
| Staff xóa tranh khỏi triển lãm (kèm lý do; tranh REJECTED không báo) | Học viên của tranh | ✔ | – | ✔ |
| Tranh đã bán | Học viên của tranh | ✔ | ✔ | ✔ |
| Admin hủy giao dịch bán (kèm lý do) | Học viên của tranh | ✔ | ✔ | ✔ |
| Đã trả tiền bán tranh | Học viên của tranh | ✔ | – | ✔ |
| Bài bị loại sau công bố (kèm lý do) | Học viên của bài | ✔ | ✔ | ✔ |
| Admin mở lại kết quả (kèm lý do) | Ban giám khảo của cuộc thi | ✔ | – | ✔ |

Cột Push: chỉ khi BR-54 thỏa. E-mail gửi tới địa chỉ của tài khoản, kể cả tài khoản đang bị khóa (ví dụ báo tranh đã bán).

### 4.7 Vòng đời trạng thái

**a) Competition**

```
            now >= startDate           now > endDate                 Staff "Publish results"
UPCOMING ─────────────────► ONGOING ─────────────────────► CLOSED ────────────────────────► GRADED
 (sửa/xóa tự do)           (HV nộp/sửa/xóa bài)          (ban giám khảo chấm;          (công khai kết quả & bảng điểm;
                                                          Staff xem xếp hạng dự kiến)   hệ thống đã trao giải; chấm khóa,
                                                                                        giải chỉ sửa ngày/ghi chú, thu hồi)
                                                        CLOSED ◄──────────────────────── GRADED
                                                           Admin "Reopen results" (có lý do – BR-32)
```

**b) Submission** (trạng thái hiển thị, suy ra từ dữ liệu)

| Trạng thái | Điều kiện | Học viên được làm |
|---|---|---|
| SUBMITTED | Đã nộp, cuộc thi ONGOING | Sửa, thay ảnh, xóa, tải |
| LOCKED (chờ chấm) | Cuộc thi CLOSED, chưa đủ giám khảo chấm (chưa có kết quả) | Chỉ xem, tải |
| EVALUATED | Mọi giám khảo đã chấm → có kết quả (học viên chỉ thấy khi GRADED) | Xem bảng điểm & kết quả |
| AWARDED | Có AwardIssued | Xem giải |
| (DISQUALIFIED) | Evaluation.rating = DISQUALIFIED | Xem lý do |

**c) ExhibitionEntry**

```
 Student đề xuất                Staff duyệt
 ──────────► PENDING ──────────────────────► ACCEPTED ──(bán tại triển lãm)──► SOLD ──(trả tiền)──► paidToStudent = true
               │   └──(HV rút)──► [xóa]        │                                ▲  │
               └──(Staff từ chối)──► REJECTED  └──(triển lãm kết thúc)──► UNSOLD ┘  └──(Admin hủy bán, chưa trả)──► ACCEPTED / UNSOLD
                                                                  (bán muộn, soldDate trong khoảng ngày triển lãm)
 Staff thêm từ kho (BR-55) ─────────────────► ACCEPTED
 Học viên đồng ý lời mời (BR-51) ───────────► ACCEPTED

 PENDING / ACCEPTED ──► WITHDRAWN: triển lãm bị hủy; tranh được duyệt ở triển lãm trùng thời gian (chỉ PENDING);
                        tranh bán ở nơi khác; triển lãm bắt đầu mà đề xuất chưa được duyệt (chỉ PENDING)
```

**Exhibition:** UPCOMING → ONGOING → FINISHED theo ngày; UPCOMING → CANCELLED khi Staff hủy (BR-42).

Trạng thái thanh toán (`paymentStatus`, suy ra): `N/A` (chưa bán) → `UNPAID` (SOLD, chưa trả) → `PAID`.

**d) Account:** `ACTIVE` ⇄ `INACTIVE` (khóa/vô hiệu hóa).

---

## 5. Use case chính

### UC-01: Đăng nhập (F-M01-01)

| Mục | Nội dung |
|---|---|
| Actor | ADMIN, STAFF, TEACHER, STUDENT |
| Tiền điều kiện | Có Account, `active = true` |
| Luồng chính | 1. Người dùng mở `/login`. 2. Nhập username, mật khẩu. 3. Hệ thống so khớp BCrypt. 4. Tạo session, ghi nhật ký đăng nhập, chuyển về dashboard theo role (`/admin`, `/staff`, `/teacher`, học viên về trang cuộc thi `/student/competitions`). |
| Luồng phụ / ngoại lệ | 3a. Sai thông tin → "Invalid username or password." (không nói rõ sai trường nào); lần đăng nhập sai được ghi vào lịch sử đăng nhập của tài khoản có username đó. 3b. Tài khoản bị khóa → "Your account has been locked. Please contact the administrator.". 3c. Sai mật khẩu 5 lần trong 15 phút → tạm chặn tên đăng nhập đó 15 phút (BR-05). 1a. Đã đăng nhập mà vào `/login` → chuyển về dashboard. |
| Hậu điều kiện | Session có role; menu hiển thị theo role. |

### UC-02: Staff tạo cuộc thi, giải thưởng, ban giám khảo & tiêu chí (F-M05-01, F-M05-06, F-M21-01)

| Mục | Nội dung |
|---|---|
| Actor | STAFF |
| Tiền điều kiện | Đã đăng nhập role STAFF |
| Luồng chính | 1. Staff vào "Competitions" → "New competition". 2. Nhập tên, **timeline** (sáu mốc cố định bắt buộc theo thứ tự; chèn mốc tự đặt nếu cần – BR-29), mô tả, thể lệ, (ảnh bìa). 3. Trên cùng form: thêm các giải (tên, hạng, giá trị, số lượng, mô tả); tích chọn các giáo viên vào **ban giám khảo** và chọn trưởng ban trong số đó; chọn **tiêu chí** từ thư viện và nhập **% trọng số** (tổng hiện trực tiếp, phải đủ 100%; để trống thì form hỏi xác nhận chia đều phần còn lại). 4. Lưu → hệ thống kiểm tra BR-06, BR-09, BR-25, BR-26, lưu tất cả trong một lần. 5. Cuộc thi xuất hiện trên trang công khai từ ngày công bố (BR-29). |
| Luồng phụ / ngoại lệ | 4a. Ngày không hợp lệ / thiếu trường → báo lỗi tại trường. 4b. Tổng trọng số ≠ 100% hoặc trùng tiêu chí → báo lỗi tại mục tiêu chí; trưởng ban ngoài ban giám khảo, hoặc ban từ 2 người chưa chọn trưởng ban → từ chối (BR-25). 4c. Chưa có giải / ban giám khảo / tiêu chí → lưu được, trang chi tiết hiện cảnh báo. Sửa/xóa: theo BR-10, BR-11; bỏ giám khảo đã chấm thì phần chấm được giữ nhưng không tính, không đổi tiêu chí khi đã có bài được chấm (BR-25, BR-26). |
| Hậu điều kiện | Competition + CompetitionAward + ban giám khảo + tiêu chí lưu trong DB; học viên thấy cuộc thi; lịch sử cuộc thi ghi lại người tạo/sửa và các trường đổi. |

### UC-03: Học viên nộp bài dự thi (F-M06-01) – **use case cốt lõi**

| Mục | Nội dung |
|---|---|
| Actor | STUDENT |
| Tiền điều kiện | Đăng nhập STUDENT, trạng thái học STUDYING (BR-04a); cuộc thi ONGOING; học viên chưa có bài trong cuộc thi này (BR-15) |
| Luồng chính | 1. HV mở chi tiết cuộc thi ONGOING → "Submit". 2. Nhập tiêu đề, mô tả, chọn loại phần chữ và nhập thơ/trích dẫn/câu chuyện. 3. Chọn **1–5 ảnh** JPG/PNG/WebP của tác phẩm, chọn ảnh đại diện. 4. Gửi. 5. Server kiểm tra: thời hạn (BR-13), định dạng từng ảnh (BR-16), dung lượng (BR-17), số ảnh và dữ liệu bắt buộc (BR-18, BR-19). 6. Ghi từng file bằng File I/O của .NET (`IFormFile.CopyToAsync` vào `FileStream`) tới `uploads/submissions/{competitionId}/{guid}.{ext}` + thumbnail (BR-18); một ảnh bị từ chối thì xóa các file đã ghi. 7. Lưu Submission + các ảnh (`submittedAt = now`); lỗi DB thì xóa các file vừa ghi. 8. Thông báo thành công, chuyển tới trang chi tiết bài. |
| Luồng phụ / ngoại lệ | 5a. Quá hạn → từ chối "The submission deadline has passed" (BR-14). 5b. Không phải JPG/PNG/WebP thật / > 10 MB / quá 5 ảnh → báo lỗi, không lưu. 5c. Đã có bài trong cuộc thi, hoặc không ở trạng thái STUDYING → từ chối kèm lý do, về trang cuộc thi (bài cũ sửa bằng nút "Edit"). 6a. Lỗi ghi file (IOException) → rollback, không tạo Submission, thông báo lỗi chung. 7a. Lỗi DB sau khi ghi file → xóa file vừa ghi. |
| Hậu điều kiện | Submission + file ảnh tồn tại; tổng bài nộp trên trang chủ tăng 1. |

### UC-04: Học viên sửa / thay ảnh / xóa bài (F-M06-02..04)

| Mục | Nội dung |
|---|---|
| Actor | STUDENT |
| Tiền điều kiện | Bài thuộc học viên; cuộc thi ONGOING |
| Luồng chính | 1. HV vào "My entries" → chọn bài → "Edit". 2. Sửa nội dung; thêm ảnh, đánh dấu xóa ảnh, đổi ảnh đại diện (luôn còn 1–5 ảnh). 3. Lưu → kiểm tra BR-13, BR-16..19. 4. Ghi các file mới trước. 5. Cập nhật `updatedAt`, các ảnh và ảnh đại diện, lưu DB. 6. **Chỉ sau khi lưu DB thành công** mới xóa file của ảnh bị xóa; nếu lưu lỗi thì xóa file mới, bài vẫn giữ nguyên ảnh cũ (nhất quán file–DB). |
| Luồng phụ / ngoại lệ | Xóa: 1a. HV bấm "Delete" → xác nhận → xóa Submission + file. 3a. Quá hạn → nút Sửa/Xóa bị ẩn; nếu gọi trực tiếp URL → từ chối "The submission deadline has passed.". 3b. Bài không thuộc HV → 404 (không lộ là bài có tồn tại). |
| Hậu điều kiện | Bài cập nhật/bị xóa; file cũ không còn trên đĩa. |

### UC-05: Giám khảo chấm bài theo tiêu chí (F-M07-01..04, F-M07-10) (cập nhật 11/2026)

| Mục | Nội dung |
|---|---|
| Actor | TEACHER (thành viên ban giám khảo của cuộc thi) |
| Tiền điều kiện | Cuộc thi CLOSED (BR-21), có tiêu chí; giáo viên thuộc ban giám khảo (BR-25) |
| Luồng chính | 1. Giám khảo mở dashboard → cuộc thi đã đóng → "Grade N left" → danh sách bài (lọc "Not evaluated" = chưa chấm bởi mình). 2. Mở bài: xem các ảnh (zoom), mô tả, thơ/trích dẫn, ngày nộp. 3. Cho điểm 0–100 từng tiêu chí (kèm nhận xét riêng nếu muốn); điểm tổng có trọng số hiện ngay. 4. Nhập nhận xét chung (điểm mạnh bắt buộc). 5. Lưu → server tính lại điểm tổng, lưu phần chấm của giám khảo. 6. Nếu đây là giám khảo cuối cùng chấm bài này → hệ thống tính kết quả của bài (trung bình, xếp loại theo ngưỡng). 7. Trang cho thấy ai trong ban đã chấm (không thấy điểm người khác). |
| Luồng phụ / ngoại lệ | 1a. Cuộc thi còn ONGOING → bài không hiển thị (404), dashboard chỉ ghi ngày đóng. 1b. Không thuộc ban giám khảo → không thấy cuộc thi / bài (404). 3a. Thiếu điểm một tiêu chí / điểm ngoài 0–100 / quá 2 số lẻ → lỗi tại dòng đó. 3b. Chọn "Disqualify" mà không nhập lý do → lỗi (BR-23). 3c. Bài nộp sau hạn → chỉ được loại, form gợi ý sẵn lý do. 5a. Phần chấm đã đổi ở cửa sổ khác → yêu cầu tải lại. 5b. Cuộc thi đã GRADED → chỉ xem, kèm bảng điểm của cả ban. Ngoài khoảng Grading starts – Grading ends → chỉ xem, báo "Grading starts on …" / "Grading ended on …" (BR-29). |
| Hậu điều kiện | Có phần chấm của giám khảo; khi mọi giám khảo đã chấm mọi bài, Staff công bố được (BR-08). |

### UC-06: Staff công bố kết quả, hệ thống tự trao giải (F-M05-08, F-M08-01, F-M08-06) (cập nhật 11/2026)

| Mục | Nội dung |
|---|---|
| Actor | STAFF, SYSTEM |
| Tiền điều kiện | Cuộc thi CLOSED, có ban giám khảo, mọi bài đã được mọi giám khảo chấm (không bắt buộc có CompetitionAward – BR-09) |
| Luồng chính | 1. Staff mở cuộc thi → xem "Jury and criteria" (tiến độ từng giám khảo) và **"Ranking preview"**: bài xếp theo điểm trung bình, hạng (đồng điểm = đồng hạng), xếp loại, giải dự kiến. 2. Nhập nhận xét chung (tùy chọn; công bố lại thì ô có sẵn nhận xét lần trước) → "Publish results" (web), hoặc "Publish" trên app (xác nhận → nhập nhận xét). 3. Hệ thống tính lại kết quả với ngưỡng hiện tại, xếp hạng (BR-28), trao giải theo hạng và số suất (BR-30, BR-31), chuyển GRADED, gửi thông báo kết quả cho mọi học viên đã nộp và thông báo được giải cho người đạt giải. |
| Luồng phụ / ngoại lệ | 2a. Có mốc Results announcement → đến ngày hệ thống tự làm bước công bố (không cần Staff), chưa đủ điều kiện thì báo Staff và tự công bố khi đủ (BR-08, BR-29). 3a. Còn bài chưa được cả ban chấm → từ chối, báo số bài còn lại. 3b. Chưa có ban giám khảo → từ chối "This competition has no jury yet". 3c. Không có giải → vẫn công bố, cảnh báo 0 giải. 3d. Số bài được xếp hạng ít hơn số suất giải → suất dư để trống. Sau công bố: Staff thu hồi giải khi có vi phạm (bắt buộc lý do, suất để trống – BR-33); Staff/Admin loại bài, Admin mở lại kết quả (BR-32). |
| Hậu điều kiện | Trang chủ hiển thị học viên đạt giải; học viên thấy bảng điểm, xếp loại, nhận xét, giải. |

### UC-07: Gửi tranh đến triển lãm, bán và trả tiền cho học viên (F-M09-04..08)

| Mục | Nội dung |
|---|---|
| Actor | STUDENT, STAFF, ADMIN (hủy giao dịch bán) |
| Tiền điều kiện | Có Exhibition UPCOMING; bài của HV thuộc cuộc thi đã GRADED, không bị loại (BR-40) |
| Luồng chính | 1. HV xem triển lãm sắp tới → "Propose an artwork". 2. Chọn bài đủ điều kiện, nhập giá đề xuất → entry PENDING. 3. Staff vào "Artworks" → duyệt → ACCEPTED. 4. Tại triển lãm, tranh bán được: Staff chọn entry → "Sold": nhập/chọn Customer, giá bán, ngày bán → SOLD. 5. Khi trả tiền cho HV: Staff "Paid to student": số tiền, ngày trả → `paidToStudent = true`. 6. HV xem trạng thái ở "My artworks on show". |
| Luồng phụ / ngoại lệ | 2a. Bài đã bán, đã gửi tới triển lãm này, hoặc đã được duyệt ở triển lãm trùng thời gian → từ chối (BR-43). 3a. Staff từ chối → REJECTED + lý do. 3b. Staff tự tìm bài BEST (F-M07-06) và tạo entry ACCEPTED với giá HV đã báo. 3c. Duyệt xong → đề xuất trùng thời gian của tranh thành WITHDRAWN. 3d. Triển lãm bắt đầu mà chưa duyệt → WITHDRAWN. 3e. Staff hủy triển lãm trước khi bắt đầu → các entry PENDING/ACCEPTED thành WITHDRAWN. 3f. Học viên đổi giá khi Staff đang mở trang → duyệt bị từ chối, phải tải lại (BR-52). 4a. Triển lãm kết thúc không bán → UNSOLD (vẫn ghi nhận bán muộn được, BR-44). 4b. Bán nhầm / khách trả tranh, chưa trả HV → Admin hủy giao dịch bán (BR-43). 5a. Chưa SOLD → không cho ghi nhận trả tiền. |
| Hậu điều kiện | Entry có đầy đủ giá đề xuất, giá bán, khách mua, trạng thái trả tiền → dùng cho RPT-04, RPT-05. |

### UC-08: Admin quản lý học viên / nhân viên / giáo viên (F-M03, F-M04)

| Mục | Nội dung |
|---|---|
| Actor | ADMIN |
| Tiền điều kiện | Đăng nhập ADMIN |
| Luồng chính | 1. Admin vào "Students" (hoặc "Staff" – gồm STAFF, TEACHER, ADMIN). 2. Tìm kiếm theo tên/mã/lớp/role… 3. "Add new": nhập thông tin đăng nhập + cá nhân + nhập học (hoặc công việc + ghi chú). 4. Lưu: hệ thống kiểm tra BR-01, BR-02, băm mật khẩu BCrypt, tạo Account + Profile trong **1 transaction**. 5. Sửa/xem chi tiết tương tự; trang chi tiết có tab lịch sử đăng nhập / hoạt động / thay đổi. |
| Luồng phụ / ngoại lệ | 4a. Trùng username/email/mã → báo lỗi tại trường. Xóa: đã có dữ liệu → hệ thống đề xuất vô hiệu hóa thay vì xóa (BR-04). Xóa chính mình / ADMIN cuối → từ chối (BR-03). |
| Hậu điều kiện | Account + Profile được tạo/cập nhật; người dùng đăng nhập được. |

---

## 6. User stories & Acceptance criteria

Định dạng: *Là <role>, tôi muốn <mục tiêu>, để <lợi ích>.* Tiêu chí chấp nhận viết theo Given/When/Then (dùng trực tiếp cho test case ở Phần 4).

### US-01 (F-M01-01, F-M01-03) – Đăng nhập & phân quyền
*Là người dùng, tôi muốn đăng nhập để dùng đúng chức năng của vai trò mình.*
- **AC1:** Given tài khoản hợp lệ, active, When đăng nhập đúng mật khẩu, Then vào trang đúng role: dashboard `/admin`, `/staff`, `/teacher`; học viên vào trang cuộc thi `/student/competitions` (dashboard `/student` ở menu).
- **AC2:** Given sai mật khẩu, When đăng nhập, Then hiện thông báo lỗi chung và vẫn ở trang login.
- **AC3:** Given tài khoản bị khóa, When đăng nhập, Then bị từ chối với thông báo "account locked".
- **AC4:** Given đăng nhập role STUDENT, When truy cập `/admin/**`, Then nhận trang 403.
- **AC5:** Given chưa đăng nhập, When truy cập `/student/**`, Then bị chuyển tới `/login`.

### US-02 (F-M02-01..04) – Trang chủ
*Là khách, tôi muốn xem các cuộc thi và học viên đạt giải để biết hoạt động của học viện.*
- **AC1:** Given có cuộc thi startDate > hôm nay, When mở trang chủ, Then nó nằm trong mục "Upcoming".
- **AC2:** Given cuộc thi ONGOING có 12 bài nộp, When mở trang chủ, Then hiển thị cuộc thi đó với "12 entries".
- **AC3:** Given cuộc thi GRADED gần nhất có 3 giải đã trao, When mở trang chủ, Then hiển thị 3 học viên + tên giải.
- **AC4:** Given cuộc thi CLOSED chưa công bố, Then **không** hiển thị kết quả của cuộc thi đó.

### US-03 (F-M03-01..05) – Admin quản lý nhân viên
*Là Admin, tôi muốn thêm/sửa/xóa/tìm nhân viên kèm thông tin đăng nhập, cá nhân, công việc, ghi chú để quản lý nhân sự.*
- **AC1:** Given form đầy đủ hợp lệ, When lưu, Then tạo Account (mật khẩu BCrypt) + StaffProfile, nhân viên đăng nhập được.
- **AC2:** Given username đã tồn tại, When lưu, Then báo "Username already exists", không tạo bản ghi.
- **AC3:** Given nhập "toán" vào ô môn phụ trách, When tìm kiếm, Then chỉ hiển thị nhân viên có môn chứa "toán".
- **AC4:** Given giáo viên đã từng chấm bài, When xóa, Then hệ thống vô hiệu hóa thay vì xóa và thông báo rõ.
- **AC5:** Given form nhân viên, When chọn role, Then chỉ có STAFF, TEACHER, ADMIN.

### US-04 (F-M04-01..06) – Admin quản lý học viên; Staff xem học viên
*Là Admin, tôi muốn quản lý hồ sơ học viên (đăng nhập, cá nhân, nhập học); là Staff, tôi muốn xem hồ sơ học viên.*
- **AC1:** Given dữ liệu hợp lệ, When Admin lưu học viên mới, Then học viên đăng nhập được với role STUDENT.
- **AC2:** Given học viên chưa có bài nộp, When Admin xóa và xác nhận, Then bản ghi bị xóa.
- **AC3:** Given đăng nhập STAFF, When mở chi tiết học viên, Then thấy thông tin cá nhân + nhập học, **không** có nút Sửa/Xóa.

### US-05 (F-M05-01..06, 09) – Quản lý cuộc thi
*Là Staff, tôi muốn tạo cuộc thi với ngày, thể lệ và giải thưởng để học viên tham gia.*
- **AC1:** Given startDate > endDate, When lưu, Then báo lỗi "End date must be on or after the start date".
- **AC2:** Given cuộc thi đã có bài nộp, When xóa, Then bị từ chối với thông báo "A competition with submissions cannot be deleted.".
- **AC3:** Given cuộc thi đã mở nộp bài có 3 CompetitionAward, When học viên xem chi tiết, Then thấy 3 giải với giá trị và số lượng.
- **AC4:** Given hôm nay nằm giữa start và end, When xem danh sách, Then trạng thái hiển thị ONGOING.
- **AC5:** Given tiêu chí 40% + 40% + 10%, When lưu, Then báo "The weights of the criteria must add up to exactly 100 %".
- **AC7:** Given mốc Competition announced ngày mai, When khách mở trang cuộc thi, Then nhận 404; When đến ngày đó, Then thấy đầy đủ tên, ngày, mô tả, thể lệ, giải và timeline (BR-29).
- **AC8:** Given thiếu một trong sáu mốc cố định, hoặc Grading ends trước Grading starts, When lưu, Then báo lỗi tại dòng đó ("Please choose the day …" / "Grading must not end before it starts").
- **AC9:** Given tích 2 giám khảo và chọn Chair là người thứ ba, When lưu, Then bị từ chối "The chair must be on the jury.", giữ nguyên dữ liệu đã nhập (BR-25).
- **AC11:** Given tích 2 giám khảo và chưa chọn Chair, When lưu, Then bị từ chối "Please choose the chair of the jury." (BR-25).
- **AC10:** Given chọn 3 tiêu chí và để trống %, When lưu, Then form hỏi xác nhận chia đều 33.34 / 33.33 / 33.33 rồi mới lưu (BR-26).
- **AC6:** Given cuộc thi đã có bài được chấm, When đổi trọng số, Then bị từ chối; When bỏ giám khảo đã chấm khỏi ban, Then lưu được, phần chấm của người đó được giữ nhưng không tính nữa và kết quả các bài được tính lại (BR-25).

### US-06 (F-M06-01) – Nộp bài
*Là học viên, tôi muốn upload 1–5 ảnh tác phẩm kèm thơ/trích dẫn trước hạn để tham gia cuộc thi.*
- **AC1:** Given cuộc thi ONGOING và 3 file (.jpg 2 MB, .png 4 MB, .webp 1 MB), When nộp, Then bài được lưu với 3 ảnh, file tồn tại trong `uploads/submissions/{id}/`, thấy bài trong "My entries".
- **AC2:** Given file .gif (hoặc file .png giả mạo – đổi đuôi, magic bytes không khớp), When nộp, Then báo "Only JPG, PNG or WebP images are allowed" / "The file is not a valid JPG, PNG or WebP image", không lưu.
- **AC3:** Given file 11 MB, When nộp, Then báo "Images must be 10 MB or smaller"; Given 6 ảnh, Then báo "An entry can have at most 5 pictures of the artwork".
- **AC4:** Given cuộc thi đã qua hạn, When gửi request nộp (kể cả gọi thẳng URL), Then bị từ chối "The submission deadline has passed".
- **AC5:** Given học viên đã có bài trong cuộc thi, When mở form nộp hoặc gửi bài lần nữa, Then bị từ chối "You have already submitted to this competition. Use Edit instead." và về trang cuộc thi.
- **AC6:** Given học viên SUSPENDED / DROPPED / GRADUATED, When nộp bài mới, Then bị từ chối "Only students who are currently studying can submit a new entry. Please contact the office." (BR-04a).

### US-07 (F-M06-02..04) – Sửa/xóa bài
*Là học viên, tôi muốn sửa tranh hoặc phần chữ, hoặc xóa bài khi chưa hết hạn.*
- **AC1:** Given bài của tôi, cuộc thi ONGOING, When xóa 1 ảnh và thêm 1 ảnh mới, Then ảnh mới hiển thị và file ảnh bị xóa không còn trên đĩa; When xóa hết ảnh, Then bị từ chối (cần ≥ 1 ảnh).
- **AC2:** Given cuộc thi CLOSED, When mở bài, Then không thấy nút Sửa/Xóa.
- **AC3:** Given bài của học viên khác, When gọi URL sửa/xóa, Then nhận 404.
- **AC4:** Given ONGOING, When xóa và xác nhận, Then bài + file bị xóa, tổng bài nộp trên trang chủ giảm 1.

### US-08 (F-M06-05, 06) – Tìm kiếm & tải bài
*Là học viên, tôi muốn tìm và tải lại các bài mình đã nộp.*
- **AC1:** Given tôi có 5 bài, When lọc theo cuộc thi X, Then chỉ hiện bài của cuộc thi X.
- **AC2:** When bấm "Download" ở một ảnh, Then trình duyệt tải file gốc của ảnh đó với tên file gốc (header `Content-Disposition: attachment`).

### US-09 (F-M07-01..11) – Chấm bài theo tiêu chí (cập nhật 11/2026)
*Là giáo viên trong ban giám khảo, tôi muốn chấm điểm từng tiêu chí kèm nhận xét để đánh giá công bằng, độc lập.*
- **AC1:** Given cuộc thi ONGOING, When mở URL bài/ảnh của cuộc thi đó (kể cả là giám khảo), Then nhận 404.
- **AC2:** Given TEACHER không thuộc ban giám khảo, When mở bài của cuộc thi, Then nhận 404; STAFF không có trang chấm (403).
- **AC3:** Given CLOSED, tiêu chí A 60%, B 40%, When cho A = 80, B = 90 và nhập điểm mạnh, lưu, Then điểm tổng của giám khảo = 84.00, tiến độ của giám khảo tăng 1.
- **AC4:** Given thiếu điểm một tiêu chí hoặc điểm 101 / 80.555, When lưu, Then báo lỗi tại dòng đó.
- **AC5:** Given chọn "Disqualify" và để trống lý do, When lưu, Then báo lỗi bắt buộc nhập lý do.
- **AC6:** Given ban 2 giám khảo, giám khảo 1 đã chấm, When giám khảo 2 mở bài, Then chỉ thấy "đã chấm" của giám khảo 1, không thấy điểm; bài chưa có kết quả.
- **AC7:** Given hai giám khảo cho tổng 84 và 91, ngưỡng BETTER ≥ 80, BEST ≥ 90, When giám khảo cuối lưu, Then kết quả bài = 87.50, BETTER.
- **AC8:** Given cuộc thi GRADED, When sửa phần chấm, Then bị từ chối; trang hiện bảng điểm của cả ban.

### US-10 (F-M05-08, F-M06-07, 08) – Công bố & xem kết quả
*Là học viên, tôi muốn xem xếp loại và nhận xét cho các bài của mình, và xem các bài BEST để học hỏi.*
- **AC1:** Given cuộc thi còn 2 bài chưa được cả ban chấm, When Staff bấm công bố, Then bị từ chối "2 submissions have not been graded by the whole jury yet".
- **AC2:** Given cuộc thi CLOSED (chưa công bố) đã chấm bài tôi, When tôi xem bài, Then hiển thị "Awaiting results".
- **AC3:** Given GRADED, When xem bài của tôi, Then thấy bảng điểm: điểm từng tiêu chí của từng giám khảo, trung bình, tổng, xếp loại, nhận xét từng giám khảo.
- **AC4:** Given GRADED, When mở "Best works", Then thấy mọi bài BEST kèm nhận xét của giám khảo (không tên, không điểm); When học viên khác hoặc khách gọi thẳng URL/API bảng điểm của bài người khác, Then không nhận được điểm (404/không có dữ liệu).

### US-11 (F-M08-01..06) – Trao giải tự động (cập nhật 11/2026)
*Là Staff, tôi muốn hệ thống trao giải đúng theo điểm khi tôi công bố, để kết quả khách quan.*
- **AC1:** Given giải Nhất (1 suất), Nhì (1 suất) và 3 bài có điểm 92.5, 92.5, 88, When công bố, Then hai bài 92.5 cùng nhận giải Nhất (đủ giá trị), bài 88 nhận giải Nhì.
- **AC2:** Given bài điểm cao nhất bị DISQUALIFIED, When công bố, Then bài đó không được xếp hạng, giải đi theo bài kế tiếp.
- **AC3:** Given bài 89.995 và 90.00, When xếp hạng, Then hai bài khác hạng (không làm tròn trước khi so).
- **AC4:** When Staff mở trang "Issue award" hoặc gọi API trao tay, Then bị từ chối "Awards are given automatically…".
- **AC5:** Given giải đã trao, When Staff thu hồi không nhập lý do, Then bị từ chối; có lý do → giải bị xóa, suất để trống, nhật ký ghi lý do.
- **AC6:** When học viên xem "Awards", Then thấy giải đã trao của các cuộc thi GRADED.
- **AC7:** Given bài cao nhất chỉ 42 điểm (NORMAL), When công bố, Then bài đó vẫn nhận giải Nhất (chỉ xét thứ hạng – BR-30).
- **AC9:** Given mốc Results announcement là hôm nay và mọi bài đã chấm đủ, When job chạy, Then kết quả được công bố, giải được trao; Given còn bài chưa chấm, Then không công bố và Staff được báo một lần (BR-08, BR-29).
- **AC8:** Given cuộc thi GRADED, When Staff hoặc Admin loại một bài có lý do, Then bài thành DISQUALIFIED, giải bị thu hồi, bài rời trang công khai, học viên được báo; When Admin mở lại kết quả có lý do, Then cuộc thi về CLOSED, giám khảo sửa được điểm (BR-32).

### US-12 (F-M09-01..03) – Quản lý triển lãm
*Là Staff, tôi muốn quản lý các triển lãm sắp tới trong nước để học viên biết và gửi tranh.*
- **AC1:** Given dữ liệu hợp lệ, When Staff tạo triển lãm, Then học viên thấy triển lãm trong mục "Upcoming Exhibitions".
- **AC2:** Given triển lãm đã có tranh gửi, When xóa, Then bị từ chối.
- **AC3:** Given triển lãm chưa bắt đầu, When Staff hủy có lý do, Then triển lãm CANCELLED, tranh PENDING/ACCEPTED thành WITHDRAWN, học viên được báo (BR-42).
- **AC4:** Given hai Staff cùng mở form sửa một triển lãm, When người thứ hai lưu sau, Then bị từ chối và phải tải lại (BR-52).

### US-13 (F-M09-04..12) – Tranh triển lãm, bán & trả tiền
*Là học viên, tôi muốn gửi tranh của mình (cuộc thi đã công bố kết quả) đi triển lãm với giá tôi đặt và theo dõi tình trạng bán, nhận tiền.*
- **AC1:** Given bài BEST, triển lãm UPCOMING, When gửi với giá $200.00, Then tạo entry PENDING với askingPrice = 200.00.
- **AC2:** Given bài bị loại (DISQUALIFIED), When gửi, Then bài không có trong danh sách chọn; bài GOOD thì có (mọi xếp loại khác đều được).
- **AC3:** Given entry ACCEPTED, When Staff đánh dấu SOLD mà không chọn khách mua, Then báo lỗi.
- **AC4:** Given entry PENDING, When Staff nhập "Paid to student", Then bị từ chối (chưa SOLD).
- **AC5:** Given SOLD $250.00 và đã trả, When học viên xem, Then thấy: giá đề xuất, "Sold", giá khách trả $250.00, "Paid" + ngày trả.
- **AC6:** Given tranh đã SOLD, When gửi sang triển lãm khác, Then bị từ chối.
- **AC7:** Given Staff đang mở trang đề xuất giá $200, When học viên đổi giá thành $300 rồi Staff bấm Accept, Then bị từ chối và phải tải lại để thấy giá mới (BR-46, BR-52).

### US-14 (F-M10-01) – Báo cáo bài nộp
*Là Staff, tôi muốn xem các bài nộp trong khoảng thời gian cho 1 cuộc thi theo xếp loại.*
- **AC1:** Given cuộc thi X, từ 01/11 đến 10/11, xếp loại BEST, When chạy báo cáo, Then chỉ liệt kê bài của X, `submittedAt` trong khoảng, rating BEST, kèm tổng số dòng.
- **AC2:** Given không có dữ liệu, Then hiển thị "No data".

### US-15 (F-M11-01..09) – Tổng quan (trước đây "Manager xem"; từ 11/2026 thuộc STAFF)
*Là Staff, tôi muốn xem toàn bộ học viên, nhân viên, cuộc thi, bài nộp, đánh giá, giải, tranh triển lãm và việc đang chờ.*
- **AC1:** Given đăng nhập STAFF, When mở dashboard, Then thấy "Needs attention" (bài chưa chấm xong, cuộc thi đã đóng, đề xuất triển lãm, tiền chưa trả) và các số liệu tổng (HV, NV/GV, cuộc thi theo trạng thái, bài nộp, giải, tranh đã bán, tổng tiền bán), lọc tháng/năm có so sánh kỳ trước.
- **AC2:** Given đăng nhập TEACHER, When gọi URL POST sửa cuộc thi của Staff, Then nhận 403.
- **AC3:** Given đăng nhập TEACHER, When mở dashboard, Then chỉ thấy các cuộc thi mình là giám khảo và tiến độ chấm của mình.

### US-16 (F-M17-01) – Nhật ký theo đối tượng (cập nhật 11/2026)
*Là Staff/Admin, tôi muốn xem lịch sử của từng cuộc thi, triển lãm, bài và tài khoản để truy vết khi có vấn đề.*
- **AC1:** Given Staff sửa ngày kết thúc cuộc thi, When mở tab lịch sử của cuộc thi, Then thấy dòng "<tên> (Staff) Edited the competition …" kèm "End date: cũ → mới".
- **AC2:** Given giám khảo mở một bài, When Staff xem lịch sử bài, Then thấy "Opened the entry"; mở lại trong 10 phút không tạo dòng mới.
- **AC3:** Given đăng nhập sai bằng username của giáo viên A, When Admin mở tab "Login history" của A, Then thấy "Sign-in refused".
- **AC4:** When Admin lọc nhật ký theo cuộc thi X, Then chỉ thấy các dòng của X (gồm bài, chấm, giải của X).

---

## 7. Danh sách báo cáo

| Mã | Tên báo cáo | Tham số lọc | Cột hiển thị | Tổng/Thống kê | Actor |
|---|---|---|---|---|---|
| RPT-01 | **Bài nộp theo khoảng thời gian cho 1 cuộc thi theo xếp loại** (yêu cầu đề bài) | Cuộc thi (bắt buộc), Từ ngày – Đến ngày (theo `submittedAt`), Xếp loại (nhiều lựa chọn, có "Not graded"), Lớp (tùy chọn) | STT, Mã HV, Họ tên, Lớp, Tiêu đề tranh, Ngày nộp, Ngày sửa cuối, Xếp loại, Người chấm (= **trưởng ban giám khảo**, ghi ở kết quả cuối; điểm từng giám khảo xem ở bảng điểm), Ngày có kết quả, Đạt giải (có/không) | Tổng số bài; số bài theo từng xếp loại | STAFF |
| RPT-02 | Thống kê tham gia & xếp loại theo cuộc thi | Khoảng thời gian cuộc thi, Trạng thái cuộc thi | Cuộc thi, Ngày bắt đầu–kết thúc, Trạng thái, Số HV active (tài khoản active và đang STUDYING – BR-04a), Số bài nộp, % tham gia (HV active có bài / HV active), Số chưa nộp, Số BEST/BETTER/GOOD/MODERATE/NORMAL/DISQUALIFIED, Số chưa chấm | Dòng tổng; chi tiết: danh sách HV **chưa nộp** (BR-12) | STAFF |
| RPT-03 | Giải thưởng đã trao | Cuộc thi, Khoảng ngày trao, Học viên | Cuộc thi, Giải, Hạng, Giá trị giải (USD), Học viên, Tranh, Ngày trao, Người ghi nhận (Issued by), Ghi chú | Tổng số giải, **tổng giá trị giải** (Financial; đồng giải tính đủ từng giải) | STAFF |
| RPT-04 | Tranh triển lãm & doanh thu bán tranh | Triển lãm, Khoảng ngày, Trạng thái entry, Học viên | Triển lãm, Tranh, Học viên, Xếp loại, Giá đề xuất, Trạng thái, Giá bán, Ngày bán, Khách mua, Đã trả HV, Số tiền trả, Ngày trả | Số tranh gửi/đã bán/chưa bán, **tổng giá đề xuất, tổng giá bán**, chênh lệch | STAFF |
| RPT-05 | Công nợ trả tiền cho học viên | Triển lãm, Học viên, Khoảng ngày bán | Học viên, Mã HV, Tranh, Triển lãm, Ngày bán, Giá bán, Số ngày chưa trả | Tổng tiền chưa trả | STAFF |
| RPT-06 | Hồ sơ thành tích học viên | Học viên (bắt buộc), Khoảng thời gian | Cuộc thi, Tranh, Ngày nộp, Xếp loại, Nhận xét tóm tắt, Giải, Triển lãm/Đã bán | Số cuộc thi tham gia, số BEST, số giải, tổng tiền bán tranh | STAFF |
| RPT-07 | Thống kê tài khoản | Role, Trạng thái, Lớp/Khóa | Role, Số tài khoản active/inactive; HV theo lớp/khóa | Tổng | ADMIN, STAFF |

> Báo cáo hiển thị dạng bảng HTML có nút "Print" (CSS `@media print`), tối đa 1.000 dòng trên trang (tổng vẫn tính trên toàn bộ dữ liệu). Cả 7 báo cáo xuất được PDF/Excel (M14).

---

## 8. Yêu cầu phi chức năng

| Mã | Nhóm | Yêu cầu | Cách đáp ứng / kiểm chứng |
|---|---|---|---|
| NFR-01 | Bảo mật – mật khẩu | Băm BCrypt, không lưu/ghi log mật khẩu rõ | Thư viện `BCrypt.Net-Next` (`BCrypt.HashPassword` / `Verify`); kiểm tra DB không có plaintext |
| NFR-02 | Bảo mật – phân quyền | Kiểm tra quyền ở URL + service (ownership); mặc định từ chối | `[Authorize(Roles = ...)]` theo Area + kiểm tra chủ sở hữu trong Service; test 403 |
| NFR-03 | Bảo mật – web | CSRF token cho mọi form POST; chống XSS (Razor tự mã hóa HTML); chống SQL injection (EF Core/LINQ tham số hóa) | Anti-forgery token của ASP.NET Core, Razor encode; không nối chuỗi SQL; header CSP chỉ cho script là file của trang này. Chi tiết: `06_Bao_mat.md` |
| NFR-04 | Bảo mật – file | Chỉ JPG/PNG/WebP thật (magic bytes + giải mã), ≤ 10 MB/ảnh, ≤ 5 ảnh/bài, tên file Guid, chặn path traversal, phục vụ ảnh qua controller có kiểm tra quyền (cả với giám khảo trước hạn nộp); xóa EXIF/GPS khi lưu; giới hạn 30 lần gửi file/phút mỗi tài khoản, API 600 lần/phút | BR-16..18, BR-20; `06_Bao_mat.md` |
| NFR-05 | Session | Hết hạn sau 30 phút không hoạt động ("Ghi nhớ đăng nhập": 7 ngày; JWT app: 7 ngày); đăng xuất hủy session; khóa / đổi role / đổi mật khẩu hủy mọi session ngay (BR-05) | Cookie `ExpireTimeSpan = 30 phút`, `SlidingExpiration`; mỗi request kiểm tra `account.active` + `security_stamp` (cookie `OnValidatePrincipal`, JWT `OnTokenValidated`) |
| NFR-06 | Validate | Validate cả client (HTML5/Bootstrap) và server (DataAnnotations `[Required]`, `[StringLength]`, `[EmailAddress]`, `[Range]`…); thông báo lỗi **tiếng Anh** tại từng trường | Test nhập sai |
| NFR-07 | Toàn vẹn dữ liệu | Ràng buộc FK, UNIQUE (BR-01, BR-15, BR-31), CHECK (giá ≥ 0, ngày); thao tác ghi nhiều bảng trong một lần `SaveChangesAsync` của EF Core (một transaction), hoặc transaction EF Core tường minh khi có nhiều bước; file và DB nhất quán: file mới bị xóa nếu lưu DB lỗi, file cũ chỉ xóa sau khi lưu thành công | Script DDL Phần 2 |
| NFR-08 | Hiệu năng | Trang danh sách < 2 giây với 1.000 bài nộp; phân trang 10–20 dòng; index các cột lọc (competitionId, studentId, submittedAt, rating); trang công khai giữ trong bộ nhớ 60 giây cho khách, xóa ngay khi có thay đổi; nén khi gửi | Đo với 1.517 bài: mọi trang < 50 ms (`07_Trien_khai.md`); `PublicPageTests` |
| NFR-09 | Khả dụng (usability) | Giao diện nhất quán Bootstrap 5, menu theo role, breadcrumb, thông báo flash thành công/lỗi, xác nhận trước khi xóa | GUI Standards Document |
| NFR-10 | Responsive | Dùng tốt trên desktop, tablet, mobile (≥ 360 px) | Kiểm tra Chrome DevTools |
| NFR-11 | Ngôn ngữ | **Giao diện và dữ liệu mẫu bằng tiếng Anh** (ngôn ngữ chính). UTF-8 toàn hệ thống (DB `NVARCHAR`, collation `Vietnamese_100_CI_AS_SC_UTF8`) để vẫn lưu và hiển thị đúng nội dung tiếng Việt người dùng nhập (thơ, mô tả). Giao diện tiếng Việt đã bỏ (M19) | Kiểm tra mọi trang hiển thị tiếng Anh; nhập thử tiếng Việt có dấu |
| NFR-12 | Tương thích | Chrome, Edge, Firefox bản mới | |
| NFR-13 | Sao lưu | Theo đặc tả eProject: **sao lưu mã nguồn và dữ liệu mỗi ngày** – Git push hằng ngày; script `BACKUP DATABASE` SQL Server + nén thư mục `uploads/` | Checklist hằng ngày |
| NFR-14 | Khả năng bảo trì | Kiến trúc phân lớp Controller – Service – DbContext (EF Core) – Entity; **mọi khối mã có chú thích** (yêu cầu đặc tả); đặt tên theo chuẩn C# | Code review |
| NFR-15 | Cấu hình | Đường dẫn `uploads/`, giới hạn dung lượng, kết nối DB nằm trong `appsettings.json` | |
| NFR-16 | Ghi log | Log lỗi (Serilog, `Serilog.AspNetCore`) ra file; không log dữ liệu nhạy cảm. Thao tác quan trọng (POST trong các Area, thu hồi giải kèm lý do) ghi thêm vào nhật ký hoạt động (bảng `audit_log`, F-M17-01) | |
| NFR-17 | Múi giờ & định dạng | Văn hóa mặc định `en-US` (cố định trong `Program.cs`, không phụ thuộc ngôn ngữ Windows); múi giờ học viện Asia/Ho_Chi_Minh; ngày hiển thị `dd MMM yyyy` (ví dụ 05 Nov 2026); tiền `$#,##0.00` | Nhập giá có phần thập phân trên máy Windows tiếng Việt vẫn đúng |
| NFR-18 | Triển khai | Chạy được bằng `dotnet run` (hoặc F5 trong Visual Studio) trên Windows, SQL Server 2022 trở lên (Developer/Express, hoặc Docker); có script tạo DB + dữ liệu mẫu | Hướng dẫn cài đặt |

---

## 9. Danh sách màn hình (Screen list)

### 9.1 Chung / GUEST

| Mã | Màn hình | URL gợi ý | Chức năng liên quan |
|---|---|---|---|
| SCR-01 | Trang chủ | `/` | F-M02-01..04, 06, 07 |
| SCR-02 | Danh sách, tìm kiếm & chi tiết cuộc thi (công khai) | `/gallery/competitions` (trang chính, tab + lọc), `/competitions/search` (tìm kiếm gọn), `/competitions/{id}` | F-M02-05, F-M05-04 |
| SCR-03 | Đăng nhập | `/login` | F-M01-01 |
| SCR-04 | Hồ sơ cá nhân & đổi mật khẩu | `/profile` | F-M01-04, 05 |
| SCR-05 | Trang lỗi 403/404/500 | `/error` | F-M01-07 |
| SCR-06 | Giới thiệu, liên hệ, FAQ, quyền riêng tư / `/gallery` = tranh đạt giải; `/gallery/all`, `/gallery/new` và các danh mục = tranh BEST hoặc đạt giải | `/about`, `/contact`, `/faq`, `/privacy`, `/gallery`, `/gallery/all`, `/gallery/new`, `/gallery/{nhóm}/{danh mục}`, `/gallery/artworks/{id}` | F-M02-07, 08 |
| SCR-07 | Thông báo (chuông + trang đầy đủ; mọi vai trò đã đăng nhập) | `/notifications` | F-M12-02 |
| SCR-08 | Quên / đặt lại mật khẩu | `/forgot-password`, `/reset-password` | F-M16-01 |
| SCR-09 | Triển lãm (công khai) | `/exhibitions`, `/exhibitions/{id}` | F-M02-09 |

### 9.2 ADMIN

| Mã | Màn hình | URL gợi ý | Chức năng liên quan |
|---|---|---|---|
| SCR-10 | Dashboard Admin | `/admin` | F-M10-07 |
| SCR-11 | Danh sách & tìm kiếm nhân viên | `/admin/staff` | F-M03-04, 07 |
| SCR-12 | Form thêm/sửa nhân viên | `/admin/staff/new`, `/admin/staff/{id}/edit` | F-M03-01, 02, 06 |
| SCR-13 | Chi tiết nhân viên / giáo viên + tab lịch sử (đăng nhập, hoạt động, thay đổi) | `/admin/staff/{id}?tab=` | F-M03-05, 03, F-M04-09 |
| SCR-14 | Danh sách & tìm kiếm học viên | `/admin/students` | F-M04-04, 07 |
| SCR-15 | Form thêm/sửa học viên | `/admin/students/new`, `.../{id}/edit` | F-M04-01, 02 |
| SCR-16 | Chi tiết học viên + tab lịch sử | `/admin/students/{id}?tab=` | F-M04-05, 03, F-M04-09 |
| SCR-17 | Nhật ký hoạt động (lọc người, loại việc, cuộc thi, triển lãm, ngày) | `/admin/audit-log` | F-M17-01 |
| SCR-18 | Thư viện tiêu chí chấm & ngưỡng xếp loại | `/admin/grading`, `/admin/grading/criteria/new`, `.../{id}/edit` | F-M21-02, 03 |
| SCR-19 | Nhập học viên từ CSV (file mẫu, xem trước, xác nhận) | `/admin/students/import` | F-M04-08 |
| SCR-60 | Kết quả đã công bố: loại bài, mở lại kết quả (có lý do) | `/admin/results`, `/admin/results/{id}` | BR-32 |
| SCR-61 | Hủy giao dịch bán chưa trả học viên | `/admin/sales` | F-M09-14 |
| SCR-62 | Chi tiết bài dự thi (chỉ đọc, kèm bảng điểm, có ghi nhật ký) | `/admin/submissions/{id}` | F-M06-06, F-M07-11 |

### 9.3 STAFF

| Mã | Màn hình | URL gợi ý | Chức năng liên quan |
|---|---|---|---|
| SCR-20 | Dashboard Staff (tổng quan trước đây của Manager: việc chờ, số liệu, lọc kỳ, biểu đồ) | `/staff` | F-M11-01, F-M07-09 |
| SCR-21 | Danh sách học viên (xem) | `/staff/students` | F-M04-06 |
| SCR-22 | Chi tiết học viên + hồ sơ học tập | `/staff/students/{id}` | F-M04-06, F-M07-07 |
| SCR-23 | Danh sách & tìm kiếm cuộc thi | `/staff/competitions` | F-M05-04 |
| SCR-24 | Form thêm/sửa cuộc thi (thông tin, timeline sáu mốc cố định và mốc tự đặt, giải, ban giám khảo, tiêu chí & trọng số) | `/staff/competitions/new`, `.../{id}/edit` | F-M05-01, 02, 06, F-M05-11, F-M21-01 |
| SCR-25 | Chi tiết cuộc thi: thông tin, ban giám khảo & tiêu chí, giải, xếp hạng (xem trước / đã công bố), nút Công bố, lịch sử | `/staff/competitions/{id}`, `.../{id}/history` | F-M05-03, 05, 06, 08, F-M08-06, F-M17-01 |
| SCR-26 | Danh sách bài nộp (lọc trạng thái cuộc thi, chấm, xếp loại) | `/staff/submissions` | F-M07-01, 06, 09 |
| SCR-27 | Chi tiết bài (ảnh, bảng điểm, giải, triển lãm, lịch sử bài) – Staff chỉ xem | `/staff/submissions/{id}` | F-M07-02, F-M07-11, F-M06-06 |
| SCR-28 | Danh sách giải đã trao (sửa ngày/ghi chú, thu hồi) | `/staff/awards` | F-M08-02..04 |
| SCR-29 | Danh sách & form triển lãm | `/staff/exhibitions` | F-M09-01, 02 |
| SCR-30 | Tranh triển lãm (danh sách, duyệt, bán, trả tiền) | `/staff/exhibition-entries` | F-M09-05, 06, 08, 09 |
| SCR-31 | Form cập nhật bán tranh / trả tiền | `/staff/exhibition-entries/{id}` | F-M09-06, 08 |
| SCR-32 | Quản lý khách mua | `/staff/customers` | F-M09-07 |
| SCR-33 | Báo cáo (chọn báo cáo + tham số + kết quả) | `/reports/{code}` | F-M10-01..08 |
| SCR-34 | Team: nhân viên & giáo viên (xem) | `/staff/team` | F-M11-02 |
| SCR-35 | Tìm bài theo xếp loại để gửi triển lãm | `/staff/submissions/by-rating` | F-M07-06 |
| SCR-64 | Mời học viên vào triển lãm | `/staff/exhibitions/{id}/invitations/new` | F-M09-15 |
| SCR-67 | Thêm tranh từ kho vào triển lãm | `/staff/exhibitions/{id}/pool` | F-M09-16 |

### 9.4 STUDENT

| Mã | Màn hình | URL gợi ý | Chức năng liên quan |
|---|---|---|---|
| SCR-40 | Dashboard học viên (cuộc thi đang mở, hạn nộp, kết quả mới) | `/student` | F-M06-10 |
| SCR-41 | Danh sách cuộc thi (sắp tới / đang diễn ra) | `/student/competitions` | F-M05-09 |
| SCR-42 | Chi tiết cuộc thi + giải + thể lệ + nút Nộp bài | `/student/competitions/{id}` | F-M05-09 |
| SCR-43 | Form nộp/sửa bài (1–5 ảnh JPG/PNG/WebP, ảnh đại diện, xóa ảnh) | `/student/submissions/new?competitionId=`, `.../{id}/edit` | F-M06-01..03 |
| SCR-44 | Bài của tôi (danh sách, tìm kiếm, xóa) | `/student/submissions` | F-M06-04, 05 |
| SCR-45 | Chi tiết bài của tôi + bảng điểm (sau công bố) + các ảnh, tải ảnh | `/student/submissions/{id}` | F-M06-06, 07, F-M07-11 |
| SCR-63 | Kết quả của tôi (xếp loại, nhận xét, giải mọi bài đã tham gia) | `/student/results` | F-M06-07 |
| SCR-46 | Bài xuất sắc (BEST) kèm nhận xét của giám khảo (không tên, không điểm – BR-24) | `/student/best` | F-M06-08 |
| SCR-47 | Giải thưởng đã trao theo cuộc thi | `/student/awards` | F-M06-09, F-M08-04 |
| SCR-48 | Triển lãm sắp tới & gửi tranh | `/student/exhibitions` | F-M09-02, 03, 04 |
| SCR-49 | Tranh triển lãm của tôi (trạng thái, bán, nhận tiền) | `/student/exhibition-entries` | F-M09-10, 12 |
| SCR-65 | Trả lời lời mời triển lãm | `/student/invitations/{id}` | F-M09-15 |
| SCR-66 | Kho tranh: cấu hình tranh cho triển lãm | `/student/exhibition-offers` | F-M09-16 |

### 9.5 TEACHER (giám khảo) – thay khu MANAGER cũ (cập nhật 11/2026)

| Mã | Màn hình | URL gợi ý | Chức năng liên quan |
|---|---|---|---|
| SCR-50 | Dashboard giám khảo (cuộc thi đã đóng mình chấm + tiến độ, cuộc thi sắp đóng) | `/teacher` | F-M11-09 |
| SCR-51 | Bài cần chấm (chỉ cuộc thi mình là giám khảo, sau hạn nộp) | `/teacher/submissions` | F-M07-01, 09 |
| SCR-52 | Cuộc thi (xem, kèm ban giám khảo & tiêu chí) | `/teacher/competitions` | F-M11-03 |
| SCR-53 | Chi tiết bài (ảnh, chữ) | `/teacher/submissions/{id}` | F-M07-02 |
| SCR-54 | Chấm bài theo tiêu chí (điểm, nhận xét, loại bài; tiến độ ban; bảng điểm sau công bố) | `/teacher/evaluations/{id}` | F-M07-03..05, 08, 11 |
| SCR-55 | Triển lãm (xem) | `/teacher/exhibitions` | F-M09-02 |

> Các mã SCR-56..59 không dùng (SCR-56 là triển lãm của khu Manager cũ). Khu `/manager` đã bỏ; tổng quan của Manager nằm ở dashboard Staff (SCR-20), xem nhân viên ở SCR-34. Nhiều màn hình xem dùng chung View/partial giữa Staff và Teacher.

---

## 10. Điểm mơ hồ, giả định & câu hỏi DOUBT

### 10.1 Điểm mơ hồ & giả định đề xuất

| Mã | Điểm mơ hồ trong đề bài | Giả định của nhóm |
|---|---|---|
| A-01 | Không nói ai tạo tài khoản học viên/nhân viên | Admin tạo mọi tài khoản; không có tự đăng ký. Tài khoản ADMIN đầu tiên tạo bằng script seed |
| A-02 | Một người có thể vừa là STAFF vừa là TEACHER? (trước đây: STAFF vừa là MANAGER) | Mỗi Account đúng 1 role. Người làm cả hai việc có **hai tài khoản**; mọi thao tác ghi nhật ký (chốt 19/11/2026). **Rủi ro được chấp nhận** (chốt 29/11/2026): hai tài khoản không liên kết với nhau, nên tài khoản STAFF của một giám khảo vẫn xem được bài và bảng điểm của cuộc thi mà tài khoản TEACHER đang chấm; hệ thống không chặn mà chỉ **phát hiện** qua nhật ký (mọi lần Staff xem bài, mọi lần chấm đều được ghi), việc phòng ngừa do nhà trường tự quản lý. ADMIN/STAFF/TEACHER đều có StaffProfile (đề bài: "staffs (manager, administrator, lecturers)") |
| A-03 | Bản tiếng Anh viết "after the due date the college will **not** evaluate…" mâu thuẫn ngữ cảnh | Hiểu là lỗi đánh máy: sau hạn nộp trường **mới** đánh giá (khớp bản dịch). Chấm chỉ khi CLOSED (BR-21) |
| A-04 | "Disqualified (nếu ngày nộp sau ngày kết thúc)" trong khi website phải chặn nộp trễ | Hệ thống chặn nộp trễ (BR-14); DISQUALIFIED vẫn có cho bài vi phạm thể lệ hoặc dữ liệu cũ có ngày nộp sau hạn (ứng dụng không có chức năng nhập bù – BR-14); HV không nộp thì hiện ở RPT-02 |
| A-05 | Mỗi HV được nộp mấy bài/cuộc thi? | **1 bài/HV/cuộc thi** (BR-15); muốn đổi thì sửa/thay ảnh |
| A-06 | Định dạng ảnh, dung lượng | Đề bài nói JPEG; nhóm mở rộng (16/11/2026): JPG/PNG/WebP, ≤ 10 MB/ảnh, 1–5 ảnh của cùng tác phẩm/bài (BR-16..18) |
| A-07 | Ai được chấm bài? Có nhiều giám khảo không? | (cập nhật 16/11/2026) Chỉ TEACHER trong **ban giám khảo** của cuộc thi; mỗi giám khảo chấm riêng theo tiêu chí có trọng số; kết quả = trung bình ban (BR-21..28). STAFF không chấm |
| A-08 | Khi nào học viên thấy kết quả? | Sau khi công bố (GRADED): Staff bấm công bố, hoặc hệ thống tự công bố vào ngày Results announcement |
| A-09 | Ai được nhận giải? | (cập nhật 18/11/2026) Hệ thống trao theo xếp hạng điểm, không cần BEST; đồng điểm đồng giải (có thể vượt `quantity`, mỗi người nhận đủ giá trị); tối đa 1 giải/HV/cuộc thi (BR-30..33) |
| A-10 | Học viện có trích % tiền bán tranh? | Không – 100% tiền bán trả cho HV ("handed over to the student itself") |
| A-11 | Ai gửi tranh đi triển lãm: Student hay Staff? (đề bài nói cả hai) | Cả hai: HV đề xuất (PENDING) + Staff duyệt; Staff thêm tranh từ kho học viên đã đồng ý (BR-55); hoặc Staff mời (BR-51) |
| A-12 | Tranh "đẹp nhất" được triển lãm là xếp loại nào? | Đề bài nói "tranh đẹp nhất"; nhóm chốt 14/12/2026 cho mọi xếp loại (trừ bài bị loại), Staff và học viên tự chọn tranh; xếp loại và điểm hiện kèm để Staff chọn (BR-40) |
| A-13 | "View all postings marked as best" – của riêng HV hay tất cả? | Tất cả bài BEST của mọi HV ở cuộc thi đã GRADED (gallery học hỏi), kèm nhận xét của giám khảo không tên, không điểm (chốt 29/11/2026, Q10) |
| A-14 | Exhibition được quản lý bởi Staff (mục 4) và Manager (mục 6) | STAFF (đã gộp vai trò Manager) CRUD Exhibition và ExhibitionEntry; TEACHER chỉ xem triển lãm |
| A-15 | "Award details" gồm gì (Financial: giải sẽ trao) | CompetitionAward: tên, hạng, giá trị tiền (USD), số lượng, mô tả phần thưởng |
| A-16 | "Remarks of the competition" trong giải đã trao | Trường `remarks` trong AwardIssued (nhận xét của BTC) |
| A-17 | "Academic records" của học viên | = lịch sử Submission + Evaluation + AwardIssued (không có điểm môn học) |
| A-18 | Bán tranh: thanh toán thế nào? | Ngoài hệ thống (tiền mặt/chuyển khoản tại triển lãm); hệ thống chỉ ghi nhận |
| A-19 | Đơn vị tiền tệ | **USD** – sản phẩm được team nước ngoài chấm |
| A-20 | "Upload & download image" – ai tải? | HV tải bài của mình; STAFF tải mọi bài; TEACHER tải bài cuộc thi mình chấm (sau hạn nộp); ADMIN tải mọi bài (có ghi nhật ký); khách chỉ xem ảnh công khai; **giữ như hiện tại** (chốt 29/11/2026): ảnh công khai trả cho khách là ảnh gốc (khách lưu được ảnh gốc), nhà trường chấp nhận |
| A-23 | Đề bài có 4 module Manager, Admin, Staff, Student. Nhóm đổi thành Admin, Staff, Teacher, Student? | Có (chốt 16/11/2026): mọi chức năng "Manager xem" do STAFF đảm nhận (M11); TEACHER tách phần chấm bài chuyên môn ra khỏi vận hành. Truy vết ở mục 12 |
| A-21 | Trang chủ "danh sách học viên đạt giải cuộc thi trước" | Cuộc thi GRADED được **công bố gần nhất** (`published_at`, rồi `endDate`); chưa đủ số ô thì điền thêm người đạt giải của các cuộc thi trước đó |
| A-22 | Công nghệ | **Giảng viên đã xác nhận làm bằng .NET**: ASP.NET Core MVC (.NET 10) + EF Core + SQL Server 2022 (đặc tả cho phép .Net và SQL Server "hoặc mới hơn") |

### 10.2 Câu hỏi gửi eProjects Team (email tiêu đề bắt đầu bằng **"DOUBT:"**)

> **Tiêu đề:** `DOUBT: Institute of Fine Arts – Clarification on business rules (Team <tên nhóm>)`

| # | Câu hỏi (tiếng Anh, gửi email) | Liên quan |
|---|---|---|
| Q1 | Can a student submit more than one painting per competition, or only one (which they can edit before the end date)? | A-05, BR-15 |
| Q2 | Since the website blocks submissions after the end date, in which cases should staff use the "Disqualified" mark? Should students who did not submit be recorded as disqualified? | A-04, BR-14 |
| Q3 | The English statement says "after the due date the college will not evaluate the designs" — we assume it means evaluation starts *after* the due date. Is that correct? | A-03 |
| Q4 | Which ratings make a painting eligible for awards (only "Best"?) and for exhibitions ("Best" and "Better"?) | A-09, A-12 |
| Q5 | Who forwards a painting to an exhibition — the student, the staff, or both (student proposes, staff approves)? | A-11 |
| Q6 | Does the institute keep any commission from the sold price, or is the whole amount paid to the student? | A-10 |
| Q7 | Should students register themselves, or are all accounts created by the Administrator? | A-01 |
| Q8 | Is there a required maximum file size / minimum resolution for the JPEG files? | A-06 |
| Q9 | We will build the project with ASP.NET Core MVC (.NET 10) and SQL Server 2022, which are newer than the versions listed in the specification. Is that acceptable? | A-22 |
| Q10 | Should "postings marked as best" visible to a student include other students' postings, or only their own? | A-13 |

> Nhóm đã tự chốt (01/12/2026), không hỏi thêm: gộp Manager vào STAFF, thêm TEACHER chấm bài (A-23), trao giải tự động theo điểm (BR-30, BR-33). Khác biệt so với đề bài được truy vết ở mục 12.

---

## 11. Glossary Anh – Việt

| Thuật ngữ (EN) | Tiếng Việt | Ghi chú trong hệ thống |
|---|---|---|
| Institute of Fine Arts | Học viện Mỹ thuật | Tên dự án |
| Administrator (ADMIN) | Quản trị viên | Quản lý tài khoản |
| Manager | Quản lý | Vai trò của đề bài; trong hệ thống gộp vào STAFF (11/2026) |
| Staff (STAFF) | Nhân viên vận hành | Tạo cuộc thi, ban giám khảo, tiêu chí, công bố, triển lãm, báo cáo |
| Teacher / Lecturer / Judge (TEACHER) | Giáo viên / Giảng viên / Giám khảo | Chấm bài trong ban giám khảo |
| Jury | Ban giám khảo | Các TEACHER chấm một cuộc thi (`competition_judge`) |
| Criterion / Weight | Tiêu chí chấm / Trọng số (%) | `grading_criterion`, `competition_criterion` |
| Score sheet | Bảng điểm | Điểm từng tiêu chí của từng giám khảo |
| Rating threshold | Ngưỡng xếp loại | Điểm tối thiểu cho BEST/BETTER/GOOD/MODERATE |
| Student (STUDENT) | Học viên | Nộp bài |
| Guest (GUEST) | Khách | Chưa đăng nhập |
| Account | Tài khoản | Thông tin đăng nhập + role |
| StaffProfile / StudentProfile | Hồ sơ nhân viên / học viên | |
| Admission details | Thông tin nhập học | Mã HV, ngày nhập học, khóa, lớp |
| Work details | Thông tin công việc | Ngày vào làm, lớp, môn phụ trách |
| Remarks | Ghi chú / Nhận xét | |
| Competition | Cuộc thi | |
| Start date / End date (Due date) | Ngày bắt đầu / Ngày kết thúc (hạn nộp) | |
| Conditions | Thể lệ / Điều kiện | |
| CompetitionAward | Giải thưởng (định nghĩa cho cuộc thi) | Nhất, Nhì, Ba… |
| AwardIssued | Giải đã trao | |
| Submission / Posting / Design / Painting | Bài dự thi / Bài đăng / Bài thiết kế / Tranh | Cùng chỉ Submission |
| Poem / Quotation / Story / Description | Thơ / Trích dẫn / Câu chuyện / Mô tả | Phần chữ kèm tranh |
| Evaluation / Marks | Đánh giá / Xếp loại | |
| BEST / BETTER / GOOD / MODERATE / NORMAL | Xuất sắc nhất / Rất tốt / Tốt / Trung bình / Bình thường | Rating |
| DISQUALIFIED | Bị loại | |
| Positive points / Negative points | Điểm mạnh / Điểm yếu | |
| Areas of improvement | Điểm cần cải thiện | |
| Exhibition | Triển lãm | Trong nước |
| ExhibitionEntry | Tranh gửi triển lãm | |
| Exhibition invitation | Lời mời triển lãm | Staff mời tranh (mọi xếp loại, trừ bài bị loại); học viên đồng ý (kèm giá) hoặc từ chối (BR-51) |
| PENDING / ACCEPTED / DECLINED / WITHDRAWN / EXPIRED | Chờ trả lời / Đã đồng ý / Đã từ chối / Đã thu hồi / Quá hạn | Trạng thái lời mời triển lãm |
| Asking price (quoted price) | Giá đề xuất (giá học viên đặt) | |
| Sold price | Giá bán thực tế | |
| Paid to student | Đã trả tiền cho học viên | |
| Customer | Khách mua tranh | |
| UPCOMING / ONGOING / CLOSED / GRADED | Sắp diễn ra / Đang diễn ra / Đã đóng / Đã công bố kết quả | Trạng thái cuộc thi |
| PENDING / ACCEPTED / REJECTED / SOLD / UNSOLD / WITHDRAWN | Chờ duyệt / Đã chấp nhận / Bị từ chối / Đã bán / Không bán được / Đã rút ra (không do Staff đánh giá) | Trạng thái ExhibitionEntry |
| UPCOMING / ONGOING / FINISHED / CANCELLED | Sắp diễn ra / Đang diễn ra / Đã kết thúc / Đã hủy | Trạng thái Exhibition |
| Upload / Download | Tải lên / Tải xuống | Bằng File I/O |
| File I/O (System.IO) | Đọc/ghi file | Bắt buộc theo đề |
| JPEG / PNG / WebP | Định dạng ảnh được chấp nhận | 10 MB/ảnh, 1–5 ảnh/bài |
| CRUD / Search & retrieve | Thêm, xem, sửa, xóa / Tìm kiếm & truy xuất | |
| Business Rule (BR) | Quy tắc nghiệp vụ | |
| Use case (UC) | Ca sử dụng | |
| User story (US) / Acceptance criteria (AC) | Câu chuyện người dùng / Tiêu chí chấp nhận | |
| MoSCoW (Must/Should/Could/Won't) | Phải có / Nên có / Có thể có / Không làm | |
| Stakeholder | Bên liên quan | |
| Status mail (STATUS:) / DOUBT: / PROJECT SUBMISSION: | Email báo tiến độ / Email thắc mắc / Email nộp dự án | Quy định eProject |

---

## 12. Phụ lục: Ma trận truy vết yêu cầu (Traceability)

Đối chiếu **từng dòng** đề bài với chức năng đã liệt kê.

| # | Yêu cầu đề bài | Chức năng / Quy tắc |
|---|---|---|
| 1 | 4 module Manager, Administrator, Staff, Student | M03/M04 (ADMIN), M05–M09 + M11 (STAFF – gồm phần Manager), M07 (TEACHER – chấm bài), M06/M09 (STUDENT); F-M01-03; A-23 |
| 2 | Trang chủ: cuộc thi sắp tới, đang diễn ra, HV đạt giải cuộc thi trước, tổng bài nộp cuộc thi đang diễn ra | F-M02-01..04 |
| 3 | Admin CRUD + tìm kiếm nhân viên (login, cá nhân, công việc, ghi chú) | F-M03-01..05 |
| 4 | Admin CRUD + tìm kiếm học viên (login, cá nhân, nhập học) | F-M04-01..05 |
| 5 | Staff xem thông tin học viên | F-M04-06 |
| 6 | Staff CRUD cuộc thi (ngày, thể lệ, giải sẽ trao) | F-M05-01..06 |
| 7 | Staff quản lý hồ sơ học tập: xem bài, xếp loại BEST…DISQUALIFIED, nhận xét điểm mạnh/yếu/cải thiện | F-M07-01..11, BR-21..28 (giám khảo TEACHER chấm theo tiêu chí, xếp loại suy ra từ điểm, nhận xét giữ nguyên) |
| 8 | Staff CRUD giải đã trao (HV nào, cuộc thi nào, nhận xét) | F-M08-01..06 (hệ thống trao khi công bố; Staff sửa ghi chú, thu hồi) |
| 9 | Staff CRUD triển lãm sắp tới trong nước | F-M09-01, 02 |
| 10 | Staff tìm bài theo xếp loại để gửi tranh đẹp nhất đi triển lãm với giá HV đặt | F-M07-06, F-M09-05, BR-40, BR-41 |
| 11 | Staff CRUD tranh gửi triển lãm: giá, đã bán?, giá bán, đã trả HV?, khách mua | F-M09-06..09, BR-43..45 |
| 12 | Student xem cuộc thi sắp tới + giải, chi tiết, thể lệ | F-M05-09 |
| 13 | Student upload tranh + trích dẫn, câu chuyện | F-M06-01 |
| 14 | Student sửa tranh/phần chữ/mô tả khi chưa quá hạn | F-M06-02, 03, BR-13 |
| 15 | Student xem giải đã trao theo cuộc thi | F-M06-09 |
| 16 | Student xem bài BEST kèm nhận xét (đề bài: nhận xét của staff; nay là của ban giám khảo, không tên, không điểm) | F-M06-08, BR-24 |
| 17 | Student xem bài gửi triển lãm + trạng thái (giá, bán, trả tiền, khách trả bao nhiêu) | F-M09-10 |
| 18 | Student xem xếp loại & nhận xét mọi bài đã tham gia | F-M06-07 |
| 19 | Manager xem HV, NV | F-M11-02 (STAFF) |
| 20 | Manager xem cuộc thi đã tổ chức | F-M11-03 (STAFF) |
| 21 | Manager xem giải đã trao | F-M11-04 (STAFF) |
| 22 | Manager xem mọi bài theo cuộc thi | F-M11-05 (STAFF) |
| 23 | Manager xem xếp loại/nhận xét 1 bức tranh | F-M11-06 (STAFF, kèm bảng điểm) |
| 24 | Manager xem tranh staff đưa đi triển lãm | F-M11-07 (STAFF) |
| 25 | Manager quản lý triển lãm sắp tới | F-M11-08 (= F-M09-01, STAFF) |
| 26 | Financial: giải sẽ trao, giá trước triển lãm, giá bán | CompetitionAward.prizeValue, ExhibitionEntry.askingPrice/soldPrice; RPT-03, RPT-04 |
| 27 | CSDL lưu: HV, NV (manager, admin, lecturer), cuộc thi, giải, bài đăng (ngày, mô tả, trích dẫn, xếp loại, nhận xét), triển lãm, giải đã trao, bài gửi triển lãm + trạng thái | Entity: Account, StaffProfile, StudentProfile, Competition, CompetitionAward, Submission, SubmissionImage, Evaluation, JudgeEvaluation, JudgeScore, CompetitionJudge, GradingCriterion, CompetitionCriterion, RatingThreshold, AwardIssued, Exhibition, ExhibitionEntry, ExhibitionInvitation, Customer, AuditLog (+ CompetitionMilestone, Notification, DeviceToken, PasswordResetToken) |
| 28 | Giao diện: HV upload/sửa/xóa/tìm/truy xuất tranh theo điều kiện | F-M06-01..06 |
| 29 | Giao diện: Staff xem bài, xếp loại, nhận xét | F-M07-01..04 (TEACHER chấm; STAFF xem) |
| 30 | Báo cáo: bài nộp trong khoảng thời gian cho 1 cuộc thi theo xếp loại… | RPT-01 (F-M10-01) + RPT-02..07 |
| 31 | Upload/sửa/download ảnh dùng File I/O | F-M06-01, 03, 06; BR-18; NFR-04 |
| 32 | Website công bố cuộc thi, upload & download ảnh, HV sửa/xóa ảnh (Proposed Solution) | F-M02, F-M05, F-M06 |
| 33 | Quá hạn → không nhận bài, HV bị loại | BR-13, BR-14, BR-12 |
| 34 | Tiền bán tranh trả cho học viên | BR-45, F-M09-08 |
| 35 | Đặc tả: sao lưu mỗi ngày, chú thích mã, tài liệu đầy đủ | NFR-13, NFR-14 |
