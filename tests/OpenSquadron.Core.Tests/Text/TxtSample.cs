using OpenSquadron.Core.Formats.DatHdr;
using OpenSquadron.Core.Formats.Txt;
using OpenSquadron.Core.Tests.Formats.Txt;
using OpenSquadron.Core.Text;

namespace OpenSquadron.Core.Tests.Text;

/// <summary>
/// Three synthetic TXT tables shaped like the game's: five languages, keys in the first, a key used twice with the
/// same text and one used with two texts, a control character, and a SAY table.
/// </summary>
internal static class TxtSample
{
    public static byte[] Front() => new TxtBuilder { Leftover = [0, 0] }
        .Add(@"\LEVEL_ONE\Ambush at dawn", "\\PRESS_BUTTON\\PRESS \u0001 TO START", "no key")
        .Add("Hinterhalt", "DRÜCKE \u0001", "ohne")
        .Add("Embuscade", "APPUYEZ SUR \u0001", "sans")
        .Add("Imboscata", "PREMI \u0001", "senza")
        .Add("Emboscada", "PULSA \u0001", "sin")
        .Build();

    public static byte[] Game() => new TxtBuilder { Leftover = [(byte)'T', (byte)'_'] }
        .Add(@"\LEVEL_ONE\Ambush at dawn", @"\BRIEF\Fly to the base.")
        .Add("Hinterhalt", "Fliegt zur Basis.")
        .Add("Embuscade", "Allez à la base.")
        .Add("Imboscata", "Volate alla base.")
        .Add("Emboscada", "Id a la base.")
        .Build();

    public static byte[] Voice() => new TxtBuilder { IsSay = true, SayPad = 0x9C, Leftover = [0xCF] }
        .Add(@"\PILOT01\Hold your course", @"\BRIEF\Another briefing")
        .Add("Kurs halten", "Noch ein Briefing")
        .Add("Gardez le cap", "Un autre briefing")
        .Add("Mantieni la rotta", "Un altro briefing")
        .Add("Mant\u00E9n el rumbo", "Otro informe")
        .Build();

    public static List<TxtResource> Resources() =>
    [
        new("front_TXT", TextTable.Read(Front(), isSay: false, "front_TXT")),
        new("game_TXT", TextTable.Read(Game(), isSay: false, "game_TXT")),
        new("voice_TXT", TextTable.Read(Voice(), isSay: true, "voice_TXT")),
    ];

    /// <summary>
    /// A <c>DATA.DAT</c> package <c>data</c> with the three tables and one other resource.
    /// </summary>
    public static DatPackage Package()
    {
        var package = new DatPackage { Name = TxtResource.PackageName };
        package.Entries.Add(new DatNode { Name = "other", Flags = DatEntryAttributes.Unknown02, Data = [1, 2, 3] });
        package.Entries.Add(new DatNode { Name = "front_TXT", Data = Front() });
        package.Entries.Add(new DatNode { Name = "game_TXT", Data = Game() });
        package.Entries.Add(new DatNode { Name = "voice_TXT", Data = Voice() });
        return package;
    }
}
