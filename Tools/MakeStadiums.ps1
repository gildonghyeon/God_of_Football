# Builds stadium_1..4.png (league tiers) from Assets/Resources/Art/Match/stadium.png.
# Usage: powershell -ExecutionPolicy Bypass -File Tools/MakeStadiums.ps1 [outDir]
$root = Split-Path -Parent $PSScriptRoot
$src = Join-Path $root "Assets/Resources/Art/Match/stadium.png"
$out = if ($args.Count -gt 0) { $args[0] } else { Join-Path $root "Assets/Resources/Art/Match" }
$code = [IO.File]::ReadAllText((Join-Path $PSScriptRoot "StadiumArt/StadiumArt.cs"), [Text.Encoding]::UTF8)
Add-Type -TypeDefinition $code -ReferencedAssemblies System.Drawing
[StadiumArt]::Make($src, $out)
"done: $out"
