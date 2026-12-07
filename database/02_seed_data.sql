-- Sample data of IFA_DB, exported by database/export.ps1. Run after 01_schema.sql on an empty database, e.g.
--   sqlcmd -S localhost -U sa -d IFA_DB -x -f 65001 -i 02_seed_data.sql   (-x: no variables, -f 65001: UTF-8)
SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET XACT_ABORT ON;
SET DATEFORMAT ymd;
GO
ALTER TABLE [account] NOCHECK CONSTRAINT ALL;
ALTER TABLE [award_issued] NOCHECK CONSTRAINT ALL;
ALTER TABLE [competition] NOCHECK CONSTRAINT ALL;
ALTER TABLE [competition_award] NOCHECK CONSTRAINT ALL;
ALTER TABLE [competition_criterion] NOCHECK CONSTRAINT ALL;
ALTER TABLE [competition_judge] NOCHECK CONSTRAINT ALL;
ALTER TABLE [competition_milestone] NOCHECK CONSTRAINT ALL;
ALTER TABLE [customer] NOCHECK CONSTRAINT ALL;
ALTER TABLE [evaluation] NOCHECK CONSTRAINT ALL;
ALTER TABLE [exhibition] NOCHECK CONSTRAINT ALL;
ALTER TABLE [exhibition_entry] NOCHECK CONSTRAINT ALL;
ALTER TABLE [exhibition_invitation] NOCHECK CONSTRAINT ALL;
ALTER TABLE [grading_criterion] NOCHECK CONSTRAINT ALL;
ALTER TABLE [judge_evaluation] NOCHECK CONSTRAINT ALL;
ALTER TABLE [judge_score] NOCHECK CONSTRAINT ALL;
ALTER TABLE [rating_threshold] NOCHECK CONSTRAINT ALL;
ALTER TABLE [staff_profile] NOCHECK CONSTRAINT ALL;
ALTER TABLE [student_profile] NOCHECK CONSTRAINT ALL;
ALTER TABLE [submission] NOCHECK CONSTRAINT ALL;
ALTER TABLE [submission_image] NOCHECK CONSTRAINT ALL;
GO
-- account : 16 row(s)
SET IDENTITY_INSERT [account] ON;
INSERT INTO [account] ([id], [username], [password_hash], [full_name], [email], [phone], [date_of_birth], [gender], [address], [role], [active], [last_login_at], [created_at], [updated_at], [security_stamp]) VALUES
(1, N'admin01', N'$2a$11$9gD0hmMkO5aP2mTAtN314eC7jglSfsHayotSD/b5b.tgDp0JU7mSG', N'Nguyen Van An', N'admin01@ifa.local', N'0903000001', NULL, N'M', N'Ho Chi Minh City', N'ADMIN', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'5f0a339958e04f028bcf0f89cba7a0fe'),
(2, N'staff01', N'$2a$11$sTpk7Nun4loUxk3i3Et3fOvP0djkiznCAJ.xW3vpYjV/kNEBmZoKC', N'Tran Bich Ngoc', N'staff01@ifa.local', N'0903000002', NULL, N'F', N'Ho Chi Minh City', N'STAFF', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'937509020f5d4c77b47d7bad987b2b25'),
(3, N'staff02', N'$2a$11$sTpk7Nun4loUxk3i3Et3fOvP0djkiznCAJ.xW3vpYjV/kNEBmZoKC', N'Dang Quynh Mai', N'staff02@ifa.local', N'0903000006', NULL, N'F', N'Ho Chi Minh City', N'STAFF', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'7ecb456822c1439cb22dc567fc7ca931'),
(4, N'teacher01', N'$2a$11$RzAvFu6D00bDTVpsZbO1A.V.O7gtyBg7DxQSCYc/fLO2DKIy5u5k6', N'Le Minh Hoang', N'teacher01@ifa.local', N'0903000003', NULL, N'M', N'Ho Chi Minh City', N'TEACHER', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'c581285b071f4de5891a251d5ab946e7'),
(5, N'teacher02', N'$2a$11$RzAvFu6D00bDTVpsZbO1A.V.O7gtyBg7DxQSCYc/fLO2DKIy5u5k6', N'Pham Thu Ha', N'teacher02@ifa.local', N'0903000004', NULL, N'F', N'Ho Chi Minh City', N'TEACHER', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'd20a582757e54f8f93836029d294cb8a'),
(6, N'teacher03', N'$2a$11$RzAvFu6D00bDTVpsZbO1A.V.O7gtyBg7DxQSCYc/fLO2DKIy5u5k6', N'Vo Quoc Bao', N'teacher03@ifa.local', N'0903000005', NULL, N'M', N'Ho Chi Minh City', N'TEACHER', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'a5651c9ae72d4d9ba21860a48bcb31f8'),
(7, N'student01', N'$2a$11$Q0e9BwDHklRLONaw9EyO.eXlih18kYf7cGJQ7Nd8KqtSOdSTZFXii', N'Nguyen Minh Khoa', N'student01@ifa.local', N'0912000001', '2007-10-31T00:00:00.0000000', N'M', N'Ho Chi Minh City', N'STUDENT', 1, '2026-12-07T19:22:00.0000000', '2026-12-07T19:21:15.0000000', '2026-12-07T19:22:00.0000000', N'6432f0a13fe44d598f21c956db5ad456'),
(8, N'student02', N'$2a$11$Q0e9BwDHklRLONaw9EyO.eXlih18kYf7cGJQ7Nd8KqtSOdSTZFXii', N'Tran Ngoc Anh', N'student02@ifa.local', N'0912000002', '2006-09-24T00:00:00.0000000', N'F', N'Ho Chi Minh City', N'STUDENT', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'8ac7b819311a4e76b4f7aece8a1c2f37'),
(9, N'student03', N'$2a$11$Q0e9BwDHklRLONaw9EyO.eXlih18kYf7cGJQ7Nd8KqtSOdSTZFXii', N'Le Hoang Phuc', N'student03@ifa.local', N'0912000003', '2005-08-18T00:00:00.0000000', N'M', N'Ho Chi Minh City', N'STUDENT', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'9822c96130454c68a5f3a92013a1d10b'),
(10, N'student04', N'$2a$11$Q0e9BwDHklRLONaw9EyO.eXlih18kYf7cGJQ7Nd8KqtSOdSTZFXii', N'Pham Gia Han', N'student04@ifa.local', N'0912000004', '2004-07-12T00:00:00.0000000', N'F', N'Ho Chi Minh City', N'STUDENT', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'22e644af6410408b8ab2874123da9bc5'),
(11, N'student05', N'$2a$11$Q0e9BwDHklRLONaw9EyO.eXlih18kYf7cGJQ7Nd8KqtSOdSTZFXii', N'Hoang Duc Tai', N'student05@ifa.local', N'0912000005', '2003-06-05T00:00:00.0000000', N'M', N'Ho Chi Minh City', N'STUDENT', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'a725858aa0d54b388bffa4f9ff0354e5'),
(12, N'student06', N'$2a$11$Q0e9BwDHklRLONaw9EyO.eXlih18kYf7cGJQ7Nd8KqtSOdSTZFXii', N'Dang Thao Vy', N'student06@ifa.local', N'0912000006', '2007-04-29T00:00:00.0000000', N'F', N'Ho Chi Minh City', N'STUDENT', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'bb048ae96db04baaa1d133d076911d88'),
(13, N'student07', N'$2a$11$Q0e9BwDHklRLONaw9EyO.eXlih18kYf7cGJQ7Nd8KqtSOdSTZFXii', N'Bui Thanh Tung', N'student07@ifa.local', N'0912000007', '2006-03-23T00:00:00.0000000', N'M', N'Ho Chi Minh City', N'STUDENT', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'9190b7fd0653472c9372c6fa5d566522'),
(14, N'student08', N'$2a$11$Q0e9BwDHklRLONaw9EyO.eXlih18kYf7cGJQ7Nd8KqtSOdSTZFXii', N'Do Khanh Linh', N'student08@ifa.local', N'0912000008', '2005-02-14T00:00:00.0000000', N'F', N'Ho Chi Minh City', N'STUDENT', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'11a120c97d524aa988eb55a578902b84'),
(15, N'student09', N'$2a$11$Q0e9BwDHklRLONaw9EyO.eXlih18kYf7cGJQ7Nd8KqtSOdSTZFXii', N'Ngo Bao Chau', N'student09@ifa.local', N'0912000009', '2004-01-09T00:00:00.0000000', N'M', N'Ho Chi Minh City', N'STUDENT', 1, NULL, '2026-12-07T19:21:15.0000000', NULL, N'34c6bed1ea0d4c7387cf14eb281237c4'),
(16, N'student10', N'$2a$11$Q0e9BwDHklRLONaw9EyO.eXlih18kYf7cGJQ7Nd8KqtSOdSTZFXii', N'Huynh Quang Vinh', N'student10@ifa.local', N'0912000010', '2002-12-02T00:00:00.0000000', N'F', N'Ho Chi Minh City', N'STUDENT', 0, NULL, '2026-12-07T19:21:15.0000000', NULL, N'ad82c1ed8fbd4f8489fc28bc639dbdef');
GO
SET IDENTITY_INSERT [account] OFF;
GO
-- award_issued : 8 row(s)
SET IDENTITY_INSERT [award_issued] ON;
INSERT INTO [award_issued] ([id], [competition_award_id], [submission_id], [issued_by], [issued_date], [remarks], [created_at], [updated_at]) VALUES
(5, 1, 1, 2, '2026-11-12T00:00:00.0000000', N'Place 1 in the jury ranking.', '2026-12-07T19:21:18.0000000', NULL),
(6, 2, 2, 2, '2026-11-12T00:00:00.0000000', N'Place 2 in the jury ranking.', '2026-12-07T19:21:18.0000000', NULL),
(7, 3, 3, 2, '2026-11-12T00:00:00.0000000', N'Place 3 in the jury ranking.', '2026-12-07T19:21:18.0000000', NULL),
(8, 4, 10, 3, '2026-11-26T00:00:00.0000000', N'Place 1 in the jury ranking.', '2026-12-07T19:21:19.0000000', NULL),
(9, 5, 9, 3, '2026-11-26T00:00:00.0000000', N'Place 2 in the jury ranking.', '2026-12-07T19:21:19.0000000', NULL),
(10, 6, 11, 3, '2026-11-26T00:00:00.0000000', N'Place 3 in the jury ranking.', '2026-12-07T19:21:19.0000000', NULL),
(11, 7, 12, 3, '2026-11-26T00:00:00.0000000', N'Place 4 in the jury ranking.', '2026-12-07T19:21:19.0000000', NULL),
(12, 7, 13, 3, '2026-11-26T00:00:00.0000000', N'Place 5 in the jury ranking.', '2026-12-07T19:21:19.0000000', NULL);
GO
SET IDENTITY_INSERT [award_issued] OFF;
GO
-- competition : 7 row(s)
SET IDENTITY_INSERT [competition] ON;
INSERT INTO [competition] ([id], [code], [title], [description], [rules], [start_date], [end_date], [status], [published_at], [published_by], [cover_image_path], [result_remarks], [created_by], [created_at], [updated_at]) VALUES
(1, N'CT2026-01', N'Hometown Landscapes', N'Paint the landscape of the place where you grew up: rivers, rice fields, hills or streets.', N'One artwork per student: 1 to 5 pictures (JPG, PNG or WebP, up to 10 MB each). A short poem, quotation or story must accompany the painting.', '2026-10-08T00:00:00.0000000', '2026-11-07T00:00:00.0000000', N'GRADED', '2026-11-12T09:00:00.0000000', 2, N'competitions/1/cover-e0f7477d-6241-41e5-9a1d-a3b0d0e05450.jpg', N'Thank you to all 8 participants. The level this year was very high.', 2, '2026-12-07T19:21:16.0000000', '2026-12-07T19:21:17.0000000'),
(2, N'CT2026-02', N'Wildlife', N'Animals in their natural habitat. Any medium: oil, watercolor, digital.', N'Original work only. No photos traced or copied. One painting per student.', '2026-10-23T00:00:00.0000000', '2026-11-22T00:00:00.0000000', N'GRADED', '2026-11-26T09:00:00.0000000', 3, N'competitions/2/cover-36d3ef34-6dbd-43b2-bded-d8c9262a03fd.jpg', N'Congratulations to the winners and to everyone who took part.', 3, '2026-12-07T19:21:16.0000000', '2026-12-07T19:21:17.0000000'),
(3, N'CT2026-03', N'City at Night', N'Lights, streets and buildings after sunset.', N'One painting per student. Evaluation starts after the deadline.', '2026-11-12T00:00:00.0000000', '2026-12-06T00:00:00.0000000', N'CLOSED', NULL, NULL, N'competitions/3/cover-1f6920e0-5bb8-4b06-9910-577226383d8f.jpg', NULL, 3, '2026-12-07T19:21:16.0000000', '2026-12-07T19:21:16.0000000'),
(4, N'CT2026-04', N'Colors of Autumn', N'<p>The warm colors of autumn: falling leaves, harvest and golden light.</p><p>Our sponsor:</p><p><img src="/files/content/73c71a05-7b79-4e02-aade-81028135972d.png" alt="Logo of the sponsor Lotus Art Supplies" width="280"></p>', N'One painting per student. You may edit or replace your entry until the deadline.', '2026-11-27T00:00:00.0000000', '2026-12-17T00:00:00.0000000', N'ONGOING', NULL, NULL, N'competitions/4/cover-937f8de4-53a1-45ff-81f0-b30c2903e2eb.jpg', NULL, 3, '2026-12-07T19:21:16.0000000', '2026-12-07T19:21:16.0000000'),
(5, N'CT2026-05', N'Deadline Today', N'A quick sketch challenge – today is the last day to submit.', N'Entries are accepted until 23:59:59 today.', '2026-11-30T00:00:00.0000000', '2026-12-07T00:00:00.0000000', N'ONGOING', NULL, NULL, N'competitions/5/cover-e6604612-ad9b-4ef4-923e-bca4bec0fc61.jpg', NULL, 2, '2026-12-07T19:21:16.0000000', '2026-12-07T19:21:16.0000000'),
(6, N'CT2026-06', N'Lunar New Year 2027', N'Celebrate Tet: lanterns, peach blossoms, family reunions and fireworks.', N'One painting per student. Traditional or modern styles are welcome.', '2026-12-12T00:00:00.0000000', '2027-01-06T00:00:00.0000000', N'UPCOMING', NULL, NULL, N'competitions/6/cover-61b7c341-a5db-47d5-984a-277358e49b20.jpg', NULL, 2, '2026-12-07T19:21:16.0000000', '2026-12-07T19:21:16.0000000'),
(7, N'CT2026-07', N'Family Portrait', N'A portrait of your family or of someone you love.', N'One painting per student. Do not use photos of real faces as the final work.', '2026-12-22T00:00:00.0000000', '2027-01-21T00:00:00.0000000', N'UPCOMING', NULL, NULL, NULL, NULL, 3, '2026-12-07T19:21:16.0000000', NULL);
GO
SET IDENTITY_INSERT [competition] OFF;
GO
-- competition_award : 17 row(s)
SET IDENTITY_INSERT [competition_award] ON;
INSERT INTO [competition_award] ([id], [competition_id], [award_name], [rank_no], [prize_value], [prize_description], [quantity], [created_at], [updated_at]) VALUES
(1, 1, N'First Prize', 1, 300.00, N'Certificate and art supplies voucher', 1, '2026-12-07T19:21:16.0000000', NULL),
(2, 1, N'Second Prize', 2, 200.00, N'Certificate and sketchbook set', 1, '2026-12-07T19:21:16.0000000', NULL),
(3, 1, N'Third Prize', 3, 100.00, N'Certificate', 1, '2026-12-07T19:21:16.0000000', NULL),
(4, 2, N'First Prize', 1, 300.00, N'Certificate and art supplies voucher', 1, '2026-12-07T19:21:16.0000000', NULL),
(5, 2, N'Second Prize', 2, 200.00, N'Certificate', 1, '2026-12-07T19:21:16.0000000', NULL),
(6, 2, N'Third Prize', 3, 100.00, N'Certificate', 1, '2026-12-07T19:21:16.0000000', NULL),
(7, 2, N'Honorable Mention', 4, 50.00, N'Certificate', 2, '2026-12-07T19:21:16.0000000', NULL),
(8, 3, N'First Prize', 1, 250.00, N'Certificate and voucher', 1, '2026-12-07T19:21:16.0000000', NULL),
(9, 3, N'Second Prize', 2, 150.00, N'Certificate', 1, '2026-12-07T19:21:16.0000000', NULL),
(10, 4, N'First Prize', 1, 300.00, N'Certificate and art supplies voucher', 1, '2026-12-07T19:21:16.0000000', NULL),
(11, 4, N'Second Prize', 2, 200.00, N'Certificate', 1, '2026-12-07T19:21:16.0000000', NULL),
(12, 4, N'Third Prize', 3, 100.00, N'Certificate', 1, '2026-12-07T19:21:16.0000000', NULL),
(13, 5, N'First Prize', 1, 150.00, N'Certificate', 1, '2026-12-07T19:21:16.0000000', NULL),
(14, 6, N'First Prize', 1, 300.00, N'Certificate and lucky money envelope', 1, '2026-12-07T19:21:16.0000000', NULL),
(15, 6, N'Second Prize', 2, 200.00, N'Certificate', 1, '2026-12-07T19:21:16.0000000', NULL),
(16, 6, N'Third Prize', 3, 100.00, N'Certificate', 1, '2026-12-07T19:21:16.0000000', NULL),
(17, 7, N'First Prize', 1, 200.00, N'Certificate', 1, '2026-12-07T19:21:16.0000000', NULL);
GO
SET IDENTITY_INSERT [competition_award] OFF;
GO
-- competition_criterion : 26 row(s)
SET IDENTITY_INSERT [competition_criterion] ON;
INSERT INTO [competition_criterion] ([id], [competition_id], [criterion_id], [weight_percent], [sort_order], [created_at], [updated_at]) VALUES
(1, 1, 1, 30.00, 0, '2026-12-07T19:21:18.0000000', NULL),
(2, 1, 2, 25.00, 1, '2026-12-07T19:21:18.0000000', NULL),
(3, 1, 3, 25.00, 2, '2026-12-07T19:21:18.0000000', NULL),
(4, 1, 4, 20.00, 3, '2026-12-07T19:21:18.0000000', NULL),
(5, 2, 8, 30.00, 0, '2026-12-07T19:21:18.0000000', NULL),
(6, 2, 5, 25.00, 1, '2026-12-07T19:21:18.0000000', NULL),
(7, 2, 4, 25.00, 2, '2026-12-07T19:21:18.0000000', NULL),
(8, 2, 11, 20.00, 3, '2026-12-07T19:21:18.0000000', NULL),
(9, 3, 2, 40.00, 0, '2026-12-07T19:21:19.0000000', NULL),
(10, 3, 1, 35.00, 1, '2026-12-07T19:21:19.0000000', NULL),
(11, 3, 10, 25.00, 2, '2026-12-07T19:21:19.0000000', NULL),
(12, 4, 3, 25.00, 0, '2026-12-07T19:21:19.0000000', NULL),
(13, 4, 6, 25.00, 1, '2026-12-07T19:21:19.0000000', NULL),
(14, 4, 9, 30.00, 2, '2026-12-07T19:21:19.0000000', NULL),
(15, 4, 10, 20.00, 3, '2026-12-07T19:21:19.0000000', NULL),
(16, 5, 1, 30.00, 0, '2026-12-07T19:21:19.0000000', NULL),
(17, 5, 2, 25.00, 1, '2026-12-07T19:21:19.0000000', NULL),
(18, 5, 3, 25.00, 2, '2026-12-07T19:21:19.0000000', NULL),
(19, 5, 4, 20.00, 3, '2026-12-07T19:21:19.0000000', NULL),
(20, 6, 8, 30.00, 0, '2026-12-07T19:21:19.0000000', NULL),
(21, 6, 5, 25.00, 1, '2026-12-07T19:21:19.0000000', NULL),
(22, 6, 4, 25.00, 2, '2026-12-07T19:21:19.0000000', NULL),
(23, 6, 11, 20.00, 3, '2026-12-07T19:21:19.0000000', NULL),
(24, 7, 2, 40.00, 0, '2026-12-07T19:21:19.0000000', NULL),
(25, 7, 1, 35.00, 1, '2026-12-07T19:21:19.0000000', NULL),
(26, 7, 10, 25.00, 2, '2026-12-07T19:21:19.0000000', NULL);
GO
SET IDENTITY_INSERT [competition_criterion] OFF;
GO
-- competition_judge : 19 row(s)
SET IDENTITY_INSERT [competition_judge] ON;
INSERT INTO [competition_judge] ([id], [competition_id], [judge_id], [is_chair], [created_at], [updated_at]) VALUES
(1, 1, 4, 1, '2026-12-07T19:21:18.0000000', NULL),
(2, 1, 5, 0, '2026-12-07T19:21:18.0000000', NULL),
(3, 1, 6, 0, '2026-12-07T19:21:18.0000000', NULL),
(4, 2, 5, 1, '2026-12-07T19:21:18.0000000', NULL),
(5, 2, 6, 0, '2026-12-07T19:21:18.0000000', NULL),
(6, 2, 4, 0, '2026-12-07T19:21:18.0000000', NULL),
(7, 3, 6, 1, '2026-12-07T19:21:19.0000000', NULL),
(8, 3, 4, 0, '2026-12-07T19:21:19.0000000', NULL),
(9, 4, 4, 1, '2026-12-07T19:21:19.0000000', NULL),
(10, 4, 5, 0, '2026-12-07T19:21:19.0000000', NULL),
(11, 4, 6, 0, '2026-12-07T19:21:19.0000000', NULL),
(12, 5, 5, 1, '2026-12-07T19:21:19.0000000', NULL),
(13, 5, 6, 0, '2026-12-07T19:21:19.0000000', NULL),
(14, 5, 4, 0, '2026-12-07T19:21:19.0000000', NULL),
(15, 6, 6, 1, '2026-12-07T19:21:19.0000000', NULL),
(16, 6, 4, 0, '2026-12-07T19:21:19.0000000', NULL),
(17, 7, 4, 1, '2026-12-07T19:21:19.0000000', NULL),
(18, 7, 5, 0, '2026-12-07T19:21:19.0000000', NULL),
(19, 7, 6, 0, '2026-12-07T19:21:19.0000000', NULL);
GO
SET IDENTITY_INSERT [competition_judge] OFF;
GO
-- competition_milestone : 35 row(s)
SET IDENTITY_INSERT [competition_milestone] ON;
INSERT INTO [competition_milestone] ([id], [competition_id], [date], [title], [content], [sort_order], [created_at], [updated_at], [type]) VALUES
(1, 1, '2026-09-24T00:00:00.0000000', N'Competition announced', NULL, 0, '2026-12-07T19:21:18.0000000', NULL, N'ANNOUNCED'),
(2, 1, '2026-11-08T00:00:00.0000000', N'Grading starts', NULL, 0, '2026-12-07T19:21:18.0000000', NULL, N'GRADING_START'),
(3, 1, '2026-11-11T00:00:00.0000000', N'Grading ends', NULL, 0, '2026-12-07T19:21:18.0000000', NULL, N'GRADING_END'),
(4, 1, '2026-11-12T00:00:00.0000000', N'Results announcement', NULL, 0, '2026-12-07T19:21:18.0000000', NULL, N'RESULTS'),
(5, 1, '2026-11-19T00:00:00.0000000', N'Award ceremony', N'Main hall of the institute, 17:00. Winners and their families are invited.', 0, '2026-12-07T19:21:18.0000000', NULL, N'OTHER'),
(6, 2, '2026-10-09T00:00:00.0000000', N'Competition announced', NULL, 0, '2026-12-07T19:21:18.0000000', NULL, N'ANNOUNCED'),
(7, 2, '2026-11-23T00:00:00.0000000', N'Grading starts', NULL, 0, '2026-12-07T19:21:18.0000000', NULL, N'GRADING_START'),
(8, 2, '2026-11-25T00:00:00.0000000', N'Grading ends', NULL, 0, '2026-12-07T19:21:18.0000000', NULL, N'GRADING_END'),
(9, 2, '2026-11-26T00:00:00.0000000', N'Results announcement', NULL, 0, '2026-12-07T19:21:18.0000000', NULL, N'RESULTS'),
(10, 2, '2026-12-03T00:00:00.0000000', N'Award ceremony', N'Main hall of the institute, 17:00. Winners and their families are invited.', 0, '2026-12-07T19:21:18.0000000', NULL, N'OTHER'),
(11, 3, '2026-10-29T00:00:00.0000000', N'Competition announced', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'ANNOUNCED'),
(12, 3, '2026-12-07T00:00:00.0000000', N'Grading starts', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'GRADING_START'),
(13, 3, '2027-01-05T00:00:00.0000000', N'Grading ends', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'GRADING_END'),
(14, 3, '2027-01-06T00:00:00.0000000', N'Results announcement', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'RESULTS'),
(15, 3, '2027-01-13T00:00:00.0000000', N'Award ceremony', N'Main hall of the institute, 17:00. Winners and their families are invited.', 0, '2026-12-07T19:21:19.0000000', NULL, N'OTHER'),
(16, 4, '2026-11-13T00:00:00.0000000', N'Competition announced', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'ANNOUNCED'),
(17, 4, '2026-12-18T00:00:00.0000000', N'Grading starts', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'GRADING_START'),
(18, 4, '2027-01-16T00:00:00.0000000', N'Grading ends', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'GRADING_END'),
(19, 4, '2027-01-17T00:00:00.0000000', N'Results announcement', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'RESULTS'),
(20, 4, '2027-01-24T00:00:00.0000000', N'Award ceremony', N'Main hall of the institute, 17:00. Winners and their families are invited.', 0, '2026-12-07T19:21:19.0000000', NULL, N'OTHER'),
(21, 5, '2026-11-16T00:00:00.0000000', N'Competition announced', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'ANNOUNCED'),
(22, 5, '2026-12-08T00:00:00.0000000', N'Grading starts', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'GRADING_START'),
(23, 5, '2027-01-06T00:00:00.0000000', N'Grading ends', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'GRADING_END'),
(24, 5, '2027-01-07T00:00:00.0000000', N'Results announcement', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'RESULTS'),
(25, 5, '2027-01-14T00:00:00.0000000', N'Award ceremony', N'Main hall of the institute, 17:00. Winners and their families are invited.', 0, '2026-12-07T19:21:19.0000000', NULL, N'OTHER'),
(26, 6, '2026-11-28T00:00:00.0000000', N'Competition announced', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'ANNOUNCED'),
(27, 6, '2027-01-07T00:00:00.0000000', N'Grading starts', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'GRADING_START'),
(28, 6, '2027-02-05T00:00:00.0000000', N'Grading ends', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'GRADING_END'),
(29, 6, '2027-02-06T00:00:00.0000000', N'Results announcement', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'RESULTS'),
(30, 6, '2027-02-13T00:00:00.0000000', N'Award ceremony', N'Main hall of the institute, 17:00. Winners and their families are invited.', 0, '2026-12-07T19:21:19.0000000', NULL, N'OTHER'),
(31, 7, '2026-12-07T00:00:00.0000000', N'Competition announced', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'ANNOUNCED'),
(32, 7, '2027-01-22T00:00:00.0000000', N'Grading starts', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'GRADING_START'),
(33, 7, '2027-02-20T00:00:00.0000000', N'Grading ends', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'GRADING_END'),
(34, 7, '2027-02-21T00:00:00.0000000', N'Results announcement', NULL, 0, '2026-12-07T19:21:19.0000000', NULL, N'RESULTS'),
(35, 7, '2027-02-28T00:00:00.0000000', N'Award ceremony', N'Main hall of the institute, 17:00. Winners and their families are invited.', 0, '2026-12-07T19:21:19.0000000', NULL, N'OTHER');
GO
SET IDENTITY_INSERT [competition_milestone] OFF;
GO
-- customer : 3 row(s)
SET IDENTITY_INSERT [customer] ON;
INSERT INTO [customer] ([id], [full_name], [email], [phone], [address], [notes], [created_at], [updated_at]) VALUES
(1, N'Hoang Anh Tuan', N'khachhang1@example.com', N'0901000001', N'District 1, Ho Chi Minh City', NULL, '2026-12-07T19:21:17.0000000', NULL),
(2, N'Nguyen Thi Lan', N'khachhang2@example.com', N'0901000002', N'Hoan Kiem District, Hanoi', NULL, '2026-12-07T19:21:17.0000000', NULL),
(3, N'Pham Gia Huy', N'khachhang3@example.com', N'0901000003', N'Hai Chau District, Da Nang', N'Collector of watercolor paintings', '2026-12-07T19:21:17.0000000', NULL);
GO
SET IDENTITY_INSERT [customer] OFF;
GO
-- evaluation : 14 row(s)
SET IDENTITY_INSERT [evaluation] ON;
INSERT INTO [evaluation] ([id], [submission_id], [evaluated_by], [rating], [positive_points], [negative_points], [improvement_areas], [evaluated_at], [created_at], [updated_at], [total_score]) VALUES
(1, 1, 4, N'BEST', N'Excellent composition and confident brushwork.', N'Very little to criticise.', N'Keep experimenting with bolder formats.', '2026-11-09T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:18.0000000', 96.5000),
(2, 2, 4, N'BEST', N'Excellent composition and confident brushwork.', N'Very little to criticise.', N'Keep experimenting with bolder formats.', '2026-11-10T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:18.0000000', 94.5000),
(3, 3, 4, N'BEST', N'Excellent composition and confident brushwork.', N'Very little to criticise.', N'Keep experimenting with bolder formats.', '2026-11-08T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:18.0000000', 92.5000),
(4, 4, 4, N'BETTER', N'Good color harmony and clear subject.', N'The background is a little busy.', N'Simplify the background to focus the eye.', '2026-11-09T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:18.0000000', 87.5000),
(5, 5, 4, N'BETTER', N'Good color harmony and clear subject.', N'The background is a little busy.', N'Simplify the background to focus the eye.', '2026-11-10T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:18.0000000', 82.5000),
(6, 6, 4, N'DISQUALIFIED', N'Nice idea and honest observation.', N'Disqualified after the results were published: The drawing was traced from a published photo.', N'Practise quick proportion sketches.', '2026-11-16T09:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:19.0000000', NULL),
(7, 7, 4, N'MODERATE', N'The theme is understood.', N'Colors are flat and the edges are unclear.', N'Study light and shadow on simple objects.', '2026-11-10T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:18.0000000', 62.5000),
(8, 8, 4, N'DISQUALIFIED', NULL, N'Submitted after the deadline.', NULL, '2026-11-08T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:18.0000000', NULL),
(9, 9, 5, N'BEST', N'Excellent composition and confident brushwork.', N'Very little to criticise.', N'Keep experimenting with bolder formats.', '2026-11-24T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:19.0000000', 92.5000),
(10, 10, 5, N'BEST', N'Excellent composition and confident brushwork.', N'Very little to criticise.', N'Keep experimenting with bolder formats.', '2026-11-25T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:19.0000000', 96.5000),
(11, 11, 5, N'BETTER', N'Good color harmony and clear subject.', N'The background is a little busy.', N'Simplify the background to focus the eye.', '2026-11-23T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:19.0000000', 87.5000),
(12, 12, 5, N'BETTER', N'Good color harmony and clear subject.', N'The background is a little busy.', N'Simplify the background to focus the eye.', '2026-11-24T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:19.0000000', 82.5000),
(13, 13, 5, N'GOOD', N'Nice idea and honest observation.', N'Proportions are uneven in places.', N'Practise quick proportion sketches.', '2026-11-25T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:19.0000000', 77.5000),
(14, 14, 5, N'NORMAL', N'The work is complete.', N'Limited effort on details.', N'Spend more time on planning the composition.', '2026-11-23T10:00:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:19.0000000', 47.5000);
GO
SET IDENTITY_INSERT [evaluation] OFF;
GO
-- exhibition : 3 row(s)
SET IDENTITY_INSERT [exhibition] ON;
INSERT INTO [exhibition] ([id], [name], [description], [venue], [city], [organizer], [start_date], [end_date], [status], [created_by], [created_at], [updated_at], [cancel_reason], [cancelled_at]) VALUES
(1, N'Young Artists Exhibition (Hanoi)', N'Selected works from the Hometown Landscapes competition.', N'IFA North Gallery, 1 Sample Street', N'Hanoi', N'Institute of Fine Arts', '2026-11-17T00:00:00.0000000', '2026-12-02T00:00:00.0000000', N'FINISHED', 2, '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(2, N'Saigon Spring Exhibition', N'<p>Spring showcase of the best Wildlife entries.</p><p>Our sponsor:</p><p><img src="/files/content/73c71a05-7b79-4e02-aade-81028135972d.png" alt="Logo of the sponsor Lotus Art Supplies" width="280"></p>', N'IFA South Gallery, 2 Sample Street', N'Ho Chi Minh City', N'Institute of Fine Arts', '2026-12-27T00:00:00.0000000', '2027-01-03T00:00:00.0000000', N'UPCOMING', 3, '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(3, N'Open Air Art Week (Da Nang)', N'A week of open air painting and a small sale by the river.', N'Bach Dang Riverside Park', N'Da Nang', N'Institute of Fine Arts', '2026-12-19T00:00:00.0000000', '2026-12-23T00:00:00.0000000', N'CANCELLED', 3, '2026-12-07T19:21:17.0000000', NULL, N'The park is closed for repairs.', '2026-12-05T09:00:00.0000000');
GO
SET IDENTITY_INSERT [exhibition] OFF;
GO
-- exhibition_entry : 10 row(s)
SET IDENTITY_INSERT [exhibition_entry] ON;
INSERT INTO [exhibition_entry] ([id], [exhibition_id], [submission_id], [asking_price], [status], [reject_reason], [sold_price], [sold_date], [customer_id], [paid_to_student], [paid_amount], [paid_date], [proposed_by], [reviewed_by], [notes], [created_at], [updated_at]) VALUES
(1, 1, 1, 250.00, N'SOLD', NULL, 250.00, '2026-11-25T00:00:00.0000000', 1, 0, NULL, NULL, 7, 2, NULL, '2026-12-07T19:21:18.0000000', NULL),
(2, 1, 2, 300.00, N'SOLD', NULL, 320.00, '2026-11-27T00:00:00.0000000', 2, 1, 320.00, '2026-12-03T00:00:00.0000000', 8, 2, NULL, '2026-12-07T19:21:18.0000000', NULL),
(3, 1, 4, 150.00, N'SOLD', NULL, 180.00, '2026-11-29T00:00:00.0000000', 3, 1, 180.00, '2026-12-04T00:00:00.0000000', 10, 2, NULL, '2026-12-07T19:21:18.0000000', NULL),
(4, 1, 3, 220.00, N'UNSOLD', NULL, NULL, NULL, NULL, 0, NULL, NULL, 9, 2, NULL, '2026-12-07T19:21:18.0000000', NULL),
(5, 1, 5, 120.00, N'UNSOLD', NULL, NULL, NULL, NULL, 0, NULL, NULL, 11, 2, NULL, '2026-12-07T19:21:18.0000000', NULL),
(6, 2, 10, 350.00, N'ACCEPTED', NULL, NULL, NULL, NULL, 0, NULL, NULL, 8, 3, NULL, '2026-12-07T19:21:18.0000000', NULL),
(7, 2, 11, 200.00, N'ACCEPTED', NULL, NULL, NULL, NULL, 0, NULL, NULL, 9, 3, NULL, '2026-12-07T19:21:18.0000000', NULL),
(8, 2, 12, 180.00, N'PENDING', NULL, NULL, NULL, NULL, 0, NULL, NULL, 10, NULL, NULL, '2026-12-07T19:21:18.0000000', NULL),
(9, 3, 3, 200.00, N'WITHDRAWN', N'The exhibition was cancelled: The park is closed for repairs.', NULL, NULL, NULL, 0, NULL, NULL, 9, 3, NULL, '2026-12-07T19:21:18.0000000', NULL),
(10, 3, 5, 110.00, N'WITHDRAWN', N'The exhibition was cancelled: The park is closed for repairs.', NULL, NULL, NULL, 0, NULL, NULL, 11, NULL, NULL, '2026-12-07T19:21:18.0000000', NULL);
GO
SET IDENTITY_INSERT [exhibition_entry] OFF;
GO
-- exhibition_invitation : 1 row(s)
SET IDENTITY_INSERT [exhibition_invitation] ON;
INSERT INTO [exhibition_invitation] ([id], [exhibition_id], [submission_id], [invited_by], [message], [respond_by], [status], [responded_at], [decline_reason], [entry_id], [created_at], [updated_at]) VALUES
(1, 2, 3, 3, N'We would love to show this painting in Saigon. Please tell us your price.', '2026-12-17T00:00:00.0000000', N'PENDING', NULL, NULL, NULL, '2026-12-07T19:21:18.0000000', NULL);
GO
SET IDENTITY_INSERT [exhibition_invitation] OFF;
GO
-- grading_criterion : 20 row(s)
SET IDENTITY_INSERT [grading_criterion] ON;
INSERT INTO [grading_criterion] ([id], [name], [description], [active], [created_at], [updated_at]) VALUES
(1, N'Creativity', N'Original idea and a personal way of seeing the subject.', 1, '2026-12-07T19:21:18.0000000', NULL),
(2, N'Technique', N'Control of the medium: brushwork, line, blending, detail.', 1, '2026-12-07T19:21:18.0000000', NULL),
(3, N'Composition', N'Balance, focal point and how the eye moves through the picture.', 1, '2026-12-07T19:21:18.0000000', NULL),
(4, N'Theme relevance', N'How well the work answers the theme of the competition.', 1, '2026-12-07T19:21:18.0000000', NULL),
(5, N'Use of colour', N'Harmony, contrast and mood created by the palette.', 1, '2026-12-07T19:21:18.0000000', NULL),
(6, N'Light and shadow', N'Believable light, values and volume.', 1, '2026-12-07T19:21:18.0000000', NULL),
(7, N'Perspective and proportion', N'Space, depth and the proportions of figures and objects.', 1, '2026-12-07T19:21:18.0000000', NULL),
(8, N'Originality', N'The work is the student''s own and avoids clichés.', 1, '2026-12-07T19:21:18.0000000', NULL),
(9, N'Emotional impact', N'The feeling or story the painting conveys.', 1, '2026-12-07T19:21:18.0000000', NULL),
(10, N'Accompanying text', N'Quality of the poem, quotation or story and how it fits the painting.', 1, '2026-12-07T19:21:18.0000000', NULL),
(11, N'Presentation', N'Finish, cleanliness and framing of the work.', 1, '2026-12-07T19:21:18.0000000', NULL),
(12, N'Attention to detail', N'Care given to small parts of the picture.', 1, '2026-12-07T19:21:18.0000000', NULL),
(13, N'Storytelling', N'A clear narrative or message.', 1, '2026-12-07T19:21:18.0000000', NULL),
(14, N'Texture', N'Rendering of surfaces and materials.', 1, '2026-12-07T19:21:18.0000000', NULL),
(15, N'Expressiveness', N'Energy and character of the marks.', 1, '2026-12-07T19:21:18.0000000', NULL),
(16, N'Cultural insight', N'Understanding of the place, people or tradition shown.', 1, '2026-12-07T19:21:18.0000000', NULL),
(17, N'Experimentation', N'Bold use of materials, formats or techniques.', 1, '2026-12-07T19:21:18.0000000', NULL),
(18, N'Consistency of style', N'One coherent visual language across the work.', 1, '2026-12-07T19:21:18.0000000', NULL),
(19, N'Observation', N'Evidence of study from life.', 1, '2026-12-07T19:21:18.0000000', NULL),
(20, N'Overall impression', N'The work as a whole.', 1, '2026-12-07T19:21:18.0000000', NULL);
GO
SET IDENTITY_INSERT [grading_criterion] OFF;
GO
-- judge_evaluation : 45 row(s)
SET IDENTITY_INSERT [judge_evaluation] ON;
INSERT INTO [judge_evaluation] ([id], [submission_id], [judge_id], [disqualified], [total_score], [positive_points], [negative_points], [improvement_areas], [evaluated_at], [created_at], [updated_at]) VALUES
(1, 1, 4, 0, 95.00, N'Excellent composition and confident brushwork.', N'Very little to criticise.', N'Keep experimenting with bolder formats.', '2026-11-09T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(2, 1, 5, 0, 97.00, N'Strong idea carried out with real skill.', NULL, N'Keep developing this personal voice.', '2026-11-08T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(3, 1, 6, 0, 97.50, N'A memorable, mature piece.', N'Hardly anything to fault.', N'Try a larger format next time.', '2026-11-07T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(4, 2, 4, 0, 93.00, N'Excellent composition and confident brushwork.', N'Very little to criticise.', N'Keep experimenting with bolder formats.', '2026-11-10T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(5, 2, 5, 0, 95.00, N'Strong idea carried out with real skill.', NULL, N'Keep developing this personal voice.', '2026-11-09T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(6, 2, 6, 0, 95.50, N'A memorable, mature piece.', N'Hardly anything to fault.', N'Try a larger format next time.', '2026-11-08T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(7, 3, 4, 0, 91.00, N'Excellent composition and confident brushwork.', N'Very little to criticise.', N'Keep experimenting with bolder formats.', '2026-11-08T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(8, 3, 5, 0, 93.00, N'Strong idea carried out with real skill.', NULL, N'Keep developing this personal voice.', '2026-11-07T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(9, 3, 6, 0, 93.50, N'A memorable, mature piece.', N'Hardly anything to fault.', N'Try a larger format next time.', '2026-11-06T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(10, 4, 4, 0, 86.00, N'Good color harmony and clear subject.', N'The background is a little busy.', N'Simplify the background to focus the eye.', '2026-11-09T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(11, 4, 5, 0, 88.00, N'Clear subject and pleasing harmony.', N'The focal point could be stronger.', N'Use contrast to lead the eye.', '2026-11-08T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(12, 4, 6, 0, 88.50, N'Confident handling of colour.', N'Some areas feel unfinished.', N'Give the edges the same care as the centre.', '2026-11-07T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(13, 5, 4, 0, 81.00, N'Good color harmony and clear subject.', N'The background is a little busy.', N'Simplify the background to focus the eye.', '2026-11-10T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(14, 5, 5, 0, 83.00, N'Clear subject and pleasing harmony.', N'The focal point could be stronger.', N'Use contrast to lead the eye.', '2026-11-09T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(15, 5, 6, 0, 83.50, N'Confident handling of colour.', N'Some areas feel unfinished.', N'Give the edges the same care as the centre.', '2026-11-08T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(16, 6, 4, 0, 76.00, N'Nice idea and honest observation.', N'Proportions are uneven in places.', N'Practise quick proportion sketches.', '2026-11-08T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(17, 6, 5, 0, 78.00, N'Honest observation and a good start.', N'Proportions drift in places.', N'Measure before painting.', '2026-11-07T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(18, 6, 6, 0, 78.50, N'Honest observation and a good start.', N'Proportions drift in places.', N'Measure before painting.', '2026-11-06T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(19, 7, 4, 0, 61.00, N'The theme is understood.', N'Colors are flat and the edges are unclear.', N'Study light and shadow on simple objects.', '2026-11-10T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(20, 7, 5, 0, 63.00, N'The theme is understood.', N'Values are flat.', N'Practise light and shadow studies.', '2026-11-09T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(21, 7, 6, 0, 63.50, N'The theme is understood.', N'Values are flat.', N'Practise light and shadow studies.', '2026-11-08T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(22, 8, 4, 1, NULL, NULL, N'Submitted after the deadline.', NULL, '2026-11-08T10:00:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(23, 8, 5, 0, 40.50, N'The work is complete.', N'Little attention to detail.', N'Plan the composition with thumbnails first.', '2026-11-07T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(24, 8, 6, 0, 41.00, N'The work is complete.', N'Little attention to detail.', N'Plan the composition with thumbnails first.', '2026-11-06T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(25, 10, 5, 0, 95.00, N'Excellent composition and confident brushwork.', N'Very little to criticise.', N'Keep experimenting with bolder formats.', '2026-11-25T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(26, 10, 6, 0, 97.00, N'A memorable, mature piece.', N'Hardly anything to fault.', N'Try a larger format next time.', '2026-11-24T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(27, 10, 4, 0, 97.50, N'A memorable, mature piece.', N'Hardly anything to fault.', N'Try a larger format next time.', '2026-11-23T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(28, 9, 5, 0, 91.00, N'Excellent composition and confident brushwork.', N'Very little to criticise.', N'Keep experimenting with bolder formats.', '2026-11-24T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(29, 9, 6, 0, 93.00, N'A memorable, mature piece.', N'Hardly anything to fault.', N'Try a larger format next time.', '2026-11-23T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(30, 9, 4, 0, 93.50, N'A memorable, mature piece.', N'Hardly anything to fault.', N'Try a larger format next time.', '2026-11-22T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(31, 11, 5, 0, 86.00, N'Good color harmony and clear subject.', N'The background is a little busy.', N'Simplify the background to focus the eye.', '2026-11-23T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(32, 11, 6, 0, 88.00, N'Confident handling of colour.', N'Some areas feel unfinished.', N'Give the edges the same care as the centre.', '2026-11-22T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(33, 11, 4, 0, 88.50, N'Confident handling of colour.', N'Some areas feel unfinished.', N'Give the edges the same care as the centre.', '2026-11-21T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(34, 12, 5, 0, 81.00, N'Good color harmony and clear subject.', N'The background is a little busy.', N'Simplify the background to focus the eye.', '2026-11-24T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(35, 12, 6, 0, 83.00, N'Confident handling of colour.', N'Some areas feel unfinished.', N'Give the edges the same care as the centre.', '2026-11-23T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(36, 12, 4, 0, 83.50, N'Confident handling of colour.', N'Some areas feel unfinished.', N'Give the edges the same care as the centre.', '2026-11-22T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(37, 13, 5, 0, 76.00, N'Nice idea and honest observation.', N'Proportions are uneven in places.', N'Practise quick proportion sketches.', '2026-11-25T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(38, 13, 6, 0, 78.00, N'Honest observation and a good start.', N'Proportions drift in places.', N'Measure before painting.', '2026-11-24T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(39, 13, 4, 0, 78.50, N'Honest observation and a good start.', N'Proportions drift in places.', N'Measure before painting.', '2026-11-23T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(40, 14, 5, 0, 46.00, N'The work is complete.', N'Limited effort on details.', N'Spend more time on planning the composition.', '2026-11-23T14:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(41, 14, 6, 0, 48.00, N'The work is complete.', N'Little attention to detail.', N'Plan the composition with thumbnails first.', '2026-11-22T09:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(42, 14, 4, 0, 48.50, N'The work is complete.', N'Little attention to detail.', N'Plan the composition with thumbnails first.', '2026-11-21T13:30:00.0000000', '2026-12-07T19:21:18.0000000', NULL),
(43, 15, 6, 0, 85.00, N'Confident handling of colour.', N'Some areas feel unfinished.', N'Give the edges the same care as the centre.', '2026-12-07T09:30:00.0000000', '2026-12-07T19:21:19.0000000', NULL),
(44, 17, 6, 0, 57.50, N'The theme is understood.', N'Values are flat.', N'Practise light and shadow studies.', '2026-12-07T09:30:00.0000000', '2026-12-07T19:21:19.0000000', NULL),
(45, 19, 6, 0, 72.50, N'Honest observation and a good start.', N'Proportions drift in places.', N'Measure before painting.', '2026-12-07T09:30:00.0000000', '2026-12-07T19:21:19.0000000', NULL);
GO
SET IDENTITY_INSERT [judge_evaluation] OFF;
GO
-- judge_score : 173 row(s)
SET IDENTITY_INSERT [judge_score] ON;
INSERT INTO [judge_score] ([id], [judge_evaluation_id], [competition_criterion_id], [score], [comment], [created_at], [updated_at]) VALUES
(1, 1, 1, 97.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(2, 1, 2, 93.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(3, 1, 3, 96.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(4, 1, 4, 91.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(5, 2, 1, 95.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(6, 2, 2, 98.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(7, 2, 3, 96.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(8, 2, 4, 99.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(9, 3, 1, 99.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(10, 3, 2, 96.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(11, 3, 3, 98.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(12, 3, 4, 95.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(13, 4, 1, 91.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(14, 4, 2, 94.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(15, 4, 3, 92.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(16, 4, 4, 95.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(17, 5, 1, 96.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(18, 5, 2, 94.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(19, 5, 3, 95.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(20, 5, 4, 93.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(21, 6, 1, 94.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(22, 6, 2, 96.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(23, 6, 3, 98.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(24, 6, 4, 93.25, NULL, '2026-12-07T19:21:18.0000000', NULL),
(25, 7, 1, 92.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(26, 7, 2, 90.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(27, 7, 3, 91.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(28, 7, 4, 89.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(29, 8, 1, 92.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(30, 8, 2, 93.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(31, 8, 3, 95.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(32, 8, 4, 90.75, NULL, '2026-12-07T19:21:18.0000000', NULL),
(33, 9, 1, 94.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(34, 9, 2, 96.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(35, 9, 3, 91.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(36, 9, 4, 92.12, NULL, '2026-12-07T19:21:18.0000000', NULL),
(37, 10, 1, 88.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(38, 10, 2, 84.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(39, 10, 3, 87.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(40, 10, 4, 82.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(41, 11, 1, 86.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(42, 11, 2, 89.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(43, 11, 3, 87.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(44, 11, 4, 90.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(45, 12, 1, 90.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(46, 12, 2, 87.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(47, 12, 3, 89.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(48, 12, 4, 86.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(49, 13, 1, 79.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(50, 13, 2, 82.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(51, 13, 3, 80.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(52, 13, 4, 83.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(53, 14, 1, 84.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(54, 14, 2, 82.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(55, 14, 3, 83.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(56, 14, 4, 81.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(57, 15, 1, 82.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(58, 15, 2, 84.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(59, 15, 3, 86.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(60, 15, 4, 81.25, NULL, '2026-12-07T19:21:18.0000000', NULL),
(61, 16, 1, 78.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(62, 16, 2, 74.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(63, 16, 3, 77.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(64, 16, 4, 72.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(65, 17, 1, 76.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(66, 17, 2, 79.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(67, 17, 3, 77.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(68, 17, 4, 80.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(69, 18, 1, 80.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(70, 18, 2, 77.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(71, 18, 3, 79.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(72, 18, 4, 76.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(73, 19, 1, 63.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(74, 19, 2, 59.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(75, 19, 3, 62.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(76, 19, 4, 57.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(77, 20, 1, 61.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(78, 20, 2, 64.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(79, 20, 3, 62.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(80, 20, 4, 65.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(81, 21, 1, 65.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(82, 21, 2, 62.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(83, 21, 3, 64.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(84, 21, 4, 61.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(85, 23, 1, 38.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(86, 23, 2, 42.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(87, 23, 3, 39.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(88, 23, 4, 42.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(89, 24, 1, 42.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(90, 24, 2, 40.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(91, 24, 3, 41.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(92, 24, 4, 39.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(93, 25, 5, 97.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(94, 25, 6, 93.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(95, 25, 7, 96.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(96, 25, 8, 91.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(97, 26, 5, 95.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(98, 26, 6, 98.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(99, 26, 7, 96.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(100, 26, 8, 99.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(101, 27, 5, 99.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(102, 27, 6, 96.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(103, 27, 7, 98.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(104, 27, 8, 95.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(105, 28, 5, 89.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(106, 28, 6, 92.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(107, 28, 7, 90.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(108, 28, 8, 93.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(109, 29, 5, 94.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(110, 29, 6, 92.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(111, 29, 7, 93.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(112, 29, 8, 91.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(113, 30, 5, 92.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(114, 30, 6, 94.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(115, 30, 7, 96.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(116, 30, 8, 91.25, NULL, '2026-12-07T19:21:18.0000000', NULL),
(117, 31, 5, 88.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(118, 31, 6, 84.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(119, 31, 7, 87.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(120, 31, 8, 82.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(121, 32, 5, 86.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(122, 32, 6, 89.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(123, 32, 7, 87.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(124, 32, 8, 90.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(125, 33, 5, 90.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(126, 33, 6, 87.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(127, 33, 7, 89.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(128, 33, 8, 86.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(129, 34, 5, 79.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(130, 34, 6, 82.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(131, 34, 7, 80.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(132, 34, 8, 83.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(133, 35, 5, 84.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(134, 35, 6, 82.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(135, 35, 7, 83.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(136, 35, 8, 81.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(137, 36, 5, 82.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(138, 36, 6, 84.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(139, 36, 7, 86.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(140, 36, 8, 81.25, NULL, '2026-12-07T19:21:18.0000000', NULL),
(141, 37, 5, 78.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(142, 37, 6, 74.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(143, 37, 7, 77.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(144, 37, 8, 72.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(145, 38, 5, 76.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(146, 38, 6, 79.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(147, 38, 7, 77.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(148, 38, 8, 80.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(149, 39, 5, 80.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(150, 39, 6, 77.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(151, 39, 7, 79.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(152, 39, 8, 76.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(153, 40, 5, 48.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(154, 40, 6, 44.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(155, 40, 7, 47.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(156, 40, 8, 42.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(157, 41, 5, 46.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(158, 41, 6, 49.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(159, 41, 7, 47.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(160, 41, 8, 50.38, NULL, '2026-12-07T19:21:18.0000000', NULL),
(161, 42, 5, 50.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(162, 42, 6, 47.50, NULL, '2026-12-07T19:21:18.0000000', NULL),
(163, 42, 7, 49.00, NULL, '2026-12-07T19:21:18.0000000', NULL),
(164, 42, 8, 46.88, NULL, '2026-12-07T19:21:18.0000000', NULL),
(165, 43, 9, 87.50, NULL, '2026-12-07T19:21:19.0000000', NULL),
(166, 43, 10, 83.00, NULL, '2026-12-07T19:21:19.0000000', NULL),
(167, 43, 11, 83.80, NULL, '2026-12-07T19:21:19.0000000', NULL),
(168, 44, 9, 59.00, NULL, '2026-12-07T19:21:19.0000000', NULL),
(169, 44, 10, 56.50, NULL, '2026-12-07T19:21:19.0000000', NULL),
(170, 44, 11, 56.50, NULL, '2026-12-07T19:21:19.0000000', NULL),
(171, 45, 9, 73.00, NULL, '2026-12-07T19:21:19.0000000', NULL),
(172, 45, 10, 75.00, NULL, '2026-12-07T19:21:19.0000000', NULL),
(173, 45, 11, 68.20, NULL, '2026-12-07T19:21:19.0000000', NULL);
GO
SET IDENTITY_INSERT [judge_score] OFF;
GO
-- rating_threshold : 4 row(s)
SET IDENTITY_INSERT [rating_threshold] ON;
INSERT INTO [rating_threshold] ([id], [rating], [min_score], [created_at], [updated_at]) VALUES
(1, N'BEST', 90.00, '2026-12-07T19:21:18.0000000', NULL),
(2, N'BETTER', 80.00, '2026-12-07T19:21:18.0000000', NULL),
(3, N'GOOD', 65.00, '2026-12-07T19:21:18.0000000', NULL),
(4, N'MODERATE', 50.00, '2026-12-07T19:21:18.0000000', NULL);
GO
SET IDENTITY_INSERT [rating_threshold] OFF;
GO
-- staff_profile : 6 row(s)
SET IDENTITY_INSERT [staff_profile] ON;
INSERT INTO [staff_profile] ([id], [account_id], [staff_code], [position], [joined_date], [classes_in_charge], [subjects_in_charge], [qualification], [notes], [created_at], [updated_at]) VALUES
(1, 1, N'NV0001', N'System Administrator', '2022-12-07T00:00:00.0000000', NULL, NULL, NULL, NULL, '2026-12-07T19:21:15.0000000', NULL),
(2, 2, N'NV0002', N'Academy Director', '2021-12-07T00:00:00.0000000', NULL, NULL, NULL, NULL, '2026-12-07T19:21:15.0000000', NULL),
(3, 3, N'NV0006', N'Exhibitions Coordinator', '2023-12-07T00:00:00.0000000', NULL, NULL, NULL, NULL, '2026-12-07T19:21:15.0000000', NULL),
(4, 4, N'NV0003', N'Lecturer', '2023-12-07T00:00:00.0000000', N'PT01, PT02', N'Oil Painting, Watercolor', NULL, NULL, '2026-12-07T19:21:15.0000000', NULL),
(5, 5, N'NV0004', N'Lecturer', '2024-12-07T00:00:00.0000000', N'AN01', N'2D Animation, Character Design', NULL, NULL, '2026-12-07T19:21:15.0000000', NULL),
(6, 6, N'NV0005', N'Head of Digital Art', '2020-12-07T00:00:00.0000000', N'DA01', N'Digital Art, Color Theory', NULL, NULL, '2026-12-07T19:21:15.0000000', NULL);
GO
SET IDENTITY_INSERT [staff_profile] OFF;
GO
-- student_profile : 10 row(s)
SET IDENTITY_INSERT [student_profile] ON;
INSERT INTO [student_profile] ([id], [account_id], [student_code], [enrollment_date], [course_name], [class_name], [enrollment_status], [notes], [created_at], [updated_at]) VALUES
(1, 7, N'HV0001', '2026-06-07T00:00:00.0000000', N'Painting', N'PT01', N'STUDYING', NULL, '2026-12-07T19:21:15.0000000', NULL),
(2, 8, N'HV0002', '2026-05-07T00:00:00.0000000', N'Painting', N'PT02', N'STUDYING', NULL, '2026-12-07T19:21:15.0000000', NULL),
(3, 9, N'HV0003', '2026-04-07T00:00:00.0000000', N'Animation', N'AN01', N'STUDYING', NULL, '2026-12-07T19:21:15.0000000', NULL),
(4, 10, N'HV0004', '2026-03-07T00:00:00.0000000', N'Digital Art', N'DA01', N'STUDYING', NULL, '2026-12-07T19:21:15.0000000', NULL),
(5, 11, N'HV0005', '2026-02-07T00:00:00.0000000', N'Painting', N'PT01', N'STUDYING', NULL, '2026-12-07T19:21:15.0000000', NULL),
(6, 12, N'HV0006', '2026-01-07T00:00:00.0000000', N'Painting', N'PT02', N'STUDYING', NULL, '2026-12-07T19:21:15.0000000', NULL),
(7, 13, N'HV0007', '2025-12-07T00:00:00.0000000', N'Animation', N'AN01', N'STUDYING', NULL, '2026-12-07T19:21:15.0000000', NULL),
(8, 14, N'HV0008', '2025-11-07T00:00:00.0000000', N'Digital Art', N'DA01', N'STUDYING', NULL, '2026-12-07T19:21:15.0000000', NULL),
(9, 15, N'HV0009', '2025-10-07T00:00:00.0000000', N'Painting', N'PT01', N'SUSPENDED', NULL, '2026-12-07T19:21:15.0000000', NULL),
(10, 16, N'HV0010', '2025-09-07T00:00:00.0000000', N'Painting', N'PT02', N'DROPPED', NULL, '2026-12-07T19:21:15.0000000', NULL);
GO
SET IDENTITY_INSERT [student_profile] OFF;
GO
-- submission : 27 row(s)
SET IDENTITY_INSERT [submission] ON;
INSERT INTO [submission] ([id], [competition_id], [student_id], [title], [image_path], [thumbnail_path], [original_file_name], [file_size], [text_type], [text_content], [description], [submitted_at], [created_at], [updated_at], [disqualified_at], [disqualified_reason]) VALUES
(1, 1, 1, N'River of My Childhood', N'submissions/1/b61ffb96-b5a0-4883-ae3f-5f9110460d1e.jpg', N'thumbnails/1/b61ffb96-b5a0-4883-ae3f-5f9110460d1e.jpg', N'river-of-my-childhood.jpg', 302225, N'POEM', N'The river bends where the bamboo sleeps,
it carries the songs my grandmother keeps.', N'Oil painting of the river behind my grandparents'' house at sunset.', '2026-10-10T10:16:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(2, 1, 2, N'Golden Rice Fields', N'submissions/1/cd0f6fef-ac39-4830-b180-3bafe32d70b9.jpg', N'thumbnails/1/cd0f6fef-ac39-4830-b180-3bafe32d70b9.jpg', N'golden-rice-fields.jpg', 565532, N'QUOTATION', N'"To see a World in a Grain of Sand, and a Heaven in a Wild Flower." – William Blake', N'Watercolor of rice fields just before the harvest.', '2026-10-18T14:17:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(3, 1, 3, N'Morning Mist Over the Hills', N'submissions/1/aea31047-665e-4d9c-84e8-170ae03c7007.jpg', N'thumbnails/1/aea31047-665e-4d9c-84e8-170ae03c7007.jpg', N'morning-mist.jpg', 333180, N'POEM', N'Sương sớm vương trên đồi chè xanh,
quê nhà thức dậy trong nắng mong manh.', N'Acrylic painting of tea hills in the early morning.', '2026-11-02T09:18:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(4, 1, 4, N'Old Market Street', N'submissions/1/0a0d8fc1-4543-490a-89de-b71226e6778f.jpg', N'thumbnails/1/0a0d8fc1-4543-490a-89de-b71226e6778f.jpg', N'old-market-street.jpg', 534250, N'STORY', N'Every Sunday my father took me to this street to buy bread. The shops are still there.', N'Pencil and watercolor street scene.', '2026-10-14T16:19:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(5, 1, 5, N'Fishing Village', N'submissions/1/f9c8db0e-6ebd-47cb-ad91-90268336b0d9.jpg', N'thumbnails/1/f9c8db0e-6ebd-47cb-ad91-90268336b0d9.jpg', N'fishing-village.jpg', 320575, N'POEM', N'Boats asleep on silver sand,
nets still warm from father''s hand.', N'Gouache painting of a fishing village at dawn.', '2026-10-20T11:20:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(6, 1, 6, N'Banyan Tree', N'submissions/1/c5748017-9570-497f-928a-9c7c858f0318.jpg', N'thumbnails/1/c5748017-9570-497f-928a-9c7c858f0318.jpg', N'banyan-tree.jpg', 214922, N'OTHER', N'The banyan tree at the village gate is older than anyone can remember.', N'Ink drawing of the village banyan tree.', '2026-10-26T15:21:00.0000000', '2026-12-07T19:21:17.0000000', '2026-12-07T19:21:19.0000000', '2026-11-16T09:00:00.0000000', N'The drawing was traced from a published photo.'),
(7, 1, 8, N'Rainy Season', N'submissions/1/4e1cbce9-5075-4f48-854d-00bd7f7ac2f3.jpg', N'thumbnails/1/4e1cbce9-5075-4f48-854d-00bd7f7ac2f3.jpg', N'rainy-season.jpg', 495856, N'QUOTATION', N'"Hope is the thing with feathers that perches in the soul." – Emily Dickinson', N'Digital painting of my street during the rainy season.', '2026-10-30T20:22:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(8, 1, 9, N'Sunset Bridge', N'submissions/1/1d026c30-b578-4421-8463-b916f8c7d7ab.jpg', N'thumbnails/1/1d026c30-b578-4421-8463-b916f8c7d7ab.jpg', N'sunset-bridge.jpg', 555416, N'POEM', N'The bridge holds the sun
until the river lets it go.', N'Watercolor of the bridge near my school.', '2026-11-08T09:23:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(9, 2, 1, N'Fox in the Snow', N'submissions/2/cc43bdd7-efaa-413d-94aa-29da5da82dd2.jpg', N'thumbnails/2/cc43bdd7-efaa-413d-94aa-29da5da82dd2.jpg', N'fox-in-the-snow.jpg', 844387, N'POEM', N'Quiet paws on silver ground,
the fox goes home without a sound.', N'Oil painting of a red fox in winter.', '2026-10-27T10:24:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(10, 2, 2, N'The Old Elephant', N'submissions/2/9919186e-49cb-4760-9ebc-53a8001fdcc3.jpg', N'thumbnails/2/9919186e-49cb-4760-9ebc-53a8001fdcc3.jpg', N'old-elephant.jpg', 324800, N'STORY', N'I watched an elephant at the national park for an hour. It never hurried.', N'Charcoal and pastel study of an elephant.', '2026-11-01T13:25:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(11, 2, 3, N'Kingfisher', N'submissions/2/213d399c-b0a0-4574-bd3b-42ca6a117dd6.jpg', N'thumbnails/2/213d399c-b0a0-4574-bd3b-42ca6a117dd6.jpg', N'kingfisher.jpg', 372871, N'OTHER', N'A flash of blue above the pond.', N'Watercolor of a kingfisher diving.', '2026-11-06T08:26:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(12, 2, 4, N'Langur Family', N'submissions/2/32648749-16b3-47f1-b695-92c7a511629b.jpg', N'thumbnails/2/32648749-16b3-47f1-b695-92c7a511629b.jpg', N'langur-family.jpg', 605932, N'POEM', N'Đàn voọc nhỏ chuyền cành lá biếc,
rừng già ơi xin mãi xanh tươi.', N'Acrylic painting of Delacour''s langurs.', '2026-11-12T17:27:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(13, 2, 5, N'Owl at Midnight', N'submissions/2/1f40fac3-38aa-4ba3-92a8-4fabea0d9815.jpg', N'thumbnails/2/1f40fac3-38aa-4ba3-92a8-4fabea0d9815.jpg', N'owl-at-midnight.jpg', 624766, N'QUOTATION', N'"The owl, for all his feathers, was a-cold." – John Keats', N'Digital painting of an owl on a branch.', '2026-11-16T21:28:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(14, 2, 6, N'Butterflies', N'submissions/2/8663a32d-0594-4889-8f65-b77c08290016.jpg', N'thumbnails/2/8663a32d-0594-4889-8f65-b77c08290016.jpg', N'butterflies.jpg', 464183, N'OTHER', N'Butterflies in the school garden.', N'Colored pencil drawing.', '2026-11-19T10:29:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(15, 3, 1, N'Night Market', N'submissions/3/9a1ccee8-e584-470e-b3af-b8ef1ee9c8bd.jpg', N'thumbnails/3/9a1ccee8-e584-470e-b3af-b8ef1ee9c8bd.jpg', N'night-market.jpg', 427425, N'POEM', N'Lanterns hum and noodles steam,
the city wakes inside a dream.', N'Gouache painting of the night market.', '2026-11-15T19:30:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(16, 3, 2, N'Bridge Lights', N'submissions/3/810c4507-112e-4215-8029-fb8af040998b.jpg', N'thumbnails/3/810c4507-112e-4215-8029-fb8af040998b.jpg', N'bridge-lights.jpg', 329773, N'OTHER', N'The bridge changes color every ten minutes.', N'Digital painting of the city bridge at night.', '2026-11-20T22:31:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(17, 3, 3, N'Last Bus Home', N'submissions/3/e4e48e65-3a2d-494e-919b-0aa3b19cf046.jpg', N'thumbnails/3/e4e48e65-3a2d-494e-919b-0aa3b19cf046.jpg', N'last-bus-home.jpg', 416755, N'STORY', N'On the last bus the city looks like a river of lights.', N'Acrylic painting from the bus window.', '2026-11-24T23:32:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(18, 3, 5, N'Rooftop View', N'submissions/3/9a25635f-24d2-4add-bf81-c4a5ee134e24.jpg', N'thumbnails/3/9a25635f-24d2-4add-bf81-c4a5ee134e24.jpg', N'rooftop-view.jpg', 460044, N'QUOTATION', N'"The night has a thousand eyes." – Francis William Bourdillon', N'Watercolor of the skyline from a rooftop.', '2026-11-29T20:33:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(19, 3, 8, N'Street Food Corner', N'submissions/3/85236dc9-cda4-4c63-bfce-ab0c209600aa.jpg', N'thumbnails/3/85236dc9-cda4-4c63-bfce-ab0c209600aa.jpg', N'street-food-corner.jpg', 106169, N'OTHER', N'My favorite corner after school.', N'Ink and watercolor sketch.', '2026-12-04T18:34:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(20, 4, 2, N'Falling Maple Leaves', N'submissions/4/c9192dcf-e255-4cd3-8975-fee49d483663.jpg', N'thumbnails/4/c9192dcf-e255-4cd3-8975-fee49d483663.jpg', N'falling-maple-leaves.jpg', 649566, N'POEM', N'Red letters falling from the trees,
the autumn writes in every breeze.', N'Oil painting of maple leaves in the park.', '2026-11-28T10:35:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(21, 4, 3, N'Harvest Moon', N'submissions/4/73fb80d9-3130-4a3e-9593-56be7d5ecd23.jpg', N'thumbnails/4/73fb80d9-3130-4a3e-9593-56be7d5ecd23.jpg', N'harvest-moon.jpg', 290808, N'OTHER', N'The full moon over the harvested fields.', N'Acrylic painting.', '2026-11-29T21:36:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(22, 4, 4, N'Grandma''s Persimmons', N'submissions/4/de5b2c8b-69b0-46db-8205-31dbbb920ad8.jpg', N'thumbnails/4/de5b2c8b-69b0-46db-8205-31dbbb920ad8.jpg', N'grandmas-persimmons.jpg', 326459, N'STORY', N'Every autumn my grandmother dries persimmons on the balcony.', N'Watercolor still life.', '2026-12-01T15:37:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(23, 4, 5, N'Golden Path', N'submissions/4/b4742706-277e-4f3c-add9-dd56897b06bc.jpg', N'thumbnails/4/b4742706-277e-4f3c-add9-dd56897b06bc.jpg', N'golden-path.jpg', 656895, N'QUOTATION', N'"Autumn is a second spring when every leaf is a flower." – Albert Camus', N'Digital painting of a path covered with leaves.', '2026-12-02T09:38:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(24, 4, 6, N'Hanoi in Autumn', N'submissions/4/cdf04f37-34ad-4622-bff5-c238f65181a0.jpg', N'thumbnails/4/cdf04f37-34ad-4622-bff5-c238f65181a0.jpg', N'hanoi-in-autumn.jpg', 470133, N'POEM', N'Hà Nội mùa thu, hoa sữa thơm nồng,
lá vàng rơi nhẹ trên phố đông.', N'Gouache painting of an old Hanoi street.', '2026-12-04T16:39:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(25, 4, 8, N'Autumn Rain', N'submissions/4/bb15d224-6bce-447e-8544-1e9bf9ccdf11.jpg', N'thumbnails/4/bb15d224-6bce-447e-8544-1e9bf9ccdf11.jpg', N'autumn-rain.jpg', 560874, N'OTHER', N'Rain on orange leaves.', N'Watercolor.', '2026-12-06T12:40:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(26, 5, 2, N'Quick Sketch: Cafe', N'submissions/5/dc91a598-0339-4677-92e5-20b788463575.jpg', N'thumbnails/5/dc91a598-0339-4677-92e5-20b788463575.jpg', N'quick-sketch-cafe.jpg', 283040, N'OTHER', N'Ten-minute sketch at my favorite cafe.', N'Pencil sketch.', '2026-12-01T08:41:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL),
(27, 5, 3, N'Quick Sketch: Park', N'submissions/5/1fbda83c-ea28-4086-b9e9-ba4bf773e493.jpg', N'thumbnails/5/1fbda83c-ea28-4086-b9e9-ba4bf773e493.jpg', N'quick-sketch-park.jpg', 235942, N'POEM', N'Five quick lines,
a bench, a tree, a summer sky.', N'Ink sketch.', '2026-12-06T18:42:00.0000000', '2026-12-07T19:21:17.0000000', NULL, NULL, NULL);
GO
SET IDENTITY_INSERT [submission] OFF;
GO
-- submission_image : 33 row(s)
SET IDENTITY_INSERT [submission_image] ON;
INSERT INTO [submission_image] ([id], [submission_id], [image_path], [thumbnail_path], [original_file_name], [file_size], [content_type], [sort_order], [is_cover], [created_at], [updated_at]) VALUES
(1, 1, N'submissions/1/b61ffb96-b5a0-4883-ae3f-5f9110460d1e.jpg', N'thumbnails/1/b61ffb96-b5a0-4883-ae3f-5f9110460d1e.jpg', N'river-of-my-childhood.jpg', 302225, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(2, 2, N'submissions/1/cd0f6fef-ac39-4830-b180-3bafe32d70b9.jpg', N'thumbnails/1/cd0f6fef-ac39-4830-b180-3bafe32d70b9.jpg', N'golden-rice-fields.jpg', 565532, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(3, 3, N'submissions/1/aea31047-665e-4d9c-84e8-170ae03c7007.jpg', N'thumbnails/1/aea31047-665e-4d9c-84e8-170ae03c7007.jpg', N'morning-mist.jpg', 333180, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(4, 4, N'submissions/1/0a0d8fc1-4543-490a-89de-b71226e6778f.jpg', N'thumbnails/1/0a0d8fc1-4543-490a-89de-b71226e6778f.jpg', N'old-market-street.jpg', 534250, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(5, 5, N'submissions/1/f9c8db0e-6ebd-47cb-ad91-90268336b0d9.jpg', N'thumbnails/1/f9c8db0e-6ebd-47cb-ad91-90268336b0d9.jpg', N'fishing-village.jpg', 320575, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(6, 6, N'submissions/1/c5748017-9570-497f-928a-9c7c858f0318.jpg', N'thumbnails/1/c5748017-9570-497f-928a-9c7c858f0318.jpg', N'banyan-tree.jpg', 214922, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(7, 7, N'submissions/1/4e1cbce9-5075-4f48-854d-00bd7f7ac2f3.jpg', N'thumbnails/1/4e1cbce9-5075-4f48-854d-00bd7f7ac2f3.jpg', N'rainy-season.jpg', 495856, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(8, 8, N'submissions/1/1d026c30-b578-4421-8463-b916f8c7d7ab.jpg', N'thumbnails/1/1d026c30-b578-4421-8463-b916f8c7d7ab.jpg', N'sunset-bridge.jpg', 555416, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(9, 9, N'submissions/2/cc43bdd7-efaa-413d-94aa-29da5da82dd2.jpg', N'thumbnails/2/cc43bdd7-efaa-413d-94aa-29da5da82dd2.jpg', N'fox-in-the-snow.jpg', 844387, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(10, 10, N'submissions/2/9919186e-49cb-4760-9ebc-53a8001fdcc3.jpg', N'thumbnails/2/9919186e-49cb-4760-9ebc-53a8001fdcc3.jpg', N'old-elephant.jpg', 324800, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(11, 11, N'submissions/2/213d399c-b0a0-4574-bd3b-42ca6a117dd6.jpg', N'thumbnails/2/213d399c-b0a0-4574-bd3b-42ca6a117dd6.jpg', N'kingfisher.jpg', 372871, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(12, 12, N'submissions/2/32648749-16b3-47f1-b695-92c7a511629b.jpg', N'thumbnails/2/32648749-16b3-47f1-b695-92c7a511629b.jpg', N'langur-family.jpg', 605932, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(13, 13, N'submissions/2/1f40fac3-38aa-4ba3-92a8-4fabea0d9815.jpg', N'thumbnails/2/1f40fac3-38aa-4ba3-92a8-4fabea0d9815.jpg', N'owl-at-midnight.jpg', 624766, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(14, 14, N'submissions/2/8663a32d-0594-4889-8f65-b77c08290016.jpg', N'thumbnails/2/8663a32d-0594-4889-8f65-b77c08290016.jpg', N'butterflies.jpg', 464183, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(15, 15, N'submissions/3/9a1ccee8-e584-470e-b3af-b8ef1ee9c8bd.jpg', N'thumbnails/3/9a1ccee8-e584-470e-b3af-b8ef1ee9c8bd.jpg', N'night-market.jpg', 427425, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(16, 16, N'submissions/3/810c4507-112e-4215-8029-fb8af040998b.jpg', N'thumbnails/3/810c4507-112e-4215-8029-fb8af040998b.jpg', N'bridge-lights.jpg', 329773, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(17, 17, N'submissions/3/e4e48e65-3a2d-494e-919b-0aa3b19cf046.jpg', N'thumbnails/3/e4e48e65-3a2d-494e-919b-0aa3b19cf046.jpg', N'last-bus-home.jpg', 416755, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(18, 18, N'submissions/3/9a25635f-24d2-4add-bf81-c4a5ee134e24.jpg', N'thumbnails/3/9a25635f-24d2-4add-bf81-c4a5ee134e24.jpg', N'rooftop-view.jpg', 460044, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(19, 19, N'submissions/3/85236dc9-cda4-4c63-bfce-ab0c209600aa.jpg', N'thumbnails/3/85236dc9-cda4-4c63-bfce-ab0c209600aa.jpg', N'street-food-corner.jpg', 106169, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(20, 20, N'submissions/4/c9192dcf-e255-4cd3-8975-fee49d483663.jpg', N'thumbnails/4/c9192dcf-e255-4cd3-8975-fee49d483663.jpg', N'falling-maple-leaves.jpg', 649566, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(21, 21, N'submissions/4/73fb80d9-3130-4a3e-9593-56be7d5ecd23.jpg', N'thumbnails/4/73fb80d9-3130-4a3e-9593-56be7d5ecd23.jpg', N'harvest-moon.jpg', 290808, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(22, 22, N'submissions/4/de5b2c8b-69b0-46db-8205-31dbbb920ad8.jpg', N'thumbnails/4/de5b2c8b-69b0-46db-8205-31dbbb920ad8.jpg', N'grandmas-persimmons.jpg', 326459, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(23, 23, N'submissions/4/b4742706-277e-4f3c-add9-dd56897b06bc.jpg', N'thumbnails/4/b4742706-277e-4f3c-add9-dd56897b06bc.jpg', N'golden-path.jpg', 656895, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(24, 24, N'submissions/4/cdf04f37-34ad-4622-bff5-c238f65181a0.jpg', N'thumbnails/4/cdf04f37-34ad-4622-bff5-c238f65181a0.jpg', N'hanoi-in-autumn.jpg', 470133, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(25, 25, N'submissions/4/bb15d224-6bce-447e-8544-1e9bf9ccdf11.jpg', N'thumbnails/4/bb15d224-6bce-447e-8544-1e9bf9ccdf11.jpg', N'autumn-rain.jpg', 560874, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(26, 26, N'submissions/5/dc91a598-0339-4677-92e5-20b788463575.jpg', N'thumbnails/5/dc91a598-0339-4677-92e5-20b788463575.jpg', N'quick-sketch-cafe.jpg', 283040, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(27, 27, N'submissions/5/1fbda83c-ea28-4086-b9e9-ba4bf773e493.jpg', N'thumbnails/5/1fbda83c-ea28-4086-b9e9-ba4bf773e493.jpg', N'quick-sketch-park.jpg', 235942, N'image/jpeg', 0, 1, '2026-12-07T19:21:18.0000000', NULL),
(28, 15, N'submissions/1/75946e1f145f4dada00a0e36a6abe7eb.jpg', N'thumbnails/1/0256efa69d884a55a6700b2f7217136b.jpg', N'detail-closeup.jpg', 302225, N'image/jpeg', 1, 0, '2026-12-07T19:21:19.0000000', NULL),
(29, 15, N'submissions/1/5579afef160b43498af78be280ea182d.jpg', N'thumbnails/1/20aa227d21f24a29a4cbad2fc743383f.jpg', N'side-view.jpg', 565532, N'image/jpeg', 2, 0, '2026-12-07T19:21:19.0000000', NULL),
(30, 20, N'submissions/1/0daa8cada18947b5b14b2fe1ece1e844.jpg', N'thumbnails/1/49a89ee5fae6458fa42afa793aa3b516.jpg', N'detail-closeup.jpg', 333180, N'image/jpeg', 1, 0, '2026-12-07T19:21:19.0000000', NULL),
(31, 20, N'submissions/1/ac6010d7be7d49788aa684475052b61c.jpg', N'thumbnails/1/315ba9fa7c6f4e24b6ba7aea5a19d7e6.jpg', N'side-view.jpg', 534250, N'image/jpeg', 2, 0, '2026-12-07T19:21:19.0000000', NULL),
(32, 1, N'submissions/1/dc71695bf7224056a888b17265c7d4ec.jpg', N'thumbnails/1/00ceb828b98b42b8aecce08f95bb002e.jpg', N'detail-closeup.jpg', 214922, N'image/jpeg', 1, 0, '2026-12-07T19:21:19.0000000', NULL),
(33, 1, N'submissions/1/3afee129ddfe44c4b60afb675109b1c2.jpg', N'thumbnails/1/a257ae6ba7d04dac9683f95c7be40779.jpg', N'side-view.jpg', 495856, N'image/jpeg', 2, 0, '2026-12-07T19:21:19.0000000', NULL);
GO
SET IDENTITY_INSERT [submission_image] OFF;
GO
ALTER TABLE [account] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [award_issued] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [competition] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [competition_award] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [competition_criterion] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [competition_judge] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [competition_milestone] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [customer] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [evaluation] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [exhibition] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [exhibition_entry] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [exhibition_invitation] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [grading_criterion] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [judge_evaluation] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [judge_score] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [rating_threshold] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [staff_profile] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [student_profile] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [submission] WITH CHECK CHECK CONSTRAINT ALL;
ALTER TABLE [submission_image] WITH CHECK CHECK CONSTRAINT ALL;
GO
