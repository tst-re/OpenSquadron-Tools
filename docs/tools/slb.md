# slb

`osq slb check` checks the menu views of the game (SLB files) and their CLAMI scripts against the rules of the format,
so modders find a broken view before the game reads it wrongly. `osq slb usages` lists every place where the scripts
use a name.

Project: `src/OpenSquadron.Cli/` (command), `src/OpenSquadron.Core/Formats/Slb/` (reader and checks),
`src/OpenSquadron.Core/Formats/Clami/` (preprocessor, lexer, parser, symbols and origins),
`src/OpenSquadron.Core/Formats/Bundle/` (`BundleFileSet`, the files the game opens by path).

## Usage

```powershell
osq slb check <source>... [--root <folder>]
osq slb usages <name> <source>... [--root <folder>] [--view <path>]... [--origins]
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
| [SLB](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md), CLAMI scripts, [BUNDLE](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/bundle.md) | The problems or usages found, on standard output |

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

### Usages

`osq slb usages` works like "find usages" of an editor: it looks a name up by the scopes of the game, so two variables
with one name are two symbols. The name is that of a builtin function or constant, a procedure, a variable or parameter
(upper and lower case differ), of an object, or the file name of a view. Views with the same file name are listed by
their paths.

```powershell
osq slb usages set_position C:\Game\ROGUE
osq slb usages set_position C:\Work\mod C:\Game\ROGUE --view rogue\mymenu.slb
```

It searches the views the game can open: from the three that the game opens itself (`rogueLogin_P.slb`,
`rogueTitle2_P.slb`, `config\general_P.slb`) through the goto fields of the objects and the `ViewGoto` calls, each with
its underlay and overlay. `--view` gives other views to start from, by the path the game uses; it can be repeated.

```text
procedure set_position: 3 usages in first.slb, second.slb
BUNDLE.001/SCOUNDREL/DATA/FETT/ROGUE/LIB.S:12:6: declaration: long set_position(long object, long x, long y)
BUNDLE.002/SCOUNDREL/DATA/FETT/ROGUE/FIRST.SLB:80:4: call: set_position(box, 10, 20);
BUNDLE.002/SCOUNDREL/DATA/FETT/ROGUE/SECOND.SLB:91:4: call: set_position(box, 30, 20);

Found 1 symbol with 3 usages in 10 views.
```

| Usage | Meaning |
|-------|---------|
| `declaration` | A variable, parameter or procedure is declared, or the record of an object starts. |
| `call` | A procedure or builtin function is called. |
| `read`, `write`, `read and write` | A value is read, replaced by `=`, or both (`+=`, `++` and the like). |
| `address` | `&name`, or the name of an array without an index: the called function may change the value. Also the name of a procedure without a call. |
| `name in a string` | A string literal equals the name of an object of the view or the file name of a view. |
| `reference` | A field of the view file names an object (`slaveName`) or a view (goto field, underlay, overlay). |

- A script file that several views include is one place. Views after a line in `[ ]` are given when the name has this
  meaning only in some of the views of the symbol.
- `unknown name` is a name that no script of the view declares and the game does not have. The original scripts hold
  six, for example procedures that shared scripts call and only some views define. A script that reaches such a name
  ends there.
- Notes at the end name what the list cannot contain: a view that does not exist, a `ViewGoto` call whose view is known
  only when the script runs, and a view with errors.

### Origins of values

With `--origins`, a line below each usage says where every value may come from: each argument of a call, also when the
usage is a builtin constant in that call, and the value of a variable that is read, written or declared.

```text
BUNDLE.001/SCOUNDREL/DATA/FETT/ROGUE/LIB.S:15:4: call: set_position(box, x + 5, 20);
    argument 1 (object) from game: obj_ObjectFind("box") at LIB.S:9:10
    argument 2 (x) from number: 5; bounds of an object: LIB.S:14:4
    argument 3 (y) from number: 20
```

| Source | Meaning |
|--------|---------|
| `number`, `text`, `constant` | A number or character, a string or a builtin constant in a script, given as written. `a++` counts as a number. |
| `composed text` | The place where `sprintf` or `strcat` puts a text together. |
| `bounds of an object` | The place where `obj_ObjectGetVal` reads a position or size of an object (`OBJECT_GETVAL_bounds`, `OBJECT_GETVAL_polypoint`, `TEXT_GETVAL_text_bottom`) or the part of an image it shows (`GRAPHIC_GETVAL_source_cr`). |
| `mouse` | The place where the position of the mouse is read. |
| `game` | Another builtin function, with its call. |
| `address` | The address of a variable or procedure. |
| `never set`, `never called` | No script sets the variable, or calls the procedure that has the parameter. |
| `unknown` | A name declared nowhere, a missing argument, the result of a procedure that can end without `return` and whose last statement is no expression, memory at an address that is a number, an address that is stored through a pointer (`p[0] = &a`), or a value that depends only on itself. |

A value is followed backwards through assignments, `&name` arguments, pointers, the callers of a procedure and the
results of procedures, in each view on its own; only `public` names connect views. The order of the statements and
their conditions are not followed, and the elements of an array count as one variable, so the list says what a value
**may** come from, not what it is in one run. The numbers of an expression are all listed, for example the 2 in `x + w
/ 2`; the index of an array and the condition of `? :` are not.

The exit code of `osq slb usages` is 0 when the name is found, 1 when no script uses it or no view can be read, and 2
for wrong arguments.

## Engine code or C#

| Component | Implementation | Reason |
|-----------|----------------|--------|
| SLB reader and checks | C# (`OpenSquadron.Core.Formats.Slb.SlbChecker`) | The engine reads a view straight into live objects and script threads; it has no check a tool could call, and `scoundrel_api` exports none. |
| Preprocessor | C# (`OpenSquadron.Core.Formats.Clami.ClamiPreprocessor`) | Follows `script_FinalizeCode_50F5D2`, with the source of every byte kept for the messages. Two rules are its own: an include cycle and an existing `//$$INCLUDE:` marker are reported and not inserted. |
| Lexer | C# (`OpenSquadron.Core.Formats.Clami.ClamiLexer`), written by hand | The engine reads tokens in its compiler, by context; the lexer applies the rules of the format document everywhere. |
| Parser | C# (`OpenSquadron.Core.Formats.Clami.ClamiParser`) | The engine's compiler builds no syntax tree. The tree, with the role and place of every token, is `SlbScriptBlock.Syntax` and `SlbCheckResult.Script`. |
| Symbols and usages | C# (`OpenSquadron.Core.Formats.Clami.Symbols.ClamiSymbolIndex`) | The engine looks names up while a script runs and keeps no list of them. The scopes follow the CLAMI document; the names of the builtin functions and constants are a table in C# that a test compares with the engine's source. |
| Origins of values | C# (`OpenSquadron.Core.Formats.Clami.Origins.ClamiOriginIndex`) | The question is about all runs of the scripts, not one, so the game cannot answer it. |
| Evaluation of expressions | C# (`OpenSquadron.Core.Formats.Clami.ClamiExpressionModel`) | Repeats the bookkeeping of `script_ReduceStack_518E5D` without values, to say where the engine differs from C before a script runs. |

The tests cover every check on synthetic views and scripts, with the inputs of the engine's own tests of the SLB
reader and the script loader where they apply. As a data-level test, every view and script of the player's bundles
passes without an error, every token has a role in a statement, and every name in the views of the game has exactly one
meaning.

## Limitations

- `osq slb check` does not look names up: an undeclared variable, an unknown function and a wrong number of arguments
  are not found. For the same reason `SLB151` is reported also when the later name is a constant, which the game does
  not change.
- Usages follow the text, not the run of a script: a local variable counts from its declaration on, also when a loop
  comes back to a place before it, and a `public` variable is known in all views, also those opened before the one
  that declares it. An object that a script names by a computed string is not found; `--origins` shows such
  strings as `composed text`.
- A procedure defined inside another one is a `static procedure` of the script, as in the game. The game creates it when
  the outer one is called for the first time, and until then a call can reach a procedure of the view with the same
  name; for calls in that script the list always names the inner one.
- `--origins` counts all definitions of a procedure, where the game uses the last one. It does not follow the cases in
  which the game changes another variable than the script says: a `++` that spreads (`SLB151`), and the initial value of
  a `public` variable with the name of a variable of the view.
- The game keeps a stack of 50 states for nested statements, expressions and calls, which some 25 nested `if` blocks
  fill. The check does not count these states; it reports only code nested more than 200 levels deep (`SLB142`).
- Not reported: `+=` and the like through a pointer variable, for which the game reads the wrong old value, and an array
  with more initial values than elements.
- No check through the engine's own reader: `scoundrel_api` exports no view loader or script compiler, so the C#
  checks are not compared with the engine's on the same files.
- Images, animations, text databases and the map view of a navigation map are not looked up; `osq slb check` does not
  look up the views a script opens with `ViewGoto` either. The script text of a radio button object is read as text,
  not checked as a script.
- The six object types the game files do not use are read by the lines of the format document; the engine's
  readers of these types have no guards (OpenSquadron
  [DEFERRED.md](https://github.com/tst-re/OpenSquadron/blob/main/docs/DEFERRED.md#d5-slb-types-without-guards)).

## See also

- [SLB format](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/slb.md): lines, object types, script
  language, preprocessor, localized texts
- [SWE](https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/fett/swe.md): how the engine loads a view
- [FILIO](https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/insane/filio.md): how paths are opened
- [bundle](bundle.md): the archives that hold the views
