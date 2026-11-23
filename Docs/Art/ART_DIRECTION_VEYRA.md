# Veyra Art Direction

## Visual thesis

Veyra is one continuous subterranean city cut through ancient stone and the Echo Roots. The camera must never reveal an outdoor sky or exchange one full-screen wallpaper for another at a room trigger. Repeated geology, ribbed church masonry and root-lit apertures carry the player from R01 to R12; local landmarks change the emphasis without changing worlds.

## Palette and lighting

| Role | Reference |
|---|---|
| Near black | `#10151D` |
| Deep stone | `#1A2633` |
| Root blue-violet | `#273344` |
| Muted teal | `#456E72` |
| Ash violet | `#55435E` |
| Worn bronze | `#856B53` |
| Candle | `#C89B67` |
| Resonance | `#8AD4CF` |

The scene uses the existing URP 2D Global Light at intensity 0.50. Local teal lights mark the Echo Shrine, Bell Depth and Bell Heart. Warm light is a navigation accent rather than a global wash. Resonance becomes more visible toward R06 and R12.

## Pixel contract

- Environment landmarks and continuous church interior: 32 PPU.
- Gameplay ground derivatives: 16 PPU, one Unity cell per 16×16 tile.
- Bell Keeper sheets: 20 PPU, custom bottom-centre pivot at the feet.
- Import: Sprite, Point filter, mipmaps disabled, uncompressed, alpha transparency enabled.
- No root transform scaling is used to correct the Bell Keeper; the prefab root is scale 1.
- Source sheets remain in `Art/Sources`; production derivatives live in `Art/Environment/Veyra` and `Art/Characters/Boss/BellKeeperGuard`.

## Scene composition

`WorldArtRoot` is scene-backed beneath `WorldLayout` and owns four stable groups:

1. `FarCavern`: overlapping 30×9 world-unit subterranean interior segments.
2. `DistantArchitecture`: transparent room landmarks and the R07 shaft motifs.
3. `MidArchitecture`: restrained sconces, the Bell of Remembrance and its halo.
4. `ForegroundAccents`: ribbed columns framing gates, shafts and the final chamber.

`VeyraWorldArt` holds serialized camera/layer references. Camera-delta offsets are small and clamped; no runtime name lookup or room-trigger wallpaper exchange remains active. Sorting layer IDs were preserved: `Far`, `Mid`, `Gameplay`, `Foreground`.

## Landmark rhythm

- R01–R03: cold root masonry, small warm signals and early sightlines.
- R04–R05: ash-violet chapel motifs and ribbed columns.
- R06: cyan resonance focus and an altar landmark.
- R07: a continuous three-part shaft backdrop, west/east supports and a central shrine.
- R08–R09: quieter archive thresholds using repeated stone language.
- R10: larger infrastructure, colder teal response.
- R11: clear combat silhouette and guarded forward axis.
- R12: 384×256 source-derived bell monument, worn bronze body, paired hanging cages/chains and two masonry supports.

Gameplay colliders, the 12 `RoomVolume` objects, checkpoints, gates and progression objects remain in their original hierarchy. `TILE_VeyraStone` mirrors the occupied topology of `GroundTilemap` but has no collider; the gameplay collider tilemap remains authoritative.
