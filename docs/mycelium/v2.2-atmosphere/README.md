# mycelium v2.2-atmosphere evidence (no life returns)

Base: feat/fatmonkey-mycelium-param-table head ec3e50fe93ff4eae67a4ab31a17b2aceae5f079c.
This branch adds v2.2 evidence only; no locked parameter changed
(paramTableSha256=4216f1516239940a7c8fd38bd0b216af9acdfce63f17977f66f9591ce10816dc,
lockTime=2026-12-26T22:05:53+08:00).

## What changed (narrative only, mechanics/evidence fields untouched)
- Completion toast: cold officialese per building
  (一號街區：清理完成，無人應門，待複查 / 二號街區：清理完成，無人應門，待複查 /
  水車區：清理完成，輪軸未動，待複查 / 全區清理完成。無人回應，待複查).
  Deleted: 亮燈了！住戶回來了 / 水車轉起來了！小鎮活過來了 / 整座小鎮搶回來了.
- Bird chirp clip + playback deleted; completion chime deleted.
  Ambient audio: wind + eaves drips + timber creaks only
  (plus proximity water, unchanged by completion).
- Chimney smoke particle system deleted. Window resident silhouette
  (body + head) deleted; windows stay empty.
- Mill wheel no longer rotates on completion; water volume not boosted.
- HUD done state: 已清理，待複查 (was 已搶回); intro line no longer says
  把燈點回來. Node toast: 節點已切斷，菌毯枯萎中.
- Crows: static silhouettes only (roof ridge + tree), no flight,
  no animation, no sound. Player log line:
  `v2.2 narrative toast=official-cold bird=none smoke=none silhouette=none
  chime=none wheel=static waterBoost=none ambient=wind+drip+creak
  crows=static-silhouette-no-flight`.
- v2.1 cold light unchanged (flicker decays ~4.6s to settled
  emission 0.10 / lamp 0.16).

## Source
MyceliumProto.cs in this directory is the exact v2.2 source built
(sha256 ded95e5db366f835525123db8bdffdec2bc71b64802fe38813a86d245ae9e540,
131829 bytes), committed in the same commit as this evidence, so
sourceCommit = this commit. Only that file changed vs v2.1.

## Selftest (Linux x86_64, xvfb 1280x720, llvmpipe, -selftest, exitCode=0)
- checker-v22.log: 39 PASS / 0 FAIL, measurementClass formal.
- hash-param-v22.log: canonical hash match True, 9 param assertions match.
- player-v22.log: spread spawned=2 blocked=2 regressed=0;
  cleaned 40 = 22 scraped + 18 withered; stateHash
  fca1ad1070d58c76bb4278e8d092abddf51693665de5d33ebd812cccb5f6f5df
  equals initial at all 3 stages. TOAST lines logged for HouseA/Watermill.
- Windows zip: mycelium-prototype-v2.2-atmosphere-windows.zip,
  28530942 bytes,
  sha256 305c12a876b0b93031fda250b550b02ad27121fb25c7bcbce27d0347136f0be3
  (BUILD-INFO-v22.txt lists per-file sha256; zip also carries param-table.txt).

## Screenshots
before-* = v2.1 after shots; after-* = v2.2 selftest shots.
after-05-house-toast.png shows the new toast and empty window;
after-05b-house-settled.png shows settled dead light, no smoke/silhouette.

## Unverified
Windows/RTX 4060 FPS not run on the build machine; synthesized audio
unheard (headless); settled luminance/saturation not measured
(design target <=+5% / <=+0.05). Prototype not claimed complete.
