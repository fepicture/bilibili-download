# Third-party components

Bilibili Download Lite invokes yt-dlp and FFmpeg as separate Windows programs. They are installed in the application's `tools` directory. Their license texts and notices are in the installed `licenses` directory.

- **yt-dlp 2026.11.23** is the official Windows x64 executable. The upstream project distributes this executable under GPL-3.0-or-later due to bundled libraries. The exact [release and source tarball](https://github.com/yt-dlp/yt-dlp/releases/tag/2026.11.23), [source revision and build instructions](https://github.com/yt-dlp/yt-dlp/tree/2026.11.23), and [bundled component notices](https://github.com/yt-dlp/yt-dlp/blob/2026.11.23/THIRD_PARTY_LICENSES.txt) are available from upstream.
- **FFmpeg and ffprobe 8.1.3** are built from the unmodified [FFmpeg source archive](https://ffmpeg.org/releases/ffmpeg-8.1.3.tar.xz). The archive's SHA-256 is recorded in [the build script](installer/build-ffmpeg.sh), which contains the complete configure and build commands. The bundled builds are licensed under LGPL-2.1-or-later. They provide local media probing and remuxing.
