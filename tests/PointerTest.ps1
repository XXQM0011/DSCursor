$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$id = [Guid]::NewGuid().ToString('N')
$temp = New-Item -ItemType Directory -Path (Join-Path $root "build\pointer-$id") -Force
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler)) {
    $compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}

# Work on private copies with isolated watcher names and no cursor or hook mutators.
try {
    foreach ($name in 'Pointer', 'MouseFeed') {
        $source = Get-Content -LiteralPath (Join-Path $root "src\$name.cs") -Raw -Encoding UTF8
        $source = $source.Replace("sealed class $name ", "sealed partial class $name ")
        $source = $source.Replace('DScursor.Pointer.', "DScursor.Test.$id.")
        $remove = 'SetSystemCursor|SystemParametersInfo|SetWindowsHookEx|UnhookWindowsHookEx|CallNextHookEx|GetAsyncKeyState'
        $source = $source -replace "(?s)\[DllImport\([^]]+\)\]\s*(?:private\s+)?static extern \w+ ($remove)\([^;]+;", ''
        if ($source -match "extern\s+\w+\s+($remove)\b" -or $source -match 'DScursor\.Pointer\.') {
            throw 'Failed to isolate test imports or watcher names.'
        }
        Set-Content -LiteralPath (Join-Path $temp "$name.cs") -Value $source -Encoding UTF8
    }
    $exe = Join-Path $temp 'Check.exe'
    & $compiler /nologo /langversion:5 /codepage:65001 /warnaserror /r:System.Drawing.dll `
        "/out:$exe" "$temp\Pointer.cs" "$temp\MouseFeed.cs" "$PSScriptRoot\PointerTest.cs"
    if ($LASTEXITCODE) { throw 'Pointer test build failed.' }
    & $exe
    if ($LASTEXITCODE) { throw 'Pointer test failed.' }

    # Use the same isolated cursor API and fake hooks for full mode transitions.
    $program = (Get-Content -LiteralPath "$root\src\Program.cs" -Raw -Encoding UTF8).Replace('Program.OtherCursorTool()', 'ModePointer.OtherCursorTool()')
    Set-Content -LiteralPath "$temp\Program.cs" -Value $program -Encoding UTF8
    $code = Get-ChildItem -LiteralPath "$root\src" -Filter '*.cs' -File | Where-Object { $_.Name -notin 'Pointer.cs','MouseFeed.cs','Program.cs' } | Select-Object -ExpandProperty FullName
    $wpf = Join-Path (Split-Path -Parent $compiler) 'WPF'
    $refs = @('/r:System.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll',
        "/r:$wpf\UIAutomationClient.dll","/r:$wpf\UIAutomationTypes.dll","/r:$wpf\WindowsBase.dll")
    & $compiler /nologo /langversion:5 /codepage:65001 /warnaserror @refs /main:DScursor.ModePointer /optimize+ `
        "/resource:$root\model\whale.png,DScursor.whale.png" "/out:$temp\Modes.exe" @code "$temp\Pointer.cs" "$temp\MouseFeed.cs" "$temp\Program.cs" "$PSScriptRoot\PointerTest.cs" "$PSScriptRoot\ModePointer.cs"
    if ($LASTEXITCODE) { throw 'Mode switch test build failed.' }
    & "$temp\Modes.exe"
    if ($LASTEXITCODE) { throw 'Mode switch test failed.' }
}
finally {
    foreach ($file in 'Pointer.cs','MouseFeed.cs','Check.exe','Modes.exe','Program.cs') {
        $path = Join-Path $temp $file
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path -Force }
    }
    Remove-Item -LiteralPath $temp
}
