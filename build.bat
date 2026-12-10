@echo off
chcp 65001 >nul
setlocal

set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe

if not exist "%CSC%" (
    echo [ERROR] .NET Framework 4.0 csc.exe not found.
    echo Please install .NET Framework 4.0 or later.
    pause
    exit /b 1
)

if not exist bin\Release mkdir bin\Release

"%CSC%" /nologo /target:winexe /optimize+ /out:bin\Release\GlassClock.exe ^
  /r:System.dll ^
  /r:System.Core.dll ^
  /r:System.Drawing.dll ^
  /r:System.Windows.Forms.dll ^
  /r:System.Xml.dll ^
  src\GlassClock\AppConfig.cs ^
  src\GlassClock\AppContext.cs ^
  src\GlassClock\NativeMethods.cs ^
  src\GlassClock\NtpClient.cs ^
  src\GlassClock\OverlayForm.cs ^
  src\GlassClock\Program.cs ^
  src\GlassClock\SettingsForm.cs ^
  src\GlassClock\VirtualScreenEditor.cs

if errorlevel 1 (
    echo [FAILED] Build failed.
    pause
    exit /b 1
)

echo.
echo [OK] Built: bin\Release\GlassClock.exe
pause
