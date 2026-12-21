# LumiMeter 1.2 自检

Windows x64，.NET Framework。运行 `./build.ps1 -Screenshots -Package` 通过 1,290 项断言，其中 900 项是进度条像素比对。使用示例数据，未查询真实账号。

- 模拟 FREE 套餐缺失、无效和零余额读数，验证套餐与额度分开返回、单窗口和双窗口排序。检查静态灰色徽章。
- [30 天单表盘](images/free-month.png) · [暂无读数](images/free-empty.png) · [列表](images/free-list.png) · [足迹](images/free-history.png)
- 足迹页以两条自定义短句验证 5 秒切换、留空隐藏和左右区域互不重叠。
- 检查 05:30 至 18:00 逐分钟太阳坐标，确认向右单调移动，正午最高。按固定本地时段模拟，不依赖定位。
- 在测试窗口设置拖动状态后，350 毫秒内记录到 22 次重绘。没有测量实际显示器帧率或跨屏拖动。
- 按压测试比对嵌入音效与播放器数据。输入 MP3 和输出 WAV 统一解码为 44.1 kHz 单声道 PCM 后 SHA-256 相同，未用扬声器试听。

| 08:00 | 12:00 | 17:00 |
| --- | --- | --- |
| ![早晨](images/sun-8.png) | ![正午](images/sun-12.png) | ![傍晚](images/sun-17.png) |

![足迹滚动短句](images/pine.png)
