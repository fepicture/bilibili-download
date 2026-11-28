param(
  [ValidatePattern('^\d+\.\d+\.\d+$')]
  [string]$Version = '1.1.0'
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler -PathType Leaf)) {
  throw 'The 64-bit .NET Framework C# compiler is required.'
}
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $dist -Force | Out-Null
$versionSource = Join-Path $dist 'AssemblyVersion.cs'
[IO.File]::WriteAllLines($versionSource, @(
  'using System.Reflection;'
  '[assembly: AssemblyTitle("Bilibili Download Lite")]'
  '[assembly: AssemblyProduct("Bilibili Download Lite")]'
  ('[assembly: AssemblyFileVersion("{0}.0")]' -f $Version)
  ('[assembly: AssemblyVersion("{0}.0")]' -f $Version)
  ('[assembly: AssemblyInformationalVersion("{0}")]' -f $Version)
))
$exe = Join-Path $dist 'Bilibili-Download-Lite-win-x64.exe'
$shared = @('/nologo', '/platform:x64', '/warnaserror+', '/codepage:65001', '/reference:System.Net.Http.dll')
$engineSource = Join-Path $root 'native\Downloader.cs'
& $compiler @shared /target:winexe /optimize+ "/out:$exe" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll $engineSource (Join-Path $root 'native\Program.cs') $versionSource
if ($LASTEXITCODE -ne 0) { throw 'Desktop build failed.' }

$tests = Join-Path $dist 'EngineTests.exe'
& $compiler @shared /target:exe "/out:$tests" $engineSource (Join-Path $root 'tests\EngineTests.cs')
if ($LASTEXITCODE -ne 0) { throw 'Tests did not compile.' }
& $tests
if ($LASTEXITCODE -ne 0) { throw 'Download engine tests failed.' }

$file = Get-Item -LiteralPath $exe
if ($file.Length -ge 1MB) { throw 'The portable executable exceeded 1 MiB.' }
$sha256 = (Get-FileHash -LiteralPath $exe -Algorithm SHA256).Hash.ToLowerInvariant()
Set-Content -LiteralPath (Join-Path $dist 'SHA256SUMS.txt') -Value "$sha256  $($file.Name)" -Encoding ascii
"Built $($file.Name) ($($file.Length) bytes)"
