# LumiMeter 发版约定

- 除非另有指定，默认发布测试版。上一版为 1.xPre-n 时只递增测试序号，例如 1.4Pre-1 → 1.4Pre-2。上一版为正式版时次版本加一、测试序号从 1 开始，例如 1.6 → 1.7Pre-1。用户明确指定的版本号优先。
- 每次从上一版最新提交的 README.md 开始，保留原有排版、图片链接和章节顺序。将上一版的「## X.Y更新内容」整段替换为当前版的更新，不累积旧版更新。同步更正受功能变化影响的描述。历史更新保留在 CHANGELOG.md。
- 每版保留独立的本地 Git 仓库，包含 GitHub Actions 配置。更新文档与测试，提交并标记版本，导出可运行的 Windows 压缩包、源码和完整 Git bundle。仅在用户要求时推送远端。
- README 的当前版本更新应具体说明问题表现、修复后的操作方式和需要注意的显示变化。发行文件统一收纳到工作区 `releases/LumiMeter-版本号`，其中分置源码、win-x64、LumiGit。LumiGit 目录中每版提供可双击的 LumiGit.exe、同级 LumiMeter 独立仓库和完整 Git bundle。提交并标记版本后运行 .\release.ps1 生成和检查本地发行目录。`build` 仅放临时编译和测试产物。`releases` 不加入 Git 仓库。
- GitHub Release 标题只写版本号，如 `1.5Pre-4` 或 `1.5`，不加 LumiMeter 或 v 前缀。
- 预发布版勾选 Pre-release，按 [1.5Pre-4](https://github.com/Diao-Ling-Jian/LumiMeter/releases/tag/1.5Pre-4) 排版。正文直接以当版中文更新项目符号列表开头，空一行写「下载下方的 LumiMeter-版本号-win-x64.zip 并完整解压。先退出旧版，再双击 LumiMeter.exe。请将 LumiStandby.exe 保留在同一目录。」再空一行写 SHA-256，换行放实际压缩包的小写校验值。上传对应的 win-x64 压缩包并核对校验值。
- 正式版参照 [1.4](https://github.com/Diao-Ling-Jian/LumiMeter/releases/tag/v1.4) 的正文，以「## 版本号 更新内容」开头，按功能使用三级标题，分段详述操作方式和显示变化。
