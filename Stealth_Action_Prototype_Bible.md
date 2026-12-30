# Stealth-Action Prototype Bible
**Unity / Mixamo | Baseline systems specification | v0.1**

## 01. Vision, scope and design principles

**Goal:** A quick, arcade-oriented third-person stealth-action sandbox. The player can move between stealth, open combat and evasion without a hard gameplay-mode switch. Guards notice, investigate, remember, communicate, coordinate and make believable mistakes. The reference is the general stealth-action philosophy of MGSV, not a recreation of its content or animations.

Build the smallest complete, testable set of systems before expanding the content. Scene 1 is a reusable systems testbed. Scene 2 is a full mission and begins only after Scene 1 passes its acceptance tests.

### Design pillars
- Responsive movement and gunplay: inputs take precedence over unnecessary animation commitment.
- Readable danger: a sighting is not instant damage; the confirmed-detection grace period gives the player a chance to react.
- Consistent stealth: guards work from evidence and memory, not the true player location.
- Cooperative but fallible enemies: individual awareness, local communication, shared assignments and useful repositioning.
- Emergent variety from small systems: concealment, evidence, distractions, communication and dynamic NavMesh destinations interact.
- Performance is a feature: bounded work, stable frame pacing, reusable assets and debug instrumentation.

**Status:** User-established direction is treated as a requirement. Other numerical values, weapon selection, controls, encounter design and tuning below are proposed starting points, not final approved balances. No Unity project, animations or target hardware have been inspected; this bible defines behavior, not a claim of completed implementation.

## 02. Architecture and ownership

| Layer | Responsibility |
|---|---|
| Player controller | Input, camera, locomotion, stance, interaction and action cancellation |
| Weapon/health | Aim, firing, ammo, reload, suppression, damage, death and hit feedback |
| Enemy perception | Three visual bands, line of sight, evidence and a gameplay hearing receiver |
| Enemy memory | Last credible observations, suspicion history, persistent alert status and received pings |
| Behavior selector | Current goals and utility-based selection of feasible actions |
| Squad coordinator | Roles, local responses, point reservations and backup coordination |
| Tactical point manager | Invisible player-centric sample generation, point cache and work budgeting |
| Navigation | NavMesh movement toward assigned, reachable destinations |
| Execution | Movement, weapon use, animation, interaction, reactions and completion events |
| World interaction | Evidence, bodies, doors, hiding, ammunition and distractions |
| Feedback | Minimal player HUD; detailed opt-in developer debug overlay |

Keep locomotion, weapon, health and interaction states separate. For guards, keep perception/awareness separate from operational mode and action execution. A guard can be permanently heightened-alert yet not know where the player is, and may reload while moving.

Use data/config assets for tunable thresholds, ranges, cooldowns, action eligibility, weapons and guard profiles. The same prefabs and services must work in both scenes.

## 03. Player movement and action states

### Locomotion
Standing idle, walk/run, sprint; crouch idle/move; prone idle/crawl if animation and controller support permit; airborne/landing; simple directional dive/dodge; contextual vault if needed for the test map. No complex climbing, wall cover snapping or contextual traversal library in this build.

Movement remains code-driven and camera-relative. Use fast acceleration/deceleration, quick stance changes, and independent aim/locomotion. Solid collision prevents walking or aiming through walls; ground checks and obstacle rules determine valid movement.

### Independent action and weapon states
Ready/holstered, aim, fire, reload, weapon swap, interact, dodge, hit reaction, incapacitated/dead. Aim remains available while moving and crouching; prone aiming is enabled only if supported. Sprint cancels aim, fire or a reload before its ammo-commit event. Dive and interactions temporarily override locomotion where needed. A player may recover from a hit without losing full control for extended periods.

### Camera
Third-person camera with free look; over-the-shoulder aim and optional shoulder swap. Tune aim-in speed and camera recoil to be snappy. Collision prevents the camera clipping through geometry and prevents camera-only sight lines enabling shots through walls. Movement directions use camera yaw, while aim uses a valid target ray plus muzzle obstruction check.

## 04. Dynamic NavMesh and tactical positions

### 04.1 Core approach
Use a baked NavMesh for static traversal. Do **not** regenerate the entire NavMesh whenever the player moves. Above it, maintain an invisible, procedural tactical point field around the player's current location, with an active region for nearby agents and a cheap coarse refresh beyond it. This is a runtime sampling/cache system, not physical objects or enemy-visible knowledge.

1. Track player position and relevant active encounter/search regions.
2. Quantize the focus to cells or movement thresholds; refresh when the focus crosses a threshold or an environmental event invalidates data, not on every frame.
3. Generate a bounded number of candidate samples around the active regions. Project valid candidates onto the NavMesh; discard off-mesh or duplicate positions.
4. Maintain stable point IDs while relevant. Reuse pooled entries and retain reserved points until released, invalid or no longer useful.
5. Cache cheap attributes: position, area/cell, walkability, nearby geometry, occupancy, age and potential cover/route suitability.
6. Score points per enemy and role using that guard's last known position, ping data or assigned search area; only use the real player transform for direct combat if that guard currently has valid sight. The point-field origin is an optimization boundary, never an information source.
7. Verify shortlisted positions with line-of-sight/cover checks and reachable paths. Cache and invalidate expensive checks; use a fallback destination when nothing is valid.
8. Reserve one position per assigned guard, issue movement toward it, and keep it until reached, invalidated, expired or clearly outscored.
9. Reassign and swap positions deliberately via the coordinator. Avoid constant shuffling and clashes with a short hold time, score-improvement threshold, role cooldown and separation penalty.
10. Release reservations on death, reassignment, scene reset or invalidation; prioritize an escape/fallback over a blocked destination.

### 04.2 Point roles
Procedural candidates can serve different roles depending on the current local situation; do not assign immutable kinds to all points.

| Role score | Selection goal |
|---|---|
| Investigation | Reach the evidence or disturbance area. |
| Search | Reach an unvisited, plausible location inside the assigned search sector. |
| Engagement | Valid, distinct, reachable combat position. |
| Cover | Position with environmental protection and a usable firing/reload option. |
| Reposition/flank | Alternative reachable position differing from current role/approach. |
| Blocking | Useful passage or route position without forcing all agents onto one target. |
| Support | Separate useful position compatible with squad members' assignments. |
| Retreat/regroup | Reachable fallback or allied gathering position. |

A flank or trap is emergent from different role destinations, not a scripted special attack. Prefer procedural samples; optionally add sparse authored hints where NavMesh geometry alone cannot identify a meaningful passage. Blocking is a gameplay assignment and must not make all escape impossible. Do not require enemies to climb or perform complex traversal to reach a point.

### 04.3 Optimization contract
- Player-centred sampling runs on a staggered scheduler, at a lower cadence than presentation. Never spawn visible test probes or thousands of GameObjects, and do not perform full path/visibility validation every frame.
- Suggested initial schedules, to be profiled: near perception 8-15 Hz; idle/far perception 2-5 Hz; strategic scoring 2-4 Hz or on events; point refresh 2-5 Hz or on movement/world changes. Movement, combat input and visual presentation remain responsive every frame. These are adjustable budgets, not guaranteed performance targets.
- Use squared-distance/angle filters before occlusion checks; cap new path queries and cover probes per frame; maintain priority queues, pooled buffers and cached results. Stagger guard ticks with offsets.
- Use Unity physics/NavMesh queries only on their supported execution context; background-safe pure scoring or data preparation can be separated. Do not assume arbitrary Unity APIs are safe from worker threads.
- Reduce idle/far update frequency, but never suspend confirmed combat, active communication, relevant searches, or body discovery simply because the player has moved. Keep active encounter regions even if not in the nearest player cell.
- Dynamic doors/blockers invalidate affected destinations locally. Recheck unreachable paths without rebuilding all geometry. Avoid two agents claiming the same destination; when paths fail, choose a new candidate or wait briefly and retry.
- Track frame time, AI CPU cost, allocations, path and raycast counts, active points, reservation churn and agent count in the test scene. Establish performance budgets against actual target hardware and an agreed guard count before claiming scalability.

**Critical rule:** A hidden player moving around behind a wall may trigger invisible field maintenance, but must not cause guards to magically change search direction toward the hidden player's new position. Point availability and search memory are separate.

## 05. Stealth and detection

### 05.1 Three visual bands and the meter
Each guard has three configurable nested sight regions (near, middle, far), with distance, angle and sensitivity authored separately. The middle cone is intended to be the broad, lighting-sensitive cone later. Lighting is neutral in this build; physical occlusion by level geometry is active. No vegetation, exposed-limb punishment or darkness simulation is required now.

Distance determines the applicable detection timing band as soon as a qualifying sight check succeeds. Entering a closer band boosts the meter or rate without needing to crawl upward from zero, but never bypasses the required confirmed-detection grace. The meter must still rise. Use a small margin below confirmation for the closest-band entry floor.

| Awareness | Meaning | Proposed meter range |
|---|---|---|
| Zone 0 | Unaware | 0 |
| Zone 1 | Brief suspicion | >0 to below investigation threshold (33) |
| Zone 2 | Something clearly warrants investigation | 33 to below confirmation (100) |
| Zone 3 | Confirmed player identification | 100, followed by reaction grace |

Use illustrative start floors of 0, 33 and 66 for far/middle/near qualifying vision, respectively; test and adjust. The physical vision bands are NOT the same state machine as the awareness zones. This distinction resolves the user's desire for fast proximity escalation while retaining a meter and a reaction opportunity.

The guard checks visible body sample points (e.g., torso/head region rather than individual fingertips), field of view and world occlusion. Sufficient visible silhouette is required before accumulation; exposed small fragments alone do not cause detection for this prototype. Crouch and prone reduce apparent exposure because less of the body is visible; they do not grant invisibility. No hard instant detection, even near. Rate responds to band, visible fraction, guard alertness and the strike multiplier. Tune with distance/stance fixtures.

A sprint across a sight region may raise the meter but should often leave before confirmation. Sprint is not an automatic full-detection flag. If sight is lost before confirmation, meter decays, with retained suspicion as appropriate. Do not continuously reset the band floor on every sample or reacquisition tick; apply it on qualifying entry/re-entry subject to state rules.

### 05.2 Escalation and grace
- Zone 1: guard glances/turns, briefly pauses, then resumes routine if it saw nothing further. Retain the suspicion event.
- Zone 2: create a last-suspicious-position record and investigation assignment. Routine guard pings one nearest available helper; a heightened-alert guard can request more nearby help. Each responder receives a distinct point/sector, not the exact same destination.
- Zone 3: confirmation creates a local persistent alert and a short readable reaction state (initial target 1-2 seconds). Guard turns/raises weapon/hesitates; no firing before the grace expires, no slow-motion required. Player can run, aim, shoot or break line of sight. Losing sight during grace does not erase the confirmation; it changes the next action to search rather than shooting through a wall.
- After grace, engage first if the player is currently targetable and the guard is able to act. Otherwise investigate/search the last confirmed position. While under immediate pressure, prioritize combat/safety; after an opportunity, issue a confirmed-threat ping to all eligible nearby guards. Do not broadcast full confirmation instantly at meter completion.
- If the initiating guard dies, is interrupted or becomes incapacitated before the ping commits, no broadcast is sent. Other guards can still derive independent knowledge from their own perception or discover the body later.

### 05.3 Fool me three times
Maintain an individual guard suspicion-strike count. A strike is added for a meaningful sight-suspicion escalation followed by loss of sight, not every frame, not every glance sample. Debounce by encounter/incident so a single visibility flicker is one event. Proposed escalation:
- First event: normal retained suspicion.
- Second event: faster detection and a more certain initial meter floor on a new credible sighting.
- Third distinct event: immediate escalation into investigation on the next credible sighting and faster accumulation, with heightened temporary vigilance. Never confirm an unseen player or skip the 1-2 s confirmed reaction grace.

Clear or reduce temporary strikes only after the guard completes two unsuccessful checks of the original suspicion location and related assignments, not merely because a timer elapsed. Persistent confirmed alert is not cleared by this reset.

### 05.4 Hearing and evidence receiver
Build hearing as a gameplay stimulus interface now; actual audio assets, acoustics, reflections and surface/lighting simulation can follow. The receiver has a configurable surrounding radius/optional directional response. Events carry type, source location, strength/radius, time and incident ID. World objects and weapons can emit these even with no audible clip installed. Use direct distance-based filtering for the baseline.

Gameplay gunshots, nearby distraction devices and sabotage may generate events; a suppressed shot has a smaller effective range than an unsuppressed one. A sound alone gives a location to investigate, not confirmed player identity. Ordinary footstep acoustics and gadgets are not necessary for first-pass validation. Add events for those later without redesigning perception.

### 05.5 Memory and persistence
Separate the short-lived detection meter from long-lived operational alert:
- **Temporary suspicion:** guard remembers original suspicion location, last sight direction and investigation progress. Return to routine only after two valid searches/checks of the original location and no new/hard evidence; then clear the incident and temporary strikes. A new meaningful event restarts this process.
- **Hard evidence:** confirmed player sighting, discovered body, or clearly discovered sabotage. The guard becomes persistently heightened-alert for the scene/encounter, even after combat ends and even if it never successfully informs anybody. Nearby informed guards adopt the heightened alert as well; uninformed guards are not telepathically alerted. No automatic return to unaware after hard evidence.
- **Evidence vs identity:** a body or sabotaged object proves danger, not the player's current position. It creates an evidence point and response opportunity. If the player is directly visible, follow the confirmed-sighting path; if not, communicate after a short interruptible reaction, then investigate/search nearby. Do not invent player identity/direction from the body.
- Record event type, location, confidence, time, reporter and source/evidence ID; expire positional knowledge with age, but preserve the hard-alert flag until scene reset. Avoid re-alerting endlessly to an already processed object.
- On losing combat vision, use last confirmed position and direction and plausible search points. Do not follow the hidden player. If the search ends, resume a heightened-alert patrol rather than routine.

## 06. Hiding and body discovery

For the baseline, hiding is primarily physical line-of-sight occlusion behind crates, barriers, walls and corners. Crouching/prone alter silhouette; no dedicated cover snapping, darkness, foliage/grass simulation or automatic hidden status.

- Player enters/exits cover freely using normal movement; can aim and fire when unobstructed. Match enemy LOS and shooting obstruction consistently.
- Visible before entering cover: guard retains the last observation and searches toward it. No sight before entry: guard only knows whatever disturbance was independently reported.
- Dedicated lockers/enclosed entry are optional extensions, not required to validate occlusion. If added, witnessed entry preserves the hiding object's ID so the guard can check it; unwitnessed entry does not reveal it.
- Dead enemy bodies persist until reset, subject to pooling and an appropriate cap. Disable live combat/controller behavior, release assignment and keep a discoverable evidence collider/record. Use a short death animation or ragdoll; settle bodies to avoid unnecessary physics cost.
- Body perception shares the normal sight checks. First valid discovery generates an evidence event, local long-term alert and brief reaction/communication window. Other witnesses deduplicate the incident but can confirm it independently.
- Body dragging/disposal and non-lethal unconscious guards are optional later; discoverable corpses are essential now.

## 07. Enemy AI and communication

### 07.1 Broad behavior state catalog
A state owns an entry action, update policy, exit condition and cleanup; behavior select and execution are separate. Shooting/reload can overlap permitted movement.

| State / behavior | Entry and execution | Exit |
|---|---|---|
| Idle | Guard at a post with periodic look checks. | Patrol, new evidence or combat. |
| Patrol | Follow NavMesh waypoints, pause/look around. | Suspicion, evidence or assigned task. |
| Suspicious | Orient to fleeting sight or sound; retain strike. | Decay to routine or investigate. |
| Investigate | Move to original disturbance; inspect and record result. | Two unsuccessful checks, new evidence or confirmed player. |
| Evidence reaction | Inspect visible dead body/sabotage; commit local hard alert. | Engage if target seen; else pending ping/search. |
| Confirmed alert grace | 1-2 s readable confirmation; orient/raise weapon. | Engage when targetable; else search; interrupt by damage/death as configured. |
| Engage | Aim, fire readable bursts, seek valid line of sight. | Target lost, need reload/cover, new assignment, damage/death. |
| Pursue | Move toward valid observed/last-known target point. | Reacquire, reach last-known area or lose relevance. |
| Take cover / hold | Pick reserved protective point; use brief firing/reload windows. | New score, invalid point, new role or threat. |
| Reload | Reload with separate weapon state, favor protected position when possible. | Ammo committed; interruption or death. |
| Reposition / flank | Move to a better distinct reserved NavMesh position. | Reach point, invalidation or new goal. |
| Block / support | Occupy a useful assigned position, maintain readiness. | Reassignment, target loss, point invalid or combat. |
| Search | Inspect distinct points/sectors around known evidence. | Reacquire; exhaust assignment and complete recovery. |
| Recover | Return to routine only if no hard evidence and two valid original checks complete; otherwise heightened patrol. | Patrol, evidence or target. |
| Hit reaction / stagger | Short readable feedback; interrupt communication when appropriate. | Recover or die. |
| Dead | Disable AI and weapon; release position/role; expose body evidence. | Scene reset only. |

### 07.2 Strategy selection
Use a small utility selector with constraints rather than a huge monolithic state machine:
- Dead/invalid actors cannot execute; interrupts have priority.
- Pending confirmed reaction respects grace; valid sight enables direct combat.
- Weapon/health pressure can favor cover/reload/fallback.
- Squad assignments offer engage, support, flank, blocker or search roles; agents do not all chase the same target.
- Candidate scores combine current need, role fit, distance/reachability, protection, spacing and assignment cost. No decision is omniscient.
- Reevaluate on meaningful changes plus a bounded periodic tick; apply hysteresis and commitment windows to reduce twitching.
- If no tactical point works, preserve the current safe valid point, or use a simple reachable fallback rather than stop forever.

Role examples are deliberately flexible: one guard handles direct engagement; two may engage and reposition; more can split into support/flank/block/search. Rotate/reassign when a guard reloads, is eliminated, reaches a better opportunity or its assignment expires. Do not permanently label every soldier as a class. No advanced formations, coordinated vaulting, complex suppression, grenades or bombs for this build.

### 07.3 Ping communication
Ping is a local gameplay message with sender, type, position, evidence/incident ID, confidence, radius/scope, creation and expiration time. A receiver deduplicates it, updates memory and only accepts a task if suitable/available. Recipients do not automatically inherit a continuously updating player transform.

| Ping | Scope/behavior |
|---|---|
| Investigation request, routine | Nearest eligible available guard; both get distinct investigation tasks. |
| Investigation request, heightened | Several eligible nearby guards; divide the area into distinct assignments. |
| Confirmed player | All eligible nearby guards once sender has a safe opportunity after reaction/initial engagement. Last confirmed position only. |
| Body / sabotage discovered | Broad nearby evidence alert after a brief interruptible reporting window; no imaginary player target. |
| Player lost | Last known point, confidence and search assignment update. |
| Area clear | Completed point/sector and incident ID; coordinator marks progress. |

Guard can be interrupted before the communication commit (shot/stagger/death/other eligible cancellation). Once committed, recipients retain that memory even if the sender dies. Do not endlessly rebroadcast every received message; use incident IDs, deduplication, expiry and controlled escalation. Backup means existing nearby guards first, not endless spawned reinforcements. New guards may learn about danger through direct observation or new pings.

## 08. Combat and shooting

### 08.1 Baseline weapons
Proposed two weapons: suppressed-capable pistol and rifle. Begin with a single equip-ready weapon per test, then add a two-slot loadout; no large weapon inventory. Equip/swap quickly. Use one shared weapon-data structure for magazine capacity, reserve capacity, fire mode, cadence, damage, spread/recoil and optional suppressor.

### 08.2 Gunplay
- RMB aim with shoulder camera; allow responsive hip-fire if desired. LMB fires immediately when ready; no waiting for animation. Support moving aim and crouch aim.
- Hitscan initially. Use camera aim for intent and validate shot from muzzle, so cover cannot be bypassed by camera offset. Hit layers resolve enemy, environment and evidence interactions. Show muzzle/impact feedback and optional cosmetic tracers.
- Modest readable recoil and spread, with movement/hip-fire accuracy penalties. Do not overcomplicate ballistics or penetration.
- Magazine and reserve ammo tracked separately; empty magazine produces a clear feedback event. Reload commits ammo once at a defined animation event/time; cancelling before it commits does not duplicate ammo. Swapping/sprinting/dodge can interrupt reload pre-commit; post-commit ammo stays transferred.
- Simple health/damage per character. Proposed headshots immediately eliminate basic guards and body shots require several hits; tune from playtests. No detailed limb ballistics or medical simulation. Death invokes a single cleanup event.
- Enemy uses the same weapon state abstraction, distinct tuning for fire delay, burst cadence and spread. Confirmed grace blocks initial firing. Require direct valid aim/sight for deliberate firing; pings guide movement but do not authorize accurate shots through walls. No constant stun-lock or perfect accuracy.
- Hit reactions provide fast readable feedback with brief optional stagger; don't lock out player control for long. Defeated guards remain evidence.
- Basic quick melee and simple close-context takedown may be added after the shooting baseline, only if animation availability and scope permit. No elaborate synchronized choreography in first pass.

### 08.3 Suppressor and resupply
Suppressor is a weapon mod with durability (per-shot consumption, data-driven). With durability remaining, it emits a reduced-noise gameplay event. At zero, it breaks/degrades and subsequent shots produce unsuppressed noise; update weapon state and HUD exactly once. Decide during tuning whether the shot that consumes the last durability counts as suppressed; proposed rule: it does, and the next shot is unsuppressed.

Place ammo in purposeful, readable places: supply shelves, armory corners, optional side routes and controlled combat resupply pockets. Avoid random drops everywhere. Ammo pickups top up compatible reserve stock only, with a cap, and consume only the amount actually accepted. Consider replacement suppressors as an optional pickup; no crafting or comprehensive mod system.

## 09. Environmental interactions

| Interaction | Baseline behavior |
|---|---|
| Crates, walls, barriers | Genuine occlusion; meaningful routes; cover and tactical point changes. |
| Doors | Simple open/close where useful; shared navigation/world state; invalidate stale blocked paths. |
| Ammunition pickup | Context or proximity pickup, compatible reserve cap, immediate feedback. |
| Harmless distraction | Interact with an environmental object (e.g. noisy machine or movable clutter) to create an investigation stimulus. |
| Evidence-bearing sabotage | Disable a designated prop or switch; create a distraction and a persistent visible altered-state record. Discovery can cause hard alert. No real electrical/physical simulation required. |
| Body | Persistent discoverable evidence; one incident ID; guards react and communicate. |
| Windows | Decorative/occluding as appropriate; breakability and climbing later. |
| Dedicated hiding | Optional locker interaction module only after baseline occlusion works. |
| Vault/dive | Simple reusable movement actions if required by greybox; no complex traversal. |

Distractions are world-state events, not hardcoded guard scripts. A routine guard attends, asks one helper if warranted, then searches; heightened guards may coordinate. Harmless disturbance can decay after two checks. Discovery of clear sabotage creates persistent alert without identifying the player. Use reusable interactable interfaces (conditions, prompt, execute, completion/cancel, evidence event).

Deferred: gadget inventory, throwing systems beyond simple event-emitting distraction if desired, camera network, motion detectors, vegetation, darkness, elaborate body disposal, alarms with full security network simulation, complex climbing and explosives.

## 10. Animation behavior (Unity + Mixamo)

Use compatible humanoid rigs and reusable locomotion/weapon clips; assets must be inspected before deciding precise clip names or availability.

| Group | Needed / behavior |
|---|---|
| Locomotion | Standing idle/walk/run/sprint; crouch idle/move; optional prone/crawl; appropriate loops and quick transitions. |
| Aim | Armed idle and directional strafing; upper-body aiming with IK/procedural offsets. |
| Weapons | Fire/recoil (short), reload (one commit), equip/swap. |
| Evade/traverse | Quick dodge/dive; airborne/landing; optional simple vault. |
| AI awareness | Look/turn, short confirmation pause/weapon raise, investigating/searching, optional communication gesture. |
| AI combat | Move with weapon, aim/fire/reload; simple cover posture when available. |
| Damage/death | Short hit reaction, optional brief stagger, death/ragdoll; avoid expensive repeated physics. |
| Environment | Generic interact; optional compatible hiding entry/exit, takedown later. |

Code controls locomotion; animate to actual velocity. Blend fast between states (proposed 50-120 ms), allow upper-body weapon actions during movement, use additive recoil/reactions when feasible. Fire and input-driven movement never wait for cosmetic animation. Favor in-place Mixamo clips; root motion only for deliberately aligned special actions if necessary. Start/stop clips should not lock controls. Communication and reload commits are gameplay events; animation may synchronize them but cannot be the sole source of truth. Synchronised paired animations are optional and must fail gracefully if alignment or interruption occurs.

## 11. Controls (proposed keyboard/mouse)

| Input | Action / condition |
|---|---|
| WASD | Camera-relative movement while controllable. |
| Mouse | Look / aim direction. |
| Shift (hold) | Sprint when standing; cancels aim. |
| C | Toggle crouch. |
| Z | Toggle prone if implemented. |
| RMB (hold) | Aim if weapon ready. |
| LMB | Fire if weapon can fire; hip-fire optional. |
| R | Reload if reserve available. |
| 1 / 2 | Equip weapon slot. |
| E | Context interaction: ammo, door, distraction, optional hide. |
| Q | Optional shoulder swap. |
| Left Ctrl | Optional directional evade/dive. |
| Space | Optional vault/jump depending on map. |
| F | Optional quick melee/takedown. |
| Esc | Pause. |
| Debug key (dev only) | Toggle diagnostic overlays. |

## 12. UI and player feedback

Player HUD is deliberately minimal. Show equipped gun (name/icon), magazine and reserve ammunition, and equipped mod/suppressor durability or broken state. Hide inventory details beyond those needed to act. An aiming reticle appears while aiming; use a subdued crosshair or no reticle otherwise. Pickup/interact prompt appears only when actionable. Communicate health via hit/damage feedback; add a compact health readout only if playtests prove needed.

Detection feedback should be readable without exposing enemy strategy: propose a brief directional cue/three-stage escalation indication only while actively being detected or during confirmation, plus readable guard posture and reaction pause. This is not an always-on enemy meter; can be disabled for minimal HUD testing. Actual audio is deferred, so visual cues must be sufficient without sound. Later audio can mirror existing gameplay events.

No default enemy health bars, minimap, wall-through markers, exact suspicion history, squad roles, hidden enemy positions or permanent awareness bars. Do not reveal future search destinations.

Developer HUD is independent and verbose: vision regions, selected cone and exposure count, meter, suspicion strikes, persistent alert, last evidence/known position, state, recent pings and commit status, assignment/reservations, NavMesh path, point field/cache and active region, frame timing and query budgets. Include toggles per category and an event log with timestamps/incident IDs. Debug UI is never shipped as normal HUD.

## 13. Two-scene build and gameplay flow

### Scene 1 — Systems proving ground (build first)
Large greybox with repeatable test stations and an integrated freeform arena. Use simple geometry, obvious signage and spawn/reset controls. Reuse guard, weapon, evidence, interaction and navigation prefabs in every station. No forced mission objectives needed.

| Test station | Purpose |
|---|---|
| Movement/aim range | Standing/crouch, sprint/evade, camera collision, snappy aim, reload, swapping, muzzle obstruction. |
| Vision lanes | Near/middle/far bands, exposure and stance, running through sight, grace and meter decay. |
| Occlusion course | Crates/corners/walls, peek, break sight, re-enter, repeat strikes. |
| Routine investigation | One helper, separate positions, two checks and recovery. |
| Evidence/distraction | Body discovery, interruptible reporting, harmless vs hard-evidence sabotage. |
| Combat sandbox | Guards engage, cover, reload, rotate, reserve points, flank/support/block, search on target loss. |
| Resupply station | Magazines/reserve, suppressor wear/break, ammo pickups near meaningful cover. |
| Performance lane | Moving focus, configurable enemy count, stale point/blocked paths, profiling and debug instrumentation. |

Each station should have isolated/deterministic reset, toggleable enemies and scenario controls where practical. The integrated arena combines all behaviors so system interactions are tested, not merely demonstrations.

### Scene 2 — Full mission (only after baseline validation)
Proposed mission: infiltrate a compact facility, interact with a main objective, then reach extraction. Multiple routes, meaningful cover and sight breaks, distributed enemy patrols, supply points and distraction opportunities. Avoid requiring perfect stealth; combat, evasion and stealth recovery are legitimate play. Win when objective/extraction complete; fail on player death; provide scene restart/checkpoint later as needed. Detailed mission layout, enemy counts, narrative and pacing are outstanding design decisions.

**Gate:** Do not build a complete mission until Scene 1 proves the player controller, weapon mechanics, meter/grace, occlusion, investigation and strikes, persistent alert, evidence/pings, distributed search and tactical movement under load.

## 14. Asset and script inventory

Known: Unity engine, Mixamo animation baseline. Unverified: Unity version/render pipeline, Input System, camera package, humanoid model/rig compatibility, clips, weapons, existing code and target platform/hardware. Inspect project when access is provided.

Use placeholders where possible: generic humanoids, pistol/rifle meshes and sockets, primitives for cover and interactive props, simple pickup icons and basic reticle. Keep event interfaces functional without shipped audio clips. Proposed logical components are PlayerMotor, CameraRig, PlayerActionController, WeaponController, Health, Evidence, Interaction, EnemyPerception, EnemyMemory, EnemyBrain, EnemyActionExecutor, PingBus, SquadCoordinator, TacticalPointManager, NavAgentAdapter, DebugOverlay and SceneTestHarness. Names are suggestions, not an obligation to create a separate script for every state.

## 15. Acceptance scenarios and edge cases

| Given / when | Expected |
|---|---|
| Player passes quickly through far vision | Meter may rise, then decay; guard glances, not guaranteed combat. |
| Player enters near region | Higher timing band/floor and fast rise, but no instant confirmation or shot. |
| Tiny exposed limb behind crate | No harsh detection based only on that fragment. |
| Repeated separate sight-and-loss incidents | Strikes escalate without frame-by-frame farming; three-strike logic makes repeat cheesing harder. |
| Routine Zone 2 | Initiator plus nearest available helper investigate distinct locations. |
| Heightened Zone 2 | Wider eligible group, distributed assignments, not a gathering at one location. |
| Two unsuccessful checks, no hard evidence | Temporary incident/strikes reset; return to routine. |
| Meter completes | Guard pauses visibly for 1-2 s, then chooses engage or search if player already vanished. |
| Player shoots/confounds guard during grace | Valid hit/interrupt resolves; pending reporting can be cancelled; other guards rely on their own evidence. |
| Guard has direct target after grace | Engages first, then broadcasts confirmed threat when safe. |
| Player disappears during grace | Confirmation persists; guard searches last known location, reports when eligible; no shot at unseen player. |
| Guard killed before ping commits | No communication from that sender; discoverable body remains. |
| Guard killed after ping commits | Recipients keep alert and known evidence; source death does not erase memory. |
| Body discovered without player sight | Persistent alert locally, brief interruptible reaction then evidence ping/search; no invented target. |
| New guard finds same body | Deduplicated evidence for existing responders; independent knowledge for this guard. |
| Harmless distraction with no evidence | Investigate, check twice, potentially recover. |
| Clear sabotage discovered | Hard-alert, report when safe, investigate; no automatic player identification. |
| Shot emitted with/sans suppressor | Differing noise-event range; hearer obtains event location only. |
| Last suppressed shot consumes durability | Last shot suppressed, next shot loud; HUD shows mod broken. |
| Ammo pickup with nearly full reserve | Only accepted compatible ammo transferred; no duplication or overfill. |
| Reload cancelled before commit | No transfer; after commit rounds remain loaded. |
| Camera sees around wall but muzzle blocked | Shot cannot pass through wall due to camera geometry. |
| Multiple guards choose same point | Reserve for one, others choose different reachable points. |
| Reserved point invalidated or owner dies | Reservation cleared; reassign without indefinite waiting. |
| Player hidden moves outside focus region | Point cache may refresh but AI follows its remembered evidence, not true position. |
| Player outruns active field / agents far away | Relevant combat, investigation and pending events remain serviced. |
| Path becomes blocked / no valid tactical point | Guard tries bounded alternatives/fallback and does not get stuck endlessly. |
| Searches fail after confirmed encounter/body/sabotage | Guards remain heightened indefinitely until reset; never silently return unaware. |
| Scene reset | Alert, pings, evidence, reservations, weapon/health and test settings reset consistently. |

## 16. Prototype build order and priorities

### Must have (Scene 1 gate)
1. Responsive third-person movement, camera, stance and aiming/shooting.
2. Weapon state, ammo/reload, suppressor durability, health and death.
3. Baked NavMesh and dynamic procedural tactical sampling/reservations with profiling.
4. Three visual bands, three detection zones, decay, fool-me-three-times and confirmation grace.
5. Individual evidence/memory; two-check temporary recovery and permanent hard alert.
6. Idle/patrol, investigate, chase/engage, cover/reload, search/recovery, death.
7. Body discovery, simple distraction and sabotage evidence, hearing event contract.
8. Interruptible local pings, routine helper, broad confirmed/hard-evidence alert.
9. Distinct squad assignments, cover, reposition/flank/block with fallback and role swaps.
10. Occlusion geometry, ammo placements, minimal HUD, development debug overlay and repeatable test stations.

### Should have once core works
Simple doors, optional dive/prone polish, shooting/impact feedback, simple doorway/route hints, configurable enemy profiles, more robust role reassignment and integrated scenario tests.

### Could have / deliberately deferred
Lockers, body dragging, takedowns, non-lethal tools, gadgets, advanced audio, dynamic lighting/foliage, cameras, motion detectors, elaborate synchronized interactions, advanced animations/traversal and additional weapons. These should attach to existing event/memory systems rather than change their core logic.

## 17. Open decisions / tuning register

- Exact vision angles, ranges, body sample threshold, meter rates, strike thresholds and reaction/communication delays.
- Player health, damage, weapon stats, suppressor lifespan, ammo capacity and pickup sizes.
- Whether prone, dive, shoulder switching and hip-fire ship in Scene 1; inspect Mixamo assets first.
- Exact guard count, target hardware/FPS, navigation and CPU/GC work budgets; measure with profiler.
- How many responders per temporary/confirmed alert, role cooldowns and search-point count; playtest fairness.
- Specific sabotage props and Scene 2 mission map/objectives. No extra systems required to decide those now.

**Definition of done:** In the integrated test zone, a player can approach unseen, trigger suspicion, evade, repeat sightings with escalation, be confirmed with reaction time, fight, avoid or interrupt a report, produce discoverable evidence, escape sight, and return to stealth against persistent but non-omniscient guards. Several guards respond, spread out, reload, use cover, exchange roles, search appropriate regions and navigate reliably with stable frame pacing. Only then begin the mission scene.
