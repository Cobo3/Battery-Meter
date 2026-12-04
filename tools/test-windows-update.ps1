# Tries auto-update end to end on Windows, against a local server instead of GitHub. Run from anywhere:
#   powershell -ExecutionPolicy Bypass -File tools\test-windows-update.ps1
#
# It publishes this repo twice into %TEMP%\BatteryMeter-update-test: an "old" exe at the current version
# and a "new" one a patch version higher, serves the new one with a fake "latest release" JSON on
# http://localhost:8765, and starts the old one with BATTERY_METER_RELEASES_URL pointing there and
# BATTERY_METER_UPDATE_NOW=1, which stands in for pressing Update in the popup: it checks at start, downloads,
# verifies, swaps itself for the new one and restarts.
#
# Passes when the exe in the app folder is the new version, runs with --updated-from, and its .old copy
# is gone. Running copies of Battery Meter are stopped first (only one can run) and started again at the
# end; the Start with Windows entry, which the test copy repoints at itself, is put back as it was.
# Exits 0 on success, 1 on failure.

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$work = Join-Path $env:TEMP 'BatteryMeter-update-test'
$server = Join-Path $work 'server'
$app = Join-Path $work 'app'
$exe = Join-Path $app 'BatteryMeter.exe'
$port = 8765
$runKey = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run'
$runValue = 'Battery Meter'

$version = ([xml](Get-Content (Join-Path $root 'Directory.Build.props'))).Project.PropertyGroup.Version
$parts = $version.Trim().Split('.')
$newVersion = '{0}.{1}.{2}' -f $parts[0], $parts[1], ([int]$parts[2] + 1)

function Publish($version, $folder) {
    dotnet publish (Join-Path $root 'src\BatteryMeter') -p:PublishProfile=Shareable "-p:Version=$version" "-p:PublishDir=$folder\" | Out-Host
    if ($LASTEXITCODE -ne 0) { throw "Publishing $version failed." }
}

function TestProcesses {
    Get-CimInstance Win32_Process -Filter "Name = 'BatteryMeter.exe'" | Where-Object { $_.ExecutablePath -like "$work\*" }
}

function WaitUntil([scriptblock]$condition, [int]$seconds) {
    $deadline = (Get-Date).AddSeconds($seconds)
    while ((Get-Date) -lt $deadline) {
        if (& $condition) { return $true }
        Start-Sleep -Seconds 2
    }
    return $false
}

if (Test-Path $work) { Remove-Item $work -Recurse -Force }
New-Item -ItemType Directory $server, $app | Out-Null

Write-Host "Publishing $version (old) and $newVersion (new)..."
Publish $newVersion $server
Publish $version $app

$sha = (Get-FileHash (Join-Path $server 'BatteryMeter.exe') -Algorithm SHA256).Hash.ToLowerInvariant()
@"
{ "tag_name": "v$newVersion", "assets": [ { "name": "BatteryMeter.exe", "browser_download_url": "http://localhost:$port/BatteryMeter.exe", "digest": "sha256:$sha" } ] }
"@ | Set-Content (Join-Path $server 'latest.json') -Encoding ASCII

$savedRun = (Get-ItemProperty $runKey -Name $runValue -ErrorAction SilentlyContinue).$runValue
$wasRunning = @(Get-CimInstance Win32_Process -Filter "Name = 'BatteryMeter.exe'" | ForEach-Object { $_.ExecutablePath } | Select-Object -Unique)
Get-Process BatteryMeter -ErrorAction SilentlyContinue | Stop-Process -Force
Start-Sleep -Seconds 1

$serverJob = Start-Job -ArgumentList $server, $port -ScriptBlock {
    param($folder, $port)
    $listener = New-Object System.Net.HttpListener
    $listener.Prefixes.Add("http://localhost:$port/")
    $listener.Start()
    while ($true) {
        $context = $listener.GetContext()
        $file = Join-Path $folder $context.Request.Url.AbsolutePath.TrimStart('/')
        if (Test-Path $file -PathType Leaf) {
            $context.Response.ContentLength64 = (Get-Item $file).Length
            $stream = [System.IO.File]::OpenRead($file)
            $stream.CopyTo($context.Response.OutputStream)
            $stream.Close()
        } else {
            $context.Response.StatusCode = 404
        }
        $context.Response.Close()
        "$($context.Request.HttpMethod) $($context.Request.Url.AbsolutePath) -> $($context.Response.StatusCode)"
    }
}

$passed = $false
try {
    $env:BATTERY_METER_RELEASES_URL = "http://localhost:$port/latest.json"
    $env:BATTERY_METER_UPDATE_NOW = '1'
    $old = Start-Process $exe -PassThru
    Remove-Item Env:\BATTERY_METER_RELEASES_URL, Env:\BATTERY_METER_UPDATE_NOW
    Write-Host "Started $version (pid $($old.Id)); it updates right away..."

    $updated = WaitUntil { (Get-Item $exe).VersionInfo.FileVersion -like "$newVersion*" } 180
    $restarted = $updated -and (WaitUntil { @(TestProcesses | Where-Object { $_.CommandLine -like "*--updated-from $($old.Id)*" }).Count -eq 1 } 30)
    $oldExited = WaitUntil { $old.HasExited } 30
    $cleanedUp = WaitUntil { -not (Test-Path "$exe.old") } 30

    Write-Host ''
    Write-Host "Server log:"
    Receive-Job $serverJob | ForEach-Object { Write-Host "  $_" }
    Write-Host "Exe is ${newVersion}:            $updated"
    Write-Host "New copy runs --updated-from: $restarted"
    Write-Host "Old copy exited:              $oldExited"
    Write-Host "BatteryMeter.exe.old removed: $cleanedUp"
    Write-Host "Test processes now:"
    TestProcesses | ForEach-Object { Write-Host "  $($_.ProcessId) $($_.CommandLine)" }
    $passed = $updated -and $restarted -and $oldExited -and $cleanedUp
}
finally {
    TestProcesses | ForEach-Object { Stop-Process -Id $_.ProcessId -Force -ErrorAction SilentlyContinue }
    Stop-Job $serverJob; Remove-Job $serverJob -Force
    if ($null -ne $savedRun) { Set-ItemProperty $runKey -Name $runValue -Value $savedRun }
    else { Remove-ItemProperty $runKey -Name $runValue -ErrorAction SilentlyContinue }
    foreach ($path in $wasRunning) {
        if ($path -and (Test-Path $path) -and ($path -notlike "$work\*")) { Start-Process $path }
    }
}

if ($passed) { Write-Host "`nPASS: the update installed and restarted." -ForegroundColor Green; exit 0 }
Write-Host "`nFAIL: see above. The app logs nothing; check %TEMP%\BatteryMeter-update-test." -ForegroundColor Red
exit 1
