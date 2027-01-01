# Measures the munitions in a hidden game without sound. See specs\02-weapon-tests.md.
# A run continues the result file, so you can stop and start again. It does not change the game folder.
param(
    [ValidateSet('original', 'mod')][string]$Game = 'original',
    [ValidateSet('effect', 'penetration', 'sead', 'air-reach', 'air-defense', 'air-types', 'air-close', 'air-matrix', 'ships', 'structures', 'area', 'bombs')][string]$Part = 'effect',
    [string[]]$Weapons = @(),    # Names from the game. Empty = all munitions.
    [string[]]$Targets = @(),    # Names from the result files, such as 'carrier'. Empty = all targets.
    [string[]]$Defenses = @(),   # Names from the result files, such as 'CRAM'. Empty = all defenses.
    [int]$Sites = 12,            # Each site gives one trial for each case.
    [double]$Minutes = 1,
    [string]$Results = "$PSScriptRoot\tools\FiringRange\results",
    [int]$Pictures = 50,         # Pictures for each second of the game. The physics of the game use 50.
    [switch]$Straight,           # The aircraft does not turn away after the launch.
    [string[]]$Settings = @(),   # Changes of the mod, such as 'nosim.air/Flares/Heat of a flare=3'.
    [switch]$Trace,              # Writes the flight of each weapon to trace.csv.
    [switch]$Together            # Also lets the other units of the map shoot.
)

$gameFolder = 'J:\Steam\steamapps\common\Nuclear Option'
$startSeconds = 60               # The longest time that the game needs to start and to stop

if (-not (Get-Process steam -ErrorAction SilentlyContinue)) { Write-Host 'Steam is not running. Start it first.'; exit 1 }

# Each run has its own BepInEx folder, so that two runs can operate at the same time.
$runFolder = "$PSScriptRoot\build\range\$Game-$Part-$PID"
$bepInEx = "$runFolder\BepInEx"
New-Item -ItemType Directory -Force "$bepInEx\core", "$bepInEx\plugins\NOSim", $Results | Out-Null
Copy-Item "$gameFolder\BepInEx\core\*" "$bepInEx\core" -Recurse -Force
Copy-Item "$PSScriptRoot\build\FiringRange\*.dll" "$bepInEx\plugins" -Force
if ($Game -eq 'mod') { Copy-Item "$PSScriptRoot\build\NOSim\*.dll" "$bepInEx\plugins\NOSim" -Force }

foreach ($group in $Settings | Group-Object { ($_ -split '/')[0] }) {
    New-Item -ItemType Directory -Force "$bepInEx\config" | Out-Null
    $lines = foreach ($setting in $group.Group) { $file, $section, $value = $setting -split '/', 3; "[$section]"; $value -replace '=', ' = ' }
    Set-Content "$bepInEx\config\$($group.Name).cfg" $lines -Encoding ascii
}
$env:NOSIM_RANGE_TRACE = if ($Trace) { '1' } else { '' }
$env:NOSIM_RANGE_PART = $Part
$env:NOSIM_RANGE_FOLDER = $Results
$env:NOSIM_RANGE_SITES = $Sites
$env:NOSIM_RANGE_WEAPONS = $Weapons -join ','
$env:NOSIM_RANGE_TARGETS = $Targets -join ','
$env:NOSIM_RANGE_DEFENSES = $Defenses -join ','
$env:NOSIM_RANGE_MINUTES = $Minutes.ToString([Globalization.CultureInfo]::InvariantCulture)
$env:NOSIM_RANGE_PICTURES = $Pictures
$env:NOSIM_RANGE_STRAIGHT = if ($Straight) { '1' } else { '' }
$env:NOSIM_RANGE_TOGETHER = if ($Together) { '1' } else { '' }

$arguments = '-batchmode', '-nographics', '-logFile', "`"$runFolder\player.log`"",
    '--doorstop-enabled', 'true', '--doorstop-target-assembly', "`"$bepInEx\core\BepInEx.Preloader.dll`"",
    '-socket', 'Offline', '-state', 'SinglePlayer', '-mission', '"Free Flight"', '-autoHost'
$process = Start-Process "$gameFolder\NuclearOption.exe" -WorkingDirectory $gameFolder -ArgumentList $arguments -PassThru
if (-not $process.WaitForExit([int](($Minutes * 60 + $startSeconds) * 1000))) { Stop-Process -Id $process.Id; Write-Host 'The game did not stop in time. The script stopped it.' }

$log = Get-Content "$bepInEx\LogOutput.log" -ErrorAction SilentlyContinue
$log | Select-String 'NOSim FiringRange\]' | ForEach-Object { $_.Line -replace '^\[.*?\] ', '' } | Select-Object -Last 4
$errors = @($log | Select-String '^\[(Error|Fatal)')
if ($errors.Count) { "$($errors.Count) errors in the log. The most frequent:"; $errors.Line | ForEach-Object { $_.Substring(0, [Math]::Min(220, $_.Length)) } | Group-Object | Sort-Object Count -Descending | Select-Object -First 4 | ForEach-Object { "  $($_.Count) x $($_.Name)" } }
