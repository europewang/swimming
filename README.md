# Swimming 项目导航

**换电脑或交给 AI 迁移，请先看[迁移与工位交接](docs/迁移与工位交接.md)。** [工位配置示例](ESP32CameraFirmware/factory/factory.example.json)只提供字段和端口。实际密码保存在仓库外。

- [x] 场馆工位支持 SSH 自动连接、场馆新建、验签入库、激活、重复登记保护及设备回读。生产环境已验证登录、签发公钥与只读查询。
- [ ] 首次真实场馆入库与小车激活、手机实车预览帧率和线上扣次验收。

## 三方授权与生产进度 · 2026-12-13

勾选代表已实现或标明的测试通过，实机与上线验收单独记录。

- [x] Windows 烧录工具、自动读板填表、烧写校验流程、独立热点名、统一 Wi-Fi 密码、板端生成密钥、签名出厂凭据与离线补录。固件编译和 EXE 自检通过。
- [x] 后台入库与激活、订单及场馆归属、转让、冻结、维修、退役、手机实例停用、退次和事件查询。
- [x] APK 仅携带加密 V2 和签发公钥。模拟器与模拟板签名跑通 Keystore、解密、真实 V2 推理、续期、结束。
- [x] 测试库验证签名错误、重复请求、同型号隔离、冻结、退次和并发争用最后一次额度。
- [x] 一台实板完成备份、升级、出厂凭据验签、签名遥测和视频短测。
- [x] 实板升级保留身份。Android 搜索确认后自动提供热点密码。免费预览、录制独占、会话心跳与前台服务已接入。
- [x] 实板和隔离库测试覆盖两种会话标识、首签、续签不重复扣次、非持有者拒绝取流及释放、主动释放、失联回收与旧回执拒绝。模拟器后台短录制通过。
- [ ] 实体手机长时锁屏、双机同时连接、断电恢复、线上场馆上报和整车失联停车。
- [x] Android 通过公网 HTTPS 443 验证场馆列表和未登录授权请求。实板、模拟器与隔离服务跑通签发、续期和结束。
- [ ] 生产后台实车激活、真机与公网联合扣次、环境密钥隔离、备份恢复与旧客户端切换。
- [ ] 安全启动、Flash 加密、受控升级、局域网控制鉴权、手机完整性验证与运行时防护。
- [ ] 工位分权与标签、外部告警、联合处置审批、申诉、支付对账和未交付自动退次。

[烧录与补录](ESP32CameraFirmware/README.md) · [安卓构建](SwimmingTrackerAndroid/README.md) · [服务器 AI 交接](swimmingService/服务器AI交接.md)

## 下次开发从这里开始

2026-12-13 决策记录。优先做**手机本地推理与云端、手机、ESP32 联合授权**。先验证跟随和失联停车，再接入真实计费。以下为设计和待验收事项。

1. [产品验收清单](docs/产品验收清单.md) 按台架、模型、授权、收费试用四阶段推进，附测试记录表。
2. [三方授权与设备追溯](docs/三方授权与设备追溯.md) 记录密钥分工、按次使用、出厂登记、告警、联合冻结和售后。
3. 本机 V2 训练已完成，安卓本机测试版已接入 V2 与颜色联合跟踪。参见 [训练工程](swimModel/README.md)。不要向 Git 上传模型、密文、密钥或用户素材。
4. 汇总仓库为 [SwimmingTotal](https://github.com/europewang/SwimmingTotal)。本机还保留旧仓库和独立服务仓库。提交前确认远端、分支和暂存范围，各工作目录不会自动同步。

日常开发从下面五个目录进入。Android Studio 打开 `SwimmingTrackerAndroid`，Arduino IDE 打开与固件目录同名的 `.ino` 文件。

| 模块 | 本地入口 | 用途 |
| --- | --- | --- |
| ESP32 固件 | [ESP32CameraFirmware](ESP32CameraFirmware/README.md) | 创建相机热点，提供视频流、抓拍和设备状态 |
| Android 客户端 | [SwimmingTrackerAndroid](SwimmingTrackerAndroid/README.md) | Swimming Tracker，支持账号登录、V2 人体与颜色联合跟踪和录制 |
| 业务后端 | [swimmingService](swimmingService/README.md) | Python 服务 [server.py](swimmingService/server.py) 提供业务 API 和管理后台，默认端口分别为 8085 和 8086 |
| 小车结构模型 | [vehicle_models](vehicle_models/README.md) | Rhino 模型、零件拆分、紧固件清单和预览图。建模代码在 [scripts](vehicle_models/scripts/) |
| 识别模型训练 | [swimModel](swimModel/README.md) | 游泳者检测和髋点训练。[训练脚本](swimModel/scripts/train.py) · [待标注图片](swimModel/swim_dataset/images/to_label/) · [第一版权重](swimModel/runs/pose/swim_pose_v1/weights/best.pt) |

## 仓库与本地文件

- [swimming](https://github.com/europewang/swimming) 是本工作区的主仓库，包含当前 Android 工程和 ESP32 固件。安卓端获授权后在内存解密 swim.enc（不提交 Git），本地导出中间文件在 `SwimmingTrackerAndroid/model_exports/`。
- [swimmingService](https://github.com/europewang/swimmingService) 在同名子目录独立管理 Git 历史。本次联调以 SwimmingTotal 中的同名目录为准。
- [SwimmingtoolAndroid](https://github.com/europewang/SwimmingtoolAndroid) 是 2026-07-19 的 YOLO Pose Demo 快照。它与当前 App 共用包名 `com.example.yolopose`，本地旧工程 `archive/androidapp` 则是另一个包 `com.example.swimming`。
- 本机 `swimModel` 是指向 `D:\myflie\ALL_CODE\swimModel` 的 Windows 目录联接，两个路径共享训练数据和标注。备份时请包含实际源目录。小车模型和训练工程均为本地资料，单独克隆主仓库无法恢复这些文件。
- [archive](archive/README.md) 存放旧版 Android 工程、早期相机固件 `CameraWebServer`、双机位视频及处理原型 `video_tools` 和演示资料 `presentation`。运行历史视频脚本时请切换到 `archive/video_tools`。

## 更换服务器

1. 按 [后端部署与换机手册](swimmingService/README.md) 确认代码版本、SQLite 数据库和私有配置。用 [迁移核对单](swimmingService/服务器迁移说明.md) 记录备份、切换和回滚信息。
2. Android 默认入口已改为 `https://43.133.229.47/`（443）。更换入口请按 [安卓端验收步骤](SwimmingTrackerAndroid/README.md#backend) 修改服务根地址、重打包并验证登录。后续可保持 HTTPS 域名固定，只更换域名或网关指向。
3. 手机通过相机热点访问 `http://192.168.4.1:81/stream`，业务请求优先走蜂窝网络。登录后依次核对个人资料和额度，再测试相机连接、录制和会话结束。

## 新电脑恢复工作区

先克隆 SwimmingTotal，按模块手册单独恢复签发公钥和密文。恢复训练数据和小车设计后，检查上表的五个入口。移动安卓目录后核对 JDK、Android SDK 和导出脚本路径。训练目录迁移后更新 `swim_dataset/data.yaml` 中的绝对路径。后端数据库、签名密钥和服务器配置按后端手册单独恢复。
