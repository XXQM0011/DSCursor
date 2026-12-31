# Offline preview. Supply -Ffmpeg with the path to an FFmpeg build with libx264.
param([string]$Ffmpeg)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
if ($Ffmpeg) {
    $Ffmpeg = (Resolve-Path -LiteralPath $Ffmpeg).Path
} else {
    $Ffmpeg = (Get-Command ffmpeg.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
    if (!$Ffmpeg) {
        $bin = Join-Path $root 'build\chase\tools\imageio_ffmpeg\binaries'
        $Ffmpeg = (Get-ChildItem -LiteralPath $bin -Filter 'ffmpeg*.exe' -File -ErrorAction SilentlyContinue | Select-Object -First 1).FullName
    }
}
if (!$Ffmpeg) { throw 'Install FFmpeg with libx264 or specify its executable using -Ffmpeg.' }
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$wpf = Join-Path (Split-Path -Parent $compiler) 'WPF'
$common = @('/nologo','/resource:model\whale.png,DScursor.whale.png','/optimize+','/langversion:5','/codepage:65001','/warnaserror',
    '/r:System.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll',
    "/r:$wpf\UIAutomationClient.dll","/r:$wpf\UIAutomationTypes.dll","/r:$wpf\WindowsBase.dll")
Push-Location $root
try {
    [void](New-Item -ItemType Directory -Path 'build\chase','docs' -Force)
    & $compiler @common /out:build\chase\Chase.exe /main:DScursor.Chase src\*.cs tests\Chase.cs
    if ($LASTEXITCODE) { throw 'Chase build failed.' }
    $video = '-vf scale=1080:440:flags=lanczos:out_color_matrix=bt709,format=yuv420p ' +
        '-colorspace bt709 -color_primaries bt709 -color_trc bt709 -c:v libx264 -preset medium -crf 14 -movflags +faststart build/chase/chase.mp4'
    # One palette for the whole loop prevents color changes in the still scenery.
    $gif = '-filter_complex scale=540:220:flags=lanczos,split[a][b];[a]palettegen[pal];' +
        '[b][pal]paletteuse=dither=bayer:bayer_scale=5:diff_mode=rectangle -loop 0 build/chase/chase.gif'
    & '.\build\chase\Chase.exe' $Ffmpeg 60 $video
    if ($LASTEXITCODE) { throw 'Chase video export failed.' }
    & '.\build\chase\Chase.exe' $Ffmpeg 50 $gif
    if ($LASTEXITCODE) { throw 'Chase GIF export failed.' }
    & '.\build\chase\Chase.exe' $Ffmpeg 60 ($video.Replace('chase.mp4','roaming.mp4')) free
    if ($LASTEXITCODE) { throw 'Free walk video export failed.' }
    foreach ($file in 'chase.mp4','chase.gif','roaming.mp4') {
        & $Ffmpeg -v error -xerror -i "build\chase\$file" -f null -
        if ($LASTEXITCODE) { throw "Cannot decode $file." }
        Copy-Item -LiteralPath "build\chase\$file" -Destination "docs\$file" -Force
    }
} finally { Pop-Location }
