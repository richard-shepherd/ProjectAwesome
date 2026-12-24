# ProjectAwesome

A room where music and a person's movements create visual effects all around them, eventually projected on the walls and ceiling, with an avatar of the person that forms from them and dissolves back into them. The core principle is creative control: movement shapes the effects and does not merely trigger them. By default the music sets the shape of the experience and which effects are available, and the person decides how they are expressed. It should be immersive, fun and flattering for anyone, not only good dancers. Development starts on one monitor with a webcam. Turning the body into a musical instrument is a much later phase.

Claude writes the code and the user directs.

## Current phase: stage 1, coding

The user gave the instruction to start coding on 2026-12-23. Follow the order in [_notes/plan.md](_notes/plan.md), one step at a time, and let the user try each step before moving on.

**Where things stand (2026-12-24, session 12):** steps 1.1 and 1.2 are done, apart from the fans of beams in 1.1. Step 1.3, petals, is under way, following the outline the user agreed to (decision 51). It has three parts, and he tries each before the next. The first, the petal avatar, he has tried and finds very good; its head has since been made lighter at his request (decision 54). The second, the transitions between light and petals, is built, both automatic with the music and on the S key (decision 55), and he says it is great. He then asked for transitions in the colours of what is coming, and blossom colours for the first petals (decisions 56 and 57), and says it feels right. The third, the laser figure bursting into petals just after the avatar has formed, for the hands to stir as wind (decision 58), is built, along with natural petal colours throughout (decision 59). He tried it and asked for stronger wind, and for the burst to come on the word "love" (decision 60). Both are done, but **he has not tried them yet**. Next: his reaction, then step 1.4, painting. Tracking works best standing up, further from the webcam. Each world's avatar will be refined at a later stage, so do not keep polishing one unless he asks. See the end of [_notes/discussion.md](_notes/discussion.md). Keep this paragraph current.

## Code

- `unity/`: the Unity project (6000.3.31f1, built-in render pipeline). Everything is created from code when Play is pressed, so no scene setup is needed.
  - `Assets/Core/`: room geometry, music timeline, body input and effect logic. Plain C#, and must not reference Unity.
  - `Assets/App/`: the Unity layer (cameras, drawing, sound, webcam tracking, mouse and keyboard).
  - `Assets/StreamingAssets/`: `settings.json` (music folder, room size, webcam) and `tracks/` (one analysis file per song).
- `tools/get-mediapipe.ps1`: fetches the body tracking plugin and its models, which are not in the repo. The project does not compile without them.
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
- [_notes/tracks/i-feel-love.md](_notes/tracks/i-feel-love.md): analysis of the first track, with sections, timings and method
- [_notes/earlier-version.md](_notes/earlier-version.md): what the old video shows (background, not to be copied)

Many decisions are deliberately not firm: check for "working direction" and "tentative" before relying on one. Record something as a decision only once the user has agreed to it. Suggestions and ideas under consideration belong in the discussion notes or open questions. Link any new notes file here.
