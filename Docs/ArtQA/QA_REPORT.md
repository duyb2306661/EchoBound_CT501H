# Veyra production QA report

Date: 2026-11-23  
Unity: 6000.3.25f1  
Branch: `day22-visual-rebuild-v2`  
Baseline HEAD: `f60414111f95487ca96a78e385ff5aff03872624`

## Verified results

| Area | Result | Evidence |
|---|---|---|
| Local-change preservation | PASS | Byte-for-byte backup of 142 dirty/untracked files with SHA-256 under `.codex-work/backups/pre-v3-20261123-154257` |
| Production rebuild/import | PASS | `.codex-work/evidence/rebuild-release.log`, exit 0, `VEYRA_PRODUCTION_REBUILD_COMPLETE` |
| EditMode tests | PASS 10/10 | `.codex-work/evidence/editmode-release.xml`, exit 0; 9 production tests and 1 package test |
| Missing scripts | PASS | Scene test totals missing MonoBehaviours across all active/inactive objects and asserts zero |
| Room IDs | PASS | R01–R12 exactly, scene test and `scene-audit.txt` |
| Tile topology | PASS | Occupied visual-cell count equals gameplay ground; collider remains only on gameplay tilemap |
| Sprite import | PASS | Point/no mipmaps/uncompressed assertions for Veyra and Bell Keeper production textures |
| Boss controller | PASS | Required parameters, 7 named states and at least 5 motion assets asserted |
| Facing policy | PASS | Four-case truth table; explicit metadata on all four enemy prefabs |
| Visual QA | PASS for static scene presentation | 36 real 1920×1080 offscreen renders plus before/after contact sheets in `Renders/` |
| Windows x64 build | PASS | `.codex-work/evidence/build-windows-release.log`: StrictMode, 0 errors, 0 warnings, 152,981,974 bytes |
| macOS build | PASS with package warning | `.codex-work/evidence/build-macos-release.log`: StrictMode, 0 errors, 1 warning, 170,455,367 bytes |

Release artifacts are intentionally outside `Assets` and ignored by Git:

- `.codex-work/artifacts-release/windows/EchoBound.exe`
- `.codex-work/artifacts-release/macos/EchoBound.app`

## Commands

```text
Unity.exe -batchmode -quit -projectPath <workspace> -force-d3d11 -executeMethod VeyraProductionBuilder.Rebuild
Unity.exe -batchmode -projectPath <workspace> -runTests -testPlatform EditMode -testResults <editmode-release.xml>
Unity.exe -batchmode -quit -projectPath <workspace> -force-d3d11 -executeMethod VeyraAudit.Entry
Unity.exe -batchmode -quit -projectPath <workspace> -executeMethod VeyraBuildQA.BuildWindows
Unity.exe -batchmode -quit -projectPath <workspace> -executeMethod VeyraBuildQA.BuildMacOS
```

## Log review

- No `error CS`, exception, missing script, `MissingReferenceException`, Animator parameter warning, missing texture GUID or sound 404 appears in the release compile/test/build logs.
- Unity's package connection emitted `Curl error 35: Cert verify failed`; all assets used by the rebuild are local and both builds completed. This is an environment TLS warning, not a player-build failure.
- macOS reports one build-summary warning caused by URP Terrain and unused TMP HDRP subshaders being removed for Metal. The project is URP 2D and does not use Terrain/HDRP; player build result is `Succeeded`, errors 0.

## Explicit limits

- No interactive 15–20 minute input-driven playthrough was automated. Progression/canon logic and collider topology were preserved and compiled, but full R03 gate → endings traversal remains manual acceptance work.
- Six-locale font/table assets were inventoried by the audit; this run did not produce six separate localized UI screenshots, so overflow is not claimed as visually passed.
- Windows build was produced but not launched with synthetic gameplay input; macOS bundle cannot be executed on this Windows host.
- Before evidence was one centre frame per room; final evidence is start/centre/end at 1080p.

No P0/P1 defect remains in the verified static art, import, scene-reference, test or build scope. The working tree was left uncommitted and nothing was pushed so the owner can inspect it first.
