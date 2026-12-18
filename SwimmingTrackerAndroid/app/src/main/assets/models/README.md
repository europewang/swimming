# 游泳者 V2 资源

从同一版本备份恢复 swim.enc 与 issuer.der。原始 swim_v2.tflite 只用于离线封装，不随 APK 发布。三个文件均不上传 Git。使用已有密文时不要重跑封装。

新模型或新隔离环境才执行 python seal_model.py 原始模型路径 独立私密目录 客户端资源目录。脚本位于 swimmingService，依赖 cryptography。先备份原版本，再在独立目录生成并核对 SWIM_MODEL_SHA256。私密目录的 issuer.pem 和摘要同名 .secret 仅交授权服务。新签发方需要重建烧录包和客户端。当前服务一次只接受一个模型版本，升级需协调客户端。
