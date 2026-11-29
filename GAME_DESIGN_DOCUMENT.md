# Game Design Document — *Abyssal Echo*

## Table of Contents

- [1. Game Overview](#1-game-overview)
- [2. Story & Narrative](#2-story--narrative)
  - [2.4 How the Story Unfolds](#24-how-the-story-unfolds)
- [3. Gameplay & Mechanics](#3-gameplay--mechanics)
- [4. Level & World Design](#4-level--world-design)
  - [4.3 Level Differentiation](#43-level-differentiation)
  - [4.5 Progression](#45-progression)
- [5. Art & Audio](#5-art--audio)
- [6. User Interface (UI)](#6-user-interface-ui)
- [7. Technology & Tools](#7-technology--tools)
- [8. Team Communication, Schedule & Task Allocation](#8-team-communication-schedule--task-allocation)
- [9. Potential Challenges](#9-potential-challenges)
- [10. References](#10-references)

---

## 1. Game Overview

### Core Concept

*Abyssal Echo* is a 2.5D submarine management sim set 150 years from now, under the ice of Europa. The player runs *Echo-4*, an old maintenance sub moving cargo between a shrinking chain of relay stations.

The view is fixed and slightly angled down into the vessel — full 3D interior, 2.5D movement. The player moves in four directions on each deck (fore/aft plus in/out of the foreground) and switches decks via ladders. The player never leaves the submarine. There is no EVA and nothing is rendered outside. What's out there comes through as sonar blips, radio static, and the hull groaning under pressure.

The game is about keeping an old machine running. Nothing is trying to kill you — corrosion, fatigue, and a power budget that never quite stretches far enough are the opposition. The sub's maintenance intelligence, ECHO, is as old as the hull and gets less reliable the more damaged things get. By the end of the run you're trusting the dials, not the readouts.

### Relevant Genres

| Genre | Role in the design |
| --- | --- |
| **Management / systems sim** | Core loop: monitor gauges → diagnose failure → traverse to the fault → repair or re-route. Four interdependent subsystems draw from a single power budget that cannot satisfy all of them at once. |
| **2.5D interior sim** | 3D-rendered environment with four-directional movement on each deck (fore/aft + in/out of foreground), plus ladders between two decks. The fixed angled view provides spatial depth while keeping navigation simple and readable. |
| **Survival (light)** | Resource attrition across hull integrity, oxygen, and power, but without permadeath or harsh roguelike elements. A single station save is written after each docking and before each departure, and the player is never locked out of content. |
| **Atmospheric / narrative sim** | Quiet, deliberate pacing with tension building through system degradation rather than jump scares. Story is delivered through diegetic text on the command console and radio traffic, not through cutscenes. |

**Comparable titles and what the design takes from each:**

| Title | Influence |
| --- | --- |
| *Barotrauma* | Submarine compartment structure, maintenance systems, and the tension of managing a failing vessel under pressure. *Abyssal Echo* simplifies by removing EVA, combat, and multiplayer. |
| *FAR: Lone Sails* | Vehicle maintenance as the core activity, travel as atmosphere rather than action, and emotional weight carried by the vessel itself rather than by dialogue. |
| *Iron Lung* | Claustrophobia, limited visibility, and the pressure of operating blind inside a metal tube. *Abyssal Echo* uses a lighter tone and a functioning vessel rather than a derelict one. |

### Target Audience

Mainly for players who like atmospheric management games where the environment is the challenge. Probably people who've played *FAR* or *Barotrauma* and wanted something smaller and quieter. Also for fans of slow-burn atmospheric games like *Firewatch* or *Outer Wilds* who care more about mood and place than action. Younger adult players in particular — the session is short enough for user testing, and the controls are simple enough that you don't need to be a management sim regular to pick it up.

### Unique Selling Points (USPs)

1. **One vessel you get to know.** Over four story legs you learn the layout, the sounds, and the little quirks of *Echo-4* — a 73-year-old hull with patches from a dozen previous operators. You don't just navigate the sub; you get used to it.

2. **Systems that actually fight each other.** Ballast, life support, sonar and welding all pull from the same power budget. Welding a leak blurs the sonar so you lose sight of the next hazard. Flooding adds weight and pushes the sub deeper. You're never just doing one thing — you're choosing what to ignore.

3. **ECHO gets it wrong.** The maintenance AI is as old as the hull, and as damage piles up its numbers stop matching the physical gauges. You have to learn to trust what you see over what the screen says. It's a narrative beat that uses the existing HUD, no extra UI needed.

4. **You feel it before you read it.** Lighting shifts, mechanical sounds, gauge needles, vibration, sonar pings. Alarms pulse on the walls. Water starts dripping, then rushing. The engine changes note under load. Oxygen low and the whole world sounds muffled. The sub's condition is everywhere before it's on a meter.

---

## 2. Story & Narrative

### 2.1 One Hundred and Fifty Years Ahead

The story takes place in **2176, one hundred and fifty years after 2026**.
Europa's settlement, its long retreat, and the loss of the industry that built
these vessels all fall inside that interval. The machine's age, its accumulated
repairs, and the absence of any replacement infrastructure make that history
visible without relying on exposition.

```mermaid
flowchart LR
    A["2081: Ice crust breached; first drill station"]
      --> B["2094: Vent-line boom; 19 stations lit"]
    B --> C["2118: Surface colonies fail; retreat below the ice"]
    C --> D["2149: Fabrication capacity lost; no new hulls built"]
    D --> E["2176: Present day; 6 stations and 4 working submersibles"]
    style E fill:#17414e,stroke:#c58620,stroke-width:2px,color:#dce9ec
```

Humanity reached Europa's subsurface ocean in the 2080s and, for about thirty
years, prospered there. The retreat that followed was gradual and undramatic: the
surface habitats were abandoned first, then the outer vent lines, then the
capacity to manufacture replacement pressure hulls. By 2176 the remaining
population lives on six relay stations strung along a thermal vent, and the ice
ceiling is too unstable to cross. The only route between stations is the dark
water beneath it.

### 2.2 Setting and Main Conflict

The player operates *Echo-4*, one of four surviving **Echo-class** maintenance
submersibles. It was commissioned in 2103, has been patched by roughly a dozen
previous operators, and no longer has a manufacturer to complain to.

There is no antagonist in the usual sense. The conflict is attritional: pressure,
corrosion, and a power budget that is smaller than the sum of what the vessel
needs. Every run is a negotiation between four subsystems that cannot all be fed
at once. Winning means arriving, not defeating anything.

A secondary tension sits closer to home. The vessel's own maintenance
intelligence, **ECHO**, is as old as the hull, and its telemetry drifts out of
agreement with the physical gauges as damage accumulates. The player begins the
game trusting the console and ends it trusting the dials.

### 2.3 Characters

| Character | Role | Motivation | Appearance and voice |
| --- | --- | --- | --- |
| **The Operator** (player) | Silent protagonist, referred to only by service number *4-Bell* | Deliver the cargo; there is no larger ambition, and that is the point | A simple operator avatar is visible in the fixed side-on view; no first-person hand shots or reflection sequences are required |
| **ECHO** | The vessel's maintenance intelligence | Keep the hull sealed. It is indifferent to the cargo, which is the source of its friction with the player | Amber `Share Tech Mono` text on the command console. Terse, procedural, increasingly unreliable |
| **Marrow** (Relay 5) | Dispatcher | Sign the manifest and move the player along | Text-only radio. Clipped, impatient, professionally warm |
| **Ket** (Relay 9) | Junior dispatcher | Curiosity. Speculates about the cargo because nobody tells them anything | Text-only radio. Over-shares, uses too many words |
| **Vent Terminus** | Destination | None. It is an automated beacon | A single repeating tone and one line of text. The absence of a human voice is the ending |

The supporting characters are text streams plus sound cues; none needs a
separate model, rig, or recorded voice. Only the operator needs the simple
visible avatar used for movement, keeping the narrative asset cost low.

### 2.4 How the Story Unfolds

Narrative delivery is entirely diegetic text: console output from ECHO, and radio
traffic printed to the same scrollable console. There are no cutscenes and no
dialogue choices. The implemented campaign, **The Fourth Echo**, is a four-leg
quest DAG: story, task and hazard nodes unlock each other, and every task node
adds a checklist row whose interaction target stays highlighted until done.
The node graph, trigger conditions and hint ids live in
[QuestGraph.cs](Assets/AbyssalEcho/Scripts/Events/QuestGraph.cs), with authored
event placement in
[TransitStoryEvents.cs](Assets/AbyssalEcho/Scripts/Transit/TransitStoryEvents.cs).

| # | Trigger | Beat | Delivered by | Approx. length |
| --- | --- | --- | --- | --- |
| 1 | Session start, docked at Vent Alpha | ECHO boots, reads the manifest: one sealed data core for Vent Terminus. The opening checklist teaches torch, breakers, welding, hatch drainage, reactor start and pumping | Console + checklist | 20 s + tasks |
| 2 | Leg 1 transit, first breaches | ECHO explains each sudden fault (fatigued seams, pressure bursts) as it happens; Marrow notes that more stations went dark this year | Console + radio | 15 s |
| 3 | Dock at Relay 5 | Marrow signs the manifest; an optional recorder pickup preserves the first of three station records | Radio, 3 lines | 15 s |
| 4 | Leg 2 transit | Surge faults trip junctions and split the route; Ket cuts in from Relay 9 and speculates about the core | Radio + console | 15 s |
| 5 | Dock at Relay 9 | Ket's channel carries only an automated repeat; a second optional record can be recovered | Radio, 2 lines | 10 s |
| 6 | Leg 3 transit | The route runs deeper than full ballast allows; ECHO walks the player through flooding an upper compartment through the ballast hatch to reach 335–365 m. A third record waits off the route | Console + checklist | 20 s |
| 7 | Leg 4, K-12 Listening Post → Vent Terminus | CORE PLAYBACK: the core replays the vessel's own failure predictions, and the scripted breaches arrive as foretold | Console, 4 lines | 25 s |
| 8 | Dock at Vent Terminus | The beacon acknowledges receipt through the handshake; ECHO logs the delivery and powers down its own diagnostics | Console, 4 lines | 25 s |
| 8b | **All three records recovered** | The beacon appends one further reply, addressed to the operator by service number — the alternate ending | Console, 1 line | 5 s |

The story is carried by the vessel's condition; the text only labels what the
player has already felt through the systems.

### 2.5 Relationship to the Theme

Across the hundred and fifty years from 2026 to 2176 the design traces an arc of
expansion followed by contraction. What that leaves on Europa is not a ruin but a
maintenance obligation. The player is not rebuilding the future and not mourning
it; they are keeping one machine running for another four kilometres. See
[§10 Theme Compliance Statement](#10-theme-compliance-statement) for how this
propagates into mechanics, visuals, and audio.

---

## 3. Gameplay & Mechanics

### Player Perspective

The camera is fixed at a slight angle down into the submarine — three-quarter view, not top-down, not side-on. It shows both the compartment layout and the tops of the machinery, which is enough to navigate by without needing a minimap.

A small operator avatar (callsign 4-Bell) moves through the sub in real time. WASD handles four-directional movement on each deck — it's 2.5D, not 2D, so the player can walk fore/aft and also move between the foreground and background of each compartment. Ladders between decks are used by pressing E, same as other interactions. The mouse handles interaction selection and UI.

The fixed angle does a few things at once. It keeps things readable — you can see what's in each compartment without rotating the camera. It makes the space feel confined — you're always looking into a tube, not surveying from above. And it gives us stable flat surfaces (bulkhead panels, sonar screens, water planes) to host the four shader effects from §7.4.

### Controls

During a voyage, the upper-left **CURRENT OBJECTIVE** card recommends one next step, with its compartment and operating instructions. Start by pressing **F** to turn on the flashlight. The card follows actual quest progress across the four story transits; nearby equipment prompts and the ECHO log remain available for local controls and earlier messages. Entering a station's target zone does not dock automatically: use the docking device in Airlock, then depart through the station screen.

Designed for **PC web browser / WebGL**, keyboard + mouse. No controller required. No complex key combos.

| Action | Input | Purpose |
| --- | --- | --- |
| Move operator | `W` `A` `S` `D` | Four-directional movement on the current deck |
| Interact / repair | Left click | Doors, ladders, consoles; click once to weld or repair, RMB cancels |
| Scroll story console | `↑` `↓`, mouse wheel, or drag | Review earlier ECHO/radio lines; hold an arrow to accelerate |
| Select menu / UI | Mouse click | Station screens, trade interface, pause menu |
| Toggle flashlight | `F` | Toggles a small personal light for dim or flooded areas |
| Emergency hull patch | `R` | Consumes a carried repair kit to restore hull integrity |
| Pause | `Esc` / `P` | Pause menu with settings, resume, and quit |
| Review shortcuts / FPS | `F10` / `F3` | Optional review shortcuts / local frame-rate readout |

Channeled interactions (welding a breach, repairing a junction) start on a single
click, lock movement, and drain the carried battery; moving away or right-clicking
cancels while preserving partial progress. This turns traversal time into a
resource: reaching a fault in the far compartment costs time the player could
spend monitoring other systems.

### Core Mechanics

Four systems, none particularly complicated on its own. What makes it work is how they pull against each other. No combat, no EVA, no crew AI — just the sub and you.

#### Power Routing

The reactor puts out a fixed amount of power, and the player splits it between four subsystems from the console. You can't run everything at once. Crank one up and something else suffers.

| Subsystem | Powered | Starved |
| --- | --- | --- |
| Ballast | Controls dive depth; pump water in/out to adjust buoyancy | Pump unpowered; depth drifts down as flooding adds weight |
| Life Support | Oxygen regenerates at `restoreRate` | O₂ drops at `decayRate`; audio muffles when low |
| Sonar | Next hazard shown clearly with distance and type | Readout blurs; you don't know what's coming |
| Weld Junction | Normal repair speed | Repair takes twice as long |

Sonar and the weld station share a power junction — **welding a leak makes the sonar worse**. You trade information about the next problem for fixing the current one. It's the main decision the player keeps coming back to.

#### Leaks and Repairs

Breaches spawn during transit, mostly on the lower deck. While one's open, hull integrity drains and water rises in the compartment. You can hear and see a leak before you reach it: dripping first, then rushing water, then the water plane rising from the floor.

Water level has three stages:
- **Knee-high:** movement slowed to 0.6×. Still walkable.
- **Chest-high:** movement slowed to 0.3×, interaction channels take 50% longer.
- **Submerged (over head):** underwater post-processing shader kicks in, oxygen drains at 3× the normal rate. You can still move and interact but you're basically drowning.

To fix a breach, walk over and click once to start a short weld channel. Moving
away or right-clicking cancels while keeping partial progress. Seal it and water
stops coming in; a powered compartment pump then drains the water directly
overboard, and the sub slowly returns to its baseline depth if the ballast
system has power.

Hull integrity is the only damage number in the game. Open breaches and prolonged submersion both eat into the same value, and when it hits zero the run fails. One number, clear failure state.

#### Station Trade and Upgrades

Docked at a relay station, the trade terminal lets you spend scrap earned from completed runs. The screen is just a menu — no people, no dialogue.

You can buy hull repair patches, oxygen canisters, and one-off upgrades like reinforced hull, a better pump, or a backup battery for extra power on the next run.

The same terminal is where the radio narrative shows up at each docking. Story and resupply share the screen.

The numbers in this section are design targets — final values come out of playtesting in the prototype milestone. Full parameters, timings and hazard counts are in [§4.2](#42-objects-and-how-they-interact) and [§4.5](#45-progression).

---

## 4. Level & World Design

### 4.1 The Game World

The world is a single vessel drawn in slightly elevated angled view and rendered in
3D: gameplay uses 2.5D movement (four directions on each deck, ladders between decks)
while the environment, lighting, and shaders remain fully three
dimensional.

The interior is six compartments arranged as a three by two grid, connected by three ladders. No exterior environment is rendered — the ocean outside exists only as sound, vibration, and sonar data.

The shared deck arrangement is shown in the Run 1 sketch in
[§4.3 Level Differentiation](#43-level-differentiation-three-runs-one-vessel).

Navigation: The game does not use a traditional minimap. Navigation information is instead integrated into the submarine's environment and interface, including its sonar system and identifiable compartments. Compartment labels and visually distinct machinery help the player understand their position within the submarine, while the sonar provides information about external hazards and upcoming docking points.

**Traversal costs.** 
Provisional values, to be tuned against the prototype in the prototype milestone:

| Action | Cost | Notes |
| --- | --- | --- |
| Walk one compartment | ≈ 2.0 s | Compartment ≈ 6 m at ≈ 3 m/s |
| Climb one ladder | ≈ 2.2 s in the current prototype | 1.6 s vertical traversal plus 0.3 s entry and 0.3 s landing; cannot be cancelled |
| Bow to stern, one deck | ≈ 6 s | Three compartments |
| Walk through flooded bilge | ×0.6 speed | Run 3 only, see §4.4 |
| Weld one breach | 3.0 s channel | Interrupted if the player moves |

### 4.2 Objects and How They Interact

| Object | Count | Role | Player interaction | Interacts with |
| --- | --- | --- | --- | --- |
| Reactor console | 1 | Sets the total power budget | Adjust slider | Power bus |
| Power bus junctions | 3 | Route the budget to four subsystems | Click to toggle allocation | All four subsystems |
| Ballast pump | 1 | Controls dive depth by pumping water in/out | Adjust fill level at console | Sub depth, hull pressure |
| Life support unit | 1 | Regenerates O₂ | Monitor, restart on failure | O₂ level, audio filter |
| Weld station (portable) | 1 | Seals breaches | Click once to start; drains battery | Leak points, sonar (shares the bus) |
| Leak points | 0 to 4 live | Drain hull integrity; add depth offset | Approach and weld | Hull integrity, sub depth |
| Sonar display | 1 | Reports the next event | Passive; shader showcase | Weld station (power contention) |
| Trade terminal | 1 | Station interface | Menu, docked only | Scrap, upgrades |

Figure D5 summarises the main causal relationships between power, ballast,
oxygen, leaks, hull integrity and failure. The table above and the numbered
dependencies below specify additional interactions not shown in this overview.

<p align="center">
  <img src="Images/d_object_interactions.png" width="900"
       alt="Figure D5: power allocation affects ballast and life support; unrepaired leaks add depth and reduce hull integrity; zero hull integrity or oxygen triggers a checkpoint retry">
</p>

*Figure D5. System interactions.* The supplied early-draft diagram shows the core
causal links, not the full parameter mapping. Its footer refers to the older
section numbering; objects and interactions are covered in §4.2 here.

Four dependencies are worth stating in prose because they are the ones that make
the loop interesting rather than merely busy:

1. **The budget is genuinely scarce.** Four subsystems draw from one fixed total,
   so raising ballast power necessarily starves something else. There is no
   allocation that satisfies everything.
2. **Welding degrades the sonar.** The weld station and the sonar display sit on
   the same junction, so the readout of the *next* hazard blurs while the player
   is repairing the *current* one. Repair is therefore paid for in information.
3. **Flooding adds weight, pushes you deeper.** Each open breach adds
   buoyancy loss. If the ballast pump can't keep up, the sub drifts down and
   outside pressure rises — hull damage gets worse. A leak you ignore becomes a
   deeper, more damaging problem.
4. **Hull integrity is the only damage pool.** Unsealed breaches and prolonged
   submersion both drain it. Concentrating every failure mode into one number
   keeps the fail state legible and keeps the UI honest.

The system parameters (`restoreRate`, `decayRate`, ballast tank capacity, and the two-tier subsystem draw) are owned by **Role A — Gameplay**. The values are design targets; the prototype establishes the final numbers and records the test conditions.

### 4.3 Level Differentiation:

The tables and sketches below are the original three-run design targets. The
implemented campaign now has four legs (see §2.4 and §4.5); the access-change
ideas here still apply, while exact event timing is authored in
[TransitStoryEvents.cs](Assets/AbyssalEcho/Scripts/Transit/TransitStoryEvents.cs).

the `Assets/` footprint stays small,
and every new obstacle is expressible as a collider toggle, a translucent plane,
or a movement multiplier. Each variation reuses the same baseline scene, and the traversal costs are
verified against the first playable prototype.

| | Run 1 · Shakedown | Run 2 · Surge | Run 3 · Descent |
| --- | --- | --- | --- |
| Route | Vent Alpha → Relay 5 | Relay 5 → Relay 9 | Relay 9 → Vent Terminus |
| Target transit time (excluding docking) | 2:30 | 3:00 | 4:00 |
| Spatial change | none | **C2 seals**, ladder 2 unusable | **Bilge floods**, ladder 3 sheared |
| Traversal effect | baseline | upper deck is cut in two | lower deck at ×0.6 speed, C3 becomes a dead end |
| New challenge layer | isolated leaks | power surge and route restriction | depth drift combined with O₂ decay and slower traversal |
| Peak concurrent hazards | 1 | 2 | 4 |
| Planned Unity implementation | baseline scene | block C2 access, disable ladder 2 traversal, change fault visuals | flooding plane, disable ladder 3 traversal, speed modifier; reset run-specific access state |

Figures D1–D3 are supplied early-draft sketches of the shared base layout.
Their Station 1, Station 2, Station 3 and destination labels correspond to
Vent Alpha, Relay 5, Relay 9 and Vent Terminus. The current table and run
descriptions define the access changes and take precedence over older
“team to specify” notes inside the images.

#### Run 1 · Shakedown

<p align="center">
  <img src="Images/d_run_1_layout.png" width="900"
       alt="Figure D1: Run 1 base layout, with six areas on two decks, three ladder connections, and an isolated-leak challenge">
</p>

*Figure D1. Run 1 — Shakedown.* The shared layout supports the first crossing
from Vent Alpha to Relay 5. The sketch does not mark exact leak positions.

Everything works. The run exists to teach movement, gauge reading, and the weld
channel, and its only pressure is travel time. Two breaches spawn on the lower
deck, never simultaneously.

#### Run 2 · Surge

<p align="center">
  <img src="Images/d_run_2_layout.png" width="900"
       alt="Figure D2: Run 2 base layout with the reactor and power bus highlighted as the source of power-related pressure">
</p>

*Figure D2. Run 2 — Surge.* The reactor and power bus are highlighted for the
Relay 5 to Relay 9 crossing. C2 sealing and the ladder 2 closure described
below are not drawn in this early sketch.

A bus fault seals C2 and takes ladder 2 with it. The shortest path between the
command deck and the forward compartments no longer exists, so the player must
commit to the lower deck and cannot cheaply return to the console. This is where
the power-routing decision acquires weight: the player is now setting an
allocation they will have to live with for thirty seconds rather than three.

#### Run 3 · Descent

<p align="center">
  <img src="Images/d_run_3_layout.png" width="900"
       alt="Figure D3: Run 3 base layout with the reactor, ballast pump and life support highlighted for combined failures and a low-oxygen finale">
</p>

*Figure D3. Run 3 — Descent.* The lower-deck systems face combined pressure
between Relay 9 and Vent Terminus. Flooding, the broken ladder 3 and the
resulting access restrictions are specified below but are not drawn here.

The bilge floods to knee height, ladder 3 shears off, and C3 becomes a dead end.
Traversal along the lower deck is reduced to ×0.6 speed at exactly the moment the player
most needs to move quickly, and the O₂ decay finale runs underneath everything
else. The run is designed to be failable, which is why the retry rule in §4.5 is
generous.

### 4.4 Physics

Physics is bespoke and deliberately shallow. Unity's rigid-body solver is not
used for gameplay, which avoids the WebGL performance and determinism problems
that a full simulation would introduce.

| Model | Representation | Behaviour |
| --- | --- | --- |
| **Vessel depth** | one `float` in metres | eased toward a target set by ballast pump; rate depends on power |
| **Hull damage / stress** | one normalised damage value, 0 to 1, equal to `1 - hullIntegrity` | increases with depth pressure, and while any breach is unsealed |
| **Flooding** | one `float` water level per compartment | rises while a breach is unsealed; adds downward depth offset; drives speed multiplier |
| **O₂** | one `float`, 0 to 1 | `restoreRate` while life support is powered, `decayRate` otherwise |

Deliberately **not** simulated: rigid-body collisions, buoyancy, ragdolls,
fluid dynamics, per-object mass, and any exterior ocean geometry. Each was
considered and rejected on cost grounds, and none is needed for the four
decisions the player actually makes.

**Hook into the shader work.** The alarm-light shader receives the same
normalised damage value (`1 - hullIntegrity`) used by the hull-state model.
Above a damage threshold, the alarm level rises and bulkhead surfaces pulse red,
making hull damage visually readable from anywhere in the compartment. The
flooded-underwater post-processing shader is driven by the local water level
in the player's current compartment — the effect intensifies as the player moves
deeper into flooded water. The prototype demonstrates both responses in real
time.

### 4.5 Progression

A complete Story session consists of four legs separated by three intermediate
dockings: Vent Alpha → Relay 5 → Relay 9 → K-12 Listening Post → Vent Terminus.
Docking, trade, opening and ending text, and retries add to the transit time, so
a normal playthrough is **longer than ten minutes**. In-transit narrative runs
alongside gameplay rather than adding a separate cutscene. Endless mode reuses
the same loop with procedurally generated legs of rising density instead of the
authored finale.

Each leg follows the same loop: depart, survive transit, dock, and resupply.
A single save slot is written after each docking and again immediately before
departure; failure offers **Load save** (returning to that station state) or a
new game, rather than a per-run checkpoint retry. Story and Endless share the
slot, and an oxygen top-up on loading prevents an unrecoverable save.

```mermaid
flowchart TD
    S["Vent Alpha: Briefing and manifest"] --> R1["Leg 1: Shakedown tutorial chain"]
    R1 --> Q1{"Hull and O2 remain above zero?"}
    Q1 -- "No" --> F1["Load Vent Alpha station save"]
    F1 --> S
    Q1 -- "Yes" --> D1["Relay 5: Trade, repair, radio, record 1"]
    D1 --> R2["Leg 2: Surge faults and route changes"]
    R2 --> Q2{"Hull and O2 remain above zero?"}
    Q2 -- "No" --> F2["Load Relay 5 station save"]
    F2 --> D1
    Q2 -- "Yes" --> D2["Relay 9: Resupply, record 2"]
    D2 --> R3["Leg 3: Deep descent via ballast backflow"]
    R3 --> Q3{"Hull and O2 remain above zero?"}
    Q3 -- "No" --> F3["Load Relay 9 station save"]
    F3 --> D2
    Q3 -- "Yes" --> D3["K-12 Listening Post: Record 3"]
    D3 --> R4["Leg 4: CORE PLAYBACK and the final approach"]
    R4 --> E(["Vent Terminus: Delivery; reply if all records held"])
    classDef retry fill:#2a1a18,stroke:#b8543f,stroke-width:2px,color:#e6d6d2
    class F1,F2,F3 retry
    style E fill:#17414e,stroke:#c58620,stroke-width:2px,color:#dce9ec
```

Loading a save preserves cargo, completed legs, door/hatch positions, capacitor
charge, torch state and story flags; completed narrative beats are not replayed
automatically. All numerical timings and thresholds in this section remain
provisional until playtested.

#### Difficulty Curve

Difficulty is expressed as the number of hazards live at any one moment, and it
is shaped so that each run introduces a new **challenge layer or combination**.
The three-run numbers below are the original planning targets; the implemented
four-leg tuning and event schedule live in
[QuestGraph.cs](Assets/AbyssalEcho/Scripts/Events/QuestGraph.cs) and
[TransitStoryEvents.cs](Assets/AbyssalEcho/Scripts/Transit/TransitStoryEvents.cs).

<p align="center">
  <img src="Images/d_difficulty_progression.png" width="900"
       alt="Figure D4: qualitative progression from isolated leaks to power disturbances and then combined failures with low oxygen, separated by docking opportunities">
</p>

*Figure D4. Qualitative difficulty progression.* Blocks indicate challenge
types, not event counts, simultaneous hazards or measured difficulty. The
Station 1/2/3 labels use the same route mapping as Figures D1–D3. The table
below records the current numerical design targets.

| Run | Target transit time | Target hazard events | Peak concurrent | New challenge layer | Mean time budget per event |
| --- | --- | --- | --- | --- | --- |
| 1 · Shakedown | 2:30 | 2 | 1 | isolated leaks | ≈ 75 s |
| 2 · Surge | 3:00 | 6 | 2 | power surge and route restriction | ≈ 30 s |
| 3 · Descent | 4:00 | 9 | 4 | depth drift plus O₂ decay and slower traversal | ≈ 27 s |

The final column divides transit time by event count and is a planning average
rather than a spawn interval. Run 1 contains exactly two non-overlapping
breaches, and event timing leaves enough room to reach and repair each one
before docking.

The intended hazard count drops to zero at each docking. This recovery window
lets the player spend scrap, re-read the sonar and receive the narrative beat
before the next rise in pressure.

#### Failure, Retry, and Scoring

**Fail condition.** Hull integrity or O₂ reaches zero at any point during transit.
The current run restarts from its **last docked station** with cargo intact and
the failed-attempt counter incremented: Run 1 → Vent Alpha, Run 2 → Relay 5,
Run 3 → Relay 9. Completed runs remain complete; progress within the failed run
is retried. The checkpoint restores its saved hull, oxygen, power, and access
state so the player does not respawn into an immediately fatal condition.

**Demonstration path.** `F8`, listed under Controls in §3, loads a predefined
valid checkpoint **docked at Relay 9, ready to begin Run 3**. It does not jump to
Vent Terminus or automatically complete the final run. The preset must include
valid cargo, hull/O₂ levels, a usable power allocation, and the correct run and
access flags; stale hazards and timers from the previous run must be cleared.

For a short demo, first demonstrate movement, repair, power routing, the Run 2 route
restriction, and the visible shader effects; then use F8 to inspect the Relay 9
trade interface and play Run 3 through to the ending and grade card. The target
is to cover every implemented feature in **under ten minutes**, not to complete
the normal playthrough in that time. Verify this route with a stopwatch in the
WebGL build and record the actual duration before the prototype milestone. F8 and its pause
menu equivalent are demo controls and are disabled in the user-testing build.

**Grade.** An end-of-run card reports cargo delivered, systems kept online, and
elapsed time, and converts them to a letter grade. Provisional thresholds, to be
tuned once the gameplay parameter table is measured:

| Grade | Condition |
| --- | --- |
| **S** | zero failed attempts, hull ≥ 80 %, all four subsystems online at dock |
| **A** | zero failed attempts, hull ≥ 50 % |
| **B** | one failed attempt, or hull ≥ 25 % |
| **C** | delivered by any means |

The S grade is the replay motive. It also unlocks beat 8b in §2.4, which is the
only content in the game that is gated behind performance.




---

## 5. Art & Audio

### Art Style
The game uses a stylised, simplified 3D art style built around clear geometric forms, strong silhouettes, restrained detail, and a controlled colour palette. Rather than pursuing realism, environments and objects retain their most recognisable features while simplifying smaller details, shapes, and textures. Atmospheric lighting and colour are used to give otherwise simple environments a strong sense of place and visual character, allowing the game to remain visually rich without relying on dense or highly realistic assets. Tanking visual inspiration from FAR: Lone Sails, Firewatch, Outer Wilds, and Oxenfree.

The game’s fixed, slightly elevated angled perspective further shapes this visual approach. Objects, machinery, and structural elements need clear and distinctive forms so that they remain recognisable and readable from a distance and from the game’s consistent viewing angle. The submarine interior therefore interprets real mechanical and industrial elements through simplified geometry, preserving characteristic shapes and details while reducing unnecessary visual complexity. This allows individual compartments and pieces of machinery to remain visually interesting and identifiable without overcrowding the visible environment, while lighting, colour, and composition provide much of the surrounding atmosphere.



### Audio & Music
The game’s sound design aims to create a quiet and atmospheric soundscape that complements the visual environment and reinforces the feeling of operating an old submarine. The atmosphere is created through a combination of sparse background music and the sounds of the submarine and its surroundings, including machinery hums, metallic movement, water, and other environmental ambience. Together, these elements give the vessel and its environment a stronger sense of physical presence without making the normal state of the game constantly tense.

Music and ambient sound remain relatively subtle. Rather than relying on continuous or strongly melodic music, periods of travel can be carried primarily by environmental and mechanical ambience, with ambient music used selectively to establish mood or accompany significant locations and moments. This keeps the submarine itself present in the soundscape and supports the game’s quieter atmosphere while allowing changes in audio to become more noticeable when the player’s situation changes.

Gameplay sound effects are meant to be distinct enough that you can tell what's happening by ear. Sonar pings, pump noise, leaking water, weld sparks, alarms — each has its own character. The soundscape gets busier as the sub gets worse: more strain, more drips, more beeps, so the tension ramps up naturally without needing to add music. When oxygen gets low, all audio muffles, including the player's own footsteps. The sound itself is part of the feedback, not just decoration.


### Assets
Most artistic assets will be created by the team, particularly the 3D models, environmental objects, interface elements, and simple textures. The game’s stylised and simplified visual direction makes this approach practical, as assets can rely on clear geometric forms, limited detail, and relatively simple materials rather than highly realistic modelling or texturing. Models can be produced using tools such as Blender and Unity ProBuilder, while textures and materials can be created or adapted to maintain a consistent handmade visual style.

Where creating an asset from scratch is unnecessary or impractical, suitable free or openly licensed resources may be used and modified to fit the game’s visual direction. Candidate sources include general game-development asset libraries and sound library such as freesound, Quaternius, Poly Haven, ambientCG, and pixplayaudio, with additional royalty-free libraries used where appropriate. Any externally sourced assets will be checked for licensing requirements and documented in the final asset list.
https://kenney.nl
https://ambientcg.com/list?sort=popular
https://freesound.org
https://pixabay.com/music/


game overall colour palette:
￼
![Game overall colour palette](Images/203212be4f83f0a87489eb3d7448a6064143ba62acaff6a9a2a8fce4e9fd4aed.jpg)

Game conceptual art:
background: 
Large simple shape, minimal detail, depth through living and scale
(For reference only, Generated with chatgpt))
![Background concept](Images/image.png)

Submarine Design Concept

This concept explores the submarine’s overall visual direction, emphasising a simple, readable silhouette and simplified geometric construction. The design combines advanced technology with an aged, repeatedly maintained appearance, avoiding both highly detailed realism and a clean, modern sci-fi aesthetic.

(For reference only, Generated with chatgpt)

![Submarine Design Concept](Images/beee4e7ecfe81a7ba7e56eee0381079a9ae1c18340c1db0364a707a6af202c17.png)
￼

Submarine Interior Concept



The interior emphasises simplified forms, distinct functional spaces, and a warm, inhabited atmosphere. Deep teals and amber light create visual contrast between the operational spaces and the sense of pressure outside.
![Submarine Interior Concept](Images/3CFBA43F-44FE-49E8-91FA-30714893ECB9.PNG)



this is an older concept explores the possibility of using a two-level cutaway layout. While the cutaway approach helped establish the submarine’s internal structure and organisation, the project has since moved towards the current slightly elevated angled perspective for aesthetic reasons and to create a stronger sense of spatial depth
(For reference only, Generated with chatgpt)

![Earlier Submarine Interior Concept](<Images/image 3.png>)

Player Character concept: 

The player character uses a deliberately simple, faceless design with a clear geometric silhouette. Minimal surface detail keeps the character readable from the game’s fixed camera and consistent with the simplified visual style of the environment.
(For reference only, Generated with chatgpt)
![Player Character Concept](Images/d3bdf4499401caac6bae119c78d71b4e975e0a34d1c88e748f430fe5f30c11eb.png)
￼

FAR: Lone Sails—Primary Visual Reference

FAR: Lone Sails is a major reference for the game’s overall creative direction. Like our game, it centres on travelling through an environment while maintaining and operating a vehicle, with much of the experience built around quiet exploration, routine interaction, and the changing condition of the journey itself. Rather than relying heavily on dialogue or explicit narrative, FAR communicates much of its emotion through visual atmosphere, environmental changes, music, and sound.

![FAR: Lone Sails visual reference](Images/29a8ffcba3e49e6c4433bec1c44c3fae305d6f44a1028badc9be34ef3438ec7b.JPEG)
![FAR: Lone Sails visual reference](Images/ef1fcf6ddaa276bf64476e1e831364e90bfa415cbede0e73ed37c0d9b52738b9.jpg)

FAR uses a relatively simple internal layout with clearly separated and recognisable machinery and spaces. Our submarine will require a more complex layout, with two floors, multiple compartments, ladders, and navigation between different systems, but the same emphasis on clear silhouettes, readable spaces, and visually distinct machinery can help prevent the interior from becoming overcrowded.

￼
![FAR: Lone Sails interior reference](Images/fd2de4badd779d3e13aebd11cecdc31188e92c566dcf9e26abad941f6afff238.jpg)



Oxenfree—Lighting and Atmosphere

Oxenfree provides a useful reference for the use of environmental lighting and colour within a simplified art style. Light sources visibly affect the surrounding environment rather than appearing as isolated bright objects, allowing relatively simple scenes to develop a strong atmosphere through colour and illumination. A similar approach can be used inside the submarine, where warm operational lights, cool emergency tones, and changing warning lights can influence the colour and appearance of nearby surfaces and help communicate system state.

![Oxenfree lighting reference](Images/a97c8f6214caa01fc612711ac40fea469ba7366b070dc7fc10d46aef6da0b275.jpg)

![Oxenfree atmosphere reference](Images/49403be7e0b8b260a226363d09263ba2e37dc21ea2839656cfc62c82da237917.jpg)

Outer Wilds—Interior and Machinery

Outer Wilds provides useful inspiration for the submarine’s interior and mechanical design. Its technology feels functional, handmade, and repeatedly maintained, with exposed equipment and irregular arrangements giving spaces a lived-in quality. This approach can help our submarine feel old and continuously repaired without requiring highly detailed or realistic assets, while the simplified geometric forms remain consistent with the game’s overall art style.

![Outer Wilds interior and machinery reference](Images/2b5f452353a8aeb33f3976e25ebce9b6e79507022f28a00c4d0d63f8701fce45.jpg)

Firewatch—Shape and Colour

Firewatch is a good reference for making simple geometry read clearly. Its shapes are recognisable even with limited detail, and the colour palette plus lighting do most of the atmosphere work. For our submarine, the same idea applies — clean geometry, a tight palette, and lights that change with the sub's condition can carry a lot of mood without needing high-poly models or complex textures.

￼
![Firewatch shape and colour reference](Images/4906e669820a9aa2ae4150522c4fd940b68ff5d057dd1ec3d698566922fa87dc.png)


---

## 6. User Interface (UI)

### UI Overview

UI is **diegetic-leaning** — most info lives on in-world consoles, with minimal screen-space chrome.

| Element | Placement | Function |
| --- | --- | --- |
| Power routing panel | On the reactor console (in-world) | Sliders for 4 subsystems |
| Hull/O₂/fuel meters | In-world gauges beside each system | Live readouts |
| Sonar display | Wall-mounted screen (in-world) | Shows next event + station distance — **shader showcase** |
| Trade terminal | Pop-up when docked | Buy repairs/supplies/upgrades |
| Pause menu | Screen-space overlay | Settings, start Run 3 from Relay 9 (demo build only), quit |
| End-of-run summary | Screen-space card | Grade + stats |

### UI Layout (in-world command console)

The command console groups the holographic sonar display, four power-routing sliders, hull/O₂/fuel gauges, and the current run status (Station N → N+1). The minimal screen-space interface contains only a crosshair or cursor and contextual prompts such as “Hold E to weld”.

**Aesthetic consistency:** all screen-space UI uses the Orbitron/Share Tech Mono fonts and the amber-on-teal palette. No rounded "mobile app" chrome.

---

## 7. Technology & Tools

### 7.1 Development Stack

The technical stack is deliberately small and uses tools that a four-person team can maintain over a few months. Unity and GitHub form the core of the stack; the remaining tools are optional support tools chosen to reduce asset-production and documentation overhead.

| Tool | Version / target | Purpose | Why it is appropriate for *Abyssal Echo* |
| --- | --- | --- | --- |
| **Unity** | **6.3 LTS** | Game engine and Web build pipeline | Supports the 3D-rendered 2.5D scene, C# gameplay logic, materials, audio and Web deployment in one project |
| **C# / Unity API** | Unity 6.3 built-in | Gameplay systems | Used for power routing, leaks, ballast, O₂, hull state, checkpoints, scoring and run-state changes |
| **ShaderLab + HLSL/Cg-style `.shader` code** | Unity 6.3 built-in | Custom vertex/fragment shaders, one per member | Used for the four visible shader contributions; Shader Graph and Surface Shaders were deliberately avoided |
| **Git + GitHub** | Team repository | Version control, Issues and pull requests | Provides traceable individual contributions and a single source of truth for code, assets and GDD changes |
| **GitHub Projects / Issues / Discussions** | Web service | Planning and design-decision record | Keeps task ownership, blockers and design decisions visible to the whole team |
| **ProBuilder** | Unity package | Greybox and simple interior geometry | Fastest way to prototype the six-compartment submarine before spending time on final models |
| **Blender** | 4.x | Optional low-poly modelling | Used only when an original prop or module cannot be made efficiently with ProBuilder |
| **Audacity** | 3.x | Audio trimming, normalisation and compression | Keeps the small SFX/music set lightweight for Web deployment |
| **Krita / Aseprite** | Current stable version | Texture, icon and UI image editing | Suitable for the limited-palette, stylised visual direction without requiring a large art pipeline |
| **GitHub-Flavoured Markdown + Mermaid** | GitHub renderer | GDD text, tables and diagrams | The GDD lives in the repository as Markdown; Mermaid is useful for lightweight diagrams that remain editable in the repository |

### 7.2 Web Deployment and Technical Constraints

**Web is the deployment target**, so technical decisions are made for browser reliability rather than desktop-only visual complexity.

- A Web build will be produced from the first prototype week and re-tested at least weekly; editor-only success is not treated as sufficient evidence that a feature works.
- The project keeps the existing **no combat / no EVA / no exterior rendering / no rigid-body gameplay** scope boundaries. These reduce CPU cost, implementation risk and scene complexity.
- Vessel depth, flooding and oxygen are represented by small state variables as described in §4.4. Flooded-underwater effects are screen-space post-processing rather than fluid simulation. All four shader effects operate on or inside the submarine interior.
- Imported textures and audio will be compressed and reviewed before milestones. The repository will avoid unnecessary source media and duplicated assets, with the existing **250 MB `Assets/` budget** treated as a hard warning threshold.
- Expensive transparent layers, high-poly meshes, real-time lights and particle counts will be kept modest. Any visual effect that threatens the 30 fps target is simplified before adding new content.
- The short demonstration route described in §4.5 will be tested in the actual Web build, because input timing, loading and shader behaviour may differ from the Unity Editor.

### 7.3 Repository and Integration Conventions

The repository uses a simple ownership and review model so that four people can work in parallel without making `main` unstable.

| Area | Convention |
| --- | --- |
| Branches | Short-lived branches such as `feat/power-routing`, `level/run-2`, `ui/trade-screen`, `shader/sonar` and `docs/gdd-role-c` |
| Commits | Small commits with a clear verb and scope; avoid committing unrelated code, assets and documentation together |
| Pull requests | Used for changes that affect shared scenes, prefabs, gameplay interfaces, shaders or milestone-ready documentation |
| `main` branch | Must remain buildable; broken experimental work stays on a feature branch |
| Shared scenes/prefabs | Announce active editing through the relevant Issue before modifying a high-churn Unity scene or prefab |
| Design decisions | Decisions made in Discord are summarised in GitHub Discussions or the linked Issue so there is a permanent English-language record |
| Task tracking | Each significant task has an owner, status and acceptance criterion on the GitHub Project board |
| Documentation | README section numbers, figure labels, shader names and gameplay terminology are checked for consistency before merge |

### 7.4 Shader Plan (Individual Contribution)

Each team member will develop one custom Cg/HLSL `.shader` using handwritten vertex and/or fragment logic. Surface Shaders and Shader Graph will not be used. The planned effects support both the game's visual style and its existing mechanics.

| Member | Shader                         | Theme                                                  | Effect                                    | Key Parameters               |
| ------ | ------------------------------ | ------------------------------------------------------ | ----------------------------------------- | ---------------------------- |
| @Zoey11187 | Flooded Underwater Post-Processing | Theme 2 — Surface Appearance and Procedural Effects | Screen-space distortion, blue tint and caustics when the player is submerged in a flooded compartment | Flood level, distortion intensity, caustic speed |
| @yunxuanzhu4830 | Vision Cone Mask               | Theme 2 — Surface Appearance and Procedural Effects   | Darkens areas outside 160° cone in front of character    | Cone angle, fade width, darkness |
| @Ghh20102 | Alarm Light Stylised Shading   | Theme 1 — Lighting and Stylised Shading               | Interior surfaces shift to red pulse during alarm states | Alert level, pulse speed, alarm color |
| @nicklu22222 | Water Surface Vertex Deformation | Theme 3 — Animation and Geometric Deformation        | Flooded room water plane animates with waves             | Amplitude, frequency, speed, water level |

#### Shader Integration and Acceptance Checks

Gameplay scripts will supply the relevant material parameters. These values are initialised when entering a run or restoring a checkpoint, including through the F8 demonstration shortcut.

For a shader to be considered integrated rather than merely demonstrated in isolation, it must satisfy all of the following:

1. it is visible on its intended in-game surface during the normal or demonstration route;
2. at least one exposed parameter produces a clearly observable change;
3. the relevant gameplay state can drive that parameter where planned (for example hull damage → `_Damage`);
4. the effect works in the Web build, not only in the Unity Editor;
5. the individual author can explain the vertex/fragment logic and evidence it in `REPORT.md` with screenshots and references.

Detailed shader tasks, parameter wiring and test results will be tracked through GitHub Issues.

---

## 8. Team Communication, Schedule & Task Allocation

### 8.1 Communication Channels and Decision Rules

* GitHub Issues + Projects board — authoritative task list, ownership, blockers and acceptance criteria.
* Trello — tracks each member’s assigned work and overall progress, providing a simple overview of individual responsibilities and current status.
* GitHub Discussions — persistent record of design decisions that affect multiple sections/systems.
* Discord — informal real-time chat and quick coordination; any decision that changes scope, interfaces or milestones is summarised back to GitHub.
* Weekly meeting — approximately 1 hour via zoom/in person. Each meeting reviews the Project board, current blockers, milestone risk and next owners; brief minutes are posted to GitHub.
* All project-related communication is in English, so every member can follow the project history.

A decision that affects another member's work is not considered final until it is written in the relevant Issue/Discussion. If the team cannot resolve a technical or design disagreement during the weekly sync, the smallest testable option is prototyped and the decision is made from the result rather than by extending debate.

### 8.2 Merge-Conflict and Code-Review Protocol

- Short-lived feature branches (`feat/`, `level/`, `ui/`, `art/`, `shader/`, `docs/`) merge into `main` through pull requests.
- `main` must remain buildable. A member pulls/rebases the latest `main` before opening a PR that changes shared Unity files.
- High-churn scenes/prefabs (for example `StartScene.unity`) use an Issue comment or Project-board flag to indicate who is currently editing them.
- Scene/prefab conflicts are reconciled in Unity and tested after merge; **never force-push to `main`** to hide or overwrite a conflict.
- A PR that changes a shared gameplay interface, material property name, scene object path or public C# API must identify the dependent tasks/members in the description.
- At least one other member reviews milestone-critical PRs for obvious breakage and checks that the stated acceptance criterion is met.

### 8.3 Task Allocation (4 members)

The table below records how writing the original design document was divided between the four members. Development and evaluation responsibilities are summarised in
[REPORT.md](REPORT.md#summary-of-contributions).

| GDD role | Scope | Real name / GitHub username |
| --- | --- | --- |
| A — Gameplay | Game Overview; Gameplay & Mechanics; parameter testing and related diagrams | @yunxuanzhu4830 |
| B — Visual | Art & Audio; UI; palette, HUD, comparison artwork and key art | @zoey11187 |
| C — Technical / Editorial | Technology & Tools; challenges; communication/schedule/allocation; references; document rendering and release coordination | @Ghh20102 |
| D — Story / Levels | Story & Narrative; Level & World Design; Progression; level and interaction diagrams | @nicklu22222 |

### 8.4 Schedule

| Phase | Main tasks | Period |
| --- | --- | --- |
| Team setup | Repository setup, roles, merge protocol | 2026-08-10 to 2026-08-16 |
| Design document | GDD draft and visuals, review, consistency and figure checks | 2026-08-17 to 2026-09-06 |
| Prototype and shaders | Greybox interior and camera, core systems (power/leak/ballast), first shader versions, WebGL build and performance test | 2026-09-07 to 2026-09-13 |
| Shader review | Code review of each shader before integration | 2026-09-14 to 2026-09-20 |
| Full game | Content expansion and polish | From 2026-09-21; 21 days |
| User testing | User evaluation rounds and focused revisions | From 2026-10-12; 14 days |
| Release | Final WebGL release build | From 2026-10-26; 14 days |

**Cadence:** every member commits at least twice a week; the team lead verifies `main` builds in WebGL each Sunday before milestone deadlines.

---

## 9. Potential Challenges

The risks below focus on issues that could prevent the team from demonstrating the documented design within the project timeline. Each mitigation is designed to produce an early test rather than defer uncertainty until the final week.

| Risk | Likelihood | Impact | Early warning / trigger | Mitigation / contingency |
| --- | --- | --- | --- | --- |
| **Web shader incompatibility or visual differences** | Medium | High | Effect works in Editor but disappears, flickers or compiles differently in Web build | Test every shader in Web from its first integrated version; keep a simpler fallback branch/keyword-free version if a technique proves unreliable |
| **Frame rate below the 30 fps target** | Medium | High | Noticeable stutter during Run 3 or when all shader effects are visible | Profile weekly; reduce transparent layers, particles, mesh complexity and real-time lights before removing gameplay; favour baked/static lighting where possible |
| **`Assets/` grows beyond the 250 MB budget** | Medium | High | Repository/asset size jumps after importing audio, textures or model packs | Review imported asset size in each art/audio PR; compress textures/audio; remove duplicates and unused source files; prefer original low-poly content |
| **Four shaders compete for the same scene/material state** | Medium | Medium | One shader integration changes a material/property expected by another system | Keep separate host materials and stable parameter names; document script-to-material ownership in Issues; run a combined-shader scene check before the prototype milestone |
| **Individual shader is too trivial or not clearly visible** | Medium | High | Effect is mostly copied boilerplate, has no meaningful parameter, or cannot be demonstrated quickly | Review each shader against the team's quality bar before integration; ensure visible custom vertex/fragment logic and at least one adjustable parameter with screenshots in `REPORT.md` |
| **Merge conflict in shared Unity scene/prefab** | High | Medium | Two branches modify `StartScene.unity` or the same prefab simultaneously | Use editing flags/Issues, short branches and frequent pulls; reconcile in Unity and test after merge; never resolve by force-pushing over `main` |
| **Late integration exposes incompatible assumptions** | Medium | High | Gameplay scripts, run states, UI and shader parameter names only meet on the final day | Define interfaces/parameter names in Issues early; schedule the M3d integration pass before the prototype deadline and keep one day focused on regression rather than new features |
| **Scope creep: combat, EVA, extra stations or complex simulation** | Medium | High | New feature proposal requires new systems/assets not needed by the core loop | Freeze the documented “one vessel, no combat, no EVA” boundary; record extra ideas in a `Future` backlog for the full game only if core milestones are already stable |
| **Player cannot understand the next action** | Medium | Medium | Playtester repeatedly asks where to go or which system failed | Sonar reports the next event; every interactive object has a context prompt; add highlight/audio cues before adding a minimap or new tutorial system |
| **Normal session/demo route exceeds the demo time slot** | Medium | High | Full feature demonstration cannot fit comfortably within ten minutes | Use the documented F8 Relay 9 checkpoint for demonstrations; time the actual Web demo route with a stopwatch and cut non-essential presentation steps if it exceeds the target |
| **README visuals or links break on GitHub** | Medium | Medium | Local preview works but repository image path, Mermaid block or anchor fails online | Role C checks the rendered README on `main` before each milestone; use relative paths and repository-hosted images; fix broken elements before the final merge |
| **Uneven workload or hidden blockers** | Low–Medium | High | Tasks remain “in progress” without commits, Issues or visible progress for several days | Use named owners and acceptance criteria; surface blockers at weekly sync; redistribute a task early and escalate within the team if necessary |

### Prototype Experiments Used to De-risk the Design

The first prototype remains intentionally small: a greybox six-compartment vessel, one leak, one repair interaction, one power control and one shader host surface. The team should answer these questions before polishing:

1. Can the player traverse the vessel and understand the cutaway perspective without a minimap?
2. Does routing power create a noticeable trade-off rather than a cosmetic slider change?
3. Can a leak be found, reached and repaired within the intended traversal timings?
4. Do shader parameters remain clearly visible and responsive in the Web build?
5. Can the Run 3 checkpoint/demo path restore a valid state without stale hazards or timers?
6. Does the combined scene remain near the performance target when the four shader effects are visible?

A failed prototype test changes the relevant parameter, visual treatment or route before new content is added. This keeps feasibility decisions evidence-based and preserves time for the final full-game build.

---

## 10. References
- [GitHub Markdown — writing and formatting](https://docs.github.com/en/get-started/writing-on-github/getting-started-with-writing-and-formatting-on-github/basic-writing-and-formatting-syntax)
- [Mermaid diagram syntax](https://mermaid.js.org/intro/)
- [Unity 6.3 Documentation](https://docs.unity3d.com/6000.3/Documentation/Manual/)
- [Unity 6.3 Manual — Web Build folder](https://docs.unity3d.com/6000.3/Documentation/Manual/webgl-building.html)
- *FAR: Lone Sails* — visual and experiential reference
- *Barotrauma* — structural inspiration
- *Iron Lung* — tonal reference
- *Oxenfree* — lighting & atmosphere
- *Outer Wilds* — interior & machinery
- *Firewatch* — shape & colour
- [Freesound](https://freesound.org/) — SFX
- [Pixabay Audio](https://pixabay.com/sound-effects/) — music/SFX
- AI tools — polish our text draft and concept art generation (Seedance). All design decisions reviewed by the team.

External asset sources are listed in §5 and above.
