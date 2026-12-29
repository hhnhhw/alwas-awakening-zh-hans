param(
    [Parameter(Mandatory=$true)][string]$GameDirectory,
    [string]$Installer = (Join-Path (Split-Path -Parent $PSScriptRoot) 'dist\AlwasAwakening_ZH-Hans_Setup_v1.1.0.exe'),
    [switch]$CheckSteamDiscovery
)
$ErrorActionPreference = 'Stop'
$game = (Resolve-Path -LiteralPath $GameDirectory).Path
if (Get-Process AlwasAwakening -ErrorAction SilentlyContinue) { throw 'Close Alwa''s Awakening before running the smoke test.' }
$assembly = [Reflection.Assembly]::LoadFile((Resolve-Path -LiteralPath $Installer).Path)
$patch = $assembly.GetType('AlwaZhHansInstaller.PatchInstaller', $true)
$locator = $assembly.GetType('AlwaZhHansInstaller.SteamLocator', $true)
$flags = [Reflection.BindingFlags]'Static, NonPublic'
function Call-Installer([string]$name, [string]$directory) {
    $patch.GetMethod($name, $flags).Invoke($null, [object[]]@($directory))
}
function Require([bool]$condition, [string]$message) {
    if (-not $condition) { throw $message }
}
$resources = @('version.dll','zh-Hans.txt','misaki_gothic_2nd.bdf','zh-Hans-extra.bdf','misaki.txt','NOTO-OFL.txt','PATCH-LICENSE.txt') | ForEach-Object { 'AlwaPayload.' + $_ }
Require (-not (Compare-Object @($assembly.GetManifestResourceNames() | Sort-Object) @($resources | Sort-Object))) 'Unexpected embedded resources.'
if ($CheckSteamDiscovery) {
    $paths = @($locator.GetMethod('FindGameDirectories',$flags).Invoke($null,$null))
    Require ($paths -contains $game) ('Steam discovery did not return: ' + $game)
    'PASS: found the live Steam game folder (read-only).'
}
$root = Split-Path -Parent $PSScriptRoot
$test = Join-Path $root ('build\installer-smoke-' + [Guid]::NewGuid().ToString('N'))
$copy = Join-Path $test 'Test game copy'
$originals = @('AlwasAwakening.exe','AlwasAwakening_Data\Managed\Assembly-CSharp.dll','AlwasAwakening_Data\resources.assets')
New-Item -ItemType Directory -Path $copy -Force | Out-Null
try {
    foreach ($name in $originals) {
        $target = Join-Path $copy $name
        New-Item -ItemType Directory -Path (Split-Path -Parent $target) -Force | Out-Null
        Copy-Item -LiteralPath (Join-Path $game $name) -Destination $target
    }
    $dll = Join-Path $copy 'version.dll'
    $data = Join-Path $copy 'AlwasAwakeningZH'
    Require (Call-Installer Install $copy) 'Fresh install did not complete.'
    Require ((Call-Installer State $copy).ToString() -eq 'Installed') 'Could not identify installed patch.'
    Require (-not (Call-Installer Install $copy)) 'Install was not idempotent.'
    Require ((Get-FileHash -LiteralPath $dll).Hash -eq 'F7E4AC0033A147C13C6EFBD0F4B268B16D261B9B6186B5B7D5847C3844E50084') 'Installed DLL hash mismatch.'
    $translation = Join-Path $data 'zh-Hans.txt'
    $originalTranslation = [IO.File]::ReadAllBytes($translation)
    Add-Content -LiteralPath $translation -Value '# Keep this user edit.'
    $modifiedHash = (Get-FileHash -LiteralPath $translation).Hash
    $refused = $false
    try { Call-Installer Uninstall $copy | Out-Null } catch { $refused = $true }
    Require ($refused -and (Test-Path -LiteralPath $dll) -and (Test-Path -LiteralPath $translation) -and ((Get-FileHash -LiteralPath $translation).Hash -eq $modifiedHash)) 'Uninstall did not protect an edited translation.'
    [IO.File]::WriteAllBytes($translation, $originalTranslation)
    Remove-Item -LiteralPath (Join-Path $data '.installed-sha256')
    Require ((Call-Installer State $copy).ToString() -eq 'Installed') 'Legacy install was not recognized.'
    $extra = Join-Path $data 'keep.txt'
    Set-Content -LiteralPath $extra -Value 'Do not remove me.'
    $refused = $false
    try { Call-Installer Uninstall $copy | Out-Null } catch { $refused = $true }
    Require ($refused -and (Test-Path -LiteralPath $extra) -and (Test-Path -LiteralPath $dll)) 'Uninstall did not protect an unknown file.'
    Remove-Item -LiteralPath $extra
    Require (Call-Installer Uninstall $copy) 'Uninstall did not complete.'
    Require ((Call-Installer State $copy).ToString() -eq 'Absent') 'Patch files were left behind.'
    Set-Content -LiteralPath $dll -Value 'Another mod.'
    $before = (Get-FileHash -LiteralPath $dll).Hash
    $refused = $false
    try { Call-Installer Install $copy | Out-Null } catch { $refused = $true }
    Require ($refused -and ((Get-FileHash -LiteralPath $dll).Hash -eq $before) -and (-not (Test-Path -LiteralPath $data))) 'Existing mod was not protected.'
    Remove-Item -LiteralPath $dll
    foreach ($name in $originals) {
        Require ((Get-FileHash -LiteralPath (Join-Path $copy $name)).Hash -eq (Get-FileHash -LiteralPath (Join-Path $game $name)).Hash) ('Original file changed: ' + $name)
    }
    Add-Content -LiteralPath (Join-Path $copy 'AlwasAwakening_Data\resources.assets') -Value 'Unsupported build test.'
    $refused = $false
    try { Call-Installer Install $copy | Out-Null } catch { $refused = $true }
    Require ($refused -and (-not (Test-Path -LiteralPath $data)) -and (-not (Test-Path -LiteralPath $dll))) 'Wrong-version install did not fail safely.'
    'PASS: embedded resources, fresh install, repeat install, legacy install detection, extra-file safeguard, uninstall, mod conflict, original data preservation, and wrong-version rejection.'
} finally { Remove-Item -LiteralPath $test -Recurse -Force }
