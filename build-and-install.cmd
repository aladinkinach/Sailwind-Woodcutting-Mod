@echo off
setlocal
cd /d "%~dp0"
echo Sailwind Woodcutting v0.2.3 - experimental
echo This script compiles the supplied source locally; no downloads.
echo.
set "GAME=C:\Program Files (x86)\Steam\steamapps\common\Sailwind"
if not "%~1"=="" set "GAME=%~1"
if not exist "%GAME%\Sailwind_Data\Managed\Assembly-CSharp.dll" (
    echo Default installation was not found.
    set /p "GAME=Enter the Sailwind installation folder (without quotes): "
)
set "MANAGED=%GAME%\Sailwind_Data\Managed"
set "CORE=%GAME%\BepInEx\core"
if not exist "%MANAGED%\Assembly-CSharp.dll" goto missing
if not exist "%CORE%\BepInEx.dll" goto missing
if not exist "%CORE%\0Harmony.dll" goto missing
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
    echo Microsoft .NET Framework C# compiler not found.
    echo Please send this message to the mod developer.
    pause
    exit /b 1
)
if not exist "build" mkdir "build"
if not exist "build" goto nooutput
if exist "build\SailwindWoodcutting.dll" del /q "build\SailwindWoodcutting.dll"
(
    echo /target:library
    echo /platform:anycpu
    echo /optimize+
    echo /langversion:5
    echo /out:"%~dp0build\SailwindWoodcutting.dll"
    echo /reference:"%MANAGED%\Assembly-CSharp.dll"
    echo /reference:"%CORE%\BepInEx.dll"
    echo /reference:"%CORE%\0Harmony.dll"
    for %%F in (mscorlib.dll System.dll System.Core.dll UnityEngine.dll UnityEngine.CoreModule.dll UnityEngine.TextRenderingModule.dll UnityEngine.PhysicsModule.dll UnityEngine.TerrainModule.dll UnityEngine.TerrainPhysicsModule.dll UnityEngine.InputLegacyModule.dll netstandard.dll System.Runtime.dll System.Collections.dll System.Reflection.dll System.Text.RegularExpressions.dll) do (
        if exist "%MANAGED%\%%F" echo /reference:"%MANAGED%\%%F"
    )
    for %%F in (netstandard.dll System.Runtime.dll System.Collections.dll System.Reflection.dll System.Text.RegularExpressions.dll) do (
        if not exist "%MANAGED%\%%F" if exist "%MANAGED%\Facades\%%F" echo /reference:"%MANAGED%\Facades\%%F"
    )
    echo "%~dp0SailwindWoodcutting.cs"
) > "build\compile.rsp"
"%CSC%" /nologo /noconfig /nostdlib+ @"build\compile.rsp" > "build\build.log" 2>&1
set "BUILD_RESULT=%ERRORLEVEL%"
type "build\build.log"
if not "%BUILD_RESULT%"=="0" (
    echo.
    echo COMPILATION FAILED - previous installed DLL was not replaced. Send build\build.log to the mod developer.
    pause
    exit /b 1
)
if not exist "build\SailwindWoodcutting.dll" (
    echo.
    echo COMPILATION FAILED - previous installed DLL was not replaced. Send build\build.log to the mod developer.
    pause
    exit /b 1
)
echo.
echo Compilation succeeded. Close Sailwind before installing.
echo Destination: "%GAME%\BepInEx\plugins\SailwindWoodcutting\"
choice /c YN /n /m "Install the compiled mod now? [Y=Yes, N=No] "
if errorlevel 2 goto manual
if not exist "%GAME%\BepInEx\plugins\SailwindWoodcutting" mkdir "%GAME%\BepInEx\plugins\SailwindWoodcutting"
if exist "%GAME%\BepInEx\plugins\SailwindWoodcutting\SailwindWoodcutting.dll" (
    if not exist "build\SailwindWoodcutting.previous.dll" copy /y "%GAME%\BepInEx\plugins\SailwindWoodcutting\SailwindWoodcutting.dll" "build\SailwindWoodcutting.previous.dll" >nul
)
copy /y "build\SailwindWoodcutting.dll" "%GAME%\BepInEx\plugins\SailwindWoodcutting\SailwindWoodcutting.dll" >nul
if errorlevel 1 (
    echo Automatic installation failed. You may copy the DLL manually.
    goto manual
)
echo.
echo INSTALLATION SUCCEEDED. Check for Loading [Sailwind Woodcutting 0.2.3] in the BepInEx log.
pause
exit /b 0

:manual
echo.
echo Compiled DLL: "%~dp0build\SailwindWoodcutting.dll"
echo Copy it to the BepInEx plugins folder if desired.
pause
exit /b 0

:missing
echo Could not locate the required Sailwind or BepInEx files.
echo Check the game installation path.
pause
exit /b 1

:nooutput
echo Could not create the build folder. Extract the zip to a writable folder.
pause
exit /b 1
