# mycelium 原型正式量測/證據包（2026-12-26）

paramTableSha256=4216f1516239940a7c8fd38bd0b216af9acdfce63f17977f66f9591ce10816dc
lockTime=2026-12-26T22:05:53+08:00
branch=feat/fatmonkey-mycelium-param-table
lockCommit=f11524a99259ee8fe43a4008a6e1899c5e16ed76
checkerLockRecordCommit=209f795575211fa2fe6a9af860f75e68548ca974

本包只做正式量測與證據整理，不宣稱原型完成。所有量測 log 檔頭均帶上面
paramTableSha256 與 lockTime 兩值。

## 1. 原型現況與鎖定參數對應（先查差異，不假裝一致）

查核時發現三處不一致，已在本輪對齊後才量測：

1. **內嵌參數表是舊版**：`Assets/Resources/param-table.txt` 只有 110 行、
   `lockTime=PENDING`（canonical hash 60be18ec…），不是鎖定版（527 行、
   266 個 key=value）。舊 build 的 PARAM-HEADER 因此是
   `measurementClass=diagnostic`。本機 `evidence/param-table.txt`（521 行）
   也缺 id1428–1431 phase 選邊段（ruling1430 三行、tickEventOrder 與
   ruling1410B1 兩行 phaseC 改版、lockChecklist 延長），lockTime 亦 PENDING。
   → 已把 repo 鎖定版（docs/mycelium/param-table.txt @209f7955）同步進
   Resources 與 evidence，並把 checkerLockRecord.txt 一併放進 evidence/。
2. **canonical hash 算法與鎖定規則不符**：鎖定表 `hashExcludesKey=lockTime`
   （ruling1409 option A：鎖版只改 lockTime、hash 不變），但 Unity 程式與
   本機 epsilon-checker.py 都把 lockTime 行算進 hash（鎖定表這樣算得
   83cdb90c…，與鎖定值 4216f151… 不符，log 會被降級 diagnostic）。
   → 兩邊 canonical 都改為排除 lockTime；checker 另補鎖定表要求的
   duplicate-key / empty-value / lockTime 恰一列檢查（在排除 lockTime 之前執行）。
3. **數值常數本身一致**：Unity 程式常數與鎖定表逐項吻合（見
   formal-hash-param-2026-12-26.log）：spreadIntervalSec=45、
   spreadGrowPerMin=0.06、spreadCap=14、spreadGraceSec=60、epsilonPatches=2、
   epsilonK=2、scrapeDps=0.85、sawSeconds=1.4、reachMeters=3.2、
   DeltaMicro=1000（accumulatorUnit=integer-micro-delta1000）、
   cleanedNeverRegress=true。

未對齊/未實作（明寫，不假裝）：鎖定表 266 個 key 中大量是裁定/fixture
規格（ruling1387–1430 等），原型只實作其中 epsilon/grace/automation-pause
相關子集並以 selftest fixture 驗證（見第 3 節）；其餘規格（存檔墓碑、
generation、deferred queue 全序等）在原型裡沒有對應實作，本包未驗證。

## 2. 方法

- 鎖定表與 checkerLockRecord 經 PAT helper 從 repo branch
  feat/fatmonkey-mycelium-param-table @209f795575211fa2fe6a9af860f75e68548ca974
  取得（docs/mycelium/param-table.txt blob d683cda0…、
  checkerLockRecord.txt blob 64f4c675…）；branch head 實查 = 209f7955。
- 對齊修正後以 Unity 6000.7.1f1 batchmode 重建 Linux 與 Windows
  （buildTime=2026-12-26 22:15 Asia/Taipei；Linux size=75204623、
  Windows size=72829850，errors=0、warnings=2）。
- Linux build 以 xvfb 1280x720（llvmpipe 軟體渲染）跑 `-selftest`
  （真實玩家路徑：走動、刮除、鋸節點、枯萎、點亮、水車、兩次重置、
  epsilon/ruling fixture），wall time 約 50 秒，exit=0，截圖 8 張更新於
  evidence/01–08*.png。
- epsilon-checker.py 對正式 player log + 鎖定表 + checkerLockRecord 跑全檢查。
- canonical hash fixture（lockTime 變更不變、其他值變更必變、CRLF 同 hash、
  duplicate/empty/lockTime 缺失或重複拒表）與參數對應表以腳本實跑。

原始 log（檔頭均帶 paramTableSha256 + lockTime）：
- `formal-player-2026-12-26.log`（Unity player log 全文）
- `formal-checker-2026-12-26.log`
- `formal-hash-param-2026-12-26.log`

## 3. 結果（數字）

- PARAM-HEADER（三個 stage 一致）：
  `paramTableSha256=4216f151… lockTime=2026-12-26T22:05:53+08:00 measurementClass=formal`
- canonical hash 驗算：4216f1516239940a7c8fd38bd0b216af9acdfce63f17977f66f9591ce10816dc，
  與 checkerLockRecord 一致；hash fixture 7 項全 True（lockTime 變更不變、
  其他值變更必變、CRLF 同 hash、duplicate/empty/lockTime 缺失/lockTime 重複拒表）。
- epsilon-checker：34 PASS、0 FAIL，`measurementClass: formal`。含 epsilon
  四邊界（=epsilon 觸發、epsilon-delta 不觸發、兩棟各半不合併、pre-grace 不計）、
  event order void-A-before-start-B、automation 清 B 作廢 grace、
  ruling4/5/6/7/8/9/10/11 fixture、tamper negative case。
  注意：area split conservation 雖 PASS，但 player log 為
  `AREA total=0.0000 splitSum=0.0000 conserved=True`——退化值 0=0，
  不是實質面積守恆證據，列入未驗證。
- selftest 玩家路徑：patches=54、nodes=3；刮除 1 片（state=Scraped）；
  鋸 HouseA 節點後 withered=9；HouseA 完成後 grace 啟動（epsilon=2、graceSec=60），
  水車（building=2）清除達 epsilon 使 grace 作廢（真實路徑，非 fixture）；
  mill done=True、cleaned=28、spreadOntoCleanedBlocked=0；
  兩次重置後 alivePatches=54、buildingsDone=0；epsilon post-clear 共 18 筆。
- spread：本輪 selftest 內 spread tendril spawned=0（grace 暫停 + 時長不足），
  spreadIntervalSec=45 / spreadCap=14 未被實跑觸發驗證，只驗到常數對應。
- Windows zip 已用鎖定參數重建並重新打包：
  `~/workspace/your_files/mycelium-prototype-windows.zip`
  sha256=53763bec307d971a40fc84dd0eadf4365908d30b12ea5860d111132012cee920（28M）。

## 4. 未驗證項（明寫，不編數字）

- **Windows / RTX 4060 FPS：未驗證**。本機無 Windows/GPU，Linux 量測是
  llvmpipe 軟體渲染且 selftest 未記錄 FPS，不可外推。需 pingu 在
  Windows 機實跑 zip 後回報（F2 顯示 FPS）。
- Windows .exe 本身未在本機執行驗證（只完成建置與打包）。
- area split conservation 為退化 0=0，未實質驗證。
- spread 蔓延（45 秒間隔、cap 14、grow 0.06/min）未被實跑觸發；
  cleaned-never-regress 只驗到 spreadOntoCleanedBlocked=0（無蔓延嘗試發生）。
- automation 為 synthetic fixture（原型無 live automation），
  actorCase 明標 synthetic=true。
- 鎖定表其餘裁定規格（存檔/墓碑/generation/deferred queue 等）原型未實作、未驗證。
- 音效未聽驗（headless 無音訊裝置，FMOD emulated output）；截圖為 llvmpipe
  1280x720，非實機畫面品質證據；手感/好玩與否待 pingu 試玩裁決。
