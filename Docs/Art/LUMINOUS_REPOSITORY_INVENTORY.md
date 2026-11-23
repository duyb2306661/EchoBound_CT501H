# ECHOBOUND repository inventory — luminous pass

Inventory captured on 2026-11-23 from the local working tree, which was already
dirty before this pass. The byte-for-byte pre-pass state is stored at
`.codex-work/backups/pre-luminous-rebuild-20261123-180650` (291-file SHA-256
manifest, Git status, and tracked patch).

## Current content counts

| Category | Count |
| --- | ---: |
| Texture/image files | 894 |
| Prefabs | 19 |
| Scenes | 4 |
| Animation clips/controllers | 81 |
| Audio files | 56 |
| C# scripts | 65 |
| Materials/shaders | 23 |
| Files under `Docs` | 84 |

## Retain

- All four scenes and the complete `World.unity` R01-R12 gameplay/canon route.
- Ground Tilemap and TilemapCollider2D topology, R05-R06 path, R07 shortcut,
  gates, checkpoints, boss phases, R12 interactions, and both ending branches.
- Localization tables/fonts and all six locales: vi, en, ko, ja, zh-Hans,
  zh-Hant.
- Existing audio system and restrained gameplay SFX already present locally;
  no audio source was replaced merely to create churn.
- Existing AI/facing policy changes that correctly separate authored sprite
  orientation from desired movement direction.

## Replaced or superseded

- GothicVania backdrops remain in the repository for provenance/backward safety
  but their scene roots are disabled and they are no longer the active visual
  backbone.
- Player, Bell Keeper, four enemy families, and three narrative NPC visuals now
  use newly imported CC0 atlases and Luminous controllers.
- The active visual Tilemap, R01-R12 backdrop/midground architecture, parallax,
  point lights, and R12 resonator are rebuilt under `LuminousWorldArt`.
- Old NPC secondary/full-sheet renderers are disabled; only the sliced `VIS_*`
  frame renderer remains enabled.

## Local state safety

- Baseline branch/HEAD: `day22-visual-rebuild-v2` / `f604141`.
- No reset, checkout, commit, push, clean, or destructive delete was performed.
- Generated player build and backups remain under `.codex-work`, outside the
  deliverable `Assets` tree.
