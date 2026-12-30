# Draws every character the app uses into res\kanji.txt, from Noto Serif JP Black (SIL Open Font License, see licences\).
param([Parameter(Mandatory = $true)][string]$Font, [string]$Chars = '')
Add-Type -AssemblyName PresentationCore, WindowsBase
$root = Split-Path $PSScriptRoot
$noto = New-Object Windows.Media.GlyphTypeface -ArgumentList ([uri]$Font)
$src = Get-ChildItem "$root\src\*.cs" | ForEach-Object { [IO.File]::ReadAllText($_.FullName, [Text.Encoding]::UTF8) }
$set = ("$src$Chars").ToCharArray() | Where-Object { [int]$_ -gt 0x2E7F -and [int]$_ -lt 0xFF00 } | Sort-Object -Unique
function F($p) { '{0} {1}' -f ([math]::Round($p.X, 1)).ToString([cultureinfo]::InvariantCulture), ([math]::Round($p.Y, 1)).ToString([cultureinfo]::InvariantCulture) }
$out = New-Object System.Collections.Generic.List[string]
foreach ($c in $set) {
    $gt = $noto
    if (-not $noto.CharacterToGlyphMap.ContainsKey([int]$c)) { throw "The font has no $c" }
    $g = $gt.GetGlyphOutline($gt.CharacterToGlyphMap[[int]$c], 1000, 1000)
    $s = New-Object Text.StringBuilder; [void]$s.Append("$c")
    foreach ($fig in ([Windows.Media.PathGeometry]::CreateFromGeometry($g)).Figures) {
        [void]$s.Append(' M ' + (F $fig.StartPoint)); $at = $fig.StartPoint
        foreach ($seg in $fig.Segments) {
            switch ($seg.GetType().Name) {
                'LineSegment' { [void]$s.Append(' L ' + (F $seg.Point)); $at = $seg.Point }
                'PolyLineSegment' { foreach ($q in $seg.Points) { [void]$s.Append(' L ' + (F $q)); $at = $q } }
                'BezierSegment' { [void]$s.Append(' B ' + (F $seg.Point1) + ' ' + (F $seg.Point2) + ' ' + (F $seg.Point3)); $at = $seg.Point3 }
                'PolyBezierSegment' { for ($i = 0; $i -lt $seg.Points.Count; $i += 3) { [void]$s.Append(' B ' + (F $seg.Points[$i]) + ' ' + (F $seg.Points[$i + 1]) + ' ' + (F $seg.Points[$i + 2])); $at = $seg.Points[$i + 2] } }
                { $_ -in 'QuadraticBezierSegment', 'PolyQuadraticBezierSegment' } {
                    $pts = if ($_ -eq 'QuadraticBezierSegment') { @($seg.Point1, $seg.Point2) } else { @($seg.Points) }
                    for ($i = 0; $i -lt $pts.Count; $i += 2) { $a = $pts[$i]; $e = $pts[$i + 1]
                        $b1 = New-Object Windows.Point (($at.X + 2 * $a.X) / 3), (($at.Y + 2 * $a.Y) / 3); $b2 = New-Object Windows.Point (($e.X + 2 * $a.X) / 3), (($e.Y + 2 * $a.Y) / 3)
                        [void]$s.Append(' B ' + (F $b1) + ' ' + (F $b2) + ' ' + (F $e)); $at = $e }
                }
                default { throw "Unknown segment $_" }
            }
        }
        [void]$s.Append(' Z')
    }
    $out.Add($s.ToString())
}
[IO.File]::WriteAllLines("$root\res\kanji.txt", $out, (New-Object Text.UTF8Encoding $false))
"$($set.Count) characters"
