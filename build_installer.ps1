param(
    [Parameter(Mandatory=$true)][string]$PatchDll
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$dllPath = (Resolve-Path -LiteralPath $PatchDll).Path
$expected = 'F7E4AC0033A147C13C6EFBD0F4B268B16D261B9B6186B5B7D5847C3844E50084'
if ((Get-FileHash -LiteralPath $dllPath -Algorithm SHA256).Hash -ne $expected) {
    throw 'Use the tested v1.0.0 patch DLL (payload/version.dll inside the v1.0.0 release ZIP).'
}
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force -Path $dist | Out-Null
$out = Join-Path $dist 'AlwasAwakening_ZH-Hans_Setup_v1.1.0.exe'
$args = @('/nologo','/target:winexe','/platform:anycpu','/codepage:65001','/optimize+',('/out:' + $out),('/win32manifest:' + (Join-Path $root 'installer\app.manifest')), '/r:System.Windows.Forms.dll', '/r:System.Drawing.dll')
$resources = [ordered]@{
    'version.dll' = $dllPath
    'zh-Hans.txt' = (Join-Path $root 'text\zh-Hans.txt')
    'misaki_gothic_2nd.bdf' = (Join-Path $root 'fonts\misaki_gothic_2nd.bdf')
    'zh-Hans-extra.bdf' = (Join-Path $root 'fonts\zh-Hans-extra.bdf')
    'misaki.txt' = (Join-Path $root 'fonts\misaki.txt')
    'NOTO-OFL.txt' = (Join-Path $root 'fonts\NOTO-OFL.txt')
    'PATCH-LICENSE.txt' = (Join-Path $root 'LICENSE')
}
foreach ($item in $resources.GetEnumerator()) { $args += '/resource:' + $item.Value + ',AlwaPayload.' + $item.Key }
$args += @('Program.cs','SteamLocator.cs','PatchInstaller.cs') | ForEach-Object { Join-Path $root ('installer\' + $_) }
& $csc @args
if ($LASTEXITCODE -ne 0) { throw "Installer compilation failed ($LASTEXITCODE)." }
Get-FileHash -LiteralPath $out -Algorithm SHA256
