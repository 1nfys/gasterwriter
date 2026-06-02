@echo off
echo ==============================================
echo       GasterWriter Build Script (C# 5 / .NET 4.0)
echo ==============================================
echo(

set "CSC_PATH=C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"

if not exist "%CSC_PATH%" goto nocsc
if not exist "withhands.mp3" goto nomp3
if not exist "icon.ico" goto noicon

set "GAC_DIR=C:\Windows\Microsoft.NET\assembly"
set "WB_PATH=%GAC_DIR%\GAC_MSIL\WindowsBase\v4.0_4.0.0.0__31bf3856ad364e35\WindowsBase.dll"
set "PC_PATH=%GAC_DIR%\GAC_64\PresentationCore\v4.0_4.0.0.0__31bf3856ad364e35\PresentationCore.dll"

echo [INFO] Compiling GasterWriter.exe using native .NET Framework compiler...
"%CSC_PATH%" /target:winexe /out:GasterWriter.exe /platform:x64 /resource:withhands.mp3 /win32icon:icon.ico /r:"%WB_PATH%" /r:"%PC_PATH%" /r:"System.Windows.Forms.dll" /r:"System.Drawing.dll" /r:"System.dll" Program.cs

if %errorlevel% neq 0 goto compile_failed

echo(
echo [SUCCESS] Successfully compiled GasterWriter.exe!
echo [INFO] Executable is fully standalone.
goto end

:compile_failed
echo(
echo [ERROR] Compilation failed.
goto end

:nocsc
echo [ERROR] Pre-installed C# compiler (csc.exe) not found at:
echo "%CSC_PATH%"
echo Please make sure .NET Framework is enabled in Windows Features.
goto end

:nomp3
echo [ERROR] withhands.mp3 not found in root directory!
goto end

:noicon
echo [ERROR] icon.ico not found in root directory!
goto end

:end
pause
