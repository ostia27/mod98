@echo off
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0install.ps1" -Uninstall %*
set "RC=%ERRORLEVEL%"
if /i "%CMDCMDLINE:~0,6%"=="cmd /c" pause
exit /b %RC%
