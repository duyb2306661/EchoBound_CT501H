# Original World targeted repair

Baseline `db7a0f62c481c1fc78199a9a492554ab7e400c6c` (24 November). The original World scene, MainMenu scene, Tilemaps, room volumes, and build settings are not modified. The presentation component attaches only to World at scene load. It adds external side walls and checkpoint recovery outside the union bounds, a health HUD, modal UI suppression, seated NPC scale correction and creature presentation.

Source fixes: menu status and tagline removed; obsolete debug objective suppressed; route objectives timed; legacy memory line overlay disabled; quest text hides on completion; end-card A/D plus E/Space focus; boss interrupt interval and committed attacks; remove whole-body rotation of kneeling boss; right-facing enemy source policy; separate projectile sprite.

Artwork reused from repository commit `9156c57c682688a05d5b25cf85ffb76431a2c2f3`, `Assets/EchoBoundReconstruction/Artwork/{flyer_*,splinter}.png` and corresponding importer metadata. That commit's `Documentation/Provenance.json` identifies remaining artwork as original pixel drawings. No new third-party acquisition. The older winged creature artwork is used as a root-deformed flying silhouette; narrative interpretation and style require actual review.

Validation: source anchors checked during patch generation; no Unity editor, physics, compilation, visual acceptance, or playthrough executed here. Check the Original World in Unity 6000.3.25f1. Test both ending menus, health/reward, all four enemy types, boundary recovery and intended R03/R04/R07 route. Do not run a prior reconstruction installer over this branch.
