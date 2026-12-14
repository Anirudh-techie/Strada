@echo off
setlocal
cd /d "%~dp0"
if exist "%~dp0Strada.exe" (
  start "" "%~dp0Strada.exe" -- --mouse-check
) else (
  start "" "%~dp0Alta\Strada.exe" -- --mouse-check
)
