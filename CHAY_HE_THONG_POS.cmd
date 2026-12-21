@echo off
chcp 65001 >nul
cd /d "%~dp0"
echo ========================================================
echo   KHOI DONG HE THONG POS (BAN HANG VA QUAN LY)
echo ========================================================
findstr /b /c:"MONGODB_URI=mongodb" "atlas-credentials.env" >nul
if errorlevel 1 (
    echo [LOI] Hay chep file atlas-credentials.env vao thu muc nay truoc.
    pause
    exit /b 1
)
copy /y "atlas-credentials.env" "Windows_Demo_Manager\atlas-credentials.env" >nul
start "" "%~dp0Windows_Demo_Manager\Nhom11.Manager.exe"
