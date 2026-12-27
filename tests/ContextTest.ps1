$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$build = New-Item -ItemType Directory -Path (Join-Path $root 'build') -Force
$exe = Join-Path $build.FullName ("ContextTest-" + [Guid]::NewGuid().ToString('N') + '.exe')
try {
    & $compiler /nologo /langversion:5 /codepage:65001 /warnaserror /r:System.Drawing.dll /r:System.Windows.Forms.dll `
        "/out:$exe" "$root\src\ContextProbe.cs" "$PSScriptRoot\ContextTest.cs"
    if ($LASTEXITCODE) { throw 'Context test build failed.' }
    foreach ($style in 'classic','themed') {
        & $exe $style
        if ($LASTEXITCODE) { throw "Context test failed ($style)." }
    }
}
finally {
    if (Test-Path -LiteralPath $exe) { Remove-Item -LiteralPath $exe -Force }
}
