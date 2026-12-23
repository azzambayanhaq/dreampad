@echo off
setlocal
cd /d "%~dp0"
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" set "FX=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FX%\csc.exe" (echo Compiler .NET Framework tidak ditemukan. & pause & exit /b 1)
if not exist "build" mkdir "build"
"%FX%\csc.exe" /nologo /target:winexe /platform:anycpu /out:"build\DreamPad.exe" /win32icon:"DreamPad.ico" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll "DreamPad.cs" "Theme.cs" "AudioRouting.cs" "AudioSettings.cs"
if errorlevel 1 (echo Build gagal. & pause & exit /b 1)
if exist "build\DreamPad-1.2.0-win.zip" del /q "build\DreamPad-1.2.0-win.zip"
powershell -NoProfile -ExecutionPolicy Bypass -Command "Compress-Archive -LiteralPath 'build\DreamPad.exe','README.md' -DestinationPath 'build\DreamPad-1.2.0-win.zip' -Force"
if errorlevel 1 (echo Gagal membuat zip rilis. & pause & exit /b 1)
echo Build berhasil: build\DreamPad.exe
echo Rilis zip: build\DreamPad-1.2.0-win.zip
pause
