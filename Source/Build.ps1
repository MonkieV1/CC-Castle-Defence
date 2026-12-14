$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
& "$f\csc.exe" /nologo /target:winexe /optimize+ "/out:..\cc Castle Defence Build Scanner.exe" /win32icon:App.ico /resource:Lavender.png /resource:patterns.bin /resource:Attachments.png /resource:Traits.png /resource:Drops.png /r:System.Drawing.dll /r:System.Xaml.dll "/r:$f\WPF\WindowsBase.dll" "/r:$f\WPF\PresentationCore.dll" "/r:$f\WPF\PresentationFramework.dll" App.cs Vision.cs Share.cs
if($LASTEXITCODE){throw "Build failed"}



