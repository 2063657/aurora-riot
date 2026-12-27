# 极光失控 · Aurora Riot

雪浪版 v0.1.42 的 Unity 源码快照。圣诞广场互动游戏，含 23 项弹幕、6 种大礼物、点赞回礼和可选的本机动捕。操控台用于本地模拟，未连接直播平台。

## 在 Windows 上继续开发

用 Git 克隆项目，在 Unity Hub 里添加仓库根目录。使用 Unity 6000.7.0f1 打开，等待资源导入，进入 Assets/Solstice.unity 场景。角色、贴图、音效和三个动捕模型均已随代码保存，无须 Git LFS。

当前版本已在 Apple Silicon Mac 上验证。Windows 构建和测试尚未进行。后续需要添加 Windows x64 构建配置，适配窗口置顶、摄像头控制、Python 运行环境和启动脚本。现有 Northlight 菜单里的 Build Mac 专用于 macOS。

## 工程结构

- Assets/Scripts 包含 C# 游戏逻辑，入口是 Stage.cs。
- Assets/Resources 包含模型、纹理、着色器和音频。
- Assets/Editor/NorthBuild.cs 负责资源导入和 Mac 构建。
- Control 包含 HTML 与 JavaScript 操控台、Python 本机服务及 MediaPipe 动捕程序。
- Pin.m 和 Assets/Editor/NorthCamera.m.txt 为 macOS 原生插件源码。

## Mac 复现

使用 Northlight 菜单中的 Build Mac，在 Build 文件夹生成 Aurora Riot.app。把 Control 文件夹及根目录的两个 .command 启动脚本复制到该应用旁。脚本默认使用 Apple Silicon Homebrew 的 Python 3.13。双击“启动游戏和操控台.command”。游戏默认关闭摄像头。

可选动捕还需在 Control/.runtime 准备平台对应的 Python 依赖。原 Mac 环境使用 mediapipe 1.5.0、numpy 2.5.5 和 opencv-python 5.1.0.95。本仓库不包含本机 Python 环境、Unity 缓存、录屏和成品应用。

第三方模型和运行库适用各自的授权条款。
