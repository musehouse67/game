# mycelium 原型正式量測/證據包 round2（2026-12-26）

paramTableSha256=4216f1516239940a7c8fd38bd0b216af9acdfce63f17977f66f9591ce10816dc
lockTime=2026-12-26T22:05:53+08:00
branch=feat/fatmonkey-mycelium-param-table
sourceCommit=14db15944e44a04cce17404afca21fd2811e902b
lockCommit=f11524a99259ee8fe43a4008a6e1899c5e16ed76
checkerLockRecordCommit=209f795575211fa2fe6a9af860f75e68548ca974

本包回應圓桌 id1474/1475/1477/1478/1480 三方核對與 fat monkey
id1479/1481/1482 裁決：spread 真觸發＋動詞邊界欄位＋身分鏈補齊。
不宣稱原型完成；未驗證格明列第 5 節。鎖版參數表數值未改。

## 1. 宣稱口徑（收窄）

參數對應只宣稱：**已實作子集 9 項斷言吻合**（spreadIntervalSec、
spreadGrowPerMin、spreadCap、spreadGraceSec、epsilonPatches、
scrapeDps、sawSeconds、reachMeters、epsilonK，見
formal-r2-hash-param-2026-12-26.log，code 常數由腳本實讀比對）。
accumulatorUnit／cleanedNeverRegress 無 match 斷言；其餘 255 key
（266 總數 − 9 − 2）未實作未核。退化證據不列 PASS 面：area 改為
cleaned=40 時實測 split（見下），且只宣稱 arithmetic split-sum
check、非物理守恆；spreadOntoCleanedBlocked 本輪在蔓延壓力下
實數為 2（非 spawned=0 時的退化 0）。

canonical 標籤已與鎖版表 `hashCanonicalSort=full-line-ordinal`
對齊（PARAM-HEADER canonical=full-line-ordinal，三 stage 一致）。
lockTime 恰一列專屬分支真觸發：duplicate lockTime fixture 命中
`lockTime exactly-one violated` 分支、非 generic duplicate-key
（hash-param log 明文）。

## 2. spread 真觸發（真實時間、鎖版間隔 45s、無 timeScale）

方法：stage0 先以刮刀逐片刮清 12 片街道菌毯（cleanedBeforeSpread=12），
再等 timer 在已清地面壓力下觸發。player log 明文：

`SPREAD-SUMMARY source=timer spawned=2 spreadAttempts=4
creepBackAttemptsBlocked=2 spreadOntoCleanedBlocked=2
creepBackSucceeded=0 spawnedOntoCleaned=0 cleanedBeforeSpread=12
cleanedAfterSpread=12 cleanedRegressed=0 elapsedSec=73.2
tickStart=57 tickEnd=288 tickDuration=231 seed=20261226`

即：蔓延回爬嘗試 2 次、全部被硬規則擋下（回爬成功量 0）、
spawned=2 落在中性地面（nearestCleanedDist 2.05 / 3.65）、
已清不倒退（cleanedRegressed=0，cleaned 12→12）。
逐筆 attempt/spawn 行皆帶 cause=spread、executor=mycelium、
initiator=mycelium、action_id/origin_action_id、zone、effect_zones。

## 3. 動詞邊界欄位＋正/負對照 fixture（真跑）

每筆 patch/node/spread/zone 事件行帶：cause（scraped／withered／
sawed／spread／zone-enter）、executor、initiator、action_id、
origin_action_id、zone、effect_zones（狀態 diff：alive/cleaned/
node/opened 四元組變化之 zone 列表）、tick、cleaned 分 cause 計數
（cleanedTotal/cleanedScraped/cleanedWithered/cleanedSawedNodes
＋ denominatorInitial/denominatorCurrent）。

- withered 連鎖不再記 actor=player：executor=mycelium-wither-wave、
  initiator=player、origin_action_id 綁回鋸節點那筆（checker 實核
  27 筆 withered 全數 origin ∈ saw action 集合 {2,18,32}）。
- zone 首次進入事件（ZONE event=first-enter＋zone_first_enter_tick）
  與 zone_opened_tick（建築 secured 時）皆有明文行。
- 正/負對照 fixture（stage2 真實動詞）明文：
  `FIXTURE verbBoundary positiveScrape=True positiveWither=True
  witheredCount=9 negativeWitherNotCountedAsScrape=True
  originActionIdBound=True sawActionId=2
  negativeDoubleCleanRejected=True
  negativeSpreadOntoCleanedBlocked=True
  positiveSpreadNeutralSpawned=True zoneFirstEnterBuilding1=True`
- cleaned 分 cause 實數（stage0 結尾）：cleanedTotal=40／
  cleanedScraped=22／cleanedWithered=18／cleanedSawedNodes=2，
  denominatorInitial=54、denominatorCurrent=56、tickDuration=350、
  elapsedSec=109.5、seed=20261226。
- scrapeDps 可推算核對：hpStart=1.000、hpEnd=-0.133、
  scrapeDtSum=1.333、measuredDps=0.850、lockedScrapeDps=0.85。

## 4. 身分鏈與重置同一性

- 三份 log 檔頭帶 paramTableSha256＋lockTime＋checker 版本/hash
  （epsilon-checker 2.0.0、checkerSha256 見檔頭；hash-param-check
  1.0.0 同理），checker/hash log 內亦自印版本與自身 sha256。
- exit code 寫進檔尾：player log 檔尾 `exitCode=0`（實跑 exit），
  checker/hash log 檔尾同為 exitCode=0。
- 第二次 reset 明文：`after second reset alivePatches=54`。
- 重置狀態同一性：state hash（patch id/位置/hp/state/building/
  node 連結＋node 位置/alive/拓撲）初始與兩次重置皆為
  fca1ad1070d58c76bb4278e8d092abddf51693665de5d33ebd812cccb5f6f5df，
  stateHashEqualsInitial=True 三 stage 明文。
- epsilon-checker：39 PASS／0 FAIL、measurementClass formal
  （含新增 round2 五格：spread 真觸發、withered cause 鏈、
  邊界欄位、正/負 fixture、身分鏈）。
- area split（cleaned=40 非退化）：total=92.3535、splitSum=92.3535、
  areaBasis=baseScaleXZ；只宣稱 arithmetic split-sum，非物理守恆。
- Windows zip 重建：`mycelium-prototype-windows.zip`
  sha256=d032ef9ff78fc712eef7171dfc8ef22be3f7332cd82c1ee3dd9cd54e15f07405、
  bytes=28534237。zip 內 BUILD-INFO.txt 寫 sourceCommit（上）、
  paramTableSha256、lockTime、exe 與內嵌參數表來源檔及全部
  104 檔逐檔 sha256＋bytes（BUILD-INFO 本身除外並註明）；
  zip 根目錄附 param-table.txt 逐字副本供核對。

## 5. 未驗證項（明列，不進正式結論）

- **Windows / RTX 4060 FPS：未驗證**（llvmpipe 不外推，.exe 未在本機執行）。
- automation 仍為 synthetic fixture（原型無 live automation，
  actorCase 明標 synthetic=true）。
- 存檔/墓碑/generation/deferred queue 等鎖版規格原型未實作、未驗證。
- 音效未聽驗（headless 無音訊裝置）。
- 參數表其餘 255 key 未實作未核（第 1 節）；accumulatorUnit／
  cleanedNeverRegress 無 match 斷言（cleanedNeverRegress 本輪有
  蔓延壓力下 blocked=2／regressed=0 的行為證據，但非參數 match 斷言）。
- 手感/好玩與否待 pingu 試玩裁決；本包不宣稱原型完成。
