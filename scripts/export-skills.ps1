param(
    [string]$SqlDirectory = (Join-Path $PSScriptRoot "..\..\server\sql"),
    [string]$OutputDirectory = (Join-Path $PSScriptRoot "..\data")
)

$ErrorActionPreference = "Stop"

# LandSandBoat uses separate packet ID spaces. The second mob_skills column
# is an animation ID, so read the name from the third column in that table.
$patterns = [ordered]@{
    weapon_skills = "^INSERT INTO ``weapon_skills`` VALUES \((\d+),'([^']*)',"
    mob_skills = "^INSERT INTO ``mob_skills`` VALUES \((\d+),\d+,'([^']*)',"
}
$exports = @{}
foreach ($table in $patterns.Keys) {
    $names = [ordered]@{}
    $sql = Join-Path $SqlDirectory "$table.sql"
    foreach ($line in Get-Content -LiteralPath $sql -Encoding UTF8) {
        if ($line -notmatch '^INSERT INTO ') { continue }
        if ($line -notmatch $patterns[$table]) { throw "Unrecognized INSERT in $sql" }
        $id = $Matches[1]
        $name = $Matches[2].Replace('_', ' ').Trim()
        if ($name) { $names.Add($id, [cultureinfo]::InvariantCulture.TextInfo.ToTitleCase($name)) }
    }
    if (!$names.Count) { throw "No named skills found in $sql" }
    $exports[$table] = $names
}

# Validate both sources before replacing either lookup.
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
foreach ($table in $patterns.Keys) {
    $output = Join-Path $OutputDirectory "$table.json"
    $names = $exports[$table]
    # Match the checked-in indentation on both Windows PowerShell and pwsh.
    $rows = foreach ($entry in $names.GetEnumerator()) {
        '  "{0}": {1}' -f $entry.Key, (ConvertTo-Json -InputObject $entry.Value -Compress)
    }
    [IO.File]::WriteAllText($output, "{`n" + ($rows -join ",`n") + "`n}`n")
    Write-Output "Exported $($names.Count) names to $output"
}
