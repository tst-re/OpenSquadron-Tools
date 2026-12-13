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

## Building

```powershell
dotnet build OpenSquadron.Tools.sln -c Release
dotnet test --solution OpenSquadron.Tools.sln -c Release
```

The tests are x86 processes, so the x86 .NET 10 runtime must be installed. The current tools and tests do not
load `scoundrel_api.dll`, so they build and run without an OpenSquadron checkout.

## Tests

The tests use xUnit v3 on Microsoft.Testing.Platform (`global.json`). Unit tests use synthetic data built in the
test. Data-level tests (trait `Category=Data`) read the files of your own copy of the game: set `OsqGameExe` to
the path of the game executable; the game folder is its folder. Without it they are skipped. They only read the
game files and write to a temporary folder. To run only them:

```powershell
$env:OsqGameExe = 'C:\Games\Rogue Squadron\Rogue Squadron.EXE'
dotnet test --solution OpenSquadron.Tools.sln -c Release --filter-trait "Category=Data"
```

## Continuous integration

GitHub Actions (`.github/workflows/build.yml`) runs on every pull request to `main` and on every push to `main`,
in Debug and Release on a Windows runner with the x86 .NET 10 SDK: `dotnet build` and `dotnet test` of the whole
solution. The test results (TRX) are kept as a run artifact. CI uses no game files and no `scoundrel_api.dll`,
and it publishes no builds. A change to documentation only (`docs/`, Markdown files, `LICENSE`) starts no
build.

## Layout

| Folder  | Contents |
|---------|----------|
| `src`   | Tool projects (`OpenSquadron.Core`, `OpenSquadron.Cli`, ...) |
| `tests` | Unit and data-level tests |
| `docs`  | Technical documentation |

## License

Copyright (c) 2026 the OpenSquadron contributors. Licensed under the GNU
General Public License v3.0; see [LICENSE](LICENSE).
