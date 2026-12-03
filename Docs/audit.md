# Bước 0. Kiểm tra hiện trạng báo cáo Atria

Đọc ngày 2/12/2026. Nguồn chữ là `Docs/Bao-cao-do-an-Atria.docx` (728 đoạn, 61 bảng). Nguồn mã là thư mục `BravoWeb` trên nhánh hiện tại. Bước này chỉ ghi hiện trạng. Báo cáo chưa bị sửa.

## 1. Các mục hiện có

Mỗi dòng là một mục, tóm tắt đúng việc mục đó đang làm.

### Phần đầu

- Bìa, phiếu nhận xét, phiếu đánh giá: mẫu nhà trường, điền tên đề tài, sinh viên Nguyễn Hoàng Dương, GVHD TS. Nguyễn Thế Anh.
- Lời cam đoan: mã 22012865, lớp K16-CNTT3, cam đoan tự làm.
- Lời cảm ơn: cảm ơn GVHD, nhà trường, gia đình.
- Tóm tắt: ba đoạn ngắn, nói website đổi nội dung, Atria là CMS trên .NET 9 và PostgreSQL, bản chạy cổng 8088.
- Danh mục hình vẽ: Hình 3.1 đến 3.19, 4.1 đến 4.12, 5.1, có dấu chấm dẫn và số trang.
- Danh mục bảng: Bảng 1.1 đến 6.3, cùng kiểu dấu chấm dẫn.
- Danh mục từ viết tắt và thuật ngữ: CMS, slug, các tên bảng.
- Mục lục Word: trường `TOC \o "1-3"`. Dòng “MỤC LỤC” trỏ bookmark `_Toc247038532` nhưng bookmark này không có trong file, nên khi cập nhật trường sẽ ra `Error! Bookmark not defined.`

### Chương 1. Tổng quan

- 1.1 Lý do chọn đề tài: website doanh nghiệp đổi banner, giá, ảnh; CMS đứng giữa người soạn và trang khách; Atria đứng giữa CMS lớn và HTML chép tay.
- 1.1.1 Nhu cầu website động: liệt kê việc trên màn hình Atria (slug, khối, mẫu, xuất bản, tải ảnh).
- 1.1.2 Tầm quan trọng của CMS: người lập trình giữ mẫu, người quản trị nhập liệu, nhật ký mỗi lần sửa.
- 1.2.1 Website tĩnh và động: tệp HTML so với ghép trang lúc có người xem.
- 1.2.2 Các nhóm CMS: WordPress/Joomla/Drupal, Umbraco/Orchard, Strapi/Contentful, trang tĩnh kéo thả, rồi chọn .NET 9.
- 1.3.1 Bốn lựa chọn thiết kế: trang là dãy khối, tách mẫu khỏi dữ liệu, slug riêng, tách khách và người soạn.
- 1.3.2 Giải pháp Atria: một tiến trình ASP.NET Core, MVC và Razor Pages, cookie 7 ngày, PBKDF2, seed trang chủ và hai slug.
- 1.4 Mục tiêu: bốn việc (quản trị trang và khối, mẫu dùng lại, khách chỉ xem trang đã xuất bản, chạy PostgreSQL và có test).
- 1.5.1 Đối tượng: người phụ trách nội dung của “một đơn vị nhỏ”, và khách xem trang.
- 1.5.2 Phạm vi: website giới thiệu một đơn vị, bản thử có trang chủ, giới thiệu, liên hệ.
- 1.6 Phương pháp: phân tích, thiết kế, lập trình theo lát cắt, rồi kiểm lại mục 1.4.
- 1.7.1 Ý nghĩa thiết kế: bốn khái niệm trang, khối, mẫu, dữ liệu điền vào mẫu; tách chỗ ít đổi và chỗ hay đổi.
- 1.7.2 Ý nghĩa thực tiễn: quy trình tạo trang, gắn khối, xuất bản; thêm trang không thêm controller.
- 1.8 Bố cục: sáu chương, chương 6 là chương riêng.

### Chương 2. Cơ sở lý thuyết

- 2.1.1 Định nghĩa CMS: phần mềm tạo, sửa, sắp và công bố nội dung.
- 2.1.2 Tính năng CMS: Bảng 2.1, việc Atria đang làm và chưa làm.
- 2.1.3 Kiến trúc Atria: một tiến trình, một PostgreSQL.
- 2.2.1 MVC: kể HomeController, DynamicPageController, SitePagesController, ContentFragmentsController, AuthController, AccountController, AdminEntryController.
- 2.2.2 Razor Pages: chỉ thư mục Admin, màn soạn HTML thô.
- 2.2.3 Template và DataJson: chỗ trống `{{TITLE}}`, `{{BG_IMAGE}}`.
- 2.3.1 Thực thể: năm bảng SitePage, ContentFragment, CustomTemplate, User, ContentRevision.
- 2.3.2 Ràng buộc xóa: xóa trang thì xóa khối; xóa mẫu thì gỡ TemplateId.
- 2.3.3 EF Core và các mốc migration.
- 2.4.1 Cookie đăng nhập.
- 2.4.2 PBKDF2, SHA-256, muối 16 byte, 10.000 vòng.
- 2.4.3 Vai trò Admin và Editor: có cột Role, controller chỉ yêu cầu đã đăng nhập.
- 2.4.4 CSRF, lọc HTML, giới hạn ảnh và slug.
- 2.5.1 Hai khung: công khai và quản trị.
- 2.5.2 Sửa trên bản xem trước, mẫu Trống dùng Monaco.
- 2.6 Bảng công nghệ.

### Chương 3. Phân tích và thiết kế

- 3.1.1 Tác nhân: Khách và Quản trị. Bảng 3.1.
- 3.1.2 Phạm vi chức năng: Bảng 3.2, có cột “hiện chưa có”.
- 3.2.1 Yêu cầu chức năng YC01–YC19.
- 3.2.2 Yêu cầu phi chức năng NC01–NC10.
- 3.3.1 Sáu biểu đồ use case 3.1–3.6.
- 3.3.2 Đặc tả UC01–UC13, mỗi UC có mã yêu cầu liên quan.
- 3.3.3 Use case bổ sung theo bản đang chạy: UC12 nhật ký, UC13 tab Block.
- 3.4.1 Các tầng và Hình 3.7.
- 3.4.2 Thư mục chính.
- 3.4.3 Controller và dịch vụ kết xuất.
- 3.5.1 Sơ đồ lớp, Hình 3.8.
- 3.5.2 Từ điển User, SitePage, ContentFragment, CustomTemplate, ContentRevision.
- 3.6.1–3.6.8 Luồng định tuyến, đăng nhập, tạo trang, thêm khối, xem slug, tải ảnh, sắp khối, bốn biểu đồ hoạt động.
- 3.7.1 Danh sách màn hình MH01–MH14.
- 3.7.2 Bố cục hai khung.

### Chương 4. Kết quả triển khai

- 4.1.1 Máy phát triển: .NET 9, Visual Studio, chuỗi kết nối không đưa vào git.
- 4.1.2 Máy Ubuntu 24.04, địa chỉ 10.10.50.11, PostgreSQL 16, cổng 8088, mật khẩu seed Admin@12345.
- 4.1.3 Ba cách bật: script Windows, script Linux, Docker Compose.
- 4.2.1–4.2.3 Khung công khai, trang chủ, trang theo slug. Hình 4.2–4.4.
- 4.3 Đăng nhập. Hình 4.5.
- 4.4.1–4.4.4 Tổng quan, Trang và slug, khối của một trang, tab Block. Hình 4.6–4.9.
- 4.5.1–4.5.4 Sửa trên bản xem trước, 18 mẫu, mẫu Trống, tải ảnh. Hình 4.10, Bảng 4.2 và 4.3.
- 4.6.1–4.6.2 Nhật ký sửa và đổi mật khẩu. Hình 4.11 và 4.12.
- 4.7.1–4.7.3 Khớp địa chỉ, ghép mẫu, menu theo cờ xuất bản.
- 4.9 Quy mô mã và thư viện. Không có mục 4.8. Bảng quy mô và bảng thư viện đều đang caption “Bảng 4.5”; danh mục gọi bảng thư viện là Bảng 4.6.
- Chương 5 không nằm ở đây. Mục kiểm thử là chương riêng.

### Chương 5. Kiểm thử

- 5.1 Mục tiêu, phạm vi, hai môi trường (SQLite trong bộ nhớ cho test tự động, PostgreSQL cho giao diện).
- 5.2 Phương pháp.
- 5.3 `dotnet test`: 51 ca đạt, 0 lỗi, chia sáu lớp.
- 5.4 Giao diện: GD01–GD15. GD13 (kéo thả rồi đối chiếu DisplayOrder) ghi “Chưa thao tác”.
- 5.5 Việc an toàn: băm mật khẩu, gỡ script, chuỗi kết nối Production, CSRF, từ chối file ảnh.
- 5.6 Bảng tổng hợp. Hình 5.1 là nhật ký lúc kiểm thử.

### Chương 6 và tài liệu

- 6.1 Bảng 6.1 đối chiếu mục tiêu với kết quả, theo tên tính năng.
- 6.2 Hạn chế: chưa phân quyền theo vai trò, chưa hoàn tác, ảnh nằm trên đĩa máy chủ, chưa thư viện ảnh.
- 6.3 Hướng làm: gần (vai trò, hoàn tác, thư viện ảnh), trung (menu cha con, duyệt), xa (API chỉ đọc, nhiều ngôn ngữ).
- 6.4 Lời kết.
- Tài liệu tham khảo: 28 nguồn, đánh số [1]–[28]. Trong thân bài và trong bảng không có một lần trích [n] nào.

## 2. Chỗ vấn đề của doanh nghiệp bị thiếu hoặc nói chung

Điểm xuất phát hiện nay là “website giới thiệu phải sửa được”, rồi chuyển ngay sang cách Atria tổ chức trang và khối. Chưa có sợi P1, P2… để chương sau bám vào.

- 1.1 gọi “một doanh nghiệp” và “phòng kinh doanh”, không nói loại doanh nghiệp nhỏ nào (cửa hàng, phòng khám, studio, công ty dịch vụ vài đến vài chục người) và không có một việc trong ngày.
- Hậu quả chỉ còn “cập nhật chậm và dễ sót”, “lịch của trang web lệch với lịch của công việc”. Chưa nói tiền thuê người làm web, thông tin giá hoặc giờ làm còn sai trên trang đang mở.
- 1.1.1 sau câu mở đầu là danh sách chức năng Atria. Đây là mô tả sản phẩm, không còn là khó khăn của người phụ trách nội dung.
- 1.1.2 nói CMS “đã thành cách làm thông thường”. Câu này không gắn với một cửa hàng hay một phòng khám cụ thể.
- 1.2.2 chọn Atria vì “đồ án .NET” và vì “đọc được đường đi từ bảng ra trang”. Lý do đó là lý do của người viết báo cáo, không phải lý do chủ doanh nghiệp bỏ WordPress hay bỏ thuê ngoài.
- Cụm “cổng thông tin quy mô lớn” ở đoạn Umbraco, và “một kho nội dung phải nuôi nhiều kênh” ở đoạn headless, là cỡ việc mà đề tài này không làm. Đoạn so sánh cần viết lại từ việc một website giới thiệu một cơ sở.
- 1.3.1 đặt bài toán cho người thiết kế CMS (“đơn giản và linh hoạt”), không đặt bài toán cho người không có lập trình viên thường trực.
- 1.4 bốn mục tiêu là bốn nhóm chức năng. Không có mã mục tiêu, không chỉ ngược về một khó khăn đã nêu.
- 1.5 viết “một đơn vị nhỏ” một lần. Phạm vi không chốt: Atria cho website giới thiệu của doanh nghiệp nhỏ, một người soạn, một máy chủ nhỏ.
- Không có ví dụ kiểu: chủ phòng khám cần đổi giờ và bảng giá trước ngày khám ngoài giờ, mà phải chờ người làm web.

Bảng 1.1 so WordPress, Umbraco và Atria theo nền tảng và đơn vị nội dung. Bảng không nói chủ cửa hàng làm được việc gì trong buổi sáng nếu không có người lập trình.

## 3. Chỗ yêu cầu, mục tiêu, use case và kiểm thử chưa gắn với một vấn đề

Yêu cầu đã có mã YC và NC. Use case đã trỏ về YC. Kiểm thử trỏ về quy tắc kỹ thuật. Không có mã vấn đề ở đầu chuỗi, nên không truy được “việc này của doanh nghiệp được kiểm bằng ca nào”.

| Nhóm trong báo cáo | Đang nối với nhau | Thiếu |
| --- | --- | --- |
| Bốn ý ở 1.4 | Bảng 6.1 gọi lại bằng lời, không bằng mã M | Không có P phía trước |
| YC01–YC04 trang và slug | UC04, UC05, UC06, màn MH05–MH08 | Không có P. Ca GD09 chỉ mở danh sách, không ghi một lần tạo trang rồi mở slug mới |
| YC05–YC08, YC18 khối và thứ tự | UC07, UC08, UC13 | GD13 còn “Chưa thao tác”, nên đổi thứ tự chưa được đối chiếu với dữ liệu |
| YC09 tải ảnh | UC09 | GD14 chỉ ghi từ chối file sai. Chưa có ca ảnh hợp lệ hiện trên trang khách |
| YC10 mẫu Trống | UC10 | Không có ca giao diện mở Monaco rồi xem trang khách |
| YC11–YC13 khách xem và menu | UC11 | GD01–GD03, GD15. GD15 ghi tắt xuất bản thì không xem được |
| YC14–YC16 đăng nhập, mật khẩu | UC01–UC03 | GD05–GD08. Bốn ca tự động AuthenticationTests chỉ có trong lời chương 5 |
| YC17 nhật ký | UC12, MH14 | Hình 5.1. Không có ca tự động nào nằm trong repo hiện tại |
| YC19 làm sạch HTML | không có UC riêng | 26 ca HtmlGuardTests được kể trong chương 5 |
| NC01–NC10 | một phần ghi trong cột “yêu cầu liên quan” của UC | NC09, NC10 không có ca kiểm |

Bảng 6.1 đối chiếu “đã đạt” với tên tính năng. Cột trái không phải các vấn đề mở đầu, vì chương 1 chưa đặt mã vấn đề.

Hai yêu cầu đang được viết như việc đã xong, nhưng mã trên nhánh này không có chỗ tương ứng. Chi tiết ở mục 5.

- YC17, UC12, MH14, mục 4.6: nhật ký ContentRevision.
- YC19 và chương 5: làm sạch HTML bằng HtmlSanitizer.

## 4. Đoạn lặp giữa các chương

Cùng một việc được kể lại nhiều lần, mỗi lần thêm một chi tiết nhỏ.

- Trang là dãy khối, mẫu giữ bố cục, chữ và ảnh nằm trong dữ liệu: 1.1.1, 1.3.1, 2.2.3, 3.5, 4.5, 4.7.2.
- Mười tám mẫu và sửa trên bản xem trước: 1.1, 2.5.2, 4.5.1, 4.5.2.
- Khách chỉ xem trang đang xuất bản, menu lấy các trang đó: 1.1.1, 3.2, 4.7.3, 5.4.
- Cookie, PBKDF2, form `/Auth/Login`, cửa `/admin`: 1.3.2, 2.4, 4.3, 5.4.2.
- Xóa trang thì xóa khối, xóa mẫu thì bỏ liên kết: 1.6, 2.3.2, NC08, từ điển chương 3.
- PostgreSQL, cổng 8088, máy Ubuntu: tóm tắt, 1.4, 4.1.2, 6.1.
- “Nằm ở chương sau” hoặc “nằm ở mục …”: 1.1.1, 1.3.2, 1.6, 2.1. Nhiều đoạn chương 1 vì vậy chỉ là lời hẹn, chưa chứa tình huống.
- Vai trò Admin và Editor có cột nhưng chưa chặn nút: 2.4.3 nói trước, 6.2 nói lại thành hạn chế.
- Bảng 2.1 và Bảng 3.2 cùng liệt kê việc đã làm và chưa làm (hẹn giờ, hoàn tác, thư viện ảnh, menu cha con, nhiều tài khoản).

Chương 2 giải thích lại mô hình đã chọn ở chương 1. Chương 4 chụp lại đúng các màn mà chương 3 đã đặc tả. Khi viết lại, chương 2 nên giữ phần khái niệm và công nghệ. Chương 4 nên giữ màn hình và số liệu đang chạy. Phần “vì sao doanh nghiệp cần” chỉ nên ở chương 1.

## 5. Lệch giữa báo cáo và mã trên nhánh này

Đối chiếu thư mục `BravoWeb` ngày 2/12/2026. Báo cáo mô tả một bản đầy đủ hơn mã đang nằm trên nhánh.

Có trong mã, báo cáo nói đúng hướng:

- Controller: Home, DynamicPage, SitePages, ContentFragments, Auth, Account, AdminEntry, AdminDashboard. Thêm `CustomTemplatesApiController` và `DbSyncController`. Hai controller sau không có trong danh sách màn MH01–MH14.
- Bảng trong `AppDbContext`: Banner, ContentFragment, SitePage, CustomTemplate, User. Banner không được báo cáo dùng như bảng nghiệp vụ.
- Catalog trong `Program.cs`: 18 mẫu có tên, từ “Mở đầu” đến “Tính năng”. `blank.html` và Monaco nằm ở màn tạo khối, tách khỏi 18 mẫu này.
- Seed: tài khoản admin, năm khối trang chủ, slug `gioi-thieu` và `lien-he`.
- `SitePagesController`: tiêu đề, slug, MetaTitle, MetaDescription, IsPublished.
- `ContentFragmentsController.Reorder` và khối mới nhận `DisplayOrder = 0`.
- `UploadImage`, giới hạn 5MB.
- `TemplateRenderer` thay `{{KHOA}}` bằng DataJson, chỗ trống còn lại bị xóa.
- `CssScoper` có file dịch vụ.
- `AuthenticationService` băm PBKDF2. `IsAdmin` có hàm, controller quản trị chỉ gắn `[Authorize]`.
- Menu quản trị trong `_AdminLayout.cshtml`: Tổng quan, Trang và slug, Tài khoản, Xem website, Đăng xuất. Không có mục Block, không có mục Nhật ký sửa.

Báo cáo khẳng định, mã nhánh này không thấy:

- Bảng `ContentRevision`, màn `/ContentLog`, YC17, UC12, MH14, Hình 4.11, Hình 5.1.
- Thư viện HtmlSanitizer. `BravoWeb.csproj` không khai báo gói này. `TemplateRenderer` không gỡ script.
- Dự án test xUnit, 51 ca, các lớp AuthenticationTests, ContentRevisionTests, CssScoperTests, DatabaseConfigurationTests, HtmlGuardTests, TemplateRendererTests.
- Tab Block tại `/ContentFragments/All` (YC18, UC13, MH13).
- File Docker Compose. Trong cây mã không có `docker-compose` hay `Dockerfile`.
- Năm bảng nghiệp vụ như mục 2.3.1. Đếm trong context là bốn bảng báo cáo có kể (thiếu ContentRevision) cộng thêm Banner.

Vì vậy bước 1 chưa được gán “nhật ký sửa” hay “làm sạch HTML” vào một vấn đề P, trừ khi xác nhận các phần đó nằm ở bản mã khác và sẽ được đưa lại vào nhánh này.

Lệch nhỏ trong chính file Word:

- Bìa dạng bảng ghi mã sinh viên `2012865`. Lời cam đoan và dòng bìa đoạn văn ghi `22012865`.
- Mục 4.8 bị nhảy số.
- Hai caption liên tiếp đều là “Bảng 4.5”.
- 28 nguồn ở cuối sách không được gọi bằng số trong bài.

## 6. Việc dừng ở bước này

Chưa viết lại chương nào. Bước 1, khi được duyệt, sẽ lập 4 đến 6 vấn đề của doanh nghiệp nhỏ và bảng truy vết P, yêu cầu, mục tiêu, use case, ca kiểm thử. Bảng đó chỉ nhận chức năng đang có trong mã, trừ khi phần nhật ký, lọc HTML, bộ test và tab Block được xác nhận là thuộc sản phẩm.
