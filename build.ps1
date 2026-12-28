param([switch]$Installer, [switch]$Test, [switch]$Profile, [string]$PreviewPath)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $framework 'WPF'
$out = Join-Path $PSScriptRoot 'dist'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$refs = 'PresentationCore','PresentationFramework','WindowsBase','WindowsFormsIntegration' | ForEach-Object { "/reference:$wpf\$_.dll" }
$resources = @('/resource:src\Settings.xaml,Settings.xaml') + (1..12 | ForEach-Object { "/resource:docs\theme-$_.png,Theme$_.png" })
$files = (Get-ChildItem -LiteralPath src -Filter '*.cs').FullName
& "$framework\csc.exe" /nologo /target:winexe /platform:anycpu /optimize+ /utf8output "/out:$out\ScreenKey.exe" /win32manifest:packaging\app.manifest /win32icon:packaging\screen-key.ico /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Xaml.dll @refs @resources @files
if ($LASTEXITCODE) { throw 'Screen Key compilation failed.' }
if ($Installer) {
    $iscc = @((Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source, "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe", "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe") | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -First 1
    if (!$iscc) { throw 'Install Inno Setup 6 to build the installer.' }
    & $iscc /Qp packaging\ScreenKey.iss
    if ($LASTEXITCODE) { throw 'Installer compilation failed.' }
}
if ($Test) {
    & "$framework\csc.exe" /nologo /target:exe /main:ScreenKey.Smoke /win32manifest:packaging\app.manifest /win32icon:packaging\screen-key.ico "/out:$out\Smoke.exe" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Xaml.dll @refs @resources @files tests\Smoke.cs
    if ($LASTEXITCODE) { throw 'Smoke test compilation failed.' }
    if ($PreviewPath) { & "$out\Smoke.exe" $PreviewPath } else { & "$out\Smoke.exe" }
    if ($LASTEXITCODE) { throw 'Smoke tests failed.' }
}
if ($Profile) {
    & "$framework\csc.exe" /nologo /target:exe /main:ScreenKey.DesktopProbe /win32manifest:packaging\app.manifest "/out:$out\DesktopProbe.exe" /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Xaml.dll @refs @resources @files tests\DesktopProbe.cs
    if ($LASTEXITCODE) { throw 'Desktop probe compilation failed.' }
    & "$out\DesktopProbe.exe"
    if ($LASTEXITCODE) { throw 'Desktop probe failed.' }
}
