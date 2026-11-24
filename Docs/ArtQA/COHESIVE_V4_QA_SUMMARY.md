# Cohesive V4 QA summary

Date: 2026-11-23
Unity: 6000.3.25f1

## Automated results

- Cohesive rebuild: passed (`ECHOBOUND_COHESIVE_V4_COMPLETE`).
- D3D11 scene audit: passed; World opened and 36 room captures were written.
- EditMode: 14/14 passed, 0 failed, 0 skipped. Result file:
  `Docs/ArtQA/CohesiveV4EditMode.xml`.
- Windows Standalone x64: succeeded, 0 errors, one pre-existing TMP fallback
  consistency warning, 234,251,206 bytes. Player:
  `.codex-work/artifacts/windows/EchoBound.exe`.
- Final hierarchy scan: 12 RoomVolumes; zero missing MonoBehaviour scripts; zero
  missing Sprite assets; zero Animator components without controllers.
- Final log scan: no C# compile errors, `NullReferenceException`,
  `MissingReferenceException`, missing-script messages or Animator parameter
  warnings in rebuild, audit, test and build logs.

## Preserved gameplay systems

The audit confirms the original `GroundTilemap` remains collider-backed and the
new visual tilemap has no collider. Room volumes, checkpoint scripts, dash shrine
script, shortcut and gate colliders, boss gameplay components, R12
`BellChamberInteractable`s and localization/UI objects remain present. Hidden
greybox renderers were presentation-only; their GameObjects, scripts and
colliders remain enabled.

## Evidence and logs

- Final captures: `Docs/ArtQA/CohesiveV4Audit/rooms`
- Scene inventory: `Docs/ArtQA/CohesiveV4Audit/scene-audit.txt`
- Test XML: `Docs/ArtQA/CohesiveV4EditMode.xml`
- Final rebuild log: `Logs/cohesive-v4-rebuild-handoff.log`
- Final audit log: `Logs/cohesive-v4-audit-handoff.log`
- Successful player-build log: `Logs/cohesive-v4-build-windows-final.log`

## Environmental warning

Unity 6 reimports `LiberationSans SDF - Fallback.asset` during batch shutdown and
reports an inconsistent native-import artifact plus a local certificate warning.
It does not produce a compile/test/build error: all 14 tests pass and the player
build reports `Succeeded errors=0`. No localization tables, keys or locale
configuration were changed by this visual rebuild.
