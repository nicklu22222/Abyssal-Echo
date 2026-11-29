# User Evaluation Kit

This kit supports the root [Evaluation Plan](../REPORT.md#evaluation-plan).
It provides the full-route moderator procedure and the questionnaire administered
on 21 October 2026. The [actual opening-study records](Evaluation/2026-10-21/README.md)
contain five think-aloud and five separate questionnaire participants, confirmed
as real participants. They do not establish full-route completion or a human retest.
The team discussed and agreed to the plan in Zoom on 7 October 2026.
Nick LU (`nicklu22222`) selected D. The root report retains the authoritative
responsibility table; proposed session allocations are not actual hosting records.

## 1. Readiness and consent

- Verify the integrated release game's core loop before testing the full experience.
  The D QA panel is not a substitute for gameplay.
- Record the deployed URL, build commit, session date and browser/device class.
- Use the same build, initial state, difficulty and briefing for the initial ten
  sessions. Record urgent mid-study build changes and analyse versions separately.
- O01–O05 are five think-aloud participants; Q01–Q05 are five different questionnaire
  participants. Team members, prior prototype testers and the pilot do not count.
- The moderator must complete the tasks first, then run one excluded pilot to check
  instructions and duration.
- Explain that participation is voluntary and stopping is allowed: we test the game,
  not the participant. Obtain separate recording consent; notes remain an option.
- Keep names, contact details and consent privately. Publish only anonymous IDs and
  remove identifying details from shared comments or media.

## 2. Standard briefing

Read to both groups:

> You operate this submarine and need to deal with faults while delivering its cargo.
> Use the game's prompts, instruments and environmental cues to decide what to do.
> Move with WASD; the diver faces the mouse pointer. Left-click doors, ladders and
> consoles to use them, and left-click a leak, then stay still, to repair it.
> Follow in-game instructions for other actions. Failure is useful feedback;
> you may use the game's retry option. Tell us if something is unclear, but we will
> not reveal the best route or power settings.

Add only for the observation group:

> Please say what you are thinking, what you expect an action to do, and what is
> confusing. You need not describe every key press. There are no right answers.
> I may remind you to keep speaking, but will not judge your choices.

Questionnaire participants play normally without think-aloud instructions. Shared
information is identical; the method-specific difference is intentional.

## 3. Tasks and recording boundaries

Do not reveal fault coordinates, where to restore power or optimal power allocation.
The three runs reuse one vessel rather than introducing three new maps.

| Task | Player goal | Observe | Completion evidence |
| --- | --- | --- | --- |
| T1 / Run 1 | Deal with a leak and continue | Discovery, route finding, click-once/cancel controls and repair feedback | A leak closes through real interaction and the next stage is reached |
| T2 / Run 2 | Respond to leaks and a power fault | Power trade-offs and how the tripped engine bus is found and restored | A power choice has a real system consequence and the next stage is reached |
| T3 / Run 3 | Attempt delivery under flooding/life-support pressure | Depth/movement feedback, unavailable ladder, oxygen risk | Delivery; if failure occurs, record it and attempt the real retry |

Allow up to 20 minutes of play, excluding briefing and questionnaire/debriefing.
Record incomplete tasks; do not use F8 or QA controls to finish them.
Measure first repair from the first leak's appearance to closure. If its start
cannot be observed reliably, mark timing unavailable rather than guessing.
Distinguish misunderstanding, deliberate risk and implementation problems; retain
an unknown cause when evidence is insufficient.

For D-related records, also note repair interruptions and trips down a ladder or
into a compartment that cannot reach the current target. Do not count ordinary exploration as an
error. After the relevant task, use neutral questions such as "What changed after
the repair?" and "What did you expect the pump to do?" Record explanations and
categorise repair/drainage and flooding understanding as clear, unclear or
not_assessed, supported by the participant's words. Use not_assessed when the
relevant situation was not experienced or the evidence is insufficient. Do not
give the intended answer or treat success alone as proof of understanding.

## 4. Moderator assistance

- During silence, ask "What are you thinking now?", not "Why don't you repair this?"
- When help is requested, first ask "What were you trying to do?"
- If help is still wanted, give minimal clarification. Record its time, wording and
  content, and mark the affected task assisted.
- Do not recommend optimal strategies or operate controls for the participant.
- Stop for discomfort, browser failure or inability to continue; do not demand
  completion merely to fill a dataset.
- Afterwards, ask neutral questions such as "What did you expect to happen?" or
  "What information led to that choice?"

## 5. Post-play questionnaire — Q01–Q05

The following preserves the **administered** instrument, not the earlier
draft's clarity/ease anchors. It added Q2a and a fourth open question. Do not
silently merge differently worded instruments in later results.

Record anonymous ID, build, browser/device class, management-game experience
(none/occasional/frequent), and furthest run reached. Each rating also offers
"Not experienced / cannot judge"; that answer is not a neutral score of 3.

Except Q8: 1 strongly disagree, 2 disagree, 3 neutral, 4 agree, 5 strongly agree.
Q8: 1 very low, 2 low, 3 moderate, 4 high, 5 excessive pressure.

| Item | Statement / question | Measure |
| --- | --- | --- |
| Q1 | I understood what I needed to do next. | Agreement |
| Q2 | Moving around and using ladders was easy. | Agreement; N/E if ladders not used |
| Q2a | Movement alone was easy. | Agreement; supplement, not a replacement ladder score |
| Q3 | I could locate the leak that needed repairing. | Agreement |
| Q4 | The game clearly showed repair progress and completion. | Agreement |
| Q5 | Water and warning cues helped me understand the danger. | Agreement |
| Q6 | I understood how power decisions affected the submarine. | Agreement |
| Q7 | I knew how to recover from a power failure. | Agreement |
| Q8 | How much pressure did you feel? | Pressure |
| Q9 | I had meaningful options when problems occurred. | Agreement |
| Q10 | I enjoyed this play session. | Agreement |

Open questions:

1. When were you most unsure what to do next? Describe what was happening.
2. Choose an important decision: why did you make it, and how did its result
   differ from your expectation?
3. If you could change only one thing, what would it be, and why?
4. Which part would you like to keep?

Before future sessions, record optional age band, weekly computer-game hours,
relevant genre experience, keyboard/mouse familiarity and any desired display,
sound or accessibility adjustment. These fields were not completed in the initial
records (only ages were supplied); do not fill them from names or behaviour.

This is a custom questionnaire, not SUS or NASA-TLX; do not calculate a purported
standardised score. Interpret Q8 with Q9 and comments: pressure is not automatically
good or bad, and controllable tension differs from helplessness.

## 6. Records and analysis

Use the blank [observation](Evaluation/observation-template.csv),
[questionnaire](Evaluation/questionnaire-template.csv) and
[improvement](Evaluation/improvement-template.csv) records. Headers are not completed
sessions. Quote CSV fields containing commas/newlines, or use a spreadsheet.
Preserve administered wording and Q2a in the actual [rating table](Evaluation/2026-10-21/README.md#questionnaire-ratings).
The earlier blank questionnaire CSV is a historical draft without Q2a, not the
schema used to calculate the initial results.

- Outcomes: independent / assisted / failed / not_reached. Retain failures and help.
- Think-aloud timings are diagnostic; do not infer causal differences against the
  normally-playing questionnaire group.
- Report small-sample counts/distributions (for example, 2/5), not population claims.
  Show valid denominators and separate not-experienced answers.
- Report individual timings and median/range; separate assisted and incomplete cases
  rather than entering zero or mixing them into independent success times.
- Group comments into navigation, controls, feedback, decisions and pacing. Another
  member checks interpretations, including evidence against expectations.
- Fix crashes and blocked required paths urgently. Repeated confusion prompts
  investigation, not statistical-significance claims or mandatory redesign.
- Record evidence → suspected cause → smallest change → retest → remaining issue.
  Identify repeat participants and new builds; retests do not replace initial counts.
- Explain final methodology and findings within REPORT.md; raw files support rather
  than replace a self-contained report.

## 7. Team agreement and actual progress

The team agreed to the methods in Zoom on 7 October 2026. Use the root
[Responsibilities](../REPORT.md#responsibilities) table rather than a second,
conflicting role list. Evaluation work packages are not historical GDD-writing
roles. The supplied records do not establish who hosted each session.

On 21 October Nick analysed the initial data and implemented small interaction,
orientation and task-feedback changes. The dataset used older commit `a83d3af`;
these revisions and the earlier `375a808` integration changes need fresh checks
with people. Do not report developer physics/build checks as human retests.

For the next study, freeze the new commit, record its URL/settings, complete the
missing recruitment/experience/consent/pilot details, and test first repair
through delivery using the normal route. Give retests distinct IDs and identify
returning participants. Log completion, assistance and missing coverage honestly.
Each member still verifies the deployed game.

Two [supplementary accounts](Evaluation/SUPPLEMENTARY_PLAYTESTS.md), reported
22 October, describe completing the first leg without shortcuts on a
pre-revision version, with the overall flow still unclear. They do not replace
or expand the five questionnaire returns and do not test the revised build.
