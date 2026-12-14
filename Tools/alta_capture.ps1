param([switch]$IncludeGallery)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
function Measure-ExportedDrive([string]$Name,[int]$Seconds,[string]$Driving){
    & ./Tools/probe.ps1 -Test ("Alta"+$Name) -Mode drive -Seconds $Seconds -Options ($Driving+" --quiet-device") -Device -Save
}
Measure-ExportedDrive 'Forest' 34 '--car=c7 --inside --start=2180'
Measure-ExportedDrive 'Chase' 34 '--car=rs --start=2180'
Measure-ExportedDrive 'Wet' 22 '--car=nsx --inside --start=1450'
Measure-ExportedDrive 'Full' 140 '--car=r35 --inside --time-attack'
if($IncludeGallery){
    & ./Tools/probe.ps1 -Test 'AltaGallery' -Mode views -Options '--car=rs' -Save
    foreach($car in 'rs','c7','nsx','r35','c110'){
        if($car -ne 'rs'){& ./Tools/probe.ps1 -Test ('AltaView_'+$car) -Mode views -Options ("--garage-check --car="+$car) -Save}
        & ./Tools/probe.ps1 -Test ('AltaBefore_'+$car) -Mode views -Options ("--garage-check --car="+$car) -Save -Player 'Linea'
    }
}
& .cache/py/Scripts/python.exe Tools/alta_reports.py
if ($LASTEXITCODE) {throw 'Report verification failed'}
