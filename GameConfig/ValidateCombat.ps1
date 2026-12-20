# Validate combat references before publishing any generated data.
param([string]$Stage)
function Read-Rows($name) {
    $result = Get-Content -LiteralPath (Join-Path $Stage "Json/$name.json") -Encoding UTF8 -Raw | ConvertFrom-Json
    foreach ($entry in $result) { $entry }
}
$skills = @{}
foreach ($row in (Read-Rows 'combatconfig_tbskill')) {
    $skills[[int]$row.Id] = $row
    if ($row.Kind -notin 'None','Basic','Active','Slam','Dodge','Enemy') { throw "Unknown skill kind: $($row.Id)" }
    if ($row.Kind -in 'Basic','Active','Slam','Enemy' -and ($row.DamageType -cnotin 'Physical','Magic' -or $row.MultiplierPercent -lt 1 -or $row.Radius -le 0 -or $row.WindupTicks -lt 1)) { throw "Invalid hit: $($row.Id)" }
    if ($row.Kind -in 'Active','Slam','Enemy' -and ($row.CooldownTicks -lt 1 -or $row.ActiveTicks -ne 1)) { throw "Invalid skill timing: $($row.Id)" }
    if ($row.Kind -eq 'Slam' -and ($row.LeapSpeed -le 0 -or $row.FallSpeed -le 0)) { throw 'Invalid slam movement.' }
    if ($row.Kind -eq 'Basic' -and ($row.ActiveTicks -lt 1 -or $row.ForwardStepTicks -gt $row.WindupTicks)) { throw 'Invalid basic attack timing.' }
    if ($row.Kind -eq 'Dodge' -and ($row.TravelTicks -lt 1 -or $row.Speed -le 0)) { throw 'Invalid dodge.' }
}
$enemies = @(Read-Rows 'combatconfig_tbenemy')
if (!($enemies | Where-Object Id -eq 1)) { throw 'Missing enemy 1.' }
foreach ($enemy in $enemies) {
    if ($skills[[int]$enemy.SkillId].Kind -cne 'Enemy') { throw "Expected enemy skill for enemy $($enemy.Id)." }
    if ($enemy.Rank -cnotin '训练','普通','精英','首领') { throw "Invalid rank on enemy $($enemy.Id)." }
    if ($enemy.PatrolRadius -gt $enemy.LeashRadius) { throw "Patrol radius exceeds leash on enemy $($enemy.Id)." }
    if ($enemy.LeashRadius -lt $enemy.AggroRadius) { throw "LeashRadius below AggroRadius on enemy $($enemy.Id)." }
}
$profiles = @{}
foreach ($profile in (Read-Rows 'characterconfig_tbcharacter')) {
    if ($profile.WalkSpeed -le 0 -or $profile.SprintSpeed -lt $profile.WalkSpeed) { throw 'Invalid movement speeds.' }
    $slamKind = if ($profile.SlamId -eq 0) { 'None' } else { 'Slam' }
    if ($skills[[int]$profile.BasicId].Kind -cne 'Basic' -or
        $skills[[int]$profile.SkillId].Kind -cne 'Active' -or
        $skills[[int]$profile.DodgeId].Kind -cne 'Dodge' -or
        $skills[[int]$profile.SlamId].Kind -cne $slamKind) { throw "Invalid skills for character $($profile.Id)" }
    $profiles[[int]$profile.Id] = $profile
}
if (!$profiles[1] -or !$profiles[2]) { throw 'Missing player profile 1 or 2.' }

$bag = Read-Rows 'inventoryconfig_tbinventory' | Where-Object Id -eq 1
if (!$bag -or $bag.InitialCapacity -gt 210) { throw 'Invalid network inventory capacity.' }
$used = 0
$stats = 'BaseAttack','MaxHp','MaxMp','Strength','Agility','Intelligence','Defense','CritPercent','CritDamagePercent','Attack','SkillDamage','SlamDamage','WalkSpeed','SprintSpeed','DodgeSpeed'
$jobs = @($profiles.Values | ForEach-Object { $_.Job })
foreach ($job in $jobs) { if ([string]::IsNullOrWhiteSpace($job) -or $job -eq '不限') { throw 'Invalid job.' } }
$gear = @{}
foreach ($row in (Read-Rows 'inventoryconfig_tbequipment')) {
    if ($row.RequiredJob -cne '不限' -and $row.RequiredJob -cnotin $jobs) { throw "Unknown job on equipment $($row.ItemId)" }
    $gear[[int]$row.ItemId] = 0
}
foreach ($bonus in (Read-Rows 'inventoryconfig_tbequipmentbonus')) {
    if ($bonus.Stat -cnotin $stats -or ($bonus.Flat -eq 0 -and $bonus.BasisPoints -eq 0)) { throw "Invalid equipment bonus $($bonus.Id)" }
    $gear[[int]$bonus.ItemId]++
}
foreach ($item in (Read-Rows 'inventoryconfig_tbitem')) {
    if ($item.Id -le 0) { throw 'Item IDs must be positive.' }
    if ($item.TypeId -eq 1 -and ($item.MaxStack -ne 1 -or !$gear[[int]$item.Id])) { throw "Missing equipment or bonuses: $($item.Id)" }
    if ($item.TypeId -ne 1 -and $gear.ContainsKey([int]$item.Id)) { throw "Unexpected equipment: $($item.Id)" }
    $used += [Math]::Ceiling($item.StarterCount / $item.MaxStack)
}
if ($used -gt $bag.InitialCapacity) { throw 'Starter inventory exceeds capacity.' }

$dropSlots = @{}
foreach ($enemy in $enemies) {
    if ($enemy.GoldReward -le 0) { continue }
    $slots = 1
    if ($enemy.RespawnSeconds -gt 0) { $slots = [Math]::Ceiling(60 / $enemy.RespawnSeconds) }
    if ($slots -gt 24) { throw "Gold drop capacity exceeded on enemy $($enemy.Id)" }
    $dropSlots[[int]$enemy.Id] = $slots
}
foreach ($row in (Read-Rows 'combatconfig_tbdrop')) {
    if ($row.MinCount -gt $row.MaxCount) { throw "Inverted drop range: $($row.Id)" }
    $id = [int]$row.EnemyId
    $enemy = $enemies | Where-Object Id -eq $id
    if (!$enemy) { throw "Unknown enemy on drop $($row.Id)" }
    $slots = 1
    if ($enemy.RespawnSeconds -gt 0) {
        $slots = [Math]::Ceiling($row.Lifetime / $enemy.RespawnSeconds)
    }
    $dropSlots[$id] += $slots
    if ($dropSlots[$id] -gt 24) { throw "Drop capacity exceeded on enemy $id" }
}

$buffKeys = @{}
foreach ($row in (Read-Rows 'combatconfig_tbbuff')) {
    $key = "$($row.SkillId)/$($row.Kind)"
    $kind = $skills[[int]$row.SkillId].Kind
    $valid = ($kind -cin 'Active','Slam' -and $row.Kind -cin 'AttackUp','Regen') -or
             ($kind -ceq 'Enemy' -and $row.Kind -cin 'Slow','Poison')
    if (!$valid -or $buffKeys.ContainsKey($key)) { throw "Invalid or duplicate buff: $key" }
    $buffKeys[$key] = $true
    if ($row.Kind -cin 'Regen','Poison') {
        if ($row.IntervalTicks -lt 1 -or $row.IntervalTicks -gt $row.DurationTicks) { throw "Invalid buff interval: $key" }
    } elseif ($row.IntervalTicks -ne 0) { throw "Unexpected interval: $key" }
}

$levels = @(Read-Rows 'combatconfig_tbskilllevel')
foreach ($row in $levels) {
    $skill = $skills[[int]$row.SkillId]
    if ($skill.Kind -cnotin 'Active','Slam' -or $row.ReductionTicks -ge $skill.CooldownTicks) {
        throw "Invalid skill level: $($row.Id)"
    }
}
foreach ($skill in $skills.Values) {
    if ($skill.Kind -cnotin 'Active','Slam') { continue }
    $rank = 0
    $level = 0
    foreach ($row in ($levels | Where-Object SkillId -eq $skill.Id | Sort-Object Rank)) {
        $rank++
        if ($row.Rank -ne $rank -or $row.RequiredLevel -le $level -or
            ($rank -eq 1 -and ($row.RequiredLevel -ne 1 -or $row.BonusPercent -ne 0 -or $row.ReductionTicks -ne 0))) {
            throw "Invalid rank sequence: $($skill.Id)"
        }
        $level = $row.RequiredLevel
    }
    if (!$rank) { throw "Missing ranks: $($skill.Id)" }
}

$zoneCounts = @{}
foreach ($row in (Read-Rows 'combatconfig_tbspawn')) {
    $enemy = $enemies | Where-Object Id -eq $row.EnemyId
    if (!$enemy -or $enemy.Rank -eq '训练') { throw "Invalid spawn enemy: $($row.Id)" }
    $zoneCounts[[int]$row.ZoneId] += $row.Count
    if ($zoneCounts[[int]$row.ZoneId] -gt 32) { throw "Spawn zone exceeds 32 monsters: $($row.ZoneId)" }
}
