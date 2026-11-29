# Revised-build verification — 21 October 2026

These are developer implementation checks, **not new participant sessions**.
The initial study used `a83d3af`; the tested code is commit
`67dd8ee260b45b0d655a0d81ae886bffc034ed5b`, based on main `375a808` plus
the interaction/HUD and responsive-template changes described in the
[improvement log](IMPROVEMENTS.md). No destructive scene generator was run.

## Release build

- Unity **6000.3.18f1**, Built-in pipeline, WebGL release, committed
  `Assets/StartScene.unity` as entry. Ran `FinalSubmissionTools.BuildWebGL`.
- Final log: `FINAL_VALIDATION_SUCCESS AssetsBytes=153132540 Leaks=6` and
  `FINAL_WEBGL_BUILD_SUCCESS bytes=96757725`. Assets are approximately 153.1 MB,
  below the 250 MB limit. Unity exited successfully.
- Eight isolated interaction assertions passed: nearby actionable leak,
  distance feedback without activation, no beyond-preview identity, no rear
  identity, no occluded identity, empty-battery reason, availability after
  recharging and no sealed-pipe repair. Temporary objects were not saved.
- Existing simulation assertions passed for three-run transitions, blocking
  docking with leaks, delivery, failure/checkpoint retry, normal/review-mode
  separation, pause, repair cancellation and purchase rules.
- No C# compiler or shader compiler errors were found in the final build log.
  The earlier test-code reference-comparison warnings were removed before this
  final build. The log still contains an Editor assembly-validation
  `DirectoryNotFoundException` for a missing **cached Collections test DLL**
  (`System.Runtime.CompilerServices.Unsafe.dll`). It did not stop validation
  or the release build. This local package-cache diagnostic remains unresolved;
  it is not reported as a clean zero-warning Editor import or a game-runtime fault.
- Local serving used compression disabled for a basic HTTP server, restored
  afterward. The committed deployment compression configuration is unchanged.
  This is not a hosted CI result.

## Chrome WebGL smoke test

Loaded the generated release over loopback HTTP in an isolated Chrome window.
Observed actual pixels, not a rendered mock-up or simulated playthrough:

| Check | Observed result |
| --- | --- |
| Load and normal Start voyage | Menu loaded and normal Transit 1/3 started. |
| Current task and location | CURRENT TASK and YOU ARE IN: Airlock appeared alongside existing resource and leak warnings. |
| Visible distant equipment | Aimed Vent Airlock showed its identity and Move closer (within 2 m), without activating it. |
| Empty click | A brief generic no-usable-target hint appeared without naming a hidden object. |
| Pause / Resume | Pause opened the modal; Resume returned to gameplay. |
| Torch | F changed the actual scene lighting. |
| Responsive presentation | The initial default template cropped HUD at a roughly 871 CSS-pixel viewport. The revised template showed the complete HUD at roughly 886 pixels, and after resizing to roughly 664 pixels. |
| Fullscreen control | The control expanded the canvas and hid the footer; HUD remained visible. Native OS/browser fullscreen permission behaviour is not established by that observation alone. |

The browser tool provides discrete key taps, not reliable continuous movement
for a full voyage. This smoke test did **not** establish successful first repair,
ladder traversal, complete normal Runs 1–3, ten-minute completion, sustained
30-fps performance, final deployed hosting or improved user-test outcomes.
The isolated checks cannot substitute for those physical-map/player checks.

## Remaining human verification

Freeze and record the deployed revision. Retest first repair and orientation,
then continue through normal docking, power faults, flooding and delivery.
Record build/device, assistance, task coverage and returning participants.
Each member also checks the validation results and the actual
hosted WebGL game. No participant response or retest result is prefilled here.
