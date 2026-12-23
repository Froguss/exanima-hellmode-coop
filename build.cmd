@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "FRAME=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
set "CSC=%FRAME%\csc.exe"
if not exist "%CSC%" (
  echo Windows .NET Framework 4.x compiler missing.
  exit /b 1
)
if not exist "dist" mkdir "dist"
if not exist "obj" mkdir "obj"
set "COMMON=/nologo /optimize+ /platform:x64 /codepage:65001 /warnaserror+"
set "UI=/r:%FRAME%\WPF\PresentationCore.dll /r:%FRAME%\WPF\PresentationFramework.dll /r:%FRAME%\WPF\WindowsBase.dll /r:System.Xaml.dll"
set "ZIP=/r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll"
set "CORE=src\Version.cs src\Installer.cs src\ResourceUpdate.cs src\LauncherUpdate.cs src\LootModels.cs src\Selection.cs"
set "SOURCES=%CORE% src\WindowsShell.cs src\Setup.cs"
set "ASSETS=/resource:src\Setup.xaml,Setup.xaml /resource:src\Ember.xaml,Ember.xaml /resource:obj\Start-Hellmode-Coop.exe,Start-Hellmode-Coop.exe"
"%CSC%" %COMMON% %UI% /out:obj\MakeIcon.exe tools\MakeIcon.cs || exit /b 1
obj\MakeIcon.exe src\Ember.xaml obj\Ember.ico || exit /b 1
call launcher\build.cmd %1 || exit /b 1
cd /d "%~dp0" || exit /b 1
copy /y launcher\dist\Start-Hellmode-Coop.exe obj\Start-Hellmode-Coop.exe >nul || exit /b 1
"%CSC%" %COMMON% %UI% %ZIP% %ASSETS% /win32icon:obj\Ember.ico /win32manifest:src\app.manifest /target:winexe /out:dist\Hellmode-Coop-Setup.exe %SOURCES% || exit /b 1
echo Built dist\Hellmode-Coop-Setup.exe
"%CSC%" %COMMON% %ZIP% /resource:obj\Start-Hellmode-Coop.exe,Start-Hellmode-Coop.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:obj\Ember.ico /win32manifest:src\app.manifest /target:winexe /out:dist\Hellmode-Coop-Update.exe %CORE% src\UpdateWindow.cs || exit /b 1
echo Built dist\Hellmode-Coop-Update.exe
if /i not "%~1"=="test" exit /b 0
if not exist "obj\legacy" mkdir "obj\legacy"
"%CSC%" %COMMON% /define:LEGACY_LAUNCHER /target:winexe /r:System.Windows.Forms.dll /out:obj\legacy\Start-Hellmode-Coop.exe src\Launcher.cs tests\LauncherUpdateTests.cs || exit /b 1
"%CSC%" %COMMON% %ZIP% /resource:obj\Start-Hellmode-Coop.exe,Start-Hellmode-Coop.exe /out:obj\LauncherUpdateTests.exe %CORE% tests\LauncherUpdateTests.cs || exit /b 1
obj\LauncherUpdateTests.exe || exit /b 1
"%CSC%" %COMMON% %UI% %ZIP% %ASSETS% /main:Tests /out:obj\Tests.exe %SOURCES% tests\Tests.cs || exit /b 1
obj\Tests.exe
exit /b %errorlevel%
