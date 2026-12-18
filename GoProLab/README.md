# GoProLab 独立连接测试

目标是验证电脑代替 ESP32 负责 BLE 配对，另一台从未配对的手机仅用 Wi-Fi 取片。无需安装 Quik。首次测试使用自有测试素材，保持相机在水面以上、停止录制、插好卡并靠近电脑。

## Windows + 手机

1. 首次使用在相机上选择「连接设备 → GoPro Quik App」进入配对模式。双击 Start-GoPro.cmd，允许 Windows 配对。已配对时直接开机重试。脚本使用 Python 3.14 和本目录 .venv，首次安装依赖需要网络。
2. 看到热点开启指令被接受后，保持窗口打开。默认等待五分钟，连接中断会提示。电脑只连接蓝牙。多台相机时使用下面的 --target 指定一台。
3. 手机关闭蓝牙，在 Wi-Fi 设置中选择窗口显示的热点，首次用相机无线信息里的密码。系统提示无互联网时选择保持连接。若要避免在相机查看密码，可以在自己电脑的交互终端追加 --show-password，密码只在本地显示，勿分享截图。
4. 手机浏览器打开 http://10.5.5.9:8080/gopro/media/list 。记录是否需要触碰相机、是否成功返回 JSON。空的 media 列表也代表 HTTP 可达。若无响应，确认手机仍在相机 Wi-Fi，并检查 VPN 或浏览器强制 HTTPS。
5. 取返回中 d 目录和 fs 中的 n 文件名，打开 http://10.5.5.9:8080/videos/DCIM/100GOPRO/GX010001.MP4 （替换实际目录和文件名）。确认完整下载、可播放并记录大小和时间。换另一台未配对手机前，先断开上一台 Wi-Fi。检查前一场测试片是否可见。
6. Ctrl+C 或到时结束电脑 BLE 会话。脚本不会主动关闭相机热点，测试结束后请在相机关闭无线连接或关机。

## 命令行

在本目录打开 PowerShell。首次手动安装可运行前三行，双击启动脚本已代办。

~~~powershell
py -3.14 -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r requirements.txt
.\.venv\Scripts\python.exe camera.py scan
.\.venv\Scripts\python.exe camera.py pair --target "GoPro 9634"
.\.venv\Scripts\python.exe camera.py wifi --target "GoPro 9634" --hold 300
~~~

在已连接相机热点的另一台电脑上可单独运行以下脚本，使用 Python 标准库。下载文件写入 downloads，已有文件拒绝覆盖。

~~~powershell
python media.py
python media.py --get 100GOPRO/GX010001.MP4
~~~

## 实测范围

2026-12-18 Windows 蓝牙扫描到 GoPro 9634，系统确认配对，重连后读到 SSID HERO12 Black，收到开启热点的成功响应。SSID 可以修改，具体机型与固件以相机信息为准。media.py 已使用本地模拟 HTTP 进行列表、下载及字节一致性检查。新手机跨设备免确认、完整原片下载速度和断电重连待实测。

参考 [Open GoPro BLE](https://gopro.github.io/OpenGoPro/docs/ble/protocol/ble_setup/) 和 [连接 FAQ](https://gopro.github.io/OpenGoPro/docs/faq/)。

### 手机跨设备访问结果

用户确认手机通过 Wi-Fi 访问 /gopro/media/list 成功，返回 100GOPRO/GOPR0261.JPG，大小 3106423 字节，过程中相机未要求点击确认。电脑 BLE 会话正常到时结束后，Windows 检查 paired=True、connection_status=0，用户再次刷新仍成功返回相同媒体列表。

已验证本次会话中电脑 BLE 开启热点后，另一台手机可读取媒体列表，且电脑 BLE 断开后仍可读取。手机蓝牙开关及此前配对历史未单独核验。尚待验证 JPG/MP4 完整下载、持续下载速度、相机重启后的恢复、换一部全新手机以及 ESP32 实现。

用户随后确认手机浏览器通过 /videos/DCIM/100GOPRO/GOPR0261.JPG 成功显示照片。已验证 JPEG 实际文件访问，未做下载字节校验或计时。MP4 下载、播放及传速仍待测试。

## 新增测试命令

相机预先切到视频模式，再执行快门指令。以下操作会开始或停止拍摄。

~~~powershell
.\.venv\Scripts\python.exe camera.py start --target "GoPro 9634"
.\.venv\Scripts\python.exe camera.py stop --target "GoPro 9634"
.\.venv\Scripts\python.exe camera.py wifi-off --target "GoPro 9634"
.\.venv\Scripts\python.exe camera.py wifi --target "GoPro 9634" --retries 2 --hold 300
~~~

本轮实测、限制、ESP32 与 Android 接入顺序见 [FINDINGS.md](FINDINGS.md)。

## 自动连接

双击 AutoConnect-GoPro.cmd，窗口保持运行。程序固定扫描本次已配对地址 C4:15:B8:82:EF:9A，相机开机且广播可见时自动连接、开启热点。断线或扫描超时后 5 秒重试，Ctrl+C 停止。电脑蓝牙需打开，相机无线连接需开启，配对记录需有效。电脑端等待程序与相机广播是两个必要条件。此模式不保证从完全关机状态遥控开机，也不保证相机所有固件一直广播。暂未配置 Windows 登录自启动。

自动连接程序会持续扫描。相机进入休眠后仍可能广播 BLE，程序会再次连接并唤醒相机，因此需要让相机休眠或关机时先双击 Stop-AutoConnect-GoPro.cmd，或在自动连接窗口按 Ctrl+C。停止脚本只结束本目录的 `camera.py watch` 进程，不会删除配对记录、热点配置或相机文件。

测试其他单次 BLE 命令前，先结束 watch，避免两个进程同时操作。自动连接不触发录像。后续换相机需修改启动脚本目标地址。

## 电脑实时画面

双击 Preview-GoPro.cmd。电脑需已连接 HERO12 Black Wi-Fi。脚本通过官方 /gopro/camera/stream/start 启动预览，用 PyAV 解码 UDP 8554，通过 OpenCV 窗口显示。Esc 或关闭窗口结束，会请求停止预览。窗口运行期间保持相机连接。

本机已建立手动连接的 Windows GoProLab Wi-Fi 配置，并开启 WLAN。仅允许来源 10.5.5.9、UDP 本地端口 8554、对应 Python 程序的入站防火墙规则用于预览。若以后移除测试环境，可在管理员 PowerShell 执行 Get-NetFirewallRule -DisplayName 'GoProLab*Preview UDP 8554' | Remove-NetFirewallRule，并使用 netsh wlan delete profile name=GoProLab 删除保存的无线配置。

实测首次收到并解码的画面为 1920×1080。此结果属于当前相机与固件配置，未测端到端延迟、帧率及边录边传。
