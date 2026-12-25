@echo off
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0publish-win.ps1" %*
exit /b %ERRORLEVEL%
