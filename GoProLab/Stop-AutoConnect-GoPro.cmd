@echo off
setlocal
for /f "tokens=2" %%P in ('tasklist /fo csv /nh ^| findstr /i "python.exe"') do (
  powershell -NoProfile -Command "$p=Get-CimInstance Win32_Process -Filter 'ProcessId=%%~P'; if ($p.CommandLine -like '*camera.py watch*') { Stop-Process -Id %%~P -Force }"
)
echo GoPro 自动连接已停止。现在可以让相机休眠或关机。
pause
