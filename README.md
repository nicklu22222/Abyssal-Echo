# Abyssal Echo

**A 2.5D submarine maintenance sim set under the ice of Europa, built in Unity 6 and shipped as a WebGL game by a four-person team.**

You run *Echo-4*, an ageing maintenance submarine carrying cargo between a shrinking chain of relay stations 150 years from now. Nothing is trying to kill you: corrosion, flooding and a power budget that never quite stretches far enough are the opposition. The game is about keeping an old machine running.

▶ **Gameplay video:** https://youtu.be/B7ERqVEYx58

![Active leak spray during gameplay](Documentation/Media/LeakSpray_Gameplay.gif)

## Gameplay

- **Two-deck interior, 2.5D movement.** A fixed, slightly angled view into a fully 3D submarine. The player moves in four directions on each deck and climbs ladders between decks, and never leaves the vessel.
- **Leaks, flooding and repair.** Hull breaches flood individual compartments. The player finds the leak, welds it with a battery-powered tool, then routes power to a pump to drain the remaining water.
- **Power routing.** Four interdependent subsystems draw from one power budget that cannot satisfy all of them at once.
- **Hull, oxygen and supplies.** Hull integrity and oxygen degrade over a voyage. Scrap earned on the way buys hull patches and oxygen at docking stations.
- **Story mode** runs four legs (Vent Alpha → Relay 5 → Relay 9 → K-12 Listening Post → Vent Terminus) driven by a quest graph, with a checklist that keeps unfinished objectives highlighted. **Endless mode** generates an unbounded route with rising hazard density. Both share one save slot written at each docking.
- **ECHO**, the submarine's ageing maintenance AI, delivers the story through diegetic console text and radio traffic rather than cutscenes.

## Graphics and Effects

All shaders are handwritten Cg/HLSL vertex/fragment programs in Unity's Built-in render pipeline (no Shader Graph or Surface Shaders).

| Effect | What it does |
| --- | --- |
| Floodwater geometry and lighting | Animated wave deformation of each flooded compartment's water surface, with matching lighting |
| Flooded underwater post-processing | Screen-space distortion, blue tint and caustics when the player is submerged |
| Directional visibility and occlusion | A vision cone darkens everything outside the operator's field of view, with occlusion by walls |
| Interaction-point hint pulse | A pulsing highlight on objects linked to the current task |
| Particle systems | Blue water spray from active leaks and electrical sparks from faulty junction boxes |

Details, screenshots and parameters are in [REPORT.md](REPORT.md#shaders-and-special-effects).

## Team and Roles

| Role | Member |
| --- | --- |
| A — Gameplay, visibility shaders and integration | Yunxuan Zhu ([@yunxuanzhu4830](https://github.com/yunxuanzhu4830)) |
| B — Resources and power systems | Zoey Li ([@Zoey11187](https://github.com/Zoey11187)) |
| C — UI, audio and supply systems | Haohan Gong ([@Ghh20102](https://github.com/Ghh20102)) |
| D — Environment, floodwater and integration; story and level design | Nick Lu ([@nicklu22222](https://github.com/nicklu22222)) |

My own (D) contribution covers per-compartment flooding, pump drainage and the water-surface shader ([CompartmentFloodController](Assets/AbyssalEcho/Environment/Scripts/CompartmentFloodController.cs), [FloodingEnvironmentController](Assets/AbyssalEcho/Environment/Scripts/FloodingEnvironmentController.cs), [WaterSurfaceDriver](Assets/AbyssalEcho/Environment/Scripts/WaterSurfaceDriver.cs)), the story and level sections of the design document, the environment/water part of the user evaluation, and final integration fixes driven by that evaluation. The full breakdown is in [REPORT.md](REPORT.md#summary-of-contributions).

## Process

The project went through the full cycle from design to evaluated release:

1. **Design:** a complete [Game Design Document](GAME_DESIGN_DOCUMENT.md) covering story, mechanics, level progression, art and audio direction, UI, technical stack, team process and risk planning.
2. **Prototype:** a greybox interior with one leak, one repair and one power control, used to test the core loop before adding content.
3. **Full game:** systems built as separate modules (A–D) with defined interfaces, then integrated in one gameplay scene.
4. **User evaluation:** a think-aloud study and questionnaire with ten participants, with every design change traced back to an observation ([evaluation records](Documentation/Evaluation/2026-10-21/README.md), [test kit](Documentation/USER_EVALUATION_KIT.md)).
5. **Release:** a responsive WebGL build that fits the 16:9 game into smaller browser windows.

## Running the Project

1. Open the project with **Unity 6000.3.18f1** (Unity 6.3, Built-in render pipeline).
2. Open `Assets/StartScene.unity` (the menu, build index 0) and press Play. `Assets/GameScene.unity` holds the full submarine gameplay.
3. To build for the browser, use **Abyssal Echo / Release / Validate Committed StartScene** to check the setup, then `FinalSubmissionTools.BuildWebGL` for a WebGL release build.

### Controls

| Action | Input |
| --- | --- |
| Move | `W` `A` `S` `D` |
| Interact / weld (click once; right-click cancels) | Left click |
| Torch | `F` |
| Emergency hull patch | `R` |
| Pause, settings and help | `P` / `Esc` |
| Optional review shortcuts (jump to a run or preview the ending) | `F10` |
| FPS readout | `F3` |

## Repository Structure

| Path | Contents |
| --- | --- |
| `Assets/AbyssalEcho/Scripts/` | Gameplay systems: events and quests, player, power, resources, UI |
| `Assets/AbyssalEcho/Environment/` | Flooding, water surface and underwater post-processing module ([module notes](Assets/AbyssalEcho/Environment/README.md)) |
| `Assets/AbyssalEcho/Shaders/`, `Assets/Shaders/` | Vision cone, occlusion, hint pulse and particle shaders |
| `Assets/AbyssalEcho/Editor/` | Scene builders and release/validation tools |
| `Documentation/` | Evaluation kit, study records, environment validation and gameplay media |
| `Tools/` | Python helpers for textures, FBX processing and report GIFs |
| [GAME_DESIGN_DOCUMENT.md](GAME_DESIGN_DOCUMENT.md) | Full game design document |
| [REPORT.md](REPORT.md) | Evaluation plan and results, shader explanations, contributions, references |

## Credits

3D equipment and character models were generated with Tencent Hunyuan 3D; the hull and compartment layout are generated procedurally in code. Sound effects and ambience come from [Pixabay](https://pixabay.com) under the Pixabay Content License. The Inter font by Rasmus Andersson is used under the SIL Open Font License. Further references are listed in [REPORT.md](REPORT.md#references-and-external-resources).
