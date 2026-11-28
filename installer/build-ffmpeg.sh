#!/usr/bin/env bash
set -euo pipefail

output="$(realpath -m "$1")"
version=8.1.3
archive="ffmpeg-$version.tar.xz"
sha256=7138d28c96d9d3e3af4ee3d8cad72741f8ffb40da90c1112235dea3ecd3178a3
work="$(mktemp -d)"
trap 'rm -rf -- "$work"' EXIT
cd "$work"

curl --fail --silent --show-error --location --retry 3 "https://ffmpeg.org/releases/$archive" --output "$archive"
printf '%s  %s\n' "$sha256" "$archive" | sha256sum --check --strict
tar -xf "$archive"
cd "ffmpeg-$version"

# yt-dlp downloads the streams. This build only probes and remuxes local media.
./configure \
  --target-os=mingw32 --arch=x86_64 --cross-prefix=x86_64-w64-mingw32- \
  --enable-cross-compile --enable-small --extra-ldflags=-static \
  --disable-autodetect --disable-everything --disable-debug --disable-doc \
  --disable-network --disable-ffplay --disable-avdevice --disable-x86asm \
  --enable-protocol=file,pipe \
  --enable-demuxer=mov,matroska,aac \
  --enable-muxer=mp4,ipod,matroska,adts,null \
  --enable-decoder=aac,alac,flac,opus,h264,hevc,av1,vp9 \
  --enable-parser=aac,h264,hevc,av1,vp9,opus \
  --enable-bsf=aac_adtstoasc,extract_extradata,h264_mp4toannexb,hevc_mp4toannexb,av1_frame_merge,vp9_superframe \
  --enable-filter=aresample

make -j"$(nproc)" ffmpeg.exe ffprobe.exe
mkdir -p "$output"
cp ffmpeg.exe ffprobe.exe "$output/"
cp COPYING.LGPLv2.1 "$output/FFmpeg-LGPL-2.1.txt"
