# Room visual audit

Evidence is in [Docs/ArtQA/Renders](../ArtQA/Renders). Every room has real 1920×1080 camera renders at `start`, `center` and `end`; the combined sheet is `AFTER_R01-R12_triptych_contact_1080p.png`.

| Room | Before | Verified after |
|---|---|---|
| R01 | Near-black greybox/outdoor-feeling ground | Root-dark nave, two apertures, candle landmark and readable wake-up silhouette |
| R02 | Repeated greybox strip | Same geology continues; ribbed support and civilian/enemy silhouette remain readable |
| R03 | Sparse platforms over black | Continuous masonry establishes both sides of the Great Gap without changing collider topology |
| R04 | Flat lower corridor | Ash chapel palette, shrine motif and supporting arches |
| R05 | Same flat strip as R04 | Chapel language continues through the connected lower route |
| R06 | Isolated greybox shrine | Cyan-biased resonance light and altar landmark identify the upgrade destination |
| R07 | Broad empty shaft in the first audit | Three overlapping cavern sections plus west/central/east shaft landmarks; all three camera samples now contain architecture |
| R08 | Unmarked safe room | Quieter window and sconce rhythm for the archive threshold |
| R09 | Greybox archive corridor | Shrine/stone continuation and restrained lighting keep the main route open |
| R10 | Empty approach | Larger supports, colder point light and denser architecture announce Bell infrastructure |
| R11 | Minimal arena | Clear floor silhouette, guarded axis, Bell Keeper human-scale production sprite and doorward architecture |
| R12 | A small bell icon enlarged in the scene | Dedicated 384×256 bronze monument with masonry supports, paired chains/cages, resonance halo and final-chamber framing |

## Transition findings

- The active camera-aligned `VIS_VeyraBackdrop` system is disabled; there is no room-enter sky/background swap.
- Far segments overlap in world space and use one geological/architectural language across upper, lower and Bell routes.
- Start/centre/end captures expose no full-atlas rectangles after the source sheet was split into transparent landmarks.
- R07 was reworked after the first after-contact-sheet exposed a visual void; the final triptych is the verified revision.
- The gameplay `GroundTilemap` retains its collider. The new visual map has exactly the same occupied cell count and no collider.
