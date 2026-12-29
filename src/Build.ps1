param([string]$Output = (Join-Path $PSScriptRoot 'MonitorLab-1.0.9.exe'))
$ErrorActionPreference='Stop'
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $csc)){throw "Требуется .NET Framework 4.x (входит в Windows 10/11)"}
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
if(!(Test-Path -LiteralPath $vswhere)){throw 'MSVC Build Tools required for native DXGI renderer'}
$vs = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath
if(!$vs){throw 'MSVC x64 compiler not found'}
$vcvars = Join-Path $vs 'VC\Auxiliary\Build\vcvars64.bat'
$native = Join-Path ([IO.Path]::GetDirectoryName([IO.Path]::GetFullPath($Output))) 'NativeDisplay-1.0.9'
& "$PSScriptRoot\BuildNative.cmd" "$PSScriptRoot\NativeDisplay.cpp" $native $vcvars
if($LASTEXITCODE -ne 0){throw "Native renderer build error: $LASTEXITCODE"}
& $csc /nologo /target:winexe /platform:anycpu /optimize+ /utf8output /reference:System.dll /reference:System.Core.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Xml.dll "/resource:$native.exe,MonitorLab.NativeDisplay.exe" /win32manifest:"$PSScriptRoot\app.manifest" /win32icon:"$PSScriptRoot\MonitorLab.ico" /out:"$Output" "$PSScriptRoot\MonitorLab.cs" "$PSScriptRoot\Guidance.cs" "$PSScriptRoot\Settings.cs" "$PSScriptRoot\AdvancedPatterns.cs" "$PSScriptRoot\DisplayInfo.cs" "$PSScriptRoot\Comparison.cs" "$PSScriptRoot\MonitorDiagnostics.cs" "$PSScriptRoot\ProfileHistory.cs" "$PSScriptRoot\MorePatterns.cs" "$PSScriptRoot\Extras.cs" "$PSScriptRoot\DdcControl.cs" "$PSScriptRoot\IccControl.cs" "$PSScriptRoot\NativeLabs.cs" "$PSScriptRoot\DdcProfiles.cs" "$PSScriptRoot\CalibrationWizard.cs" "$PSScriptRoot\ChromaTest.cs" "$PSScriptRoot\HelpTips.cs" "$PSScriptRoot\ExtraPanelTests.cs" "$PSScriptRoot\SmartDiagnostics.cs" "$PSScriptRoot\PhotoReview.cs" "$PSScriptRoot\Alignment.cs" "$PSScriptRoot\IccAudit.cs" "$PSScriptRoot\PurchaseWizard.cs" "$PSScriptRoot\StabilityBench.cs"
if($LASTEXITCODE){throw "Компиляция завершилась с ошибкой: $LASTEXITCODE"}
Get-Item -LiteralPath $Output | Select-Object Name,Length
