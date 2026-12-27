@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build-installers.ps1" %*
set "FH_EXIT=%ERRORLEVEL%"
if not "%FH_EXIT%"=="0" goto failed
exit /b 0
:failed
echo.
echo build-installers failed. Read the message above.
if not defined FH_NO_PAUSE pause
exit /b %FH_EXIT%
