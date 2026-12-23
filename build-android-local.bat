@echo off
setlocal
REM Builds FlappyBird.apk locally bypassing system Java 27 and missing System32 PATH entries.
set "UNITY_EXE=D:\UNITY\6000.6.12f1\Editor\Unity.exe"
set "JAVA_HOME=D:\UNITY\6000.6.12f1\Editor\Data\PlaybackEngines\AndroidPlayer\OpenJDK"
set "PATH=%JAVA_HOME%\bin;C:\WINDOWS\System32;C:\WINDOWS;%PATH%"
set "PROJ_DIR=%~dp0"
if "%PROJ_DIR:~-1%"=="\" set "PROJ_DIR=%PROJ_DIR:~0,-1%"

if not exist "%UNITY_EXE%" (
    echo ERROR: Unity 6000.6.12f1 not found at "%UNITY_EXE%".
    pause
    exit /b 1
)

echo Using OpenJDK 17: %JAVA_HOME%
echo Project: %PROJ_DIR%
echo Building Builds\FlappyBird.apk ...
start /wait "" "%UNITY_EXE%" -batchmode -nographics -quit -projectPath "%PROJ_DIR%" -buildTarget Android -executeMethod AndroidBuildScript.BuildAndroidAPK -logFile "%PROJ_DIR%\build-android-local.log"
set "EXIT_CODE=%ERRORLEVEL%"
if "%EXIT_CODE%"=="0" (
    echo SUCCESS: Builds\FlappyBird.apk created!
) else (
    echo FAILED ^(exit code %EXIT_CODE%^). Check build-android-local.log
)
pause
exit /b %EXIT_CODE%
