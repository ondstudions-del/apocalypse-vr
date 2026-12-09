@echo off
setlocal
REM Runs Unity in batch mode to generate prototype scenes.
REM Adjust UNITY_PATH if Hub installs elsewhere.

set UNITY_PATH=
for /d %%i in ("%ProgramFiles%\Unity\Hub\Editor\*") do set UNITY_PATH=%%i\Editor\Unity.exe
if not exist "%UNITY_PATH%" (
  for /d %%i in ("%LOCALAPPDATA%\Programs\Unity\Hub\Editor\*") do set UNITY_PATH=%%i\Editor\Unity.exe
)

if not exist "%UNITY_PATH%" (
  echo Unity Editor no encontrado. Instala Unity 6000.6.x via Hub.
  exit /b 1
)

echo Using: %UNITY_PATH%
"%UNITY_PATH%" -batchmode -nographics -quit -projectPath "%~dp0.." -executeMethod Apocalypse.EditorTools.PrototypeSceneBuilder.BuildAll -logFile "%~dp0..\Logs\scene-build.log"
echo Exit code: %ERRORLEVEL%
endlocal
