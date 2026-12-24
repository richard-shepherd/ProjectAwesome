# Track analysis: I Feel Love

Donna Summer, 1977. File: `D:\music\ProjectAwesome\I Feel Love.mp3` (outside the repo, 6:12, 128 kbps). Measured 2026-12-23 with a throwaway script, including automatic separation of the voice. Claude cannot hear the track, but the user has confirmed that the timeline is correct. Times are approximate, to about a second.

## Beat

Steady at about 125.1 beats per minute from start to finish, with no drift found. Beats fitted an even grid to within 26 ms. A beat is about 0.48 s, and 32 beats about 15.3 s.

## Sections

| Time | What was measured | Section |
|---|---|---|
| 0:00-0:15 | Near silence, then a fade-in | Lead-in |
| 0:15-0:50 | Full rhythm, almost no voice (a faint trace at 0:28) | Introduction |
| 0:50-1:30 | Voice in three phrases of about 10 s: 0:50, 1:05, 1:20 | Verse 1 |
| 1:35-1:54 | Longer voice passage, brighter sound | Chorus 1 |
| 1:54-2:06 | No voice | Break |
| 2:06-2:47 | Three phrases: 2:06, 2:22, 2:37 | Verse 2 |
| 2:51-3:17 | Longer voice passage, brighter sound | Chorus 2 |
| 3:17-4:13 | No voice. High sounds fall away in steps from 3:14 to 3:21 and return at about 3:42 | Long instrumental, stripped back at first |
| 4:13-4:56 | Three phrases: 4:13, 4:31, 4:46 | Verse 3 |
| 5:01-5:28 | Longer voice passage, brighter sound | Chorus 3 |
| 5:27-5:50 | Voice goes, high sounds fall away again | Stripped-back ending |
| 5:50-6:00 | Fade, then silence to 6:12 | Fade-out |

## The words "I feel love"

Measured 2026-12-24, for the burst (decision 60). At the start of each chorus, each word takes one beat:

| | "I" | "feel" | "love" |
|---|---|---|---|
| Chorus 1 | 94.80 | 95.28 | **95.76** |
| Chorus 2 | 171.52 | 172.00 | **172.48** |
| Chorus 3 | 300.99 | 301.47 | **301.95** |

These are the beats. The voice dips for the "l" there, and opens into the vowel within about 0.1 s. The user has tried the burst on them, and says it lands on the right beat.

## The return at 3:42

Measured 2026-12-24, on each beat. The high sounds come back all at once on the beat at **222.35 s**: from about -51 to -37 dB between 4 and 9 kHz, and from -78 to -44 dB above that. It is the sharpest change in the song. The flowers surge there. The user has not yet confirmed it by ear.

The high sounds fade out gradually from about 3:14, and are gone by 201.3 s. They fade again from 5:24, so neither has one exact moment.

## What it suggests (Claude's view, not agreed)

When the petals and lasers change over is now agreed in decision 51 ([decisions.md](../decisions.md)): a few big changes, and not one with each phrase as suggested here.

- Verse phrases start about every 15 to 16 s, with gaps of about 5 s. Petals could gather with each phrase and loosen into laser lines in each gap.
- The choruses suit the fullest petals. The 3:17-4:13 instrumental suits lasers alone: sparse at first, then filling the room at 3:42, the clearest single change within the track.
- Skip the near silence at each end when playing.
- Measured again in Unity: the sound grows from about 0:16 and reaches full strength at about 0:19. If the introduction seems to light up too soon, its start (15.0 s) could move later.

## Used by the app

`unity/Assets/StreamingAssets/tracks/i-feel-love.json` holds the tempo (125.129), the time of one beat (0.337 s) and the sections. Its colours and intensities are Claude's guesses. Each section has the figure's colour (`hue`), the avatar's (`avatarHue`), and the step from there to the avatar's second colour (`avatarAccent`). `petalHue` and `petalAccent` are the same for the petals, which wear the colours of what they are about to become (decision 56). `petalPale` runs from 0 for full colour to 1 for pale, with a second colour that is nearly white. They may only change at a section where few petals are about: here, at the start of verse 2, the instrumental and verse 3. When choosing colours, keep the figure far from both the avatar and the petals, during the blend between sections too. Tests check this. `petals` lists when the avatar changes: from the time `at`, over `over` seconds (0 leaves the pace to the person), towards `body` (how much of the avatar is petals) and `air` (the share of the other petals drifting about the room). `burst` is when the laser figure bursts into petals. The avatar hurries, if it must, to be whole by then. The quick changes to petals start about 5.5 s before it. `scenes` says what else the room offers from each time on: `figure` (the laser figure), `paint`, `garden` (whether planted flowers stay), `fireworks`, `beams`, `stars`, `flies` and `dancers`, each from 0 to 1, and 0 when left out except for `figure`. `moments` are exact times when something happens at once: `seed` (flowers come up by themselves), `surge` and `erupt`. To take something out of the song, remove its name from `scenes`. The second track added more things that `scenes` and `moments` can hold: see [the-vengeful-one.md](the-vengeful-one.md). If this file and that one disagree, the JSON is what plays.

## Method, for later tracks

What was learnt from the second track is under Method in [the-vengeful-one.md](the-vengeful-one.md).

**Look for the key beats as well as the sections (decision 61).** These are the few exact moments that a big change should land on. The start of a section is not precise enough: here, "love" comes about a second after the chorus begins, and that second made a lot of difference. For each big change:

1. List what could be the key moment: the main word of the title or chorus, the first beat after a build-up or a silence, or where the drums, bass or a new sound come in. (This list is Claude's suggestion. Only the word has been tried.)
2. Measure it to within about 0.05 s, and compare it with the nearest beat. If they agree, use the beat.
3. Ask the user which moment matters, and to confirm the timing by ear, because Claude cannot hear the song.
4. Put it in the track file as an exact time, and start whatever leads up to it early enough to be finished by then.

The script was not kept. It ran in a temporary Python 3.10 environment with `librosa`, `demucs` and CPU `torch`:

- Beats: `librosa` beat tracking, then a straight line fitted through the beat times for an exact tempo and offset.
- Voice: `demucs` (model `htdemucs`, about two and a half minutes for this track), then the loudness of the voice part every 0.1 s, counted as present above about -26 dB, joining gaps under 2 s.
- Words: `demucs` on each chorus alone, about a minute and a half for all three side by side, then the loudness, pitch and brightness of the voice every 40 ms, read by eye. "I" is bright and high, "f" is a short gap, "ee" is dull (little between 900 and 2,000 Hz), and "o" is full there. Speech recognition (`faster-whisper`) was unsure of long sung notes, and up to several seconds out.
- Sections: loudness in four frequency bands every 5 s, and the biggest changes above 4 kHz.
- Sudden returns: loudness in five bands on every beat, which shows the exact beat. It needs only `numpy` and `miniaudio`, and takes a few seconds.
