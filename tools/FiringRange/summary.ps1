# Calculates the tables of specs\02-weapon-tests.md from the result files of measure.ps1.
param(
    [string]$Results = "$PSScriptRoot\results",
    [ValidateSet('effect', 'penetration', 'sead')][string[]]$Part = @('effect', 'penetration', 'sead'),
    [ValidateSet('original', 'mod')][string[]]$Game = @('original', 'mod')
)

$noTrial = '-'
[Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]::InvariantCulture # Decimal points on all computers

function Get-Sum($rows, $column) { ($rows | Measure-Object $column -Sum).Sum }

function Format-Percent($part, $all) { if ($all -gt 0) { '{0:0}%' -f (100 * $part / $all) } else { $noTrial } }

# A weapon that arrives after the target is gone did not fail, so it does not count.
function Get-HitRate($rows) { Format-Percent (Get-Sum $rows arrived) ((Get-Sum $rows launched) - (Get-Sum $rows target_gone)) }

function Get-KillRate($rows) { Format-Percent (Get-Sum $rows target_destroyed) @($rows).Count }

function Write-Table($title, $rows, $column, $value) {
    if (-not $rows) { return }
    $columns = $rows.$column | Select-Object -Unique
    ''; "### $title"; ''
    '| Munition | ' + ($columns -join ' | ') + ' |'
    '|---' * ($columns.Count + 1) + '|'
    foreach ($weapon in $rows.weapon | Select-Object -Unique) {
        $cells = foreach ($name in $columns) {
            $group = @($rows | Where-Object { $_.weapon -eq $weapon -and $_.$column -eq $name })
            if ($group.Count) { & $value $group } else { $noTrial }
        }
        "| $weapon | " + ($cells -join ' | ') + ' |'
    }
}

foreach ($g in $Game) {
    foreach ($p in $Part) {
        $file = "$Results\$g-$p.csv"
        if (-not (Test-Path $file)) { continue }
        $rows = @(Import-Csv $file)
        ''; "## $g, $p ($($rows.Count) trials)"
        switch ($p) {
            'effect' {
                Write-Table 'Units destroyed by one weapon' $rows target { param($r) '{0:0.0}' -f ((Get-Sum $r target_units_destroyed) / $r.Count) }
                Write-Table 'Weapons that arrive' $rows target { param($r) Get-HitRate $r }
            }
            'penetration' {
                foreach ($n in $rows.weapons | Select-Object -Unique) {
                    $some = @($rows | Where-Object weapons -eq $n)
                    Write-Table "Weapons that arrive, $n in one attack" $some defense { param($r) Get-HitRate $r }
                    Write-Table "Tank destroyed, $n in one attack" $some defense { param($r) Get-KillRate $r }
                }
            }
            'sead' {
                Write-Table 'Target destroyed' $rows target { param($r) Get-KillRate $r }
                Write-Table 'Weapons that arrive' $rows target { param($r) Get-HitRate $r }
                Write-Table 'Aircraft lost' $rows target { param($r) Format-Percent (Get-Sum $r aircraft_lost) $r.Count }
            }
        }
    }
}
