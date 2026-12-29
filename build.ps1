# Tes logika, lalu build HonorConfirm.dll. Memakai compiler bawaan Windows, tidak perlu Visual Studio.
#   .\build.ps1 -GameDir "D:\Games\Red Dead Redemption 2"            tes + build
#   .\build.ps1 -GameDir "D:\Games\Red Dead Redemption 2" -Zip v2.0  tes + build + zip rilis
#   .\build.ps1 -TestsOnly                                           tes logika saja, tidak perlu game
param([string]$GameDir = $env:RDR2_DIR, [string]$Zip, [switch]$TestsOnly)
$ErrorActionPreference = 'Stop'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$root = $PSScriptRoot
$out = Join-Path $root 'build'
New-Item -ItemType Directory -Force $out | Out-Null
$logic = 'HonorEngine', 'Config', 'GameHash', 'HoldInput', 'AnswerButton', 'HonorCard' | ForEach-Object { "$root\src\$_.cs" }

& $csc /nologo /warn:4 /target:exe "/out:$out\EngineTests.exe" /r:System.Windows.Forms.dll $logic "$root\tests\EngineTests.cs"
if ($LASTEXITCODE) { throw 'Tes gagal di-compile' }
Copy-Item "$root\HonorConfirm.ini" $out -Force
& "$out\EngineTests.exe"
if ($LASTEXITCODE) { throw 'Ada tes yang gagal' }
if ($TestsOnly) { return }

if (-not $GameDir) { throw 'Isi -GameDir dengan folder RDR2, atau atur environment variable RDR2_DIR.' }
$api = Join-Path $GameDir 'ScriptHookRDRNetAPI.dll'
if (-not (Test-Path -LiteralPath $api)) { throw "ScriptHookRDR2DotNet-V2 tidak ditemukan di $GameDir" }

& $csc /nologo /warn:4 /target:exe /platform:x64 /unsafe "/out:$out\ApiTests.exe" "/r:$api" "$root\tests\ApiTests.cs"
if ($LASTEXITCODE) { throw 'Tes API gagal di-compile' }
Copy-Item -LiteralPath $api $out -Force
& "$out\ApiTests.exe"
if ($LASTEXITCODE) { throw 'Konversi argumen native salah' }

$game = 'GameCanvas', 'GamePrompts', 'HonorConfirmScript' | ForEach-Object { "$root\src\$_.cs" }
& $csc /nologo /warn:4 /target:library /platform:x64 /unsafe /optimize+ "/out:$out\HonorConfirm.dll" /r:System.Windows.Forms.dll "/r:$api" "/r:$GameDir\ScriptHookRDRDotNet.asi" $logic $game
if ($LASTEXITCODE) { throw 'Mod gagal di-compile' }
Get-Item "$out\HonorConfirm.dll" | Select-Object FullName, Length

if ($Zip) {
    # Isi zip tinggal diekstrak ke folder game. Compress-Archive menulis "\" di nama file, yang tidak standar.
    Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem
    $package = "$out\HonorConfirm-$Zip.zip"
    if (Test-Path -LiteralPath $package) { Remove-Item -LiteralPath $package }
    $archive = [IO.Compression.ZipFile]::Open($package, 'Create')
    try {
        foreach ($file in "$out\HonorConfirm.dll", "$root\HonorConfirm.ini") {
            [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive, $file, 'scripts/' + (Split-Path $file -Leaf))
        }
    } finally { $archive.Dispose() }
    Get-FileHash $package | Select-Object Hash, Path
}
