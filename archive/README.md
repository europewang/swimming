# 历史工程与实验资料

当前开发入口见 [项目导航](../README.md)。这里保留早期实现、实验数据和演示材料。

| 目录 | 用途 | 现行入口 |
| --- | --- | --- |
| [androidapp](androidapp/) | Swimming Follow，包名 `com.example.swimming`，使用 EfficientDet | [Swimming Tracker](../SwimmingTrackerAndroid/README.md) |
| [CameraWebServer](CameraWebServer/) | 摄像头连接已有 Wi-Fi 的早期固件 | [固定热点固件](../ESP32CameraFirmware/README.md) |
| [video_tools](video_tools/) | 双机位同步、视频压缩、拼接和跟随算法原型 | [模型训练与标注](../swimModel/README.md) |
| [presentation](presentation/) | 演示讲稿与生成脚本 | 按历史资料查阅 |

复现实验时以 `video_tools` 为工作目录，先核对脚本内的视频路径和输出目录。原始视频、模型权重和生成的媒体文件需要随本地备份一并迁移。
