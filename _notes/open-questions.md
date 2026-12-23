# Open questions

Remove a question once it is settled, and record the outcome in [decisions.md](decisions.md).

## Setting

- What are the room's size and ceiling height, and can it be cleared or made dark?
- When moving to projection, which surfaces come first?
- What would be a firm upper limit on cost? (Thousands of GBP is a tentative guess.)

## Plan

- Is there anything else to discuss before coding starts?
- Where do music-led mode, the track timelines, effects that transform (such as flowers into fireworks), the avatar coming and going (decision 41) and the laser effect go in the order of work? They are not in [plan.md](plan.md) yet, apart from the petals and fire transition.
- Is a VR headset worth having as a development tool, to judge the simulated room before buying projectors? (Claude suggests deciding after stage 1; see session 4 in [discussion.md](discussion.md).)

## Experience

- Besides the music (decision 35), what can make one avatar change into another: a gesture, the menu, a change of world?
- How do music-led transformations (decision 35) fit with the avatar being the person's choice (decision 23)?
- For the "seeing yourself" avatar, how to get a good image in a dark room?
- How is the avatar summoned and dismissed (decision 41; crossing the arms is one suggestion, but it also lights the fire), and does it gather when the person is still? The balance between avatar and room effects needs judging in a real room, not only on a monitor.
- Where does the avatar appear? Everywhere, or where the person is facing (user likes this, undecided)?
- How does the person choose between the three modes (decision 37)?
- Is pointing precise enough to pick out one effect and manipulate it? If not, gestures conduct everything in the room (the user leans this way for many gestures). To be tested with real tracking.
- How much should the avatar exaggerate or polish a person's movement before it stops feeling like them?

### To settle by trying them out

- Which gestures, and what does each do? (Starter set in [discussion.md](discussion.md).)
- How does the system know when the person is painting, and when they are only moving?
- How long do painted things last?
- Are hand trails always on? How does a transformation end?
- For the petal figure, what makes it gather and what makes it scatter: moving, stillness or something else?

## Music playback

- How should tracks be grouped once there are more than about ten: album, mood, world?
- Is a phone wanted as a backup control?
- How does the person open the menu without doing so by accident?
- Streaming or live audio later?
- Which track to use first, for the fire? (Claude suggested a strong beat and clear changes.)
- Which track to use for the petals and the transition? (The user will look for one.)

## Technical (later)

- Which tracking devices, how many, where to place them, and is the latency good enough?
- Which depth camera to buy for stage 2, and at what price?
- Which webcam tracking route: the MediaPipe plugin or Unity's own version? (Settle by trial, see [tracking.md](tracking.md).)
- If someone else walks in, how does the system decide who the performer is?
- Are simple hand shapes enough, or are precise fingers essential?
- How reliably can facing direction be detected, especially facing away from the sensor?
- How many projectors, and how to handle people's shadows?
- What computer?
- Are the graphics created as one 3D space, with the walls and ceiling as views of it? (Suggested by Claude in session 1, raised again by the user in session 4, not yet formally agreed.) If so, is the perspective fixed for the centre of the room, or does it follow the person's head?

## Later phase: musical instrument

- How to play deliberate, separate notes rather than constant glissandi?
- How does the looper work by movement alone?

## Fine control

- How will we judge whether control is good enough? (Suggested tests in [tracking.md](tracking.md).)
- What marks the moment of release when throwing an effect?
