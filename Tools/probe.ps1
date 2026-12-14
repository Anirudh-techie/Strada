param([string]$Test='Dry',[string]$Mode='views',[int]$Seconds=14,[string]$Options='',[switch]$Device,[switch]$Save,[int]$WaitFor=0,[switch]$Detailed,[string]$Player="Alta")
$ErrorActionPreference='Stop'
Set-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
if($WaitFor -and (Get-Process -Id $WaitFor -ErrorAction SilentlyContinue)){Wait-Process -Id $WaitFor}
if($Player -eq 'Alta' -and (Test-Path -LiteralPath '.cache/Alta.pending')){throw 'Alta export incomplete'}
$dir=if($Save){'Reports'}else{'.cache'}
$folder=New-Item -ItemType Directory -Path "$dir/$Test" -Force
$log=Join-Path $folder.FullName 'engine.txt'
$flags=switch($Mode){
  'views' {'--scout'}
  'inputs' {'--verify'}
  'drive' {'--bench --record'}
  'lap' {'--bench'}
  'crash' {'--bench --crash --record'}
  default {throw "Unknown test mode $Mode"}
}
$driver=if($Device){''}else{'--audio-driver Dummy'}
if($Detailed){$driver+=" --verbose"}
$display=if($Options -like '*--offscreen*'){'--windowed --borderless --resolution 1920x1080 --position -2400,40'}else{'--fullscreen'}
$p=Start-Process -FilePath "$PWD/$Player/Strada.exe" -ArgumentList "$display $driver --log-file `"$log`" -- $flags $Options --seconds=$Seconds --out=../$dir/$Test" -PassThru -WindowStyle Hidden -RedirectStandardError ".cache/$Test.stderr"
$handle=$p.Handle
if($Save -and $Mode -in ('drive','lap')){
   & ./Tools/vram.ps1 -GameProcessId $p.Id -Path "$dir/$Test/dedicated.csv"
}
$p.WaitForExit()
if(Test-Path ".cache/$Test.stderr"){Get-Content ".cache/$Test.stderr" |Add-Content $log}
if($p.ExitCode -ne 0 -or (Select-String -LiteralPath $log -Pattern '^ERROR:|SCRIPT ERROR|SHADER ERROR|Unhandled Exception')) {throw "See $log"}
Get-Content $log -Tail 8
