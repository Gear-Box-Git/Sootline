# Runs the shipped build on a clean Windows machine. No SDK, no engine, only the unzipped download.
# Fails on a missing file, a crash, any line with ERROR or an exception, a missing picture, or a walk that does not pass.
param([string]$Zip, [string]$Out = "smoke")
$ErrorActionPreference = "Stop"
New-Item -ItemType Directory -Force $Out | Out-Null
$Out = (Resolve-Path $Out).Path
$dir = Join-Path $env:RUNNER_TEMP "clean install"   # A space in the path is deliberate.
Remove-Item -Recurse -Force $dir -ErrorAction SilentlyContinue
Expand-Archive $Zip $dir
$game = Join-Path $dir "Sootline Test"; $exe = Join-Path $game "Sootline.exe"
$env:DOTNET_ROOT = ""; $env:PATH = ($env:PATH -split ';' | Where-Object { $_ -notmatch 'dotnet' }) -join ';'
$script:bad = 0
function Fail([string]$why) { Write-Host "FAIL $why"; $script:bad++ }

# ---- what is in the box
foreach ($f in "README.txt", "CHANGELOG.txt", "CREDITS.txt", "licences\godot-LICENSE.txt", "licences\godot-THIRD-PARTY.txt", "licences\dotnet-LICENSE.txt", "licences\dotnet-THIRD-PARTY-NOTICES.txt", "licences\OFL-BigShouldersStencil.txt", "licences\OFL-BarlowCondensed.txt") {
  if (-not (Test-Path (Join-Path $game $f))) { Fail "$f is not in the zip" }
}
$info = (Get-Item $exe).VersionInfo
Write-Host "exe: $($info.ProductName), $($info.FileDescription), $($info.FileVersion), $($info.CompanyName)"
if ($info.ProductName -ne "Sootline" -or $info.FileDescription -match "Godot") { Fail "the exe does not say it is Sootline" }
try { Add-Type -AssemblyName System.Drawing; [System.Drawing.Icon]::ExtractAssociatedIcon($exe).ToBitmap().Save((Join-Path $Out "exe-icon.png")) } catch { Write-Host "the icon could not be read back: $_" }

# ---- runs
# Godot counts what is still loaded when it closes. That is noise about leaving, not about playing. Nothing else may say ERROR.
$allowed = "still in use at exit|leaked at exit|were leaked"
function Judge([string]$name, [string]$log) {
  if (-not (Test-Path $log)) { Fail "$name wrote no log"; return }
  Get-Content $log | Select-String -CaseSensitive "STATS|ERROR|WARNING|Exception|Using Device" | Select-Object -First 40 | ForEach-Object { Write-Host "  $_" }
  $wrong = @(Get-Content $log | Select-String -CaseSensitive "ERROR|[Ee]xception|Unhandled|Failed to load" | Where-Object { $_.Line -notmatch $allowed })
  if ($wrong.Count) { Fail "$name logged $($wrong.Count) error lines. First: $($wrong[0].Line)" }
}
function Start-Game([string]$name, [string]$program, [int]$limit, [string]$line) {
  $t = Get-Date
  $p = Start-Process -FilePath $program -ArgumentList $line -PassThru
  if (-not $p.WaitForExit($limit * 1000)) { Stop-Process -Id $p.Id -Force; Fail "$name did not finish in $limit s" }
  elseif ($p.ExitCode -ne 0) { Fail "$name exit code $($p.ExitCode)" }
  Write-Host "$name took $([int]((Get-Date) - $t).TotalSeconds) s"
}
function Run([string]$name, [int]$limit, [string[]]$a, [string]$engine = "--resolution 1280x720") {
  $log = Join-Path $Out "$name.log"
  Start-Game $name $exe $limit ("--audio-driver Dummy $engine --log-file `"$log`" -- " + ($a -join ' '))
  Judge $name $log
}
$env:SOOTLINE_DEV = "1"   # The shipped game ignores our switches without it.
$o = $Out -replace '\\','/'
Run "stacks" 240 @("--race","stacks1","--at","14","--shot","`"$o/stacks.png`"")
Run "sump4" 300 @("--race","sump1","--players","4","--at","20","--quality","0","--shot","`"$o/sump4.png`"")
Run "yard" 240 @("--screen","hub","--shot","`"$o/yard.png`"")
# Playthroughs do not need pictures: headless they run many times faster than real time.
foreach ($w in "tour", "duels", "retry", "files", "trial") {
  $a = if ($w -eq "tour") { @("--walk","1","--events","2","--quality","0") } else { @("--walk",$w,"--quality","0") }
  Run "walk-$w" 420 $a "--headless --fixed-fps 60"
  $log = Join-Path $Out "walk-$w.log"
  if (-not (Test-Path $log) -or -not (Select-String -Path $log -Pattern "walk passed" -Quiet)) { Fail "walk $w did not pass" }
}
foreach ($f in "stacks","sump4","yard") { if (-not (Test-Path "$Out/$f.png") -or (Get-Item "$Out/$f.png").Length -lt 100KB) { Fail "no picture $f, or an empty one" } }

# ---- as a player starts it: no switches allowed, first launch, letters beyond ASCII in the folder and in the user's name
$env:SOOTLINE_DEV = ""
$odd = "J" + [char]0xF6 + "rg " + [char]0x0141 + [char]0x8ECA
$there = Join-Path $env:RUNNER_TEMP $odd; Remove-Item -Recurse -Force $there -ErrorAction SilentlyContinue
Copy-Item -Recurse $game (Join-Path $there "Sootline"); $before = $env:APPDATA; $env:APPDATA = Join-Path $there "AppData"; New-Item -ItemType Directory -Force $env:APPDATA | Out-Null
Start-Game "player" (Join-Path $there "Sootline\Sootline.exe") 300 "--audio-driver Dummy --quit-after 60 -- --walk files --slot x/../saves"
$log = Join-Path $env:APPDATA "Sootline Test\logs\sootline.log"   # The place the README names.
Judge "player" $log
if (Test-Path $log) {
  Copy-Item $log (Join-Path $Out "player.log")
  if (Select-String -Path $log -Pattern "STATS walk" -Quiet) { Fail "a developer switch worked in the shipped game" }
  if (-not (Select-String -Path $log -Pattern "switches are ignored" -Quiet)) { Fail "the shipped game did not say that it ignores switches" }
}
$env:APPDATA = $before
if ($script:bad) { Write-Host "$($script:bad) faults"; exit 1 }
Write-Host "All good"
