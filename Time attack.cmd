@echo off
setlocal
cd /d "%~dp0"
if not exist "Strada.exe" if exist "%~dp0Alta\Strada.exe" cd /d "%~dp0Alta"
start "" "%CD%\Strada.exe" -- --time-attack --inside %*
