# dat

`osq dat` lists, unpacks and packs the game's resource archive, `DATA.HDR` with `DATA.DAT`, for modders and
developers.

Project: `src/OpenSquadron.Cli/` (command), `src/OpenSquadron.Core/Formats/DatHdr/` (reader and writer).

## Usage

```powershell
osq dat list   <data-folder>
osq dat unpack <data-folder> <out-folder>
osq dat pack   <in-folder> <data-folder>
```

`<data-folder>` holds `DATA.HDR` and `DATA.DAT` (`DATA\OUT` in the game folder).

| Command | Effect |
|---------|--------|
| `list` | Prints every package and its tree: file name, size and flags. |
| `unpack` | Writes one folder per package to `<out-folder>`, which must be empty or missing, and the manifest `dat-hdr.json` next to them. |
| `pack` | Reads `<in-folder>` and writes `DATA.HDR` and `DATA.DAT` to `<data-folder>`, replacing files already there. |

The exit code is 0 on success, 1 on an error (message on standard error) and 2 for wrong arguments (the errors
and the usage on standard error). `--help` (or `-h`) after any command prints its usage.

Change a texture in an unpacked copy and pack it back:

```powershell
osq dat unpack C:\Game\DATA\OUT C:\Work\data
# edit files under C:\Work\data
osq dat pack C:\Work\data C:\Work\out
```

## Inputs and outputs

| Reads | Writes |
|-------|--------|
| [DAT/HDR](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/dat-hdr.md) | DAT/HDR |
| Unpacked folder with or without `dat-hdr.json` | Unpacked folder and `dat-hdr.json` |

### Manifest

`dat-hdr.json` keeps what the files on disk do not show: the order of packages and entries, the entry flags, the
fields of unknown meaning (package `reserved_*`, entry `reserved_D`, the header pad, bit 31 of the directory size,
`data_size` and `uncompressed_size` when they differ from the file length) and leftover bytes in gaps between data
blocks. Values equal to the defaults are left out.

With the manifest, `pack` reproduces the original `DATA.HDR` and `DATA.DAT` byte for byte when the files are
unchanged. The manifest decides which entries exist: a file it lists must exist, a file it does not list is
ignored. To add or remove a file, edit the manifest as well.

Without the manifest, `pack` takes every subfolder of `<in-folder>` as a package and builds a valid archive that
differs from the original:

- packages and entries in ordinal name order;
- files get flag `GSYS_ENTRY_FLAG_UNKNOWN_02`, directories only `GSYS_ENTRY_FLAG_DIRECTORY`;
- reserved fields are zero, no gaps between data blocks.

The game runs on such an archive: every level loads.

### Validation

`unpack` and `list` stop with an error when the input is damaged: a `DATA.HDR` size that is not a multiple of 32,
an offset, size or directory span outside the data, a name without its NUL. They also stop when the layout cannot
be reproduced on packing (data blocks that overlap or are out of order, bytes after a name's NUL, data after the
last package), so a successful `unpack` always packs back to the same bytes.

`pack` rejects empty names, names longer than 15 characters and names with `/`. `unpack` rejects two names in one
directory that differ only in case, since the folder tree cannot hold both.

## Engine code or C#

| Component | Implementation | Reason |
|-----------|----------------|--------|
| Reader | C# (`DatArchive.Read`) | Needs the whole layout (order, gaps, unused bits), which the engine's reader does not keep; the engine reads one resource at a time. |
| Writer | C# (`DatArchive.Write`, `DatFolder`) | The game never writes the archive. |

The reader follows the engine's reader of the same format. The tests check that every archive the tool reads packs
back to the same bytes; the game was run on an archive packed without the manifest.

## Limitations

- File data is copied as it is: the tool neither compresses nor decompresses. The game no longer loads compressed
  files, and the observed data has none.
- No check through the engine's own reader yet: the tool does not load `scoundrel_api.dll` for this command.

## See also

- [DAT/HDR format](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/dat-hdr.md)
- [Glossary](https://github.com/tst-re/OpenSquadron/blob/main/docs/glossary.md)
