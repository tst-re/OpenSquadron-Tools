using OpenSquadron.Core.Formats.Bundle;
using OpenSquadron.Core.Formats.Slb;
using OpenSquadron.Core.Tests.Formats.Bundle;

namespace OpenSquadron.Core.Tests.Formats.Slb;

/// <summary>
/// <see cref="SlbChecker"/> on synthetic views: the model read from a valid view and one test per check, with the
/// inputs of the engine's tests of the SLB reader and the script loader where they apply.
/// </summary>
public class SlbCheckerTests
{
    private const string ViewName = SlbSample.Folder + "VIEW.SLB";

    internal static BundleFileSet Files(params (string Name, byte[] Data)[] files)
    {
        var builder = new BundleBuilder();
        foreach ((string name, byte[] data) in files)
        {
            builder.Add(BundleFileSet.ToEntryName(name), data);
        }

        var set = new BundleFileSet();
        set.AddBundle(BundleArchive.Read(builder.Build(), "BUNDLE.000"), "BUNDLE.000");
        return set;
    }

    internal static SlbCheckResult Check(string[] view, params (string Name, byte[] Data)[] others)
    {
        BundleFileSet files = Files([(ViewName, SlbSample.Bytes(view)), .. others]);
        return new SlbChecker(files).Check(files.Find(ViewName)!);
    }

    internal static SlbCheckResult CheckBytes(byte[] view)
    {
        BundleFileSet files = Files((ViewName, view));
        return new SlbChecker(files).Check(files.Find(ViewName)!);
    }

    private static string[] Codes(SlbCheckResult result) => [.. result.Diagnostics.Select(d => d.Code)];

    private static SlbDiagnostic Single(SlbCheckResult result, string code)
    {
        SlbDiagnostic diagnostic = Assert.Single(result.Diagnostics);
        Assert.Equal(code, diagnostic.Code);
        return diagnostic;
    }

    [Fact]
    public void Valid_view_has_no_problems_and_gives_its_model()
    {
        SlbCheckResult result = Check(SlbSample.Valid(), (@"\SCOUNDREL\DATA\FETT\TEST\OTHER.SLB", []));

        Assert.Empty(result.Diagnostics);
        SlbFile view = Assert.IsType<SlbFile>(result.View);
        Assert.Equal("SWEETVIEW\t1\t0", view.Header);
        Assert.Null(view.Underlay);
        Assert.Null(view.Overlay);
        Assert.Equal(["Background", "Title", "Spinner"], view.Objects.Select(o => o.Name));
        Assert.Equal(
            [SlbObjectType.Graphic, SlbObjectType.Text, SlbObjectType.Animation],
            view.Objects.Select(o => o.Type));
        SlbObject graphic = view.Objects[0];
        Assert.Equal(300, graphic.Numbers["rect.width"]);
        Assert.Equal(0xFFFFFFFF, graphic.Numbers["borderColor"]);
        Assert.Equal(261, graphic.Numbers["stateFlags"]);
        Assert.Equal("picture.tga", graphic.Texts["imagePath"]);
        Assert.Equal("", graphic.Texts["slaveName"]);
        Assert.Equal(SlbScriptKind.Code, graphic.Script.Kind);
        Assert.Equal("Object Code", graphic.Script.Name);
        Assert.Equal("ObjectSetVal(1, 2);\r\n"u8.ToArray(), graphic.Script.Code);
        Assert.Equal("Plain text\r\nsecond line\r\n"u8.ToArray(), view.Objects[1].TextBlock);
        Assert.Equal(SlbScriptKind.FCode, view.Objects[1].Script.Kind);
        Assert.Equal("movie.snm", view.Objects[2].Texts["animFileName"]);
        Assert.Equal(3, view.ViewScripts.Count);
        Assert.Empty(view.ViewScripts[2].Code);
        Assert.Empty(result.KeyedStrings);
    }

    [Fact]
    public void Every_registered_type_is_read_by_its_lines()
    {
        string[] objects = [.. SlbSample.OtherTypes().SelectMany(t =>
            SlbSample.Object("Item" + t.Tag, t.Tag, t.Index, SlbSample.Code(), t.Data))];

        SlbCheckResult result = Check(SlbSample.View(objects));

        Assert.Empty(result.Diagnostics);
        Assert.Equal(
            [SlbObjectType.Field, SlbObjectType.Arrow, SlbObjectType.Radio, SlbObjectType.MapNode,
                SlbObjectType.NavigationMap, SlbObjectType.ScrollList],
            result.View!.Objects.Select(o => o.Type));
        SlbObject node = result.View.Objects[3];
        Assert.Equal(2, node.Numbers["childCount"]);
        Assert.Equal("Second", node.Texts["childNames[1]"]);
        Assert.Equal("x = 1;\r\n"u8.ToArray(), result.View.Objects[2].TextBlock);
        Assert.Equal(0xFFFFFFFF, result.View.Objects[5].Numbers["selectedTextColor"]);
    }

    [Fact]
    public void References_are_followed_when_both_tokens_are_there()
    {
        string[] view = SlbSample.View(
            [], underlay: @"\SCOUNDREL\DATA\FETT\TEST\ under.slb", overlay: @"\SCOUNDREL\DATA\FETT\TEST\ over.slb");
        byte[] other = SlbSample.Bytes(SlbSample.View([]));

        SlbCheckResult result = Check(
            view, (SlbSample.Folder + "UNDER.SLB", other), (SlbSample.Folder + "OVER.SLB", other));

        Assert.Empty(result.Diagnostics);
        Assert.Equal(@"\SCOUNDREL\DATA\FETT\TEST\under.slb", result.View!.Underlay!.Path);
        Assert.Equal("over.slb", result.View.Overlay!.FileName);
    }

    [Fact]
    public void Reference_with_one_token_is_no_reference()
    {
        SlbCheckResult result = Check(SlbSample.View([], underlay: "only.slb", overlay: "   "));

        Assert.Empty(result.Diagnostics);
        Assert.Null(result.View!.Underlay);
        Assert.Null(result.View.Overlay);
    }

    [Fact]
    public void Missing_view_is_reported()
    {
        SlbDiagnostic diagnostic = Single(
            Check(SlbSample.View([], overlay: @"\SCOUNDREL\DATA\FETT\TEST\ gone.slb")), SlbCodes.FileNotFound);

        Assert.Equal(new SlbLocation("BUNDLE.000/SCOUNDREL/DATA/FETT/TEST/VIEW.SLB", 7, 1), diagnostic.Location);
    }

    [Fact]
    public void View_that_refers_to_itself_is_reported()
    {
        Single(Check(SlbSample.View([], overlay: @"\SCOUNDREL\DATA\FETT\TEST\ view.slb")), SlbCodes.ReferenceChain);
    }

    [Fact]
    public void Chain_of_references_that_comes_back_is_reported()
    {
        byte[] other = SlbSample.Bytes(SlbSample.View([], underlay: @"\SCOUNDREL\DATA\FETT\TEST\ view.slb"));

        SlbDiagnostic diagnostic = Single(
            Check(SlbSample.View([], underlay: @"\SCOUNDREL\DATA\FETT\TEST\ other.slb"),
                (SlbSample.Folder + "OTHER.SLB", other)),
            SlbCodes.ReferenceChain);

        Assert.Contains("comes back", diagnostic.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(7, false)]
    [InlineData(8, true)]
    public void Chain_of_references_deeper_than_the_engine_reads_is_reported(int references, bool reported)
    {
        var others = new List<(string, byte[])>();
        for (int i = 1; i <= references; i++)
        {
            string overlay = i < references ? $@"\SCOUNDREL\DATA\FETT\TEST\ v{i + 1}.slb" : "";
            others.Add(($"{SlbSample.Folder}V{i}.SLB", SlbSample.Bytes(SlbSample.View([], overlay: overlay))));
        }

        SlbCheckResult result = Check(
            SlbSample.View([], overlay: @"\SCOUNDREL\DATA\FETT\TEST\ v1.slb"), [.. others]);

        Assert.Equal(reported ? [SlbCodes.ReferenceChain] : [], Codes(result));
    }

    [Fact]
    public void Long_reference_file_name_is_reported()
    {
        string name = new string('n', 60) + ".slb";
        Single(Check(SlbSample.View([], overlay: $@"\SCOUNDREL\DATA\FETT\TEST\ {name}"),
            (SlbSample.Folder + name, SlbSample.Bytes(SlbSample.View([])))), SlbCodes.ValueTooLong);
    }

    [Fact]
    public void Empty_file_is_reported()
    {
        Single(CheckBytes([]), SlbCodes.UnexpectedEnd);
    }

    [Fact]
    public void Header_without_sweetview_is_a_warning()
    {
        string[] view = SlbSample.View([]);
        view[0] = "VIEW 1 0";

        SlbDiagnostic diagnostic = Single(Check(view), SlbCodes.UnexpectedWord);

        Assert.Equal(SlbSeverity.Warning, diagnostic.Severity);
    }

    [Theory]
    [InlineData("\tOBJLIST")]
    [InlineData("\tOBJLIST -1")]
    public void Missing_or_negative_count_reads_no_objects(string line)
    {
        string[] view = SlbSample.View([]);
        view[2] = line;

        SlbCheckResult result = Check(view);

        Assert.Equal([SlbCodes.MissingNumber], Codes(result));
        Assert.Empty(result.View!.Objects);
    }

    [Fact]
    public void Count_past_the_end_of_the_file_is_reported()
    {
        string[] view = SlbSample.View(SlbSample.Graphic("One", SlbSample.Code()), count: 2);

        SlbCheckResult result = Check(view[..^4]);

        Assert.Equal([SlbCodes.UnexpectedEnd], Codes(result));
    }

    [Fact]
    public void Truncated_record_is_reported()
    {
        string[] view = SlbSample.View(SlbSample.Graphic("One", SlbSample.Code()));

        SlbDiagnostic diagnostic = Single(Check(view[..8]), SlbCodes.UnexpectedEnd);

        Assert.Equal(8, diagnostic.Location.Line);
        Assert.Contains("object 'One'", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Unknown_type_tag_stops_the_check()
    {
        string[] view = SlbSample.View(
            [.. SlbSample.Object("Odd", "BLOB", 0, SlbSample.Code(), []), .. SlbSample.Graphic("Next", ["nonsense"])]);

        SlbDiagnostic diagnostic = Single(Check(view), SlbCodes.UnknownType);

        Assert.Equal(new SlbLocation("BUNDLE.000/SCOUNDREL/DATA/FETT/TEST/VIEW.SLB", 5, 4), diagnostic.Location);
    }

    [Theory]
    [InlineData("\t\t\tTEXT 0")]
    [InlineData("\t\t\tTEXT 99")]
    [InlineData("\t\t\tTEXT")]
    public void Type_index_that_does_not_match_its_tag_is_a_warning(string line)
    {
        string[] view = SlbSample.View(SlbSample.Text("Words", ["Hello"], SlbSample.Code()));
        view[4] = line;

        SlbCheckResult result = Check(view);

        Assert.Equal(SlbSeverity.Warning, Single(result, SlbCodes.TypeIndexMismatch).Severity);
        Assert.Equal(SlbObjectType.Text, result.View!.Objects[0].Type);
    }

    [Fact]
    public void Missing_numbers_are_warnings_and_keep_their_defaults()
    {
        string[] view = SlbSample.View(SlbSample.Graphic("One", SlbSample.Code()));
        view[5] = "\t\t\t10 20 x";

        SlbCheckResult result = Check(view);

        SlbDiagnostic diagnostic = Single(result, SlbCodes.MissingNumber);
        Assert.Equal(new SlbLocation("BUNDLE.000/SCOUNDREL/DATA/FETT/TEST/VIEW.SLB", 6, 10), diagnostic.Location);
        Assert.StartsWith("rect.width, rect.height:", diagnostic.Message, StringComparison.Ordinal);
        Assert.Equal(20, result.View!.Objects[0].Numbers["rect.y"]);
        Assert.False(result.View.Objects[0].Numbers.ContainsKey("rect.width"));
    }

    [Theory]
    [InlineData("\t\t\t-12 +7 0 0", -12, 7)]
    [InlineData("\t\t\t4294967295 2147483648 0 0", -1, int.MinValue)]
    public void Numbers_are_read_as_32_bit_values(string line, long x, long y)
    {
        string[] view = SlbSample.View(SlbSample.Graphic("One", SlbSample.Code()));
        view[5] = line;

        SlbObject read = Check(view).View!.Objects[0];

        Assert.Equal(x, read.Numbers["rect.x"]);
        Assert.Equal(y, read.Numbers["rect.y"]);
    }

    [Fact]
    public void Hexadecimal_colors_take_an_optional_prefix()
    {
        string[] view = SlbSample.View(SlbSample.Graphic("One", SlbSample.Code()));
        view[9] = "\t\t\t0x80FF00 FF";

        SlbObject read = Check(view).View!.Objects[0];

        Assert.Equal(0x80FF00, read.Numbers["foreColor"]);
        Assert.Equal(0xFF, read.Numbers["backColor"]);
    }

    [Theory]
    [InlineData(39, false)]
    [InlineData(40, true)]
    public void Object_name_longer_than_its_field_is_reported(int length, bool reported)
    {
        SlbCheckResult result = Check(SlbSample.View(SlbSample.Graphic(new string('n', length), SlbSample.Code())));

        Assert.Equal(reported ? [SlbCodes.ValueTooLong] : [], Codes(result));
    }

    [Fact]
    public void Long_fields_are_reported_where_they_are_cut()
    {
        string[] view = SlbSample.View(SlbSample.Graphic("One", SlbSample.Code(), image: new string('i', 64)));
        view[11] = "\t\t\t" + new string('s', 44);
        view[13] = "\t\t\t" + new string('g', 64);

        SlbCheckResult result = Check(view);

        Assert.Equal([SlbCodes.ValueTooLong, SlbCodes.ValueTooLong, SlbCodes.ValueTooLong], Codes(result));
        Assert.Equal([12, 14, 25], result.Diagnostics.Select(d => d.Location.Line));
        Assert.Equal(4 + 43, result.Diagnostics[0].Location.Column);
    }

    [Fact]
    public void Animation_file_name_longer_than_its_field_is_reported()
    {
        Single(Check(SlbSample.View(SlbSample.Animation("Spin", SlbSample.Code(), new string('a', 64)))),
            SlbCodes.ValueTooLong);
    }

    [Theory]
    [InlineData(77, false)]
    [InlineData(78, true)]
    public void Value_line_longer_than_its_buffer_is_reported(int content, bool reported)
    {
        string[] view = SlbSample.View(SlbSample.Graphic("One", SlbSample.Code()));
        view[12] = new string(' ', content - 1) + "x";

        SlbCheckResult result = Check(view);

        Assert.Equal(reported ? [SlbCodes.LineTooLong] : [], Codes(result));
    }

    [Fact]
    public void Code_line_that_loses_its_line_feed_is_reported()
    {
        string line = "x = 1;" + new string(' ', 192);
        string[] view = SlbSample.View([], enter: ["   CODE 1", line]);

        SlbDiagnostic diagnostic = Single(Check(view), SlbCodes.LineTooLong);

        Assert.Equal(5, diagnostic.Location.Line);
        Assert.Contains("runs into the next one", diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Very_long_code_line_is_reported()
    {
        string[] view = SlbSample.View([], enter: ["   CODE 1", "x = 1; //" + new string('-', 300)]);

        Assert.Equal(200, Single(Check(view), SlbCodes.LineTooLong).Location.Column);
    }

    [Fact]
    public void Code_zero_has_no_code()
    {
        SlbScriptBlock script = Check(SlbSample.View([])).View!.ViewScripts[0];

        Assert.Equal(SlbScriptKind.Code, script.Kind);
        Assert.Empty(script.Code);
        Assert.Equal("", script.Name);
    }

    [Fact]
    public void Fcode_without_lines_has_no_code()
    {
        SlbCheckResult result = Check(SlbSample.View([], enter: SlbSample.FCode()));

        Assert.Empty(result.Diagnostics);
        Assert.Empty(result.View!.ViewScripts[0].Code);
    }

    [Fact]
    public void Fcode_skips_the_lines_before_fcstart()
    {
        SlbCheckResult result = Check(SlbSample.View([],
            enter: ["   FCODE View Enter", "ignored (", "      FCSTART", "x = 1;", "      FCEND"]));

        Assert.Empty(result.Diagnostics);
        Assert.Equal("x = 1;\r\n"u8.ToArray(), result.View!.ViewScripts[0].Code);
        Assert.Equal("View Enter", result.View.ViewScripts[0].Name);
    }

    [Theory]
    [InlineData("FCSTART")]
    [InlineData("FCEND")]
    public void Fcode_without_its_marker_is_reported(string missing)
    {
        string[] lines = ["   FCODE", "      FCSTART", "x = 1;", "      FCEND"];
        string[] view = SlbSample.View(
            [], enter: [.. lines.Where(l => !l.Contains(missing, StringComparison.Ordinal))]);

        SlbDiagnostic diagnostic = Single(Check(view), SlbCodes.UnterminatedFCode);

        Assert.Contains(missing, diagnostic.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("   CODE -1")]
    [InlineData("   CODE 10001")]
    public void Bad_line_counts_load_no_code(string line)
    {
        SlbCheckResult result = Check(SlbSample.View([], enter: [line]));

        Assert.Equal([SlbCodes.CodeLineCount], Codes(result));
        Assert.Empty(result.View!.ViewScripts[0].Code);
    }

    [Fact]
    public void Code_past_the_end_of_the_file_is_reported()
    {
        string[] view = ["SWEETVIEW", "", "OBJLIST 0", "   CODE 3", "x = 1;"];

        Single(Check(view), SlbCodes.UnexpectedEnd);
    }

    [Fact]
    public void End_of_file_before_a_script_block_is_reported()
    {
        Single(Check(["SWEETVIEW", "", "OBJLIST 0", "   CODE 0"]), SlbCodes.UnexpectedEnd);
    }

    [Fact]
    public void Unknown_script_keyword_stops_the_check()
    {
        string[] view = SlbSample.View([], enter: ["   SCRIPT 1", "nonsense ("]);

        Single(Check(view), SlbCodes.UnknownScriptBlock);
    }

    [Fact]
    public void Long_script_name_is_reported()
    {
        Single(Check(SlbSample.View([], enter: ["   CODE 0 " + new string('n', 40)])), SlbCodes.ValueTooLong);
    }

    [Fact]
    public void Xcode_reads_the_external_file()
    {
        SlbCheckResult result = Check(
            SlbSample.View([], enter: [@"   XCODE test\code.s External"]),
            (SlbSample.Folder + "CODE.S", "x = (1;"u8.ToArray()));

        SlbScriptBlock script = result.View!.ViewScripts[0];
        Assert.Equal(SlbScriptKind.XCode, script.Kind);
        Assert.Equal(@"test\code.s", script.XCodePath);
        Assert.Equal("External", script.Name);
        Assert.Equal("x = (1;"u8.ToArray(), script.Code);
        SlbDiagnostic diagnostic = Single(result, SlbCodes.UnclosedBracket);
        Assert.Equal(new SlbLocation("BUNDLE.000/SCOUNDREL/DATA/FETT/TEST/CODE.S", 1, 5), diagnostic.Location);
    }

    [Fact]
    public void Xcode_missing_file_is_reported()
    {
        Single(Check(SlbSample.View([], enter: [@"   XCODE test\gone.s"])), SlbCodes.FileNotFound);
    }

    [Fact]
    public void Text_data_is_read_up_to_tend()
    {
        SlbCheckResult result = Check(
            SlbSample.View(SlbSample.Text("Words", ["\tIndented", "TENDER words"], SlbSample.Code())));

        Assert.Empty(result.Diagnostics);
        Assert.Equal("\tIndented\r\nTENDER words\r\n"u8.ToArray(), result.View!.Objects[0].TextBlock);
    }

    [Fact]
    public void Text_without_tend_is_reported()
    {
        string[] view = [.. SlbSample.View(SlbSample.Text("Words", ["Hello"], SlbSample.Code(), tend: false))];

        SlbCheckResult result = Check(view);

        Assert.Equal([SlbCodes.UnterminatedText], Codes(result));
    }

    [Fact]
    public void Unexpected_word_of_a_skipped_line_is_a_warning()
    {
        string[] view = SlbSample.View(SlbSample.Graphic("One", SlbSample.Code()));
        view[15] = "\t\t\tPICTURE";

        Assert.Equal(SlbSeverity.Warning, Single(Check(view), SlbCodes.UnexpectedWord).Severity);
    }

    [Fact]
    public void Too_many_child_names_are_reported()
    {
        (string tag, int index, string[] data) = SlbSample.OtherTypes().Single(t => t.Tag == "MPND");
        string[] children = [.. data[..7], "9", .. Enumerable.Range(0, 9).Select(i => "child" + i)];

        SlbCheckResult result = Check(SlbSample.View(SlbSample.Object("Node", tag, index, SlbSample.Code(), children)));

        Assert.Equal([SlbCodes.CountTooLarge], Codes(result));
        Assert.Equal("child8", result.View!.Objects[0].Texts["childNames[8]"]);
    }

    [Fact]
    public void Content_after_the_overlay_line_is_a_warning()
    {
        Assert.Equal(
            SlbSeverity.Warning,
            Single(Check([.. SlbSample.View([]), "", "extra"]), SlbCodes.TrailingContent).Severity);
    }

    [Fact]
    public void Blank_lines_and_an_end_of_file_mark_after_the_overlay_line_are_accepted()
    {
        byte[] view = [.. SlbSample.Bytes([.. SlbSample.View([]), "", "  "]), 0x1A];

        Assert.Empty(CheckBytes(view).Diagnostics);
    }

    [Fact]
    public void Lines_may_end_with_line_feed_alone_and_the_last_without_one()
    {
        byte[] view = [.. SlbSample.Bytes([.. SlbSample.Valid()[..^1], "  "]).Where(b => b != '\r')];

        Assert.Empty(CheckBytes(view[..^1]).Diagnostics);
    }

    [Fact]
    public void Keyed_text_of_a_text_object_and_of_a_literal_is_collected()
    {
        string[] view = SlbSample.View(
            SlbSample.Text("Words", ["/0001VIEW/Hello", "world"], SlbSample.Code("Set(\"/txt_key/{x}\\n\");")));

        SlbCheckResult result = Check(view);

        Assert.Empty(result.Diagnostics);
        Assert.Collection(
            result.KeyedStrings,
            literal =>
            {
                Assert.Equal("TXT_KEY", literal.Key);
                Assert.Equal("{x}\n"u8.ToArray(), literal.Fallback);
                Assert.True(literal.InScript);
                Assert.Equal(16, literal.Location.Line);
            },
            text =>
            {
                Assert.Equal("0001VIEW", text.Key);
                Assert.Equal("Hello\r\nworld\r\n"u8.ToArray(), text.Fallback);
                Assert.False(text.InScript);
            });
    }

    [Fact]
    public void Long_key_is_a_warning()
    {
        string key = new('K', 99);
        string[] view = SlbSample.View(SlbSample.Text("Words", [$"/{key}/text"], SlbSample.Code()));

        Single(Check(view), SlbCodes.KeyTooLong);
    }

    [Fact]
    public void Problems_in_a_script_are_located_in_the_view()
    {
        string[] view = SlbSample.View([], enter: SlbSample.FCode("x = 1;", "y = @;"));

        SlbDiagnostic diagnostic = Single(Check(view), SlbCodes.UnexpectedCharacter);

        Assert.Equal(new SlbLocation("BUNDLE.000/SCOUNDREL/DATA/FETT/TEST/VIEW.SLB", 7, 5), diagnostic.Location);
    }

    [Fact]
    public void Script_file_is_checked_as_one_script()
    {
        BundleFileSet files = Files((SlbSample.Folder + "LIB.S", "/* open"u8.ToArray()));

        SlbCheckResult result = new SlbChecker(files).Check(files.Find(SlbSample.Folder + "LIB.S")!);

        Assert.Null(result.View);
        Single(result, SlbCodes.UnterminatedComment);
    }

    [Fact]
    public void Paths_are_not_looked_up_without_names()
    {
        using var folder = new TempFolder();
        string path = Path.Combine(folder.Path, "view.slb");
        File.WriteAllBytes(path, SlbSample.Bytes(SlbSample.View([],
            enter: ["   CODE 1", "#include \"x.s\""], overlay: @"\SCOUNDREL\ over.slb")));
        var files = new BundleFileSet();
        files.AddPath(path, null);

        SlbCheckResult result = new SlbChecker(files).Check(files.List().Single());

        Assert.Equal([SlbCodes.NotResolved, SlbCodes.NotResolved], Codes(result));
        Assert.All(result.Diagnostics, d => Assert.Equal(SlbSeverity.Warning, d.Severity));
    }

    [Theory]
    [InlineData("x = (1];", 7, "does not close the '('")]
    [InlineData("x = 1);", 6, "has no '(' before it")]
    public void Closing_bracket_without_its_opening_one_is_reported(string code, int column, string message)
    {
        SlbDiagnostic diagnostic = Single(
            Check(SlbSample.View([], enter: SlbSample.Code(code))), SlbCodes.UnexpectedBracket);

        Assert.Equal(column, diagnostic.Location.Column);
        Assert.Contains(message, diagnostic.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Long_key_of_a_literal_is_a_warning()
    {
        string key = new('K', 99);

        Single(Check(SlbSample.View([], enter: SlbSample.Code($"s = \"/{key}/text\";"))), SlbCodes.KeyTooLong);
    }

    [Fact]
    public void File_without_a_root_finds_its_paths_in_the_other_sources()
    {
        using var folder = new TempFolder();
        string path = Path.Combine(folder.Path, "view.slb");
        string[] view = SlbSample.View([], enter: ["   CODE 1", "#include \"test\\\\lib.s\""]);
        File.WriteAllBytes(path, SlbSample.Bytes(view));
        BundleFileSet files = Files((SlbSample.Folder + "LIB.S", "x = (;"u8.ToArray()));
        files.AddPath(path, null);

        SlbCheckResult result = new SlbChecker(files).Check(files.List().Single(f => f.Name is null));

        Single(result, SlbCodes.UnclosedBracket);
        Assert.Equal("BUNDLE.000/SCOUNDREL/DATA/FETT/TEST/LIB.S", result.Diagnostics[0].Location.Path);
    }

    [Theory]
    [InlineData(SlbCodes.LineTooLong, false)]
    [InlineData(SlbCodes.EscapeKept, true)]
    public void Diagnostic_formats_as_a_compiler_line(string code, bool warning)
    {
        var diagnostic = new SlbDiagnostic(
            warning ? SlbSeverity.Warning : SlbSeverity.Error, code, new SlbLocation("a/b.slb", 3, 7), "Text.",
            new SlbLocation("a/c.slb", 2, 1));

        Assert.Equal(
            $"a/b.slb:3:7: {(warning ? "warning" : "error")} {code}: Text. (included from a/c.slb:2:1)",
            diagnostic.ToString());
    }
}
