@echo off
setlocal EnableExtensions DisableDelayedExpansion
set "game=%~dp0Unity\Builds\QualityPreview"
for %%v in (Q12 Q13 Q14 Q15 Q16 Q17b Q18 Q19 Q19b Q20 Q20b Q20c Q20d Q21c Q22 Q22b Q23 Q24 Q25 Q26 Q27 Q27b Q27c) do (
    if exist "%~dp0Unity\Builds\QualityPreview%%v\build.txt" set "game=%~dp0Unity\Builds\QualityPreview%%v"
)
if /I "%~1"=="--q28" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ28"
    shift /1
)
if /I "%~1"=="--q27c" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ27c"
    shift /1
)
if /I "%~1"=="--q27b" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ27b"
    shift /1
)
if /I "%~1"=="--q27" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ27"
    shift /1
)
if /I "%~1"=="--q26" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ26"
    shift /1
)
if /I "%~1"=="--q25" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ25"
    shift /1
)
if /I "%~1"=="--q24" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ24"
    shift /1
)
if /I "%~1"=="--q23" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ23"
    shift /1
)
if /I "%~1"=="--q22b" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ22b"
    shift /1
)
if /I "%~1"=="--q22" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ22"
    shift /1
)
if /I "%~1"=="--q21" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ21c"
    shift /1
)
if /I "%~1"=="--q20" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ20"
    if exist "%~dp0Unity\Builds\QualityPreviewQ20b\build.txt" set "game=%~dp0Unity\Builds\QualityPreviewQ20b"
    if exist "%~dp0Unity\Builds\QualityPreviewQ20c\build.txt" set "game=%~dp0Unity\Builds\QualityPreviewQ20c"
    if exist "%~dp0Unity\Builds\QualityPreviewQ20d\build.txt" set "game=%~dp0Unity\Builds\QualityPreviewQ20d"
    shift /1
)
if /I "%~1"=="--q19" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ19"
    if exist "%~dp0Unity\Builds\QualityPreviewQ19b\build.txt" set "game=%~dp0Unity\Builds\QualityPreviewQ19b"
    shift /1
)
if /I "%~1"=="--q18" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ18"
    shift /1
)
if /I "%~1"=="--q17" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ17b"
    shift /1
)
if /I "%~1"=="--q16" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ16"
    shift /1
)
if /I "%~1"=="--q15" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ15"
    shift /1
)
if /I "%~1"=="--q13" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ13"
    shift /1
)
if /I "%~1"=="--q14" (
    set "game=%~dp0Unity\Builds\QualityPreviewQ14"
    shift /1
)
set "reserve="
for %%v in (Q20 Q20b Q20c Q20d Q21c Q22 Q22b Q23 Q24 Q25 Q26 Q27 Q27b Q27c Q28) do if /I "%game%"=="%~dp0Unity\Builds\QualityPreview%%v" set "reserve=yes"
set "data=%game%\Gladiators_Data"
set "assets=%data%\StreamingAssets"
for %%f in (Gladiators.exe UnityPlayer.dll GameAssembly.dll build.txt) do (
    call :required "%game%\%%f" || goto missing
)
if /I "%game%"=="%~dp0Unity\Builds\QualityPreviewQ28" (
    findstr /B /C:"QualityPreview / Q28-" "%game%\build.txt" >nul || goto edition
)
findstr /B /I /C:"QualityPreview" "%game%\build.txt" >nul || goto edition
if exist "%data%\data.unity3d" (
    call :required "%data%\data.unity3d" || goto missing
) else (
    call :required "%data%\globalgamemanagers" || goto missing
)
for %%n in (0 samurai 2 viking 4 5 6 7 8 9 10 11 12 13 14 15 16 17 18 19) do (
    for %%f in ("%assets%\Fighters\%%n.glb") do if not "%%~zf" GTR "0" (
        echo Missing or empty file %%f
        goto missing
    )
)
for %%n in (2 4 6 7 8 9 10 11 12 15 16 18 22 24 28 29 30 31 32 33 35 37 39 41 42 43 44 45 46 47 48 49 50 51 52 53 54 55 56 57 58 59 60 61 62 63 64 65 66 67 68 69 70 72 73 74 75 76 77 78 79 80 81 82 83 84 85 86 87 88 89 90 91 92 93 94 95 96 97 98 99 100 103 104 105 106 107 108 109 110 111 112 113 114) do (
    for %%f in ("%assets%\Expansion\%%n.bytes") do if not "%%~zf" GTR "0" (
        echo Missing or empty file %%f
        goto missing
    )
    if defined reserve (
        for %%f in ("%assets%\Reserve\%%n.bytes") do if not "%%~zf" GTR "0" (
            echo Missing or empty file %%f
            goto missing
        )
    )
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
if /I "%~1"=="--dx11" (
    start "" /D "%game%" "%game%\Gladiators.exe" -force-d3d11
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
echo Expected the QualityPreview edition matching the requested build. Check "%game%\build.txt".
:missing
echo The Windows quality preview is incomplete.
echo Open the Unity project and build the requested preview from the Gladiators menu.
if /I not "%~1"=="--check" pause
exit /b 1
