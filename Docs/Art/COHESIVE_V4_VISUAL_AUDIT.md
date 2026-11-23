# ECHOBOUND Cohesive V4 visual audit

Date: 2026-11-23

## Scope and preservation

Audited the repository structure, canon/design documents, `World.unity`, all 12
`RoomVolume`s, scene renderers, player/enemy/NPC/boss prefabs and controllers,
audio assignments, localization assets and prior art sources. R01–R12 room
volumes, `GroundTilemap` collider topology, checkpoints, R05–R06 progression,
R07 shortcut, gates, Bell Keeper state flow, R12 interactions and six-locale UI
logic were preserved. The gameplay tilemap remains the collision authority; the
new edge-aware `TILE_VeyraStone` layer is visual-only.

Pre-change incremental backup:
`.codex-work/backups/pre-kenney-rebuild-20261123-184500`.

## Art direction and room flow

The active `EchoBoundWorldArtV4` root establishes one subterranean language:
living Echo Roots, leaf-shaped shrine apertures, cyan memory light, worn blue
stone, violet archive growth and restrained antique-gold Bell accents. The route
moves from green/cyan sanctuary (R01–R03), through violet worn chapel and Echo
Shrine (R04–R07), into root-grown archive (R08–R09), then denser chains and
resonance architecture (R10–R11), culminating in the monumental Heart Bell
(R12). Far/mid/foreground parallax, local point lights and room palette grading
provide depth without obscuring the gameplay lane.

## Character and interaction pass

- Aren uses six independently sliced painterly poses and a dedicated controller.
- Bell Keeper uses six independently sliced guard/advance/slash/hurt/fallen poses;
  gameplay parameters and incapacitation flow remain unchanged.
- Candle Keeper, Name Scribe and Shadowless Child use three separate imported
  sprites from one generated lineup; no renderer references the complete sheet.
- Four Vỏ Câm roles now share one Kenney CC0 shape language and palette. Existing
  AI scripts retain their velocity-based facing fix and projectile direction.
- R06 Echo Shrine and checkpoint markers were restyled while retaining their
  colliders/scripts.
- R12 greybox interaction renderers and narrative-anchor placeholders were hidden;
  their colliders and gameplay components remain enabled.
- The jump cue now uses the short, subtle CC0 `sfx_magic.ogg` at restrained volume
  instead of the comedic legacy cue.

## Evidence

`Docs/ArtQA/CohesiveV4Audit/rooms` contains 36 D3D11 captures: start, centre and
end for every room R01–R12. Key review images:

- `R01_center_1280x720.png` — Root Shrine, Aren and Candle Keeper
- `R06_center_1280x720.png` — Echo Shrine and readable traversal enclosure
- `R10_center_1280x720.png` — Bell Depths / Shadowless Child
- `R11_center_1280x720.png` — Bell Keeper gate and boss silhouette
- `R12_center_1280x720.png` — Heart Bell climax

The machine-readable hierarchy/renderer/asset audit is
`Docs/ArtQA/CohesiveV4Audit/scene-audit.txt`.

## Known limitations

The new enemies intentionally retain a cleaner, graphic silhouette language so
their attack tells remain legible against painterly backgrounds; they are less
illustrative than Aren/Bell Keeper. The generated character strips provide
production pose coverage rather than frame-by-frame hand animation, so run and
combat motion is deliberately concise. Unity 6 emits an existing deterministic
TMP fallback-font consistency warning during batch shutdown; scene compilation,
tests and player build are evaluated separately from that importer warning.
