# The test app

A copy of the app in which a made-up dancer takes the place of the webcam. It lets Claude see the effects, look for errors and measure the frame rate without the user. **It never opens the webcam**: `build.sh` takes that line out of the copy, and stops if it cannot. It is also muted.

Nothing here is part of the real app. Everything it makes goes in `%TEMP%\ProjectAwesomeTest`, which can be deleted at any time. It has a product name of its own, so its recordings are kept apart from the user's.

## Using it

In Git Bash, from anywhere:

```
bash tools/test-app/build.sh             # after any change to the code, shaders or track files
bash tools/test-app/run.sh paint love    # one or more lists of steps, side by side
bash tools/test-app/metas.sh             # before committing new files in unity/Assets
```

- It needs Unity, Python (for the pictures) and the MediaPipe plugin (`tools/get-mediapipe.ps1`). The real project can stay open in the editor.
- The first build takes about a minute and a half. Later ones take about 20 s.
- The pictures and the log go in `%TEMP%\ProjectAwesomeTest\out\<name>`. Look at the pictures: a run counts as fine if nothing threw an error, however it looks.
- Run up to four lists side by side, but measure frame rates with one alone. For another window size: `WIDTH=1920 HEIGHT=1080 bash tools/test-app/run.sh fps`.

## The lists of steps

| List | What it shows |
|---|---|
| `song1` to `song6` | The whole song, with every kind of movement, to look for errors |
| `paint` | Planting, climbing, the surge at 3:42 and thrown fireworks |
| `love` | The burst on the last "love" |
| `fire` | Crossing the arms |
| `dancers` | Beams and backing dancers |
| `free` | Free mode |
| `record` | Recording and playback |
| `fps` | Frame rates |
| `metal1` to `metal3` | Most of "The Vengeful One", to look for errors |
| `metal-start`, `storm`, `inferno`, `freeze` | Its introduction and free mode; lightning, cracks and the walls breaking; the wings and flames; the frozen room |
| `kindle` | Sparks gathering on the avatar, and the fire on "God" |
| `switch` | Changing song, and recordings with each |
| `metal-fps` | Frame rates with that song |
| `dawn`, `under`, `surf`, `night` | "The Sea": up to the first wave; under water and back up; the wave to ride; sunset, night and the end |
| `sea-fps` | Frame rates with that song |
| `menu` | Choosing a song by movement |

`run.sh` also takes the path of a list kept elsewhere, for a quick look at something. New steps need no new build. One step to a line, and `#` starts a comment:

| Step | What it does |
|---|---|
| `at 197` | Goes to that second of the song |
| `until 206` | Waits until the song gets there |
| `wait 2` | Waits that many seconds |
| `dance low` | Moves in a new way, until told otherwise: `still`, `sway`, `low`, `lift`, `throw`, `hold`, `cross`, `wide`, `close`, `lean`, `palms`, `point`, or `gone` for nobody there |
| `press paint` | Does what a key does: `paint`, `fireworks`, `beams`, `stars`, `flies`, `dancers`, `erupt`, `avatar`, `petals`, `fire`, `lightning`, `cracks`, `flames`, `embers`, `wings`, `shatter`, `sea`, `dive`, `surf`, `fish`, `gulls`, `motes`, `matter`, `wave`, `menu`, `song` (the next one), `record`, `play`, `flat`, `free`, `help` |
| `ready` | Waits until the music has loaded, after `press song` |
| `song the-sea` | Changes to that track, by the name of its file, and waits until it has loaded |
| `look 60 -25` | Turns the view, in degrees across and then down |
| `ahead` | Faces the front again |
| `zoom 38 8` | A closer view: its width in degrees, and how far down it looks |
| `shot name` | Saves a picture |
| `fps 4 name` | Measures the frame rate for that many seconds |

Allow about 2 s after `at` before a gesture, because the avatar must have appeared first.

`Dancer.cs` reaches some private parts of `App.cs` by name (`_room`, `_avatar`, `_performance`, `_help`, `_menu`, `SwitchMode`, `NextSong`, `ChangeTo` and `Dive`). If one is renamed, change it there too.
