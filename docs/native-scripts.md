# Native script codecs

GARbro-lazer (`net11.0`) provides built-in managed script export and recompilation with no Python, Ruby, Go, Rust runtime or external compiler required. Executable packer/wrapper detection and unpacking are outside GARbro's scope.

## Supported formats

| Input format | Built-in export | Built-in recompilation |
| --- | --- | --- |
| CodeX RScript `GSC` | UTF-8 `TSC` | `TSC` → `GSC` |
| BGI / Ethornell `._bs` (or extensionless) / `._bp` | `BSD` / `BPD` | `BSD` → `BGI`, `BPD` → `BGI-BP` |
| Artemis `ASB` | Structured JSON array | JSON → `ASB` |
| NScripter `nscript.dat` / Unity Utage `data.dsm` | `TXT` | `TXT` → `NSCRIPT` / `DSM` |
| RPG Maker XP / VX / VX Ace (`Scripts.rxdata` / `.rvdata` / `.rvdata2`) | Single `.rgss.json`, or Ruby source (`--to RB`) | `.rgss.json` → original `.rxdata` / `.rvdata` / `.rvdata2` |
| Luca System `SCRIPT.PAK` | Single `.luca.json` (requires game scheme) | `.luca.json` → complete `SCRIPT.PAK` with relocated jumps |
| Ren'Py `.rpyc` / `.rpymc` | `RPY` / `RPYM` | Export only |
| KiriKiri `TJS2100` bytecode | Readable `TJS` (via Furikiri Core) | Export only |

Pure parsing and binary transformations live in `modern/GARbro.Scripting` (F#); TJS2100 decompilation lives in the separate dynamically linked LGPL-3.0 assembly `modern/GARbro.Scripting.Tjs` ([third_party/Furikiri/SOURCE.md](../third_party/Furikiri/SOURCE.md)). File ownership, cancellation, worker supervision and atomic output commits stay in `GARbro.Application`.

## Usage

### GUI

- **Preview**: select a supported script and choose **Decompiled text** in the preview selector to page through and copy the output.
- **Convert / Extract / Pack**: choose **Script output format → Export** for default editable exports, **Ruby source** for RGSS source-only export, or a recompilation target (`GSC`, `BGI`, `BGI-BP`, `ASB`, `NSCRIPT`, `DSM`, `RGSS`, `LUCA`). Missing game parameters (such as a Luca scheme) open the resource-scoped options dialog and retry cleanly.

### CLI

```sh
# Export
garbro convert scene.gsc -o scene.tsc --encoding shift_jis
garbro convert Scripts.rvdata2 -o Scripts.rvdata2.rgss.json
garbro convert Scripts.rvdata2 -o scripts.rb --to RB
garbro convert SCRIPT.PAK -o SCRIPT.PAK.luca.json --scheme LOOPERS
garbro convert script.rpyc -o script.rpy
garbro convert scripts.rpa --entry game/script.rpyc -o script.rpy
garbro convert script.tjs -o readable.tjs

# Recompile
garbro convert edited.tsc -o scene.gsc --encoding shift_jis
garbro convert edited.bsd -o scene --to BGI
garbro convert edited.bpd -o scene._bp --to BGI-BP
garbro convert edited.json -o scene.asb
garbro convert edited.txt -o nscript.dat --to NSCRIPT --encoding gbk
garbro convert edited.txt -o data.dsm --to DSM
garbro convert Scripts.rvdata2.rgss.json -o Scripts.rvdata2 --to RGSS
garbro convert SCRIPT.PAK.luca.json -o SCRIPT.PAK --to LUCA --scheme LOOPERS

# Export/recompile during extract or create
garbro extract scene.xfl --nested --script-format EXPORT -o output
garbro create assets -o data.xfl --script-format GSC
```

### Encodings and safety rules

- Source text inputs must be UTF-8 or BOM-marked Unicode.
- Target encoding `auto` defaults to CP932 for GSC/BGI/NScripter and UTF-8 for ASB; DSM encoding (UTF-8) and cryptographic parameters (AES-256-CBC / PKCS7, PBKDF2-SHA1) are fixed by the format.
- Target encoders use strict fallback: unencodable characters fail with an error rather than silently corrupting output.
- Sources and previous outputs are preserved on any failure; fixed output names (`nscript.dat`, `data.dsm`) are checked for collisions before batch conversion.

## Compatibility and provenance

- **GSC**: independent MIT implementation from binary layouts and [GSC_OPCODE_REFERENCE.en.md](https://github.com/Love-in-idleness/LiarsoftTool/blob/master/docs/GSC_OPCODE_REFERENCE.en.md). Supports modern-36 and legacy-28 headers, six published instruction schemas, labels, VM operands, strings, data blocks and named-entry trailer relocation. Unknown layouts export as a checksummed raw envelope (preservation only, not editable dialogue).
- **BGI / BPD**: adapted from [Bgi_asdisEN](https://github.com/Checkumeito/Bgi_asdisEN/tree/44574e627093899efa9fb4b9b82d78e03fdfe447) (MIT, Daniel Wu, 2025; notice in [licenses/Bgi_asdisEN.txt](licenses/Bgi_asdisEN.txt)). External `#string_table` includes are intentionally rejected so compilation never reads arbitrary paths; merge into a self-contained BSD first.
- **ASB**: independent BCL implementation matching the public Artemis ASB wire layout (`name`, `line_number`, `attributes`). Dialogue-only JSON exports and Lua source compilation are not supported.
- **RGSS**: bounded Ruby Marshal **data** reader without instantiating Ruby objects. `.rgss.json` preserves script IDs, order, names, encodings and original template; editing one shared string does not mutate sibling entries, and unchanged JSON reproduces original bytes.
- **Luca**: follows [LuckSystem](https://github.com/wetor/LuckSystem/tree/8146592658f61cd4016464fa67da6348c6bbc3af) (MIT; notice in [licenses/LuckSystem.txt](licenses/LuckSystem.txt)). Eleven game profiles are stored under `LUCA-SCRIPT` in the bundled scheme database (`modern/GameData/Formats.json.gz`, v151): `AIR`, `ButterflysPoisonBC`, `CartagraHD`, `HARMONIA`, `KANON`, `LOOPERS`, `LUNARiA`, `PlanetarianSG`, `SP`, `SummerPocketsRB` and `LB_EN`. Structural edits that break parameter layouts or jump targets are rejected.
- **Ren'Py**: bounded Pickle **data** reader and F# AST emitter referencing [unrpyc](https://github.com/CensoredUsername/unrpyc/tree/3ae8334ed71a05535927dcc559663d3aca51215b) (MIT/BSD notices in [licenses/unrpyc.txt](licenses/unrpyc.txt)). Never invokes Python constructors or executes code; unsafe constructors are rejected. Supports RPC2 and legacy zlib containers (protocols 2 and 5); obfuscated containers and Python bytecode-only payloads are out of scope.
- **TJS2100**: dynamically linked LGPL-3.0 Furikiri Core (`c19ef85607c7de207f8edc8147926c67e75fda6c`) with input count bounds; runs inside the supervised worker.

Synthetic compatibility fixtures and validation provenance are documented in [tests/fixtures/scripts-native/README.md](../tests/fixtures/scripts-native/README.md) and [docs/validation/native-script-imports.json](validation/native-script-imports.json).
