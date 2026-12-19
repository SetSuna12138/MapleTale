param([switch]$Check, [switch]$NoPause)
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
[Console]::OutputEncoding = [Text.UTF8Encoding]::new($false)
$archive = 'Tools/Luban.7z'
$hash = '7c03de9736c52bc5603b6e6abedb06c5bfae839bdcbac6710867a343e0096b95'
if ((Get-FileHash -LiteralPath $archive).Hash -ne $hash) { throw 'Unexpected Luban archive hash.' }
if (!(Test-Path 'Tools/Luban/Luban.dll')) {
    tar.exe -xf $archive -C Tools
    if ($LASTEXITCODE) { throw 'Luban extraction failed.' }
}
$stage = Join-Path $PSScriptRoot ('.stage-' + [guid]::NewGuid().ToString('N'))
$dest = [ordered]@{
    Binary = '../Assets/_Project/Content/Data/Binary'
    Code = '../Assets/_Project/Scripts/Core/Config/Generated'
    Json = 'Output/Json'
}
$changed = [Collections.Generic.List[object]]::new()
try {
    dotnet Tools/Luban/Luban.dll --conf luban.conf -t client -c cs-bin -d bin -d json --strict -x "outputCodeDir=$stage/Code" -x "bin.outputDataDir=$stage/Binary" -x "json.outputDataDir=$stage/Json"
    if ($LASTEXITCODE) { throw 'Luban failed. No outputs were published.' }
    $json = @(Get-ChildItem "$stage/Json" -Filter *.json)
    if (!$json.Count -or !(Test-Path "$stage/Code/Tables.cs")) { throw 'Missing output.' }
    foreach ($table in $json) {
        if (!(Test-Path "$stage/Binary/$($table.BaseName).bytes")) { throw "Missing binary for $table" }
        $rows = ConvertFrom-Json -InputObject (Get-Content -LiteralPath $table.FullName -Encoding UTF8 -Raw)
        foreach ($row in $rows) {
            if ($row.PSObject.Properties["Name"] -and [string]::IsNullOrWhiteSpace($row.Name)) { throw "$table Id=$($row.Id) has no Name" }
            if ($table.BaseName -eq 'inventoryconfig_tbinventory' -and $row.InitialCapacity -gt $row.MaxCapacity) {
                throw "Invalid capacity for inventory $($row.Id)"
            }
        }
    }
    & (Join-Path $PSScriptRoot 'ValidateCombat.ps1') -Stage $stage
    & (Join-Path $PSScriptRoot 'ValidateDialogue.ps1') -Stage $stage
    $manifest = [ordered]@{ SchemaVersion = [int](Get-Content -LiteralPath 'SchemaVersion.txt' -Raw); Luban = '5.2.0'; Tables = [ordered]@{} }
    foreach ($file in Get-ChildItem "$stage/Binary" -Filter *.bytes | Sort-Object Name) {
        $manifest.Tables[$file.BaseName] = (Get-FileHash -LiteralPath $file.FullName).Hash
    }
    [IO.File]::WriteAllText("$stage/Json/manifest.json", ($manifest | ConvertTo-Json -Depth 4))
    if ($Check) { Write-Host 'Validation passed. No files published.'; return }
    foreach ($kind in $dest.Keys) {
        $source = Join-Path $stage $kind
        $target = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot $dest[$kind]))
        foreach ($file in Get-ChildItem -LiteralPath $source -File -Recurse) {
            $relative = $file.FullName.Substring($source.Length + 1)
            $path = Join-Path $target $relative
            [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($path)) | Out-Null
            $exists = [IO.File]::Exists($path)
            if ($exists -and (Get-FileHash -LiteralPath $path).Hash -eq (Get-FileHash -LiteralPath $file.FullName).Hash) { continue }
            $prior = if ($exists) { [IO.File]::ReadAllBytes($path) } else { $null }
            $changed.Add(@{Path=$path; Prior=$prior})
            [IO.File]::Copy($file.FullName, $path, $true)
        }
    }
    Write-Host "Export OK. Tables: $($json.Count). Files changed: $($changed.Count)."
} catch {
    for ($i=$changed.Count-1; $i -ge 0; $i--) {
        $entry=$changed[$i]
        if ($null -eq $entry.Prior) { [IO.File]::Delete($entry.Path) }
        else { [IO.File]::WriteAllBytes($entry.Path, $entry.Prior) }
    }
    throw
} finally {
    if ((Test-Path -LiteralPath $stage) -and [IO.Path]::GetDirectoryName($stage) -eq $PSScriptRoot -and [IO.Path]::GetFileName($stage) -match '^\.stage-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}

