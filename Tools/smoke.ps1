# Start a copy extracted from the portable release, with a path containing spaces.
# Screenshots intentionally block presentation. This check is for content and loading only.
param([int]$WaitFor=0,[int]$WaitForGraphics=0,[switch]$FixtureClock)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
if($WaitFor -and (Get-Process -Id $WaitFor -ErrorAction SilentlyContinue)){Wait-Process -Id $WaitFor}
$folder=Join-Path "$PWD/.cache" ("Portable check "+[guid]::NewGuid().ToString('N'))
$name=if($FixtureClock){'AltaWetImpactFixed'}else{'AltaWetImpact'}
$report=New-Item -ItemType Directory -Path "Reports/$name" -Force
$log=Join-Path $report.FullName 'engine.txt'
Expand-Archive -LiteralPath "$PWD/Strada-Alta-MX-Win64.zip" -DestinationPath $folder
$root=Join-Path $folder 'Strada'
if(!(Test-Path -LiteralPath "$root/Mouse test.cmd")){throw 'Missing parked mouse test'}
if(!(Test-Path -LiteralPath "$root/Rain.cmd")){throw 'Missing rain launch script'}
$flags='--fullscreen --audio-driver Dummy --log-file "'+$log+'" -- --bench --car=c7 --inside --start=1450 --rig --photos --seconds=5 --out="'+$report.FullName+'"'
if($FixtureClock){
    # Check the DLL and data in the extracted directory with or without a free GPU.
    # Godot writes its own log before process teardown. Windows PowerShell
    # can return before a redirected console pipe has flushed its tail.
    $logic=Join-Path $report.FullName 'logic.txt'
    $logicFlags='--headless --fixed-fps 60 --log-file "'+$logic+'" -- --bench --car=c7 --inside --start=1450 --rig --seconds=5 --out=../logic'
    $preview=Start-Process -FilePath "$root/Strada.exe" -WorkingDirectory $root -ArgumentList $logicFlags -PassThru -WindowStyle Hidden -RedirectStandardOutput ".cache/wetLogic.stdout" -RedirectStandardError ".cache/wetLogic.stderr"
    $handle=$preview.Handle
    $preview.WaitForExit()
    if($preview.ExitCode -ne 0){throw "Extracted logic run exited with $($preview.ExitCode)"}
    if(!(Select-String -LiteralPath $logic -Pattern '^Rail ') -or !(Select-String -LiteralPath $logic -Pattern '^Finished .* [1-9][0-9]* impacts')){throw "Missing physics collision in $logic"}
    if(Select-String -LiteralPath $logic -Pattern '^ERROR:|SCRIPT ERROR|Unhandled Exception'){throw "See $logic"}
    Write-Output 'Extracted physics replay passed'
    if($WaitForGraphics -and (Get-Process -Id $WaitForGraphics -ErrorAction SilentlyContinue)){Wait-Process -Id $WaitForGraphics -ErrorAction SilentlyContinue}
    $flags=$flags.Replace('--fullscreen','--windowed --resolution 1920x1080 --fixed-fps 60')
}
$process=Start-Process -FilePath "$root/Strada.exe" -WorkingDirectory $root -ArgumentList $flags -Wait -PassThru -WindowStyle Hidden -RedirectStandardError ".cache/smoke.stderr"
if(Test-Path ".cache/smoke.stderr"){Get-Content ".cache/smoke.stderr" | Add-Content $log}
if($process.ExitCode -or (Select-String -LiteralPath $log -Pattern '^ERROR:|SCRIPT ERROR|SHADER ERROR|Unhandled Exception')){throw "See $log"}
if(!(Select-String -LiteralPath $log -Pattern '^Rail ')){throw 'Missing wet impact'}
if(!(Test-Path -LiteralPath "$report/event165.png")){throw 'Missing post-impact view'}
Get-Content $log -Tail 9
Write-Output "Verified portable launch, wet cockpit and impact in $root"
