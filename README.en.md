<p align="center">
  <img src="Source/Buddy.png" width="96" alt="Lumi">
</p>

<h1 align="center">LumiMeter</h1>

<p align="center">
  <a href="README.md">中文</a> | <strong>English</strong>
</p>

<p align="center">A Windows overlay that follows ChatGPT and shows your remaining Codex quota, reset times, and task activity.</p>

---

## What's new in 1.5

### Toss Lumi around the desktop

In Expanded mode, drag Lumi out of the upper-left corner of the Gauge, List, History, or Monitor view. Flick to throw her, or pause before releasing to let her drop. You can catch her in midair even when the overlay position is locked. To keep only the press animation, turn off **Enable Lumi impact** under **Effects → Lumi impact**.

Release the pointer inside ChatGPT to bounce Lumi against the inside edges of the window. Release outside to let her bounce around the desktop work area and off the outside of ChatGPT. Drag her across the border to switch sides. If ChatGPT is maximized, restore the window first to make room.

**Collision energy loss** defaults to **54%**. Higher values mean lower bounces. At **0%**, Lumi keeps bouncing. At **100%**, she slides down walls and stops on landing. After **3 seconds** at rest, she returns to her corner. You can also drag her back at any time.

### Adjust the magnet and preview its range

Open **Effects → Lumi impact → Magnet** and drag **Magnet strength** to adjust both the capture radius and return speed. The slider and preview stay in the same menu. The turquoise circle on the overlay shows the actual radius. The thumbnail below the slider shows the entire circle, including any part beyond the overlay. The magnet catches Lumi when her center enters the circle. Closing the menu saves your setting.

- **0%** gives a radius of 6 logical pixels and half the default return speed. You can still drag Lumi close to her corner to bring her home.
- **50%** keeps the default radius of 24 logical pixels and the original return speed.
- **100%** increases the radius from 42 in the preview release to **126 logical pixels**, three times as far. Lumi returns at 1.5 times the default speed. Once past the default radius, a quick outward flick lets her escape even from inside the larger circle.

Turn on **Return during flight** to catch Lumi as she passes her corner, even at high speed or during a rebound. This option is off by default. When enabled, the magnet ends a flight even at 0% collision energy loss. Manual and in-flight returns share the same strength setting. The three-second wait after landing stays the same.

### Follow tasks by project and read long filenames

In Expanded mode, click the waveform above the gear to open **Tasks and files**. LumiMeter tracks each window and session separately. Switching to a finished task leaves other running tasks active. With local logging enabled, the monitor uses the project's display name or falls back to the working folder name. If the name arrives late, LumiMeter updates existing entries.

The monitor keeps the latest 100 events. Text defaults to 12 logical pixels, including long filenames. Drag the bottom scrollbar to reveal more of a long line while timestamps, status dots, and short lines stay put. Use the right scrollbar or mouse wheel to browse earlier events. Scroll to the bottom to follow new events again. Scrollbars hide when unnecessary and work even with the overlay locked. Click an entry for details.

Switching from History to Monitor restores the data source and query time in the lower-left corner. The monitor checks the session source so a command-line task in a folder named Desktop stays out of the desktop feed.

### Set sounds and quota alerts independently

Under **Sound**, configure **Task alert**, **Lumi press**, and **Lumi impact** separately. For each sound, you can enable or mute it, set the volume from 0 to 100%, import a PCM WAV file, preview it, or restore the default. Muting Lumi leaves the bounce animation enabled.

Upgrading preserves your task sound, volume, and on/off setting. The other two sounds initially inherit that volume and save their settings separately afterward. Use **Quota alerts** in the main menu for low-quota and reset notifications.

### Edit text by area

**Edit → Normal** groups fields under Gauge, List, and History. **Edit → Expanded** adds Title, Monitor, and Status bar. Choose a group and select a field below the preview, or click text in the preview itself. Your existing text and styles carry over.

Monitor adds 13 editable fields. Change the font, size, and style of **Event text** and **Completion text** independently. Keep the `{Event}` placeholder in both fields to display actual project names and file activity.

### Open settings from the tray

Right-click the LumiMeter tray icon to open settings without bringing a hidden overlay to the foreground. Submenus try to open in the same direction near screen edges. When menus overlap, only the topmost one responds to the pointer, so you can keep adjusting volume or magnet strength.

---

| Gauge | List | History |
| --- | --- | --- |
| <img width="892" height="584" alt="Gauge" src="https://github.com/user-attachments/assets/611f046d-175d-4b53-92ba-62dbdeb785b0" /> | <img width="892" height="584" alt="List" src="https://github.com/user-attachments/assets/2dbe2382-4351-426a-a2e3-bb567acaa9d3" /> | <img width="892" height="584" alt="History" src="https://github.com/user-attachments/assets/f49ed04c-427e-4390-8f2d-9f65ae5627bb" /> |

## Highlights

### Get started quickly

- Right-click the overlay to change themes. Click the gear or right-click the tray icon for all settings.
- Read quota through the official Codex component signed in on this PC, use local records as a fallback, or enter percentages manually.

<img width="268" height="730" alt="Settings menu" src="https://github.com/user-attachments/assets/1227c28d-e131-4447-8787-01e2cf54cd08" />

### Three modes, four themes, and custom text and sounds

- Choose Classic, Pine, Starry Sky, or the hidden Polar Night theme.
- Customize task, press, and impact sounds independently under **Sound**.
- Press Lumi in Expanded mode to hear her and see her spring back. Enable **Effects → Lumi impact** to toss and catch her. Adjust **Magnet** to bring her home during flight.
- Use the right sidebar to switch between Gauge, List, and History in Normal or Expanded mode. Expanded also includes Monitor. Select Minimal from the tray menu.
- Open **Edit** to switch the app language and customize quota labels, monitor entries, and scrolling phrases.

<img width="1820" height="1270" alt="Text editor" src="https://github.com/user-attachments/assets/e3c2c118-b785-4d9a-bb99-69c5b27cc935" />

### Animation and focus sessions

- Expanded mode shows a silver PLUS or gold PRO badge based on your plan. Choose 60, 120, 144, or 165 FPS under **Effects → Frame rate**.
- Animations change with the time of day and continue while you drag the overlay.
- Set low-quota and reset notifications under **Quota alerts**. Choose **Focus timer → Custom…** for sessions from one minute to 24 hours.

<img width="660" height="162" alt="Focus timer" src="https://github.com/user-attachments/assets/f5e7df33-9a39-4e5e-91ff-0903e28e1cc5" />

## Quick start

1. Download the Windows x64 ZIP from [Releases](https://github.com/Diao-Ling-Jian/LumiMeter/releases/latest), check its SHA-256 digest, and extract the entire archive to a permanent folder. Keep `LumiMeter.exe` and `LumiStandby.exe` together.
2. If upgrading, turn off **Standby at login** in the old version and exit from the tray. Double-click `LumiMeter.exe`, then switch to ChatGPT. A fresh installation enables standby by default. After an upgrade, re-enable it if desired. To stop standby, turn it off before exiting.
3. Choose a mode and theme in settings. If readings are missing, open **Connection details** and check the signed-in Codex component and workspace. For a temporary display, enter percentages manually. Choose **Refresh → Refresh now** to resume automatic readings.

## Build locally

Run PowerShell from the repository root on Windows x64. The build uses the C# compiler included with .NET Framework and requires no NuGet packages. It does not start the desktop app.

```powershell
.\build.ps1 -Test
.\build.ps1 -Package
```

Temporary build files and the ZIP used by GitHub Actions go into `build`. After committing and tagging a version, run `./release.ps1` to create `releases/LumiMeter-<version>` with separate `源码` (source), `win-x64`, and `LumiGit` folders. On an interactive desktop, the following command checks menus and animations and writes sample screenshots to `build/shots-<version>`.

```powershell
.\build.ps1 -Screenshots
```

The filtered and converted star catalog uses David Nash’s [HYG v4.1](https://github.com/astronexus/HYG-Database/tree/main/hyg) under [CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). The sky map uses fixed projections of representative northern skies and requires no location access.

## Privacy and notices

Monitor shows project names, local records, and file activity in the selected folder. It does not display internal model reasoning. Entries can come from multiple sessions, and unlogged actions may be missing. With local logging disabled, LumiMeter uses window button states to infer task progress and distinguishes pages when possible.

LumiMeter reads available quota through the local `codex.exe app-server`. It never asks you to paste a key. Local snapshot fallback is on by default and may show old readings from a previous account. Disable it under **Data** if needed. After switching accounts, choose **Data → Reconnect after switching accounts**. The Windows package is unsigned and does not include Codex.

Further reading in Chinese · [User guide](docs/使用说明.txt) · [Test report](docs/QA.md) · [Privacy and security](SECURITY.md) · [Changelog](CHANGELOG.md) · [Contributing](CONTRIBUTING.md)

Screenshots use sample data. Refer to the latest release for current behavior. LumiMeter is an independent project unaffiliated with OpenAI. Winter Zip reserves the right of final interpretation.
