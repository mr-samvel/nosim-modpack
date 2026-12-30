# Calculates the tables of specs\02-weapon-tests.md from the result files of measure.ps1.
param(
    [string]$Results = "$PSScriptRoot\results",
    [ValidateSet('effect', 'penetration', 'sead', 'air-reach', 'air-defense', 'air-types', 'ships', 'structures', 'area')][string[]]$Part = @('effect', 'penetration', 'sead', 'air-reach', 'air-defense', 'air-types', 'ships', 'structures', 'area'),
    [ValidateSet('original', 'mod')][string[]]$Game = @('original', 'mod')
)

$noTrial = '-'
[Threading.Thread]::CurrentThread.CurrentCulture = [Globalization.CultureInfo]::InvariantCulture # Decimal points on all computers

function Get-Sum($rows, $column) { ($rows | Measure-Object $column -Sum).Sum }

function Format-Percent($part, $all) { if ($all -gt 0) { '{0:0}%' -f (100 * $part / $all) } else { $noTrial } }

# A weapon that arrives after the target is gone did not fail, so it does not count.
function Get-HitRate($rows) { Format-Percent (Get-Sum $rows arrived) ((Get-Sum $rows launched) - (Get-Sum $rows target_gone)) }

function Get-Damage($rows) { '{0:0}%' -f ($rows | Measure-Object damage_percent -Average).Average }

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

$aspects = @{ HeadOn = 'head-on'; FromBehind = 'from behind' }
$defenses = @{ None = 'none'; Countermeasures = 'countermeasures'; Turn = 'turn'; AiPilot = 'AI pilot' }

# Adds a column with the text of the condition, for the head of the table.
function Add-Condition($rows, $text) { foreach ($row in $rows) { $row | Add-Member condition (& $text $row) -Force }; $rows }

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
            'air-reach' {
                Write-Table 'Target destroyed, by range' (Add-Condition $rows { param($r) "$($aspects[$r.aspect]) $($r.range_percent)%" }) condition { param($r) Get-KillRate $r }
            }
            'air-defense' {
                foreach ($n in $rows.weapons | Select-Object -Unique) {
                    $some = Add-Condition @($rows | Where-Object weapons -eq $n) { param($r) "$($aspects[$r.aspect]), $($defenses[$r.defense])" }
                    Write-Table "Target destroyed, $n in one attack" $some condition { param($r) Get-KillRate $r }
                }
            }
            'air-types' {
                Write-Table 'Target destroyed, AI pilot' $rows target { param($r) Get-KillRate $r }
            }
            'ships' {
                foreach ($ship in $rows.target | Select-Object -Unique) {
                    $some = Add-Condition @($rows | Where-Object target -eq $ship) { param($r) "$($r.weapons)" }
                    Write-Table "Destroyed / damage, $ship, by number of missiles" $some condition { param($r) "$(Get-KillRate $r) / $(Get-Damage $r)" }
                }
                Write-Table 'Missiles that arrive, all ships, by number of missiles' (Add-Condition $rows { param($r) "$($r.weapons)" }) condition { param($r) Get-HitRate $r }
            }
            'structures' {
                foreach ($n in $rows.weapons | Select-Object -Unique) {
                    $some = Add-Condition @($rows | Where-Object weapons -eq $n) { param($r) if ($r.defense -eq 'none') { $r.target } else { "building, $($r.defense)" } }
                    Write-Table "Target destroyed, $n in one attack" $some condition { param($r) Get-KillRate $r }
                }
            }
            'area' {
                Write-Table 'Units destroyed in one attack, no defense' (Add-Condition @($rows | Where-Object { $_.defense -eq 'none' -and $_.target -like 'nine*' }) { param($r) "$($r.target), $($r.weapons)" }) condition { param($r) '{0:0.0}' -f ((Get-Sum $r target_units_destroyed) / $r.Count) }
                Write-Table 'Trucks destroyed behind a defense' @($rows | Where-Object defense -ne 'none') defense { param($r) '{0:0.0}' -f ((Get-Sum $r target_units_destroyed) / $r.Count) }
                Write-Table 'Defense destroyed' @($rows | Where-Object { $_.defense -eq 'none' -and $_.target -notlike 'nine*' }) target { param($r) Get-KillRate $r }
                Write-Table 'Aircraft lost, near a defense' (Add-Condition @($rows | Where-Object { $_.defense -ne 'none' -or $_.target -notlike 'nine*' }) { param($r) if ($r.defense -ne 'none') { $r.defense } else { $r.target } }) condition { param($r) Format-Percent (Get-Sum $r aircraft_lost) $r.Count }
                Write-Table 'Rockets shot down, near a defense' (Add-Condition @($rows | Where-Object { $_.defense -ne 'none' -or $_.target -notlike 'nine*' }) { param($r) if ($r.defense -ne 'none') { $r.defense } else { $r.target } }) condition { param($r) Format-Percent (Get-Sum $r shot_down) (Get-Sum $r launched) }
            }
            'sead' {
                Write-Table 'Target destroyed' $rows target { param($r) Get-KillRate $r }
                Write-Table 'Weapons that arrive' $rows target { param($r) Get-HitRate $r }
                Write-Table 'Aircraft lost' $rows target { param($r) Format-Percent (Get-Sum $r aircraft_lost) $r.Count }
            }
        }
    }
}
