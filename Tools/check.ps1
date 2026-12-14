param([int]$AfterProcess=0)
# Run each test in a separate release process. Captures never share a benchmark run.
Set-Location -LiteralPath (Split-Path $PSScriptRoot -Parent)
$ErrorActionPreference='Stop'
if ($AfterProcess -and (Get-Process -Id $AfterProcess -ErrorAction SilentlyContinue)) {Wait-Process -Id $AfterProcess}
function Invoke-DriveCheck([string]$Folder, [string]$Flags, [string]$EngineFlags='--fullscreen') {
    $target=New-Item -ItemType Directory -Force -Path "Reports/$Folder"
    $log=Join-Path $target.FullName 'engine.txt'
    $params="$EngineFlags --log-file `"$log`" -- $Flags --out=../Reports/$Folder"
    $p=Start-Process -FilePath "$PWD/Prisma/Strada.exe" -ArgumentList $params -WindowStyle Hidden -PassThru -Wait -RedirectStandardError ".cache/$Folder.err"
    if($p.ExitCode -ne 0) {throw "Drive check $Folder failed"}
    if(Test-Path ".cache/$Folder.err"){Get-Content ".cache/$Folder.err" | Add-Content $log}
    if(Select-String -Path $log -Pattern '^ERROR:'){throw "Errors in $log"}
    Write-Output "$Folder complete"
}
Invoke-DriveCheck 'FSR2' '--bench --test1440 --seconds=32'
Invoke-DriveCheck 'inputs' '--verify --seconds=12' '--fullscreen --audio-driver Dummy'
Invoke-DriveCheck 'Release' '--scout'
