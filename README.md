# LumiMeter
The new Windows desktop package’s remaining quota pop-up window, LumiMeter, is here! No more staring at the tiny, pathetic indicator in the lower-left corner of the desktop—now follow LumiMeter and master Codex with ease!
全新的Windows桌面套餐余量浮窗　 **LumiMeter**  来啦！不用再盯着桌面端左下角可怜的小标记，现在跟随LumiMeter，一手玩转Codex吧！

---

## 1.4Pre-2更新内容

### 设置菜单期间继续更新

此前从浮窗右侧点击设置进入菜单后，菜单保持打开时，定时更新会提前退出。现在菜单打开期间仍会继续检查额度、任务状态和专注计时，并重绘浮窗。菜单取得输入焦点时，浮窗仍跟随已识别的 ChatGPT 窗口。手动填写弹窗期间仍暂停对应操作。

### 右上角置顶按钮对齐

独立置顶预览的图钉按钮现在与右侧仪表盘、列表、足迹、监控和设置按钮使用同一条中心线。点击图钉仍与「位置 → 独立置顶预览」共用开关，显示状态保持一致。

### 长短句按设定字号显示

编辑滚动短句时设置的字号现在直接用于绘制。文本超出状态栏时按栏位裁剪，不再自动缩小到难以阅读。编辑器中的说明同步删去自动缩小规则，其他可编辑文字也使用设定字号。短句较长时可通过缩短内容或调整字号控制显示范围。

### 发行文件按版本收纳

每个版本在工作区 `releases/LumiMeter-版本号` 中分别放置 `源码`、`win-x64` 和 `LumiGit`。`LumiGit` 保存完整 Git bundle，可恢复该版本的独立仓库。当前工作区未找到旧版 LumiGit.exe，因此此版不提供它的程序文件。编译过程仍使用 `build`，GitHub Actions 继续从这里读取可运行压缩包。发行目录不进入提交，因此不会扩大 GitHub 源码仓库。

---

| 仪表盘                                                                                                                             | 列表                                                                                                                              | 足迹                                                                                                                              |
| ------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------- |
| <img width="892" height="584" alt="图片" src="https://github.com/user-attachments/assets/611f046d-175d-4b53-92ba-62dbdeb785b0" /> | <img width="892" height="584" alt="图片" src="https://github.com/user-attachments/assets/2dbe2382-4351-426a-a2e3-bb567acaa9d3" /> | <img width="892" height="584" alt="图片" src="https://github.com/user-attachments/assets/f49ed04c-427e-4390-8f2d-9f65ae5627bb" /> |

## 亮点

### 超简单：一上手就会

- 右键单击浮窗直接选择配色，点击齿轮或右键单击托盘图标打开完整设置。

- 支持自动识别或手动填写额度，仅读取本地数据，确保隐私安全。

<img width="268" height="730" alt="图片" src="https://github.com/user-attachments/assets/1227c28d-e131-4447-8787-01e2cf54cd08" />

### 超自由：四种模式、四种配色、自定义文字与声音

- 配色：经典、青松、星空，以及隐藏配色极夜

- 开启提示音后，检测到任务完成会播放提示音。选择「提示音」→「音量」，可调节音量、试听和导入喜欢的音效。

- 精彩模式下，按下左上角的露米会弹性下压并叫一声，松开后回弹；鸭叫音量跟随「提示音 → 音量」。

- 正常和精彩模式均可点击右侧图标切换仪表盘、列表和足迹，精彩模式还可直接进入监控，简约模式可在系统托盘切换。

- 「编辑」中可切换语言、自定义额度文案和滚动短句。

<img width="1820" height="1270" alt="图片" src="https://github.com/user-attachments/assets/e3c2c118-b785-4d9a-bb99-69c5b27cc935" />

### 超丰富：随心动效

- 精彩模式根据套餐自动显示银色 PLUS 或金色 PRO，扫光和星芒随动效帧率播放，支持60/120/144/165fps切换。

- 动效播放随时间改变，窗口拖动时不受影响。

- 内含「数据 → 额度提醒」和专注计时功能，更好控制分配。

<img width="660" height="162" alt="图片" src="https://github.com/user-attachments/assets/f5e7df33-9a39-4e5e-91ff-0903e28e1cc5" />

## 快速使用

1. 从仓库的 Releases 获取 Windows x64 压缩包，校验 SHA-256 并解压到准备长期使用的位置；也可使用下方命令自行编译。
2. 如果旧版还在托盘中，先正常退出。双击 LumiMeter.exe，再切到 ChatGPT。首次正常运行默认开启「登录待命」，可在托盘设置菜单关闭。升级自 Pre-2 时，请先取消旧版「登录待命」并退出，运行新版后再开启。若要停止待命，先取消勾选再退出。
3. 在设置中选择模式和配色，或打开「连接详情」。如果数据不可用，核对已登录的官方 Codex 组件与工作区。可手动填入百分比用于临时显示，选择「刷新 → 立即刷新」恢复自动查询。

## 本地构建

在 Windows x64 上从仓库根目录运行 PowerShell。使用 .NET Framework 自带的 C# 编译器，无需 NuGet 包。构建不会启动正式程序。

```powershell
.\build.ps1 -Test
.\build.ps1 -Package
```

临时编译文件和 GitHub Actions 所需压缩包在 build 目录下。每版可交付文件另存于工作区的 releases/LumiMeter-版本号，分为源码、win-x64 和 LumiGit。交互式桌面可额外运行下列命令，检查菜单与动画并用示例数据更新截图。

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
