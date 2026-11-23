# Animation and direction audit

## Direction policy

All Silent Husk direction logic now uses `SpriteFacingPolicy.ShouldFlip(facingRight, sourceFacesRight)`. A flip occurs only when the intended world direction differs from the authored sheet direction.

| Actor | Source faces | Runtime verification |
|---|---|---|
| Crawler (`bog-thing-walk`) | Left | `sourceFacesRight=false`; moving left is unflipped, moving right is flipped |
| Hunter (`skeleton-walk`) | Right | `sourceFacesRight=true`; existing patrol/chase direction maps directly |
| Flyer (`ghost-idle`) | Left | Patrol and dive use target velocity direction through the shared policy |
| Spitter (`oldman-idle`) | Left | Body flip and muzzle world-side are calculated separately; projectile muzzle no longer follows `flipX` blindly |
| Aren | Right | Existing `PlayerController.isFacingRight` policy remains authoritative; no new root flip was introduced |
| Bell Keeper | Right | Root scale 1; controller uses renderer flip from `BossController` |

The four truth-table cases for the facing policy are covered by EditMode tests. Prefabs explicitly serialize source orientation rather than relying on an undocumented assumption.

## Bell Keeper controller

Production sheets use bottom-centre feet pivots and provide distinct clips for Guard, Advance, Slash and Hurt, plus a held incapacitated pose. Controller states are:

- `Guard`, `Advance`, `Slash`, `Hurt`, `Incapacitated`
- `ResonanceStagger` driven by `BossState.PhaseTransition`
- `ReturnGuard` driven by `BossState.GuardReturn`

`EchoBoundMotionAnimator` now subscribes Hurt for every actor with `Health` (the previous player-only subscription prevented boss Hurt animation). It also maps boss incapacitation, phase transition and return-to-door state without altering boss timing, hit windows or canonical phase logic.

## Import and physical alignment

- Bell Keeper frame sheets: Point, no mipmaps, uncompressed, 20 PPU.
- Feet pivot: `(0.5, 0)`.
- Boss prefab root: `(1,1,1)`; collider size `1.05×2.10`, offset at half height.
- Ground and actor sorting remain on the existing `Gameplay` layer.
