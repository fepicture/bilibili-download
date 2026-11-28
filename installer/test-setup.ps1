$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$setup = (Resolve-Path (Join-Path $root 'dist\Bilibili-Download-Lite-Setup-win-x64.exe')).Path
$fixtureDir = Join-Path $root 'tests\media'
$temp = Join-Path ([IO.Path]::GetTempPath()) ('Bili setup test ' + [guid]::NewGuid().ToString('N'))
$app = Join-Path $temp 'installed'
New-Item -ItemType Directory -Path $temp -Force | Out-Null

$log = Join-Path $temp 'install.log'
$setupArgs = @('/VERYSILENT', '/SUPPRESSMSGBOXES', '/NORESTART', '/SP-', '/LANG=chinesesimplified',
  ('/DIR="{0}"' -f $app), ('/LOG="{0}"' -f $log))
$result = Start-Process -FilePath $setup -ArgumentList $setupArgs -WindowStyle Hidden -Wait -PassThru
if ($result.ExitCode -ne 0) {
  if (Test-Path -LiteralPath $log) { Get-Content -LiteralPath $log -Tail 35 }
  throw "Installer exited with $($result.ExitCode)."
}

$appExe = Join-Path $app 'Bilibili-Download-Lite-win-x64.exe'
$toolsDir = Join-Path $app 'tools'
$downloader = Join-Path $toolsDir 'yt-dlp.exe'
$ffmpeg = Join-Path $toolsDir 'ffmpeg.exe'
$ffprobe = Join-Path $toolsDir 'ffprobe.exe'
$license = Join-Path $app 'licenses\THIRD-PARTY.md'
foreach ($path in $appExe,$downloader,$ffmpeg,$ffprobe,$license) {
  if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing installed file: $path." }
}

& $downloader --version
if ($LASTEXITCODE -ne 0) { throw 'Installed yt-dlp could not start.' }

$output = Join-Path $temp 'joined.mp4'
& $ffmpeg -hide_banner -loglevel error -nostdin -y -i (Join-Path $fixtureDir 'video.mp4') -i (Join-Path $fixtureDir 'audio.m4a') -c copy -map 0:v:0 -map 1:a:0 -movflags +faststart $output
if ($LASTEXITCODE -ne 0) { throw 'Installed FFmpeg could not merge the two fixture streams.' }

$probe = & $ffprobe -v error -show_entries 'stream=codec_type,codec_name' -of json $output
if ($LASTEXITCODE -ne 0) { throw 'Installed ffprobe could not read output.' }
$streams = ($probe | ConvertFrom-Json).streams
if (($streams.codec_name | Sort-Object) -join ',' -ne 'aac,h264') { throw 'Merged MP4 did not contain the expected streams.' }

$uninstaller = Join-Path $app 'unins000.exe'
if (-not (Test-Path -LiteralPath $uninstaller -PathType Leaf)) { throw 'Missing uninstaller.' }
$result = Start-Process -FilePath $uninstaller -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -WindowStyle Hidden -Wait -PassThru
if ($result.ExitCode -ne 0 -or (Test-Path -LiteralPath $appExe) -or (Test-Path -LiteralPath $downloader)) {
  throw 'Uninstall did not remove the installed program and its downloader.'
}
'Offline setup, media merge and uninstall passed.'
