# First run in Unity

**Status: waiting for the user to install Unity.** Remove this file, and its link in `CLAUDE.md`, once the first run works and anything worth keeping has moved to [platform.md](platform.md).

## State of the code (2026-12-23)

Step 1.1 of [plan.md](plan.md) is written but has never run in Unity.

- Checked: all C# compiles against Unity 6000.3.31 reference libraries, and the 19 core tests pass. A rough still, drawn outside Unity from the core code, showed figures crossing corners and the ceiling correctly.
- Not checked: the shaders (never compiled), sound, mouse and keyboard, frame rate, and how it looks and feels.

## User's part

Unity Hub, a signed-in account with the free Personal licence, and editor 6000.3.31f1 with no optional modules (`unityhub://6000.3.31f1/52445af23368`). The Hub's usual editor folder is `C:\Program Files\Unity\Hub\Editor\`.

## Claude's part

1. Confirm the editor version. If it differs, update `unity/ProjectSettings/ProjectVersion.txt`.
2. Open the project in batch mode (`-batchmode -quit -projectPath D:\code\ProjectAwesome\unity -logFile <file>`) and read the log for package, script and shader errors.
3. Check the points most likely to need fixing:
   - **Input:** the code uses the older `Input` class, so Active Input Handling must allow it.
   - **Colour space:** none has been set. The glow was judged in a gamma-space preview, so linear will look different. Choose one deliberately.
   - **Packages:** `manifest.json` lists only a few built-in modules, so one may be missing.
   - **Music:** the MP3 is loaded from its folder while running. The beat grid was measured with another decoder, so it may be off by some tens of milliseconds. The `[` and `]` keys adjust this while playing; put the final correction in the track file's `beatAt`.
4. Commit the `.meta` files and project settings Unity generates.
5. Have the user open the `unity` folder from the Hub and press Play (an empty scene is fine).

## Controls

| Control | What it does |
|---|---|
| Move the mouse | The figure follows; quick movement opens up its loops |
| Hold left, sideways | Spin |
| Hold left, up or down | More or fewer loops |
| Wheel | Size, standing in for how far apart the hands are |
| Space / Backspace | Leave a copy hanging / clear the copies |
| Hold right / Home | Look around / face front |
| Tab / G / H | Room or flat view / wall guides / help text |
| Left, Right / P | Skip 10 s / pause |
| `[` / `]` | Visuals later / earlier, by 10 ms |

## What to ask the user after trying it

- Do you feel in control, and which movement feels wrong or missing? The settings to adjust are at the top of `SpirographController`.
- Is the pulse on the beat?
- Do the colours and brightness suit each section? They are Claude's guesses, in `i-feel-love.json`.
- Is it anything like the planetarium show?
