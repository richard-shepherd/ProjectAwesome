# First run in Unity

**Status: ready for the user to press Play for the first time.** The project opens without errors, and a temporary copy has been built, run and photographed. Remove this file, and its link in `CLAUDE.md`, once the first run works and anything worth keeping has moved to [platform.md](platform.md).

## State of the code (2026-12-23)

Step 1.1 of [plan.md](plan.md) runs in Unity. The user has not tried it yet.

- Checked: the C# and shaders compile, the 19 core tests pass, the music loads and plays, and figures cross corners and the ceiling correctly. It runs on the NVIDIA card at 269 frames per second with one figure and 211 with seven (in a 1600x1000 window, without waiting for the screen).
- Fixed along the way: stray marks at sharp tips, 53 frames per second with seven figures, and jagged lines on the ceiling. See [platform.md](platform.md).
- Not checked: mouse and keyboard, how it sounds (the test was muted), and how it feels.

## User's part

Done: the editor, the Hub and the Personal licence are installed.

Still to do: open the project and press Play (an empty scene is fine).

1. In the Hub, on the Installs page, locate `C:\Program Files\Unity 6000.3.31f1\Editor\Unity.exe` if it is not listed.
2. On the Projects page, add the folder `D:\code\ProjectAwesome\unity` from disk, and open it.

## Claude's part

Everything up to the user's trial is done. What remains:

- **Beat:** in Unity, the strongest rise in the low sounds comes 20 to 55 ms after the beat grid, usually about 30 ms. Part of that may be the way it was measured. If the pulse looks early, `[` moves the visuals later while playing. Put the correction the user settles on in the track file's `beatAt`.
- **After the trial:** record what the user thinks (below), and adjust the controls and colours.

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
