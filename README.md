# LumiMeter
The new Windows desktop package’s remaining quota pop-up window, LumiMeter, is here! No more staring at the tiny, pathetic indicator in the lower-left corner of the desktop—now follow LumiMeter and master Codex with ease!
全新的Windows桌面套餐余量浮窗　 **LumiMeter**  来啦！不用再盯着桌面端左下角可怜的小标记，现在跟随LumiMeter，一手玩转Codex吧！

---

## 1.5Pre-1更新内容

### 把小龙娘从浮窗里拖出来

在「精彩」模式下，短按左上角的露米，仍会听到叫声并看到她弹性回弹。按住鼠标左键拖动一小段距离，她就会离开头像位置，单独跟着指针移动。此时浮窗留在原地，即使开启「锁定位置」也能单独拖动她。要移动整个浮窗，请拖动头像和按钮以外的空白处。

松手前快速甩动，露米会沿着最后的拖动方向飞出，受重力影响逐渐落下。想让她原地落下，可以先停一下再松手。飞行中可以再次按住她，改变方向后重新抛出。

### 在窗口内和桌面上弹射

以松开鼠标时的指针位置为准。拖动时可以主动跨过 ChatGPT 的窗口边框，松手后的弹射不会自行穿过边框。

- **在 ChatGPT 窗口内松手**，露米在窗口可见范围内反弹。碰到侧边会折返，落到底边后会越弹越低。
- **在窗口外松手**，她在当前显示器的桌面工作区活动，碰到 ChatGPT 外框或工作区边缘都会弹回。想在桌面上玩，可以先把 ChatGPT 从最大化还原，给她留出足够空间。
- **停稳 3 秒后**，露米自动回到浮窗左上角。再次抓取会重新计时。切换到简约、正常、背景突出或隐藏浮窗时，她会提前归位。

---

| 仪表盘                                                                                                                             | 列表                                                                                                                              | 足迹                                                                                                                              |
| ------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------- |
| <img width="892" height="584" alt="图片" src="https://github.com/user-attachments/assets/611f046d-175d-4b53-92ba-62dbdeb785b0" /> | <img width="892" height="584" alt="图片" src="https://github.com/user-attachments/assets/2dbe2382-4351-426a-a2e3-bb567acaa9d3" /> | <img width="892" height="584" alt="图片" src="https://github.com/user-attachments/assets/f49ed04c-427e-4390-8f2d-9f65ae5627bb" /> |

## 亮点

### 超简单：一上手就会

- 右键单击浮窗直接选择配色，点击齿轮或右键单击托盘图标打开完整设置。

- 可通过本机已登录的官方组件在线查询额度，也可选择本地记录后备或手动填写。

<img width="268" height="730" alt="图片" src="https://github.com/user-attachments/assets/1227c28d-e131-4447-8787-01e2cf54cd08" />

### 超自由：三种模式、四种配色、自定义文字与声音

- 配色：经典、青松、星空，以及隐藏配色极夜

- 开启提示音后，检测到任务完成会播放提示音。在「提示 → 提示音」中可调节音量、试听和导入喜欢的音效。

- 精彩模式下，按下左上角的露米会弹性下压并叫一声，松开后回弹。按住拖出可抛接，停稳 3 秒后自动归位。鸭叫音量跟随「提示 → 提示音 → 音量」。

- 正常和精彩模式均可点击右侧图标切换仪表盘、列表和足迹，精彩模式还可直接进入监控，简约模式可在系统托盘切换。

- 「编辑」中可切换语言、自定义额度文案和滚动短句。

<img width="1820" height="1270" alt="图片" src="https://github.com/user-attachments/assets/e3c2c118-b785-4d9a-bb99-69c5b27cc935" />

### 超丰富：随心动效

- 精彩模式根据套餐自动显示银色 PLUS 或金色 PRO，在「动效 → 帧率」可切换 60/120/144/165 FPS。

- 动效播放随时间改变，窗口拖动时不受影响。

- 在「提示 → 额度提醒」设置提醒，在「专注计时 → 自定义…」设定 1 分钟至 24 小时的专注时长。

<img width="660" height="162" alt="图片" src="https://github.com/user-attachments/assets/f5e7df33-9a39-4e5e-91ff-0903e28e1cc5" />

## 快速使用

1. 从仓库的 Releases 获取 Windows x64 压缩包，校验 SHA-256 并解压到准备长期使用的位置；也可使用下方命令自行编译。
2. 如果旧版还在托盘中，先正常退出。双击 LumiMeter.exe，再切到 ChatGPT。首次正常运行默认开启「登录待命」，可在托盘设置菜单关闭。升级前已开启待命时，请先取消旧版「登录待命」并退出，运行新版后再开启。若要停止待命，先取消勾选再退出。
3. 在设置中选择模式和配色，或打开「连接详情」。如果数据不可用，核对已登录的官方 Codex 组件与工作区。可手动填入百分比用于临时显示，选择「刷新 → 立即刷新」恢复自动查询。

## 本地构建

在 Windows x64 上从仓库根目录运行 PowerShell。使用 .NET Framework 自带的 C# 编译器，无需 NuGet 包。构建不会启动正式程序。

```powershell
.\build.ps1 -Test
.\build.ps1 -Package
```

临时编译文件和 GitHub Actions 所需压缩包在 build 目录下。每版可交付文件另存于工作区的 releases/LumiMeter-版本号，分为源码、win-x64 和 LumiGit。提交并标记当前版本后，运行 `./release.ps1` 生成本地发行目录。交互式桌面可额外运行下列命令，检查菜单与动画并将示例截图写入 build/shots-版本号。

```powershell
.\build.ps1 -Screenshots
```

星表数据节选自 David Nash 的 [HYG v4.1](https://github.com/astronexus/HYG-Database/tree/main/hyg)，筛选和转换后的星表按 [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/) 共享。星图是北半球代表星区的固定投影，无需定位。

## 隐私与声明

监控显示本机记录与所选目录的文件活动，不显示模型内部推理。记录可能来自不同会话，未写入的操作可能遗漏。关闭本地记录后，仅根据窗口按钮状态判断任务进度。

程序通过本地 codex.exe app-server 获取可用读数。不会要求粘贴密钥。默认启用本地快照后备，可能读到先前账号的旧记录，可在「数据」中关闭。切换账号后请选择「数据 → 切换账号后重新连接」。安装包未签名且不包含 Codex。

[使用说明](docs/使用说明.txt) · [自检报告](docs/QA.md) · [隐私与安全](SECURITY.md) · [版本记录](CHANGELOG.md) · [参与开发](CONTRIBUTING.md)

以上为仅供演示的数据，请以最新版本为主。LumiMeter 是独立开发的辅助工具，与 OpenAI 无隶属关系。
Winter Zip保留最终解释权。
