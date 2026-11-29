# D environment validation

Test date: 6 October 2026 (Australia/Sydney). Unity 6000.3.18f1; built-in
rendering pipeline; local WebGL executed in the in-app browser on the Windows
development computer. No remote virtual machine was connected.

## Reproduce

1. Open this project checkout with the specified Unity editor.
2. Run **Abyssal Echo / Build D Environment Validation WebGL**.
3. From the repository root, run
   `node Tools/serve-webgl.cjs Builds/EnvironmentValidationWebGL 8766`.
4. Open `http://127.0.0.1:8766/` in a desktop browser. Keep the page foreground.
5. Click **Run runtime checks** and wait approximately 55 seconds. Check the
   panel and browser console for `ENVIRONMENT_RUNTIME_SUITE_COMPLETE`.
6. For the release entry, build the enabled StartScene using
   `EnvironmentGreyboxBuilder.BuildGradedWebGLFromCommandLine`, then serve
   `Builds/GradedWebGLCheck` with the same helper on port 8765.

The validation builder does not add its scene to Build Settings. The release
entry remains `Assets/StartScene.unity`. Build outputs and editor logs are
ignored by Git; keep the scene/script `.meta` files when sharing the module.

Both final builds succeeded with Unity exit code 0: validation build
87,947,872 bytes; release StartScene build 12,496,912 bytes. The final release
was loaded separately in the browser and rendered the player/environment
without browser error or warning logs. This is a local release build, not a
verification of a deployed hosted URL. The fullscreen control enlarged
the canvas; fullscreen on the team's deployed link still needs verification.

## Observed runtime results

32 behavioural checks passed, zero failures. These exercised the running WebGL
player, actual CharacterController movement/collisions, existing ladder
coroutines, interaction selection and repair Update logic. Scripted input
overrides are compiled only in the editor/development build; the test panel is
present only in `EnvironmentValidation.unity`.

| Area | Observed result |
| --- | --- |
| Vision replacement shader | Retained in build and initialised; missing-shader error eliminated |
| Run 1 | Dry baseline; upper and lower corridors crossed all three rooms |
| Flooding | Open leak raises its own room; sealing stops incoming water; powered pump drains water |
| Movement | 3.00 m/s dry; knee-high ratio 0.60; chest-high ratio 0.30 |
| Submersion | Full head submersion reports 1.00 and oxygen-drain multiplier 3 |
| Run 2 | Both C2 door gates block two sampled lanes; ladder 2 disabled |
| Run 3 | Lower rooms start at 0.6 m; flooded corridor remains traversable; ladder 3 disabled |
| Ladders 1–3 | Selected at both landings; ascent settles at y=3.68, descent at y=0.08 |
| Leak sockets 1–4 | Each can be reached and selected by PlayerInteractor |
| Repair | Releasing E or moving cancels; three-second hold seals the leak |

The repaired expanded run ended at 214 FPS on this computer. This is a local development
build reading, not a performance guarantee for other hardware or the hosted
deployment. Browser error/warning logs were empty during the expanded run.
Three build-time warnings remain in the existing VisionConeMask shader, about
derivatives in variable loops and a vertex output initialisation path.

An additional run with two WebGL players open exposed a low-frame-rate ladder
regression: ladder 2 could remain on the wrong deck. Ladder movement now follows
its path in collision-tested substeps (at most 1/120 second per step). The full
32-check suite was rebuilt and passed again after this change. This foreground
pass does not establish a minimum supported FPS or prove every slow device safe.
A further two-player/background run passed all 32 checks, ending at 115 FPS.
The earlier 6 FPS condition was not reproduced in that final run, so the fix
still needs testing on a genuinely low-frame-rate target.
The test-summary counter was also corrected so the summary itself does not add
an extra failure to the failed behavioural-check count.

Screenshots and console evidence:

![Knee-high water and completed runtime checks](../Images/EnvironmentValidation/water.jpg)

![Fully submerged water/post-process state](../Images/EnvironmentValidation/underwater.jpg)

![Final release entry](../Images/EnvironmentValidation/release-entry.jpg)

[Runtime console checks](../Images/EnvironmentValidation/runtime-checks.json)

[Additional two-player checks](../Images/EnvironmentValidation/background-runtime-checks.json)

## Scope still requiring team integration

The module exposes `BeginRun`, `OpenLeak`, `SealLeak`, `SetPumpPower` and the
local water/submersion state. The gameplay owner must connect voyage progression,
hazard scheduling, welding power availability, hull/O2 depletion and checkpoint
restoration. The UI/audio owner must supply system gauges, goals, menus and sound.
The validation controls are not production gameplay or real-user evaluation.

The team agreed to REPORT.md's evaluation plan in Zoom on 7 October 2026, and
Nick LU selected the D environment/water evaluation role. Remaining
evaluation tasks and later report sections still needed completion at that point. This
agreement is separate from the technical tests recorded above. The overall game
cannot yet be claimed to run from departure through the final delivery.
