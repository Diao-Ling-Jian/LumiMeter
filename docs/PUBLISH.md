# 发布 LumiMeter

本次正式构建的版本为 1.3，使用 v1.3-hotfix 标签。旧 v1.3 和 v1.3-final 已保留，不能用它发布本次构建。

沿用上一版最新 README 的标题、分隔线、表格和图片。用当前版本的更新段落替换上一版更新，将历史内容留在 CHANGELOG.md。

在 Windows 上运行 `./build.ps1 -Screenshots -Package`，检查示例截图和测试结果。将 build 目录中的发行压缩包及 SHA-256 校验文件作为 GitHub Release 附件。仓库中只提交源码、资源、示例截图和文档，不提交账号信息或本机配置。
