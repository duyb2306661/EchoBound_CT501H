# ECHOBOUND luminous rebuild worklog

## Baseline — 2026-11-23

- Workspace: `D:\UnityProjects\EchoBound_CT501H`
- Branch: `day22-visual-rebuild-v2`
- Baseline HEAD: `f604141`
- Unity: `6000.3.25f1`, Universal Render Pipeline 2D `17.3.0`
- Local state was dirty before this pass. Modified and untracked content is user
  data and is being preserved.
- Byte-for-byte safety snapshot:
  `.codex-work/backups/pre-luminous-rebuild-20261123-180650`
- Snapshot manifest contains 291 files with SHA-256 hashes, plus Git status and a
  binary diff of tracked changes.

## Baseline findings

- `World.unity` contains the full R01–R12 route and its gameplay/canon objects.
- Existing visual rebuild repeats the same Gothic church interior, windows,
  columns, and wall pool through almost every room.
- Captured QA frames are too dark for the gameplay lane and show abrupt,
  copy-pasted room composition.
- Player, NPC, enemies, boss, and bell do not share one silhouette language.
- R12's bell is a small flat brown sprite and lacks a visual hierarchy.
- Previous work already introduced facing metadata and AI fixes; these are
  retained and validated rather than discarded.
- NPC and enemy presentation must be rebuilt from sliced sprites/animation clips,
  never by displaying an unsliced atlas.

## New source decision

1. Counterplay Games' Duelyst unit artwork (CC0-1.0) supplies the new animated
   character/enemy/boss foundation. Its 125px animation cells give substantially
   stronger silhouettes and readable action poses.
2. LuizMelo's Tiny Platformer: Forest pack (CC0-1.0, no generative AI) supplies a
   separate new environment source for continuous root/cavern depth layers and
   tiles. The integration recolors it toward Veyra's cyan, indigo, moss, and amber
   memory-light palette.

Both sources are new to this repository and replace GothicVania as the visual
backbone for this pass.

## Implemented rebuild

- Added `LuminousVeyraBuilder`, a reproducible editor pipeline that imports the
  new atlases, slices plist frames, creates clips/controllers, updates prefabs,
  and reconstructs the complete R01-R12 visual layer without changing the canon
  route or ground collider topology.
- Replaced the repeated Gothic backdrop with room-graded painted depth, cavern
  shelves, Veyra pillars, archive arcades, point lights, and three-rate parallax.
- Preserved gameplay actor Transform scale at `1,1,1`; sprite size is normalized
  through 38 PPU so colliders, projectile origins, probes, and boss hit logic stay
  aligned.
- Rebuilt Aren, four Vỏ Câm families, Bell Keeper, and three NPC presentation
  controllers. NPCs now enable exactly one sliced-frame renderer rather than the
  old whole-sheet/secondary renderer.
- Reframed R12 around an enlarged heart-bell resonator, concentric memory halos,
  five light rays, and deep archive arches. Ending interaction/canon objects were
  not modified.
- Hid only the source ground Tilemap renderer; its TilemapCollider2D remains the
  authoritative topology. The new art-only tilemap has the same occupied-cell
  count and no collider.

## Validation — 2026-11-23

- Luminous rebuild batch: success, return code 0.
- D3D11 room audit: success for all R01-R12; evidence stored under
  `Docs/ArtQA/LuminousAudit`.
- EditMode: 14/14 passed (`Docs/ArtQA/LuminousEditMode.xml`). Tests include
  sorting, 12-room route, collider topology, facing policy, license documents,
  luminous controller parameters, actor root scale, and NPC sliced-frame safety.
- Windows x64 StrictMode build: succeeded, 0 errors, 1 Unity build-summary
  warning, 234,812,150 bytes. Output is intentionally local under
  `.codex-work/artifacts/windows`.
- Scene audit found zero missing scripts. All gameplay actors and NPCs resolve to
  Luminous controllers. No compile error, NullReferenceException, or missing
  reference was found in the final rebuild/test/build logs.
- Unity repeatedly reports an existing nondeterministic import consistency
  warning for `LiberationSans SDF - Fallback.asset` during batch shutdown. This
  is a TMP fallback-font artifact outside the rebuilt art and does not fail tests
  or the player build.
