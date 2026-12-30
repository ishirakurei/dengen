# Builds Dengen.exe with the compiler that is part of Windows. Nothing to install.
param([string]$Out = "$PSScriptRoot\Dengen.exe")
$ErrorActionPreference = 'Stop'; $r = $PSScriptRoot
$need = (Get-ChildItem "$r\src\*.cs" | ForEach-Object { [IO.File]::ReadAllText($_.FullName, [Text.Encoding]::UTF8) }) -join '' -split '' | Where-Object { $_ -and [int][char]$_ -gt 0x2E7F -and [int][char]$_ -lt 0xFF00 } | Sort-Object -Unique
$have = @{}; foreach ($l in [IO.File]::ReadAllLines("$r\res\kanji.txt")) { $have[[int]$l[0]] = 1 }
$miss = $need | Where-Object { -not $have.ContainsKey([int][char]$_) }; if ($miss) { throw "Run tools\make-kanji.ps1: no drawing for $(-join $miss)" }
$src = Get-ChildItem "$r\src\*.cs" | ForEach-Object FullName
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /platform:x64 /win32manifest:"$r\src\app.manifest" /win32icon:"$r\res\app.ico" `
    /out:"$Out" /res:"$r\res\glyphs.json,glyphs.json" /res:"$r\res\kanji.txt,kanji.txt" /res:"$r\res\alert.wav,alert.wav" /res:"$r\res\app.ico,app.ico" `
    '/r:System.dll,System.Core.dll,System.Drawing.dll,System.Windows.Forms.dll,System.Web.Extensions.dll,System.Management.dll,Microsoft.CSharp.dll' $src
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
Get-Item $Out | ForEach-Object { "$($_.Name) $($_.Length) bytes" }
