@echo off
setlocal
set "game=%~dp0Unity\Builds\QualityPreview"
if not exist "%game%\Gladiators.exe" goto missing
if not exist "%game%\Gladiators_Data\data.unity3d" if not exist "%game%\Gladiators_Data\globalgamemanagers" goto missing
if not exist "%game%\build.txt" goto missing
echo Starting the local Windows quality preview
type "%game%\build.txt"
echo.
start "" /D "%game%" "%game%\Gladiators.exe"
exit /b 0
:missing
echo The Windows quality preview is incomplete.
echo Open the Unity project and choose Gladiators ^> Build quality preview.
pause
exit /b 1
