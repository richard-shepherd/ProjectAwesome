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
- Performance on the current laptop

## Approach (tentative, along with Unity)

- Unity 6, with C# and particle effects written as compute shaders (text programs that run on the graphics card), rather than VFX Graph
- Keep tracking behind our own interface, so the add-on or device can be replaced
- Fully custom code offers slightly more control, but means building character animation, 3D scenes, audio playback and multi-display output ourselves

Unreal, TouchDesigner and Godot were not researched in depth.

## Set up for stage 1 (Claude's choices, 2026-12-23)

- **Unity 6000.3.31f1**, the 6.3 long-term version. 6.7 is newer, but its first long-term release was only days old.
- **Built-in render pipeline**, for simplicity. Our shaders make their own glow, so no post-processing is needed.
- Figures are drawn as ribbons built on the processor. Compute shaders are not needed until the petals.
- Unity was not installed when the first code was written. It was compiled against reference libraries, and the core was tested outside Unity. The shaders had not been compiled. See [first-run.md](first-run.md).
- To compile without opening Unity: a temporary `netstandard2.1` project outside the repo that includes `unity/Assets/**/*.cs` and references the package `UnityEngine.Modules` 6000.3.31 from `https://nuget.bepinex.dev/v3/index.json`. This does not check shaders.
- The laptop has an RTX 2060 Max-Q, but its screen (3840x2400) is driven by the Intel graphics. Check that Unity uses the NVIDIA card.
