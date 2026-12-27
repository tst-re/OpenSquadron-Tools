using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Clami;
using OpenSquadron.Core.Formats.Clami.Syntax;
using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Formats.Slb;

/// <summary>
/// Reads an SLB file line by line in the order of the engine's readers (<c>swe_ParseSLBFile_506B4F</c>,
/// <c>sobj_ParseObjList_4ED304</c>, <c>script_LoadFromText_50E0B5</c> and the <c>Load</c> function of each type),
/// and reports where the file breaks the format's constraints.
/// </summary>
/// <remarks>
/// Where the engine would read the rest of the file as something else (an unknown type tag or script block keyword,
/// the end of the file inside a record), the parser reports the problem and stops: later problems would only follow
/// from the first.
/// </remarks>
internal sealed class SlbParser
{
    /// <summary>
    /// The longest script name (<c>script_code_entry.name</c>).
    /// </summary>
    public const int ScriptNameLength = 39;

    /// <summary>
    /// The largest line count of a <c>CODE</c> block (<c>SCRIPT_MAX_CODE_LINES</c>).
    /// </summary>
    public const int MaxCodeLines = 10000;

    private const int CodeLineLimit = 200;

    private readonly GameFile file;
    private readonly BundleFileSet? files;
    private readonly bool checkScripts;
    private readonly List<SlbDiagnostic> diagnostics;
    private readonly List<SlbKeyedString> keyed = [];
    private readonly SlbLineReader reader;
    private bool stopped;

    private SlbParser(GameFile file, BundleFileSet? files, bool checkScripts, List<SlbDiagnostic> diagnostics)
    {
        this.file = file;
        this.files = files;
        this.checkScripts = checkScripts;
        this.diagnostics = diagnostics;
        reader = new SlbLineReader(file.Read(), file.DisplayPath, diagnostics);
    }

    /// <summary>
    /// Reads an SLB file.
    /// </summary>
    /// <param name="file">The file.</param>
    /// <param name="files">The files that <c>XCODE</c> and <c>#include</c> paths are looked up in, or null.</param>
    /// <param name="checkScripts">Whether to preprocess and check the scripts.</param>
    /// <param name="diagnostics">Receives the problems found.</param>
    /// <returns>The parts of the file read.</returns>
    public static SlbFile Parse(
        GameFile file, BundleFileSet? files, bool checkScripts, List<SlbDiagnostic> diagnostics) =>
        new SlbParser(file, files, checkScripts, diagnostics).Run();

    private SlbFile Run()
    {
        SlbLine? header = reader.Read(199);
        if (header is null)
        {
            Report(SlbSeverity.Error, SlbCodes.UnexpectedEnd, new SlbLocation(file.DisplayPath, 1, 1),
                "The file is empty.");
            return new SlbFile();
        }

        if (header.FirstToken != "SWEETVIEW")
        {
            Report(SlbSeverity.Warning, SlbCodes.UnexpectedWord, reader.At(header, header.FirstColumn),
                "The header line does not start with SWEETVIEW; the reader ignores it.");
        }

        string headerText = header.Trimmed(0).Value;
        SlbLine? underlayLine = Require(199, "the underlay line");
        SlbReference? underlay = underlayLine is null ? null : ReadReference(underlayLine);
        List<SlbObject> objects = stopped ? [] : ReadObjects();
        var viewScripts = new List<SlbScriptBlock>();
        string[] names = ["Enter", "Loop", "Exit"];
        for (int i = 0; i < names.Length && !stopped; i++)
        {
            if (ReadScript($"the view's {names[i]} script") is SlbScriptBlock script)
            {
                viewScripts.Add(script);
            }
        }

        SlbReference? overlay = null;
        if (!stopped && Require(199, "the overlay line") is SlbLine overlayLine)
        {
            overlay = ReadReference(overlayLine);
            ReadOnlySpan<byte> rest = reader.Rest;
            if (rest.Length > 0 && rest[^1] == 0x1A)
            {
                rest = rest[..^1];
            }

            if (rest.ContainsAnyExceptInRange((byte)0, (byte)0x20))
            {
                Report(SlbSeverity.Warning, SlbCodes.TrailingContent,
                    new SlbLocation(file.DisplayPath, reader.LineNumber + 1, 1),
                    "The file has more than blank lines after the overlay line; the reader ignores them.");
            }
        }

        return new SlbFile
        {
            Header = headerText,
            Underlay = underlay,
            Objects = objects,
            ViewScripts = viewScripts,
            Overlay = overlay,
            KeyedStrings = keyed,
        };
    }

    private List<SlbObject> ReadObjects()
    {
        var objects = new List<SlbObject>();
        SlbLine? list = Require(79, "the OBJLIST line");
        if (list is null)
        {
            return objects;
        }

        if (list.FirstToken != "OBJLIST")
        {
            Report(SlbSeverity.Warning, SlbCodes.UnexpectedWord, reader.At(list, list.FirstColumn),
                $"The object list line starts with '{list.FirstToken}', not OBJLIST; the reader skips the word.");
        }

        (List<long> values, int column) = list.ScanNumbers(list.SkipTokens(1), false);
        long count = values.Count > 0 ? values[0] : 0;
        if (values.Count == 0)
        {
            Report(SlbSeverity.Warning, SlbCodes.MissingNumber, reader.At(list, column),
                "The object list line has no count; the view has no objects.");
        }
        else if (count < 0)
        {
            Report(SlbSeverity.Warning, SlbCodes.MissingNumber, reader.At(list, column),
                $"The object count {count} is below 0; the view has no objects.");
        }

        for (long i = 0; i < count && !stopped; i++)
        {
            SlbLine? line = reader.Read(79);
            if (line is null)
            {
                Report(SlbSeverity.Error, SlbCodes.UnexpectedEnd, EndLocation(),
                    $"The file ends after {i} of the {count} objects of the list.");
                stopped = true;
                break;
            }

            if (ReadObject(line) is SlbObject read)
            {
                objects.Add(read);
            }
        }

        return objects;
    }

    private SlbObject? ReadObject(SlbLine first)
    {
        if (first.FirstToken != "OBJECT")
        {
            Report(SlbSeverity.Warning, SlbCodes.UnexpectedWord, reader.At(first, first.FirstColumn),
                $"The object line starts with '{first.FirstToken}', not OBJECT; the reader skips the word.");
        }

        (string name, int nameColumn) = first.Trimmed(first.SkipTokens(1));
        CheckLength(first, "The object name", name, nameColumn, SlbLayouts.NameLength);
        string owner = $"object '{name}'";
        SlbLine? typeLine = Require(79, $"the type line of {owner}");
        if (typeLine is null)
        {
            return null;
        }

        string tag = typeLine.FirstToken;
        (List<long> index, _) = typeLine.ScanNumbers(typeLine.FirstTokenEnd, false);
        int registered = Array.IndexOf(SlbLayouts.Tags, tag);
        if (registered < 0)
        {
            Report(SlbSeverity.Error, SlbCodes.UnknownType, reader.At(typeLine, typeLine.FirstColumn),
                $"The type tag '{tag}' of {owner} is not registered; the reader ends the object list here and reads " +
                "the rest of the file as view scripts. The rest of the file is not checked.");
            stopped = true;
            return null;
        }

        int? typeIndex = index.Count > 0 ? (int)index[0] : null;
        if (typeIndex != registered)
        {
            string written = typeIndex is int i ? $"{i}" : "missing";
            Report(SlbSeverity.Warning, SlbCodes.TypeIndexMismatch, reader.At(typeLine, typeLine.FirstColumn),
                $"The type index ({written}) is not that of {tag} ({registered}); the reader looks the tag up by " +
                "name.");
        }

        var numbers = new Dictionary<string, long>(StringComparer.Ordinal);
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);
        byte[]? textBlock = null;
        ReadLines(SlbLayouts.Base, owner, numbers, texts, ref textBlock);
        if (stopped)
        {
            return null;
        }

        SlbScriptBlock? script = ReadScript($"the script of {owner}");
        if (script is null)
        {
            return null;
        }

        var type = (SlbObjectType)registered;
        ReadLines(SlbLayouts.TypeData(type), owner, numbers, texts, ref textBlock);
        if (stopped)
        {
            return null;
        }

        return new SlbObject
        {
            Name = name,
            TypeTag = tag,
            TypeIndex = typeIndex,
            Type = type,
            Numbers = numbers,
            Texts = texts,
            Script = script,
            TextBlock = textBlock,
            Location = reader.At(first, 1),
        };
    }

    private void ReadLines(
        SlbLineSpec[] specs,
        string owner,
        Dictionary<string, long> numbers,
        Dictionary<string, string> texts,
        ref byte[]? textBlock)
    {
        foreach (SlbLineSpec spec in specs)
        {
            if (spec.Kind == SlbLineKind.TextBlock)
            {
                textBlock = ReadTextBlock(owner, spec.Fields[0] == "text");
                if (stopped)
                {
                    return;
                }

                continue;
            }

            SlbLine? line = Require(spec.Limit, $"the data of {owner}");
            if (line is null)
            {
                return;
            }

            switch (spec.Kind)
            {
                case SlbLineKind.Skip when spec.Word is string word && line.FirstToken != word:
                    Report(SlbSeverity.Warning, SlbCodes.UnexpectedWord, reader.At(line, line.FirstColumn),
                        $"The line holds '{line.FirstToken}' where the format has {word}; the reader skips it.");
                    break;
                case SlbLineKind.Numbers:
                    ReadNumbers(line, 0, spec.Fields, spec.Hex, numbers);
                    break;
                case SlbLineKind.Trimmed:
                    (string value, int column) = line.Trimmed(0);
                    texts[spec.Fields[0]] = value;
                    CheckLength(line, spec.Fields[0], value, column, spec.MaxLength);
                    break;
                case SlbLineKind.Children:
                    ReadChildren(line, spec, owner, numbers, texts);
                    break;
                default:
                    break;
            }
        }
    }

    private void ReadNumbers(
        SlbLine line, int offset, string[] fields, bool[] hex, Dictionary<string, long> numbers)
    {
        (List<long> values, int column) = line.ScanNumbers(offset, hex);
        for (int i = 0; i < values.Count; i++)
        {
            numbers[fields[i]] = values[i];
        }

        if (values.Count < fields.Length)
        {
            Report(SlbSeverity.Warning, SlbCodes.MissingNumber, reader.At(line, column),
                $"{string.Join(", ", fields[values.Count..])}: missing or not a number; the default stays.");
        }
    }

    private void ReadChildren(
        SlbLine countLine,
        SlbLineSpec spec,
        string owner,
        Dictionary<string, long> numbers,
        Dictionary<string, string> texts)
    {
        ReadNumbers(countLine, 0, [spec.Fields[0]], [false], numbers);
        long count = numbers.GetValueOrDefault(spec.Fields[0]);
        if (count > spec.MaxLength)
        {
            Report(SlbSeverity.Error, SlbCodes.CountTooLarge, reader.At(countLine, countLine.FirstColumn),
                $"{spec.Fields[0]} is {count}; the table holds {spec.MaxLength} names and the reader writes past it.");
        }

        for (long i = 0; i < count; i++)
        {
            SlbLine? line = Require(79, $"the child names of {owner}");
            if (line is null)
            {
                return;
            }

            texts[$"{spec.Fields[1]}[{i}]"] = line.Trimmed(0).Value;
        }
    }

    private byte[]? ReadTextBlock(string owner, bool isText)
    {
        var text = new List<byte>();
        SlbLocation start = new(file.DisplayPath, reader.LineNumber + 1, 1);
        while (true)
        {
            SlbLine? line = reader.Read(4999, keepsLineEnd: true);
            if (line is null)
            {
                Report(SlbSeverity.Error, SlbCodes.UnterminatedText, start,
                    $"The text block of {owner} has no TEND line; it runs to the end of the file.");
                stopped = true;
                break;
            }

            if (line.FirstToken == "TEND")
            {
                break;
            }

            text.AddRange(line.Bytes);
        }

        byte[] bytes = [.. text];
        if (isText && KeyedText.Parse(bytes, (byte)'/') is { Key: string key } split)
        {
            keyed.Add(new SlbKeyedString(key, split.Default, false, start));
            if (key.Length > ClamiScript.MaxKeyLength)
            {
                Report(SlbSeverity.Warning, SlbCodes.KeyTooLong, start,
                    $"The key is {key.Length} characters long; the text lookup uses the first " +
                    $"{ClamiScript.MaxKeyLength}.");
            }
        }

        return bytes;
    }

    private SlbScriptBlock? ReadScript(string owner)
    {
        SlbLine? first = Require(CodeLineLimit, owner);
        if (first is null)
        {
            return null;
        }

        string word = first.FirstToken;
        SlbLocation location = reader.At(first, first.FirstColumn);
        var text = new ClamiText();
        SlbScriptKind kind;
        string name;
        string? xcodePath = null;
        int before = diagnostics.Count;
        switch (word)
        {
            case "XCODE":
                kind = SlbScriptKind.XCode;
                name = first.Trimmed(first.SkipTokens(2)).Value;
                xcodePath = first.SecondToken;
                ReadXCode(first, xcodePath, text);
                break;
            case "CODE":
                kind = SlbScriptKind.Code;
                name = first.Trimmed(first.SkipTokens(2)).Value;
                ReadCode(first, owner, text);
                break;
            case "FCODE":
                kind = SlbScriptKind.FCode;
                name = first.Trimmed(first.SkipTokens(1)).Value;
                ReadFCode(owner, location, text);
                break;
            default:
                Report(SlbSeverity.Error, SlbCodes.UnknownScriptBlock, location,
                    $"The first line of {owner} starts with '{word}', not CODE, FCODE or XCODE; the reader reads no " +
                    "further lines of the block. The rest of the file is not checked.");
                stopped = true;
                return null;
        }

        bool isComplete = diagnostics.Skip(before).All(d => d.Severity != SlbSeverity.Error);
        if (name.Length > ScriptNameLength)
        {
            Report(SlbSeverity.Error, SlbCodes.ValueTooLong, location,
                $"The script name is {name.Length} characters long; the reader keeps {ScriptNameLength}.");
        }

        byte[] code = [.. text.Code];
        ClamiSyntaxTree? syntax = checkScripts && code.Length > 0
            ? ClamiScript.Check(text, files, diagnostics, keyed, isComplete)
            : null;
        return new SlbScriptBlock(kind, name, code, xcodePath, location) { Syntax = syntax };
    }

    private void ReadXCode(SlbLine first, string path, ClamiText text)
    {
        SlbLocation at = reader.At(first, first.FirstColumn);
        if (files is null || !files.HasNames)
        {
            Report(SlbSeverity.Warning, SlbCodes.NotResolved, at,
                $"The XCODE file '{path}' is not looked up: no source gives the game's paths (see --root).");
            return;
        }

        GameFile? code = path.Length > 0 ? files.Find(path) : null;
        if (code is null)
        {
            Report(SlbSeverity.Error, SlbCodes.FileNotFound, at,
                $"The XCODE file '{path}' does not exist; the block has no code.");
            return;
        }

        byte[] bytes = code.Read();
        int index = text.AddFile(new ClamiSourceFile(code.DisplayPath, code.Name, -1, null));
        text.Code.AddRange(bytes);
        text.Origins.AddRange(ClamiText.OriginsOf(bytes, index));
    }

    private void ReadCode(SlbLine first, string owner, ClamiText text)
    {
        (List<long> values, int column) = first.ScanNumbers(first.FirstTokenEnd, false);
        long count = values.Count > 0 ? values[0] : 0;
        if (values.Count == 0)
        {
            Report(SlbSeverity.Warning, SlbCodes.MissingNumber, reader.At(first, column),
                "The CODE line has no line count; the block has no code.");
        }
        else if (count is < 0 or > MaxCodeLines)
        {
            Report(SlbSeverity.Error, SlbCodes.CodeLineCount, reader.At(first, column),
                $"The line count {count} is outside 0 to {MaxCodeLines}; the block has no code.");
            count = 0;
        }

        int index = text.AddFile(new ClamiSourceFile(file.DisplayPath, file.Name, -1, null));
        for (long i = 0; i < count; i++)
        {
            SlbLine? line = reader.Read(CodeLineLimit, keepsLineEnd: true);
            if (line is null)
            {
                Report(SlbSeverity.Error, SlbCodes.UnexpectedEnd, EndLocation(),
                    $"The file ends after {i} of the {count} code lines of {owner}.");
                stopped = true;
                return;
            }

            text.AppendLine(line.Bytes, index, line.Number);
        }
    }

    private void ReadFCode(string owner, SlbLocation location, ClamiText text)
    {
        int index = text.AddFile(new ClamiSourceFile(file.DisplayPath, file.Name, -1, null));
        foreach (string marker in (string[])["FCSTART", "FCEND"])
        {
            while (true)
            {
                SlbLine? line = reader.Read(CodeLineLimit, keepsLineEnd: marker == "FCEND");
                if (line is null)
                {
                    Report(SlbSeverity.Error, SlbCodes.UnterminatedFCode, location,
                        $"The FCODE block of {owner} has no {marker} line; the reader reads to the end of the file.");
                    stopped = true;
                    return;
                }

                if (line.FirstToken == marker)
                {
                    break;
                }

                if (marker == "FCEND")
                {
                    text.AppendLine(line.Bytes, index, line.Number);
                }
            }
        }
    }

    private SlbReference? ReadReference(SlbLine line)
    {
        string basePath = line.FirstToken;
        string fileName = line.SecondToken;
        if (fileName.Length == 0)
        {
            return null;
        }

        if (fileName.Length > SlbLayouts.FileNameLength)
        {
            Report(SlbSeverity.Error, SlbCodes.ValueTooLong, reader.At(line, line.FirstColumn),
                $"The file name is {fileName.Length} characters long; the reader keeps {SlbLayouts.FileNameLength}.");
        }

        return new SlbReference(basePath, fileName, reader.At(line, line.FirstColumn));
    }

    private void CheckLength(SlbLine line, string what, string value, int column, int maxLength)
    {
        if (maxLength > 0 && value.Length > maxLength)
        {
            Report(SlbSeverity.Error, SlbCodes.ValueTooLong, reader.At(line, column + maxLength),
                $"{what} is {value.Length} characters long; the reader keeps {maxLength}.");
        }
    }

    private SlbLine? Require(int limit, string what)
    {
        SlbLine? line = reader.Read(limit);
        if (line is null)
        {
            Report(SlbSeverity.Error, SlbCodes.UnexpectedEnd, EndLocation(), $"The file ends before {what}.");
            stopped = true;
        }

        return line;
    }

    private SlbLocation EndLocation() => new(file.DisplayPath, Math.Max(reader.LineNumber, 1), 1);

    private void Report(SlbSeverity severity, string code, SlbLocation location, string message) =>
        diagnostics.Add(new SlbDiagnostic(severity, code, location, message));
}
