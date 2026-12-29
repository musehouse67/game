# 菌毯小鎮 v5b 修復筆記（2026-12-29）

判準：圓桌 id2428–2459 鎖版。pingu 2026-12-29 11:46 批准「修復、selftest、打包都照做」（圓桌 id2466 公告）。
預先宣告：`mycelium-realistic-sample/evidence-v5/predeclaration-v5b.txt`（跑證據前寫）。
狀態：partner 複核 pending；曲線/QA/密度格 inconclusive，未宣稱 pass。

## 定義洞（待圓桌確認，未經 partner 核准）

id2449 字面讀法「abs 軸淨投影 ≥0.07m 跨越結算 + 任一非反向可吃救援」
會讓一次全新 edge-to-edge sweep bank first+rescue=2 程，違反先前鎖版
edge≤1、sweep+0.03m 微反向≤1，與 red 三段分佈（sweep→lift 重咬同向
→再重咬同向，總 first+rescue，第三程 0）衝突。

採用模型（寫入 predeclaration，待 Piggy/red/fat dog 確認或糾正）：
1. 候選 A：反向確認 run，淨 abs 軸投影 ≥0.07m 且反向 ≥0.025m hysteresis。
2. 候選 B：LongRunCap 同向 run 達 0.21m 未反向，跨越結算。
3. 兩候選都須過 first/qualified-reverse/rescue 資格 AND 規則。
4. Cap bank 每段連續 engagement 至多 1；同 engagement 後續非合格反向
   cap 候選 reject、累積器 origin 重置、不吃救援。
5. 結果：edge sweep=1、sweep+微反向=1、lift 重咬同向=rescue 第二程、
   第三同向=0。Log 加 `candidate=reversal/cap`。

若 partner 原意是字面跨 0.07 結算且 edge 上限改 2，QA 期望與實作須
明文改，不默默把採用模型當 partner 核准。

## 實作

- 每節點 saw 狀態：id、sawStrokes、rescueUsed、hasLastBankDir、
  lastBankDir、kerf anchor/axis/front。切工具不洗進度。
- 方向唯一判準：物理淨位移向量 cos vs lastBankDir；合格反向
  cos ≤ -0.5 + 1e-6（eps 預先宣告）。軸投影只量長度。
- first = lastBankDir==null；首程軸不足失敗不離開 first、不吃救援。
- rescue 綁單一節點全程進度；放開/離開/切工具不重置；合格反向 bank
  才恢復 rescueUsed=false。救援只在成功 bank 時消耗。
- Reject：累積器 origin 重置到當前咬點、carry=0、lastBankDir/
  rescueUsed 不變、log 含新 origin。
- 累積器切節點丟棄 log reason=node_switch。**本 build 無存檔系統，
  save/load 格 = N/A，不是 pass。**
- Kerf：長度 = 0.30m × progress（不再首程 0→0.30 pop）；anchor 每
  bank 至多移 0.01m；kerf 用節點自身進度，切節點不殘留。
- 菌索 pop：材質切換/fuzz 關閉移到每單位 k>=0 波段；收縮曲線到 0
  才 deactivate（不再停 12%）。
- 吸附邊界：橢圓擴張 (rx+0.12, ry+0.12)，軸向 +0.12 咬、+0.13 拒；
  入射容忍 55° 不變。
- Hover 說明文字全刪；機制只在開場教學 overlay 說一次。Source scan：
  說明字串只剩教學 overlay 一處（「停留刷同一處才清得深」），
  hoverPromptDraws=0。
- 移除 MyceliumProto.cs 舊 beat-based SawTick 死碼。

## 量測改定義 + seeded-fault

舊 viewLag/contactErr/bladePlane 是恆等式，不作證據。
- viewLag：純 idle 視角掃掠（devTarget 恆定、無接觸）期間 tool-vs-
  camera 相對旋轉逐幀變化。180°/s 掃掠 relDevMax=0.000°。
- contactErr：分開 scraperErr（刃口原點 vs 瞄點）與
  sawBladeCentreErr（鋸刃中心 vs 咬點，offset 計入，gate=clamp
  0.09m，不混 0.02m 門檻）。
- bladePlaneAng：實際 tool 旋轉、雙工具、穩態接觸（blend>0.99）。
  **刮刀實測 41.9°，超過舊 35° gate。** 刮刀姿態是刻意 gentle tilt
  （slerp 0.32 向表面，非貼齊），舊 gate 定義在 desired cRot 上。
  不為滿足量測改 v4 已驗姿態（jitter 4/5）；此格交 partner 裁決，
  inconclusive，不默默放寬。
- Seeded-fault（預先宣告區間）：contact base 0.012m → fault 0.042m，
  delta 0.030m（宣告 0.02–0.06）；view fault 5.00°（宣告 4–6）；
  plane base 0.0° → fault 40.0°，delta 40.0°（宣告 30–50）。

## Selftest 數字（Linux build，1280x720，exit 0）

- Audit：patches 54、sunkPatches 0、nodes 3、sunkNodes 0。
- Cancel：depthDelta 0.0000、sessionNull True。
- Depth states centre：thick 1.000 / torn 0.340 / mottled 0.140 /
  clean 0.000。
- Tier sweep depthRemoved：tier0 31.83 / tier1 45.97 / tier2 52.73。
- Saw hold 2.0s：0 程。Jitter ±1cm 8Hz 1.5s：0 程。
- Miss offset 0.60m 不咬；edge 0.47m 咬，咬點離中心 0.410m =
  sac 半寬 0.410m。吸附 +0.12 咬、+0.13 拒。Grid 16/16。
- Sweep：edge 1 程 rescueUsed=False；lift-same 2 程 True；
  third-same 2 程；reverse 3 程 False；micro-reverse 1 程 False。
- Circle r=0.03m path 0.188m：0 程。
- Angle 90/100/119/120 × rescuePreset T/F 全合期望（120 合格反向
  bank、rescueUsed 恢復 False；119 非反向）。120 構造用世界 +X 與
  XY 平面方向向量，四角度同一構造只變角度，cos 精確。
- Cos-pass/axis-fail：0 程、救援未吃。First-fail-retry：1 程
  trigger=first。Cross-node：B 首程 trigger=first、不比 A 方向、
  不吃 B 救援、不動 A 狀態。
- 真往復切 nodeA：first + qualified-reverse×5（cos -1.000000）；
  kerf 中段 3 程 depth 0.170m width 0.014m len 0.150m
  anchorMoveMax 0.010m；切斷 sawSec 4.12s（scripted）。
- 菌索 audit：building0 切斷時 active/registered/enumerated 78，
  枯萎後 0、node sac inactive；building1 手清 78→0、buildingDone。
- Reset 後 alivePatches 54、tier 0、stateHashEqualsInitial True（×2）。
- Capture manifest：25 shots / 25 files / aligned True。
- 截圖親看：教學 overlay 可讀；spawn 浮空刮刀無手臂；kerf 中段鋸刃
  在節點體內、無代理方塊、暗色切口可見；枯萎後菌索全無、房子露出。

## 未驗證

- Windows 實機開啟、RTX 4060 FPS、聲音、真滑鼠鋸感、教學 overlay
  實機可讀性——等 pingu 試玩。
- Partner 曲線/QA/密度複核 pending；定義洞採用模型未經 partner 核准。
- bladePlaneAng 41.9° vs 35° gate 交 partner 裁決（inconclusive）。
- Save/load 格 N/A（無存檔系統），非 pass。

## MEASURE-SUMMARY（全程，stage0 結束前）

viewLagMaxDeg=14.557 / scraperErrMaxM=0.017 /
sawBladeCentreErrMaxM=0.090（=clamp 上限）/
scraperBladePlaneAngMaxDeg=53.3 / sawBladePlaneAngMaxDeg=22.8。
注意：viewLag 全程值含 scripted teleport 段（相機跳位、dev 平滑追趕），
非純掃掠；純 idle 180°/s 掃掠段 relDevMax=0.000°、viewLag=0.000°。
刮刀 blade plane 全程 53.3°（後段陡面），同上交 partner 裁決。
