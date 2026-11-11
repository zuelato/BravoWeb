@echo off
setlocal

set "ROOT=%~dp0"
set "APPDIR=%ROOT%publish\win-x64"
set "EXE=%APPDIR%\BravoWeb.exe"
set "URL=http://localhost:5058"
set "ADMIN=%URL%/admin"

echo Dang dung Atria cu (neu co) de cap nhat ban moi...
taskkill /IM BravoWeb.exe /F >nul 2>&1
for /f "tokens=5" %%p in ('netstat -ano ^| findstr /R /C:":5058 .*LISTENING"') do (
    taskkill /PID %%p /F >nul 2>&1
)

echo Dang build ban moi tu source (moi lan chay deu publish lai)...
powershell -NoProfile -ExecutionPolicy Bypass -File "%ROOT%scripts\publish-windows.ps1"
if errorlevel 1 (
    echo Build that bai.
    pause
    exit /b 1
)

if not exist "%EXE%" (
    echo Khong tim thay %EXE% sau khi publish.
    pause
    exit /b 1
)

set "ASPNETCORE_ENVIRONMENT=Production"
set "ASPNETCORE_URLS=%URL%"
set "DatabaseProvider=PostgreSQL"

echo Dang mo Atria...
start "Atria" /D "%APPDIR%" "%EXE%"

timeout /t 4 /nobreak >nul

start "" "%URL%"
start "" "%ADMIN%"

echo.
echo Da mo ban moi nhat:
echo   View : %URL%
echo   Admin: %ADMIN%
echo Dong cua so Atria de tat service.
endlocal
