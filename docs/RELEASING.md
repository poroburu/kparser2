# Releasing kparser2

Steps to publish a versioned GitHub release with Windows binaries.

## Branch topology

GitFlow trunks plus [Conventional Branch 1.1.0](https://conventionalbranch.org/) names:

- Integration work lands on **`develop`** (PR target).
- Cut **`release/vX.Y.Z`** from `develop` (dots allowed in the version description).
- Merge that release branch into **`main`**, tag, then merge `main` back into `develop` if the release commit is not already there.
- Production-only fixes: **`hotfix/...`** from `main`, then merge back into `develop`.

Do not tag or push a release from a `cursor/` session branch. Scan agents never open PRs against `main`.

## Versioning

Use [Semantic Versioning](https://semver.org/):

- **MAJOR** — breaking report schema, wire contract, or CLI breaking changes
- **MINOR** — new decoders, analytics tabs, fixtures
- **PATCH** — bug fixes, lookup data updates

Update `CHANGELOG.md` under a new `## [x.y.z] - YYYY-MM-DD` section before tagging. Git semver is set in [`Directory.Build.props`](../Directory.Build.props). The plugin has its own RC number. Check [COMPATIBILITY.md](COMPATIBILITY.md).

For RC releases use tags like `v0.1.0-rc.1` and pass `--prerelease` to `gh release create`.

## Pre-release checklist

Run this required block on the commit you will merge. A commit after that run starts the block over. CI runs the full test suite. The five fixture smokes and publish-folder launches still need to run on this commit.

Constructed smokes (`sample`, `combat_basic`) prove the CLI boots. They do not prove a camp.

Do **not** use `bcmn30_petrifying_pair` as the RC CLI gate. That file is a retail PacketViewer slice (first capture imported from `ffxi-captures`). It stays as an Integration regression (`Category=Integration`), not a stand-in for live Horizon yell, `0x002D` XP, or `0x28` finish classifiers.

Live `probe` / `record` is a changelog note, not a checkbox that holds the PR. When the game is down, write "record untested" and continue. A paired report-oracle window and `scripts/test-ui-replay.ps1` are not part of this gate.

```powershell
cd C:\path\to\kparser2
dotnet build kparser2.sln -c Release
dotnet test kparser2.sln -c Release --no-build

# Constructed smoke
dotnet run -c Release --project kparser2.Cli/kparser2.Cli.fsproj -- decode fixtures/sessions/sample.ndjson
dotnet run -c Release --project kparser2.Cli/kparser2.Cli.fsproj -- analytics snapshot fixtures/sessions/combat_basic.ndjson

# Live Horizon slices (current RC surface)
dotnet run -c Release --project kparser2.Cli/kparser2.Cli.fsproj -- analytics snapshot fixtures/sessions/chat_yell_live.ndjson --parity-chat --assert-chat
dotnet run -c Release --project kparser2.Cli/kparser2.Cli.fsproj -- analytics snapshot fixtures/sessions/combat_magic_live.ndjson --assert-settled

# Broader Horizon camp (multiple battles, XP, loot)
dotnet run -c Release --project kparser2.Cli/kparser2.Cli.fsproj -- analytics snapshot fixtures/sessions/bst_camp_multi.ndjson --assert-combat --min-battles 2

# Retail PacketViewer + camp regressions already in this filter
dotnet test kparser2.sln -c Release --no-build --filter "Category=Integration"
```

Optional: replay the latest file under `ffxi-captures/ndjson/` with `--assert-settled` (leftover codes are OK; do not require a clean camp).

Live smoke note (game + kpacket2). This does not hold the release. When you skip it, write "record untested" in the changelog:

```powershell
dotnet run -c Release --project kparser2.Cli/kparser2.Cli.fsproj -- probe
dotnet run -c Release --project kparser2.Cli/kparser2.Cli.fsproj -- record smoke.ndjson --duration-ms 10000
dotnet run -c Release --project kparser2.Cli/kparser2.Cli.fsproj -- analytics snapshot smoke.ndjson
```

## Build publish artifacts

From the kparser2 root on Windows with the .NET 10 SDK, run the following commands.

```powershell
$ver = ([xml](Get-Content Directory.Build.props -Raw)).Project.PropertyGroup.Version
$out = "dist/v$ver"
.\scripts\publish-windows.ps1
```

The script checks the bundled fixtures against Git and verifies the lookup files. It creates a desktop ZIP and a self-contained CLI ZIP under `$out`, then prints the staging directory. Start each build **from its own folder**.

- `kparser2-cli-win-x64` and `kparser2-cli-win-x64-fdd` — run `.\kparser2.Cli.exe` and check that it prints usage. The second build needs the x64 .NET 10 Runtime.
- `kparser2-win-x64` — run `.\kparser2.exe --replay fixtures\sessions\bst_camp_multi.ndjson`, check Offense, then close the app. Install the x64 .NET 10 Desktop Runtime first.

## Tag and GitHub release

On **`develop`**, branch `release/v$ver`, bump version and changelog, then PR into **`main`**:

```powershell
git checkout develop
git pull
git checkout -b "release/v$ver"
git add CHANGELOG.md Directory.Build.props LICENSE README.md CONTRIBUTING.md docs/
git commit -m "chore: release v$ver"
git push -u origin "release/v$ver"
# Open a PR: release/v$ver → main. After merge:
git checkout main
git pull
git tag -a "v$ver" -m "kparser2 v$ver"
git push origin "v$ver"
git checkout develop
git merge --no-ff main
git push origin develop
```

Create the release (requires [GitHub CLI](https://cli.github.com/)). Tag **kpacket2** before kparser2 when releasing a paired RC:

```powershell
$pluginTag = "v0.1.0-rc.2" # Confirm the published companion in COMPATIBILITY.md first.
gh release create "v$ver" `
  "$out/kparser2-v$ver-win-x64.zip" `
  "$out/kparser2-cli-v$ver-win-x64.zip" `
  --title "kparser2 v$ver" `
  --prerelease `
  --notes "Requires [kpacket2 $pluginTag](https://github.com/poroburu/kpacket2/releases/tag/$pluginTag) for live capture. Wire: kpacket.v1."
```

Edit the generated release notes on GitHub to keep only the section for `v$ver` if `CHANGELOG.md` contains older entries.

## Release notes template

Use this structure in the GitHub release body:

```markdown
## kparser2 vX.Y.Z — packet-native FFXI parser

First-time users: see [README](https://github.com/poroburu/kparser2#background-kparser-and-why-kparser2-exists) for how this differs from classic KParser.

### Highlights
- …

### Requirements
- Windows 10/11
- x64 .NET 10 Desktop Runtime for the Windows app, or use the self-contained CLI ZIP
- [kpacket2](https://github.com/poroburu/kpacket2) for live capture

### Quick start
1. Extract `kparser2-vX.Y.Z-win-x64.zip`
2. Run `kparser2.exe`
3. **Open Capture…** and pick `fixtures/sessions/sample.ndjson` to try offline
4. For live play: load kpacket2 in Ashita, then **Live**

### CLI
`kparser2.Cli.exe decode fixtures/sessions/sample.ndjson`

Full changelog: [CHANGELOG.md](https://github.com/poroburu/kparser2/blob/main/CHANGELOG.md)
```

## Post-release

- Open a tracking issue for the next milestone (opcode backlog, horizonxilogs upload, etc.)
- Promote any validated live captures into `fixtures/sessions/` for the next cycle
- Announce on HorizonXI / community channels with kpacket2 install link
