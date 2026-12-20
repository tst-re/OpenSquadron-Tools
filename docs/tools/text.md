# text

`osq text` exports the game's texts to gettext PO files for translators and imports translated files back, for
translators and modders.

Project: `src/OpenSquadron.Cli/` (command), `src/OpenSquadron.Core/Text/` (codecs, translation files),
`src/OpenSquadron.Core/Formats/Txt/` and `src/OpenSquadron.Core/Formats/Tab/` (readers and writers).

## Usage

```powershell
osq text export <source> <out-folder> [--texts <folder>] [--say]
osq text import <po-file> <source> <out> [--texts <folder>] [--say]
```

| Command | Effect |
|---------|--------|
| `export` | Writes the translation files of `<source>` to `<out-folder>`, which must be empty or missing, and prints the number of messages in each. |
| `import` | Reads `<po-file>`, applies it to the texts of `<source>` and writes the result to `<out>`. Prints how many messages changed the text. |

`<source>` is one of:

| Source | `export` writes | `import` writes to `<out>` |
|--------|-----------------|----------------------------|
| The game folder, with `DATA\OUT\DATA.HDR`, `DATA\OUT\DATA.DAT` and, in a localized installation, `LNGM.DAT` | `txt-en.po` to `txt-es.po`, `lngm.po` | a folder: `DATA.HDR` and `DATA.DAT`, or `LNGM.DAT` |
| A folder unpacked by [`osq dat unpack`](dat.md), with the tables in `data\` and an optional `LNGM.DAT` | the same | a folder: `data\front_TXT`, `data\game_TXT`, `data\voice_TXT`, or `LNGM.DAT`; it may be the source folder, which `osq dat pack` then packs |
| One TXT table: `front_TXT`, `game_TXT`, `voice_TXT`, or another name with `--say` for a SAY table | `txt-en.po` to `txt-es.po` of that table | a file; it may be the source file |
| One `LNGM.DAT`, with `--texts` | `lngm.po` | a file; it may be the source file |

| Option | Meaning |
|--------|---------|
| `--texts <folder>` | For an `LNGM.DAT` source: the game folder or an unpacked folder. Its TXT tables give the keys and their English texts. |
| `--say` | For a TXT table whose name is not one of the game's: each string is encrypted on its own, as in `voice_TXT`. The file does not say which kind it is. |

The game's own files are never changed: `import` refuses an `<out>` in the game folder or its `DATA\OUT`.

The exit code is 0 on success, 1 on an error (message on standard error) and 2 for wrong arguments (the errors
and the usage on standard error). `--help` (or `-h`) after any command prints its usage.

Translate the game into a new language with `lngm.po`, the way the localized releases do it:

```powershell
osq text export C:\Game C:\Work\po
# translate C:\Work\po\lngm.po in a PO editor, set its language to pl
osq text import C:\Work\po\lngm.po C:\Game C:\Work\out
# copy C:\Work\out\LNGM.DAT into the game folder
```

Change the subtitles in an unpacked archive and pack it again:

```powershell
osq dat unpack C:\Game\DATA\OUT C:\Work\data
osq text export C:\Work\data\data\voice_TXT C:\Work\po
# edit C:\Work\po\txt-en.po
osq text import C:\Work\po\txt-en.po C:\Work\data\data\voice_TXT C:\Work\data\data\voice_TXT
osq dat pack C:\Work\data C:\Work\out
```

Change the German text of the game's own German block:

```powershell
osq text export C:\Game C:\Work\po
# edit C:\Work\po\txt-de.po
osq text import C:\Work\po\txt-de.po C:\Game C:\Work\out
# copy C:\Work\out\DATA.HDR and DATA.DAT into C:\Game\DATA\OUT (keep a copy of the originals)
```

## Inputs and outputs

| Reads | Writes |
|-------|--------|
| [TXT](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/txt.md) tables `front_TXT`, `game_TXT`, `voice_TXT` in [DAT/HDR](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/dat-hdr.md) | `txt-en.po` to `txt-es.po`, then `DATA.HDR` and `DATA.DAT` |
| [LNGM.DAT](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/tab.md), plain or encrypted | `lngm.po`, then `LNGM.DAT` |
| A single TXT table or `LNGM.DAT`, for example from [`osq dat unpack`](dat.md) | the same file |
| PO files written by `export` | |

### Translation files

The files are gettext PO files in UTF-8, which PO editors (Poedit, Lokalize) and translation platforms (Weblate,
Crowdin) open. Each message has the English text as its source (`msgid`) and the translation (`msgstr`). The
header field `X-Osq-Kind` tells `import` which kind of file it is; `Language` names the language.

| File | One message per | Context (`msgctxt`) | Translation |
|------|-----------------|---------------------|-------------|
| `txt-<language>.po` | string of the TXT tables | table and index, for example `front_TXT#48` | the string in the block of the language: `en`, `de`, `fr`, `it`, `es` |
| `lngm.po` | key of the English strings | the key | the `LNGM.DAT` value of the key; empty when there is none, so on an English installation the file is a template |

- A string is identified by table and index, not by key: the English strings of the original tables use some keys
  more than once, with different texts. Comments (`#.`) give the key of each string; `lngm.po` lists where each key
  is used (`#:`) and the other English texts of a key.
- The English source is the default text without its `\KEY\` prefix. Importing `txt-en.po` keeps each string's
  stored key and replaces its default text.
- `LNGM.DAT` overrides the English strings by key, in all three tables; this is how the localized releases
  translate the game, and how a language without a block of its own is added. Its escapes (`\n`, `\t`, `\xHH` and
  the others the game decodes) are decoded in `lngm.po` and written again on import.
- Subtitles (`voice_TXT`) are shown in upper case; a subtitle holds at most 383 bytes.
- Text is converted to Windows-1252, the code page of the game's texts. Control characters the game uses inside
  strings appear as escapes, for example `\001` for the button placeholder.

### What import keeps and changes

- A message with an empty translation, or marked `fuzzy`, leaves the stored text as it is.
- A `txt-*.po` file exported from all three tables can be imported into one table: the messages of the other
  tables are skipped and counted.
- A string or `LNGM.DAT` line whose text is unchanged keeps its stored bytes: pad bytes, the bytes left over at the
  end of a block, encryption, line ends and the end-of-file mark. An unchanged file therefore imports to the same
  bytes.
- A changed string gets the pad byte of the original files. A changed `LNGM.DAT` key has its line rewritten; a new
  key is added at the end, with the file's line end. Keys of `LNGM.DAT` that no TXT string uses are not exported and
  their lines stay.
- Without `LNGM.DAT` in the game folder, `import` of `lngm.po` writes a new plain file with CR LF line ends, starting
  with the `LANGID` of the language when the game knows one (`de`, `fr`, `it`, `es`).

### Validation

`export` and `import` stop with an error when a TXT table or `LNGM.DAT` breaks the format's
[constraints](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/txt.md#constraints): a language count
that is not 1 to 5, a block or string outside the file or its block, a string without its NUL, a NUL byte in
`LNGM.DAT`. They also stop on a valid table they cannot write back unchanged: gaps between the header and the
blocks, bytes after the last block, strings or blocks out of order, or a TXT resource stored with flags.

`import` checks the whole file first and lists every problem; it writes nothing when there is one:

- a file that `export` did not write (no `X-Osq-Kind`), of the other kind or for the other kind of source
  (`lngm.po` into a TXT table, `txt-*.po` into `LNGM.DAT`), or not in UTF-8;
- a `txt-*.po` file without a message for the tables of the source;
- a language with no block in the TXT tables, for a `txt-*.po` file (a new language goes into `lngm.po`);
- a context that names no string or key, or one listed twice;
- a message whose English source differs from the game's: the file was exported from other texts, export it again;
- a character outside Windows-1252, or a NUL;
- in the blocks of languages other than English, a text that starts with a backslash, which the game would read as
  a key;
- a subtitle longer than 383 bytes, or a block in which a string would start past byte 65535;
- a `lngm.po` without a single translation when the game folder has no `LNGM.DAT`.

## Engine code or C#

| Component | Implementation | Reason |
|-----------|----------------|--------|
| TXT reader and writer | C# (`OpenSquadron.Core.Formats.Txt.TextTable`) | Keeps every stored byte (pads, leftover bytes, unused header slots), which the engine's loader does not; the game never writes a table. |
| TAB reader and writer | C# (`OpenSquadron.Core.Formats.Tab.TabFile`) | Keeps the lines, line ends and end-of-file mark; decodes escapes as the engine's config module does. |
| Ciphers, code page | C# (`OpenSquadron.Core.Text.TextCipher`, `Windows1252`) | Small and shared by the readers and later tools. |
| Translation files | C# (`OpenSquadron.Core.Text.Po`, `TxtTranslation`, `LngmTranslation`) | Tool logic; nothing in the engine. |

The readers follow the engine's `text_resource.c` (`text_LoadResource_48CA90`, `text_DecodeSayEntry_48CD69`) and
`config.c` (`config_LoadFile_4C8210`, `config_UnescapeCString_4C863D`), and the format documents. The tests read
and write synthetic tables and files, valid and damaged, and, as data-level tests, the player's tables: every
table reads and writes back to the same bytes, export and import of every language gives the same `DATA.DAT`, a
changed subtitle reads back, and an installed `LNGM.DAT` exports and imports to the same bytes. The game was run
with one changed string from each kind of file.

## Limitations

- The five languages of the original game: the TXT header has room for five blocks. More languages go through
  `LNGM.DAT`, within the characters the game's fonts can draw.
- `language.tab`, the table of the menu scripts in localized releases, is read and written by `TabFile` but not
  exported (`osq text export` refuses it): its English source texts are in the menu scripts.
- No plural forms; the game has none.
- No check through the engine's own readers yet: the tool does not load `scoundrel_api.dll` for this command.

## See also

- [TXT format](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/txt.md)
- [TAB and LNGM format](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/tab.md)
- [config](https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/engine/config.md): the lookup of
  `\KEY\default` strings
- [dat](dat.md): the archive that holds the TXT tables
- [Glossary](https://github.com/tst-re/OpenSquadron/blob/main/docs/glossary.md)
