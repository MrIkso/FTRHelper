@echo off
setlocal ENABLEDELAYEDEXPANSION

set "FTR=FTRHelper.exe"

set "SRC=%~1"
if "%SRC%"=="" set "SRC=."

for %%F in ("%SRC%\*.dxt") do (
    if exist "%%F" (
        echo [UNPACK] %%~nxF
        "%FTR%" dxtunpack "%%F"
    )
)

endlocal
