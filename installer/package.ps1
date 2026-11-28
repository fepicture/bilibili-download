param(
  [Parameter(Mandatory)]
  [ValidatePattern('^\d+\.\d+\.\d+$')]
  [string]$Version,

  [Parameter(Mandatory)]
  [string]$FFmpegDirectory
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'
$root = Split-Path -Parent $PSScriptRoot
$inputDir = Join-Path $root 'dist\installer-input'
$toolsDir = Join-Path $inputDir 'tools'
$noticesDir = Join-Path $inputDir 'licenses'
New-Item -ItemType Directory -Force -Path $toolsDir,$noticesDir | Out-Null

function Get-PinnedFile([string]$Uri, [string]$File, [string]$Sha256) {
  Invoke-WebRequest -Uri $Uri -OutFile $File
  if ((Get-FileHash -LiteralPath $File -Algorithm SHA256).Hash -ine $Sha256) {
    throw "SHA-256 mismatch for $Uri."
  }
}

$ytDlpVersion = '2026.11.23'
$ytDlpUrl = "https://github.com/yt-dlp/yt-dlp/releases/download/$ytDlpVersion/yt-dlp.exe"
$ytDlpSha = '622ed48023cac1daa52a3bf3a6ac38f03514de214b5f0fa069389fd0f6d17e5c'
Get-PinnedFile $ytDlpUrl (Join-Path $toolsDir 'yt-dlp.exe') $ytDlpSha

$translationUrl = 'https://raw.githubusercontent.com/jrsoftware/issrc/is-6_7_3/Files/Languages/Unofficial/ChineseSimplified.isl'
Invoke-WebRequest -Uri $translationUrl -OutFile (Join-Path $inputDir 'ChineseSimplified.isl')

$licensesUrl = "https://raw.githubusercontent.com/yt-dlp/yt-dlp/$ytDlpVersion"
Invoke-WebRequest -Uri "$licensesUrl/LICENSE" -OutFile (Join-Path $noticesDir 'yt-dlp-LICENSE.txt')
Invoke-WebRequest -Uri "$licensesUrl/THIRD_PARTY_LICENSES.txt" -OutFile (Join-Path $noticesDir 'yt-dlp-THIRD_PARTY_LICENSES.txt')
Invoke-WebRequest -Uri 'https://www.gnu.org/licenses/gpl-3.0.txt' -OutFile (Join-Path $noticesDir 'GPL-3.0.txt')

foreach ($name in 'ffmpeg.exe','ffprobe.exe') {
  Copy-Item -LiteralPath (Join-Path $FFmpegDirectory $name) -Destination $toolsDir
}
Copy-Item -LiteralPath (Join-Path $FFmpegDirectory 'FFmpeg-LGPL-2.1.txt') -Destination $noticesDir
Copy-Item -LiteralPath (Join-Path $root 'THIRD-PARTY.md') -Destination $noticesDir
Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $noticesDir 'Bilibili-Download-Lite-LICENSE.txt')

$compiler = Get-Command ISCC.exe -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Source -First 1
if (-not $compiler) { $compiler = Join-Path ${env:ProgramFiles(x86)} 'Inno Setup 6\ISCC.exe' }
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) { throw 'Inno Setup 6.7 or newer is required.' }

& $compiler "/DAppVersion=$Version" (Join-Path $PSScriptRoot 'setup.iss')
if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed.' }
Get-Item -LiteralPath (Join-Path $root 'dist\Bilibili-Download-Lite-Setup-win-x64.exe') | Select-Object Name,Length
