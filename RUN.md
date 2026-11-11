# Chạy Atria không cần Visual Studio

Có hai cách: bản publish Windows, hoặc Docker.

## 1. Windows (PostgreSQL đã cài sẵn)

Một lần trên máy có .NET 9 SDK:

```powershell
.\scripts\publish-windows.ps1
```

Mỗi lần chạy:

```powershell
.\scripts\run-windows.ps1
```

Mở `http://localhost:5058`. Quản trị: `http://localhost:5058/admin`  
Tài khoản seed: `admin` / `Admin@12345`

Connection string lấy từ `publish\win-x64\appsettings.json` (copy từ máy build). Đổi mật khẩu Postgres trong file đó nếu cần.

## 2. Docker (web + Postgres)

```powershell
copy .env.example .env
# sửa POSTGRES_PASSWORD trong .env
docker compose up -d --build
```

Mở `http://localhost:8088`. Quản trị: `http://localhost:8088/admin`

## 3. Linux không Docker

```powershell
.\scripts\publish-linux.ps1
```

Copy thư mục `publish\linux-x64` lên server, rồi:

```bash
chmod +x BravoWeb
export DatabaseProvider=PostgreSQL
export ASPNETCORE_URLS=http://0.0.0.0:8088
export ConnectionStrings__DefaultConnection='Host=...;Port=5432;Database=bravoweb_db;Username=postgres;Password=...'
./BravoWeb
```
