# OpenSquadron Tools

Tools for [OpenSquadron](https://github.com/tst-re/OpenSquadron).

The tools use the engine through `scoundrel_api.dll`, its interface for external tools: reading, writing and
running game data goes through the same C code the game uses. What the game itself never does, such as packing
an archive it only reads, is implemented in the tools.

Game data is not included. The tools work on files from your own copy of the game.

## Requirements

- .NET 10 SDK.
- A built OpenSquadron checkout. By default the tools expect it next to this repository
  (`../OpenSquadron`) and load `scoundrel_api.dll` from `src/bin/<Configuration>`.
  Set `OpenSquadronRoot` to use another location (see `Directory.Build.props`).
- Windows. The engine is Win32 (x86) only, so the tools run as x86 processes.

## Layout

| Folder  | Contents |
|---------|----------|
| `src`   | Tool projects (`OpenSquadron.Core`, `OpenSquadron.Cli`, ...) |
| `tests` | Unit tests |
| `docs`  | Technical documentation |

## License

Copyright (c) 2026 the OpenSquadron contributors. Licensed under the GNU
General Public License v3.0; see [LICENSE](LICENSE).
