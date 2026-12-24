# Tracking options

Researched by web search on 2026-12-22. The MediaPipe plugin was installed and tested on 2026-12-24 (below). No depth camera has been tried or priced. Stage 1 uses the webcam (decision 28); a depth camera follows in stage 2.

## Webcam tracking is feasible

- Google MediaPipe Pose estimates 33 body points in 3D from an ordinary camera, tracks one person by default, and can optionally output a body outline (mask). https://developers.google.com/edge/mediapipe/solutions/vision/pose_landmarker
- The user has two webcams, the laptop's own and an external one. We use the external one (decision 47).

Two ways to use it in Unity:

| Route | For | Against |
|---|---|---|
| Community MediaPipe plugin, v0.16.3 was the newest seen. https://github.com/homuler/MediaPipeUnityPlugin | Offers more MediaPipe features, including Holistic (body, hands and face) | Windows support described as experimental; ready-made version uses the CPU only, though that leaves the graphics card free for effects |
| Unity's own BlazePose sample, for Unity 6. https://huggingface.co/unity/inference-engine-blaze-pose | Published by Unity, runs inside Unity | Body points only as far as confirmed; no hands, outline or webcam sample confirmed |

The plugin is in use, and works well so far. Unity's sample remains the fallback, and has not been tried.

## The plugin in our project (tested 2026-12-24)

- `tools/get-mediapipe.ps1` downloads version 0.16.3, checks it, and keeps only the Windows library, the scripts and the three body models (68 MB of files, ignored by git).
- `PoseTracker` runs it on a thread of its own, and skips to the newest picture. `Webcam` looks after the camera, and `TrackingPanel` draws the stick figure. `BodyPose` in the core holds the 33 points, with a confidence for each.
- Time for each picture on the laptop's processor: lite 16 ms, full 24 ms, heavy 83 ms. We use full (`poseModel` in `settings.json`). Drawing stayed at 60 frames a second.
- From a picture reaching the app to its pose being used: about 33 ms. The camera's own delay comes on top, and has not been measured.
- MediaPipe's test photo came out right, with left and right as in a mirror. Pressing Play twice in the editor works.
- The external webcam, "1080P FHD USB Webcam", is chosen by name in `settings.json` (`camera`). If it is missing another camera is used until it returns. This switching has not been tried with real cameras, nor has closing the laptop's lid.
- That webcam gave only 15 pictures a second, though it offers 30 at 1280 x 720. Probably it slows down in low light: at that size its uncompressed format offers 10, so a slow USB connection does not explain it. Not confirmed. More light is the first thing to try.
- MediaPipe smooths the points itself between pictures, so they are not truly raw.

## How the hands control the lasers (2026-12-24)

- `HandBody` in the core turns the wrists into a `BodyInput`. `HandsOrMouse` lets the mouse work beside it.
- Everything is measured from the shoulders in shoulder widths, in the picture and not in estimated depth. So distance from the camera should not matter, and hips and legs can be out of sight.
- A lost hand fades out of control instead of jumping. If both are lost, the figure stays where it was left.
- Light smoothing only (0.04 s, and 0.06 s more in the figure), because the user saw very little jitter.
- Pointing is limited at the sides so that the figure stays on one monitor. This must change for the real room.

- The user tried it on 2026-12-24: "It works and feels great - already so much better than the mouse."
- He has also tried it standing up, further from the webcam: much better than sitting down, and "it really felt like I was in control". (Claude's view: judge changes standing back from now on.)

## How the avatar follows the body (2026-12-24)

Tested with a made-up person, and tried by the user on 2026-12-24, at each stage: "looks great". Its design is in decisions 48 to 50.

- `Shoulders` in the core measures the body from the shoulders, for the hands and the avatar alike. `AvatarBody` turns the pose into a life-sized shape and `AvatarLines` turns that into lines. `AvatarEffect` draws them. The numbers to tune are at the top of each.
- It uses places in the picture, not `BodyPoint.Metres`, which is measured from the hips and may be poor when they are out of sight. So the avatar is flat: an arm reaching forward only looks shorter.
- A part counts as unseen if its confidence is low or it is outside the picture. It fades, and hangs loosely from the part above it.
- The camera's height and tilt are unknown, so crouching and rising are measured from the usual height over the last 10 s or so. A long crouch will slowly come back up.
- Points are smoothed by 0.05 s. Each echo in the trail follows the one before by 0.05 s where the person is still, up to 0.12 s where they move fast.
- Each part has an energy from 0 to 1, taken from its speed: 0 below 0.25 m/s, so that wobble in the tracking does not count, and 1 at 2.4 m/s. It rises in 0.07 s and falls in 0.7 s. It sets how wide, bright and rippling the strands are there, and how strongly the echoes show. If the avatar seems restless or sluggish with the real webcam, tune these first (`AvatarBody`).
- `AvatarHair` simulates 26 strands with weight and momentum, which fall against the head and shoulders. Length, gravity, lift and drag are at the top of the file. Gravity is about half the real thing, so that ordinary movement makes it fly. Anything that pushes one part of a strand must push back on its neighbours: an early version did not, and its tips whipped about for ever with the head still.
- The head's tilt is limited, so that bowing below the shoulders does not turn the head upside down.
- `AvatarStreamers` remembers where the hands and feet have been for 1.2 s, for the ribbons.
- `AvatarPetals` gives each petal a home on a simple solid body built round the same joints. About 55% of the petals can be thrown off, by a part that is both lively and faster than 0.6 m/s; the rest never let go, so the figure is not lost. The numbers to tune are at the top of the file. Petals of one even warm tint looked like bare skin on a mannequin, so neighbouring petals differ in colour.
- Changing between light and petals (session 11): `AvatarChange` decides how much of the avatar should be petals, from the music, the S key and how lively the person is. `AvatarPetals` moves them. Each petal has its own point in the change at which it comes (head first) and goes (starting on the right, where the wind blows). The light of each part of the body fades as petals cover it, so the two always fit together, even if the change is reversed half way. Petals and light have separate colours (decision 56).
- The hands as wind (session 12): `AirField` is a thin layer of simulated air wrapped round the person, which each hand pushes where it points. `HandBody` now gives each hand's direction as well as the point between them, and the mouse counts as a right hand. A hand that is lost, found again or jumps makes no wind. The numbers to tune are at the top of `AirField.cs`: `HandGain` for strength, `HandReach` for size and `FadeSeconds` for how long the air keeps moving.
- `FigureBreak` decides when the laser figure bursts: at the moment the track file gives (`burst`), if at least 90% of the avatar's petals have landed. Where the track gives none, as with the S key, it goes on the next beat after 98% have.
- `LoosePetals` holds the 1,500 petals the laser figure breaks up into. One table says where along the line it gives way, and both the light and the petals follow it, so they always match.
- Petals off the body keep to a ring 2.1 to 3.2 m from the person, and never come nearer than 1.6 m, so they pass from wall to wall and not through the person. Tests check that, and that none jumps in view.
- `AvatarHair.Mane` turns the light avatar's hair (0) into the petal avatar's (1), and can change while in view. It is not longer, but looser, more uneven, and combed and blown to one side.
- What went wrong in the petal figure, for later avatars: dark flaps of hair either side of a pale face look like a spaniel's ears; petals placed by chance leave dark holes that look like a nose, so the face is evenly covered; hair standing out all round looks like a sunflower; petals seen edge-on look like splinters; and clear features, a narrow waist and very long hair make it look female.
- Fire (session 13): `AvatarFire` remembers where the joints were for the last 160 steps of 1/60 s, and the `Fire` shader draws flames that trail from them. The arms count as crossed when the wrists have passed each other by 0.10 m on the avatar, and are held there for 0.8 s. If it lights by accident, tune `HoldSeconds` and `CrossedBy` at the top of the file first.
- Painting (session 13): the numbers to tune are at the top of `Garden.cs`: `PlantBelow` (how low a hand must point, in metres), `SlowSweep`, `FastSweep`, `ClimbReach` and `ClimbSpeed`. For throwing fireworks they are at the top of `Fireworks.cs`: `ThrowSpeed` (2.4 m/s at the wall) and `HardThrow`.
- Metal effects (session 14): the numbers to tune are at the top of each file. `Lightning.cs`: `StrikeSpeed` (how quickly a hand must come down, in metres a second at the wall) and `SureReach`. `WallFire.cs`: `HandWidth`, `RiseSeconds`, `FallSeconds` and `WaveSweep`. `Cracks.cs`: `HandReach`, `HandGrowth` and `AloneGrowth`. `Wings.cs`: `Stiff` and `Damping`. `Embers.cs`: `SwirlPerMetre`.
- Backing dancers (session 13): `Dancers` keeps the avatar's lines for about the last 2 s and draws them again on the other walls, so they cost very little. They appear only while the avatar is light, not petals.
- Keep raw tracking data available for recording (see smoothing, below).

## Limits of the webcam stage

- Needs a lit room.
- Depth is estimated from a flat image, so left/right and up/down should be better than towards/away.
- The person must face the camera and stand far enough back for their arms to stay in view.
- Painting uses the hand's position in the picture, not true pointing at a wall. The hand must be held out from the body, so that an arm hanging down paints nothing (`HandPoint.Reach`).
- Movements can be recorded with R and played back with Y (`Recording`, session 13). Only the points of the body are kept, never pictures. The plain text files are in `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Project Awesome\recordings`, outside the repo. Since session 14 each file name ends with the song, and Y plays the latest one made with the song that is playing. Older files count as "I Feel Love".
- The camera's own delay is unknown until measured. The rest is given above.

## Principle

All tracking sources (webcam, depth camera, recordings, mouse) feed the same internal body data, so effects do not care which is in use.

## Depth cameras: overview

- Depth cameras supply their own infrared light, so a dark room is not a problem in principle.
- Orbbec Femto Bolt: developed with Microsoft as the alternative to the Azure Kinect, with the same depth modes. Listed depth range 0.25-5.46 m depending on mode. Several can be hardware-synced.
- Microsoft's Body Tracking SDK runs on it through Orbbec's K4A wrapper, but Orbbec does not support that SDK. Long-term risk to check.
- Not yet found: maximum number of people, body-tracking range, end-to-end latency.
- Sources: https://www.orbbec.com/products/femto-bolt/ and https://doc.orbbec.com/
- Several people can be followed at once, each with an ID. No stated maximum was found. https://learn.microsoft.com/en-us/azure/kinect-dk/get-body-tracking-results

## Depth cameras: fingers and facing

- Femto Bolt / Azure Kinect narrow, full-resolution depth mode: 640x576 over 75x65 degrees, 0.5-3.86 m. A lower-resolution mode reaches 5.46 m. Source: https://learn.microsoft.com/azure/Kinect-dk/hardware-specification
- Claude's estimate from those figures: at 2.5 m one pixel covers about 6 mm, so a finger is only about 3 pixels wide. Hand position and large hand shapes look plausible; precise fingers do not.
- Leap Motion Controller 2 tracks fingers in detail, but only from 10 to 110 cm. Source: https://www.ultraleap.com/datasheets/leap-motion-controller-2-datasheet_issue13.pdf
- No single device found that does both whole-room body tracking and precise fingers. The search was not exhaustive.
- Facing: Azure Kinect skeleton reportedly includes nose, eyes and ears (secondary source), so head direction should be derivable. Reliability when facing away from the sensor is unknown.

## Fine control: the main risk (Claude's assessment)

- A webcam may give no finer control than the old Kinect, especially in depth. Stage 1 can show whether the experience is fun, but should not be used to judge how good control can get.
- Poor control can come from the sensor (noise, delay, hidden limbs) or from how its data is used (too much smoothing, all-or-nothing gestures). The second is ours to fix.
- Suggested tests: hold a hand still and see how much the point wanders; trace a slow line along a wall; measure the delay from movement to picture; count missed and accidental gestures.
- Run the same tests on webcam and depth camera. Buy a depth camera from somewhere with returns, and test it before buying more hardware.
- If one depth camera is not enough, options include a second one, or a small wearable device (the user would prefer not, see decision 32).

## Smoothing, direction and momentum

The user has a memory, possibly unreliable, that the Kinect data was jittery, and that smoothing it lost the finer control. The user agrees smoothing is a likely culprit.

Claude's suggestions (not agreed):

- Use smoothing that adapts to speed: strong when a hand is nearly still, where jitter shows, and light when it moves fast, where delay shows. The "One Euro filter" is a well-known example.
- Different uses need different treatment: steady for pointing, quick for throwing, and slow for facing direction. Avoid one smoothing setting for everything.
- Keep the raw data and record it, so different methods can be compared on the same movement.
- Use the tracker's confidence in each point, where available, so a hidden hand does not cause wild jumps.
- Throwing: work out speed and direction over a short stretch of movement around the release, not from two frames, because jitter is exaggerated when calculating speed. The effect inherits that momentum.
- What counts as the moment of release (a sudden slowing, a straightened arm, an opening hand) is to be found by experiment.
