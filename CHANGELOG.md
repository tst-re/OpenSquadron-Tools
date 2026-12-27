# Changelog

All notable changes to OpenSquadron Tools are listed here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Categories: `Added`, `Changed`, `Fixed`, `Removed`, `Breaking`.

## [Unreleased]

### Added

- `osq slb usages <name>`: lists every place where the scripts of the menus use a function, constant, procedure,
  variable, object or view, by meaning and not by text: names that several views or procedures declare for themselves
  are listed apart. It searches the views the game reaches from its start views, or from those given with `--view`.
  With `--origins` it also lists where the values of each usage may come from: numbers, the bounds of other objects, the
  mouse, texts and other functions of the game.
- `osq slb check` parses the scripts: it reports code that is no valid statement, keywords the game does not implement
  (`break`, `continue`, `goto`), and warns about expressions the game evaluates differently from C, such as
  `(a == 1 && b == 2)`. Codes `SLB140` to `SLB155`. The syntax tree of each script, with the role and place of every
  token, is part of the result in `OpenSquadron.Core`.
- `osq audio list` and `osq audio export`: the samples, sound effects, songs and speech recordings of the game, from the
  game folder or an unpacked archive, as WAV files. Effects are rendered as the game plays them; those that do not end
  are stopped after 10 seconds (`--seconds`). Songs are rendered as one pass with the decay of the last notes. Effects,
  songs and speech come from the game's own sound library `osqaudio.dll`; the build copies it from a Release build of
  OpenSquadron.
- `osq slb check`: checks the menu views (SLB files) and their CLAMI scripts against the rules of the format,
  from the game folder, unpacked bundles or single files, and lists each problem with its file, line and column:
  the lines of the view, view references, `#include` files, comments, strings, character literals and brackets.

- `osq model export`: the game's models (HOB files with their HMT files) as glTF 2.0 or OBJ with MTL, with
  their textures as PNG, one file per object, from the game folder, an unpacked archive or a single file; levels
  of detail 0 to 3. Damaged model files are rejected with the reasons of the game's own loader.
- `osq text export` and `osq text import`: the texts of `front_TXT`, `game_TXT` and `voice_TXT` and the
  overrides of `LNGM.DAT` as gettext PO files for translators, from the game folder, an unpacked archive or a
  single file; an unchanged file imports to the same bytes.
- `osq bundle list`, `osq bundle unpack` and `osq bundle pack` for the file archives `BUNDLE.000` to `BUNDLE.049`;
  an unpacked bundle with its manifest `bundle.json` packs back to the same bytes.
- `osq dat list`, `osq dat unpack` and `osq dat pack` for the resource archive `DATA.HDR` / `DATA.DAT`; an
  unpacked archive with its manifest packs back to the same bytes. `--help` prints the usage of each command.
