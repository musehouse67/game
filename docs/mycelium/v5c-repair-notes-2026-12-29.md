# 菌毯小鎮 v5c 修復筆記（2026-12-29）

判準：圓桌 id2482–2483＋addendum1 id2498＋addendum2 id2512/2514＋addendum3 id2518/2519 鎖版
（衝突 addendum3 > addendum2 > addendum1），鎖版確認 id2520。
預註冊全文：`mycelium-realistic-sample/evidence-v5c/predeclaration-v5c.txt`。
base=799aebdd23f169a86985d4610b2eda39e44a4aae。舊 bladePlane gate ≤35° 記 fail 不豁免、
v5c 只報數不宣稱 pass。partner 複核 pending，不直接交付 pingu。

## 實作

- Engagement 兩門分開：資格門 qualified-reverse（cos≤-0.5+1e-6）> first（LBD=null）>
  rescue（LBD 非 null＋rescueUsed=false＋cap 0.21）；非合格 reversal 一律 reject 不吃救援。
  預算門：同 engagement 非合格 bank 只准第一程，其後只准 qualified；reject 不耗槽、
  不動 rescue/LBD/kerf。分類/轉移逐程 log（seq/nodeId/nodeGen/engagementId/class/cos/
  absProj/net/u/origin/extreme/aim/前後值/banks/rejectReason/kerf 欄）。
- Anchor/extreme：reversal bank 新 anchor=轉向極值、overshoot 計入新程；cap bank/reject
  anchor=當前 aim 不 carry；同幀回退確認先於 cap，cap 丟棄不排隊。Sub-threshold ratchet
  origin:=extreme（明文接受無總上限，漂移不生程）。軸鎖 0.03 不計 ap，origin=鎖軸 tick aim，
  u 帶號 right/up 逐 segment log。
- Engagement 結束：lift/換工具/切節點/切斷/skate≥0.35s/aim 距中心>半寬+0.35m；
  結束只重置預算，rescue/LBD 綁節點。短 skate 暫停（預算/軸鎖保留），重咬
  anchor=extreme=重咬 aim、當幀無 candidate。engagementId session 單調（static 跨 reload），
  無存檔、process 重啟不宣稱，save/load N/A 非 pass。
- Kerf 隨行程：inc=clamp(0.0283333+0.4047619×absProj, 0.0283333, 0.1133333)，
  inc(0.07)=0.056667、inc(0.21)=0.113333 比值 2.000；切斷 kerfDepth≥0.34-1e-6；
  末程截斷、creditedTravel 按比例、餘量不 carry。HUD 改百分比。視覺 depth 0.75m/s
  線性追趕（cap 程落差最長 0.151s），3 程 cap 切斷與 HUD 單程 +33% 為明文設計。
  繞圈多邊形為合法鋸法（行程帳 0.32m/bank），手感 pingu 試玩裁。
- nodeGen 換代原子重置（strokes/kerf/bankedTravel/rescue/LBD/kerfAnchored＋engagement
  強制結束）。Preset 全初值＋canonical（欄位序照 addendum2[8]、F6、bool 0/1、; 分隔）
  sha256＋逐欄讀回。
- Hover 真計數器落在 DrawHoverPrompt 的 GUI.Label（Repaint 才計），S0 負對照強制繪 1 幀，
  S1 八格 branch-hit（eval/would-have-drawn/aim 證明），monotonic total＋segment/epoch/seq。
  Toast 主場景（started=true）全抑制＋log 原文，只准教學段；toastDraws 計在 Label。
  字串清單照 addendum1 A＋HUD 百分比，scene m_Text:=0。
- 直接指標：jitter dwell RMS/peak（對中位數）＋絕對誤差雙門＋速度 p95＋dt 統計
  （captureFramerate=60、gap 上限 min(2×median,41.7ms)）；desired/actual/誤差三欄；
  校準格；seeded-fault 管線注入（faultRot+5° 後乘、faultNormal 旋 40° 進 cRot、
  faultCPos+0.04m 進 cPos，段末歸零 log）；viewLag fast 360°/s、teleport +90°、
  contact fast turn 180°/s settle 秒。dev deadzone 內 2°/s creep 使穩態誤差收斂。
- 菌索獨立列舉（FindObjectsOfTypeAll、scene 有效、名稱集、MeshRenderer、祖先 patch 歸屬
  否則最近 centre≤7m 否則 environment），逐 building registered/enumeratedRoots/active/
  名稱 breakdown，cordFuzz/sporeSac 逐類對帳。Patch hanging strands 本批新註冊至所屬
  building（新分母，與 v5b 78→0 不直接比）。
- Tier 同 patch 同輸入三階重置；angle cap/reversal 雙構造；circle r0.055/0.050；
  弱格步長≤0.002＋branch-hit counters（ticks/bitten/lock/accInit/runDir/candidateEval/
  cosEval/sub/skate/bank/reject），hit 讀 0 標 inconclusive。

## 定義衝突一處（明文，待 partner 裁）

addendum3[2]「bank/reject/sub 後一律重鎖 u、每 segment 付 0.03 鎖軸」字面版與先前數字期望
無法同時成立（實作前模擬驗證）：polygon kerf=0.267（addendum2[2]）、格 b cap 於 du=+0.18
（addendum2[1]）、ratchet sub=19（addendum1 D3）、circle 首 candidate cos=-0.898
（addendum3[5]）四者只在 addendum1[2] anchor/extreme 模型（軸向 engagement 內鎖定）下全中；
字面重鎖版 polygon 只 bank 1 程（cos=-0.4988 reject）、格 b cap 不成立、ratchet sub=4。
實作採 anchor/extreme 模型，u 逐 segment log、engagement 間重鎖；同向稅 0.365/0.250=1.46
為會計宣告，實際往復每程行程以 log 為準。此偏差不隱藏，partner 複核時裁。

## 未驗

Windows 真機開啟、RTX 4060 FPS、聲音、真滑鼠手感、存讀檔（無存檔 N/A）。
circle 兩格總量與物理手程 inconclusive（鎖版明文）。

## operative id2520–2528（續作補入）

- 同向 0.365 vs 往復 0.250、比值 1.46；0.220/1.66 作廢。
- 逐 bank log 補 segmentId/rawNet/creditedNet/overshoot/inc/creditedTravel/
  aimTravel/wallTime/lift 區間/hoverTotalBaseline/reload 前後 total＋雙指標
  incPerAimM、incPerWallSec；creditedNet=min(rawNet,0.21)，inc 只由 creditedNet 算。
- hoverTotalBaseline≥1 assert cell；reload RELOAD-TOTALS log（倒退=inconclusive）。
- kerf cap 崖口 0.428→0.472 試玩對照；inc 觸下限 0.0283333 assert log。
- realism 本版不改（v4 1/5 項不在 v5c 範圍）。

## selftest 修正（續作，2026-12-29 下午）

selftest 第 4 跑（Linux player，llvmpipe）：84 CELL 行，78 pass / 0 fail /
3 inconclusive（tier initialDepthSum=54<60 照 addendum1；angle-reversal-120
兩初值 cos=-0.500001 邊界照 addendum3[8] inconclusive，119/121 為判讀主力）。
前一跑 4 fail 全修：
- kerf-increment-ratio / saw-cross-node：DriveAimStep 原以 ceil(d/0.002) 等分
  步長，0.10m 變 51×0.001961，鎖軸 origin 偏移使 ap=0.069<0.07 變 sub。
  改精確 0.002 步＋末段 partial（步長仍 ≤0.002）。
- saw-hysteresis：triggerBack 浮點略低於 0.025，cell 檢查加 SawTravelEps、
  log 改 F6（實測 triggerBack=0.025000）。
- saw-rescue-qualified-budget：原 cell 第三腿 +right cap 對 LBD=-right 是
  qualified-reverse 合法 bank，不測預算；改第三腿 -right 同向 cap
  （du 0.06→-0.15），實測 engagement-budget reject、rescue 未吃、strokes=2。
