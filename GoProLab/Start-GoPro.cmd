@echo off
setlocal
cd /d "%~dp0"
chcp 65001 >nul
if not exist ".venv\Scripts\python.exe" (
    py -3.14 -m venv .venv || goto done
)
.venv\Scripts\python.exe -c "import bleak" 2>nul
if errorlevel 1 (
    .venv\Scripts\python.exe -m pip install -r requirements.txt || goto done
)
.venv\Scripts\python.exe -X utf8 -u camera.py wifi --timeout 15 --hold 300
:done
pause
