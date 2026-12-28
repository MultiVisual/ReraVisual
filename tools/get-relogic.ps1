# ReLogic.dll belongs to the game and is not part of this repository.
# Terraria keeps it inside Terraria.exe; this copies it out of your own game into refs\ so the project can build.
param([string]$GameDir = 'C:\Program Files (x86)\Steam\steamapps\common\Terraria')
$ErrorActionPreference = 'Stop'

$exe = Join-Path $GameDir 'Terraria.exe'
if (-not (Test-Path $exe)) { throw "Terraria.exe not found in $GameDir. Pass the folder with -GameDir." }

$game = [Reflection.Assembly]::ReflectionOnlyLoadFrom((Resolve-Path $exe).Path)
$name = $game.GetManifestResourceNames() | Where-Object { $_.EndsWith('ReLogic.dll') } | Select-Object -First 1
if (-not $name) { throw 'ReLogic.dll is not inside this Terraria.exe.' }

$out = Join-Path (Split-Path $PSScriptRoot) 'refs\ReLogic.dll'
$from = $game.GetManifestResourceStream($name)
$to = [IO.File]::Create($out)
try { $from.CopyTo($to) } finally { $to.Dispose(); $from.Dispose() }
"saved $out"
