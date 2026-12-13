# bundle

`osq bundle` lists, unpacks and packs the game's file archives `BUNDLE.000` to `BUNDLE.049`, for modders and
developers.

Project: `src/OpenSquadron.Cli/` (command), `src/OpenSquadron.Core/Formats/Bundle/` (reader and writer).

## Usage

```powershell
osq bundle list   <bundle-file>
osq bundle unpack <bundle-file> <out-folder>
osq bundle pack   <in-folder> <bundle-file>
```

| Command | Effect |
|---------|--------|
| `list` | Prints the kind of bundle and its number of files, then every file's path and size in directory order. |
| `unpack` | Writes every file under its path to `<out-folder>`, which must be empty or missing, and the manifest `bundle.json` in its root. |
| `pack` | Reads `<in-folder>` and writes `<bundle-file>`, replacing a file already there. |

The exit code is 0 on success, 1 on an error (message on standard error) and 2 for wrong arguments (the errors
and the usage on standard error). `--help` (or `-h`) after any command prints its usage.

A file named `\DIR\SUB\NAME.EXT` in the bundle is written to `<out-folder>\DIR\SUB\NAME.EXT`, and read from there by
`pack`.

Change a file in a copy of a bundle:

```powershell
osq bundle list C:\Game\BUNDLE.002
osq bundle unpack C:\Game\BUNDLE.002 C:\Work\bundle-002
# edit files under C:\Work\bundle-002
osq bundle pack C:\Work\bundle-002 C:\Work\BUNDLE.002
```

## Inputs and outputs

| Reads | Writes |
|-------|--------|
| [BUNDLE](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/bundle.md) | BUNDLE |
| Unpacked folder with or without `bundle.json` | Unpacked folder and `bundle.json` |

### Variants

- **Data bundle**: `unpack` writes all files and the manifest; `pack` writes the directory and the data.
- **Directory-only bundle**: the file data is in the bundle of the same name in the installation source. `list`
  says so; `unpack` writes only the manifest, with each file's length, and `pack` writes the directory from it.
- **Not a bundle**: a `BUNDLE.nnn` that does not start with `BUND`. `list` and `unpack` stop with
  `error: <file>: not a bundle`; the game skips such a file too.

### Manifest

`bundle.json` keeps what the files on disk do not show, so that `pack` writes the same bytes again:

| Field | Meaning |
|-------|---------|
| `kind` | `data` or `directoryOnly`. |
| `hashMode`, `slotCount`, `xorKey` | The directory header values. |
| `reserved01`, `reserved0F` | The reserved header bytes; only when not all zero. |
| `hashTable` | The stored hash table; only when it differs from the one built from the names. |
| `entries` | The files in directory order. |
| `entries[].name` | The full path as the game opens it. |
| `entries[].dataOffset` | Where the data lies in `BNDT`: the data is not in directory order. `pack` keeps this order. |
| `entries[].dataLength` | The length of the data; only in a directory-only bundle. |
| `entries[].nameTail` | The stored bytes after the name's terminator, in hex, without the zeros at the end; only when not all zero. |
| `entries[].reservedD0` | The reserved entry bytes; only when not all zero. |

With the manifest, `pack` reproduces the original bundle byte for byte when the files are unchanged. A file that
changes size moves the data after it; the order stays. The manifest decides which entries exist: a file it lists
must exist, a file it does not list is ignored. To add or remove a file, edit the manifest as well; with the
`hashTable` field present, remove it too, so that `pack` builds the table from the names.

Without the manifest, `pack` takes every file under `<in-folder>` as the entry `\PATH\NAME` in upper case and builds
a valid bundle that differs from an original one:

- the header values of the original files: `hashMode` 0x0C, 0x8000 slots, key 0xAA;
- entries sorted by hash slot, data in the order of the entries;
- zero bytes after the names and in the reserved fields.

### Validation

`list` and `unpack` stop with an error when the file breaks the format's
[constraints](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/bundle.md#constraints): a chunk id or
length that does not match, a slot count that is not a power of two up to 0x10000, an entry count that does not fit
the directory, a name without its terminator or an empty name, a name the engine would not find through the hash
table, a negative data offset or length, or data outside `BNDT`.

`unpack` also stops, before writing anything, on a name that cannot be a relative file path (a drive, an empty, `.`
or `..` part, a character not allowed in file names), on two names that give the same path ignoring case, on a
name that is both a file and a folder, and on a file named `bundle.json` in the root. Nothing is written outside
`<out-folder>`. It stops too when the data overlaps, has gaps or does not end at the end of `BNDT`, since `pack`
could not write that layout back; so a successful `unpack` always packs back to the same bytes.

`pack` refuses what the game could not read: a name that is empty, has lower-case letters (the game looks names up
in upper case), is 200 bytes or longer or has a character outside Latin-1; more than 0xFFFF entries; a slot count
that is not a power of two up to 0x10000; a `hashTable` through which the engine would not find an entry; a bundle
larger than 2 GB.

## Engine code or C#

| Component | Implementation | Reason |
|-----------|----------------|--------|
| Reader | C# (`BundleArchive.Read`, `BundleHash`) | Needs the whole directory (order, hash table, bytes after the names), which the engine's reader does not expose; the engine opens one file at a time. |
| Writer | C# (`BundleArchive.Write`, `BundleFolder`) | The game never writes a bundle. |

The reader follows the engine's bundle layer. The tests read and write synthetic bundles, valid and damaged, and,
as a data-level test, every bundle of the player's game: each reads, its hash table matches the names, every
unpacked file equals its data, and unpacking and packing gives the same bytes. The game was run on a bundle packed
with one changed file.

## Limitations

- File data is copied as it is. A compressed file (ZNM) would stay compressed; the PC game's bundles hold none.
- No check through the engine's own reader yet: the tool does not load `scoundrel_api.dll` for this command.

## See also

- [BUNDLE format](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/bundle.md)
- [FILIO](https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/filio.md): the engine's bundle
  layer
- [dat](dat.md): the other archive, `DATA.HDR` / `DATA.DAT`
- [Glossary](https://github.com/tst-re/OpenSquadron/blob/main/docs/glossary.md)
