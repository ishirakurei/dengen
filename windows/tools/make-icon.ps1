# Makes res\app.ico from the Mac app's icon.icns
param([Parameter(Mandatory = $true)][string]$Icns)
Add-Type -AssemblyName System.Drawing; $b = [IO.File]::ReadAllBytes($Icns); $pic = @{}; $i = 8
while ($i -lt $b.Length - 8) { $n = [int]$b[$i + 4] * 16777216 + [int]$b[$i + 5] * 65536 + [int]$b[$i + 6] * 256 + [int]$b[$i + 7]; if ($n -lt 8) { break }; if ($b[$i + 8] -eq 0x89) { $m = [Drawing.Bitmap]::FromStream((New-Object IO.MemoryStream (,[byte[]]$b[($i + 8)..($i + $n - 1)]))); $pic[$m.Width] = $m }; $i += $n }
$sizes = 16, 20, 24, 32, 40, 48, 64, 256; $parts = @()
foreach ($s in $sizes) { $from = $pic.Keys | Where-Object { $_ -ge $s } | Sort-Object | Select-Object -First 1; $o = New-Object Drawing.Bitmap $s, $s; $g = [Drawing.Graphics]::FromImage($o); $g.InterpolationMode = 'HighQualityBicubic'; $g.PixelOffsetMode = 'HighQuality'; $g.DrawImage($pic[$from], 0, 0, $s, $s); $g.Dispose(); $ms = New-Object IO.MemoryStream
    if ($s -eq 256) { $o.Save($ms, [Drawing.Imaging.ImageFormat]::Png) } else { $w = New-Object IO.BinaryWriter $ms; foreach ($v in 40, $s, (2 * $s)) { $w.Write([int]$v) }; $w.Write([int16]1); $w.Write([int16]32); foreach ($v in 1..6) { $w.Write([int]0) }; for ($y = $s - 1; $y -ge 0; $y--) { for ($x = 0; $x -lt $s; $x++) { $w.Write($o.GetPixel($x, $y).ToArgb()) } }; $w.Write((New-Object byte[] ([int]([math]::Ceiling($s / 32) * 4 * $s)))); $w.Flush() }
    $parts += , $ms.ToArray() }
$f = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $f; $w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]$sizes.Count); $at = 6 + 16 * $sizes.Count
for ($k = 0; $k -lt $sizes.Count; $k++) { $w.Write([byte]($sizes[$k] % 256)); $w.Write([byte]($sizes[$k] % 256)); $w.Write([int16]0); $w.Write([int16]1); $w.Write([int16]32); $w.Write([int]$parts[$k].Length); $w.Write([int]$at); $at += $parts[$k].Length }
foreach ($q in $parts) { $w.Write([byte[]]$q) }; $w.Flush(); [IO.File]::WriteAllBytes("$(Split-Path $PSScriptRoot)\res\app.ico", $f.ToArray()); "app.ico: $($sizes -join ', ')"
