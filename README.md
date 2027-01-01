# 圣诞老人手忙脚乱｜圣诞直播互动游戏

**Santa Scramble · Interactive Christmas Game for Streamers**

v0.1.47 ｜ Apple Silicon Mac ｜ Unity 6000.7.0f1

主播扮演圣诞老人，观众的弹幕、点赞和礼物让他在圣诞广场上手忙脚乱。游戏提供 23 种弹幕动作、10 种大礼物、点赞回礼和可选摄像头动捕。网页在本机模拟观众互动，默认关闭摄像头。

## Mac 上怎么运行

**已经有打包好的 Mac 版**　打开「圣诞老人手忙脚乱」文件夹，双击 **启动游戏和操控台.command**。等网页显示「已连接 v0.1.47」，点击「下雪」就能试。游戏默认竖屏、置顶，按 T 可取消置顶。若只关了网页，双击 **打开操控台.command**。

**刚从 GitHub 下载**　仓库提供源码和资源，第一次需要用 Unity 生成 Mac 应用。只想在编辑器里试动作，完成下面第 2 步后就能按 Play。

### 1. 准备环境和工程

- 使用 Apple Silicon Mac。通过 Unity Hub 安装并激活 Unity 6000.7.0f1，确认编辑器有 Mac 构建支持。
- 操控台使用 Homebrew 的 Python 3.13。先在终端检查下面的路径。若没有这个版本且已安装 Homebrew，运行 `brew install python@3.13`。普通试玩无需安装动捕依赖。

~~~zsh
/opt/homebrew/opt/python@3.13/bin/python3.13 --version
~~~

首次下载可在终端执行下列命令。也可从 GitHub 页面选择 Code → Download ZIP 后解压，后续命令都在包含 Assets 的项目根目录运行。

~~~zsh
git clone https://github.com/2063657/santa-claus-live-interactive-game.git
cd santa-claus-live-interactive-game
~~~

### 2. 打开或构建游戏

1. 在 Unity Hub 的 Projects 中添加本地工程，选中含 Assets、Packages、ProjectSettings 的根目录。等待首次导入完成。
2. 在 Unity 打开 `Assets/Solstice.unity`，按 Play 可试动作，按 5、6、7 分别试爆竹、下雪、跳跃。再按 Play 退出播放。完整网页联动、置顶和动捕请用独立应用。
3. 在编辑器顶部菜单选择 **Northlight → Build Mac**。构建成功后会生成 `Build/圣诞老人手忙脚乱.app`。菜单会自动执行本机临时签名。

### 3. 配齐操控台并启动

在项目根目录运行以下命令，把操控台和启动脚本放在应用旁边。重新拉取代码并构建后也要同步这些文件。

~~~zsh
test -d "Build/圣诞老人手忙脚乱.app" && (
  set -e
  ditto Control Build/Control
  cp 启动游戏和操控台.command 打开操控台.command Build/
  chmod +x Build/*.command
  ./Build/启动游戏和操控台.command
)
~~~

以后直接双击 Build 里的 **启动游戏和操控台.command** 即可。移动成品时请整体保留下面的目录结构。

~~~text
Build/
├── 圣诞老人手忙脚乱.app
├── Control/
│   ├── console_face.py
│   ├── director.html
│   ├── tracking_face.py 和辅助脚本
│   └── 三个 .task 模型文件
├── 启动游戏和操控台.command
└── 打开操控台.command
~~~

## 快速试玩

- 在操控台填写昵称，点「点赞 +1」看计数。个人集满 5 赞开礼盒，全场集满 50 赞触发礼物雨。起始进度为零时，先点「全场助力 +45」，再点「点赞 +5」即可看到双重庆典。
- 个人礼盒随机选用非红色包装，轮换 12 款礼品，包括腕表、香水、毛衣和音箱。全场礼盒使用独立的 6 款礼物，各自在盒口短暂停留。
- 全场庆典 9 秒，个人和全场同时达标时 9.75 秒。雪橇投放超级礼盒，圣诞老人接住六盒后跌进礼物堆，企鹅和小熊衔走礼物。
- 新增的火山爆发、黑洞吞噬、冰火交锋、巨人降临在网页「模拟送礼」中触发。可连续点选排队，点「立即救援」中断当前动作。
- 点「重力反转」看企鹅仰翻、小北极熊划爪和驯鹿离地。再点「暴雪龙卷」，两只动物会先后卷进雪柱，鹿在地面顶风，两侧挂饰和散落的礼物也会被吹动。
- 「撞屏」滑出画面后切到趴地起身。「砸屏」连续躲五颗雪球，旧裂纹会随新撞击延伸。两段都会暂时隐藏界面，砸屏时同时隐藏广场场景。
- 「地震」中落在裂口上的道具和圣诞老人一起坠落，尘土散去时他已坐在广场上。「糖浆」中他坐着挪回靴子，逐只穿好。「狂风」在捡起外套后用风雪遮住换装。
- 还可以试「磁铁」的来回拉扯、「弹飞」的落地震裂、「敲钟」后的踉跄，或看「爆米花」里四种不同形状的爆米花堆过帽尖。
- **清场会重置本局榜单、队列和赞数。** 只想恢复动作时请用救援。

| 游戏窗口按键 | 功能 |
|---|---|
| 1、2、3 | 重力反转、暴雪龙卷、连弹摔坐 |
| 9、0、B | 烟花冲天、冰封炸裂、陨石重击 |
| 4、5、6、7、8 | 救援、爆竹、下雪、跳跃、个人点赞 +5 |
| T、M、C | 窗口置顶、静音、摄像头开关 |
| Tab、L、H | 横竖屏、中英文、隐藏提示 |
| R、Esc | 清场、退出游戏 |

## 可选的摄像头动捕

仓库已带姿态、面部和手部模型，Python 二进制环境需在本机准备。仅首次配置时，在项目根目录执行。以下版本来自原 Mac 开发环境。

~~~zsh
PY=/opt/homebrew/opt/python@3.13/bin/python3.13
"$PY" -m pip install --target Build/Control/.runtime mediapipe==1.5.0 numpy==2.5.5 opencv-python==5.1.0.95
"$PY" -B -S Build/Control/tracking_face.py --check
~~~

离线自检使用空白帧。通过后，若要启用动捕，点击游戏窗口按 C，并按 macOS 提示授予相机访问权限。再次按 C 关闭。

## 常见问题

- **网页打不开**　运行 Build 里的「打开操控台.command」。操控台固定使用 http://127.0.0.1:15182/ 。如果端口被占用，启动脚本会提示冲突。关闭网页和游戏约 30 分钟后本机服务会退出。
- **显示游戏未运行**　点网页右上角「启动游戏」。若已连接，点「显示游戏」。检查应用、Control 与两个启动脚本是否在同一级目录。
- **找不到 Python 或启动脚本不能执行**　先核对第 1 步的 Python 路径，再按第 3 步设置脚本执行权限。
- **动捕不能启动**　先跑离线自检，核对 Build/Control/.runtime、三个模型文件和系统相机权限。动捕不会影响键盘和网页试玩。

## 源码位置和平台范围

游戏逻辑位于 `Assets/Scripts`，入口是 Stage.cs。模型、纹理、音频和着色器位于 `Assets/Resources`。构建入口是 `Assets/Editor/NorthBuild.cs`。Mac 原生插件源码在 `Pin.m` 和 `Assets/Editor/NorthCamera.m.txt`。

当前发布的是 Mac 版工程。Windows 构建、置顶、动捕和启动脚本尚待适配与实机验证。第三方模型和运行库适用各自的授权条款。
