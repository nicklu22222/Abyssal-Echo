# Abyssal Echo — Development and Evaluation Report

## Table of Contents

- [Evaluation Plan](#evaluation-plan)
- [Evaluation Report](#evaluation-report)
- [Shaders and Special Effects](#shaders-and-special-effects)
- [Summary of Contributions](#summary-of-contributions)
- [AI Assistance Declaration](#ai-assistance-declaration)
- [References and External Resources](#references-and-external-resources)

## Evaluation Plan

### Original plan

The team agreed to think-aloud observation and a post-play questionnaire in
Zoom on 7 October 2026. This section records that original plan; actual sessions,
changes in coverage and subsequent feedback appear in the Evaluation Report.
The intended experience was understandable but tense submarine maintenance,
with decisions about repairs, drainage, power and survival.

### Goals and methods

The plan asked whether new players could identify and reach leaks, understand
repair versus drainage, make limited-power decisions, and recover from faults.

- **Think-aloud observation: five participants (O01–O05).** Observe actions and
  ask neutral questions about expectations and confusion. Record assistance.
  Speaking can affect pace, so timings are diagnostic rather than natural-play
  performance benchmarks.
- **Post-play questionnaire: five different participants (Q01–Q05).** Let
  participants play normally, then collect ratings and open explanations about
  clarity, pressure, available choices and enjoyment. This complements behaviour
  with perceived experience. The custom survey is not SUS or NASA-TLX.

Recruitment was planned through adult peers/contacts outside the team, with an
interest in atmospheric/survival/management games and differing gaming experience.
Developers, previous prototype testers and an excluded pilot were not to count
toward the ten participants. Participation was voluntary, with separate consent
for recordings and anonymous public records.

### Planned tasks and procedure

The planned test used one frozen release WebGL build, identical initial
conditions and the normal Start voyage route, not review/debug shortcuts.
The common briefing described the cargo-delivery goal, WASD/mouse-facing,
left-click interaction and click-once welding while staying still. Only the
observation group was to receive think-aloud instructions. Moderators would
avoid revealing targets or optimal strategies and log any extra help.

| Task | Intended coverage | Completion evidence |
| --- | --- | --- |
| T1 / Run 1 | Find and repair a leak; dock, consider supplies and depart | Real repair closes the leak and normal docking/departure allows continuation. Buying supplies is optional. |
| T2 / Run 2 | Allocate limited power and recover from a fault | A power choice changes system behaviour and the failed bus is restored. |
| T3 / Run 3 | Manage flooding/life support and attempt delivery | Delivery, failure or timeout is recorded alongside interpretation of danger. |
| T4 / Conditional retry | Resume after a natural failure | Retry restores play; otherwise not applicable. |
| T5 / Presentation | Adjust volume, try fullscreen and resume | Settings are usable and play continues. |

The planned allowance was 20 minutes of play, plus five minutes each for
briefing and questionnaire/debrief. Participants could stop at any time.
Incomplete and unreached tasks were to remain in the results, without debug
skips. A pilot was planned to check instructions and duration.

### Planned records and analysis

Record participant ID, build/URL, device/browser, experience, task outcomes,
help, route/interaction difficulties and first-repair timing. Repair timing
requires an observable leak start and closure; missing timings are not zero.
Ordinary exploration is not automatically an error.

Combine behaviour with neutral explanations of expectations and system changes.
Summarise task counts with valid denominators and survey items separately.
Exclude N/E rather than treating it as a neutral answer. Group comments into
navigation, controls, feedback, decisions and pacing; retain uncertainty about
causes. The implemented questionnaire and its Q2a amendment are preserved in the
[evaluation kit](Documentation/USER_EVALUATION_KIT.md).

Prioritise blocked tasks and recurring confusion. Record evidence, interpretation,
smallest appropriate change and a task-specific retest. Separate versions and
initial participants from follow-up/retest records.

### Planned timeline

| Stage | Planned activity |
| --- | --- |
| Planning | Agree the plan, allocate work and verify the integrated deployed game. |
| Study | Pilot the procedure and conduct the two five-person groups. |
| Analysis and final preparation | Analyse findings, implement focused changes and retest affected tasks. |

### Responsibilities

The following work packages record the planned division of evaluation effort,
not proof of who hosted a particular session. They differ from historical
GDD-writing roles.

| Evaluation work package | Owner | Evaluation responsibility | Planned sessions |
| --- | --- | --- | --- |
| A — Mechanics/decisions | Yunxuan Zhu (yunxuanzhu4830) | Review power/progression/supply/retry tasks and analyse decisions/comprehension. | O01, Q01, Q02 |
| B — Coordination | Zoey Li (zoey11187) | Coordinate recruitment/consent and build consistency; assemble findings and the improvement log. | O03, O04, Q04 |
| C — UI/audio/questionnaire | Haohan Gong (`Ghh20102`) | Review survey/settings tasks and analyse UI/audio feedback. | O02, Q03 |
| D — Environment/water | Nick LU (`nicklu22222`) | Prepare leak/route/flooding tasks; analyse readability/access and verify related changes. | O05, Q05 |

D's analysis covered relevant records across both groups, not only the planned
D-hosted sessions. On 21 October Nick compiled the anonymous study results and
implemented the interaction/orientation changes below. The shared kit and
[initial study tables](Documentation/Evaluation/2026-10-21/README.md) support
the report.

## Evaluation Report

### Main finding and design response

The main usability problem was the gap between **knowing the objective and
recognising how to act on it**. In the initial questionnaire, next-action
understanding had a median of 3/5, but locating the repairable leak had a median
of 1/5. Observation records showed players trying plausible pipes, hatches or
nearby equipment without confirmed repair.

We therefore prioritised target identity, interaction feedback and orientation,
rather than adding mechanics or globally brightening the submarine. Two
additional players subsequently reported completing leak discovery and the
first leg on a pre-revision version, without shortcuts, but still found the
overall flow unclear. This adds an important distinction: a task can be
completed while its sequence and next steps remain poorly communicated.

### Actual study and questionnaire results

On 21 October 2026, five think-aloud participants (O01–O05) and five different
post-play questionnaire participants (Q01–Q05) tested the opening. Ages were
19–29: two aged 18–20, three aged 21–24 and five aged 25–29.

The initial ten sessions used Windows/Chrome WebGL, Unity 6000.3.18f1 and commit
`a83d3af75919926a3070b06438215f227380ab78`. Each started from the menu, explored
movement, torch and device interaction, then paused. Actual coverage was short
opening exploration rather than the planned full-voyage procedure. All ten
initial T1 records remain incomplete, with no confirmed first repair; T2/T3
were not reached. These outcomes describe those records, not every player's
ability to complete Run 1.

The administered questionnaire added Q2a to assess movement without requiring
ladder use. Agreement items use 1 = strongly disagree to 5 = strongly agree;
Q8 uses 1 = very low to 5 = excessive pressure.

| Item | Valid n / 5 | Median | Range |
| --- | --- | --- | --- |
| Q1: understood the next action | 5 | 3 | 3–4 |
| Q2a: movement alone was easy | 5 | 3 | 2–3 |
| Q3: could locate the repairable leak | 5 | 1 | 1–2 |
| Q8: pressure | 5 | 2 | 2–3 |
| Q9: meaningful options | 5 | 2 | 2–2 |
| Q10: enjoyed this short session | 5 | 2 | 2–3 |
| Q2, Q4, Q5, Q6, Q7 | 0 each | unavailable | all N/E |

N/E answers are excluded. These results diagnose the opening, not ladder
usability or later resource-management difficulty. We analysed items separately
rather than generating a composite usability score.

### Case 1 — Recognising a repairable target

**Evidence.** O01/O05 clicked damaged-looking areas or pipes without confirmed
repair. O03/Q01 encountered a light-switch prompt while searching for a leak.
Q03/Q04 described uncertainty about hatches and equipment; Q3 ratings were 1–2
for all five questionnaire participants.

**Interpretation.** The objective was more understandable than the visual
mapping from that objective to a usable object. Similar-looking devices and
unclear interaction limits were plausible contributors.

**Change and rationale.** The revised interaction system names a leaking pipe
and its click-once welding action, while ladders name their destination deck.
Visible aimed targets within 5 m can identify themselves and request an approach
within 2 m; only in-range targets are actionable. This distinguishes device,
purpose and range without revealing targets through walls. The blue spray cue
already existed in commit `375a808`; it is not newly attributed to this feedback.

### Case 2 — Understanding why an action did not start

**Evidence.** O05 wanted to know what had been clicked and why repair had not
begun. Q01/Q03/Q05 requested clearer names, usable range or explanations.
Waiting after a click had not produced a confirmed repair in the initial records.

**Interpretation.** An attempt without explanatory feedback leaves players
unsure whether to move, choose another device or repeat the input. Code
inspection also identified silent distance/visibility rejection, although it
does not identify the cause of each recorded click.

**Change and rationale.** Distant visible targets now give a range message,
empty clicks briefly give a generic aiming/approach hint, and an empty welding
battery explains the need to recharge. The leak prompt specifies click once
and RMB cancellation. These changes make the next available action clearer
without changing repair costs or granting interaction through obstacles.

### Case 3 — Keeping track of location and the next task

**Evidence.** O02 could not locate the instructed pipe; Q02 requested a
compartment label. Q04/Q05 valued persistent objectives but still had difficulty
connecting instructions to the scene. Both additional players completed the
first leg yet described the overall flow as unclear.

**Interpretation.** Successful task completion and clear progression are
different measures. The evidence motivates better orientation and next-step
communication, rather than a conclusion that the entire first leg is broken.

**Change and rationale.** The revised HUD shows the actual current compartment
(or Passage / doorway), prefixes CURRENT TASK and adds a short Run 1 reminder
to find blue spray, approach and click once. We retained darkness and local
torch illumination because Q01–Q03 valued them. A later revision replaced the
persistent objective label with a checklist: each task row keeps its interaction
target highlighted until its condition holds, and ECHO message scheduling and
later-stage sequencing were rewritten as a four-leg story DAG with an alternate
ending, alongside a single-slot station save and a separate menu scene. Those
later changes postdate every recorded session. More explicit repair-to-docking
guidance remains a candidate for testing, not an already validated change.

### Supplementary feedback and verification

On 22 October Nick reported feedback from **two additional players**, labelled
S01/S02 solely for this report. Both played a version before the interaction/HUD
revision, used no skip/review shortcuts, found the leak and completed the first
leg. Both still considered the overall process insufficiently clear.

This is a separate informal follow-up, not two additional questionnaire returns
or a test of the revised build. It is retained separately in the
[supplementary notes](Documentation/Evaluation/SUPPLEMENTARY_PLAYTESTS.md).
It supports investigating process guidance, but does not show that the newer
prompts caused better completion. The original five-person rating denominators
and ten initial task records are unchanged.

The feedback-led changes were implemented in `67dd8ee`. Release WebGL
compilation, isolated interaction checks and Chrome smoke tests covered the
implementation. Browser inspection additionally exposed fixed-template HUD
cropping, addressed with a
[responsive template](Assets/WebGLTemplates/Responsive/index.html).
That was a developer-discovered presentation issue, separate from participant
findings. Detailed checks are in the
[verification notes](Documentation/Evaluation/2026-10-21/VERIFICATION.md).

### Limitations and remaining evaluation

- **Coverage and timing:** initial sessions were short; recorded 26–55-second
  wall spans include recording/operation overhead and are not task times.
  First-repair latency is unavailable. The additional players provide first-leg
  completion feedback, not documented coverage of Runs 2–3, power recovery,
  drainage understanding or delivery.
- **Missing context:** initial gaming experience, keyboard proficiency and
  accessibility needs were not recorded. Recruitment/moderator/consent records
  and a separate pilot were not supplied. S01/S02 have no recorded session
  dates, exact commits, devices, demographics, help levels, timings, numerical
  survey responses or detailed transition evidence.
- **Record quality:** the source corrected reused recorder labels by ordered
  reset boundaries; separate initial PNGs for O02/O03/O04 were not retained.
  The generic briefing contains a think-aloud phrase despite distinct group
  instructions. These details and anonymous records are preserved in the
  [initial study tables](Documentation/Evaluation/2026-10-21/README.md).
- **Interpretation:** small samples, unequal exposure and uncertain click causes
  prevent causal comparisons or full-game success-rate claims. No human test
  of the revised version has been recorded; software checks do not establish
  improved usability.

The next evaluation should use a recorded revised build and observe first
repair through docking/departure, asking players to explain what they should
do next and why. Then cover normal power faults, flooding, retry and delivery.
Record help and task boundaries, and assess whether clearer guidance preserves
the atmosphere. Report improvement only when supported by those follow-up data.

## Shaders and Special Effects

The two principal effects below are handwritten vertex/fragment
Cg/HLSL programs used by [GameScene](Assets/GameScene.unity), entered through
the committed [StartScene](Assets/StartScene.unity), in the Built-in pipeline.
The interaction-hint pulse and procedural particle materials are supporting
effects, not additional principal shaders. Historical parameter-
preview screenshots do not replace gameplay GIFs.

### Shader 1 — Floodwater geometry and lighting

Source: [WaterSurfaceVisionCone.shader](Assets/AbyssalEcho/Environment/Shaders/WaterSurfaceVisionCone.shader).
This is the integrated water variant assigned by
[M_WaterSurface](Assets/AbyssalEcho/Environment/Materials/M_WaterSurface.mat), not
the older standalone parameter demonstration. Two travelling sine waves displace
the subdivided [grid](Assets/AbyssalEcho/Environment/Meshes/WaterSurfaceGrid.asset)
vertically in world space. Matching cosine derivatives reconstruct the surface
normal, keeping the lighting consistent with the moving geometry. Weighted waves
give less regular motion than one sine wave. Trough/crest colour, Fresnel and
Blinn-Phong highlights make the water readable under compartment lighting.

[CompartmentFloodController](Assets/AbyssalEcho/Environment/Scripts/CompartmentFloodController.cs)
updates actual room water levels and
[WaterSurfaceDriver](Assets/AbyssalEcho/Environment/Scripts/WaterSurfaceDriver.cs)
sets `_WaterLevel`, `_Amplitude`, `_Frequency`, `_Speed` and `_PhaseOffset` through
a MaterialPropertyBlock. Rooms share a material but not flood levels. World XZ
coordinates keep adjacent wave patterns aligned. The driver preserves phase on
speed changes and expands renderer bounds for GPU-only displacement. Low water
is intentionally flat; deeper water enables waves. Run 3 starts with visible
knee-height flooding. Repair stops inflow; a powered pump removes accumulated
water separately. This connects the effect to maintenance decisions, rather than
just animating a decorative plane.

Amplitude sets maximum height variation; frequency is spatial phase density,
speed is phase rate, and water level is a world-vertical offset. Material colours,
Fresnel power and gloss control appearance. ForwardBase handles the main light
and selected vertex lights; ForwardAdd handles additional per-pixel lights.
Vertex-light selection depends on the light classification and pixel-light
budget. The shared vision/occlusion mask also clips this surface consistently
with the hull. Limitations: no physical depth absorption, refraction, caustics,
soft intersection edges or fog; transparent double-sided geometry can overlap,
and GPU deformation does not update physics colliders. Technical background:
Finch's GPU Gems chapter listed below.

![Floodwater in the running WebGL game](Documentation/Media/Water_Gameplay.gif)

Cropped release-WebGL capture from Run 3, entered through the labelled review
shortcut. The clip retains capture timing and shows the transparent water
surface beside the hatch and pump; it is not the standalone storm preset.

### Shader 2 — Directional visibility and occlusion

Source: [VisionCone.shader](Assets/AbyssalEcho/Shaders/VisionCone.shader), with
[VisionConeMask.cginc](Assets/AbyssalEcho/Shaders/VisionConeMask.cginc) and the
supporting [depth encoder](Assets/AbyssalEcho/Shaders/OcclusionDepth.shader).
The fragment stage tests the angle between the player-facing axis and the
surface direction, then samples an auxiliary distance map to hide surfaces
occluded from the diver. This restricts what the player can discover while
turning and searching for faults. It is a visibility effect, not just a spotlight:
objects outside the permitted region are discarded even if another light
illuminates them. The remaining pixels receive textured diffuse, metallic/
reflection-probe and forward lighting. The view cone and water deformation are
different effects, though water shares the visibility helper for consistency.

[VisionConeController](Assets/AbyssalEcho/Scripts/Player/VisionConeController.cs)
publishes `_PlayerPos` and `_PlayerDir` after player movement.
[VisionConeDepthRenderer](Assets/AbyssalEcho/Scripts/Player/VisionConeDepthRenderer.cs)
renders the distance map, supplies `_OcclusionMap`, `_OcclusionVP`,
`_OcclusionPos` and `_OcclusionMaxDist`, and requires the assigned depth shader.
The current depth-map resolution is 2048, with a 30 m range and 174-degree
perspective camera. The cone helper uses a 140-degree full aperture and
5-degree transition, with distance bias to reduce self-occlusion. These are
code constants, not exposed material sliders. Hull/prop materials using this
shader also configure albedo, tint, metallic and smoothness.

Setup requires the player controllers, a supported floating-point render target,
the occlusion camera's hull-layer mask and the relevant materials in GameScene.
The final integration avoids inverse-cosine work in every fragment, guards a
zero facing axis, and keeps smoothstep edges ascending. Limitations include
extra rendering cost for the distance map, hard visibility clipping, finite map
resolution/bias artefacts, and dependence on matching hull/occlusion materials.
The implementation was written for this project; the engine documentation it
relies on is listed under [References](#references-and-external-resources).

![Turning changes which hull surfaces remain visible](Documentation/Media/Vision_Gameplay.gif)

Cropped release-WebGL capture from Run 3. The player turns through sampled mouse
orientations, revealing and hiding different surfaces. This sequence is
accelerated for a six-second GIF; it is not a real-time performance measurement.

### Supporting shader — Interaction-point hint pulse

The interaction highlight is part of the ForwardBase fragment stage in
[VisionCone.shader](Assets/AbyssalEcho/Shaders/VisionCone.shader), rather than a
separate material effect. Its pulse logic was adapted from a teammate's Project
1 [AlarmLightStylised.shader](Assets/AbyssalEcho/Shaders/AlarmLightStylised.shader).
A sine wave driven by `_Time.y` and `_PulseSpeed`
produces a continuous breathing pulse; `_PulseFloor` prevents it from blinking
completely off. The fragment adds `_HintColor` at `_HintEmission` strength, with
a `(1 - N·V)²` rim term that makes the silhouette brighter than the facing
surface. The effect remains subject to the same visibility cone and occlusion
test as the host equipment, so a highlighted target does not reveal itself
through a wall. It is an emissive colour wash, not an additional scene light.

[InteractableHint](Assets/AbyssalEcho/Scripts/Interactables/InteractableHint.cs)
writes `_HintLevel` through a per-renderer, per-material-slot
`MaterialPropertyBlock`; enabling a hint therefore does not modify the shared
device material or activate every device at once. Each hint has a stable
`TargetId`. [VoyageEventDirector](Assets/AbyssalEcho/Scripts/Events/VoyageEventDirector.cs)
matches those ids to the active [quest DAG](Assets/AbyssalEcho/Scripts/Events/QuestGraph.cs),
keeps unfinished task targets highlighted, and clears the highlight when the
task is complete. The host material must expose the hint properties; other
materials are ignored safely.

![Yellow pulse identifying an active interaction objective](Documentation/Media/InteractionHint_Gameplay.gif)

Gameplay capture of the task-driven interaction highlight in GameScene. The
pulse uses the integrated equipment material and current quest state rather
than a standalone shader preview.

### Particle system — Active water-leak spray

Prefab: [WaterLeakSpray.prefab](Assets/AbyssalEcho/Resources/Effects/WaterLeakSpray.prefab).
[LeakSpray](Assets/AbyssalEcho/Environment/Scripts/LeakSpray.cs) attaches an instance
to each [LeakPoint](Assets/AbyssalEcho/Environment/Scripts/LeakPoint.cs) at runtime,
positions it at the broken pipe visual and emits only for an active leak during
travel. Sealing stops new emission; existing droplets expire. The spray supplies
a moving blue cue distinct from red alarms, helping players locate a repairable
fault. It follows the same state that drives inflow, not an independent timer.

The custom prefab uses a 12-degree cone (radius 0.025 m), 32 particles/s and a
64-particle cap. Bounded random lifetime (0.25–0.65 s), speed (1.1–2.4 m/s) and
size (0.04–0.09 m) break up the jet without obscuring interactions. A gravity
multiplier of 0.45 bends droplets downward. Size grows briefly then shrinks;
alpha fades to zero to avoid abrupt disappearance. Stretched billboards suggest
fast droplets. World-space simulation avoids dragging old droplets with a host;
an independent scale-1 host prevents imported pipe scaling from enlarging them.

[M_WaterLeakSpray](Assets/AbyssalEcho/Resources/Effects/M_WaterLeakSpray.mat) uses
the [LeakSpray shader](Assets/AbyssalEcho/Shaders/LeakSpray.shader), which shapes
soft circular alpha from UVs without an external texture and obeys the same
view/occlusion mask. The droplets are lit rather than emissive, with a 0.05
ambient floor matching the floodwater. Spray instances sit on a dedicated
`Particles` layer excluded from the vision-cone occlusion depth camera, so they
never write depth that hides the operator; the mask fades through alpha instead
of a hard clip. The small particle budget limits transparent overdraw.
[FinalSubmissionTools](Assets/AbyssalEcho/Editor/FinalSubmissionTools.cs) can
regenerate this prefab without rebuilding or replacing GameScene.

![Blue droplets emitted by an active airlock leak](Documentation/Media/LeakSpray_Gameplay.gif)

Cropped release-WebGL capture of the active Airlock pipe in Run 1, entered via
the labelled review shortcut. The clip retains capture timing. It shows actual
emission, not a rendered mock-up; repair cancellation and normal three-run
completion are not demonstrated by this clip. See the
[capture notes](Documentation/Media/README.md) for provenance and processing.

### Particle system — Junction-box electrical sparks

[HullBuilder](Assets/AbyssalEcho/Editor/HullBuilder.cs) constructs a spark
emitter as a child of every junction box. The emitter uses a small spherical
shape, world-space simulation, 0.4-second lifetime, randomized 0.8–2 m/s launch
speed and gravity so the amber points arc downwards before fading. There is no
continuous emission rate: [JunctionBox](Assets/AbyssalEcho/Scripts/Power/JunctionBox.cs)
requests randomized bursts of three to eight particles every 0.15–0.6 seconds.
This gives the fault an irregular electrical rhythm while retaining a
64-particle cap.

Sparking requires a live incoming circuit and either an overload or durability
below 50%. A zero-durability box stops supplying its room but can still arc when
its breaker is closed and upstream power is available, matching the electrical
fault state rather than playing a decorative looping effect. The same gate
controls positional crackle audio; opening the circuit or removing the supply
stops both.

[M_Spark](Assets/AbyssalEcho/Materials/M_Spark.mat) uses the handwritten
[SparkParticle.shader](Assets/AbyssalEcho/Shaders/SparkParticle.shader). Its
fragment stage computes a squared radial falloff from billboard UVs, so no
particle texture is required. Particle vertex colour supplies the amber tint
and lifetime fade. Additive `SrcAlpha One` blending, disabled depth writes and a
2.5 HDR brightness lift produce small bloom highlights without illuminating the
room. The shader multiplies alpha by the shared cone/occlusion mask for a soft
fade. Spark objects use the `Particles` layer excluded from the occlusion-depth
camera, preventing the particles themselves from hiding the player or room.

![Electrical sparks emitted by a powered junction-box fault](Documentation/Media/JunctionSparks_Gameplay.gif)

Gameplay capture of the state-driven junction-box sparks in GameScene. The
procedural additive particles and bloom are shown on the actual equipment,
not in an isolated particle preview.

## Summary of Contributions

### A — Gameplay, visibility and integration (Yunxuan Zhu / `yunxuanzhu4830`)

- Implemented the character-visibility cone and occlusion shading across the
  submarine interior. Added the pulsing task-target highlight by adapting a
  teammate's earlier prototype alarm shader, then connected its intensity to the active
  quest state so unfinished objectives remain identifiable during play.
- Restructured the submarine scene and menu flow. Comprehensively refactored
  the power, water-level, oxygen and radar/event systems, then integrated them
  with Story/Endless progression, quest completion and station saves so gameplay
  state and player feedback remain consistent.
- Generated the equipment and character models with Hunyuan 3D, then integrated
  them into the playable scene with consistent scale, orientation, materials
  and interaction setup.
- Completed final gameplay, UI and visual polish. This included power and pump
  balancing, junction-box feedback, HUD improvements, story scrolling,
  environmental lighting, and refinements to the leak spray and electrical
  spark effects.

### B — Resources, power and integration(Zoey Li)

Implemented the resource and power systems for Part B, including hull integrity, oxygen, scrap, depth and power allocation. The implementation checks power allocations against the available budget, calculates hull damage from leaks and pressure, and adjusts oxygen recovery according to life-support power and submersion.

Integrated B with the existing C and D modules. B supplies resource values to C's UI and handles power and purchase requests from its interfaces. It reads D's leak and flooding state, controls pump power and sets the repair-speed multiplier. Supply purchases use C's existing rules to deduct scrap and restore hull or oxygen. Simulation checks were added for the resource and power logic

### C — UI, audio and supply systems (Haohan Gong)

C developed a standalone UI, audio and supply-purchase module, 
with supporting implementation notes. The module provides a reusable `RoleC_UI.prefab`
with HUD displays, a command-console interface, pause/settings menus and a
docking/supply interface. The console includes power-allocation controls and
budget validation.

C implemented a prototype supply-purchase flow: hull patches cost 20 scrap and
restore 25% hull integrity, while oxygen supplies cost 15 scrap and restore 30%
oxygen. Each resource is capped at 100%; the prototype rejects purchases when
funds are insufficient, the resource is already full or the transaction is
invalid.

For audio, C prepared 15 categories of synthesized sounds and their filtered
variants (30 WAV files), covering gameplay feedback and interface events.
The module includes sound/settings controls and prototype audio responses to
leaks, repairs, warnings and other events.

For the evaluation work package, C was responsible for reviewing UI, audio,
docking/supply controls and questionnaire feedback.

### D — Environment, water and integration (Nick LU / `nicklu22222`)

Nick's D contribution covers the environment/floodwater module, including
per-compartment flooding, pump drainage and water-surface rendering through
[CompartmentFloodController](Assets/AbyssalEcho/Environment/Scripts/CompartmentFloodController.cs),
[FloodingEnvironmentController](Assets/AbyssalEcho/Environment/Scripts/FloodingEnvironmentController.cs)
and [WaterSurfaceDriver](Assets/AbyssalEcho/Environment/Scripts/WaterSurfaceDriver.cs).

Final integration refinements completed on **21 October 2026**:

- Clarified click-once welding instructions and active-leak compartment hints;
  corrected the wall-backed interaction visibility check in
  [PlayerInteractor](Assets/AbyssalEcho/Scripts/Player/PlayerInteractor.cs).
- Added actual repair cancellation/disable cleanup in
  [LeakRepair](Assets/AbyssalEcho/Scripts/Interactables/LeakRepair.cs) and
  [JunctionBoxRepair](Assets/AbyssalEcho/Scripts/Power/JunctionBoxRepair.cs), wired
  cancellation on pause/reset, and cleared pending battery drain on resource reset.
- Added the state-driven [LeakSpray](Assets/AbyssalEcho/Environment/Scripts/LeakSpray.cs),
  [particle prefab](Assets/AbyssalEcho/Resources/Effects/WaterLeakSpray.prefab) and
  [droplet shader](Assets/AbyssalEcho/Shaders/LeakSpray.shader).
- Refined the existing [visibility helper](Assets/AbyssalEcho/Shaders/VisionConeMask.cginc)
  and [vision shader](Assets/AbyssalEcho/Shaders/VisionCone.shader): cosine-space
  angle tests, ascending smoothstep edges, safe vector normalization and initialized
  vertex outputs. These are targeted refinements, not creation of the original effect.
- Added labelled [ReviewAccess](Assets/AbyssalEcho/Scripts/RoleB/ReviewAccess.cs)
  run/ending shortcuts, modal input protection and an optional FPS display.
- Added [FinalSubmissionTools](Assets/AbyssalEcho/Editor/FinalSubmissionTools.cs)
  for resource/setup and simulation checks; successfully built a release WebGL
  player from StartScene using Unity 6000.3.18f1.
- Updated shader/particle explanations and resource references, and captured
  [three gameplay GIFs](Documentation/Media/README.md) from the running WebGL
  player; footage entered through the review shortcuts is labelled as such.
- Analysed the supplied ten-person opening study, prepared anonymous results,
  rating/coverage tables and an evidence-to-change log in this report and the
  [study records](Documentation/Evaluation/2026-10-21/README.md). Added range and
  battery feedback, explicit leak/ladder names, compartment HUD and task emphasis,
  with isolated interaction checks.
- Corrected browser-window HUD cropping with the responsive WebGL template and
  verified the revised release's menu, HUD, range prompt, torch and pause/resume
  in Chrome.

## AI Assistance Declaration

**A — Yunxuan Zhu:** AI tools supported model generation, coding, debugging and
documentation. Yunxuan selected the generated assets, reviewed the assisted work
and integrated the final changes.

**D — Nick LU:** an AI assistant supported drafting, code review and debugging
during environment/water integration and final release refinements. Nick
reviewed these changes and is responsible for them.

## References and External Resources

The following entries document D's technical background, engine dependencies
and the reused character asset.

- Mark Finch, [GPU Gems, Chapter 1: Effective Water Simulation from Physical Models](https://developer.nvidia.com/gpugems/gpugems/part-i-natural-effects/chapter-1-effective-water-simulation-physical-models):
  Sections 1.2–1.2.2 provide technical background for sums of sine-wave height
  fields and normals derived from spatial partial derivatives. The project's
  two-wave parameters, Unity passes and flood integration are project-specific;
  the chapter is not a claim that the project implements its complete water
  simulation or dynamic normal-map system. Accessed 21 October 2026.
- Unity Technologies, [Built-in shader include files](https://docs.unity3d.com/6000.0/Documentation/Manual/SL-BuiltinIncludes.html):
  engine-supplied `UnityCG.cginc`, `Lighting.cginc` and `AutoLight.cginc` provide
  coordinate, light and shadow helpers used by the water shader. These helpers
  are Unity dependencies, not code authored by D. The project uses Unity
  6000.3.18f1; this linked Unity 6 manual explains the shared Built-in API.
- Unity Technologies, [MaterialPropertyBlock](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MaterialPropertyBlock.html)
  and [ParticleSystem.ShapeModule](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/ParticleSystem.ShapeModule.html):
  API references for per-renderer water parameters and the custom cone spray.
  The particle settings/curves and procedural droplet material are configured
  for this project; no external particle texture is used.
- Tencent [Hunyuan 3D](https://hunyuan.tencent.com/3d): every `.fbx` model asset
  (`Assets/AbyssalEcho/Models/` and `Assets/AbyssalEcho/Characters/`, including
  the diver) was AI-generated with this tool. The submarine hull, compartment
  layout and water-surface mesh are procedurally generated by the team's own
  editor/runtime code and are not external assets.
- [Pixabay](https://pixabay.com/) (Pixabay Content License): all sound effects
  and ambience clips under `Assets/AbyssalEcho/Resources/RoleCAudio/`.
- Rasmus Andersson, [Inter](https://rsms.me/inter/) typeface, SIL Open Font
  License: UI font (`Inter-Regular`).
- AI assistance (code and documentation): large language model assistants were
  used to help debug code, draft gameplay/scaffolding code and improve written
  clarity. Creative vision and design decisions remain the team's own; member-
  specific declarations appear in [AI Assistance Declaration](#ai-assistance-declaration).
