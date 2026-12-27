# slb

`osq slb check` checks the menu views of the game (SLB files) and their CLAMI scripts against the rules of the format,
so modders find a broken view before the game reads it wrongly.

Project: `src/OpenSquadron.Cli/` (command), `src/OpenSquadron.Core/Formats/Slb/` (reader and checks),
`src/OpenSquadron.Core/Formats/Clami/` (preprocessor, lexer and parser), `src/OpenSquadron.Core/Formats/Bundle/`
(`BundleFileSet`, the files the game opens by path).

## Usage

```powershell
osq slb check <source>... [--root <folder>]
```

Each `<source>` is one of:

- the game folder, the folder with `BUNDLE.000`: every file of its bundles, in the order the game loads them; the
  data of a directory-only bundle is read from the bundle of the same name in its `DATA` folder;
- a folder unpacked by [`osq bundle unpack`](bundle.md), or any other folder: every file under it;
- one SLB file (`.slb`) or script file (`.s`).

Several sources form one set of files. A file that an earlier source also has is read from the earlier one, so a
folder with changed files given before the game folder replaces those files. Every `.slb` file of the set is
checked as a view and every `.s` file as a script; other files are only looked up.

| Option | Meaning | Default |
|--------|---------|---------|
| `--root` | The folder that stands for the root of the game's paths, the folder that holds `SCOUNDREL`, for every folder and file source. | Found from each source's path: the folder itself when it holds `SCOUNDREL`, else the folder above the nearest `SCOUNDREL` folder the path lies in. |

The game opens view references, `XCODE` files and `#include` files by paths such as
`\SCOUNDREL\DATA\FETT\ROGUE\ overlay.slb` or `rogue\\scripts\\globals.s`; a relative path is under
`\SCOUNDREL\DATA\FETT\`, and case is ignored. A folder written by `osq bundle unpack` has this layout. A file without
a root folder has no game path of its own, so other files cannot include it; its own paths are looked up in the
other sources, and when no source has a root folder or is a bundle, they are not looked up (warning `SLB015`).

Check the installed views, then a changed copy of one view (the names here are made up):

```powershell
osq slb check C:\Game\ROGUE
osq slb check C:\Work\mod C:\Game\ROGUE
```

The command prints one line per problem, in the form a compiler uses, then a total:

```text
C:\Work\mod\SCOUNDREL\DATA\FETT\ROGUE\MENU.SLB:212:9: error SLB109: The '{' is never closed.
Checked 30 files: 1 error, 0 warnings.
```

A problem in a file that a script includes names that file and adds `(included from <path>:<line>:<column>)`, the
`#include` in the checked file. The exit code is 0 when no file has an error (warnings are allowed), 1 when one has
or a source cannot be read (message on standard error) and 2 for wrong arguments (the errors and the usage on
standard error). `--help` (or `-h`) after the command prints its usage.

## Inputs and outputs

| Reads | Writes |
|-------|--------|
| [SLB](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md), CLAMI scripts, [BUNDLE](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/bundle.md) | The problems found, on standard output |

### Checks

The checker reads a view line by line in the order of the game's readers and checks what the format document lists
as constraints. An **error** breaks a constraint: the game reads the file differently from what it says. A
**warning** is something the game reads but ignores or that looks unintended. Where the game would read the rest of
the file as something else (an unknown type tag or script keyword, the end of the file inside a record), the check of
the file stops after the error.

| Code | Severity | Problem |
|------|----------|---------|
| `SLB001` | error | A line, line end included, is longer than the limit the format document gives for it, so the game cuts it. In script code and text blocks also a line of exactly the limit: the game drops its line feed, which joins it with the next line. |
| `SLB002` | error | The file ends before a line the format requires: fewer objects than the count, a record, script block or the overlay line cut off. |
| `SLB003` | warning | A number is missing or is not a number; the field keeps its default. Also an object list or `CODE` line without a count, and a negative object count. |
| `SLB004` | error | A type tag that is not registered; the game ends the object list there. |
| `SLB005` | warning | The type index does not match the type tag; the game looks the tag up by name. |
| `SLB006` | error | A name longer than its field: object and script names (39 characters), `slaveName` (43), file names (63), and the labels and node names of the types the game files do not use. |
| `SLB007` | error | A script block that does not start with `CODE`, `FCODE` or `XCODE`. |
| `SLB008` | error | An `FCODE` block without its `FCSTART` or `FCEND` line. |
| `SLB009` | error | A `CODE` line count below 0 or above 10000; the block has no code. |
| `SLB010` | error | A text block without its `TEND` line. |
| `SLB011` | error | A view reference or an `XCODE` block names a file that does not exist. |
| `SLB012` | error | A chain of view references comes back to a view, or is deeper than the game reads (7 references). |
| `SLB013` | warning | More than blank lines after the overlay line. |
| `SLB014` | warning | A line the game skips or does not check starts with another word than the format's (`SWEETVIEW`, `OBJLIST`, `OBJECT`, `GRAPHIC`, `TSTART` and the like). |
| `SLB015` | warning | A path is not looked up because no source has a root folder or is a bundle. |
| `SLB016` | error | A map node with more than 8 child names. |
| `SLB101` | error | A `/*` comment without `*/`. |
| `SLB102` | error | A string literal without its closing `"`. |
| `SLB103` | error | A string literal longer than 65535 bytes. |
| `SLB104` | error | A character literal that is not `'c'`, `'\\'`, `'\n'`, `'\r'`, `'\t'` or `'\ooo'` with the first digit 0 to 2. |
| `SLB105` | error | `$` at the start of a token; the compiler reserves it. |
| `SLB106` | error | A byte that starts no token, for example `.` or `@`. |
| `SLB107` | error | `0x` without a hexadecimal digit. |
| `SLB108` | error | A closing bracket that does not match the open one. |
| `SLB109` | error | An opening bracket that is never closed. |
| `SLB110` | warning | A backslash in a string literal that starts no escape; the compiler keeps it as written. |
| `SLB120` | error | An `#include` without `"path"` or `<path>`, or without its end; the preprocessor stops there. |
| `SLB121` | error | An `#include` path of 200 characters or more. |
| `SLB122` | error | More than 32 `#include` directives in one script. |
| `SLB123` | error | An `#include` names a file that does not exist. |
| `SLB124` | error | An included file includes itself, directly or through others. |
| `SLB125` | error | A `#define` without a name and value on its line. |
| `SLB126` | warning | The `//$$INCLUDE:` marker of preprocessed code in a script: the game inserts the file a second time. |
| `SLB127` | warning | A `#define` or `#include` inside a comment or string: the preprocessor carries it out all the same. |
| `SLB130` | warning | The key of a `/KEY/fallback` text is longer than the 98 characters the lookup uses. |
| `SLB140` | error | Code that is no statement, declaration or expression of the language, or the declaration of a name that starts with a digit, which the game creates but can never read. The check goes on at the next statement. |
| `SLB141` | error | `break`, `continue`, `goto`, `unsigned` or `signed`: the game has no implementation of them. |
| `SLB142` | error | A call with more than 16 arguments, an expression with more than 14 operands or operators that wait at a time, or code nested more than 200 levels deep. |
| `SLB143` | error | An assignment to, a `++` or `--` after, or an `&` before something that is not a variable or an element of an array. |
| `SLB144` | error | A `:` for which the game finds no `?`, for example with a conditional expression between `?` and `:`. |
| `SLB145` | error | A brace, `//` or `/*` in a string or character literal of a procedure: the game does not know strings when it looks for the end of the procedure. |
| `SLB146` | error | A comma in the third part of a `for` statement. |
| `SLB150` | warning | An expression to which the game gives another result than C, see below. |
| `SLB151` | warning | A `++` or `--` before a variable, with another variable behind it: the game changes that one too. |
| `SLB152` | warning | A variable changed on the right side of `&&` or `\|\|`, or in a side of `? :`: the game always evaluates them. |
| `SLB153` | warning | A comma that ends the statement after an `if` or a loop, or a `return`: what follows does not depend on it. |
| `SLB154` | warning | The last statement has no `;`: the game carries out its calls, not an assignment, and logs an error. |
| `SLB155` | warning | An `if` without `else` inside another statement, without braces, at the end of the script: the game ends the script there. |

The scripts are checked after preprocessing, as the game compiles them: `#define` lines are rewritten and
`#include` files inserted. The result is split into tokens by the lexical rules of the format document, the brackets are
matched, and the statements are parsed by the grammar of the
[CLAMI document](https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/clami.md). Statements are not
checked in a script whose brackets do not match or whose block is cut off. Each problem is reported once, also when many
scripts include the same file. The original views and scripts of the game pass without an error and with one warning: an
object script of the video settings has no `;` at its end (`SLB154`, in `VIDEO.SLB` and `VIDEO_P.SLB`).

The game evaluates some expressions differently from C, without a message. `SLB150` finds them by following the
game's stacks of operands and operators through the expression:

| Written | Result in the game | Write |
|---------|--------------------|-------|
| `(a == 1 && b == 2)` | `b == 2` | `((a == 1) && (b == 2))` |
| `n = (a ? 2 : 3)` | `n` is not set | `n = a ? 2 : 3` |
| `-a - b` | `-b` | `0 - a - b` |
| `!!a` | `!a` | `!(!a)` |

The conditions of `if` and loops and the arguments of calls are not affected by the first rule: `if (a == 1 && b == 2)`
works.

## Engine code or C#

| Component | Implementation | Reason |
|-----------|----------------|--------|
| SLB reader and checks | C# (`OpenSquadron.Core.Formats.Slb.SlbChecker`) | The engine reads a view straight into live objects and script threads; it has no check a tool could call, and `scoundrel_api` exports none. |
| Preprocessor | C# (`OpenSquadron.Core.Formats.Clami.ClamiPreprocessor`) | Follows `script_FinalizeCode_50F5D2`, with the source of every byte kept for the messages. Two rules are its own: an include cycle and an existing `//$$INCLUDE:` marker are reported and not inserted. |
| Lexer | C# (`OpenSquadron.Core.Formats.Clami.ClamiLexer`), written by hand | The engine reads tokens in its compiler, by context; the lexer applies the rules of the format document everywhere. |
| Parser | C# (`OpenSquadron.Core.Formats.Clami.ClamiParser`) | The engine's compiler builds no syntax tree. The tree, with the role and place of every token, is `SlbScriptBlock.Syntax` and `SlbCheckResult.Script`. |
| Evaluation of expressions | C# (`OpenSquadron.Core.Formats.Clami.ClamiExpressionModel`) | Repeats the bookkeeping of `script_ReduceStack_518E5D` without values, to say where the engine differs from C before a script runs. |

The tests cover every check on synthetic views and scripts, with the inputs of the engine's own tests of the SLB
reader and the script loader where they apply. As a data-level test, every view and script of the player's bundles
passes without an error, and every token has a role in a statement.

## Limitations

- Names are not looked up: an undeclared variable, an unknown function and a wrong number of arguments are not found. For
  the same reason `SLB151` is reported also when the later name is a constant, which the game does not change.
- The game keeps a stack of 50 states for nested statements, expressions and calls, which some 25 nested `if` blocks
  fill. The check does not count these states; it reports only code nested more than 200 levels deep (`SLB142`).
- Not reported: `+=` and the like through a pointer variable, for which the game reads the wrong old value, and an array
  with more initial values than elements.
- No check through the engine's own reader: `scoundrel_api` exports no view loader or script compiler, so the C#
  checks are not compared with the engine's on the same files.
- Images, animations, text databases, the map view of a navigation map and the views a script opens with
  `ViewGoto` are not looked up. The script text of a radio button object is read as text, not checked as a script.
- The six object types the game files do not use are read by the lines of the format document; the engine's
  readers of these types have no guards (OpenSquadron
  [DEFERRED.md](https://github.com/tst-re/OpenSquadron/blob/main/docs/DEFERRED.md#d5-slb-types-without-guards)).

## See also

- [SLB format](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md): lines, object types, script
  language, preprocessor, localized texts
- [SWE](https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/fett/swe.md): how the engine loads a view
- [FILIO](https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/filio.md): how paths are opened
- [bundle](bundle.md): the archives that hold the views
