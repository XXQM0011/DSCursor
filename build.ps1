param([switch]$Test, [switch]$Package)
$ErrorActionPreference='Stop'
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    $compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
}
$common=@('/nologo','/resource:model\whale.png,DScursor.whale.png','/optimize+','/langversion:5','/codepage:65001','/warnaserror',
    '/r:System.dll','/r:System.Drawing.dll','/r:System.Windows.Forms.dll')
$wpf=Join-Path (Split-Path -Parent $compiler) 'WPF'
$common+=@("/r:$wpf\UIAutomationClient.dll","/r:$wpf\UIAutomationTypes.dll","/r:$wpf\WindowsBase.dll")
Push-Location $PSScriptRoot
try {
    [void](New-Item -ItemType Directory -Path build,dist,docs -Force)
    & $compiler @common /out:build\Art.exe /main:DScursor.Art src\*.cs tests\Art.cs
    if ($LASTEXITCODE) { throw 'Icon generator compile failed' }
    if ($Test -or $Package) { & '.\build\Art.exe' --check } else { & '.\build\Art.exe' }
    if ($LASTEXITCODE) { throw 'Icon generation failed' }
    & $compiler @common /target:winexe /platform:anycpu /win32manifest:app.manifest /win32icon:build\DScursor.ico /out:build\DScursor.exe src\*.cs
    if ($LASTEXITCODE) { throw 'App compile failed' }
    Copy-Item -LiteralPath 'build\icon.png' -Destination 'docs\icon.png' -Force
    Copy-Item -LiteralPath 'build\poses.png' -Destination 'docs\poses.png' -Force
    if ($Test -or $Package) {
        & $compiler @common /out:build\MotionTest.exe /main:DScursor.MotionTest src\*.cs tests\MotionTest.cs
        if ($LASTEXITCODE) { throw 'Motion test compile failed' }
        & '.\build\MotionTest.exe'
        if ($LASTEXITCODE) { throw 'Motion test failed' }
        & $compiler @common /out:build\RotationTest.exe /main:DScursor.RotationTest src\*.cs tests\RotationTest.cs
        if ($LASTEXITCODE) { throw 'Rotation test compile failed' }
        & '.\build\RotationTest.exe'
        if ($LASTEXITCODE) { throw 'Rotation test failed' }
        & $compiler @common /out:build\TurnPortraitTest.exe /main:DScursor.TurnPortraitTest src\*.cs tests\TurnPortraitTest.cs
        if ($LASTEXITCODE) { throw 'Turn portrait test compile failed' }
        & '.\build\TurnPortraitTest.exe'
        if ($LASTEXITCODE) { throw 'Turn portrait test failed' }
        & $compiler @common /out:build\RigTest.exe /main:DScursor.RigTest src\*.cs tests\RigTest.cs
        if ($LASTEXITCODE) { throw 'Rig test compile failed' }
        & '.\build\RigTest.exe'
        if ($LASTEXITCODE) { throw 'Rig test failed' }
        & $compiler @common /out:build\ArmTest.exe /main:DScursor.ArmTest src\*.cs tests\ArmTest.cs
        if ($LASTEXITCODE) { throw 'Arm test compile failed' }
        & '.\build\ArmTest.exe'
        if ($LASTEXITCODE) { throw 'Arm test failed' }
        & $compiler @common /out:build\SprayTest.exe /main:DScursor.SprayTest src\*.cs tests\SprayTest.cs
        if ($LASTEXITCODE) { throw 'Spray test compile failed' }
        & '.\build\SprayTest.exe'
        if ($LASTEXITCODE) { throw 'Spray test failed' }
        Copy-Item -LiteralPath 'build\whale-spray.png' -Destination 'docs\whale-spray.png' -Force
        & $compiler @common /out:build\TrajectoryTest.exe /main:DScursor.TrajectoryTest src\*.cs tests\TrajectoryTest.cs
        if ($LASTEXITCODE) { throw 'Trajectory test compile failed' }
        & '.\build\TrajectoryTest.exe'
        if ($LASTEXITCODE) { throw 'Trajectory test failed' }
        & $compiler @common /out:build\RoamingTest.exe /main:DScursor.RoamingTest src\*.cs tests\RoamingTest.cs
        if ($LASTEXITCODE) { throw 'Roaming test compile failed' }
        & '.\build\RoamingTest.exe'
        if ($LASTEXITCODE) { throw 'Roaming test failed' }
        & '.\tests\PointerTest.ps1'
        & '.\tests\ContextTest.ps1'
        & $compiler @common /out:build\AccessibleTest.exe /main:DScursor.AccessibleTest src\AccessibleHover.cs tests\AccessibleTest.cs
        if ($LASTEXITCODE) { throw 'Accessibility test compile failed' }
        & '.\build\AccessibleTest.exe'
        if ($LASTEXITCODE) { throw 'Accessibility test failed' }
        $checkProcess=Start-Process -FilePath '.\build\DScursor.exe' -ArgumentList '--self-test build\checks' -WorkingDirectory $PSScriptRoot -WindowStyle Hidden -Wait -PassThru
        Get-Content -LiteralPath '.\build\checks\test.log'
        if ($checkProcess.ExitCode) { throw 'App checks failed' }
        & $compiler @common /out:build\Smoke.exe /main:DScursor.Smoke /win32manifest:app.manifest /win32icon:build\DScursor.ico src\*.cs tests\Smoke.cs
        if ($LASTEXITCODE) { throw 'Desktop test compile failed' }
        & '.\build\Smoke.exe'
        if ($LASTEXITCODE) { throw 'Desktop test failed' }
        Copy-Item -LiteralPath 'build\checks\settings.png' -Destination 'docs\settings.png'
    }
    Copy-Item -LiteralPath 'build\reactions.png' -Destination 'docs\reactions.png' -Force
    Copy-Item -LiteralPath 'build\turn.png' -Destination 'docs\turn.png' -Force
    Copy-Item -LiteralPath 'build\spin.png' -Destination 'docs\spin.png' -Force
    Copy-Item -LiteralPath 'build\fixes.png' -Destination 'docs\fixes.png' -Force
    try {
        Copy-Item -LiteralPath 'build\DScursor.exe' -Destination 'DScursor.exe' -Force -ErrorAction Stop
    } catch [System.IO.IOException] {
        Write-Warning 'The main copy is locked. The new executable is build/DScursor.exe.'
    }
    try {
        Copy-Item -LiteralPath 'build\DScursor.exe' -Destination 'dist\DScursor.exe' -Force -ErrorAction Stop
    } catch [System.IO.IOException] {
        Write-Warning 'The dist copy is locked. Use the new DScursor.exe in the main folder after exiting the previous instance.'
    }
    if ($Package) {
        Copy-Item -LiteralPath 'guide.txt' -Destination 'dist\guide.txt'
        Copy-Item -LiteralPath 'RestoreCursor.cmd' -Destination 'dist\RestoreCursor.cmd'
        Compress-Archive -LiteralPath 'build\DScursor.exe','dist\guide.txt','dist\RestoreCursor.cmd' -DestinationPath 'dist\DScursor-Windows.zip' -Force
        Compress-Archive -LiteralPath 'src','tests','docs','model','README.md','app.manifest','build.ps1','RestoreCursor.cmd','guide.txt','.gitignore','.gitattributes' -DestinationPath 'dist\DScursor-Source.zip' -Force
        Get-FileHash -LiteralPath 'dist\DScursor-Windows.zip','build\DScursor.exe' -Algorithm SHA256 | Format-List
    }
} finally { Pop-Location }
