# Software platform

Status: **Unity agreed tentatively** (decision 18 in [decisions.md](decisions.md)). Researched 2026-12-22.

## Context

Claude writes all the code and the user directs, so work that lives in text files matters more than visual editing tools.

## Findings on Unity

- Free Personal licence for individuals and small organizations under $200K USD revenue and funding in the last 12 months. Splash screen optional from Unity 6. https://unity.com/products/pricing-updates
- Up to eight camera views on up to eight displays, so five surfaces are within its limit. The graphics card must also have enough outputs. https://docs.unity.com/en-us/engine/6000.3/manual/cameras/multiple/multi-display
- VFX Graph, its visual particle tool, has a limited public scripting interface, according to Unity staff in a forum post of unchecked date. https://discussions.unity.com/t/vfx-graph-multi-position-workflows/1531070
- LightBuzz body tracking add-on: version 5.8.0, 16 January 2026, for Unity 6. List price $28, on sale at $14 when checked. https://assetstore.unity.com/packages/tools/integration/body-tracking-for-orbbec-femto-bolt-mega-azure-kinect-157915

## Not confirmed

- Whether the add-on supports multiple cameras, body silhouettes, or recording and replay
- Alignment of projected images across walls (warping and blending)
- Performance on the current laptop with heavier effects, such as petals. The laser figures run easily (below).

## Approach (tentative, along with Unity)

- Unity 6, with C# and particle effects written as compute shaders (text programs that run on the graphics card), rather than VFX Graph
- Keep tracking behind our own interface, so the add-on or device can be replaced
- Fully custom code offers slightly more control, but means building character animation, 3D scenes, audio playback and multi-display output ourselves

Unreal, TouchDesigner and Godot were not researched in depth.

## Set up for stage 1 (Claude's choices, 2026-12-23)

- **Unity 6000.3.31f1**, the 6.3 long-term version. 6.7 is newer, but its first long-term release was only days old.
- **Built-in render pipeline**, for simplicity. Our shaders make their own glow, so no post-processing is needed.
- **Drawing glowing lines:** the core works out the points of a line, and the `LaserLine` shader gives each pixel its exact distance from it. Any closed line of points can be drawn this way, and with its `OPEN_LINES` keyword, lines with ends that fade along their length. The first version built ribbons of triangles on the processor. It left stray marks at sharp tips, and ran at 53 frames per second with seven figures. Mending the ribbons made it slower still (26 ms of processor time a frame). The shader takes 0.5 ms, and runs at 211 frames per second. The avatar and its trail lowered a 1600x900 test from 347 to 278, on the NVIDIA card and without the webcam. The livelier avatar (decision 49) runs at about 220 in a similar test, and at about 155 with its hair, whose simulation takes 1.3 ms a frame.
- **Petals:** `AvatarPetals` in the core moves about 2,500 petals on the processor and puts them in order, furthest first. The `Petal` shader draws them. At 1920x1080, with a made-up dancer and no webcam, it ran at 155 frames per second with about 3,300 petals, much the same as the avatar of light, and at 105 with 6,000. With 2,500, and changing between light and petals (session 11), it averaged 177 with petals only, 120 while they gathered and 112 while they left, and no frame took more than 17 ms. With the wind and 1,500 more petals (session 12), it averaged 94 while they gathered, 143 while they were stirred and 93 while they left, with no frame over 22 ms. The loose petals move on a second core beside the avatar's. In Unity's Mono, `System.Numerics` vectors are slow, so the air uses plain numbers. If much larger numbers are wanted, for example to fill the room, moving them on the graphics card is the next thing to try. The surfaces have no depth buffer, so petals cover each other only because of that order, and the laser lines are always added on top. Not measured with the webcam running.
- **Room effects (session 13):** flowers, fireworks, stars, beams, fireflies and fire are each a short list of numbers from the core, or none at all. The shaders work out every stem, petal, spark and flame from it, so the processor does very little. `ListDrawing` hands over the lists. At 1280x720, with a made-up dancer and no webcam, the averages were 91 frames per second with a garden, 86 with fireworks as well, 88 with the avatar on fire, 110 in the last chorus with everything bursting, and 130 with the dancers and beams. No frame took more than 22 ms. Measured again with nothing else running (`run.sh fps`), it was faster: 110 with a garden, 122 with fireworks as well, 123 with the dancers and beams, and 133 in the last chorus, with no frame over 17 ms.
- **Metal effects (session 14):** `MetalEffects` draws them, from logic in `Lightning`, `Cracks`, `WallFire`, `Wings` and `Embers`. The pieces of wall are the cells of a Voronoi pattern on the sphere of directions round the eye, not on the walls, so that cracks run past the corners and over the ceiling. The cracks are the edges of the same cells. Freezing the room slows the time that everything in it runs on (`SceneDirector.Pace`), except the avatar's. At 1280x720, with a made-up dancer and no webcam (`run.sh metal-fps`), it ran at 141 to 144 frames per second, with one frame of 27 ms in the last chorus and none over 17 ms elsewhere.
- **Fire on the avatar (sessions 13 and 16):** `AvatarFire` remembers where the body has been, and the `Fire` shader works out the flames from that. How high, large and lively they are is set by five numbers at the top of the shader. The sparks that gather first are in `Kindling`, with its own numbers at the top, and the `Coal` shader draws them. There are 3,600, moved on the processor. The track file says when (`kindles`). At 1280x720, with a made-up dancer and no webcam, it averaged 102 frames per second while they gathered in chorus 1, 115 in chorus 3, and 145 once the fire came, with no frame over 13 ms.
- **The sea (session 15):** `SeaEffects` draws it, from logic in `Tide`, `Spray`, `Shoal`, `Surfing` and `Daylight`. The water against the walls is a line of 128 heights round the room that pull on each other, as in a real wave, so what the hands lift runs on by itself. The beach, the sky, the light under water and the wave to ride are worked out by the shaders for each pixel. The avatar of sand or water is one smooth body (`AvatarMatter`, `Matter`), and what falls off it is worked out from where the body was in the last two seconds (`Shed`). At 1280x720, with a made-up dancer and no webcam (`run.sh sea-fps`), it averaged 133 frames per second on the beach, 105 under water, 123 chest high, 101 surfing and 110 by night. One frame took 37 ms, just after the start; no other took more than 17 ms.
- **Noise in shaders:** use whole numbers for the hash, as in `Water.cginc`. With fractions, neighbouring cells disagreed slightly about the corner they share, and the noise broke up into blocks. Anything that goes round the room must also join up behind the person.
- **The walls as one sheet:** `WallMap` unfolds the walls and ceiling, and the `Flower` shader folds them back in the same way, so the two must agree. On the ceiling everything runs towards the middle, because otherwise flowers tear at the corners.
- **Showing the surfaces:** the room view does not use mipmaps, because they made lines soft, and jagged on the ceiling. The flat view does.
- **Colour space:** gamma, which is Unity's default here and matches the preview the glow was judged in.
- **Input:** the older `Input` class, which the project settings allow.

## Running Unity (from the first run, 2026-12-23)

- On a fresh copy of the repo, run `tools/get-mediapipe.ps1` first (it is already done on the user's laptop).
- To run it: open the project from the Hub and press Play (an empty scene is fine). To set the Hub up again, locate the editor on the Installs page, then add `D:\code\ProjectAwesome\unity` on the Projects page.
- To make it bigger: choose Play Maximized in the Game tab's dropdown before pressing Play, or double-click the Game tab. Unity's toolbar stays visible. For true full screen, use the built app (next point) and press F11.
- To build the app: choose Project Awesome > Build the app in Unity's menu, or run the editor with `-batchmode -executeMethod ProjectAwesome.Editor.BuildApp.Build` (add `-buildTo <exe>` for another place). It goes to `unity/Build/ProjectAwesome.exe`, which is not in the repo, and starts with a double-click. The app finds the music through `settings.json`, so the song need not be copied. It does not update itself: build it again after changing the code, a shader or a track file. The project must be closed in the editor for the batch mode way.
- The product name was changed from `unity` to `Project Awesome` in session 13. It sets the window's title, and the folder where Unity keeps the app's log and the recordings (see [tracking.md](tracking.md)).
- The editor is at `C:\Program Files\Unity 6000.3.31f1\Editor\Unity.exe`, installed directly and not through the Hub. The Hub came from winget and holds the Personal licence. Without a licence, batch mode stops with exit code 198.
- To check that the project compiles: run the editor with `-batchmode -quit -projectPath D:\code\ProjectAwesome\unity -logFile <file>`, then look for `error CS` and `Shader error` in the log. The first import took 24 s. It cannot run while the project is open in the editor.
- To see it running without the user or the webcam: use the test app in `tools/test-app/`, described in [its readme](../tools/test-app/README.md). It found faults that compiling and the core tests could not. Do not save pictures from the real webcam.
- Colours and timings can be tried without a new build, by replacing the track file in the test app (`%TEMP%\ProjectAwesomeTest\app\test_Data\StreamingAssets\tracks`). To catch a short event such as the burst, save pictures at 0, 0.15, 0.35, 0.7 and 2 s after it.
- New scripts need the `.meta` files that Unity makes for them. `tools/test-app/metas.sh` copies them back from the test app. Commit them too.
- There are 196 core tests, all passing in session 16. They take about 25 s in all, mostly `ChangeTests`, `PetalTests` and `WindTests`. After one build, running those classes separately at the same time (`--no-build --filter`) takes as long as the slowest, `ChangeTests`: 21 s in session 16.
- Enlarging the head about four times (`zoom`) showed faults in the petal avatar that the whole picture hid. Judge by eye at both sizes, in warm and cool sections, and both still and dancing.
- The project leaves out Unity's modules for screenshots and PNG files, so the test app saves raw pictures, and `png.py` converts them.
- Unity gives the song's length as 375.6 s, but it is 372.0 s. Only silence is added at the end, so the timings are right.
- To compile without Unity: a temporary `netstandard2.1` project outside the repo that includes `unity/Assets/**/*.cs` and references the package `UnityEngine.Modules` 6000.3.31 from `https://nuget.bepinex.dev/v3/index.json`. This does not check shaders. Used before the MediaPipe plugin was added; it would now need the plugin's scripts and libraries as well.
- The laptop has an RTX 2060 Max-Q, but its screen (3840x2400) is driven by the Intel graphics. A built copy used the NVIDIA card. So did the editor, when run in batch mode. The editor's own window has not been checked.

## Controls

The hands (Claude's first attempt; the user says it feels great):

| Hands | What they do |
|---|---|
| Move both | The figure follows the point midway between them; quick movement opens up its loops |
| Apart or together | Size |
| Turn them like a steering wheel | Spin, and more loops (clockwise) or fewer. A flick keeps spinning |
| Only one in sight | The figure follows it, and keeps its size |
| Any movement, once the figure has turned to petals | Wind: each hand pushes the air where it points |

Added in session 13 (Claude's first attempt; the user has tried them, and has not yet commented on each one):

| Hands | What they do |
|---|---|
| Sweep low, while painting | Plants flowers along the foot of the walls: slowly for large ones, quickly for a scatter of small ones |
| Sweep up, while painting | Flowers near the hand climb after it, and over the ceiling if it is quick |
| Throw one up quickly, while there are fireworks | A firework, which bursts on a half beat where the hand went. An easy throw makes a willow, a hard one a ball or ring |
| Hold one out calmly | Fireflies gather round it. A quick movement scatters them |
| Cross the arms and hold them for about a second | Sets the avatar on fire, or puts it out |

For these, a hand hanging at the person's side does nothing. They also have a more generous aim of their own (`HandPoint.Brush`), so that an easy reach covers the wall from floor to ceiling. The figure and the wind are aimed as before.

Added in session 14, for "The Vengeful One" (Claude's first attempt; the user has tried them, and likes the flames, but has not yet commented on each one. The sparks are from session 16, and he has not tried them yet):

| Hands | What they do |
|---|---|
| Hold both out, while there is lightning | An arc joins the places they point at, wilder the faster they move. One hand alone draws it from the ceiling |
| Sweep one down quickly, while there is lightning | A bolt strikes there at once, and cracks the wall |
| Sweep over the walls, while they can crack | Cracks grow and branch there |
| Hold one up, while there are flames | They climb to it. A quick sweep to the side sends a wave of fire round the room |
| Raise or lower the arms, while there are wings | Each wing opens and folds with its arm |
| Sweep, while there are embers | They swirl round the room that way |
| Sweep, while sparks gather on the avatar | Whips their whirl round that way |

Added in session 15 (Claude's first attempt; the user has tried the song, and has not yet commented on any of these). To choose a song, at any time:

| Hands | What they do |
|---|---|
| Palms together in front of the chest, held still for about a second | A ring closes between them, and the songs appear |
| Point at a song for about a second | Its ring fills, and it plays. The song before fades out first |
| Put both hands down, or palms together again | Closes the menu, and the song goes on |

While the menu is open, the hands do nothing else. The numbers to tune are at the top of `SongMenu.cs`.

For "The Sea":

| Hands | What they do |
|---|---|
| Raise or lower one, while there is water against the walls | The water climbs after it, and falls back |
| Sweep to the side | Sends a wave round the room, with spray, or bubbles under water. By night it glows |
| Hold one out calmly, while there are fish or gulls | They gather and circle round it. A quick movement scatters them |
| Lean, or tilt the arms, on the surfboard | Steers. A hand held out drags through the wave |
| Any movement, on the beach | Sand blows after the hands |

The mouse takes over whenever it is used, and hands control back after 1.5 s. The numbers to tune are at the top of `HandBody.cs` and `SpirographController`.

| Mouse and keyboard | What it does |
|---|---|
| Move the mouse | The figure follows; quick movement opens up its loops. Once it has turned to petals, the mouse is wind |
| Hold left, sideways | Spin |
| Hold left, up or down | More or fewer loops |
| Wheel | Size, standing in for how far apart the hands are |
| Space / Backspace | Leave a copy hanging (not while the figure is petals) / clear the copies and the flowers |
| Hold right / Home | Look around / face front |
| Tab / G / H | Room or flat view / wall guides / help text |
| Left, Right / P | Skip 10 s / pause |
| `[` / `]` | Visuals later / earlier, by 10 ms |
| A | Avatar on or off |
| S | Change the avatar between light and petals, until the music next does |
| F / K / B / V / L / D | Painting / fireworks / beams / stars / fireflies / dancers on or off, until the music next changes them |
| E | Turn the flowers into fireworks, on the next beat |
| N | Next song |
| Enter | Open or close the menu of songs. The mouse can choose too |
| 1 / 3 / 4 / 5 / 6 | The sea / a wave to ride / fish / gulls / drifting sand on or off, until the music next changes them |
| 2 / 8 | Dive or surface / a great wave breaks |
| 7 | Change the avatar between light, sand and water, until the music next does |
| J / T / I / O / W | Lightning / cracks / flames / embers / wings on or off, until the music next changes them |
| Q | Shatter the walls, on the next beat |
| X | Set the avatar on fire, or put it out |
| M | Let the music lead, or free mode |
| R / Y | Record movements / play the latest recording made with this song, from the same place in it |
| F11 / Esc | In the built app: full screen or a window / leave full screen, then quit |
| C | Webcam picture with stick figure, stick figure only, or neither |
