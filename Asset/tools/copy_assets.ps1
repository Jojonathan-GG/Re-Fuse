param(
  [string]$Root = "E:\blender\Asset-20261207T031345Z-1-001\Asset"
)
$musicOut = Join-Path $Root "Restory\Assets\Resources\Audio\Music"
$sfxOut   = Join-Path $Root "Restory\Assets\Resources\Audio\SFX"
New-Item -ItemType Directory -Force -Path $musicOut, $sfxOut | Out-Null
Copy-Item (Join-Path $Root "Music\music\*.*") $musicOut -Force
$sfxSrc = Join-Path $Root "SFX\sfx"
Get-ChildItem $sfxSrc -Recurse -File | Where-Object { $_.Extension -in ".wav",".ogg",".mp3" } | ForEach-Object {
  $rel = $_.FullName.Substring($sfxSrc.Length).TrimStart('\')
  $dest = Join-Path $sfxOut $rel
  New-Item -ItemType Directory -Force -Path (Split-Path $dest) | Out-Null
  Copy-Item $_.FullName $dest -Force
}
"Music files:"
Get-ChildItem $musicOut -File | Select-Object Name,Length
"SFX files: " + (Get-ChildItem $sfxOut -Recurse -File | Measure-Object).Count
