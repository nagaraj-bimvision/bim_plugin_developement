
@echo off
setlocal EnableExtensions

echo ==========================================
echo       BVD REVIT 2024 INSTALLER BUILD
echo ==========================================

set "ROOT=%~dp0.."
set "SOLUTION=%ROOT%\BVD.Revit.Plugin.sln"
set "REVIT_OUTPUT=%ROOT%\BVD.Revit\bin\Release"
set "PUBLISH=%~dp0Publish"
set "SCRIPT=%~dp0Scripts\BVD.Revit.Plugin.iss"

echo.
echo [1/4] Building Visual Studio solution...

msbuild "%SOLUTION%" /m /t:Rebuild ^
 /p:Configuration=Release ^
 /p:Platform=x64

if errorlevel 1 goto BuildFailed

echo.
echo [2/4] Validating Revit output...

if not exist "%REVIT_OUTPUT%\BVD.Revit.dll" goto MissingRevitDll

if not exist "%REVIT_OUTPUT%\BVD.Revit.Core.dll" goto MissingCoreDll

echo.
echo [3/4] Preparing Publish directory...

if exist "%PUBLISH%" rmdir /s /q "%PUBLISH%"

mkdir "%PUBLISH%"

xcopy "%REVIT_OUTPUT%\*" "%PUBLISH%\" /E /I /Y

if errorlevel 1 goto CopyFailed

echo.
echo [4/4] Compiling EXE installer...

ISCC.exe "%SCRIPT%"

if errorlevel 1 goto InstallerFailed

echo.
echo ==========================================
echo BUILD SUCCESSFUL!
echo.
echo Installer:
echo installer\Output\BVDRevitPluginSetup.exe
echo ==========================================

exit /b 0

:BuildFailed
echo ERROR: Solution build failed.
exit /b 1

:MissingRevitDll
echo ERROR: BVD.Revit.dll not found.
exit /b 1

:MissingCoreDll
echo ERROR: BVD.Revit.Core.dll not found.
exit /b 1

:CopyFailed
echo ERROR: Publish copy failed.
exit /b 1

:InstallerFailed
echo ERROR: Inno Setup compilation failed.
exit /b 1
