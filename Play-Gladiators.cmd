@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "game=%~dp0Unity\Builds\QualityPreview"
if exist "%~dp0Unity\Builds\QualityPreviewQ12\build.txt" set "game=%~dp0Unity\Builds\QualityPreviewQ12"
if exist "%~dp0Unity\Builds\QualityPreviewQ13\build.txt" set "game=%~dp0Unity\Builds\QualityPreviewQ13"
if not exist "%~dp0Unity\Builds\QualityPreviewQ13\build.txt" if exist "%~dp0Unity\Builds\QualityPreviewQ14\build.txt" set "game=%~dp0Unity\Builds\QualityPreviewQ14"
if not exist "%~dp0Unity\Builds\QualityPreviewQ13\build.txt" if exist "%~dp0Unity\Builds\QualityPreviewQ15\build.txt" set "game=%~dp0Unity\Builds\QualityPreviewQ15"
if not exist "%~dp0Unity\Builds\QualityPreviewQ13\build.txt" if exist "%~dp0Unity\Builds\QualityPreviewQ16\build.txt" set "game=%~dp0Unity\Builds\QualityPreviewQ16"
if not exist "%~dp0Unity\Builds\QualityPreviewQ13\build.txt" if exist "%~dp0Unity\Builds\QualityPreviewQ17b\build.txt" set "game=%~dp0Unity\Builds\QualityPreviewQ17b"
if not exist "%~dp0Unity\Builds\QualityPreviewQ13\build.txt" if exist "%~dp0Unity\Builds\QualityPreviewQ18\build.txt" set "game=%~dp0Unity\Builds\QualityPreviewQ18"
if /I "%~1"=="--q18" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ18"
    shift
)
if /I "%~1"=="--q17" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ17b"
    shift
)
if /I "%~1"=="--q16" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ16"
    shift
)
if /I "%~1"=="--q15" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ15"
    shift
)
if /I "%~1"=="--q13" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ13"
    shift
)
if /I "%~1"=="--q14" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ14"
    shift
)
set "data=%game%\Gladiators_Data"
set "assets=%data%\StreamingAssets"
for %%f in (Gladiators.exe UnityPlayer.dll GameAssembly.dll build.txt) do (
    call :required "%game%\%%f" || goto missing
)
findstr /B /I /C:"QualityPreview" "%game%\build.txt" >nul || goto edition
if exist "%data%\data.unity3d" (
    call :required "%data%\data.unity3d" || goto missing
) else (
    call :required "%data%\globalgamemanagers" || goto missing
)
for %%n in (0 samurai 2 viking 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19) do (
    call :required "%assets%\Fighters\%%n.glb" || goto missing
)
for %%n in (2 4 6 7 8 9 10 11 12 15 16 18 22 24 28 29 30 31 32 33 35 37 39 41 42 43 44 45 46 47 48 49 50 51 52 53 54 55 56 57 58 59 60 61 62 63 64 65 66 67 68 69 70 72 73 74 75 76 77 78 79 80 81 82 83 84 85 86 87 88 89 90 91 92 93 94 95 96 97 98 99 100 103 104 105 106 107 108 109 110 111 112 113 114) do (
    call :required "%assets%\Expansion\%%n.bytes" || goto missing
)
type "%game%\build.txt"
echo.
echo Found all 114 fighter files.
if /I "%~1"=="--check" exit /b 0
if /I "%~1"=="--guide" (
    call :required "%game%\FieldGuide.html" || goto missing
    start "" "%game%\FieldGuide.html"
    exit /b 0
)
if /I "%~1"=="--dx12" (
    start "" /D "%game%" "%game%\Gladiators.exe" -force-d3d12
    exit /b 0
)
start "" /D "%game%" "%game%\Gladiators.exe"
exit /b 0

:required
if not exist "%~1" goto unavailable
if %~z1 LEQ 0 goto unavailable
exit /b 0
:unavailable
echo Missing or empty file "%~1"
exit /b 1
:edition
echo Expected the QualityPreview edition. Check "%game%\build.txt".
:missing
echo The Windows quality preview is incomplete.
echo Open the Unity project and choose Gladiators ^> Build Q18 preview.
if /I not "%~1"=="--check" pause
exit /b 1
