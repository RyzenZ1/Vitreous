@echo off
rem Vitreous: builds Vitreous.exe (120 fps), Vitreous-HighFPS.exe (144 fps) and Vitreous-LowFPS.exe (60 fps).
rem Set CI=1 to skip the "press any key" pauses (the GitHub workflows do).
rem Needs only what ships with Windows plus the Windows SDK metadata file Windows.winmd (found automatically).
cd /d "%~dp0"
set FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
set WPF=%FW%\WPF
set "UM=C:\Program Files (x86)\Windows Kits\10\UnionMetadata"
set "WINMD="
if exist "%UM%" for /f "delims=" %%d in ('dir /b /ad /o-n "%UM%" ^| findstr /v /b /i "Facade"') do if not defined WINMD if exist "%UM%\%%d\Windows.winmd" set "WINMD=%UM%\%%d\Windows.winmd"
if not defined WINMD (
  echo.
  echo Could not find the Windows SDK file Windows.winmd.
  echo Install the Windows 11 SDK once, then run Build.cmd again:
  echo     winget install Microsoft.WindowsSDK.10.0.26100
  echo.
  if not defined CI pause
  exit /b 1
)
echo Using %WINMD%
if not exist "%FW%\csc.exe" ( echo Could not find %FW%\csc.exe & (if not defined CI pause) & exit /b 1 )
if not exist Vitreous.ico powershell -NoProfile -File MakeIcon.ps1
rem The symbols are in quotes because cmd treats a bare semicolon as an argument separator.
call :build Vitreous.exe "FRIENDS"
if errorlevel 1 goto failed
call :build Vitreous-HighFPS.exe "FRIENDS;HIGHFPS"
if errorlevel 1 goto failed
call :build Vitreous-LowFPS.exe "FRIENDS;LOWFPS"
if errorlevel 1 goto failed
echo.
echo Done. Close any running copy first (taskkill /f /im Vitreous.exe), then run Vitreous.exe.
if not defined CI pause
exit /b 0

:failed
echo.
echo The build failed. The error lines above say why. Please open an issue with them if you need help.
if not defined CI pause
exit /b 1

:build
"%FW%\csc.exe" /nologo /optimize+ /target:winexe /platform:x64 /define:%~2 /out:%~1 /win32icon:Vitreous.ico /win32manifest:Vitreous.manifest ^
 /r:"%WPF%\PresentationFramework.dll" /r:"%WPF%\PresentationCore.dll" /r:"%WPF%\WindowsBase.dll" /r:"%FW%\System.Xaml.dll" ^
 /r:"%FW%\System.Windows.Forms.dll" /r:"%FW%\System.Drawing.dll" ^
 /r:"%FW%\System.Management.dll" /r:"%FW%\System.Security.dll" /r:"%FW%\System.Web.Extensions.dll" /r:"%FW%\System.IO.Compression.dll" /r:"%FW%\System.IO.Compression.FileSystem.dll" ^
 /r:"%FW%\System.Runtime.dll" /r:"%FW%\System.Runtime.WindowsRuntime.dll" /r:"%FW%\System.Runtime.InteropServices.WindowsRuntime.dll" ^
 /r:"%WINMD%" ^
 /resource:Vitreous.ico,Vitreous.ico ^
 src\Vitreous.cs src\Island.cs src\Setup.cs src\Style.cs src\Tools.cs src\Agents.cs src\Code.cs src\Surface.cs src\Player.cs src\Guard.cs src\AgentIcons.cs
exit /b %errorlevel%
