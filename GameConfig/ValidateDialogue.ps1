param([Parameter(Mandatory)][string]$Stage)
$ErrorActionPreference = 'Stop'

function Read-DialogueRows([string]$table) {
    $json = Get-Content -LiteralPath "$Stage/Json/$table.json" -Raw -Encoding UTF8
    foreach ($row in (ConvertFrom-Json -InputObject $json)) { $row }
}

$nodes = @{}
$voices = @{}
$counts = @{}
foreach ($row in (Read-DialogueRows 'dialogueconfig_tblocalization')) {
    if ([string]::IsNullOrWhiteSpace($row.ZhCN)) { throw "Missing ZhCN text $($row.Id)" }
}
foreach ($voice in (Read-DialogueRows 'dialogueconfig_tbaudio')) {
    if ([string]::IsNullOrWhiteSpace($voice.Address)) { throw "Missing audio address $($voice.Id)" }
    $voices[[int]$voice.Id] = $true
}
foreach ($node in (Read-DialogueRows 'dialogueconfig_tbdialogue')) {
    $nodes[[int]$node.Id] = $node
    if ($node.VoiceId -ne 0 -and !$voices.ContainsKey([int]$node.VoiceId)) { throw "Invalid voice on node $($node.Id)" }
}
foreach ($node in $nodes.Values) {
    if ($node.NextId -ne 0 -and !$nodes.ContainsKey([int]$node.NextId)) { throw "Invalid NextId on node $($node.Id)" }
}
$quests = @{}
$enemies = @(Read-DialogueRows 'combatconfig_tbenemy')
$items = @(Read-DialogueRows 'inventoryconfig_tbitem')
$npcs = @(Read-DialogueRows 'npcconfig_tbnpc')
foreach ($q in (Read-DialogueRows 'dialogueconfig_tbquest')) {
    $valid = switch -CaseSensitive ($q.Objective) {
        'Kill' { $q.TargetId -in $enemies.Id }
        'Collect' { $q.TargetId -in $items.Id }
        'Talk' { $q.TargetId -in $npcs.Id -and $q.Required -eq 1 }
        'Reach' { $q.TargetId -eq 0 -and $q.Required -eq 1 -and $q.Radius -gt 0 }
        default { $false }
    }
    if (!$valid) { throw "Invalid objective on quest $($q.Id)" }
    $quests[[int]$q.Id] = $q
}
foreach ($q in $quests.Values) {
    $seen = @{}
    $cursor = $q
    while ($cursor.PreviousId -ne 0) {
        $key = [int]$cursor.PreviousId
        if ($seen.ContainsKey($key) -or !$quests.ContainsKey($key)) { throw "Invalid prerequisite chain at quest $($q.Id)" }
        $seen[$key] = $true
        $cursor = $quests[$key]
    }
}
$actions = @{ Next = 'Always'; Close = 'Always'; Backpack = 'HasBackpack'; Character = 'HasCharacter'; AcceptQuest = 'Available'; SubmitQuest = 'Active'; ClaimQuest = 'Submitted' }
$roles = @{ AcceptQuest = 'AcceptNpc'; SubmitQuest = 'SubmitNpc'; ClaimQuest = 'RewardNpc' }
foreach ($option in (Read-DialogueRows 'dialogueconfig_tbdialogueoption')) {
    $id = [int]$option.NodeId
    $counts[$id]++
    if ($counts[$id] -gt 3) { throw "More than three choices on node $id" }
    $action = $option.Action
    $condition = $option.Condition
    $quest = $quests[[int]$option.QuestId]
    $gated = $condition -cin @('Available','Active','Submitted','Rewarded')
    if ($action -cnotin $actions.Keys -or
        ($condition -cne $actions[$action] -and !($action -eq 'Next' -and $gated)) -or
        ($gated -and !$quest) -or (!$gated -and $option.QuestId -ne 0)) {
        throw "Unsupported action, quest or condition on choice $($option.Id)"
    }
    if ($roles.ContainsKey($action)) {
        $role = $roles[$action]
        if ($nodes[$id].SpeakerId -ne $quest.$role) { throw "Wrong quest NPC on choice $($option.Id)" }
    }
    if ($action -eq 'Next' -or $roles.ContainsKey($action)) {
        if (!$nodes.ContainsKey([int]$option.NextId)) { throw "Missing destination for choice $($option.Id)" }
    } elseif ($option.NextId -ne 0) { throw "Unexpected destination on choice $($option.Id)" }
}
