# Scene 01 / Field range

Open **Assets/Scenes/Scene01.unity** in Unity 6000.4.4f1 and press Play. Click the Game view for mouse capture. Start in the yard or select a lane. Each switch reloads the scene.

| Key | Exercise |
| --- | --- |
| F1 | Movement, shoulder aim, firing and resupply without guards |
| F2 | One observer looking down a 33 m lane. Move sideways to break the cone. |
| F3 | Corners, short peeks, repeated sightings and cover |
| F4 | Distraction, sabotage and corpse discovery with three guards |
| F5 | Five guards, reporting and coordinated combat |
| F6 | Integrated yard with seven guards |
| F7 | Same yard at the configured stress count, initially 16 |
| F8 | Toggle player god mode while alive, including during pause |
| F9 | Navigation and vision wireframe in the editor or development build |
| F10 | Editor or development diagnostics |
| F11 | Close quarters and assisted recovery |
| Backspace | Reset the current station, including after death |
| Escape | Pause, change frame cap or toggle camera blur |

God mode starts off on every lane load or reset. It blocks incoming damage and hit reactions while preserving current HP. Guards still see, pursue and fire at you. Ammunition and suppressor wear work normally. Look for GOD MODE above the weapon panel.

Move with WASD, hold Shift to sprint, toggle crouch with C and prone with Z. Use Q for shoulder swap, right mouse to aim and left mouse to fire. Equip the pistol with 1 and automatic rifle with 2. R reloads manually. H holsters or draws. F starts a takedown when prompted. The pistol starts with 16 suppressed shots. Use E beside a mint supply box, amber noise source or red sabotage switch. Resupply applies to the equipped weapon.

Watch the top meter for the strongest suspicion. A red meter and exclamation indicate confirmation. Duck fully behind a solid barrier before the reaction window closes. F10 shows each guard’s zone, retained strikes, unsuccessful checks, long-term alert, pending radio and reserved position. AI milliseconds and allocation bytes cover the squad update only. Path counts refer to explicit tactical path calls. These counters exclude rendering, animation, other scripts and internal engine jobs.

## Close-quarters playtest
1. Press F11, crouch with C, walk behind the near patrol and press F within 1.8 m. This requires a clear approach and a conscious target. Prone grabs are disabled.
2. Move away while the two other guards return. They need a sighting or a report to investigate. One witness can claim the recovery. Damage or a visible threat interrupts the helper. F10 shows Assist during approach and RevivingAlly during the nudge.
3. To test enemy initiation, leave F8 off. Let a guard confirm you and close within 1.25 m after grace. Backspace resets without waiting for the three-minute timer.
4. In F3 face a tall wall near its end. Hold right mouse for the open shoulder and a sustained peek. Tap left mouse alone for quick fire. Low cover uses the separate rise animation.

## Rule layer
Balance holds baseline tuning. Magazine commits reloads once, including a cancellation on the commit frame. Awareness distinguishes line of sight, confirmation and permanent local alert. A continuous incident earns one strike after sustained loss. X Bot imports as a humanoid model without animation, the Shooter Pack files as separate humanoid motion sources.

Verification uses local Unity 6000.4.4f1 with cached packages in an ignored Library/Bench project. The first EditMode pass covered 19 rule cases.

## Coordination
Guards operate on observed positions, one-shot sound stimuli and reports. The direct player reference is used for perception and shot verification. Tactical cells are sampled on demand from remembered positions, independently of cache warming. Layer 0 is geometry, 8 the player and 9 patrols. The two reservation checks initially failed in EditMode with zero agent paths. Moved agent fixtures to PlayMode where all seven coordination cases passed.

## Player and feedback
Use keyboard and mouse with the Input System. CharacterController drives the capsule, the weapon checks both chest-to-muzzle and muzzle-to-target, and 32 recycled lines visualize fire. A masked humanoid mixer layers rifle actions over locomotion. Procedural adjustments cover stance and reload. Lens uses camera rotation for optional blur. The imported demo uses a cylinder as its weapon, so the range uses simple receivers with its material and reuses the trail shader. PlayMode now passes 15 cases, including obstructions, prop consumption and pool bounds.

## Scene 01
Open Assets/Scenes/Scene01.unity. The baked asset covers an isolated yard and five lanes. Field > Rebuild Scene 01 regenerates the scene from code and overwrites generated geometry. Edit Baseline.asset to tune detection, weapons and path limits. The first rendered smoke pass loaded all seven scenarios with expected guard counts and active agents. The alignment fix is described below.

## Visual and input checks
A rendered preview revealed a detached weapon. The receiver now follows the hand hierarchy and the animator updates off camera. Device event injection missed a key in the batch editor. Separated device polling from commands, then drove the actual operator in PlayMode and checked crouch, prone, weapon swap, movement, aim and fire. Reviewed rendered standing, crouch and crawl frames. 17 PlayMode cases passed. Physical keyboard and mouse feel still need human validation.

## Encounter regression results
Unity Test Runner passed 19 EditMode cases and 24 PlayMode cases in the isolated project. Rerun the Range.Tests and Range.PlayTests assemblies from the Test Runner. The PlayMode suite loads Scene01 by name and writes camera previews under Library when graphics are available.

The encounter test verifies delayed firing, loss of sight, no continued firing at a hidden target, a committed report and unchanged last-known position. Discovery tests cover both bodies and sabotage. Role checks cover rotating assignments and losing a teammate. The routine recovery test initially sent sound before the previous sight sample cleared. It now waits for loss of sight. Searchers hold an inspection point long enough to finish and select a second sector before recovering. The two-check case passed.

## Remaining validation
This is a playtest baseline. Coverage targets gameplay rules and scenarios. Individual helpers and rendering callbacks do not each have two isolated unit cases. Profile a 1080p development build at both caps on target hardware before accepting frame pacing. The camera blur approximates rotation. Crouch, prone, reload and grip alignment need hands-on tuning. Tactical roles rotate and reserve alternatives, without explicit pairwise slot trading. The greybox uses static obstructions. No mission progression, audio pack, dedicated hiding containers or Scene 02 are included.

## In-place animation correction
The run cycle previously displaced the hips nearly two metres forward before snapping back. Field > Refresh in-place clips now removes horizontal root translation from all eight generated clips without rebuilding the level or touching the source FBXs. Vertical pose changes remain baked so the body settles when dying. The rig uses the actual left and right strafe directions and clears the completed flag when starting the fall.

Verified 27 EditMode and 25 PlayMode cases. On the shared character rig, walk, run, backpedal and both strafes showed 1.7 to 6.1 cm peak horizontal hip offset and at least 25 degrees of knee movement. The final fall hip height measured 25 cm. The supplied recording shows paused gameplay, so it could not establish whether a separate freeze persists after resuming.

## Adventure extraction
Field > Extract adventure and cover clips reads 22 Action Adventure FBXs plus Cover Idle and Gunplay. All 24 have separate humanoid .anim assets under Assets/Components/animations/clips/Adventure. Horizontal travel stays with the character controller. The standalone Gunplay clip retains the full performance for editing.

## Confirmed sight
Initial glances stay in Zone 1 for 0.35 seconds before the distance floor applies. The third strike keeps its immediate investigation rule. Direct confirmation grants 1.95 game seconds of grace. The first witness triggers one red camera focus and the imported alert at 0.71 seconds, immediately before the audible onset. Focus lasts 1.35 real seconds at 0.75 speed unless sight breaks or the guard dies. Pause suspends it. Another guard cannot take over until the confirmed group has lost sight. Reports and sounds never trigger focus. Verified the rendered focus and 29 EditMode plus 29 PlayMode tests.

## Weapon and cover controls
Press H to holster or draw. Keys 1 and 2 draw the chosen weapon. Holstering blocks aim, fire and reload, and fades out the entire masked upper body. Reload stays manual on R. Both character types use Adventure locomotion underneath the Shooter ready, run and firing layer. Backpedaling reverses the Adventure walk because there is no separate backward take. Five wall-facing clips have a 180-degree root rotation correction on extraction.

In F1, face the blue barrier within 1.12 m. Cover Idle takes the upper body automatically. Crouch and aim to rise above low cover, then release to lower. A single hip-fire press waits for the muzzle to clear the low wall. Taller obstacles still block shots. Gunplay samples 0.32–0.80 seconds on the rise and 1.43–1.88 seconds on return, each blended over 0.27 seconds. No Grab fallback was added.

The final isolated Unity run passed 39 EditMode and 30 PlayMode checks. Rendered previews covered the first-witness zoom, holstered stance, low cover and raise. Tests exercised single-shot consumption, returning to crouch, drawing and retaining ammunition, and movement in five directions. Sound onset was measured from the imported waveform. Output volume and physical input feel need listening and playtesting.

## Alert camera
During a lane, each guard can trigger focus only on their first direct confirmation. A new witness during an ongoing confirmed fight or heightened search cannot restart it. A fresh witness after the response ends can trigger it. The persistent patrol alert flag alone does not lock out future witnesses. All 14 cooperation checks passed.

## Movement and stances
Standing and crouching use independently blended leg mixers with a common stride clock. Diagonals combine forward, lateral and backward movement continuously. WASD acceleration and body turns are damped. Gamepad sticks can supply movement and camera input alongside the existing keyboard and mouse actions. The missing forward crouch take uses a blended walk, a low idle and a two-bone foot adjustment. Hands use the same joint solver to converge on the armed grip.

Cover faces along the surface normal until aim or fire, with a longer release distance to reduce edge flicker. Small interaction props no longer trigger cover. All 46 EditMode checks passed, including 30 and 60 Hz steering simulations and a 360-degree blend sweep.

## F9 wireframe
In the editor or a development build, F9 toggles a depth-tested world overlay. Mint lines show baked NavMesh triangles. Red, gold and blue outlines show the three geometric vision limits before occlusion. Red lines mark sampled visibility and orange marks remembered evidence. Purple lines connect guards to reserved slots. White lines show current steering and player heading. Cyan shows a cover normal. The overlay caches the navigation triangulation on first use and performs no extra navigation or visibility queries while drawing. F10 remains the separate text display. PlayMode verified both test lanes, overlay reuse, cover facing, aiming and recovery. All 30 cases passed.

## Stance follow-up
The armed resting pose uses a staggered foot position that fades out with movement. Crouch and the raised firing pose both have lateral foot-spacing assertions. Reviewed rendered cover and firing frames and reran all 30 PlayMode cases successfully. The 30 and 60 Hz steering tests simulate input intervals. They do not measure rendering performance or physical controller feel.

## Non-lethal clip extraction
Field > Extract takedown clips bakes the new paired 30 fps takes at frames 208–249. The action uses just 41 frames from each 17.6 s FBX. The existing fall supplies frames 33–66 for collapse, 66–91 for an unconscious loop and 66–33 reversed for a quick rise. Kick Up Soccerball uses 9–36. Six new asset tests verified durations, humanoid data, looping and start/end heights. All 52 EditMode checks passed.

## Corners and holstering
A tall wall with one adjacent opening selects the exposed shoulder. Aim to lean, then strafe or shoot. Center-to-hand, hand-to-muzzle and muzzle-to-target checks keep solid cover effective. Guard sight samples and a small shoulder collider follow the lean. Holstered free movement uses the Adventure full pose, without the armed grip and stance overrides, and corrects sole height on the greybox floor. Verified both sides in rendered PlayMode and passed all 31 tests.

## Scene 01 close quarters
F11 selects a dedicated lane. Approach the nearest patrol from behind and press F when prompted. Both weapons and movement lock during the 0.88 second pair, then the attacker is released. Confirmed guards can counter within 1.25 m after their reaction grace. F8 also protects against guard takedowns. Unconscious characters keep HP, suspend their actions and wake after the configured 180 game seconds. Backspace resets the scenario if the player goes down.

The five states are shared by health, player control, AI and animation. The ground pose, collapse, shortened rise and lower-body nudge are driven by action time. Downed allies create visible, reportable evidence. Only one guard can reserve a rescue. Close-quarters ranges, durations and crouch exposure are on Assets/Components/Systems/Data/Baseline.asset. Outside the nearest band a low profile reduces initial exposure to 78 percent of the previous value for routine patrols. Close-range rates and confirmed grace remain intact.

Female Peek And Aim supplies frames 16–34 of each mirrored upper-body transition. Focused aim holds at the steady pose and fire blends to the Shooter clip. Hip-fire accelerates the peek. Low barriers continue to use Gunplay. 54 EditMode and 33 PlayMode checks passed including Scene 01 player initiation, ally discovery, messaging, assisted recovery, enemy initiation and timed player recovery with a shortened test clock.

## Final recovery checks
The first interruption fixture found a helper could leave for a search point while waiting for its report. The helper now holds its reservation in place until the report completes or an interrupt arrives. Tests cover blocked and dead targets, duplicate starts, interruption by damage, alert retention, timed and assisted waking, both camera shoulders, and a single hip-fire press. Rechecked 36 PlayMode and 54 EditMode cases in the isolated project. Timed recovery uses accelerated test settings and validates the 180-second default separately. Scene 02 remains untouched.

Crouch speed is now adjustable on Baseline. At full input, 2.95 m/s closes on a 1.65 m/s patrol by 1.30 m/s. Aiming retains the 70 percent movement multiplier.

## Component layout

Under Assets/Components, Scripts/Player holds input, movement and magazine logic. Scripts/Enemy holds patrol behaviour, awareness, recovery and tactics. Scripts/Game holds shared animation, paired combat, health, scene management, feedback and UI. Editor and Tests stay inside Scripts with their assembly definitions. Extracted clips and the upper-body mask live in animations/clips, the alert in Audio, and tuning, navigation and rendering assets in Systems/Data.

## Enemy prefabs

Drag Patrol or Sentry from Assets/Components/Prefabs/Enemy into Scene 01 before Play. Placed guards join the active squad in addition to lane spawns. F1 has no automatic guards. Place each root on the walkable surface. Session startup snaps roots within two metres of the NavMesh and disables invalid placements with a warning. Leave the NavMeshAgent disabled in the prefab until the session loads the surface.

Patrol Offset on Guard Actor sets the second waypoint in local coordinates, initially six metres forward. An unreachable sample outside the two-metre search falls back to the starting post. Sentry inherits Patrol and holds its post during routine duty. It can still respond to evidence, combat and wounded allies. The lane spawner supplies its own waypoints.

Edit Patrol to change the shared body, collider, agent and rig. The nested Guard Rifle controls the visible weapon geometry. Damage and magazine settings remain on Baseline. Health, awareness, ammunition and rescue reservations are per instance. Scene rebuilds reference the saved prefabs and preserve prefab edits.

Verified 58 EditMode and 37 PlayMode tests, including prefab inheritance, nested weapon references and mixed placed and spawned guards.
