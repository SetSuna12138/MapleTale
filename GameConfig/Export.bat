@echo off
setlocal
set "PSModulePath=%SystemRoot%\System32\WindowsPowerShell\v1.0\Modules"
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Export.ps1" %*
set "rc=%errorlevel%"
if "%~1"=="" pause
exit /b %rc%
