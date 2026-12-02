# Audit mục 3.3 — chờ duyệt trước khi viết

Nguồn đối chiếu: `atria_bd30.docx` (bản tải lên, không sửa), mã trên nhánh hiện tại, mục 2.3 / 2.4 / 2.6 của báo cáo mẫu (chỉ lấy logic trình bày).

Bản làm việc, nội dung còn y nguyên bản tải lên:

`Docs/Bao-cao-Atria-ban-moi.docx`

Các file báo cáo cũ trong repo và file tải lên không bị ghi đè.

## Việc cần chốt trước Bước 1

1. Tác nhân khu soạn. Mã và mục 2.4.3, 3.1.1 của báo cáo đang dùng một tác nhân Quản trị cho cả Admin và Editor: mọi controller quản trị chỉ có `[Authorize]`, `IsAdmin` và `HasRole` không được controller gọi. Sơ đồ use case vừa vẽ trên nhánh (`usecase-tong-quat.puml`, `usecase-phan-ra-bien-tap.puml`, `usecase-phan-ra-quan-tri.puml`) lại tách Biên tập và Quản trị. Đề xuất cho bản mới: một tác nhân Quản trị, làn bơi ghi "Quản trị". Đăng nhập, đổi mật khẩu, trang, khối, mẫu, ảnh đều thuộc tác nhân này.
2. UC08. Một hình không đủ chỗ cho sửa khối, xóa khối và đổi thứ tự trong giới hạn 6–12 hành động và 2–4 hình thoi. Đề xuất ba hình trong 3.3.3.
3. UC10 và nhánh mẫu Trống của UC07. Đề xuất UC07 có một hình thoi "Mẫu có chỗ {{KEY}}?"; nhánh Không dừng ở câu dẫn sang UC10. UC10 vẽ riêng đường Monaco và lưu khối không có TemplateId.
4. UC02. Không vẽ hình. Một câu trong đặc tả UC01: đăng xuất xóa cookie và về trang chủ (`AuthController.Logout`). Không gắn nhánh đăng xuất vào hình đăng nhập.
5. Trang chủ trong UC11. Hình chỉ vẽ xem theo slug. Trang chủ (`HomeController.Index`, khối `PageId` null) được một câu trong đặc tả, cùng cách ghép khối, không có hình riêng.
6. Biểu đồ hoạt động khớp đường dẫn (Hình 3.9, mục 3.6.1). Đây không phải use case. Đề xuất giữ nó ở 3.6.1. Các hình hoạt động của use case ở 3.6.8 chuyển sang 3.3.2 và 3.3.3. 3.6 còn lại là biểu đồ tuần tự, kể cả luồng sắp xếp khối hiện chưa có caption hình.

Nếu năm mục đầu được duyệt như đề xuất, Bước 1 vẽ đúng các file ở mục (a).

## (a) Biểu đồ hoạt động đề xuất

Làn trái là tác nhân, làn phải là "Hệ thống". Nhánh trả form dùng `repeat`. Mỗi hình thoi dưới đây là một hàng của bảng rẽ nhánh, cùng thứ tự.

### Đầy đủ đặc tả, bảng rẽ nhánh và hình — mục 3.3.2

| Mã | Tên hình | File | Nguồn | Hình thoi |
| --- | --- | --- | --- | --- |
| UC01 | Đăng nhập | `Docs/diagrams/hoat-dong-dang-nhap.puml` | `AuthController.Login`, `UserAuthenticationService.AuthenticateAsync` | 1. Đã có phiên? Có: vào tổng quan. Không: hiện form `/Auth/Login`. 2. Tài khoản đang bật và mật khẩu đúng? Không: trả form, dòng "Invalid username or password" (trống, sai, hoặc `IsActive` = false cùng một câu). Có: ghi `LastLoginAt`, phát cookie kèm vai trò, hạn 7 ngày, `IsPersistent` theo ô ghi nhớ. 3. `returnUrl` là địa chỉ nội bộ? Có: mở đúng địa chỉ đó. Không: mở tổng quan. |
| UC04 | Tạo trang | `Docs/diagrams/hoat-dong-tao-trang.puml` | `SitePagesController.Create`, bảng `SitePages` | 1. Đã nhập tiêu đề? Không: trả form, thông báo bắt buộc của cột Title. 2. Slug sau khi cắt trắng, chữ thường, đổi dấu cách thành gạch ngang còn ký tự? Không: "Slug is required." 3. Slug khác `admin` và `auth`? Không: "Slug này dành cho cổng quản trị." 4. Slug chưa có ở trang khác? Không: "A page with this slug already exists." Có: ghi `CreatedAt`, `CreatedById`, về danh sách trang. |
| UC07 | Thêm khối theo mẫu | `Docs/diagrams/hoat-dong-them-khoi.puml` | `Views/ContentFragments/Create.cshtml`, `ContentFragmentsController.Create`, `CustomTemplatesApiController`, catalog trong `Program.cs` | 1. Mẫu có chỗ `{{KEY}}`? Có: bản xem trước, `DataJson`, `TemplateId`. Không: chuyển sang UC10, chưa ghi khối. 2. Đã nhập tên khối? Không: trả form. Có: khối mới `DisplayOrder` = 0, các khối cùng trang tăng 1, về danh sách khối. |
| UC09 | Tải ảnh | `Docs/diagrams/hoat-dong-tai-anh.puml` | `ContentFragmentsController.UploadImage`, `wwwroot/js/block-editor.js` | 1. Đã chọn file và file không rỗng? Không: HTTP 400, `{ error: "Chưa chọn ảnh." }`. 2. Đuôi là jpg, jpeg, png, webp, gif? Không: HTTP 400, `{ error: "Chỉ nhận JPG, PNG, WEBP, GIF." }`. 3. Dung lượng không quá 5MB? Không: `[RequestSizeLimit]` chặn trước action, không ghi file; trình duyệt hiện "Không tải được ảnh. Dùng JPG, PNG, WEBP hoặc GIF, tối đa 5MB." Có: ghi `wwwroot/uploads` với tên GUID, HTTP 200, `{ url: "/uploads/..." }`. Đường dẫn vào `DataJson` chỉ khi lưu khối. |
| UC11 | Khách xem trang theo slug | `Docs/diagrams/hoat-dong-xem-slug.puml` | `DynamicPageController.Show`, `TemplateRenderer`, `_RenderFragments.cshtml` | 1. Slug có nội dung và khác `admin`? Không: không tìm thấy. 2. Có `SitePage` đúng slug chữ thường và `IsPublished`? Không: không tìm thấy. Trang không có và trang đang tắt xuất bản cùng một kết quả. 3. Trang có khối? Không: câu "Trang này chưa có nội dung.", vẫn có đầu trang và chân trang. Có: khối có `TemplateId` thì `TemplateRenderer` điền `DataJson`; khối không có mẫu thì dùng `HtmlContent`. CSS qua `CssScoper`. |

### Chỉ hình, câu dẫn và ba gạch đầu dòng — mục 3.3.3

| Mã | Tên hình | File | Nguồn | Hình thoi |
| --- | --- | --- | --- | --- |
| UC03 | Đổi mật khẩu | `Docs/diagrams/hoat-dong-doi-mat-khau.puml` | `AccountController.ChangePassword`, `UserAuthenticationService.UpdatePasswordAsync` | 1. Đủ mật khẩu hiện tại, mật khẩu mới từ 8 ký tự, hai lần nhập khớp? Không: trả form, "Nhập mật khẩu hiện tại.", "Nhập mật khẩu mới.", "Mật khẩu mới cần ít nhất 8 ký tự.", "Hai lần nhập mật khẩu mới chưa khớp." 2. Cookie còn mã người dùng? Không: về `/Auth/Login`. 3. Mật khẩu hiện tại đúng? Không: "Mật khẩu hiện tại không đúng.", hash cũ giữ nguyên. Có: băm lại, thông báo "Đã đổi mật khẩu.", ở lại trang Tài khoản, phiên còn. |
| UC05 | Sửa trang | `Docs/diagrams/hoat-dong-sua-trang.puml` | `SitePagesController.Edit` | 1. Tìm thấy trang theo id? Không: không tìm thấy. 2. Tiêu đề có, slug sau chuẩn hóa còn ký tự, khác `admin` và `auth`? Không: trả form với cùng câu của UC04. 3. Slug không trùng trang khác? Slug của chính trang đang sửa được giữ. Không: "A page with this slug already exists." Có: ghi Title, Slug, MetaTitle, MetaDescription, IsPublished, UpdatedAt, UpdatedById, về danh sách. |
| UC06 | Xóa trang | `Docs/diagrams/hoat-dong-xoa-trang.puml` | `SitePagesController.Delete`, `DeleteConfirmed`; khóa ngoại cascade ở `AppDbContext` | 1. Tìm thấy trang? Không: không tìm thấy. 2. Bấm Xóa trên trang xác nhận? Không (nút Hủy): về danh sách, không xóa. Có: xóa `SitePage`, khối của trang xóa theo, về danh sách. Dòng Trang chủ trên danh sách là hàng cố định của view, không có nút Xóa. |
| UC08a | Sửa khối | `Docs/diagrams/hoat-dong-sua-khoi.puml` | `ContentFragmentsController.Edit`, `Views/ContentFragments/Edit.cshtml` | 1. Tìm thấy khối? Không: không tìm thấy. 2. Khối đang gắn mẫu? Có: sửa trên bản xem trước, ghi `DataJson`, giữ `DisplayOrder` và `PageId`. Không: sửa trên Monaco, ghi HTML, CSS, JavaScript. 3. Đã nhập tên? Không: ở lại màn sửa. |
| UC08b | Xóa khối | `Docs/diagrams/hoat-dong-xoa-khoi.puml` | `ContentFragmentsController.DeleteConfirmed`, `NormalizeOrderAsync` | 1. Tìm thấy khối? Không: không tìm thấy. 2. Bấm Xóa? Không: về danh sách khối. Có: xóa khối, đánh lại `DisplayOrder` từ 0. |
| UC08c | Đổi thứ tự khối | `Docs/diagrams/hoat-dong-doi-thu-tu.puml` | `ContentFragmentsController.Reorder` | 1. Danh sách id gửi lên có phần tử? Không: HTTP 400. Có: gán `DisplayOrder` theo vị trí trong danh sách, HTTP 200. |
| UC10 | Soạn HTML thô | `Docs/diagrams/hoat-dong-soan-html.puml` | nhánh mẫu Trống trong `Create.cshtml` (`templates.json` chỉ có id `blank`), `ContentFragmentsController.Create` | 1. Chọn mẫu Trống hoặc mẫu không có `{{KEY}}`? Có: Monaco ba vùng HTML, CSS, JavaScript, `TemplateId` để trống. 2. Đã nhập tên và HTML? Không: trả form. Có: lưu khối như UC07, `DisplayOrder` = 0. |

UC02 không có file.

Catalog 18 mẫu nằm trong `Program.cs` (Mở đầu, Giới thiệu, Con số, Dịch vụ, Lý do chọn, Quy trình, Đội ngũ, Khách hàng nói, Logo đối tác, Bảng giá, Dự án, Câu hỏi, Kêu gọi, Liên hệ, Thư viện ảnh, Tin tức, Giá trị, Tính năng). Màn tạo khối lấy các mẫu này qua `/api/custom-templates`. Mẫu Trống lấy từ `wwwroot/templates/templates.json`.

## (b) Chỗ báo cáo và mã không khớp

Chưa sửa trong bản mới. Cần quyết định trước khi viết 3.3, vì viết theo mã sẽ lệch các mục này.

1. Phân quyền. Mục 2.4.3 và 3.1.1: Admin và Editor cùng tạo trang, sửa khối, xóa; thanh quản trị chỉ hiện vai trò. Kết luận, bảng K.1: quản trị thêm được tài khoản, đặt lại mật khẩu tài khoản quyền thấp hơn, quên mật khẩu qua email, đã có phân quyền. Mã: không có màn tạo tài khoản, không có quên mật khẩu, không có gửi email. `CreateUserAsync` chỉ được gọi lúc seed trong `Program.cs`. `AccessDenied` có route, không có chỗ kiểm tra vai trò để đi tới đó.
2. YC17, UC12, MH14, `/ContentLog`. Bảng 3.3 và bảng 3.26 ghi xem nhật ký. Không có lớp `ContentRevision`, không có controller nhật ký. Mục 4 và đoạn hạn chế lại viết chưa có nhật ký từng lần sửa. Bảng K.2 ghi "Nhật ký chỉ để xem trường đã đổi." Ba chỗ này nói ba mức khác nhau.
3. YC18, MH13, `/ContentFragments/All`. Bảng 3.3 và bảng 3.26 ghi tab gom mọi khối, kéo trong cùng một trang. `ContentFragmentsController` không có action `All`. Thanh quản trị không có mục đó. Link Block nằm trên từng dòng trang.
4. YC19, bảng 2.2, hậu điều kiện UC10. Bảng 2.2 ghi HtmlSanitizer. UC10 viết vừa "làm sạch HTML rồi mới đưa ra trang" vừa "HTML thô chưa được làm sạch". Mục 2.4.4 ghi HTML lưu và trả như đã gõ. `BravoWeb.csproj` không có gói HtmlSanitizer. `TemplateRenderer` chỉ thay `{{KHOA}}` và xóa khóa còn sót. `_RenderFragments.cshtml` đưa HTML và JavaScript ra bằng `Html.Raw`. Mục 3.6.5 viết JavaScript được thoát chuỗi đóng thẻ script; mã không làm bước đó.
5. Thứ tự menu. YC13, bảng 3.2, UC11 và bảng 3.27 (MH05) viết kéo trang để đổi thứ tự menu, năm dòng đầu trên thanh. `SitePage` không có `DisplayOrder`. `SitePagesController.Index` và `SiteNavViewComponent` sắp theo `Title`. View danh sách trang không có kéo thả.
6. Slug `gioi-thieu`. Đoạn NC05 viết form bỏ qua slug và mã giữ slug cũ. `SitePagesController.Edit` lưu slug mới nếu hợp lệ, không có nhánh riêng cho slug này.
7. Đăng xuất và CSRF. NC04 viết token đăng xuất được kiểm khi gửi form. Form trong `_AdminLayout.cshtml` có token. `AuthController.Logout` không gắn `ValidateAntiForgeryToken`, và nhận cả GET lẫn POST.
8. Bảng 2.2 và bảng kết quả kiểm thử. Docker, Docker Compose, cổng 8088, HtmlSanitizer, xUnit 51 ca. Cây mã không có `Dockerfile`, `docker-compose` và không có dự án test. `PLAN.md` mới là bản dự kiến.
9. Sơ đồ use case trên nhánh `cursor/so-do-tuan-tu-8b6f` tách Biên tập với Quản trị. Mã và mục 3.1.1 không tách. Bản mới chưa nhúng các hình này.

Thông báo lỗi giữ nguyên chữ trong mã, kể cả câu tiếng Anh của đăng nhập và của slug.

## (c) Mục 3.3 hiện tại so với logic mẫu

Mẫu: một đoạn tác nhân, mỗi hình use case một đoạn nêu thành phần và một quy tắc, đặc tả có bảng luồng theo cột người thực hiện, câu dẫn hình, ba gạch đầu dòng, bảng điểm rẽ nhánh, rồi hình hoạt động. Việc đơn giản chỉ có hình. Cuối chương có bảng nhóm chức năng.

Bản Atria hiện tại:

- 3.1.1 là bảng có cột "Việc không làm". Mẫu dùng một đoạn và mỗi tác nhân một gạch đầu dòng về việc làm được. Atria không có hệ thống bên ngoài kiểu cổng thanh toán; PostgreSQL nằm trong hệ thống, không vẽ thành tác nhân.
- 3.3.1 có sáu caption (Hình 3.1 đến Hình 3.6) và mỗi hình một câu ngắn. Chưa có câu dạng "Hình X trình bày…, use case A bao gồm (include) B, C", cũng chưa có quy tắc đặc trưng đi kèm từng hình phân rã. Đoạn Hình 3.2 viết khách chỉ có hai việc, trong khi UC11 gồm trang chủ, slug và menu.
- 3.3.2 có UC01–UC11 theo bảng hai cột Mục | Nội dung. Chưa có cột STT | Thực hiện bởi | Hành động, chưa có mã luồng 3a, 4a, chưa có câu dẫn hình hoạt động, ba gạch đầu dòng và bảng điểm rẽ nhánh.
- Chưa có 3.3.3 cho use case đơn giản và chưa có 3.3.4 bảng nhóm — tác nhân — use case — mục đặc tả.
- Hình hoạt động đăng nhập, tạo trang, thêm khối, đổi mật khẩu nằm ở 3.6.8 (Hình 3.16–3.19), tách khỏi bảng đặc tả. Danh mục hình nhảy từ Hình 3.14 sang Hình 3.16. Bảng nhảy từ 3.15 sang 3.18, và từ 3.24 sang 3.26.
- 3.6.7 mô tả sắp xếp khối nhưng không có caption hình tuần tự. File `Docs/diagrams/luong-sap-xep-khoi.puml` đã có, chưa gắn vào báo cáo.
- Cùng một việc bị kể lại ở 3.3.2 và 3.6 (đăng nhập, tạo trang, thêm khối, xem slug, tải ảnh, đổi mật khẩu). Khi chuyển hình, 3.6 chỉ giữ một câu dẫn sang mục đặc tả.

Đề xuất số mục sau khi được duyệt, chỉ trong bản `Docs/Bao-cao-Atria-ban-moi.docx`:

- 3.1.1 giữ vị trí, đổi sang đoạn và gạch đầu dòng theo logic mẫu. Bảng 3.1 được thay bằng đoạn đó, rồi đánh lại số bảng phía sau.
- 3.3.1 dẫn Hình use case tổng quát, theo tác nhân, và phân rã. Tên use case giữ đúng UC01–UC11.
- 3.3.2: UC01, UC04, UC07, UC09, UC11.
- 3.3.3: UC03, UC05, UC06, UC08 (ba hình), UC10. UC02 nằm trong đoạn UC01.
- 3.3.4: một bảng nhóm chức năng, cột Nhóm, Chức năng, Tác nhân, Nội dung tương ứng. Nhóm bám bảng 3.2: Trang, Khối, Mẫu, Ảnh, Menu, Tài khoản, Xem công khai.
- 3.6.8 bỏ. Số hình và số bảng được đánh lại liên tục, kể cả mục lục và danh mục.

Chưa viết câu nào vào file docx. Chưa vẽ file `hoat-dong-*.puml`.
