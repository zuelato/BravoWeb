# 1. Giới thiệu đề tài

## 1.1. Đặt vấn đề

Website giới thiệu là nơi khách xem một doanh nghiệp đang làm gì, dịch vụ nào còn mở và liên hệ ở đâu. Banner, đoạn giới thiệu, bảng giá, ảnh hoạt động và số điện thoại đổi theo từng đợt làm việc. Khi mỗi lần sửa một câu hoặc một tấm ảnh đều phải mở tệp giao diện, sửa rồi đưa lại lên máy chủ, lịch cập nhật gắn với người lập trình.

**CMS** (Content Management System) là phần mềm đứng giữa người soạn và trang khách đang xem. Người soạn nhập chữ, chọn ảnh, sắp các phần trên trang và xuất bản. Chương trình giữ cách ghép trang. Câu chữ và ảnh của doanh nghiệp nằm trong dữ liệu, lần sửa sau chỉ đổi dữ liệu.

Các nền tảng CMS lớn làm được việc cập nhật nội dung, nhưng một trang công khai thường đi qua nhiều lớp cấu hình nên khó lần ra dữ liệu nào đang được đưa lên trang. Trang HTML chép tay thì dễ bắt đầu, cùng một bố cục dùng ở hai trang phải giữ hai bản, đổi bố cục là sửa cả hai. Em chọn xây dựng Atria, một CMS nhỏ trên .NET, để người phụ trách nội dung tự dựng website giới thiệu và tự sửa nội dung trên giao diện.

## 1.2. Mục tiêu và phạm vi đề tài

Mục tiêu của đồ án là có một ứng dụng web cho website giới thiệu của một đơn vị. Người phụ trách nội dung tạo trang, gắn khối, sửa chữ và ảnh, rồi cho khách xem. Khách dùng trình duyệt để đọc các trang đang xuất bản. Người soạn làm việc trong khu quản trị.

Phạm vi gắn với đúng website đó. Ứng dụng chạy trên trình duyệt máy tính, có trang chủ cùng các trang do người quản trị tạo. Bản chạy thử chuẩn bị sẵn trang giới thiệu và trang liên hệ.

## 1.3. Định hướng giải pháp

Atria là một ứng dụng ASP.NET Core trên .NET 9. Trang khách và khu quản trị nằm trong cùng một tiến trình, dùng chung cơ sở dữ liệu PostgreSQL. Người soạn đăng nhập bằng cookie qua đường dẫn /Auth/Login, rồi vào khu quản trị tại /admin.

Nội dung gồm trang, khối và mẫu. Trang có tiêu đề, đường dẫn **slug** và cờ xuất bản. Khối là một phần trên trang, xếp theo thứ tự hiển thị. Mẫu giữ bố cục HTML dùng lại. Chữ và ảnh của từng khối được lưu riêng và điền vào mẫu khi khách mở trang. Trang chủ dùng địa chỉ gốc, khối của trang chủ để trường PageId rỗng. Cột của từng bảng và cách điền mẫu nằm ở chương 4.

## 1.4. Bố cục đồ án

Chương 2 khảo sát nhu cầu website giới thiệu, rồi chốt tác nhân, use case và yêu cầu của Atria. Công nghệ và lý do chọn từng phần nằm ở chương 3. Chương 4 thiết kế dữ liệu và giao diện, mô tả cách xây dựng, rồi ghi kết quả chạy trên máy. Chương 5 ghi phần bản hiện tại làm được, hạn chế còn trong mã và hướng sửa tiếp.
