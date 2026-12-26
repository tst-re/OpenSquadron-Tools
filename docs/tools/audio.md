# audio

`osq audio` lists the samples, sound effects, songs and speech recordings of the game and exports them as WAV files, for
modders and developers.

Project: `src/OpenSquadron.Cli/` (commands), `src/OpenSquadron.Core/Audio/` (sound library, WAV writer, song table),
`src/OpenSquadron.Core/Formats/Snd/` and `Formats/Speech/` (readers), `src/OpenSquadron.Core/Interop/` (native
library).

## Usage

```powershell
osq audio list <source> [--kind samples|effects|songs|speech]
osq audio export <source> <out-folder> [--kind samples|effects|songs|speech] [--entry <id or name>]
                 [--seconds <n>]
```

`<source>` is one of:

- the game folder, or a folder with `DATA.HDR` and `DATA.DAT`;
- a folder unpacked by [`osq dat unpack`](dat.md). The sound files are found by their names at any depth; a name that
  occurs twice is an error.

`<out-folder>` must be empty or missing.

| Option | Meaning | Default |
|--------|---------|---------|
| `--kind` | Only this kind of sound. | every kind the source holds |
| `--entry` | Export only this one: the id of a sample or effect, the name or id of a song, or the index of a recording. Needs `--kind`. | all |
| `--seconds` | Stop effects that still play after this time, 1 to 600 seconds. Not with another `--kind`. | 10 |

The exit code is 0 on success, 1 on an error (message on standard error) and 2 for wrong arguments (the errors and the
usage on standard error). `--help` (or `-h`) after the command prints its usage.

Export everything, then one effect, one song and one recording:

```powershell
osq audio export C:\Game C:\Work\audio
osq audio export C:\Game C:\Work\effect --kind effects --entry 7 --seconds 20
osq audio export C:\Game C:\Work\title --kind songs --entry title
osq audio export C:\Game C:\Work\line --kind speech --entry 1
```

### list

| Kind | Shows |
|------|-------|
| Samples | Id, rate in Hz, root key, length in seconds, and the first and last value of the loop with the number of values |
| Effects | Id, the macro or layer it plays, voice priority, default volume and pan, key |
| Songs | Name, id, id of the song group, size of the file |
| Speech | Index, rate in Hz, length in seconds |

The length of an effect or a song is known only after it was rendered, so `export` prints it and `list` does not. The
files hold no names of effects.

### export

```text
<out-folder>/samples/sample_<id>.wav
             effects/effect_<id>.wav
             songs/<name>.wav
             speech/speech_<index>.wav
```

Effects, songs and speech need `osqaudio.dll`, the sound library of OpenSquadron. The build copies it beside `osq` when
it finds a Release build of OpenSquadron (see [Requirements](../../README.md#requirements)). Without it `export` stops
before it writes a file; `list` and `export --kind samples` work.

An export of the whole game takes about 530 MB, most of it for the songs.

## Inputs and outputs

| Reads | Writes |
|-------|--------|
| [SND](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/snd.md), [SNG](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/sng.md), [Speech](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/speech.md), [DAT/HDR](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/dat-hdr.md) | WAV, 16-bit PCM |

| Kind | Rate | Channels | Content |
|------|------|----------|---------|
| Samples | that of the sample | mono | The values as stored: the raw material of instruments and effects, without the macros that play them. The `smpl` chunk holds the root key and, if there is one, the loop. |
| Effects | 22050 Hz, as the game | stereo | The effect with the volume and pan of its record, up to its end or to the time limit, then the decay. |
| Songs | 22050 Hz, as the game | stereo | One pass up to the point where the song would loop, then the decay of the last notes. |
| Speech | 22050 Hz | mono | The whole recording. |

- **Length of an effect.** Many effects play until the game stops them: 59 of 147. The library cannot tell them from
  long ones, so `export` stops an effect after `--seconds`, as the game does, and marks it with `stopped` in its output.
  The effects of the game that end on their own take less than 10 seconds. An effect that already decays at the limit,
  or still decays 5 seconds after the stop, is faded out at once.
- **End of an effect.** Silence at the end is left out, also when the effect was stopped. When a small offset remains,
  one more block, about 20 ms, brings it to 0; the sound itself is not changed.
- **Channels of an effect.** Most effects play in the center. Both channels then hold the same sound, the left one 1.6 %
  lower. The files are stereo all the same, because an effect can play a layer with sounds on both sides.
- **Effects with the same id.** The last record counts, as in the game. The others are named and skipped.
- **End of a song.** The last block, about 20 ms, is faded out, because a small offset can remain when the last voice
  ends.
- **Start of a recording.** The library fills its buffer before a recording sounds: 3 blocks of silence at 8000 Hz, 6 at
  16000 Hz. They are not part of the recording and are left out. Silence at the start of the recording itself stays.
- **Channel of a recording.** The game plays speech in the center. Both channels then hold the same sound, the left one
  1.6 % lower, so the file holds the right one.
- **Volume.** Songs play at full volume. The music volume of the game is 110 of 127 at first, so loud passages of some
  songs are clipped more often here than in the game with that setting. The mixer clips in both.
- **Songs without an id.** A song file does not name its id. The tool knows the names of the game's songs
  (`SongTable`); a file with another name, or one whose id is not in `proj_SND`, is listed with the reason and skipped.

### Validation

A damaged file stops the command with the name of the file and the problem. The sample directory is checked by the rules
of the [SND format](https://github.com/tst-re/OpenSquadron/blob/main/docs/formats/snd.md#checks), and an unknown format
or a rate of 0 is an error too. So is an effect table that does not fit in `proj_SND`. An effect whose macro or layer is
missing stops the export with its id. The library checks all files again before it plays them. A song that plays for
more than 30 minutes is an error.

## Engine code or C#

| Component | Implementation | Reason |
|-----------|----------------|--------|
| Effects, songs, decoding of speech | `osqaudio.dll` (`OpenSquadron.Core.Audio.AudioEngine`) | The sequencer, synthesizer, mixer and codec are large and hard to repeat. It is the sound library the game links. |
| Samples | C# (`Formats.Snd.SndSampleBank`) | Plain PCM; the library has no function that returns a sample. |
| Song records, effect table, table of recordings | C# (`Formats.Snd.SndProject`, `Formats.Speech.SpeechBank`) | A few fields. `list` works without the library. |
| WAV writer | C# (`Audio.WavWriter`) | The game never writes WAV files. |

`AudioEngine` gives the sound block by block. One can be open in a process at a time.

The tests compare the reader of the samples with the check of the library on the same files, valid and damaged, and the
exported values with the blocks of the library. The data-level test exports every sound of the player's game, so the
library plays every effect, song and recording with the ids, rates and lengths the C# readers gave. Tests that need
`osqaudio.dll` are skipped without it.

## Limitations

- Effects play with the volume and pan of their record, not at a place in the level: no distance and no Doppler shift.
- One pass of a song, without a choice of the number of passes, the rate or the volume.
- No import of WAV files and no export of the notes.

## See also

- [osqaudio](https://github.com/tst-re/OpenSquadron/blob/main/docs/api/osqaudio.md): the library and its interface.
- [snd](https://github.com/tst-re/OpenSquadron/blob/main/docs/architecture/engine/snd.md): how it works.
- [dat](dat.md): the archive that holds the sound files.
- [Glossary](https://github.com/tst-re/OpenSquadron/blob/main/docs/glossary.md)
