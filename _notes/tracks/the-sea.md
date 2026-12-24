# Track analysis: The Sea

File: `D:\music\ProjectAwesome\The Sea.mp3` (outside the repo, 5:46, 128 kbps). The user's theme for it: **a day at the beach**, much more mellow than the other two. Measured 2026-12-24. Claude cannot hear the track, and **the user has not yet confirmed any of these times by ear**. (He has tried the song in the app: the weakest of the three, "though with some good bits". He did not mention the timing.)

## Beat

74.991 beats per minute from start to finish, with the first beat at 0.644 s. A beat is 0.800 s and a bar is 3.2 s. The snare is on the second and fourth beats, and every big change is on the first beat of a bar.

## Sections

| Beat | Time | What was measured | Section |
|---|---|---|---|
| 0 | 0:00.6 | Bass and keys | Introduction |
| 32 | 0:26.25 | Voice, with no drums | Verse 1 |
| 64 | 0:51.85 | **Drums come in** | Chorus 1 |
| 96 | 1:17.45 | Strings, no voice | Strings 1 |
| 104 | 1:23.85 | Drums drop to quiet percussion. Voice | Verse 2 |
| 136 | 1:49.46 | **Full drums return** | Chorus 2 |
| 168 | 2:15.06 | Strings, no voice. The fullest part so far | Strings 2 |
| 200 | 2:40.66 | **Drums stop** | Calm |
| 216 | 2:53.46 | Voice, with no drums | Verse 3 |
| 232 | 3:06.27 | Light percussion joins | Verse 3 |
| 248 | 3:19.07 | **Full drums return** | Chorus 3, the longest |
| 312 | 4:10.27 | Improvised voice over the full band | Instrumental |
| 344 | 4:35.88 | Bass and strings leave | Drums and guitar |
| 408 | 5:27.08 | Last beat, then a fade until about 5:40 | Ending |

## Key moments for transformations (decision 61)

1. **The word "sea"**, this song's "love". It is sung eight times, always at the same place in the choruses. The "s" starts just after a beat, and the vowel opens exactly on the half beat: 0:57.85 and 1:10.65, 1:55.46 and 2:08.26, 3:25.07, 3:37.87, 3:50.67 and 4:03.47.
2. **The drums coming in**: 0:51.85, 1:49.46 and 3:19.07. Each is 6 s before a "sea", so there is time for something to build up and then break.
3. **2:40.66**, where the drums stop.
4. **1:23.85 and 4:35.88**, where the music thins out.

## What the app does with it (Claude's choice; the user has tried it, and says it needs work)

One day, from before dawn to night. The sun crosses the sky as the song goes on.

| Time | What happens |
|---|---|
| 0:00 | The beach before dawn, with the tide out. The avatar is of light |
| 0:13.4 | Sunrise. The avatar turns to sand, from the feet up. Gulls |
| 0:26 | Verse 1: sand blows after the hands |
| 0:51.85 | The water rises against the walls, and the hands lift it |
| 0:57.85 | On "sea", a great wave breaks and the person is under water. The avatar turns to water. Fish, bubbles and shafts of light |
| 1:23.85 | Verse 2: back up, chest high in the water, at midday |
| 1:49.46 | A wave forms, with the avatar on a surfboard |
| 1:55.46 | On "sea", it curls right over. The ride lasts until the drums stop |
| 2:40.66 | The wave falls away. Calm water and golden light |
| 2:53 | Verse 3: sunset, with the avatar of sand |
| 3:19.07 | Dusk. The water rises |
| 3:25.07 | On "sea", the wave breaks again. Under water by night, where everything that is stirred glows |
| 4:10 | Surfing by night, on a glowing wave |
| 4:35.88 | Calm water under the moon and stars |
| 5:01.5 | The beach by night. The avatar of sand, with fireflies |
| 5:27 | The sand crumbles away as the music fades |

Each of the other times "sea" is sung, and at the changes between, there is a smaller splash. The laser figure and the petals are not used.

`unity/Assets/StreamingAssets/tracks/the-sea.json` is what plays. It has the same format as the others (see [i-feel-love.md](i-feel-love.md) and [the-vengeful-one.md](the-vengeful-one.md)), with these additions:

- In `sections`: `hour`, the time of day, which passes evenly from one section to the next.
- In `scenes`: `sea`, `tide` (0 is out, 0.6 is about chest high, 1 is over the ceiling), `fish`, `gulls`, `surf`, `motes` (drifting sand), and `sand` and `water` (the avatar).
- In `moments`: `break` (the great wave) and `splash`.
- For the whole track: `emblem`, its picture in the menu of songs (`flower`, `flame` or `wave`).

## Method

As for the second track. What was new:

- The tempo was fitted to the drum onsets on a grid of sixteenth notes, and the phase was found from the pattern of the snare.
- To time a word that starts with "s": the hiss (5 to 12 kHz) and the voice (150 to 1500 Hz) of the separated voice, every 40 ms. The hiss stops where the vowel opens.
