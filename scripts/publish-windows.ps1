# Build the three Windows outputs. This script never starts a live capture or publishes to GitHub.
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$repo = (Resolve-Path (Join-Path $PSScriptRoot '..')).Path
$version = ([xml](Get-Content -LiteralPath "$repo/Directory.Build.props" -Raw)).Project.PropertyGroup.Version
$out = Join-Path $repo "dist/v$version"
$stage = Join-Path $out ([guid]::NewGuid().ToString('N').Substring(0, 8))

# Both hosts include fixtures by wildcard. Only distribute committed samples, even
# if a maintainer has private captures under the ignored fixtures/sessions/real.
$fixtures = git -C $repo ls-tree -r --name-only HEAD -- fixtures/sessions
if ($LASTEXITCODE -ne 0 -or !$fixtures) { throw 'Could not read the committed fixture list.' }
git -C $repo diff --quiet HEAD -- fixtures/sessions
if ($LASTEXITCODE -ne 0) { throw 'Commit or restore fixture changes before packaging.' }

function Publish-WindowsHost([string]$Project, [string]$Name, [string[]]$Options) {
    $dir = Join-Path $stage $Name
    dotnet publish "$repo/$Project" -c Release -r win-x64 @Options -o $dir
    if ($LASTEXITCODE -ne 0) { throw "Publish failed for $Name" }

    $shipped = Get-ChildItem -LiteralPath "$dir/fixtures/sessions" -Recurse -Force -File |
        ForEach-Object { $_.FullName.Substring($dir.Length + 1).Replace('\', '/') }
    if (Compare-Object $fixtures $shipped) { throw "Unexpected or missing fixtures in $Name" }
    foreach ($lookup in 'actions','items','mob_skills','spells','weapon_skills','zones') {
        if (!(Test-Path -LiteralPath "$dir/data/$lookup.json")) { throw "Missing $lookup in $Name" }
    }
    Copy-Item -LiteralPath "$repo/LICENSE", "$repo/README.md", "$repo/CHANGELOG.md" -Destination $dir
    $docs = New-Item -ItemType Directory -Path "$dir/docs" -Force
    Copy-Item -LiteralPath "$repo/docs/CREDITS.md", "$repo/docs/COMPATIBILITY.md", "$repo/docs/report-schema.md" -Destination $docs.FullName
}

$cli = 'kparser2.Cli/kparser2.Cli.fsproj'
Publish-WindowsHost $cli 'kparser2-cli-win-x64' @('--self-contained','true','-p:PublishSingleFile=true')
Publish-WindowsHost $cli 'kparser2-cli-win-x64-fdd' @('--self-contained','false')
Publish-WindowsHost 'kparser2/kparser2.csproj' 'kparser2-win-x64' @('--self-contained','false')

foreach ($app in 'kparser2', 'kparser2-cli') {
    $zip = "$out/$app-v$version-win-x64.zip"
    Compress-Archive -Path "$stage/$app-win-x64/*" -DestinationPath $zip -Force
    Get-FileHash -LiteralPath $zip -Algorithm SHA256
}
Write-Host "Launch the three outputs from their own directories under $stage"
