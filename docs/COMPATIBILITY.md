# Compatibility

The **kparser2 v0.1.0-rc.5** candidate targets **kpacket2 v0.1.0-rc.2** on `kpacket.v1`. Run both on the same PC. The Windows desktop build requires the x64 .NET 10 Desktop Runtime. The Ashita plugin remains x86.

Published pairs

| kparser2 | kpacket2 | Wire protocol |
|----------|----------|---------------|
| v0.1.0-rc.4 | v0.1.0-rc.1 | `kpacket.v1` |
| v0.1.0-rc.3 | v0.1.0-rc.1 | `kpacket.v1` |
| v0.1.0-rc.2 | v0.1.0-rc.1 | `kpacket.v1` |
| v0.1.0-rc.1 | v0.1.0-rc.1 | `kpacket.v1` |

## Version layers

- **Git tag** — the [kpacket2 rc.1 ZIP](https://github.com/poroburu/kpacket2/releases/tag/v0.1.0-rc.1) was replaced with a build from `d5526ec` for Ashita 4.3. The original rc.1 source tag lacks the required `expDestroyPlugin` export.
- **Wire protocol** (`v1` in topics and JSON meta) — unchanged for this RC; a breaking topic/meta/port change would require `v2` in kpacket2 first.
- **Ashita load line** — both rebuilt rc.1 and rc.2 display `0.10`. Use `kparser2.Cli.exe hello` and check `release_version` for the full version.
- **Report schema** — [exports use version 2](report-schema.md). Versions 1 and 2 can be imported.

## Mismatched tags

Clients and plugins sharing wire `v1` usually interoperate across git tags, but RC validation should use the paired tags above.

## Live capture requirements

- [kpacket2](https://github.com/poroburu/kpacket2) loaded in Ashita: `/load kpacket`
- ZMQ endpoints: `tcp://localhost:5555` (packets), `tcp://localhost:5556` (commands)
- Legacy Lua kpacket on port **6666** is **not** supported
