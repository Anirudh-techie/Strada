param([int]$WaitFor=0,[int]$MovieProcess=0,[string]$Python=".cache/py/Scripts/python.exe")
$ErrorActionPreference="Stop"
Set-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
function Wait-IfActive([int]$Number){
    if($Number -and (Get-Process -Id $Number -ErrorAction SilentlyContinue)){Wait-Process -Id $Number -ErrorAction SilentlyContinue}
}
function Invoke-Checks([string]$Name,[string[]]$Arguments){
    $target="Reports/$Name.txt"
    $result=& $Python @Arguments
    $code=$LASTEXITCODE
    $result | Set-Content -Encoding UTF8 -LiteralPath $target
    Write-Output $result
    if($code -ne 0){throw "Verification failed in $Name"}
}
Wait-IfActive $WaitFor
Invoke-Checks 'textures' @('Tools/texture_audit.py')
if(Test-Path -LiteralPath 'Reports/SummitRevision/Gallery/view11.png'){
    Invoke-Checks 'detail' @('Tools/compare_detail.py')
}
Invoke-Checks 'handling' @('Tools/handling.py')
Invoke-Checks 'sections' @('Tools/sections.py')
Invoke-Checks 'validation' @('Tools/validate.py')
Invoke-Checks 'orders' @('-m','Tools.orders')
& $Python Tools/frametimes.py
if($LASTEXITCODE -ne 0){throw 'Plot failed'}
Invoke-Checks 'package' @('Tools/package.py')
& $Python Tools/package.py --check
if($LASTEXITCODE -ne 0){throw 'Archive verification failed'}
Wait-IfActive $MovieProcess
if($MovieProcess){
    & $Python Tools/replay.py
    if($LASTEXITCODE -ne 0){throw 'Telemetry export failed'}
}
& ./Tools/smoke.ps1
& ./Tools/probe.ps1 -Test Pedals -Save -Mode inputs -Seconds 19 -Options '--photos'
Write-Output "Verification and archive tests complete"
