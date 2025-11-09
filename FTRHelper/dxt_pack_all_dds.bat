@echo off
setlocal ENABLEDELAYEDEXPANSION

set "FTR=FTRHelper.exe"

set "SRC=%~1"
if "%SRC%"=="" set "SRC=."

for %%F in ("%SRC%\*.dds") do (
    if exist "%%F" (
        echo [PACK] %%~nxF
        "%FTR%" dxtpack "%%F" dummy
    )
)

endlocal
