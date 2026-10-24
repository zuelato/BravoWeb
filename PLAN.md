# Atria (mã nguồn BravoWeb) — làm tiếp trên máy khác

Đọc file này trước khi sửa code. Đây là bàn giao từ máy Windows `C:\Users\Administrator\source\repos\BravoWeb` sang máy Linux đang SSH bằng Cursor (project CameraCheckBox nằm trên server đó, không nằm trên máy Windows).

Tên người dùng thấy trên giao diện là **Atria**. Namespace, solution, project và database vẫn tên **BravoWeb**. Đừng đổi tên assembly trừ khi được yêu cầu.

## Việc tiếp theo

Đóng app bằng Docker và chạy tạm trên domain nội bộ. Server Linux đã có site khác (có thể là CameraCheckBox) đang giữ cổng 80 và 443. Không chiếm hai cổng đó và không sửa vhost của site đang chạy.

1. Trên server, xem `docker --version`, `docker compose version`, và tiến trình nào đang nghe cổng 80/443 (`ss -ltnp`).
2. Đặt source ở một thư mục riêng, ví dụ `/opt/atria`, không trộn vào thư mục CameraCheckBox.
3. Thêm `Dockerfile` và `docker-compose.yml` như mục bên dưới.
4. Chạy `docker compose up -d --build`. App trong container nghe 8080, máy host mở 8088.
5. Thử `http://<ip-server>:8088`. Đăng nhập `admin` / `Admin@12345`, đổi mật khẩu trước khi đưa link cho người khác.
6. Nhờ người quản domain nội bộ thêm một tên riêng, ví dụ `atria.<domain-nội-bộ>`, reverse proxy về `http://127.0.0.1:8088`. Không tự ý sửa Nginx của site khác.

Khi domain dùng HTTPS ở Nginx còn container chỉ nghe HTTP, bật forwarded headers (`X-Forwarded-Proto`) trong `Program.cs`. Nếu không, app tưởng request là HTTP và cookie đăng nhập không giữ được sau proxy. `UseHttpsRedirection()` hiện có trong `Program.cs`. Trong container không có chứng chỉ, middleware này bỏ qua redirect nếu không cấu hình cổng HTTPS. Giữ app nghe HTTP, TLS dừng ở Nginx.

## Dockerfile

Đặt ở thư mục gốc repo (cạnh `BravoWeb.sln`):

```dockerfile
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY BravoWeb/BravoWeb.csproj BravoWeb/
RUN dotnet restore BravoWeb/BravoWeb.csproj
COPY BravoWeb/ BravoWeb/
RUN dotnet publish BravoWeb/BravoWeb.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV DatabaseProvider=PostgreSQL
EXPOSE 8080
ENTRYPOINT ["dotnet", "BravoWeb.dll"]
```

Thêm `.dockerignore` để không copy `bin`, `obj`, `.vs`, `**/appsettings.json`.

## docker-compose.yml

```yaml
services:
  web:
    build: .
    ports:
      - "8088:8080"
    environment:
      DatabaseProvider: PostgreSQL
      ConnectionStrings__DefaultConnection: "Host=db;Port=5432;Database=bravoweb_db;Username=postgres;Password=ĐẶT_MẬT_KHẨU_MỚI"
      ASPNETCORE_ENVIRONMENT: Production
    volumes:
      - uploads:/app/wwwroot/uploads
    depends_on:
      db:
        condition: service_healthy
  db:
    image: postgres:16
    environment:
      POSTGRES_DB: bravoweb_db
      POSTGRES_PASSWORD: ĐẶT_MẬT_KHẨU_MỚI
    volumes:
      - pgdata:/var/lib/postgresql/data
    healthcheck:
      test: ["CMD-SHELL", "pg_isready -U postgres"]
      interval: 5s
      retries: 10
volumes:
  pgdata:
  uploads:
```

Mật khẩu Postgres của máy Windows nằm trong `BravoWeb/appsettings.json` trên máy đó và không có trong git. Trên server đặt mật khẩu mới qua biến môi trường. Connection string trong file local đang trỏ `Host=localhost`. Trong Docker phải là `Host=db`.

Ảnh người dùng tải lên được ghi vào `wwwroot/uploads`. Volume `uploads` giữ ảnh khi tạo lại container.

## Đã làm xong

- Tách site công khai và khu quản trị. Cookie auth 7 ngày, `LoginPath` là `/Auth/Login`. Role nằm ở `ClaimTypes.Role` và claim `Role`.
- PostgreSQL là database thật. SQLite chỉ để thử local và **xóa sạch dữ liệu mỗi lần khởi động** (`EnsureDeleted` + `EnsureCreated` trong `Program.cs`). Trên server luôn để `DatabaseProvider=PostgreSQL`.
- Giao diện Atria: nền giấy ấm, chữ Fraunces + Plus Jakarta Sans, màu san hô `#e85d3a`. File chính: `wwwroot/css/bravo-theme.css`, `wwwroot/css/blocks.css`, `Views/Shared/_Layout.cshtml`, `Views/Shared/_AdminLayout.cshtml`, `Views/Auth/Login.cshtml`.
- 18 template block, bấm một mẫu là xem trước ngay trong iframe. Chữ có viền nét đứt để gõ. Ảnh có nút Tải ảnh, POST `/ContentFragments/UploadImage` (JPG, PNG, WEBP, GIF, tối đa 5MB, không nhận SVG). Script: `wwwroot/js/block-editor.js`. Iframe `srcdoc` cùng origin với trang cha, không sandbox.
- Template HTML nằm ở `wwwroot/templates/*.html`, dùng class `bw-` và placeholder `{{KEY}}`. CSS dùng chung `blocks.css`, `CssContent` của template để trống. `TemplateRenderer` thay `{{KEY}}` rồi xóa placeholder còn sót.
- Ảnh nền hero dùng `data-bg="BG_IMAGE"` và `style="background-image:url('{{BG_IMAGE}}')"`.
- Khởi động: xóa `CustomTemplates` không thuộc catalog mới cùng fragment đang trỏ tới chúng, rồi seed lại file HTML. Chỉ seed block trang chủ khi chưa có fragment `PageId == null`.
- Catalog: Mở đầu, Giới thiệu, Con số, Dịch vụ, Lý do chọn, Quy trình, Đội ngũ, Khách hàng nói, Logo đối tác, Bảng giá, Dự án, Câu hỏi, Kêu gọi, Liên hệ, Thư viện ảnh, Tin tức, Giá trị, Tính năng.
- Trang chủ demo (nếu database trống phần trang chủ): Mở đầu, Giới thiệu, Dịch vụ, Con số, Kêu gọi.
- Migration cuối đang dùng: `BravoWeb/Migrations/20261024102653_AddUsersAndOwnership.cs`. Snapshot là Npgsql (`character varying`). Không tạo lại migration `SyncModel`. Migration đó từng sinh ra khi `DatabaseProvider=SQLite` và đã bị xóa.
- `CreatedById` trên `SitePage` và `ContentFragment` là `int?`.
- Trong Razor, biến tên `page` bị hiểu là directive `@page`. Đặt tên khác. Trong khối `<style>` của cshtml, `@media` phải viết `@@media`.

## Chạy trên máy Windows

- Profile `http://localhost:5058` trong `BravoWeb/Properties/launchSettings.json`. HTTPS local là cổng 7115.
- Cần `ASPNETCORE_ENVIRONMENT=Development` và `DatabaseProvider=PostgreSQL`. Biến môi trường `DatabaseProvider` ghi đè `appsettings`. Nếu lỡ để SQLite, EF báo `PendingModelChangesWarning` vì snapshot là Npgsql, và SQLite còn xóa data.
- PostgreSQL 18, service `postgresql-x64-18`, cổng 5432, database `bravoweb_db`, user `postgres`. `psql` không có trên PATH. Binary: `C:\Program Files\PostgreSQL\18\bin\psql.exe`.
- Copy `BravoWeb/appsettings.Example.json` thành `BravoWeb/appsettings.json` rồi điền mật khẩu. File thật đã được gitignore.
- Tài khoản seed chỉ tạo khi bảng Users trống: `admin` / `Admin@12345`, email `admin@bravoweb.com`, role Admin.
- Sau khi sửa, tắt process đang giữ cổng 5058 rồi F5 trong Visual Studio. `MapStaticAssets` phục vụ file đã build. `UseStaticFiles` phục vụ ảnh upload mới.

## Bản đồ file

| Việc | File |
| --- | --- |
| Khởi động, seed, auth | `BravoWeb/Program.cs` |
| Upload ảnh, CRUD block | `BravoWeb/Controllers/ContentFragmentsController.cs` |
| Chọn mẫu và preview | `BravoWeb/Views/ContentFragments/Create.cshtml` |
| Sửa block đã lưu | `BravoWeb/Views/ContentFragments/Edit.cshtml` |
| Trang công khai | `BravoWeb/Views/Shared/_Layout.cshtml`, `Views/Home/Index.cshtml` |
| Khu quản trị | `BravoWeb/Views/Shared/_AdminLayout.cshtml` |
| Render block | `BravoWeb/Services/TemplateRenderer.cs`, `Views/Shared/_RenderFragments.cshtml` |
| CSS scoped cũ làm link nav bị xanh | `BravoWeb/Views/Shared/_Layout.cshtml.css` — đừng thêm lại rule `a { color }` |

## Không làm

- Không commit `appsettings.json`, file upload, hay `BravoWeb.db`.
- Không chạy `dotnet ef migrations add` khi môi trường đang là SQLite.
- Không `git push --force`.
- Không tắt site khác trên cùng server để lấy cổng 80/443.
- Không đổi mật khẩu Postgres trong file được commit. Chỉ dùng biến môi trường trên server.
