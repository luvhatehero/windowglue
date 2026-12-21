@echo off
rem Builds WindowGlueQuad.exe with the C# compiler that comes with Windows. Nothing to install.
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
  echo Could not find csc.exe. Turn on ".NET Framework 4.8" in "Turn Windows features on or off".
  pause
  exit /b 1
)
"%CSC%" /nologo /target:winexe /optimize+ /out:WindowGlueQuad.exe /win32icon:skins\Midnight\tray.ico /reference:System.Windows.Forms.dll /reference:System.Drawing.dll WindowGlueQuad.cs
if errorlevel 1 (
  echo.
  echo Build failed, see the messages above.
  pause
  exit /b 1
)
echo.
echo Built WindowGlueQuad.exe. Starting it now, look for the icon in the tray.
start "" WindowGlueQuad.exe
