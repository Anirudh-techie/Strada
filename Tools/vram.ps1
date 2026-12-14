param([int]$GameProcessId, [string]$Path = "Reports/1080p/dedicated.csv")
"local_time,dedicated_mib,shared_mib" | Set-Content -LiteralPath $Path
while (Get-Process -Id $GameProcessId -ErrorAction SilentlyContinue) {
    $samples=Get-CimInstance Win32_PerfFormattedData_GPUPerformanceCounters_GPUProcessMemory -Filter "Name LIKE 'pid_${GameProcessId}_%'"
    $peak=$samples | Sort-Object DedicatedUsage -Descending | Select-Object -First 1
    if ($peak) {
        $dedicated=[math]::Round($peak.DedicatedUsage/1MB,2)
        $shared=[math]::Round($peak.SharedUsage/1MB,2)
        "$(Get-Date -Format 'HH:mm:ss'),$dedicated,$shared" | Add-Content -LiteralPath $Path
    }
    Start-Sleep -Seconds 3
}
