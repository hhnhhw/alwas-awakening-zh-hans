param(
    [Parameter(Mandatory=$true)][string]$GameDirectory,
    [string]$SdkVersion = '10.0.26100.0',
    [string]$MingwInclude
)
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$game = (Resolve-Path -LiteralPath $GameDirectory).Path
$managed = Join-Path $game 'AlwasAwakening_Data\Managed'
$build = Join-Path $root 'build'
New-Item -ItemType Directory -Force -Path $build | Out-Null
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v3.5\csc.exe'
$net2 = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v2.0.50727'
$net35 = Join-Path ${env:ProgramFiles(x86)} 'Reference Assemblies\Microsoft\Framework\v3.5\System.Core.dll'
$sdkRoot = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10'
$sdkLib = Join-Path $sdkRoot "Lib\$SdkVersion"
$sdkInc = Join-Path $sdkRoot "Include\$SdkVersion"
if (-not $MingwInclude) {
    $bin = Split-Path (Get-Command gcc.exe).Source -Parent
    $MingwInclude = Join-Path (Split-Path $bin -Parent) 'x86_64-w64-mingw32\include'
}
function Invoke-Checked([string]$Tool, [string[]]$ToolArgs) {
    & $Tool @ToolArgs
    if ($LASTEXITCODE -ne 0) { throw "$Tool failed ($LASTEXITCODE)." }
}
$dll = Join-Path $build 'AlwasAwakeningZH.dll'
$native = Join-Path $build 'version.dll'
$refs = @((Join-Path $net2 'mscorlib.dll'),(Join-Path $net2 'System.dll'),$net35)
$refs += @('UnityEngine','UnityEngine.UI','Assembly-CSharp','Rewired_Core') | ForEach-Object { Join-Path $managed "$_.dll" }
foreach ($file in $refs + @($csc)) { if (-not (Test-Path -LiteralPath $file -PathType Leaf)) { throw "Missing dependency: $file" } }
$cs = @('/nologo','/utf8output','/nostdlib','/unsafe','/optimize+','/target:library','/platform:x86','/define:X86','/codepage:65001',('/out:'+$dll))
$cs += $refs | ForEach-Object { '/r:' + $_ }
$cs += @('Layout.cs','Hook.cs','Patch.cs') | ForEach-Object { Join-Path $root "src\$_" }
$rsp = Join-Path $build 'compile.rsp'
[IO.File]::WriteAllLines($rsp,($cs | ForEach-Object {'"'+$_+'"'}),[Text.UTF8Encoding]::new($true))
Invoke-Checked $csc @('/noconfig',('@'+$rsp))
$bytes = [IO.File]::ReadAllBytes($dll)
$embedded = Join-Path $build 'managed.c'
$ManagedC = 'const unsigned char managed_dll[]={' + [string]::Join(',', [string[]]($bytes | ForEach-Object {[string]$_})) + "};`nconst unsigned int managed_dll_size=$($bytes.Length);`n"
[IO.File]::WriteAllText($embedded,$ManagedC,[Text.UTF8Encoding]::new($false))
$objects = @()
foreach ($source in @((Join-Path $root 'src\main.c'),(Join-Path $root 'src\proxy.c'),$embedded)) {
    $obj = Join-Path $build (([IO.Path]::GetFileNameWithoutExtension($source))+'.obj')
    Invoke-Checked 'clang.exe' @('--target=i686-w64-windows-gnu','-Wno-pragma-pack','-I',$MingwInclude,'-O2','-c',$source,'-o',$obj)
    $objects += $obj
}
$res = Join-Path $build 'version.res'
Invoke-Checked 'llvm-rc.exe' @('/C','65001','/I',(Join-Path $sdkInc 'um'),'/I',(Join-Path $sdkInc 'shared'),'/I',(Join-Path $sdkInc 'ucrt'),'/FO',$res,(Join-Path $root 'src\version.rc'))
Invoke-Checked 'lld-link.exe' (@('/dll','/machine:x86','/nodefaultlib','/entry:DllMain@12',('/out:'+$native),('/def:'+(Join-Path $root 'src\version.def'))) + $objects + @($res,(Join-Path $sdkLib 'um\x86\kernel32.lib'),(Join-Path $sdkLib 'ucrt\x86\ucrt.lib')))
Get-FileHash -LiteralPath $native -Algorithm SHA256
