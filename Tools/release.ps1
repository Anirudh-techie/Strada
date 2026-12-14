param([int]$WaitFor=0)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
if($WaitFor -and (Get-Process -Id $WaitFor -ErrorAction SilentlyContinue)){Wait-Process -Id $WaitFor}
function Invoke-ReleaseDrive([string]$Name,[string]$Mode,[int]$Seconds,[string]$Options=''){
    Write-Output ("Starting "+$Name)
    $live=$Mode -in "drive","crash" -and $Options -notmatch "--photos"
    if($live){$Options="--quiet-device $Options"}
    & ./Tools/probe.ps1 -Save -Device:$live -Test $Name -Mode $Mode -Seconds $Seconds -Options $Options
    Write-Output ("Completed "+$Name)
}
Invoke-ReleaseDrive 'Chase' 'drive' 140
Invoke-ReleaseDrive 'Driver' 'drive' 140 '--inside'
Invoke-ReleaseDrive 'Upscale' 'drive' 38 '--test1440 --start=1290'
Invoke-ReleaseDrive 'Controls' 'inputs' 17
Invoke-ReleaseDrive 'Collision' 'crash' 12
Invoke-ReleaseDrive 'Oblique' 'crash' 5 '--rig'
Invoke-ReleaseDrive 'Gallery' 'views' 12
Invoke-ReleaseDrive 'Neutral' 'views' 12 '--clean'
Invoke-ReleaseDrive 'Gallery1440' 'views' 12 '--test1440'
Invoke-ReleaseDrive 'CrashImages' 'crash' 11 '--photos'
Invoke-ReleaseDrive 'FixtureImages' 'crash' 5 '--rig --photos'
Write-Output 'Windows test suite complete'
