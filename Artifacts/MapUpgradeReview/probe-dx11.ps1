$ErrorActionPreference = 'Stop'
$reviewFolder = 'D:/Game/DungeonMerchant/Artifacts/MapUpgradeReview'
$existingRun = Get-Process -Id 7660 -ErrorAction SilentlyContinue
if ($existingRun -and $existingRun.Path -eq 'D:\Game\DungeonMerchant\Builds\MapUpgradedFinal\MapUpgraded.exe') {
    $existingRun.WaitForExit()
}
$probes = @(
    @{ Name = 'ProbeDX11Baseline'; Exe = 'D:/Game/DungeonMerchant/Builds/MapBaselineRendered/MapBaseline.exe'; Extra = '' },
    @{ Name = 'ProbeDX11Day'; Exe = 'D:/Game/DungeonMerchant/Builds/MapUpgradedFinal/MapUpgraded.exe'; Extra = '' },
    @{ Name = 'ProbeDX11Dusk'; Exe = 'D:/Game/DungeonMerchant/Builds/MapUpgradedFinal/MapUpgraded.exe'; Extra = '--dusk' }
)
foreach ($probe in $probes) {
    $probeFolder = Join-Path $reviewFolder $probe.Name
    if (Test-Path -LiteralPath $probeFolder) { throw "Probe output already exists: $probeFolder" }
    $arguments = "-batchmode -force-d3d11 -windowed -screen-width 1920 -screen-height 1080 -logFile $reviewFolder/$($probe.Name).log --map-benchmark $probeFolder $($probe.Extra)"
    $probeProcess = Start-Process -FilePath $probe.Exe -ArgumentList $arguments -WindowStyle Hidden -PassThru
    $deadline = [DateTime]::UtcNow.AddSeconds(150)
    $trialFile = Join-Path $probeFolder 'trial-0.json'
    while (!(Test-Path -LiteralPath $trialFile) -and !$probeProcess.HasExited -and [DateTime]::UtcNow -lt $deadline) {
        Start-Sleep -Milliseconds 500
        $probeProcess.Refresh()
    }
    if (!$probeProcess.HasExited) { Stop-Process -Id $probeProcess.Id }
    if (!(Test-Path -LiteralPath $trialFile)) { throw "Probe did not complete route: $($probe.Name)" }
    Write-Output $probe.Name
    Get-Content -LiteralPath $trialFile
}
