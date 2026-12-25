# Decisions

Only decisions the user has agreed to, each with its date and reason. If a decision is later reversed, mark it as superseded rather than deleting it.

Entries marked **working direction** are generally agreed, but the user does not want them treated as firm. Expect them to change once they can be tried.

Entries marked **tentative** are a yes for now. The user explicitly keeps the option to change his mind.

## 1. Visuals first, music creation much later (2026-12-22)

Concentrate first on the effects, visualizer, avatar and room projection. Leave generating music from movement for a (much) later phase.

**Reason:** the music part is much more ambitious, and the visual part is already fairly ambitious.

## 2. Home first (2026-12-22)

Initially a home project in a standard home room. A larger, more public location is a possibility for later, not a current requirement.

## 3. Develop on a single monitor first (2026-12-22)

Start development on one computer monitor. Move to projection and multiple walls later. Tracking, music analysis, effects and room projection are kept as separate parts to make this possible.

**Reason:** progress does not have to wait for projectors or a prepared room.

## 4. Not a consumer product; higher cost is acceptable (2026-12-22)

Initially just for the user. Anyone else using it, e.g. for public performance, would have a fairly expensive setup. The user's tentative guess is thousands of GBP, "as long as it's not too insane". No firm budget has been set.

## 5. Multiple tracking devices are allowed (2026-12-22)

They must not get too much in the way of the performer.

## 6. Effects can be synchronized to the beat (2026-12-22)

Beat detection is needed.

**Reason:** many effects start with a trigger from the person, then the animation takes over, possibly in time with the music.

## 7. Standing still does not stop the experience (2026-12-22)

The music keeps playing and the avatar stays visible. (Decision 41 now lets the avatar come and go, so whether it is visible when still is open again.) For what else is shown, see decision 11.

## 8. Three kinds of effect, grouped into "worlds" (2026-12-22)

**Working direction.**

Effects are launched (then run by themselves), attached to the body, or transform the avatar. They are grouped into worlds, each with its own effects and avatar style to suit the music. One small set of gestures works in every world, with different results. For how a world is chosen, see decision 17. Avatar style is refined by decision 23, and launching by decision 26.

**Reason:** plenty of variety without many gestures to remember.

## 9. Launched effects land on the beat (2026-12-22)

**Superseded by decision 14.**

A gesture gets a small immediate response, then the main effect arrives on the next beat.

**Reason:** feels musical, and may hide some of the tracking delay.

## 10. Distinctive poses with visible build-up (2026-12-22)

**Working direction.**

Gestures should be distinctive poses, with visible feedback as they are recognized.

**Reason:** avoids accidental triggers while dancing.

## 11. Calm state when still (2026-12-22)

**Working direction.**

The avatar breathes and shimmers with the music while the world settles into something calm. Completes decision 7. Whether the avatar is there at all when still is open again (decision 41).

## 12. Avatar on fire is the first effect (2026-12-22)

**Partly superseded by decision 44:** lasers and petals now come before fire. Code-generated effects still come before dancing animals.

Code-generated effects (fire, flowers, fireworks) come before dancing animals, which need character models and animation.

**Reason:** the fire effect tests tracking, a gesture and particles together, and the user already knows it is cool.

## 13. Original characters only (2026-12-22)

"Disney-like" describes a style. The user never intended to use actual Disney characters.

## 14. Immediate response comes first, then beat sync (2026-12-22)

**Working direction.** Gestures and movements have a fairly immediate effect. If a gesture is slightly late for a beat, the effect might still trigger immediately, then sync itself to the beat from then on. Replaces decision 9. Visible build-up (decision 10) must not make the system feel slow.

**Reason:** the person must feel in control.

## 15. Claude writes the code, the user directs (2026-12-22)

The user is happy with either fully custom code or a framework, whichever gives the best mix of flexibility, ease and power.

## 16. Music files first (2026-12-22)

The system plays the user's own music files, so tracks can be analysed before playing.

## 17. Both the music and the person can choose the world (2026-12-22)

The music suggests a world, and the person can change it at any time. The system needs a way to choose music and worlds, as well as the interaction while music is playing.

## 18. Unity, for now (2026-12-22)

**Tentative.** Develop with Unity. The user has no strong view on it. If problems appear, a complete refactor, or a second version from scratch using what was learnt, is acceptable.

## 19. Reach-out-and-choose menu (2026-12-22)

**Tentative.** A gesture brings up tracks and worlds around the person, who reaches out to choose. There should be some way to group the music.

## 20. About ten tracks to begin with (2026-12-22)

Refine how selection works later.

## 21. Order of work (2026-12-22)

The order in [plan.md](plan.md) is agreed, with stage 1 later revised by decisions 28 and 44. Coding started with decision 46.

## 22. A choice of avatars (2026-12-22)

The person chooses an avatar at the start of the session (it can also change later, see decision 34). Example options: seeing yourself, a particle version, a geometric rendering, a character in a style *like* KPop Demon Hunters (original, see decision 13).

**Reason:** some people would love to see themselves, while others would prefer something more abstract. The user prefers abstract.

## 23. The avatar is the person's choice, and the world only dresses it (2026-12-22)

For example, embers in a metal world or petals in a flower world. This refines decision 8, where each world had its own avatar style. Music-led transformations (decision 35) may change this; how they fit together is still open.

## 24. Abstract avatars are found by experiment (2026-12-22)

Claude suggests and creates possible avatars as the project progresses; the user judges and picks.

## 25. Solo first, with multi-person kept open if cheap (2026-12-22)

Allow for several people in the code only if it does not add much complication. Otherwise stay solo, with multi-person possible in a second iteration, maybe with large refactoring.

## 26. Core principle: creative control, not pure triggering (2026-12-22)

Effects respond to the intensity, speed, subtlety and direction of movement, so the person feels they have creative control over what happens. Triggers still exist, but are not the whole experience. This shares its spirit with the later musical instrument.

**User's example:** point and "paint" flowers around the bottom of a wall. Sweep slowly around, still low, and flowers grow along there too. Then sweep upwards faster, and they spring to life and climb the walls.

## 27. Gesture details wait until they can be seen in action (2026-12-22)

The starter set in [discussion.md](discussion.md) is generally good, but the user does not want to settle exact details yet.

## 28. Webcam tracking in stage 1 (2026-12-22)

(The webcam is now the external one, see decision 47.) Stage 1 includes simple, crude body tracking from the laptop's webcam, with painting onto the monitor. This was the user's idea. A depth camera replaces the webcam in stage 2.

**Reason:** it makes even the first version feel more like the real thing, and tests the experience before any hardware is bought.

## 29. Fine control is a priority (2026-12-22)

Both how it looks and how it is controlled should be much better than the old version. Poor fine control was the worst part of that version.

## 30. Not hard-coded (2026-12-22)

Effects, gestures and transitions must not be hard-wired together, as they were in the old version.

**Reason:** that is what made the old version need a complete rewrite before it could grow.

## 31. The webcam version is a proof of concept (2026-12-22)

Its precision is not to be given much weight.

## 32. Preferably nothing worn or held (2026-12-22)

A wristband or similar stays available as an option, especially if it would significantly improve precision.

## 33. Flattering, fun and completely immersive for everyone (2026-12-22)

It must work for "dad-dancer types", not only skilled dancers. A good dancer would make it look even better, but must not be needed.

**Reason:** people shown the old version found it cool, but said it needed someone who could dance. The best moments were when the user could forget the system and just "do" it, or "be" it, rather than "use" it.

## 34. Avatars can transform from one to another (2026-12-22)

**Working direction.** The avatar can change during a session, with beautiful or impressive transitions, for example dissolving into petals as one avatar and gathering as the next. This extends decision 22, where the avatar was chosen at the start. The idea was Claude's, and the user loves it.

## 35. The music can lead avatar transformations (2026-12-22)

**Working direction.** With tracks analysed in advance, the system can build up to a big change in the music and transform the avatar as it arrives, for example from petals to fire. The music decides when; the person shapes how. The idea was the user's, and he likes it more the more he thinks about it. How it fits with decision 23 is still open.

**Reason:** a dancer does not choose the shape of the music, only how they react to it, so this can sit alongside creative control (decision 26). It could also be a brilliant experience, especially the first time.

## 36. The music can set the shape of the experience (2026-12-22)

**Working direction.** The music sets the overall shape and which effects are available, and the person decides how they are expressed. For example, delicate painting in quiet passages, gathering energy in build-ups, and eruptions at big moments. The same gesture can therefore do different things at different points in a track. The user likes this a lot, but as one way the system can be set to work, not necessarily the only one.

**Reason:** it extends decision 35 to the whole experience, and gives variety without more gestures to learn (decision 8).

## 37. Three modes, with music-led as the default (2026-12-22)

**Working direction.**

- **Music-led (default, especially for new users):** the music sets the shape and which effects are available, and the person expresses them (decision 36).
- **Free:** everything is available all the time, and nothing changes unless the person changes it.
- **Choreographed:** what happens at each point in a track is decided in advance, for example for a performance.

**Reason:** the user sees automatic, music-led mode as a really significant addition, which adds a huge element of "awesome".

## 38. Similar gestures, different effects as the music changes (2026-12-22)

**Working direction.** Gestures stay similar throughout, but what they produce changes with the music: for example, throwing fireworks in one part and throwing flowers or plants that climb the walls in another. Effects already in the room can be transformed too.

**User's example:** flowers are growing up the wall when the music transition arrives, and they explode into fireworks.

## 39. Petals come second, after the fire proof of concept (2026-12-22)

**Superseded by decision 44.** Petals still come second, but after lasers.

**Working direction.** Once the first proof of concept with fire works, add the petal avatar and the transition to petals. The user will look for an appropriate track. Claude has placed this in stage 1 of [plan.md](plan.md), after webcam tracking and before painting; the exact position can change.

## 40. Laser effects are simulated, not real lasers (2026-12-23)

Any laser light show effect is projected like the other effects.

**Reason:** real lasers would raise eye-safety problems with a person moving among them.

## 41. The avatar comes and goes, through transitions (2026-12-23)

**Working direction.**

- The avatar is not always visible. It never simply appears or disappears: it forms from the room and dissolves back into it, in a way that suits the world. For example, it bursts into petals that become the flowers the person paints with, and later the petals gather into the figure again.
- The person can summon it.
- In music-led and choreographed modes, the music analysis or the choreography can decide when it comes and goes.
- Effects come from the real person, even when the avatar is visible. A firework appears where the person's arm points, not from the avatar's hand.

**Reason:** an avatar that is always on the wall could make the experience feel 2D, as if effects came from it and not from the person in the centre of the room. The concern was the user's, and he feels this solves it. He expects people to really enjoy summoning the avatar.

## 42. One 3D space, with the walls and ceiling as windows into it (2026-12-23)

The graphics are created as a single 3D world, and each wall and the ceiling is a view of it. The perspective is fixed for the centre of the room to begin with. Following the person's head could be tried later as an experiment.

**Reason:** everything else is built on it, and it allows depth beyond the walls. For the limits of 3D on walls, see session 4 in [discussion.md](discussion.md).

## 43. No VR headset until after stage 1 (2026-12-23)

Decide then whether one is worth having as a development tool, before spending on projectors.

**Reason:** there is nothing to look at in one until the simulated room and some effects exist.

## 44. Lasers first, then petals, on "I Feel Love" (2026-12-23)

The initial version uses "I Feel Love", with laser shapes first, then petals and the transitions between the two. Fire moves to later, with a track of its own. Changes decisions 12 and 39, and stage 1 of [plan.md](plan.md).

**Reason:** the user suggested the track, which suits both petals and lasers. Lasers are simpler to build, test creative control (decision 26) straight away, and need only a tracked skeleton.

## 45. Track analysis in the repo, songs outside it (2026-12-23)

Songs stay in `D:\music\ProjectAwesome`, and the analysis refers to them by file name. The analysis is kept as notes in `_notes/tracks/`, and as a data file the app reads in `unity/Assets/StreamingAssets/tracks/`.

**Reason:** the analysis is small text that may be corrected by hand, so its history is worth keeping. The songs are large and copyrighted.

## 46. Coding starts, with spirograph figures first (2026-12-23)

The user gave the explicit instruction to start. The first laser effect is glowing, looping figures whose size, spin and complexity follow the person's movement. Beams fanning out across the walls can follow.

**Reason:** they are the best test of whether the person feels in control.

## 47. Webcam tracking next, with the external webcam (2026-12-24)

Webcam tracking (step 1.2) comes before the full-screen app. It uses the user's external webcam, not the laptop's own.

**Reason:** the user will often use an external monitor with the laptop closed.

## 48. The first laser avatar (2026-12-24)

The user agreed to Claude's outline for a first attempt, to be judged by trying it:

- A few flowing laser lines, not a stick figure, with fainter copies trailing behind.
- Life-sized, facing him like a mirror image, just behind the front wall.
- Dimmer than the figure his hands shape, and behind it. The figure follows his real hands, not the avatar's (decision 41).
- Parts the camera cannot see fade out instead of being guessed.
- It shares the colours and beat of the music, more gently than the figure.
- It fades in and out with the person for now, and a key turns it on or off. Forming from the room and dissolving back into it comes with the petals.

## 49. A more alive avatar, with colours of its own (2026-12-24)

The avatar should be more alive, with a more complex and dynamic design. It can still be stylized. Its colours flow and change as the main effect's do, but are not always the same as them. How to judge the two palettes is left to Claude. Changes decision 48, where the avatar shared the figure's colours.

**Reason:** the user's choice after trying the first avatar. It should flatter (decision 33).

## 50. Flowing hair, and no star in the chest (2026-12-24)

The avatar's hair hangs down and flows round the head and shoulders, with a little upward lift at the roots so that it does not look limp. It flows when the head and body move, and can windmill as in headbanging. This replaces the flame-like crown. The star in the chest is removed.

**Reason:** the user's choice after seeing the livelier avatar (decision 49).

## 51. How the petals will work (2026-12-24)

The user agreed to Claude's outline, to be judged by trying it:

- The avatar is made of thousands of separate petals: dense at the head and body, looser at the edges, with strays always drifting round it. They are soft and tinted, and catch the light instead of glowing. The long hair stays, as streams of petals. (Since then about shoulder length, decision 53.)
- Moving quickly sheds petals, only from the part that moves. They fly the way they were thrown, then curl back. Being still settles them. (Claude is least sure of this part. It is easy to reverse.)
- When petals take over, the hands act like wind on the petals in the air, in place of the laser figure.
- Lasers to petals: loose petals drift in, then gather from the head down as the light fades. Petals to lasers: they blow away and leave the lines behind. The music decides when, and the person shapes how: gentle movement dissolves, sudden movement bursts.
- On "I Feel Love": lasers at first, with a few stray petals from verse 1; petals at 1:35; lasers at 1:54; petals at 2:51; blown away at 3:17; gathering slowly from 4:13, fullest at 5:01; scattering for good at 5:27. A few big changes, not one with every phrase.
- Order: the petal avatar with a key to switch; then the transitions, first on the key and then with the music; then the hands as wind. He tries each part.

**Since refined:** all of it is built. Colours are now in decisions 56, 57 and 59, the change of the laser figure in 58, and the timing in 60: petals start to gather about 5.5 s before the first "love" of choruses 1 and 2.

## 52. Fewer petals, and hair and a face that are not dog-like (2026-12-24)

The petal avatar should have fewer petals, because it looked too solid and tightly packed. Its hair looked like a spaniel's ears, and its face was a bit dog-like too, so both should change.

**Reason:** the user's choice after seeing pictures of the first version (decision 51). Otherwise, "the petals look good". How to change the hair and face was left to Claude; see session 10 in [discussion.md](discussion.md). The face was then toned down by decision 53.

## 53. A more unisex petal avatar, with less facial definition (2026-12-24)

The face should be less defined, and the figure look more unisex. Refines decision 52.

**Reason:** the user's choice after seeing the test pictures, where the face had a lot of definition and looked quite female.

## 54. A lighter head on the petal avatar (2026-12-24)

The face may be more solid than the body, but much less than it was. Refines decisions 52 and 53.

**Reason:** the user's choice after trying it himself: the figure seemed top-heavy.

## 55. The music changes the avatar, and the S key stays (2026-12-24)

The avatar changes between light and petals by itself, at the points in the song agreed in decision 51. The S key still changes it by hand.

**Reason:** the user asked for both. What S does when the music has its own plans was left to Claude: it holds until the next point where the music changes the avatar.

## 56. Transitions happen in the colours of what is coming (2026-12-24)

**Working direction.** The user has tried it with petals, and says it looks so much better and feels right. The effects of a transition use the colour scheme it leads to, not the one it leaves. It was raised for the change to petals, and the user expects it to apply to other transitions too.

**Reason:** the user's, after trying the transitions (decision 55). The build-up is great, but red and orange petals gathering into a blue avatar felt wrong.

## 57. The first petals are blossom colours (2026-12-24)

The first change to petals on "I Feel Love" goes to pink, red and orange instead of blue, and the other colours are re-ordered to suit.

**Reason:** the user's choice, because those colours suit blossom better.

## 58. The laser figure breaks up into petals, and the hands become wind (2026-12-24)

When petals take over, the avatar gathers fully first. A split second later, the laser figure suddenly breaks up into petals, which scatter into the room. The hands then stir them as wind: a sweep makes a gust that can travel round the side walls, circling makes a whirlpool, gentle movement lets them drift, and still hands leave them floating. When the light returns, the petals blow away and the figure comes back. Fills in the third part of decision 51.

**Reason:** the user agreed to Claude's outline of the wind. The breaking up was his idea ("that would be cool!"), and it also supplies the petals to stir. The order was his too: in the first version both happened at once, and he thought it better for the figure to burst afterwards.

## 59. Natural petal colours throughout (2026-12-24)

All the petal transitions use colours that petals have, and not blue. Extends decision 57. Agreed for "I Feel Love": chorus 2 soft pink and white, like cherry blossom, and chorus 3 rose red with gold.

**Reason:** the user prefers it, though he says it is not terribly important.

## 60. The burst comes on the word "love" (2026-12-24)

In the choruses of "I Feel Love", the laser figure bursts into petals on the word "love" of the first "I feel love", and rapidly. Refines decision 58.

**Reason:** the user's choice after trying it. Bursting after the avatar has formed was a lot better, but came too late.

## 61. Song analysis looks for the key beats (2026-12-24)

Analysing a song should try to find its key beats, meaning the exact moments a listener waits for, and not only its tempo and sections. Big transitions can then land on them. "Love" in "I feel love" is the first example. How to look for them is under Method in [i-feel-love.md](tracks/i-feel-love.md).

**Reason:** the user's, after trying the burst on "love" (decision 60): landing on the right key beat makes a lot of difference.

## 62. Palms together opens the menu of songs (2026-12-24)

Holding the palms together in front of the chest opens the menu for choosing a song. It replaces both hands on the head, from the starter gestures of session 1 (decision 27). The N key stays.

**Reason:** the user's, after trying it: he liked it, and it is better than hands on the head.

## 63. In the choruses, the flames come in on the word "God" (2026-12-25)

In "The Vengeful One", the first fire (0:28) stays as it is. After that, the flames come in on "God" in "I am the hand of God", and not at the start of the chorus. The flames on the avatar should also be a bit more extreme than they were, without going too crazy.

**Reason:** the user's, after trying the song. Like "love" (decision 60), it is a key beat (decision 61).

## 64. Something in the room gathers on the avatar before it catches fire (2026-12-25)

In the choruses of "The Vengeful One", something in the room comes together on the avatar from the start of the chorus, as the petals do. The avatar still bursts into flame at one moment, on "God" (decision 63).

**Reason:** the user's, after trying the fire on "God". That it should be sparks is Claude's choice, for him to judge.
