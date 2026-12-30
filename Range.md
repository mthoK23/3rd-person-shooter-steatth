# Scene 01 / Field range
## Rule layer
Balance holds baseline tuning. Magazine commits reloads once, including a cancellation on the commit frame. Awareness distinguishes line of sight, confirmation and permanent local alert. A continuous incident earns one strike after sustained loss. X Bot imports as a humanoid model without animation, the Shooter Pack files as separate humanoid motion sources.

Verification uses local Unity 6000.4.4f1 with cached packages in an ignored Library/Bench project. The first EditMode pass covered 19 rule cases.

## Coordination
Guards operate on observed positions, one-shot sound stimuli and reports. The direct player reference is used for perception and shot verification. Tactical cells are sampled on demand from remembered positions, independently of cache warming. Layer 0 is geometry, 8 the player and 9 patrols. The two reservation checks initially failed in EditMode with zero agent paths. Moved agent fixtures to PlayMode where all seven coordination cases passed.

## Player and feedback
Use keyboard and mouse with the Input System. CharacterController drives the capsule, the weapon checks both chest-to-muzzle and muzzle-to-target, and 32 recycled lines visualize fire. A masked humanoid mixer layers rifle actions over locomotion. Procedural adjustments cover stance and reload. Lens uses camera rotation for optional blur. The imported demo uses a cylinder as its weapon, so the range uses simple receivers with its material and reuses the trail shader. PlayMode now passes 15 cases, including obstructions, prop consumption and pool bounds.

## Scene 01
Open Assets/Scenes/Scene01.unity. The baked asset covers an isolated yard and five lanes. Field > Rebuild Scene 01 regenerates the scene from code and overwrites generated geometry. Edit Baseline.asset to tune detection, weapons and path limits. The first rendered smoke pass loaded all seven scenarios with expected guard counts and active agents. Weapon alignment needs follow-up.

## Visual and input checks
A rendered preview revealed a detached weapon. The receiver now follows the hand hierarchy and the animator updates off camera. Device event injection missed a key in the batch editor. Separated device polling from commands, then drove the actual operator in PlayMode and checked crouch, prone, weapon swap, movement, aim and fire. Reviewed rendered standing, crouch and crawl frames. 17 PlayMode cases passed. Physical keyboard and mouse feel still need human validation.
