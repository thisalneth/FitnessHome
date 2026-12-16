@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0reset-database.ps1" %*
set "FH_EXIT=%ERRORLEVEL%"
if not "%FH_EXIT%"=="0" goto failed
if defined FH_NO_PAUSE exit /b 0
echo %CMDCMDLINE% | find /i "/c" >nul
if not errorlevel 1 pause
exit /b 0
:failed
echo.
echo reset-database failed. Read the message above.
if not defined FH_NO_PAUSE pause
exit /b %FH_EXIT%
