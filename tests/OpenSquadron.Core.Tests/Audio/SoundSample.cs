using System.Buffers.Binary;

namespace OpenSquadron.Core.Tests.Audio;

/// <summary>
/// Synthetic sound files: song group 1 with one sample, song 2 (the id of <c>title</c>), effect group 36 with
/// four effects, and a speech bank with a recording of each rate. They follow the examples of the format documents.
/// </summary>
internal static class SoundSample
{
    /// <summary>
    /// Id of the song group.
    /// </summary>
    public const int GroupId = 1;

    /// <summary>
    /// Id of the song, that of the file <c>title_SNG</c>.
    /// </summary>
    public const int SongId = 2;

    /// <summary>
    /// Id of the effect group.
    /// </summary>
    public const int EffectGroupId = 36;

    /// <summary>
    /// Id of an effect that plays for 100 ms and ends on its own.
    /// </summary>
    public const int ShortEffect = 1;

    /// <summary>
    /// Id of an effect that plays until its key-off.
    /// </summary>
    public const int HeldEffect = 2;

    /// <summary>
    /// Id of an effect that ends at once but whose sample sounds on, so it decays without an end.
    /// </summary>
    public const int DecayingEffect = 3;

    /// <summary>
    /// Id of an effect that plays until its key-off and then decays without an end.
    /// </summary>
    public const int EndlessEffect = 4;

    /// <summary>
    /// Offset of the effect table in <see cref="Project"/>.
    /// </summary>
    public const int EffectTableOffset = 0x104;

    /// <summary>
    /// Number of codec frames of recording 0, at 8000 Hz.
    /// </summary>
    public const int Frames8000 = 20;

    /// <summary>
    /// Number of codec frames of recording 1, at 16000 Hz.
    /// </summary>
    public const int Frames16000 = 40;

    /// <summary>
    /// Builds <c>proj_SND</c>.
    /// </summary>
    public static byte[] Project()
    {
        var file = new List<byte>();
        Put(file, 0xD4);
        Put16(file, GroupId, 0);
        Put(file, 0x20, 0x24, 0x28, 0x28, 0x28, 0x2C, 0x3C, 0x44);
        Put16(file, 1, 0xFFFF, 1, 0xFFFF, 0xFFFF, 0xFFFF); // macros, samples, the empty lists
        file.AddRange([1, 0, 10, 16, 0xFF, 0, 0, 0]); // object 1 for program key 0
        Put(file, uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue);
        Put16(file, SongId, 0);
        for (int channel = 0; channel < 16; ++channel)
        {
            file.AddRange([0, 127, 64, 0, 0, 0, 0, 0]);
        }

        Put(file, uint.MaxValue);

        // The effect group; its record is 32 bytes long. The effects are stored by falling id, as in the game.
        Put(file, 0x64);
        Put16(file, EffectGroupId, 1);
        Put(file, 0x18, 0x24, 0x20, 0x20, 0x20, 0x28);
        Put16(file, 1, 2, 3, 4, 0xFFFF, 0xFFFF, 1, 0xFFFF); // macros, samples
        Put16(file, 4, 0);
        PutEffect(file, EndlessEffect, 4);
        PutEffect(file, DecayingEffect, 3);
        PutEffect(file, HeldEffect, 1);
        PutEffect(file, ShortEffect, 2);
        Put(file, uint.MaxValue);
        return [.. file];
    }

    /// <summary>
    /// Builds <c>pool_SND</c>: a macro that plays the sample until the key-off, one that plays it for 100 ms, and two
    /// that end without a release of the sample, at once and at the key-off.
    /// </summary>
    public static byte[] Pool()
    {
        var file = new List<byte>();
        Put(file, 0x10, 0x9C, 0x9C, 0x9C);
        ReadOnlySpan<byte> start = [0x10, 1, 0, 0, 0, 0, 0, 0];
        ReadOnlySpan<byte> waitForKeyOff = [7, 1, 0, 0, 0, 0, 0xFF, 0xFF];
        ReadOnlySpan<byte> wait100Ms = [7, 0, 0, 0, 0, 0, 100, 0];
        ReadOnlySpan<byte> release = [0x12, 0, 0, 0, 0, 0, 0, 0];
        ReadOnlySpan<byte> end = new byte[8];
        Put(file, 40, 1);
        file.AddRange([.. start, .. waitForKeyOff, .. release, .. end]);
        Put(file, 40, 2);
        file.AddRange([.. start, .. wait100Ms, .. release, .. end]);
        Put(file, 24, 3);
        file.AddRange([.. start, .. end]);
        Put(file, 32, 4);
        file.AddRange([.. start, .. waitForKeyOff, .. end]);
        Put(file, uint.MaxValue, uint.MaxValue);
        return [.. file];
    }

    /// <summary>
    /// Builds <c>sdir_SND</c>: sample 1, 100 values at 22050 Hz with a loop over all of them.
    /// </summary>
    public static byte[] Directory() => Directory(0, 22050, 60, 100, 0, 100);

    /// <summary>
    /// Builds <c>sdir_SND</c> with one sample.
    /// </summary>
    public static byte[] Directory(uint offset, uint rate, uint key, uint count, uint loopStart, uint loopLength)
    {
        var file = new List<byte>();
        Put(file, 1, offset, (key << 24) | rate, count, loopStart, loopLength, uint.MaxValue);
        return [.. file];
    }

    /// <summary>
    /// Builds <c>samp_SND</c>: a triangle wave and the 3 values after the loop.
    /// </summary>
    public static byte[] Data()
    {
        var file = new List<byte>();
        for (int i = 0; i < 103; ++i)
        {
            Put16(file, (ushort)Value(i));
        }

        return [.. file];
    }

    /// <summary>
    /// Gets a value of the sample.
    /// </summary>
    public static short Value(int index)
    {
        int phase = index % 100;
        return (short)(((phase < 50 ? phase : 100 - phase) * 600) - 15000);
    }

    /// <summary>
    /// Builds a song: 2 notes of half a beat, the first beat at 120 per minute, the second at 60, then a
    /// loop.
    /// </summary>
    public static byte[] Song()
    {
        var file = new List<byte>();
        Put(file, 0x30, 0x194, 0x130, 0x198, 120, 0);
        file.AddRange([0, 0, 0, 0, 0, 0x7F, 0, 0, 0, 0, 0, 0]);
        file.AddRange([0, 3, 0, 0, 0xFF, 0, 0, 0, 0xFE, 0xFF, 0, 0]);
        Put(file, 0x18);
        file.AddRange(new byte[63 * 4]);
        file.Add(0);
        file.AddRange(Enumerable.Repeat((byte)0xFF, 63));
        Put(file, 8, 0, 0);
        file.AddRange([0, 0, 0, 0, 0xC0, 0, 0x3C, 0x64]);
        file.AddRange([0x80, 1, 0, 0, 0xC0, 0, 0x40, 0x64]);
        file.AddRange([0, 3, 0, 0, 0, 0, 0xFF, 0xFF]);
        Put(file, 0x170, 0, 120, 384, 60, uint.MaxValue);
        return [.. file];
    }

    /// <summary>
    /// Builds <c>speech</c>: two recordings that sound from their first codec frame on.
    /// </summary>
    public static byte[] Speech()
    {
        byte[] first = Stream(Frames8000, 8000);
        byte[] second = Stream(Frames16000, 16000);
        var file = new byte[12];
        BinaryPrimitives.WriteUInt32BigEndian(file, 2);
        BinaryPrimitives.WriteUInt32BigEndian(file.AsSpan(4), 12);
        BinaryPrimitives.WriteUInt32BigEndian(file.AsSpan(8), (1u << 24) | (uint)(12 + first.Length));
        return [.. file, .. first, .. second];
    }

    private static byte[] Stream(int frames, int rate)
    {
        int words = 3 + ((8 + (frames * 260) + 31) / 32);
        var stream = new byte[4 * words];
        "MORT"u8.CopyTo(stream);
        BinaryPrimitives.WriteUInt16BigEndian(stream.AsSpan(4), (ushort)frames);
        BinaryPrimitives.WriteUInt16BigEndian(stream.AsSpan(6), (ushort)rate);
        BinaryPrimitives.WriteUInt32BigEndian(stream.AsSpan(8), (uint)words);

        // Any bits are a sound; a fixed sequence gives the same one in every run.
        uint bits = 1;
        for (int i = 3; i < words; ++i)
        {
            bits = (bits * 1664525) + 1013904223;
            BinaryPrimitives.WriteUInt32BigEndian(stream.AsSpan(4 * i), bits);
        }

        // One run of coded frames: the first bit 0, then the number of frames - 1 in 7 bits.
        stream[15] = (byte)((frames - 1) << 1);
        return stream;
    }

    private static void PutEffect(List<byte> file, ushort id, ushort macro)
    {
        Put16(file, id, macro);
        file.AddRange([8, 50, 127, 64, 60, 0, 0, 0]); // voices, priority, volume, pan, key
    }

    private static void Put(List<byte> file, params ReadOnlySpan<uint> values)
    {
        foreach (uint value in values)
        {
            Put16(file, (ushort)value, (ushort)(value >> 16));
        }
    }

    private static void Put16(List<byte> file, params ReadOnlySpan<ushort> values)
    {
        foreach (ushort value in values)
        {
            file.Add((byte)value);
            file.Add((byte)(value >> 8));
        }
    }
}
