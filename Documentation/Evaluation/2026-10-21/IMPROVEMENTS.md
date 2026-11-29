# Evidence, changes and retest status

Initial user-test build: `a83d3af75919926a3070b06438215f227380ab78`.
Implementation commit: `67dd8ee260b45b0d655a0d81ae886bffc034ed5b`.
See [study records](README.md). No participant retest results have been supplied.
Software checks are implementation checks, not evidence that players improved.

## Supplementary feedback reported 22 October

Two additional players reportedly located the leak and completed the first
leg without shortcuts, but found the overall flow unclear. Nick confirmed they
used a pre-revision version, not the revised prompts/HUD. Their
[separate accounts](../SUPPLEMENTARY_PLAYTESTS.md) reinforce the need to examine
process guidance, but are not a revised-build retest or additions to the original
questionnaire sample. No new gameplay change is claimed in this documentation update.

## Prior changes, not newly attributed to feedback

Commit `375a808` already included blue leak spray, compartment leak hints,
wall-backed line-of-sight correction, repair cancellation and review access.
These existed when the supplied data was reviewed. They are not retrospectively
claimed as caused by that data. The initial study used an older version.

## Feedback-led changes

| Issue | Evidence | Suspected cause (not proven) | Smallest implemented change | Human retest / remaining issue |
| --- | --- | --- | --- | --- |
| E01: unclear interaction range | O01/O05; Q01/Q03/Q05 | Silent rejection could make a valid visible target appear unusable. | PlayerInteractor previews aimed visible targets up to 5 m, says to approach within 2 m, and only returns actionable targets in range. Empty clicks give a brief non-identifying hint. | Pending. Observe whether a new player approaches and starts repair without coordinates. Original click causes remain unknown. |
| E02: target identity and availability | O03/Q01 light prompt; Q03/Q04 confusion | Devices look similar; names/actions/rejection reasons insufficiently distinct. | Explicit leaking-pipe and ladder/destination prompts; empty battery explains capacitor recharge. Existing light/door names remain. | Pending. Ask players to identify door, light and leak before use. Fixed geometry is not newly labelled. |
| E03: poor orientation | O02; Q02/Q04 | Dark, similar rooms make current location hard to verify. | Snapshot carries the environment controller's current compartment to the HUD; fallback is Passage / doorway. | Pending. Ask current location without supplying the correct answer. No minimap/map rewrite. |
| E04: first-action priority | Q04/Q05; multiple ECHO messages in source notes | Competing messages may burden the first task. | Prefix CURRENT TASK and add a short Run 1 spray/approach/click reminder while a leak is active. Keep hazards and resources. | Pending. Ask next intended action/reason. Message ordering itself remains unchanged. |
| E05: preserve atmosphere | Q01–Q03 keep-comments | A global brightness increase could remove valued exploration. | No global lighting/visibility-radius change; target text requires player line-of-sight and facing. | Pending. Check target discovery and atmosphere together, not clarity alone. |

Implementation: [PlayerInteractor](../../../Assets/AbyssalEcho/Scripts/Player/PlayerInteractor.cs),
[LeakRepair](../../../Assets/AbyssalEcho/Scripts/Interactables/LeakRepair.cs),
[JunctionBoxRepair](../../../Assets/AbyssalEcho/Scripts/Power/JunctionBoxRepair.cs),
[LadderSection](../../../Assets/AbyssalEcho/Scripts/Player/LadderSection.cs),
[snapshot](../../../Assets/AbyssalEcho/Scripts/RoleC/RoleCContracts.cs),
[controller](../../../Assets/AbyssalEcho/Scripts/RoleB/RoleBGameController.cs),
[HUD](../../../Assets/AbyssalEcho/Scripts/RoleC/RoleCUI.cs).

## Software verification

Developer inspection independently exposed cropped top/left HUD text with
Unity's default fixed-size WebGL template in a narrow browser. The
[responsive template](../../../Assets/WebGLTemplates/Responsive/index.html)
fits a 16:9 canvas inside the viewport and caps device pixel ratio at 1. This
presentation correction is not retroactively attributed to a participant.

[FinalSubmissionTools](../../../Assets/AbyssalEcho/Editor/FinalSubmissionTools.cs)
checks a temporary additive scene, without saving or regenerating StartScene:
near target actionable; visible distant target has range text but is not usable;
beyond-preview target has no name; rear/occluded target has no name; depleted
battery gives a reason; recharge restores availability; sealed pipe is not repairable.
Existing simulation checks cover the three-run state transitions, failure/retry,
pause, repair cancellation and docking purchase rules. They do not move a player
through the complete physical map or validate full-route usability.

Release-build and browser smoke-test results are recorded in
[verification notes](VERIFICATION.md) after execution, not inferred from the code.

## Next human checks

1. Freeze the revised commit and deployed URL. Record browser/settings, relevant
   experience, consent and any returning-participant status. Use distinct retest
   IDs rather than appending results to O01–Q05.
2. Without pointing at the pipe, ask for first repair. Record discovery, approach,
   repair start/completion, time boundaries and any assistance. Do not count a
   generic click or brief waiting as repair.
3. Ask what changed and whether existing water should disappear immediately.
   Observe pump understanding. Preserve N/E for unexperienced features.
4. Continue normal docking, Run 2 power fault, Run 3 danger/delivery and a natural
   retry if failure occurs. Do not use review shortcuts for task completion.
5. Compare readability and atmosphere comments and look for new tooltip/UI
   obstructions. Report improvements only if supported by these new records.
