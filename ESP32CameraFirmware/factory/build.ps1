param(
  [string]$Python="python",
  [string]$Firmware="$env:TEMP/swim-prod-build",
  [string]$Issuer="$PSScriptRoot/../../SwimmingTrackerAndroid/app/src/main/assets/models/issuer.der",
  [string]$Tools="$env:LOCALAPPDATA/Arduino15/packages/esp32/tools/esptool_py/5.3.1"
)
$ErrorActionPreference="Stop"
$work=Join-Path $env:TEMP "swim-exe-build"
New-Item -ItemType Directory -Force $work | Out-Null
$bundle=@("--add-binary","$Tools/esptool.exe;.","--add-data","$Tools/LICENSE;.","--add-data","$Issuer;.")
foreach($name in "ESP32CameraFirmware.ino.bin","ESP32CameraFirmware.ino.bootloader.bin","ESP32CameraFirmware.ino.partitions.bin","boot_app0.bin"){
  $bundle+=@("--add-data","$Firmware/$name;.")
}
& $Python -m PyInstaller --clean --noconfirm --onefile --windowed --name SwimFactory --distpath "$PSScriptRoot/.." --workpath $work --specpath $work @bundle "$PSScriptRoot/station.py"
if ($LASTEXITCODE) {throw "Build failed"}
$test=Start-Process "$PSScriptRoot/../SwimFactory.exe" -ArgumentList "--self-test" -WindowStyle Hidden -Wait -PassThru
if ($test.ExitCode) {throw "Self-test failed"}
