# Compile FullCheat.dll avec le compilateur C# livre avec Windows. / Builds FullCheat.dll with the C# compiler that ships with Windows.
# .\build.ps1 -Game "D:\Steam\steamapps\common\Slime Rancher" [-Install]
param([string]$Game = "C:\Program Files (x86)\Steam\steamapps\common\Slime Rancher", [switch]$Install)
$ErrorActionPreference = 'Stop'
$managed = Join-Path $Game 'SlimeRancher_Data\Managed'
if (-not (Test-Path (Join-Path $managed 'Assembly-CSharp.dll'))) { throw "Jeu introuvable / game not found: $Game" }
if (-not (Test-Path (Join-Path $managed 'UnityCoreMod.dll'))) { throw "UnityCoreMod.dll manquant / missing: see README" }
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$out = Join-Path $PSScriptRoot 'FullCheat.dll'
$names = 'mscorlib', 'System', 'System.Core', 'Assembly-CSharp', 'Assembly-CSharp-firstpass', '0Harmony', 'UnityCoreMod', 'InControl', 'Unity.TextMeshPro', 'netstandard'
$refs = @($names | ForEach-Object { Join-Path $managed "$_.dll" } | Where-Object { Test-Path $_ }) + @(Get-ChildItem $managed -Filter 'UnityEngine*.dll' | ForEach-Object { $_.FullName })
$rsp = Join-Path $env:TEMP 'fullcheat.rsp'
$lines = @('/nologo', '/nostdlib+', '/target:library', '/optimize+', "/out:`"$out`"") + ($refs | ForEach-Object { "/r:`"$_`"" }) + (Get-ChildItem (Join-Path $PSScriptRoot 'src') -Filter *.cs | ForEach-Object { "`"$($_.FullName)`"" })
$lines | Out-File $rsp -Encoding utf8
& $csc /noconfig "@$rsp"
if ($LASTEXITCODE -ne 0) { throw "Echec de la compilation / build failed" }
"OK : $out"
if ($Install) { Copy-Item $out (Join-Path $Game 'Mods') -Force; 'Installe / installed.' }
