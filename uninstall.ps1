param([string]$GameDirectory = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$game = (Resolve-Path -LiteralPath $GameDirectory).Path
if (Get-Process AlwasAwakening -ErrorAction SilentlyContinue) { throw 'Exit Alwa''s Awakening first.' }
$dll = Join-Path $game 'version.dll'
$data = Join-Path $game 'AlwasAwakeningZH'
$marker = Join-Path $data '.installed-sha256'
if ((Test-Path -LiteralPath $data) -and (Test-Path -LiteralPath $marker) -and (Test-Path -LiteralPath $dll)) {
    $expected = (Get-Content -LiteralPath $marker -Raw).Trim()
    $actual = (Get-FileHash -LiteralPath $dll -Algorithm SHA256).Hash
    if ($expected -eq $actual) {
        Remove-Item -LiteralPath $dll -Force
        Remove-Item -LiteralPath $data -Recurse -Force
        Write-Output 'Patch files removed.'
    } else {
        throw 'version.dll no longer matches the installed patch; leaving game files untouched.'
    }
} else {
    throw 'Install marker missing; refusing to remove files. Verify the game files with Steam if needed.'
}
