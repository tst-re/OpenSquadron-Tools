using OpenSquadron.Core.Formats.Slb;

namespace OpenSquadron.Core.Tests.Formats.Slb;

/// <summary>
/// <see cref="SlbViewSet"/>: the ways from one view to another, layers, and views that are missing or not known.
/// </summary>
public class SlbViewSetTests
{
    private const string Folder = SlbSample.Folder;

    private static byte[] View(params string[] enter) =>
        SlbSample.Bytes(SlbSample.View([], enter: SlbSample.FCode(enter)));

    private static SlbViewSet Load(params (string Name, byte[] Data)[] files) =>
        SlbViewSet.Load(SlbCheckerTests.Files(files), [@"test\a.slb"]);

    [Fact]
    public void Views_are_followed_through_calls_fields_and_procedures()
    {
        string[] button = SlbSample.Graphic("Button", SlbSample.Code());
        button[9] = "\t\t\ttest\\";
        button[10] = "\t\t\tc.slb";
        SlbViewSet set = Load(
            (Folder + "A.SLB", View("ViewGoto(\"test\\\\\", \"b.slb\", 0);")),
            (Folder + "B.SLB", SlbSample.Bytes(SlbSample.View(button, enter: SlbSample.FCode(
                "long open(long delay, long file) { ViewGoto(\"test\\\\\", file, 0); }",
                "open(1, \"d.slb\");")))),
            (Folder + "C.SLB", View("ViewGoto(\"test\\\\\", \"a.slb\", 0);")),
            (Folder + "D.SLB", View()),
            (Folder + "OTHER.SLB", View()));

        Assert.Equal(["a.slb", "b.slb", "c.slb", "d.slb"], set.Views.Select(v => v.Name));
        Assert.Empty(set.Missing);
        Assert.Empty(set.Unresolved);
    }

    [Fact]
    public void Layers_belong_to_the_view_and_are_followed_once()
    {
        SlbViewSet set = Load(
            (Folder + "A.SLB", SlbSample.Bytes(SlbSample.View(
                [], underlay: Folder + " under.slb", overlay: Folder + " over.slb"))),
            (Folder + "UNDER.SLB", SlbSample.Bytes(SlbSample.View([], overlay: Folder + " over.slb"))),
            (Folder + "OVER.SLB", SlbSample.Bytes(SlbSample.View(
                [], enter: SlbSample.FCode("ViewGoto(\"test\\\\\", \"b.slb\", 0);"), overlay: Folder + " a.slb"))),
            (Folder + "B.SLB", View()));

        Assert.Equal(["a.slb", "b.slb"], set.Views.Select(v => v.Name));
        Assert.Equal(["under.slb", "over.slb"], set.Views[0].Layers.Select(v => v.Name));
    }

    [Fact]
    public void Missing_views_and_calls_with_computed_names_are_listed()
    {
        SlbViewSet set = Load(
            (Folder + "A.SLB", View(
                "long file;",
                "ViewGoto(\"test\\\\\", \"gone.slb\", 0);",
                "ViewGoto(\"test\\\\\", \"gone.slb\", 1);",
                "ViewGoto(\"test\\\\\", file, 0);")));

        SlbReference missing = Assert.Single(set.Missing);
        Assert.Equal((@"test\gone.slb", 7), (missing.Path, missing.Location.Line));
        Assert.Equal(9, Assert.Single(set.Unresolved).Line);
    }

    [Fact]
    public void A_missing_start_view_is_listed()
    {
        SlbViewSet set = Load((Folder + "B.SLB", View()));

        Assert.Empty(set.Views);
        Assert.Equal(@"test\a.slb", Assert.Single(set.Missing).Path);
    }

    [Fact]
    public void A_public_procedure_is_followed_from_the_calls_of_other_views()
    {
        SlbViewSet set = Load(
            (Folder + "A.SLB", View(
                "public long open(long path, long file) { ViewGoto(path, file, 0); }",
                "open(\"test\\\\\", \"b.slb\");")),
            (Folder + "B.SLB", View("open(\"test\\\\\", \"c.slb\");")),
            (Folder + "C.SLB", View("open(\"test\\\\\", \"d.slb\");")),
            (Folder + "D.SLB", View()));

        Assert.Equal(["a.slb", "b.slb", "c.slb", "d.slb"], set.Views.Select(v => v.Name));
        Assert.Empty(set.Unresolved);
    }

    [Theory]
    [InlineData("file = \"b.slb\";")]
    [InlineData("(file)++;")]
    [InlineData("change(&file);")]
    [InlineData("long file = 1;")]
    public void A_parameter_that_the_procedure_changes_is_not_followed(string change)
    {
        SlbViewSet set = Load(
            (Folder + "A.SLB", View(
                "long open(long file) { " + change,
                "ViewGoto(\"test\\\\\", file, 0); }",
                "open(\"c.slb\");")),
            (Folder + "C.SLB", View()));

        Assert.Equal("a.slb", Assert.Single(set.Views).Name);
        Assert.Equal(7, Assert.Single(set.Unresolved).Line);
    }
}
