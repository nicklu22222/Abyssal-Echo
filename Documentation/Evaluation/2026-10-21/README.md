# Opening-study records — 21 October 2026

Source: the team's supplied `Abyssal_Echo_Test_Data_2026-10-21.zip`, confirmed
by Nick LU as ten real participants. This public transcription removes names
and uses age bands. The original archive remains private. English text below
summarises/translates the supplied Chinese notes, not a new interview or a
verbatim English quotation. No missing answers, screenshots or outcomes are filled.

The self-contained interpretation is in [REPORT.md](../../../REPORT.md#evaluation-report).
The [kit](../../USER_EVALUATION_KIT.md#5-post-play-questionnaire--q01q05) preserves
the administered item wording and anchors. [Improvements](IMPROVEMENTS.md) distinguishes
existing fixes, subsequent changes, software verification and pending human retests.

[Two supplementary playtest accounts](../SUPPLEMENTARY_PLAYTESTS.md), reported
on 22 October, concern first-leg completion and unclear overall flow on a
pre-revision version. They are separate from this ten-person dataset; the
original records, item counts and statistics below are unchanged.

## Build and procedure

- Commit: `a83d3af75919926a3070b06438215f227380ab78`.
- Unity 6000.3.18f1; Windows/Chrome; WebGL. Hosted URL/settings were not retained.
- Five think-aloud sessions (O01–O05) and five different post-play questionnaires
  (Q01–Q05). Each reset to the menu and started a normal voyage.
- Actual coverage: short opening exploration. The proposed 20-minute full-voyage
  procedure was not completed. No confirmed first repair or later run was recorded.
- The source distinguishes normal-play Q sessions from think-aloud O sessions,
  although its generic briefing includes a think-aloud sentence. Exact spoken
  delivery cannot be independently reconstructed.
- Recruitment channel, moderator identity, pilot execution and consent records
  were not supplied. Experience, keyboard proficiency, weekly gaming hours and
  accessibility preferences are unknown for every participant.
- The recorder initially repeated O01 labels. The supplied archive attributes
  ten sessions by ordered menu-reset boundaries. We preserve that correction
  and its provenance limit rather than treating the raw label as ten O01 tests.

## Participants and task coverage

`incomplete` and `not_reached` are the source statuses. They are not recoded as
confirmed bugs or successful repairs. Repair seconds are blank/unavailable for
all ten, not zero. Wall spans include operation/recording overhead and are not
player task times. Counts of wrong routes, assistance or repair interruptions
cannot be recovered reliably, so no numeric totals for those are invented.

| ID | Method | Age band | Wall span (s, not task time) | T1 | T2 | T3 | First repair seconds |
| --- | --- | --- | ---: | --- | --- | --- | --- |
| O01 | Think aloud | 25–29 | 55 | incomplete | not_reached | not_reached | unavailable |
| O02 | Think aloud | 18–20 | 30 | incomplete | not_reached | not_reached | unavailable |
| O03 | Think aloud | 25–29 | 33 | incomplete | not_reached | not_reached | unavailable |
| O04 | Think aloud | 21–24 | 27 | incomplete | not_reached | not_reached | unavailable |
| O05 | Think aloud | 25–29 | 46 | incomplete | not_reached | not_reached | unavailable |
| Q01 | Post-play questionnaire | 21–24 | 34 | incomplete | not_reached | not_reached | unavailable |
| Q02 | Post-play questionnaire | 25–29 | 26 | incomplete | not_reached | not_reached | unavailable |
| Q03 | Post-play questionnaire | 25–29 | 35 | incomplete | not_reached | not_reached | unavailable |
| Q04 | Post-play questionnaire | 18–20 | 29 | incomplete | not_reached | not_reached | unavailable |
| Q05 | Post-play questionnaire | 21–24 | 43 | incomplete | not_reached | not_reached | unavailable |

Totals: O = 5, Q = 5, distinct IDs = 10. Age bands 18–20 = 2, 21–24 = 3,
25–29 = 5. Original age range 19–29. No gender or experience is inferred.

## Observation summaries

| ID | Recorded strategy / actions | Participant explanation (translated summary) | Outcome / interpretation boundary |
| --- | --- | --- | --- |
| O01 | Read objective, enabled torch, moved right, clicked damaged-looking area and a vertical pipe, waited. | Expected repair progress; could not tell whether the target or distance was wrong. | One active leak remained; no verified repair. Waiting is not evidence of welding. |
| O02 | Read Controls first, started voyage, enabled torch, explored left/doorway then another direction. | Wanted to understand click versus hold; could not locate the named airlock pipe. | Controls opened. Door-state change, ladder use and repair were not confirmed. |
| O03 | Checked warnings/resources, enabled torch, moved diagonally, clicked wall equipment. | Wanted feedback before choosing what to repair. | Record shows a Light (Off) prompt rather than verified repair. Earlier lighting/power state is unknown. |
| O04 | Compared movement and mouse-facing, enabled torch, explored/clicked a doorway and adjusted position. | Was learning how movement and facing differ. | View changed; neither successful doorway traversal nor repair was confirmed. |
| O05 | Moved directly, enabled torch, clicked a conspicuous vertical pipe and waited, then tried nearby equipment. | Wanted to know what had been clicked and why repair did not begin. | One active leak remained; no verified repair. Specific rejection cause is unknown. |

The source retained `O01-interaction.png`, `O01-loading.png`, `O01-wall.png` and
`O05-pipe.png`. Separate original PNGs for O02/O03/O04 are missing. Their text
records are retained without manufacturing replacement images.

## Questionnaire ratings

Q1–Q7/Q9/Q10 and Q2a: 1 strongly disagree to 5 strongly agree. Q8: 1 very low,
2 low, 3 moderate, 4 high, 5 excessive pressure. `N/E` = not experienced/cannot
judge. Q2a was added to avoid rating ladders from movement alone.

| ID | Q1 | Q2 | Q2a | Q3 | Q4 | Q5 | Q6 | Q7 | Q8 | Q9 | Q10 |
| --- | ---: | --- | ---: | ---: | --- | --- | --- | --- | ---: | ---: | ---: |
| Q01 | 3 | N/E | 3 | 1 | N/E | N/E | N/E | N/E | 2 | 2 | 2 |
| Q02 | 3 | N/E | 2 | 1 | N/E | N/E | N/E | N/E | 3 | 2 | 3 |
| Q03 | 3 | N/E | 3 | 2 | N/E | N/E | N/E | N/E | 2 | 2 | 3 |
| Q04 | 4 | N/E | 3 | 1 | N/E | N/E | N/E | N/E | 2 | 2 | 2 |
| Q05 | 4 | N/E | 3 | 2 | N/E | N/E | N/E | N/E | 3 | 2 | 2 |

| Item | Numeric n | N/E n | Median | Range | Numeric distribution |
| --- | ---: | ---: | --- | --- | --- |
| Q1 | 5 | 0 | 3 | 3–4 | 3: 3 people; 4: 2 |
| Q2 | 0 | 5 | unavailable | unavailable | none |
| Q2a | 5 | 0 | 3 | 2–3 | 2: 1; 3: 4 |
| Q3 | 5 | 0 | 1 | 1–2 | 1: 3; 2: 2 |
| Q4 | 0 | 5 | unavailable | unavailable | none |
| Q5 | 0 | 5 | unavailable | unavailable | none |
| Q6 | 0 | 5 | unavailable | unavailable | none |
| Q7 | 0 | 5 | unavailable | unavailable | none |
| Q8 | 5 | 0 | 2 | 2–3 | 2: 3; 3: 2 |
| Q9 | 5 | 0 | 2 | 2–2 | 2: 5 |
| Q10 | 5 | 0 | 2 | 2–3 | 2: 3; 3: 2 |

Numeric count, median and range were recalculated from the supplied CSV with
N/E excluded. There is no total usability score or statistical significance test.

## Open responses

All five explored Run 1 without a verified repair. All marked Q2/Q4–Q7 N/E
because ladder use, completed repair, water danger and power allocation/recovery
were not experienced. Mentioning reactor advice in text does not prove a power
failure was experienced. Summaries below preserve intended meaning without names.

| ID | Most confusing moment | Decision, expectation and actual feedback | Requested change | Keep |
| --- | --- | --- | --- | --- |
| Q01 | Equipment clustered on the wall; clicked a light while searching for a leak. | Approached/clicked equipment expecting repair; saw a light-switch prompt. | Identify the repairable leak and usable range clearly. | Darkness and torch atmosphere. |
| Q02 | Could not tell whether a dark doorway had been passed or which side of the airlock they were on. | Searched for a route; view changed without a clear region label. | Current compartment name or simple orientation cue. | Confined exploration and limited lighting. |
| Q03 | Could not distinguish leak from hatch/panels. | Clicked a round hatch, then nearby panel; active leak remained. | Hover name, purpose and whether close enough. | Local illumination of facilities. |
| Q04 | Uncertain whether a round hatch opened or the route passed beside it. | Clicked a door-like structure expecting access, then changed direction without clear confirmation. | Distinguish usable doors, fixed structure and leaks. | Persistent goal and resource percentages. |
| Q05 | Controls were readable but the described leak could not be mapped to a scene object. | Read Controls, clicked a pipe and waited expecting progress; leak warning remained. | Light first-repair guidance and reason for a failed click. | Controls before starting and persistent objective. |

Retained source screenshots: `Q01-interact.png`, `Q02-door.png`, `Q03-hatch.png`,
`Q04-nearby.png`, `Q05-controls.png`, `Q05-end.png`, `Q05-explore.png` and
`Q05-route.png`. The private archive retains them; the report does not depend
on access to private images to explain the results.

## Interpretation limits

The method counts meet five records per technique, but exposure is narrow.
No complete-game pass rate, repair latency, power comprehension, flooding risk,
audio effectiveness, 30-fps performance or ten-minute completion claim follows
from this dataset. Short session enjoyment is not overall game enjoyment.
Participants' comments motivate focused changes; they do not prove a specific
physics fault. New-version software tests are separate from real-player retests.
