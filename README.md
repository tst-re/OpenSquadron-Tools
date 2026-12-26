# OpenSquadron Tools

Tools for [OpenSquadron](https://github.com/tst-re/OpenSquadron).

The readers and writers of the game's file formats are part of the tools. Large engine logic that is hard to
repeat comes from OpenSquadron itself: sound effects, songs and speech are rendered by its sound library
`osqaudio.dll`, the same C code the game uses.

Game data is not included. The tools work on files from your own copy of the game.

## Requirements

- .NET 10 SDK.
- A built OpenSquadron checkout. By default the tools expect it next to this repository
  (`../OpenSquadron`). Set `OpenSquadronRoot` to use another location (see `Directory.Build.props`).
  Only the export of effects, songs and speech ([audio](docs/tools/audio.md)) needs it: the build copies
  `osqaudio.dll` from `src/bin/Release` beside the tools, also in a Debug build. After a new build of
  OpenSquadron, build the tools again.
- Windows. The engine is Win32 (x86) only, so the tools run as x86 processes.

## Building

```powershell
dotnet build OpenSquadron.Tools.sln -c Release
dotnet test --solution OpenSquadron.Tools.sln -c Release
```

The tests are x86 processes, so the x86 .NET 10 runtime must be installed. The tools and
tests also build and run without an OpenSquadron checkout; what needs `osqaudio.dll` then reports that it is
missing, and its tests are skipped.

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
solution. The test results (TRX) are kept as a run artifact. CI uses no game files and no DLL of OpenSquadron,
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
