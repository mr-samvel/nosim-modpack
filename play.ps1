# Starts the game in a test battle with the mods from build\NOSim.
# It uses its own BepInEx folder (build\play), so it does not change the mods or the settings in the game folder.
param([int]$Scenario = 0)

$game = 'J:\Steam\steamapps\common\Nuclear Option'
$play = "$PSScriptRoot\build\play\BepInEx"
$titles = 'Symbols and sensors', 'AGM-68: launch and leave', 'AGM-48: lase, then leave', 'Helicopter: ATP-1 and AGM-48', 'Targets with a CRAM', 'Teammates', 'Small battle', 'Rockets: AGR-18', 'Rockets: AGR-24', 'Rockets: helicopter', 'Bombs: PAB-250 and PAB-125', 'Bombs: glide bombs', 'Bombs: GPO-500 and GPO-2P', 'Bombs: bomber', 'Bombs: nuclear', 'Rockets: AI runs', 'Air: radar missiles', 'Air: infrared missiles'

if (Get-Process NuclearOption -ErrorAction SilentlyContinue) { Write-Host 'The game is already running. Close it first.'; exit 1 }
if (-not (Get-Process steam -ErrorAction SilentlyContinue)) { Write-Host 'Steam is not running. Start it first.'; exit 1 }

if ($Scenario -lt 1 -or $Scenario -gt $titles.Count) {
    Write-Host 'Select a scenario:'
    for ($i = 0; $i -lt $titles.Count; $i++) { Write-Host "  $($i + 1)  $($titles[$i])" }
    if (-not [int]::TryParse((Read-Host 'Number (Enter = 1)'), [ref]$Scenario) -or $Scenario -lt 1 -or $Scenario -gt $titles.Count) { $Scenario = 1 }
}

New-Item -ItemType Directory -Force "$play\core", "$play\plugins\NOSim" | Out-Null
Copy-Item "$game\BepInEx\core\*" "$play\core" -Recurse -Force
Copy-Item "$PSScriptRoot\build\NOSim\*.dll", "$PSScriptRoot\build\Playground\*.dll" "$play\plugins\NOSim" -Force
# The settings window (F1), if you have it.
$settings = Get-ChildItem "$game\BepInEx\plugins" -Recurse -Filter ConfigurationManager.dll -ErrorAction SilentlyContinue | Select-Object -First 1
if ($settings) { Copy-Item $settings.FullName "$play\plugins" -Force }

$env:NOSIM_SCENARIO = "$Scenario"
$arguments = '--doorstop-enabled', 'true', '--doorstop-target-assembly', "`"$play\core\BepInEx.Preloader.dll`"",
    '-socket', 'Offline', '-state', 'SinglePlayer', '-mission', '"Free Flight"', '-autoHost'
Start-Process "$game\NuclearOption.exe" -WorkingDirectory $game -ArgumentList $arguments
Write-Host "Scenario ${Scenario}: $($titles[$Scenario - 1]). The game starts now."
