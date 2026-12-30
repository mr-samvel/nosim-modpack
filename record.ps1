# Records a clip in two hidden games without sound: the base game and the mod. Then it puts them side by side.
# See specs\03-clips.md. It does not change the game folder.
param(
    [Parameter(Mandatory)][string[]]$Clip,
    [string]$Python = 'python',       # It needs the package Pillow.
    [string]$Output = "$PSScriptRoot\clips",
    [int]$LongestSeconds = 150
)

$gameFolder = 'J:\Steam\steamapps\common\Nuclear Option'
$versions = 'base', 'mod'

if (-not (Get-Process steam -ErrorAction SilentlyContinue)) { Write-Host 'Steam is not running. Start it first.'; exit 1 }

$env:NOSIM_SCENARIO = '1' # The clip replaces the battle.
$runs = foreach ($name in $Clip) {
    foreach ($version in $versions) {
        $run = "$PSScriptRoot\build\record\$name\$version-$PID"
        $bepInEx = "$run\BepInEx"
        New-Item -ItemType Directory -Force "$bepInEx\core", "$bepInEx\plugins\NOSim", "$run\pictures" | Out-Null
        Copy-Item "$gameFolder\BepInEx\core\*" "$bepInEx\core" -Recurse -Force
        Copy-Item "$PSScriptRoot\build\Playground\*.dll", "$PSScriptRoot\build\Clips\*.dll" "$bepInEx\plugins" -Force
        if ($version -eq 'mod') { Copy-Item "$PSScriptRoot\build\NOSim\*.dll" "$bepInEx\plugins\NOSim" -Force }

        $env:NOSIM_CLIP = $name
        $env:NOSIM_CLIP_FOLDER = "$run\pictures"
        $arguments = '-batchmode', '-logFile', "`"$run\player.log`"",
            '--doorstop-enabled', 'true', '--doorstop-target-assembly', "`"$bepInEx\core\BepInEx.Preloader.dll`"",
            '-socket', 'Offline', '-state', 'SinglePlayer', '-mission', '"Free Flight"', '-autoHost'
        [pscustomobject]@{ Clip = $name; Version = $version; Folder = $run
            Process = Start-Process "$gameFolder\NuclearOption.exe" -WorkingDirectory $gameFolder -ArgumentList $arguments -PassThru }
    }
}

$end = (Get-Date).AddSeconds($LongestSeconds)
foreach ($run in $runs) {
    $left = [Math]::Max(0, [int]($end - (Get-Date)).TotalMilliseconds)
    if (-not $run.Process.WaitForExit($left)) {
        Stop-Process -Id $run.Process.Id
        Write-Host "$($run.Clip), $($run.Version): stopped at the time limit."
    }
    Get-Content "$($run.Folder)\BepInEx\LogOutput.log" | Select-String 'NOSim Clips\]|Exception' | Select-Object -First 5 | ForEach-Object Line
}

New-Item -ItemType Directory -Force $Output | Out-Null
$joins = foreach ($name in $Clip) {
    $folders = $runs | Where-Object Clip -eq $name | ForEach-Object { "`"$($_.Folder)\pictures`"" }
    Start-Process $Python -ArgumentList (@('-I', "`"$PSScriptRoot\tools\Clips\join.py`"", $name) + $folders + "`"$Output`"") -NoNewWindow -PassThru
}
$joins | Wait-Process
