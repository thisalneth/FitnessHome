@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0audit-packages.ps1" %*
set "FH_EXIT=%ERRORLEVEL%"
if not "%FH_EXIT%"=="0" goto failed
if defined FH_NO_PAUSE exit /b 0
echo %CMDCMDLINE% | find /i "/c" >nul
if not errorlevel 1 pause
exit /b 0
:failed
echo.
echo audit-packages failed. Read the message above.
if not defined FH_NO_PAUSE pause
exit /b %FH_EXIT%
