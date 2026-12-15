@echo off
setlocal
cd /d "%~dp0"
echo Assembling and checking Strada for Windows...
powershell.exe -NoProfile -Command "$ErrorActionPreference='Stop'; $out=Join-Path $pwd 'Strada-Windows.zip'; if(!(Test-Path -LiteralPath $out)){$dst=[IO.File]::Open($out,'CreateNew','Write'); try{foreach($p in (Get-Content -LiteralPath Windows.list)){$src=[IO.File]::OpenRead((Join-Path $pwd $p));try{$src.CopyTo($dst)}finally{$src.Dispose()}}}finally{$dst.Dispose()}};$algo=[Security.Cryptography.SHA256]::Create();$zip=[IO.File]::OpenRead($out);try{$hex=[BitConverter]::ToString($algo.ComputeHash($zip)).Replace('-','')}finally{$zip.Dispose();$algo.Dispose()}; if($hex -ne (Get-Content -LiteralPath Windows.sha256)){throw 'Checksum mismatch. Use a fresh extraction of the complete download.'}"
if errorlevel 1 goto failed
echo Verified. Extract Strada-Windows.zip and launch Strada.exe from the Strada folder.
if not defined STRADA_TEST pause
exit /b 0
:failed
echo The build could not be assembled. Check above for details.
if not defined STRADA_TEST pause
exit /b 1
