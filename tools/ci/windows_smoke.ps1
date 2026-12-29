# Runs the shipped build on a clean Windows machine. No SDK, no engine, only the unzipped download.
param([string]$Zip, [string]$Out = "smoke")
$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force $Out | Out-Null
$dir = Join-Path $env:RUNNER_TEMP "clean install"   # A space in the path is deliberate.
Remove-Item -Recurse -Force $dir -ErrorAction SilentlyContinue
Expand-Archive $Zip $dir
$exe = Join-Path $dir "Sootline\Sootline.exe"
$env:DOTNET_ROOT = ""; $env:PATH = ($env:PATH -split ';' | Where-Object { $_ -notmatch 'dotnet' }) -join ';'
$bad = 0
function Run([string]$name, [int]$limit, [string[]]$a) {
  $log = Join-Path (Resolve-Path $Out) "$name.log"
  $line = "--audio-driver Dummy --resolution 1280x720 --log-file `"$log`" -- " + ($a -join ' ')
  $t = Get-Date
  $p = Start-Process -FilePath $exe -ArgumentList $line -PassThru
  if (-not $p.WaitForExit($limit * 1000)) { Stop-Process -Id $p.Id -Force; Write-Host "FAIL $name did not finish in $limit s"; $script:bad++ }
  elseif ($p.ExitCode -ne 0) { Write-Host "FAIL $name exit code $($p.ExitCode)"; $script:bad++ }
  Write-Host "$name took $([int]((Get-Date) - $t).TotalSeconds) s"
  if (Test-Path $log) {
    Get-Content $log | Select-String "STATS|ERROR|Exception|Using Device" | Select-Object -First 40 | ForEach-Object { Write-Host "  $_" }
    if (Select-String -Path $log -Pattern "Exception|SCRIPT ERROR" -Quiet) { Write-Host "FAIL $name logged an exception"; $script:bad++ }
  } else { Write-Host "FAIL $name wrote no log"; $script:bad++ }
}
$o = (Resolve-Path $Out).Path -replace '\\','/'
Run "stacks" 240 @("--race","stacks1","--at","14","--shot","`"$o/stacks.png`"")
Run "sump4" 300 @("--race","sump1","--players","4","--at","20","--quality","0","--shot","`"$o/sump4.png`"")
Run "yard" 240 @("--screen","hub","--shot","`"$o/yard.png`"")
Run "walk" 900 @("--walk","--quality","0","--events","1")
foreach ($f in "stacks","sump4","yard") { if (-not (Test-Path "$Out/$f.png")) { Write-Host "FAIL no picture $f"; $bad++ } }
if ($bad) { exit 1 }
Write-Host "All good"
