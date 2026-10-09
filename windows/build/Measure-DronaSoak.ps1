param(
    [Parameter(Mandatory = $true)]
    [ValidateRange(1, 2147483647)]
    [int]$ProcessId,
    [ValidateRange(0, 86400)]
    [double]$DurationSeconds = 1800,
    [ValidateRange(0.1, 60)]
    [double]$IntervalSeconds = 5,
    [string]$OutputPath = (Join-Path $env:LOCALAPPDATA ('Drona\QA\soak-' + [Guid]::NewGuid().ToString('N') + '.csv')),
    [ValidateRange(0, 100000)]
    [double]$MemoryBudgetMiB = 0,
    [ValidateRange(0, 100)]
    [double]$CpuBudgetPercent = 0
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$output = [System.IO.Path]::GetFullPath($OutputPath)
$root = [System.IO.Path]::GetPathRoot($output)
if ($output.StartsWith('\\') -or [System.IO.DriveInfo]::new($root).DriveType -eq [System.IO.DriveType]::Network) {
    throw 'Soak evidence must be written to a local drive.'
}
$summaryPath = [System.IO.Path]::ChangeExtension($output, '.summary.json')
if ((Test-Path -LiteralPath $output) -or (Test-Path -LiteralPath $summaryPath)) {
    throw 'Choose a new output path; previous evidence will not be overwritten.'
}
[System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($output)) | Out-Null
$process = Get-Process -Id $ProcessId -ErrorAction Stop
$started = $process.StartTime.ToUniversalTime()
$processName = $process.ProcessName
$processors = [Environment]::ProcessorCount
$clock = [System.Diagnostics.Stopwatch]::StartNew()
$previousSeconds = 0.0
$previousCpu = $process.TotalProcessorTime.TotalSeconds
$initialCpu = $previousCpu
$samples = [System.Collections.Generic.List[object]]::new()
$source = 'DronaSoak-' + [Guid]::NewGuid().ToString('N')
$timer = [System.Timers.Timer]::new($IntervalSeconds * 1000)
$timer.AutoReset = $true
$stopReason = 'Interrupted'
Register-ObjectEvent -InputObject $timer -EventName Elapsed -SourceIdentifier $source | Out-Null

try {
    $timer.Start()
    while ($true) {
        try {
            $process.Refresh()
            if ($process.HasExited -or $process.StartTime.ToUniversalTime() -ne $started) {
                $stopReason = 'ProcessExitedOrReplaced'
                break
            }
            $elapsed = $clock.Elapsed.TotalSeconds
            $cpu = $process.TotalProcessorTime.TotalSeconds
            $oneCorePercent = $null
            $cpuPercent = $null
            if ($samples.Count -gt 0 -and $elapsed -gt $previousSeconds) {
                $oneCorePercent = [Math]::Max(0, 100 * ($cpu - $previousCpu) / ($elapsed - $previousSeconds))
                $cpuPercent = $oneCorePercent / $processors
            }
            $sample = [pscustomobject][ordered]@{
                TimestampUtc      = [DateTime]::UtcNow.ToString('o')
                ElapsedSeconds    = [Math]::Round($elapsed, 3)
                ProcessId         = $ProcessId
                PrivateBytes      = $process.PrivateMemorySize64
                WorkingSetBytes   = $process.WorkingSet64
                CpuPercent        = $cpuPercent
                CpuPercentOneCore = $oneCorePercent
                HandleCount       = $process.HandleCount
                ThreadCount       = $process.Threads.Count
            }
        }
        catch [System.InvalidOperationException] {
            $stopReason = 'ProcessExitedOrReplaced'
            break
        }
        $sample | Export-Csv -LiteralPath $output -NoTypeInformation -Encoding UTF8 -Append
        $samples.Add($sample)
        $previousSeconds = $elapsed
        $previousCpu = $cpu
        if ($elapsed -ge $DurationSeconds) { $stopReason = 'DurationElapsed'; break }
        $remaining = [Math]::Max(1, [Math]::Ceiling($DurationSeconds - $clock.Elapsed.TotalSeconds))
        $event = Wait-Event -SourceIdentifier $source -Timeout ([int]$remaining)
        if ($null -ne $event) { Remove-Event -EventIdentifier $event.EventIdentifier }
    }
}
catch {
    $stopReason = 'Error'
    throw
}
finally {
    $timer.Stop()
    Unregister-Event -SourceIdentifier $source -ErrorAction SilentlyContinue
    Get-Event -SourceIdentifier $source -ErrorAction SilentlyContinue | Remove-Event
    $timer.Dispose()
    $clock.Stop()
    $peakPrivate = $null
    $privateChange = $null
    $peakWorking = $null
    $averageCpu = $null
    if ($samples.Count -gt 0) {
        $peakPrivate = ($samples | Measure-Object PrivateBytes -Maximum).Maximum
        $peakWorking = ($samples | Measure-Object WorkingSetBytes -Maximum).Maximum
        $privateChange = $samples[$samples.Count - 1].PrivateBytes - $samples[0].PrivateBytes
        if ($samples.Count -gt 1 -and $previousSeconds -gt 0) {
            $averageCpu = [Math]::Max(0, 100 * ($previousCpu - $initialCpu) / $previousSeconds / $processors)
        }
    }
    $summary = [ordered]@{
        AcceptanceStatus          = 'Unreviewed'
        Machine                   = $env:COMPUTERNAME
        OsVersion                 = [Environment]::OSVersion.Version.ToString()
        ProcessName               = $processName
        ProcessId                 = $ProcessId
        ProcessStartedUtc         = $started.ToString('o')
        LogicalProcessors         = $processors
        CpuDefinition             = 'CPU time delta / monotonic elapsed delta / logical processors * 100'
        RequestedDurationSeconds  = $DurationSeconds
        RecordedDurationSeconds   = $clock.Elapsed.TotalSeconds
        IntervalSeconds           = $IntervalSeconds
        SampleCount               = $samples.Count
        StopReason                = $stopReason
        FullThirtyMinutesRecorded = ($stopReason -eq 'DurationElapsed' -and $DurationSeconds -ge 1800 -and $clock.Elapsed.TotalSeconds -ge 1800)
        PeakPrivateBytes          = $peakPrivate
        PeakWorkingSetBytes       = $peakWorking
        PrivateBytesEndMinusStart = $privateChange
        AverageCpuPercent         = $averageCpu
        MemoryBudgetMiB           = $MemoryBudgetMiB
        MemoryBudgetExceeded      = ($MemoryBudgetMiB -gt 0 -and $null -ne $peakPrivate -and $peakPrivate -gt $MemoryBudgetMiB * 1MB)
        CpuBudgetPercent          = $CpuBudgetPercent
        CpuBudgetExceeded         = ($CpuBudgetPercent -gt 0 -and $null -ne $averageCpu -and $averageCpu -gt $CpuBudgetPercent)
        ReviewRequired            = 'Confirm build, display profile, mixed workload, crash logs, warm-up baseline, memory trend, and documented budget exceptions. A CSV is not certification.'
    }
    $summary | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $summaryPath -Encoding UTF8
    $process.Dispose()
}
Write-Output "Recorded $($samples.Count) samples. Acceptance is unreviewed."
Write-Output $output
Write-Output $summaryPath