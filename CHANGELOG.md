# Changelog

All notable changes to OpenSquadron Tools are listed here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and the project uses
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Categories: `Added`, `Changed`, `Fixed`, `Removed`, `Breaking`.

## [Unreleased]

### Added

- `osq text export` and `osq text import`: the texts of `front_TXT`, `game_TXT` and `voice_TXT` and the
  overrides of `LNGM.DAT` as gettext PO files for translators, from the game folder, an unpacked archive or a
  single file; an unchanged file imports to the same bytes.
- `osq bundle list`, `osq bundle unpack` and `osq bundle pack` for the file archives `BUNDLE.000` to `BUNDLE.049`;
  an unpacked bundle with its manifest `bundle.json` packs back to the same bytes.
- `osq dat list`, `osq dat unpack` and `osq dat pack` for the resource archive `DATA.HDR` / `DATA.DAT`; an
  unpacked archive with its manifest packs back to the same bytes. `--help` prints the usage of each command.
