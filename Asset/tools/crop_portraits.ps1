param(
  [string]$Root = "E:\blender\Asset-20261207T031345Z-1-001\Asset"
)
Add-Type -AssemblyName System.Drawing
$outDir = Join-Path $Root "Restory\Assets\Resources\UI"
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$src = Join-Path $Root "Character\LauraExpression.png"
$img = [System.Drawing.Bitmap]::FromFile($src)
$cols = 4; $rows = 2
$cw = [int][math]::Floor($img.Width / $cols)
$ch = [int][math]::Floor($img.Height / $rows)
Write-Output "sheet $($img.Width)x$($img.Height) cell ${cw}x${ch}"
for ($r = 0; $r -lt $rows; $r++) {
  for ($c = 0; $c -lt $cols; $c++) {
    $idx = $r * $cols + $c
    $rect = [System.Drawing.Rectangle]::new([int]($c * $cw), [int]($r * $ch), [int]$cw, [int]$ch)
    $crop = $img.Clone($rect, $img.PixelFormat)
    $dest = Join-Path $outDir ("laura_{0}.png" -f $idx)
    $crop.Save($dest, [System.Drawing.Imaging.ImageFormat]::Png)
    $crop.Dispose()
    Write-Output "wrote $dest"
  }
}
$img.Dispose()
Copy-Item (Join-Path $Root "Character\Laura.png") (Join-Path $outDir "laura_full.png") -Force
Copy-Item (Join-Path $Root "BG\BG(Morning).png") (Join-Path $outDir "bg_morning.png") -Force
Copy-Item (Join-Path $Root "BG\BG(Afternoon).png") (Join-Path $outDir "bg_afternoon.png") -Force
Get-ChildItem $outDir | Select-Object Name, Length
