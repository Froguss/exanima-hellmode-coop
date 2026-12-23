@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo The Windows .NET Framework 4.x compiler is required.
  exit /b 1
)
if not exist "dist" mkdir "dist"
if not exist "obj" mkdir "obj"
set "FLAGS=/nologo /platform:x64 /optimize+ /warnaserror+ /codepage:65001 /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll"
"%CSC%" %FLAGS% /target:winexe /win32icon:Ember.ico /resource:PartyExtras.py,PartyExtras.py /out:dist\Start-Hellmode-Coop.exe *.cs || exit /b 1
if /i not "%~1"=="test" exit /b 0
"%CSC%" %FLAGS% /main:HellMode.FrameTests /resource:PartyExtras.py,PartyExtras.py /out:obj\FrameTests.exe *.cs tests\FrameTests.cs || exit /b 1
obj\FrameTests.exe
if errorlevel 1 exit /b 1
if "%~2"=="" exit /b 0
"%CSC%" %FLAGS% /main:HellMode.NightTests /out:obj\NightTests.exe GameLink.cs NightLoot.cs NightGame.cs tests\NightTests.cs || exit /b 1
obj\NightTests.exe "%~f2" || exit /b 1
"%CSC%" %FLAGS% /main:HellMode.ExtrasTests /resource:PartyExtras.py,PartyExtras.py /out:obj\ExtrasTests.exe Launcher.cs tests\ExtrasTests.cs || exit /b 1
obj\ExtrasTests.exe "%~f2" "tests\ExtrasTests.py"
exit /b %errorlevel%
