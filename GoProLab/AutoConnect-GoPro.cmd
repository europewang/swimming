@echo off
setlocal
cd /d "%~dp0"
chcp 65001 >nul
if not exist ".venv\Scripts\python.exe" (
    echo Please run Start-GoPro.cmd once to install dependencies.
    pause
    exit /b 1
)
.venv\Scripts\python.exe -X utf8 -u camera.py watch --target C4:15:B8:82:EF:9A --timeout 15
pause
