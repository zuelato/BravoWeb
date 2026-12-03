# Audit mục 3.3 — đối chiếu lại với master

Mã nguồn sự thật: `origin/master`, commit `b028e5f` ("Let an admin save the mail server that sends OTP codes."), đứng sau `64a0b2a` (mã OTP của Quản trị được xác nhận trước khi nhập mật khẩu mới). Nhánh làm việc `cursor/ban-bao-cao-moi-8b6f` chưa chứa hai commit này. Bản làm việc là `Docs/Bao-cao-Atria-ban-moi.docx`.

Đặt lại mật khẩu Biên tập trên màn hình đi theo thứ tự: gửi mã về email Quản trị, nhập mã, rồi nhập mật khẩu mới. Quản trị lưu máy chủ thư trên cùng màn Tài khoản. Ô mật khẩu để trống thì mật khẩu đã lưu được giữ. Bộ mã đếm được 218 ca. 214 ca đã chạy trước hai commit này. Bốn ca mới chưa chạy lại. Mục 4.9 đến 4.13 đã viết theo việc đó. Hình 3.11 còn xếp ô mật khẩu trước ô mã.

Bản audit trước đọc mã của nhánh làm việc. Phần dưới thay bản đó. Mục 3.3 đã được viết vào `Docs/Bao-cao-Atria-ban-moi.docx`. Danh sách UC12–UC16 đã được duyệt.

## Việc cần chốt trước Bước 1

1. Hai tác nhân khu soạn, theo đúng chỗ mã kiểm tra vai trò.
   - Biên tập và Quản trị cùng làm: đăng nhập, đăng xuất, đổi mật khẩu của chính mình, trang, khối, mẫu, ảnh, kéo thứ tự trang và kéo thứ tự khối. `SitePagesController` và `ContentFragmentsController` chỉ có `[Authorize]`.
   - Chỉ Quản trị: xem `/ContentLog`, tạo tài khoản, đặt lại mật khẩu của Biên tập. Ba action tạo và đặt lại mật khẩu trên `AccountController` gắn `[Authorize(Roles = "Admin")]`. `ContentLogController` gắn cùng attribute.
   - Quên mật khẩu qua email là việc của tài khoản đang bật, kể cả Quản trị. Mã OTP gửi tới email của chính người đó. Quản trị không đặt lại mật khẩu của Quản trị khác; mã trả về "Không đặt lại mật khẩu của quản trị viên khác. Người đó dùng quên mật khẩu với email của chính họ."
   - Sơ đồ use case đang có trên nhánh sơ đồ tách sai việc: trang cho Quản trị và khối cho Biên tập. Master không tách theo hướng đó.
2. UC08 vẫn nên là ba hình: sửa khối, xóa khối, đổi thứ tự. Màn `/ContentFragments/All` đã có. Kéo chỉ trong cùng một nhóm trang vì script so `parentElement`.
3. UC07 giữ hình thoi "Mẫu có chỗ {{KEY}}?". Nhánh mẫu Trống sang UC10. Khi lưu, `Clean` gọi `HtmlGuard` trước `SaveChanges`. Đây là một hành động, không phải hình thoi, vì request không bị từ chối khi HTML bị gỡ thẻ.
4. UC02 không có hình. Một câu trong UC01. `Logout` vẫn nhận GET và POST, form có token, action không gắn `ValidateAntiForgeryToken`.
5. UC11 chỉ vẽ xem theo slug. Trang chủ một câu trong đặc tả.
6. Hình 3.9 khớp đường dẫn giữ ở 3.6.1. Hình hoạt động use case rời 3.6.8.
7. Thêm các luồng master đã có, mã tạm để khỏi đè UC01–UC11:
   - UC12 Xem nhật ký, mục 3.3.3, chỉ Quản trị.
   - UC13 Tạo tài khoản, mục 3.3.2, chỉ Quản trị.
   - UC14 Quên mật khẩu, mục 3.3.2.
   - UC15 Quản trị đặt lại mật khẩu Biên tập, mục 3.3.2.
   - UC16 Đổi thứ tự trang, mục 3.3.3. Menu công khai lấy trang xuất bản theo `DisplayOrder`, năm mục đầu trên thanh (`SiteNavViewComponent.BarLimit = 5`), mục sau trong Thêm.

## (a) Biểu đồ hoạt động theo master

Làn trái là tác nhân của use case, làn phải là "Hệ thống". Nhánh trả form dùng `repeat`.

### 3.3.2 — đặc tả, bảng rẽ nhánh, hình

| Mã | Hình | File | Nguồn trên master | Hình thoi |
| --- | --- | --- | --- | --- |
| UC01 | Đăng nhập | `hoat-dong-dang-nhap.puml` | `AuthController.Login`, `AuthenticateAsync` | 1. Đã có phiên? Có: tổng quan. Không: form `/Auth/Login`. 2. Tài khoản đang bật và mật khẩu đúng? Không: "Invalid username or password". Có: `LastLoginAt`, cookie kèm vai trò, 7 ngày, ô ghi nhớ. 3. `returnUrl` nội bộ? Có: mở địa chỉ đó. Không: tổng quan. |
| UC04 | Tạo trang | `hoat-dong-tao-trang.puml` | `SitePagesController.Create` | 1. Đã nhập tiêu đề? 2. Slug sau chuẩn hóa còn ký tự? Không: "Slug is required." 3. Khác `admin` và `auth`? Không: "Slug này dành cho cổng quản trị." 4. Chưa trùng? Không: "A page with this slug already exists." Có: `DisplayOrder` đưa cuối, ghi người tạo, ghi nhật ký "Tạo", xếp lại thứ tự, về danh sách. |
| UC07 | Thêm khối theo mẫu | `hoat-dong-them-khoi.puml` | `Create.cshtml`, `ContentFragmentsController.Create`, catalog `Program.cs` | 1. Mẫu có `{{KEY}}`? Có: bản xem trước, `DataJson`, `TemplateId`. Không: sang UC10. 2. Đã nhập tên? Có: `HtmlGuard` làm sạch HTML, CSS và `DataJson`, khối mới đứng đầu, ghi nhật ký "Tạo". |
| UC09 | Tải ảnh | `hoat-dong-tai-anh.puml` | `UploadImage`, `block-editor.js` | 1. Đã chọn file? Không: HTTP 400 "Chưa chọn ảnh." 2. Đuôi jpg, jpeg, png, webp, gif? Không: HTTP 400 "Chỉ nhận JPG, PNG, WEBP, GIF." 3. Không quá 5MB? Không: `RequestSizeLimit` chặn, alert "Không tải được ảnh... tối đa 5MB." Có: file GUID trong `wwwroot/uploads`, `{ url }`. |
| UC11 | Xem theo slug | `hoat-dong-xem-slug.puml` | `DynamicPageController.Show`, `TemplateRenderer`, `_RenderFragments.cshtml` | 1. Slug có nội dung và khác `admin`? Không: không tìm thấy. 2. Đúng slug chữ thường và đang xuất bản? Không: không tìm thấy. 3. Có khối? Không: "Trang này chưa có nội dung." Có: mẫu thì `TemplateRenderer`, không mẫu thì `HtmlGuard.SanitizeHtml`. CSS qua `CssScoper`. |
| UC13 | Tạo tài khoản | `hoat-dong-tao-tai-khoan.puml` | `AccountController.Create`, `CreateUserAsync` | 1. Người đang đăng nhập là Admin? Không: từ chối quyền. 2. Tên, email, mật khẩu từ 8 ký tự, nhập lại khớp, quyền là Admin hoặc Editor? Không: trả form với câu tiếng Việt của view hoặc "Chỉ được chọn Quản trị viên hoặc Biên tập viên." 3. Tên và email chưa có? Không: "Tên đăng nhập đã được dùng." hoặc "Email đã được dùng." Có: tạo `IsActive`, thông báo "Đã tạo tài khoản {tên}." |
| UC14 | Quên mật khẩu | `hoat-dong-quen-mat-khau.puml` | `AuthController.ForgotPassword`, `ResetPassword`, `PasswordResetService` | 1. Email đúng định dạng? Không: "Nhập email." hoặc "Email không hợp lệ." 2. Gửi được thư? Không có SMTP: "Chưa cấu hình SMTP...". Gửi lỗi: "Không gửi được email...". Email không có hoặc đang khóa: vẫn trả câu "Nếu email có trong hệ thống, mã OTP 6 số đã được gửi." và không gửi thư. Có tài khoản đang bật và gửi được: cùng câu đó, chuyển trang nhập mã. 3. Mã 6 số còn hạn và khớp? Hết hạn: "Mã OTP đã hết hạn." Sai: "Mã OTP không đúng."; sai 5 lần thì xóa mã. 4. Mật khẩu mới từ 8 ký tự và hai lần khớp? Có: đổi hash, "Đã đặt lại mật khẩu. Đăng nhập bằng mật khẩu mới." Mã sống 10 phút. |
| UC15 | Đặt lại mật khẩu Biên tập | `hoat-dong-dat-lai-mat-khau.puml` | `RequestReset`, `ConfirmReset` | 1. Người thao tác là Admin đang bật? Không: "Chỉ quản trị viên mới đặt lại mật khẩu tài khoản khác." 2. Tài khoản đích là Biên tập đang bật, không phải chính mình? Không: "Không đặt lại mật khẩu của quản trị viên khác..." hoặc "Tài khoản này đang bị khóa." hoặc "Không tìm thấy tài khoản." 3. Mật khẩu mới từ 8 ký tự và nhập lại khớp? Có: OTP gửi tới email của Quản trị, không gửi tới Biên tập. 4. OTP đúng và còn hạn? Có: ghi hash đã chờ, "Đã đặt lại mật khẩu. Mật khẩu mới không được hiển thị lại." |

### 3.3.3 — hình, câu dẫn, ba gạch đầu dòng

| Mã | Hình | File | Hình thoi |
| --- | --- | --- | --- |
| UC03 | Đổi mật khẩu của chính mình | `hoat-dong-doi-mat-khau.puml` | 1. Đủ mật khẩu hiện tại, mật khẩu mới từ 8 ký tự, hai lần khớp? 2. Cookie còn mã người dùng? Không: `/Auth/Login`. 3. Mật khẩu hiện tại đúng? Không: "Mật khẩu hiện tại không đúng." Có: "Đã đổi mật khẩu.", phiên còn. |
| UC05 | Sửa trang | `hoat-dong-sua-trang.puml` | 1. Tìm thấy trang? 2. Tiêu đề có, slug hợp lệ? Trang `gioi-thieu` giữ slug cũ, không lấy slug gõ trên form. 3. Slug không trùng trang khác? Có: ghi cột, nếu đổi cờ xuất bản thì đẩy `DisplayOrder` xuống cuối, ghi nhật ký "Sửa", xếp lại thứ tự. |
| UC06 | Xóa trang | `hoat-dong-xoa-trang.puml` | 1. Tìm thấy trang? 2. Không phải `gioi-thieu`? Nếu là trang Giới thiệu: "Không thể xóa trang Giới thiệu.", về danh sách. 3. Bấm Xóa? Có: xóa trang, khối xóa theo cascade, ghi nhật ký "Xóa". Hủy: về danh sách. |
| UC08a | Sửa khối | `hoat-dong-sua-khoi.puml` | 1. Tìm thấy khối? 2. Đang gắn mẫu? Có: bản xem trước và `DataJson`. Không: màn soạn mẫu mới. 3. Đã nhập tên? Có: làm sạch rồi ghi, giữ `DisplayOrder` và `PageId`, nhật ký "Sửa". |
| UC08b | Xóa khối | `hoat-dong-xoa-khoi.puml` | 1. Tìm thấy khối? 2. Bấm Xóa? Có: xóa, đánh lại `DisplayOrder` từ 0, nhật ký. |
| UC08c | Đổi thứ tự khối | `hoat-dong-doi-thu-tu.puml` | 1. Danh sách id có phần tử? Không: HTTP 400. Có: gán `DisplayOrder`, HTTP 200, "Đã lưu thứ tự." Nếu thứ tự đổi thì ghi nhật ký "Đổi thứ tự". |
| UC10 | Soạn mẫu mới | `hoat-dong-soan-mau.puml` | 1. Mẫu không có chỗ trống sẵn? Có: màn soạn mẫu mới. Không: bản xem trước. 2. Đã nhập tên khối? Có: làm sạch rồi lưu như UC07. Báo cáo không kể Monaco, HTML, CSS hay JavaScript. |
| UC12 | Xem nhật ký | `hoat-dong-nhat-ky.puml` | 1. Vai trò Admin? Không: trang từ chối quyền. 2. Có bản ghi? Lấy tối đa 400 dòng mới nhất, nhóm theo trang, slug, khối. Mỗi dòng có hành động, người làm, thời điểm, trường trước và sau. Không có nút hoàn tác. |
| UC16 | Đổi thứ tự trang | `hoat-dong-sap-xep-trang.puml` | 1. Danh sách id có phần tử? Không: HTTP 400. 2. Thứ tự trang đang xuất bản có đổi? Có: ghi `DisplayOrder`, trang tắt xuất bản xếp sau, ghi nhật ký "Đổi thứ tự" trên "Trang và slug". Menu lấy đúng thứ tự này, năm mục đầu trên thanh. |

UC02 không có file.

## (b) Chỗ đã khớp và chỗ còn lệch

Đã có trên master, audit trước ghi là chưa có:

- Phân quyền ở nhật ký, tạo tài khoản và đặt lại mật khẩu người khác. Kết luận trong báo cáo nói các việc này là đúng với master.
- YC17, UC12, MH14, `/ContentLog`, bảng `ContentRevisions`. Nhật ký đạt yêu cầu: mỗi lần sửa là một dòng mới, màn hình liệt kê trong 400 dòng mới nhất. Hạn chế không còn lấy nhật ký làm thiếu sót.
- YC18, MH13, `/ContentFragments/All`, mục Block trên thanh. Kéo trong cùng một trang.
- YC19 và `HtmlGuard` bọc `HtmlSanitizer`. Làm sạch khi lưu khối, khi lưu mẫu, và khi khách xem. `TemplateRenderer` mã hóa chữ điền vào `{{KHOA}}` và chặn URL `javascript:`.
- Menu theo `DisplayOrder`. Danh sách trang kéo được. Năm dòng xuất bản đầu ghi "Trên thanh", dòng sau ghi "Trong Thêm".
- Slug `gioi-thieu` bị giữ khi sửa và không xóa được. `SitePage.AboutSlug`.
- `Dockerfile` và `docker-compose.yml` có trên master. Báo cáo không ghi cổng và không ghi hệ điều hành. Dự án `BravoWeb.Tests` có mặt. Bộ test trong bài là 214 ca, đã chạy xong.

Đã chốt và đã sửa trong `Docs/Bao-cao-Atria-ban-moi.docx`:

1. Nhật ký đạt yêu cầu. Đã bỏ câu "chưa có nhật ký" khỏi mục hạn chế. Dòng "Chưa hoàn tác" giữ lại, vì master không có nút hoàn tác, và không còn mô tả nhật ký là thiếu.
2. Đoạn soạn mẫu mới viết ngắn: người soạn soạn một mẫu mới. Báo cáo không kể HTML, CSS, JavaScript, Monaco hay cách thoát chuỗi script.
3. Đăng xuất giải thích ở phần trả lời. Báo cáo không mở một mục về việc này. Câu an toàn trong bài chỉ nói form thêm, sửa và xóa có kiểm token.
4. Câu tiếng Anh khi sai đăng nhập không đưa vào báo cáo. Phần đó sửa trên hệ thống sau.
5. Bộ test ghi 214 ca và đã chạy xong. Đã thay mọi chỗ "51 ca" và câu "không có dự án test".
6. Báo cáo không ghi cổng, không ghi Ubuntu, không ghi địa chỉ IP, không ghi mật khẩu khởi tạo. Bản chạy đặt trên máy của khách và mở qua tên miền đã có ở bảng K.1.

Danh sách UC12–UC16 đã duyệt. Biểu đồ hoạt động đã vẽ ở mức nháp và đã gắn vào mục 3.3. Các hình use case tổng quát và phân rã vẫn là bản cũ: Biên tập chưa nối quản lý trang, Quản trị chưa có nhật ký, tạo tài khoản, quên mật khẩu, đặt lại mật khẩu Biên tập và đổi thứ tự trang. Nhãn "Soạn HTML thô" còn trên hình phân rã Biên tập. Hình xóa trang và xóa khối có mũi tên Có cắt qua ô trở về danh sách. Hình đăng nhập phải đảo nhãn Có/Không trong file nguồn thì ảnh mới khớp mã, vì PlantUML gắn nhãn then sang trái khi hai nhánh đứng ở hai làn.

## (c) Mục 3.3 của bản docx so với logic mẫu

Đã viết trong `Docs/Bao-cao-Atria-ban-moi.docx`:

- 3.3.1 có ba hình use case. 3.3.2 có tám đặc tả. Mỗi đặc tả có bảng mã, tên, tác nhân, tiền điều kiện, luồng chính và luồng thay thế theo cột STT, người thực hiện, hành động, rồi hậu điều kiện, ba gạch đầu dòng, bảng điểm rẽ nhánh và hình hoạt động.
- 3.3.3 có chín luồng: câu dẫn, hình, chú thích, ba gạch đầu dòng.
- 3.3.4 là Bảng 3.21.
- Hình hoạt động cũ ở 3.6.8 đã bỏ. Biểu đồ tuần tự sắp xếp khối là Hình 3.29 ở 3.6.7.
- Hình 3.21 đến 3.28 và Bảng 3.22 đến 3.30 là các hình, bảng cũ được đánh lại số.
- 3.1.1 có ba tác nhân. Bảng phạm vi tài khoản đã ghi tạo tài khoản và đặt lại mật khẩu Biên tập. Câu an toàn không còn nói form đăng xuất kiểm token.

Nhánh làm việc vẫn chưa chứa commit `a137a4e`. Đối chiếu lấy từ `git show` của commit đó, không trộn master vào nhánh báo cáo.
