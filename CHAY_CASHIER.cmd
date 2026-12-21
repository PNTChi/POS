@echo off
chcp 65001 >nul
cd /d "%~dp0"
findstr /b /c:"MONGODB_URI=mongodb" "atlas-credentials.env" >nul
if errorlevel 1 (
    echo Hay chep file atlas-credentials.env da duoc cung cap vao thu muc nay truoc.
    pause
    exit /b 1
)
copy /y "atlas-credentials.env" "Windows_Demo\atlas-credentials.env" >nul
start "" "%~dp0Windows_Demo\Nhom11.Cashier.exe"
