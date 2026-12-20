param([switch]$Test)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$refs = @('WPF\WindowsBase','WPF\PresentationCore','WPF\PresentationFramework','System.Xaml','System.Runtime.Serialization','System.Core','System.Xml','System.Windows.Forms','Microsoft.CSharp') | ForEach-Object { "/r:$framework\$_.dll" }
$flags = @('/nologo','/warnaserror+','/codepage:65001','/optimize+') + $refs
$work = Join-Path (Split-Path $PSScriptRoot -Parent) 'work\checks'
New-Item -ItemType Directory -Path $work -Force | Out-Null
Push-Location $PSScriptRoot
try {
    & .\src\Icon.ps1 -File "$work\Noon.ico"
    & $compiler @flags /target:winexe "/out:$work\NoonLauncher.exe" "/win32icon:$work\Noon.ico" /resource:src\View.xaml,View.xaml src\Library.cs src\Main.cs
    if ($LASTEXITCODE -ne 0) {throw 'Build failed'}
    if ($Test) {
        $check = Start-Process -FilePath "$work\NoonLauncher.exe" -ArgumentList '--self-check' -WindowStyle Hidden -PassThru
        if (-not $check.WaitForExit(15000)) { $check.Kill(); throw 'Startup check timed out' }
        if ($check.ExitCode -ne 0) {throw "Startup check failed: $($check.ExitCode)"}
        Write-Output 'PASS hidden Windows startup'
        & $compiler @flags /target:exe "/out:$work\Verify.exe" "/r:$work\NoonLauncher.exe" src\Verify.cs
        if ($LASTEXITCODE -ne 0) {throw 'Test compilation failed'}
        Set-Location -LiteralPath $work
        & .\Verify.exe
        if ($LASTEXITCODE -ne 0) {throw 'Tests failed'}
    }
    Copy-Item -LiteralPath "$work\NoonLauncher.exe" -Destination "$PSScriptRoot\NoonLauncher.exe" -Force
} finally { Pop-Location }
