# ProjectAwesome

A room where music and a person's movements create visual effects all around them, eventually projected on the walls and ceiling, with an avatar of the person that forms from them and dissolves back into them. The core principle is creative control: movement shapes the effects and does not merely trigger them. By default the music sets the shape of the experience and which effects are available, and the person decides how they are expressed. It should be immersive, fun and flattering for anyone, not only good dancers. Development starts on one monitor with a webcam. Turning the body into a musical instrument is a much later phase.

Claude writes the code and the user directs.

## Current phase: stage 1, coding

The user gave the instruction to start coding on 2026-12-23. Follow the order in [_notes/plan.md](_notes/plan.md), one step at a time, and let the user try each step before moving on.

**Where things stand (2026-12-25, end of session 16):** steps 1.1 to 1.3 are done and the user is happy with them. Since then Claude has built step 1.4 (painting) and much more (session 13), a second song, "The Vengeful One", with effects for metal (session 14), and a third, "The Sea", a day at the beach, with a menu for choosing the song by movement (session 15; N still changes it too). **He has tried all three songs. "I Feel Love" is "definitely the best", partly, he thinks, because it was curated more carefully. "The Sea" is the weakest, "though with some good bits". Both newer songs need work, and he wants to use what does not quite work in them to refine which types of things do.** His first detailed notes were on the fire in "The Vengeful One": it now comes in on the word "God" in the choruses, and burns higher on the avatar (decision 63; he tried it, and says it is on time and looks better). Sparks now gather on the avatar before it (decision 64, not yet tried by him). He has not commented on the other effects, so do not treat their details as agreed. He likes opening the menu with palms together (decision 62). Next: ask what he thinks of the sparks, then go on through the songs with him, "The Vengeful One" first, asking what works, what does not, and why, and record the answers. Act on them before building anything new. What to ask is at the top of [_notes/open-questions.md](_notes/open-questions.md). Tracking works best standing up, further from the webcam. Each world's avatar will be refined at a later stage, so do not keep polishing one unless he asks. See the end of [_notes/discussion.md](_notes/discussion.md). Keep this paragraph current.

## Code

- `unity/`: the Unity project (6000.3.31f1, built-in render pipeline). Everything is created from code when Play is pressed, so no scene setup is needed.
  - `Assets/Core/`: room geometry, music timeline, body input and effect logic. Plain C#, and must not reference Unity.
  - `Assets/App/`: the Unity layer (cameras, drawing, sound, webcam tracking, mouse and keyboard).
  - `Assets/Editor/`: the build script, in Unity's menu as Project Awesome > Build the app.
  - `Assets/StreamingAssets/`: `settings.json` (music folder, room size, webcam) and `tracks/` (one analysis file per song).
- `tools/get-mediapipe.ps1`: fetches the body tracking plugin and its models, which are not in the repo. The project does not compile without them.
- `tools/test-app/`: builds and runs a copy of the app with a made-up dancer in place of the webcam, to see and measure effects without the user. See [its readme](tools/test-app/README.md).
- `tests/Core.Tests/`: run with `dotnet test tests/Core.Tests`.
- Every tracking source implements `IBodySource`, so effects never know which device is in use.
- Songs stay outside the repo.

## Git

Claude may commit. **Claude must not push: the user does all pushing.** The main branch is `main`.

## Notes

At the start of a session, read these to pick up where the discussion left off. Update them as the discussion progresses.

- [_notes/discussion.md](_notes/discussion.md): running notes, by session
- [_notes/decisions.md](_notes/decisions.md): decisions made, with reasons
- [_notes/open-questions.md](_notes/open-questions.md): questions still to be settled
- [_notes/platform.md](_notes/platform.md): software platform research, approach (Unity, tentative), how to run and check the project, and the controls
- [_notes/plan.md](_notes/plan.md): order of work, and which step comes next
- [_notes/tracking.md](_notes/tracking.md): tracking research, webcam and depth cameras
- [_notes/tracks/i-feel-love.md](_notes/tracks/i-feel-love.md): analysis of the first track, with sections, timings, and the method for later tracks, which includes finding the key beats (decision 61)
- [_notes/tracks/the-vengeful-one.md](_notes/tracks/the-vengeful-one.md): analysis of the second track, and what the app does with it
- [_notes/tracks/the-sea.md](_notes/tracks/the-sea.md): analysis of the third track, and what the app does with it
- [_notes/earlier-version.md](_notes/earlier-version.md): what the old video shows (background, not to be copied)

Many decisions are deliberately not firm: check for "working direction" and "tentative" before relying on one. Record something as a decision only once the user has agreed to it. Suggestions and ideas under consideration belong in the discussion notes or open questions. Link any new notes file here.
