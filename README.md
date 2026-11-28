# Bilibili Download Lite

适合偶尔保存单个 B 站普通视频的 Windows 10／11 x64 下载器。

## 使用方法

1. [下载安装程序](https://github.com/fepicture/bilibili-download/releases/latest/download/Bilibili-Download-Lite-Setup-win-x64.exe)，双击运行。安装程序已包含 yt-dlp、FFmpeg 和 ffprobe，安装过程可以离线完成。
2. 从开始菜单打开 Bilibili Download Lite。粘贴链接、分享文案或 BV／av 号，选保存目录和格式，再点「开始下载」。支持指定分 P、保存 MP4 或仅保存 M4A 音频。
3. 需要卸载时，在 Windows 的「已安装的应用」中选择 Bilibili Download Lite。已下载的媒体留在你选择的保存目录。

可用画质取决于访客能访问的媒体流。遇到 HTTP 412、限流或地区错误，窗口会保留 yt-dlp 的提示。升级时运行新版安装程序即可。

## 构建与发布

推送 `v1.2.3` 形式的标签后，[GitHub Actions](.github/workflows/release.yml) 会构建 FFmpeg、编译 WinForms 程序并生成完整安装包。它会在 Windows runner 上验证离线安装、音视频合并和卸载，通过后发布安装文件。也可以从 Actions 页面手动运行流程来验证构建。

仅编译界面和运行下载逻辑测试时，可以在 Windows PowerShell 或 PowerShell 7 运行：

```powershell
& .\build.ps1 -Version 1.2.0
```

[第三方许可证与对应源代码](THIRD-PARTY.md)。本项目 fork 自 [lecepin/bilibili-download](https://github.com/lecepin/bilibili-download)。
