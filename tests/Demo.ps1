# Offline animation preview. Requires Windows .NET Framework, Python 3 and Pillow.
param([switch]$TurnOnly)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}

Push-Location $root
try {
    [void](New-Item -ItemType Directory -Path 'build\demo','build\turn','build\spin','docs' -Force)
    & $compiler /nologo /langversion:5 /codepage:65001 /optimize /r:System.Drawing.dll `
        /out:build\Demo.exe /resource:model\whale.png,DScursor.whale.png src\Model.cs src\Skirt.cs src\Views.cs src\TurningOrnaments.cs src\HeadVolume.cs src\ArmOcclusion.cs src\Ink.cs src\Face.cs src\WhalePet.cs src\ToyArt.cs `
        src\Seaside.cs src\Pose.cs src\Motion.cs src\Gestures.cs src\Abacus.cs src\Turn.cs src\Swim.cs tests\Demo.cs
    if ($LASTEXITCODE) { throw 'Demo build failed.' }
    # Keep one palette throughout the loop so the background stays still.
    $encode = @'
import sys
from pathlib import Path
from PIL import Image, ImageChops

count, name = int(sys.argv[1]), sys.argv[2]
turn = name in ('turn', 'spin')
source = Path('build') / (name if turn else 'demo')

def load(i):
    with Image.open(source / f'{i:03}.png') as frame:
        return frame.convert('RGB')

samples = (0, 19, 26, 36, 48, 75, 102, 142, 172, 202, 218, 247, 280, 302,
           320, 350, 376, 402, 422, 440, 458, 476, 494, 512, 532, 548, 566, 596, 614, 630)
if turn:
    samples = range(0, count, 5)
sheet = Image.new('RGB', (648, 264 * len(samples)))
for row, i in enumerate(samples):
    sheet.paste(load(i), (0, 264 * row))
# Reserve colors for the coin, plush, meal and small details against the harbor.
accents = [0xf53537, 0xff658d, 0xed5366, 0x344574, 0xfc8554, 0xf4c585,
           0xf05a30, 0xff963b, 0xadc9e8, 0x141a38, 0xfff0e7, 0xffffff,
           0xffca34, 0xfff7aa, 0xe48923, 0x9e491b, 0x80ceff, 0x4365c9,
           0x455c9e, 0x6ca9ef, 0xf6bdb3, 0x59b9f6, 0x9fdfff, 0x2b3259]
palette = sheet.quantize(colors=255 - len(accents))
rgb = palette.getpalette()[:3 * (255 - len(accents))]
palette.putpalette(rgb + [v for color in accents for v in color.to_bytes(3, 'big')])
frames = [load(i).quantize(palette=palette, dither=0) for i in range(count)]
gif = Path('docs') / (name + '.gif')
delay = {'turn': 40, 'spin': 20, 'preview': 50}[name]
frames[0].save(gif, save_all=True, append_images=frames[1:], loop=0,
               disposal=1, duration=delay, optimize=True)
with Image.open(gif) as preview:
    assert preview.size == (648, 264) and preview.info['loop'] == 0
    elapsed = 0
    start = preview.convert('RGB')
    for i in range(preview.n_frames):
        preview.seek(i)
        preview.load()
        elapsed += preview.info['duration']
    assert elapsed == count * delay and elapsed == {'turn': 5200, 'spin': 2000, 'preview': 32100}[name], elapsed
    x0, y0, x1, y1 = ImageChops.difference(start, preview.convert('RGB')).getbbox()
    if turn:
        assert 170 < x0 < x1 < 495 and 4 < y0 < y1 < 255, (x0, y0, x1, y1)
    else:
        assert 165 < x0 < x1 < 424 and 4 < y0 < y1 < 255, (x0, y0, x1, y1)
    print(f'{gif}: {preview.n_frames} frames, {elapsed} ms, {gif.stat().st_size} bytes')
'@
    foreach ($name in 'turn','spin','preview') {
        if ($name -eq 'preview' -and $TurnOnly) { continue }
        $frames = if ($name -eq 'preview') { 'build\demo' } else { Join-Path 'build' $name }
        $frameCount = & '.\build\Demo.exe' $frames $name
        if ($LASTEXITCODE) { throw "Rendering $name failed." }
        $encode | python - $frameCount $name
        if ($LASTEXITCODE) { throw "Encoding or checking $name failed." }
    }
}
finally { Pop-Location }
