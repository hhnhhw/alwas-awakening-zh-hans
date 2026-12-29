param([string]$GameDirectory = $PSScriptRoot)
$ErrorActionPreference = 'Stop'
$game = (Resolve-Path -LiteralPath $GameDirectory).Path
$exe = Join-Path $game 'AlwasAwakening.exe'
if (-not (Test-Path -LiteralPath $exe -PathType Leaf)) { throw 'Specify the folder containing AlwasAwakening.exe with -GameDirectory.' }
if (Get-Process AlwasAwakening -ErrorAction SilentlyContinue) { throw 'Exit Alwa''s Awakening first.' }
$payload = Join-Path $PSScriptRoot 'payload'
$sourceDll = Join-Path $payload 'version.dll'
$sourceData = Join-Path $payload 'AlwasAwakeningZH'
$targetDll = Join-Path $game 'version.dll'
$targetData = Join-Path $game 'AlwasAwakeningZH'
$sourceFiles = @('zh-Hans.txt','misaki_gothic_2nd.bdf','zh-Hans-extra.bdf','misaki.txt','NOTO-OFL.txt','PATCH-LICENSE.txt')
if (-not (Test-Path -LiteralPath $sourceDll -PathType Leaf)) { throw 'Missing payload/version.dll. Use the ZIP from GitHub Releases.' }
foreach ($name in $sourceFiles) {
    if (-not (Test-Path -LiteralPath (Join-Path $sourceData $name) -PathType Leaf)) { throw "Missing payload file: $name" }
}
foreach ($file in @($exe, $sourceDll)) {
    $reader = [IO.BinaryReader]::new([IO.File]::OpenRead($file))
    try {
        if ($reader.ReadUInt16() -ne 0x5A4D) { throw "Invalid PE file: $file" }
        $reader.BaseStream.Position = 0x3c
        $offset = $reader.ReadInt32()
        $reader.BaseStream.Position = $offset
        if (($reader.ReadUInt32() -ne 0x4550) -or ($reader.ReadUInt16() -ne 0x14c)) { throw "Expected a 32-bit Windows PE file: $file" }
    } finally { $reader.Dispose() }
}
if ((Test-Path -LiteralPath $targetDll) -or (Test-Path -LiteralPath $targetData)) { throw 'A version.dll or AlwasAwakeningZH folder already exists. Nothing was overwritten.' }
$expected = (Get-FileHash -LiteralPath $sourceDll -Algorithm SHA256).Hash
$stage = Join-Path $game ('.alwa-zh-stage-' + [Guid]::NewGuid().ToString('N'))
$stagedData = Join-Path $stage 'data'
$stagedDll = Join-Path $stage 'version.dll'
$createdData = $false
try {
    New-Item -ItemType Directory -Path $stagedData | Out-Null
    foreach ($name in $sourceFiles) { Copy-Item -LiteralPath (Join-Path $sourceData $name) -Destination $stagedData }
    Copy-Item -LiteralPath $sourceDll -Destination $stagedDll
    if ((Get-FileHash -LiteralPath $stagedDll -Algorithm SHA256).Hash -ne $expected) { throw 'Staged DLL failed verification.' }
    Set-Content -LiteralPath (Join-Path $stagedData '.installed-sha256') -Value $expected -Encoding ASCII
    [IO.Directory]::Move($stagedData, $targetData)
    $createdData = $true
    [IO.File]::Move($stagedDll, $targetDll)
} catch {
    if ($createdData) { Remove-Item -LiteralPath $targetData -Recurse -Force }
    throw
} finally {
    if (Test-Path -LiteralPath $stage) { Remove-Item -LiteralPath $stage -Recurse -Force }
}
Write-Output "Installed Chinese patch to $game. Start the game from Steam."
