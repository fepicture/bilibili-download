# Bilibili Download Lite

适合偶尔保存单个 B 站普通视频的 Windows 10／11 x64 便携工具。粘贴链接、分享文案或 BV／av 号，选保存目录和格式，再点「开始下载」。支持指定分 P、视频 MP4 和仅音频 M4A。可用画质取决于访客能访问的媒体流。

从 [Releases](https://github.com/fepicture/bilibili-download/releases) 下载 `Bilibili-Download-Lite-win-x64.exe`。该文件是应用本体，下载组件按下面的方式单独准备。

## 安装下载组件

1. 从 [yt-dlp 官方 Releases](https://github.com/yt-dlp/yt-dlp/releases/latest) 下载 Windows x64 的 `yt-dlp.exe`，放在应用旁边，或者放进应用旁的 `tools` 文件夹。系统 PATH 已有 `yt-dlp.exe` 时可以直接用它。
2. MP4 的画面和声音分开提供时，需要 [FFmpeg](https://ffmpeg.org/download.html#build-windows)。将 Windows 版里的 `ffmpeg.exe` 和 `ffprobe.exe` 放在同一个目录。应用会检查自身目录、旁边的 `tools` 文件夹和系统 PATH。仅音频模式直接保存站点提供的 M4A。
3. 双击应用，填入一个你有权保存的公开普通视频。软件按单个视频工作，支持链接中的 `?p=2` 等分 P 参数。

不登录时，支持的格式随 B 站对访客的访问权限变化。遇到 HTTP 412、限流或地区错误，窗口会保留 yt-dlp 的原始提示。更换同目录的 `yt-dlp.exe` 即可更新解析器。下载失败时，已写入的临时数据留给下载器重试。

## 构建与发布

Windows 自带的 .NET Framework 工具链可以用 PowerShell 构建。用桌面版 Windows PowerShell 或 PowerShell 7 在仓库目录运行：

```powershell
& .\build.ps1 -Version 1.1.0
```

脚本编译 WinForms 程序、验证链接和进程参数、模拟 MP4/M4A 落盘，并在 `dist` 生成 EXE 和 SHA-256。推送 `v1.2.3` 形式的标签后，[Release workflow](.github/workflows/release.yml) 在 GitHub 的标准 Windows runner 上执行相同步骤并发布文件。

上游是 [lecepin/bilibili-download](https://github.com/lecepin/bilibili-download)。旧 Electron 实现保留在 Git 历史中，原版在 [上游 Releases](https://github.com/lecepin/bilibili-download/releases)。
