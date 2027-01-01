@echo off
setlocal
cd /d "%~dp0"
set "net=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
"%net%\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /out:DEKU.exe /lib:"%net%\WPF" /r:PresentationCore.dll,PresentationFramework.dll,WindowsBase.dll,System.Xaml.dll,System.Speech.dll,System.Web.Extensions.dll,Microsoft.CSharp.dll,System.Net.Http.dll,System.IO.Compression.dll,System.IO.Compression.FileSystem.dll,System.Windows.Forms.dll /resource:intent.json,intent.json /resource:model.json,model.json /resource:Main.xaml,Main.xaml *.cs
exit /b %errorlevel%


