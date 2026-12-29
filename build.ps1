# Tes logika, lalu build HonorConfirm.dll. Memakai compiler bawaan Windows, tidak perlu Visual Studio.
param([string]$GameDir = $env:RDR2_DIR)
$ErrorActionPreference = 'Stop'
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$root = $PSScriptRoot
$out = Join-Path $root 'build'
New-Item -ItemType Directory -Force $out | Out-Null

& $csc /nologo /warn:4 /target:exe "/out:$out\EngineTests.exe" /r:System.Windows.Forms.dll "$root\src\HonorEngine.cs" "$root\src\Config.cs" "$root\src\GameHash.cs" "$root\tests\EngineTests.cs"
if ($LASTEXITCODE) { throw 'Tes gagal di-compile' }
Copy-Item "$root\HonorConfirm.ini" $out -Force
& "$out\EngineTests.exe"
if ($LASTEXITCODE) { throw 'Ada tes yang gagal' }

& $csc /nologo /warn:4 /target:exe /platform:x64 /unsafe "/out:$out\ApiTests.exe" "/r:$GameDir\ScriptHookRDRNetAPI.dll" "$root\tests\ApiTests.cs"
if ($LASTEXITCODE) { throw 'Tes API gagal di-compile' }
Copy-Item "$GameDir\ScriptHookRDRNetAPI.dll" $out -Force
& "$out\ApiTests.exe"
if ($LASTEXITCODE) { throw 'Konversi argumen native salah' }

& $csc /nologo /warn:4 /target:library /platform:x64 /unsafe /optimize+ "/out:$out\HonorConfirm.dll" /r:System.Windows.Forms.dll "/r:$GameDir\ScriptHookRDRNetAPI.dll" "/r:$GameDir\ScriptHookRDRDotNet.asi" "$root\src\HonorEngine.cs" "$root\src\Config.cs" "$root\src\GameHash.cs" "$root\src\HonorConfirmScript.cs"
if ($LASTEXITCODE) { throw 'Mod gagal di-compile' }
Get-Item "$out\HonorConfirm.dll" | Select-Object FullName, Length
