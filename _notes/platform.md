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
- **Room effects (session 13):** flowers, fireworks, stars, beams, fireflies and fire are each a short list of numbers from the core, or none at all. The shaders work out every stem, petal, spark and flame from it, so the processor does very little. `ListDrawing` hands over the lists. At 1280x720, with a made-up dancer and no webcam, the averages were 91 frames per second with a garden, 86 with fireworks as well, 88 with the avatar on fire, 110 in the last chorus with everything bursting, and 130 with the dancers and beams. No frame took more than 22 ms.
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
- To see it running without the user: copy the `unity` folder to a temporary place, add a script there that moves the figure, saves pictures and quits, then build and run the copy. This takes one to two minutes. It found faults that compiling and the core tests could not. For the hands, the added script switched off `Webcam` and filled in its `Pose` with made-up points. Taking the `_webcam.Begin(settings)` call out of the copy's `App.cs` is simpler, and the camera is then never opened. Do not save pictures from the real webcam.
- What worked well for the avatar (session 9), with the added script not kept: a made-up dancer who fills in `Webcam.Pose` every frame, before `App` runs, and changes between standing still, swaying, dancing, circling the head and sitting with the legs unseen. It skips to different sections with `MusicPlayer.Skip`, mutes the sound with `AudioListener.volume`, saves a few pictures, then turns off vertical sync to measure the frame rate. Once the copy has been built, building it again takes about 15 s, so changes can be judged by eye quickly. The tests can run at the same time.
- In session 11 the added script read a list of steps from a file (skip to a time, how to dance, wait, save a picture, measure the frame rate). Different tests then needed no new build, and two could run side by side. Copy `Resources` as well as the scripts, or the copy keeps an old shader and draws nothing.
- In session 12, three copies of the app ran side by side, one for each change in the song, and all the pictures took 50 s. Measure the frame rate with one copy running alone. Colours and timings can be tried without a new build, by replacing the track file in the built app's `a_Data/StreamingAssets/tracks`. To catch a short event such as the burst, the added script waited for it and then saved pictures at 0, 0.15, 0.35, 0.7 and 2 s.
- In session 13 the made-up dancer also learnt to sweep low, lift, throw, hold a hand out and cross the arms, and the list of steps could switch effects on. Six runs, three at a time, played the whole song in about two minutes, and their logs were searched for `Exception`. The scripts were not added to the repo. They may still be in `C:\Users\richa\AppData\Local\Temp\claude\s\980240860465\scratchpad` (`build.sh`, `run.sh`, `metas.sh`, `steps/` and `copy/Assets/App/Tester.cs`), but Windows can clear that folder at any time.
- Give the made-up dancer about 2 s before a gesture. Crossing the arms before the avatar had finished appearing did nothing, which looked like a fault and was not.
- New scripts need the `.meta` files that Unity makes for them. Copy those back from the temporary copy, and commit them.
- There are 135 core tests, all passing at the end of session 13. They take about 25 s in all, mostly `ChangeTests`, `PetalTests` and `WindTests`. After one build, running those classes separately at the same time (`--no-build --filter`) takes under 10 s.
- The same method served for the petals (session 10). Enlarging the head about four times showed faults that the whole picture hid. Judge by eye at both sizes, in warm and cool sections, and both still and dancing.
- Python on the laptop has no image library, so the raw pictures were turned into PNG files with its own `zlib`.
- The project leaves out Unity's modules for screenshots and PNG files, so an added script must use `ReadPixels`, save the raw bytes and convert them outside Unity.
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
| X | Set the avatar on fire, or put it out |
| M | Let the music lead, or free mode |
| R / Y | Record movements / play the latest recording, from the same place in the song |
| F11 / Esc | In the built app: full screen or a window / leave full screen, then quit |
| C | Webcam picture with stick figure, stick figure only, or neither |
