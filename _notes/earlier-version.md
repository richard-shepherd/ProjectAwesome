# The earlier version, from its video

Background only. The new version should not copy it, or be judged against it. Video: `D:\code\PA3.mp4` (3:05, 960x720), examined 2026-12-22 from still frames and audio measurements. Claude cannot watch or hear it, so anything about feel needs the user's confirmation. Times are approximate.

## What happens

| Time | What is seen |
|---|---|
| 0:00 | A figure of coloured particles on black |
| 0:05 | A hand comes up to the chest or shoulder and four spinning picture cubes fade in at waist height |
| 0:08 | A hand reaches the far right cube and music starts almost at once; the cubes fade |
| 0:19-0:22 | The cubes return and a different one is touched; the sound changes |
| 0:32-0:35 | The cubes return again; the far left one is touched and the main, louder track starts |
| 0:36 | Hands meet around the waist, and comet-like coloured streaks begin to pour from the hands |
| 0:46 | Arms come together at the head, and the forearms turn to glowing orange-white fire |
| 1:04 | Arms at the head again, and the whole body turns to fire |
| 1:20 | Back to coloured particles; the streaks continue |
| 1:20-2:54 | Moves between no fire, burning forearms and burning whole body |
| 2:52-2:55 | Music ends, then the fire, then the streaks (hands at the waist again) |
| 3:03 | The person walks up to the sensor, the figure fills the screen and vanishes |

## Observations

- The avatar is a stick skeleton with particles strung along the bones, rather than a body outline.
- The particles lag behind the body. Still, the figure is sharp; moving fast, the limbs stretch into ribbons, arcs and wing shapes.
- The streaks fly out in the direction the forearm points, so there was already some directional control.
- Fire has levels: forearms, then whole body. It is so bright that the body's shape is often lost in white.
- One flat view with a black background. No surroundings.
- The main track measures about 129-130 beats per minute (or half that). No fixed link between the beat and changes in the picture was found, using a coarse whole-picture test. The picture does pulse at about 65 per minute, half the tempo, probably because the person was dancing in time.
- The on-screen panel shows roughly 30-50 frames per second with about 2,000-3,600 triangles. Its layout resembles the one in the Ogre 3D engine's samples, a possible clue to what it was built with.

## Differences from the user's memory

- Menu: remembered as touching the head; the frames look more like the chest or shoulder.
- Streaks: remembered as touching the leg "or something"; the frames look like the hands meeting at the waist.

The user has since said the video is probably right about this.

## The user's comments (2026-12-22)

- Do not fixate on this version. It is over ten years old, and both the look and the control should be much better now.
- The findings above are generally correct.
- Effects were not synchronized to the beat. Transitions were triggered by hand, roughly in time with changes in the music.
- **Best:** getting it to work at all, and that it looked cool.
- **Worst:** the lack of fine control from the Kinect, or the difficulty of extracting it.
- The lagging particles were probably an unintentional artifact. No strong feeling about keeping them, though they could give a dynamic quality.
- This was the last point the project reached: a prototype, encouraging in some ways and discouraging in others. It was too hard-coded around particular effects and transitions, and needed a complete refactor or a fresh start.
- It was clearly a lot of work, best done with others, but it was hard to find someone equally enthusiastic about this exact project. The user sees working with Claude as the right moment to resurrect it.

## Lessons for the new version

1. Fine control matters most, and is the biggest risk. See decision 29.
2. Do not hard-code effects, gestures or transitions. See decision 30.
