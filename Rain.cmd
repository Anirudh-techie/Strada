@echo off
setlocal
cd /d "%~dp0"
if not exist "Strada.exe" if exist "%~dp0Alta\Strada.exe" cd /d "%~dp0Alta"
if not exist "Strada.exe" cd /d "%~dp0Vetta"
start "" "%CD%\Strada.exe" -- --start=1450 --inside
