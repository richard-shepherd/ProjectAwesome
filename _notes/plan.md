# Order of work

Status: **agreed by the user** (decisions 21, 28 and 44). Coding started on 2026-12-23, with step 1.1.

1. **You and your effects on a monitor.** Built in small steps:
   1. Five-surface view and simulated room, "I Feel Love" with beat detection, and laser shapes moved with the mouse. Spirograph figures first, with fans of beams to follow (decision 46). *Done, 2026-12-24. The beams were added in session 13. The user felt in control and found the pulse on the beat.*
   2. Webcam tracking: the hands shape the lasers, and a crude avatar of laser lines moves with the user. *Done, 2026-12-24: a stick figure that follows him, hands shaping the lasers ("feels great"), and the avatar, which was then made livelier, with its own colours and flowing hair (decisions 49 and 50; "looks great").*
   3. Petals: a petal avatar, and the transitions between petals and lasers, following the music. *Done, 2026-12-24 (decisions 51 to 61): the avatar turns to petals and back, the laser figure bursts into petals on the word "love", and the hands stir them as wind. The user says it is great.* Track analysis: [i-feel-love.md](tracks/i-feel-love.md).
   4. Painting: the hand plants flowers on the screen, slow or fast. The mouse can do the same, for testing. *Built in session 13, along with several things from later stages. The user has tried it all: "generally excellent". Next is his detailed feedback, and the changes it leads to. After that, stage 1 may be finished, which is for him to say.*
   A second song, "The Vengeful One", with effects and transitions for metal, was added in session 14 at the user's request. He has tried it: "great fun", but it will need work. That work began in session 16, with the fire in the choruses (decisions 63 and 64). Track analysis: [the-vengeful-one.md](tracks/the-vengeful-one.md).
   A third, "The Sea", a day at the beach, was added in session 15 at his request, with a way to choose the song by movement. He has tried the song: the weakest of the three, "though with some good bits". Track analysis: [the-sea.md](tracks/the-sea.md).
   **Next:** he says both newer songs need work, and that what does not quite work in them will help to show which types of things do. So go through them with him before building anything new. He began with "The Vengeful One" (session 16), asking for one change at a time and trying it before the next.
2. **Better tracking.** Replace the webcam with one depth camera. Works in the dark, with real depth, truer pointing and a more detailed avatar. Movements can be recorded and replayed (this already works with the webcam, session 13).
3. **A small complete experience.** About ten tracks, the reach-out menu (a first version chooses the song, session 15), the fire effect with a track of its own (a first version of the fire exists, and "The Vengeful One" uses it, sessions 13 and 14), fuller worlds, and the calm state.
4. **The real room.** Projection, starting with a trial, then more surfaces and tracking devices as needed.

Before stage 2, research depth cameras and prices properly. Suggested spending order: one tracking device, more if testing shows gaps, then projectors and a more powerful computer.

Each world's avatar gets a lot of refinement at a later stage, to make it "extra awesome" (the user, 2026-12-24). Until then, good is enough. Which stage is not settled. Male and female versions of each one are a possibility to consider then (see [open-questions.md](open-questions.md)).

Later: dancing animals, more people, larger venues. Much later: the body as a musical instrument.

## Making a rewrite cheap

- Keep the notes up to date with what was learnt, including what did not work.
- Store movement recordings, gesture definitions and track analysis in plain formats that do not depend on Unity.
