namespace OpenSquadron.Core.Audio;

/// <summary>
/// The song ids of the game's song files. A file <c>&lt;name&gt;_SNG</c> does not hold its id; the game has this table
/// (<c>audio_Themes_5F4E50</c> in <c>src/libs/roguepc/main/audio/src/audio.c</c>).
/// </summary>
/// <remarks>
/// <c>c2l5_spc01</c> is not in the table of the game. Song record 29 has no file there and follows the one of the same
/// level, so it is taken as the record of that file.
/// </remarks>
public static class SongTable
{
    private static readonly Dictionary<string, int> Ids = new(StringComparer.OrdinalIgnoreCase)
    {
        ["logo1"] = 0,
        ["roguetitle"] = 1,
        ["title"] = 2,
        ["hangar1"] = 3,
        ["hangar2"] = 4,
        ["hangar3"] = 5,
        ["c1l1_theme"] = 6,
        ["c1l1_spc01"] = 7,
        ["c1l1_spc02"] = 8,
        ["c1l1_prob1"] = 9,
        ["c1l1_prob2"] = 10,
        ["c1l2_theme"] = 11,
        ["c1l2_spc01"] = 12,
        ["c1l3_theme"] = 13,
        ["c1l3_spc01"] = 14,
        ["c1l4_theme"] = 15,
        ["c1l4_spc01"] = 16,
        ["c1l5_theme"] = 17,
        ["c1l5_spc01"] = 18,
        ["c1l5_act01"] = 19,
        ["c1l5_act02"] = 20,
        ["c2l1_theme"] = 21,
        ["c2l1_spc01"] = 22,
        ["c2l2_theme"] = 24,
        ["c2l2_spc01"] = 25,
        ["c2l3_theme"] = 26,
        ["c2l3_spc01"] = 27,
        ["c2l5_theme"] = 28,
        ["c2l5_spc01"] = 29,
        ["c3l1_theme"] = 30,
        ["c3l2_theme"] = 31,
        ["c3l4_theme"] = 32,
        ["c3l4_spc01"] = 33,
        ["c3l5_theme"] = 34,
        ["c3l5_spc01"] = 35,
        ["c4l1_theme"] = 36,
        ["c5l1_start"] = 37,
        ["c5l1_1"] = 38,
        ["c5l1_2"] = 39,
        ["c5l1_3"] = 40,
        ["c5l2_theme"] = 41,
        ["c5l2_spc01"] = 42,
        ["c5l3_theme"] = 43,
        ["silent01"] = 44,
        ["silent02"] = 45,
        ["action01"] = 46,
        ["action01b"] = 47,
        ["action02"] = 48,
        ["action04"] = 49,
        ["action05"] = 50,
        ["action06"] = 51,
        ["action07"] = 52,
        ["jingle01"] = 53,
        ["jingle02"] = 54,
        ["jingle03"] = 55,
        ["jingle04"] = 56,
        ["jingle05"] = 57,
        ["jingle06"] = 58,
        ["jingle07"] = 59,
        ["jingle08"] = 60,
        ["c1l1_cut1"] = 61,
        ["c1l2_cut1"] = 62,
        ["c1l3_cut1"] = 63,
        ["c1l4_cut1"] = 64,
        ["c1l5_cut1"] = 65,
        ["c2l1_cut1"] = 66,
        ["c2l2_cut1"] = 67,
        ["c2l3_cut1"] = 68,
        ["c2l5_cut1"] = 69,
        ["c2l6_cut1"] = 70,
        ["c3l1_cut1"] = 71,
        ["c3l2_cut1"] = 72,
        ["c3l3_cut1"] = 73,
        ["c3l4_cut1"] = 74,
        ["c3l5_cut1"] = 75,
        ["c4l1_cut1"] = 76,
        ["c5l1_cut1"] = 77,
        ["c5l2_cut1"] = 78,
        ["c5l3_cut1"] = 79,
        ["extr_cut1"] = 80,
        ["cut_seq1"] = 81,
        ["cut_seq2"] = 82,
        ["cut_seq3"] = 83,
        ["cut_seq4"] = 84,
        ["cut_seq5"] = 85,
        ["cut_seq6"] = 86,
        ["cut_seq7"] = 87,
        ["cut_seq8"] = 88,
        ["cut_jing1"] = 89,
        ["cut_jing2"] = 90,
        ["kasan1"] = 91,
        ["roguetheme"] = 92,
        ["outro"] = 93,
        ["credits"] = 94,
        ["imperial"] = 95,
        ["addtl"] = 96,
        ["empty"] = 97,
    };

    /// <summary>
    /// Gets the names of the songs with their ids.
    /// </summary>
    public static IReadOnlyDictionary<string, int> Songs => Ids;

    /// <summary>
    /// Finds the id of a song.
    /// </summary>
    /// <param name="name">Name of the song file without <c>_SNG</c>, for example <c>title</c>; case is
    /// ignored.</param>
    /// <returns>The id, or <see langword="null"/> when the game has no song with this name.</returns>
    public static int? FindId(string name) => Ids.TryGetValue(name, out int id) ? id : null;
}
