@echo off
setlocal
cd /d "%~dp0"
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" set "FX=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FX%\csc.exe" (echo Compiler .NET Framework tidak ditemukan. & pause & exit /b 1)
if not exist "build" mkdir "build"
"%FX%\csc.exe" /nologo /target:winexe /platform:anycpu /out:"build\DreamPad.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:"%FX%\WPF\WindowsBase.dll" /r:"%FX%\WPF\PresentationCore.dll" "DreamPad.cs"
if errorlevel 1 (echo Build gagal. & pause & exit /b 1)
echo Build berhasil: build\DreamPad.exe
pause
