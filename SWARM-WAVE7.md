# Drift Duty Swarm Wave 7 規格彙整

> 本波只做驗證／稽核，不新增功能、不擴 scope。所有數字以單一凍結 `CONFIG` 為準；證據包缺項、S0/S1 未清、或常數與 CONFIG 不符，一律 gate FAIL。建造者不得單獨驗收自己的 gate。

## 第一節「直接照做」

### 1. 凍結 CONFIG 與衝突裁決（audit-39、audit-40）
- 單一 `CONFIG` 存放全部常數，事件／評分程式碼出現裸數字即缺陷；證據包必附 CONFIG hash 與 diff，改常數須雙猴同意並更新 golden vectors。
- 衝突裁決（理由半句）：
  - 皮蛋出生窗採 **5–8 racked**，不用 audit-39 的 5–7，因為 Wave 1–6 鎖定值優先於單一 lane 的重詮釋。
  - Combo 採 audit-01 公式（見第 5 點），不用 audit-28／29／39 的替代公式，因為只有它同時滿足整數計分、+60 上限與可跨入 S。
  - Perfect 採 **20/10/0 三級**，不用 audit-30 的角度 10＋距離 10 疊加，因為 Wave 6 已鎖三級制，疊加會改變 Perfect 定義。
  - 總分採 **floor、不用四捨五入**，不用 audit-39 的 899.5→900，因為邊界必須可重現且不靠進位偷 S。
  - Rework 帳本採 audit-02（陣風每場 ≤12s、皮蛋 14s），不用 audit-39 的 8/16s，因為 3×12＋14 恰好等於 50s 總預算、可證明。
  - Helper 派彩採 audit-06 的小數累積器，不用 audit-33 的逐件 floor，因為逐件捨去會系統性少付、違反 40% 鎖定值。
  - 物理每幀步數上限採 audit-08 的 12 步（`maxFrame=0.10s`），不用 audit-09 的 4 步，因為 30Hz 顯示本來就需要 4 步、卡頓時須丟棄多餘時間而非慢動作累積。
- Scope 凍結（audit-40）：v1.0 主模式 IN＝10 工具、3 模組（hydroponics／medbay／cargo）、magnet glove＋tether、陣風、皮蛋、評級、seed 隨機化；casual（TP/RM、5 軌×5 級、4 區 30/90/240 RM、mochi 40%、1 隻／區）只屬 v1.1，`CASUAL_ENABLED=false` 且主模式無入口、無 TP/RM 顯示。Offline gains、手機／觸控、多人、帳號／雲端存檔、排行榜、新事件類型兩版皆 OUT，未列項目預設為 creep、進 post-v1.1 backlog。

### 2. 事件導演：單 token、可證明有界（audit-02、audit-31）
- 狀態機只有 `IDLE → WARNING(陣風 2.2s) → ACTIVE → RECOVERY(20s) → IDLE` 與 `IDLE → ACTIVE(皮蛋) → RECOVERY(20s) → IDLE`；token 在 WARNING 開始時取得、RECOVERY 結束才釋放。
- 進入 WARNING/ACTIVE 前全條件成立才放行：`tokenFree && now-lastEventStart>=50 && racked<=8 && !paused && reworkBudgetRemaining>0`。被拒請求直接丟棄、永不排隊，下一 IDLE tick 重新評估。
- 下一事件開始須同時滿足 `>= 上一事件開始+50s` 且 `>= 上一事件結束+20s`；暫停凍結全部導演計時器。
- Rework 帳本：陣風 `min(12, 被吹散 loose 工具數×3)`s，皮蛋固定 14s；導演拒絕任何最壞帳 charge 超過剩餘 50s 預算的事件。最壞合法班次＝3 陣風×12＋皮蛋 14＝50s，第四個事件不可能發生。
- 測試向量 T1–T8（audit-02）＋D01–D15（audit-31）全過才算數：含 racked=9 拒絕、WARNING 中請求被拒不排隊、0 loose 工具陣風在警告前取消（不耗 token／不計帳／不重置間隔）、暫停 30s 後 Recovery 剩餘不變、玩家 Δv=0.000 m/s、同 seed 重播事件 log byte-identical。
- 證據：3 個 seeded 班次的導演 log `{t,event,state,racked,token,charge,reworkTotal}`＋assert script（`noOverlap && spacing>=50 && recovery>=20 && reworkTotal<=50`）exit 0。

### 3. 通風陣風公平性（audit-04）
- 警告 2.2s ±0.1s（120Hz 下 264 ticks）：音效＋HUD 邊緣箭頭指向 vent＋vent 粒子，任何朝向都看得到／聽得到；Esc 暫停凍結計時。
- 只推 loose 工具；held／racked／玩家 Δv 精確＝0。每件 loose 工具 Δv 0.8–1.4 m/s 遠離 vent，吹後速度硬上限 2.2 m/s，跨陣風不疊加。
- 吹散後不得有工具落在可玩體積外、幾何內、或道具後 >0.5m 且無 2.4m 抓取線的位置；任兩件間距 ≥0.35m（防不可抓的結團）。
- ≤3 場／班、racked ≥9 不發生；**警告期間 racked 到 9 則陣風在吹出前取消**、token 進 Recovery、不計次（採 audit-04 G5 的公平解讀）。吹後 +8s 內所有 loose 工具未受外力時 ≤0.8 m/s。
- 實測 rework（同 seed 有／無陣風的額外抓取路程）≤17s／場、≤50s／班；向量 G1–G8 全過，附每場 seed、t_warn/t_blast、每件工具吹前／吹後位置＋速度、玩家 Δv。
- 護欄：吹後驗證掃描，任何不可達／結團工具在 Recovery 期間以 ≤0.5 m/s 輕推回開放空間並記錄；>2 次輕推／場＝tuning FAIL。

### 4. 皮蛋公平性（audit-03、audit-32）
- 狀態機 `DORMANT→ARMED→APPROACH→GRAB→CARRY→BONKED/AUTO_DROP→EXIT→RECOVERY→DONE`；每班恰好 1 次嘗試，APPROACH 階段被敲掉也消耗次數，目標無效直接 DONE 不重試。
- 觸發：seed 決定、racked 5–8（含）、token 空、距上一事件結束 ≥50s；永不在 0–4 或 9–10。只偷 racked 工具（不偷 held／loose），GRAB 開始時目標槽距玩家 ≥3m。
- 偷竊前 ≥1.5s 音效＋HUD 方向提示，不准無聲偷。E 敲擊：2.4m 內＋視線可達，APPROACH/CARRY 皆可中斷；輸入優先序＝carrying 皮蛋 > rack > catch，HUD prompt 必須寫明當下動作，E 冷卻 0.35s。
- CARRY 速度 ≤玩家基礎推力 70%、走碰撞合法路徑、留在模組內、永不推玩家。16.0s（1920 ticks @120Hz）未中斷自動放下：距玩家 ≤6m、朝玩家速度 ≤0.8 m/s、不在幾何／玩家體內。
- Token 持有到放下／被敲＋20s RECOVERY；陣風不可重疊。評級只看最終放置：偷竊不打斷 Perfect combo、不扣 Clean，只有時鐘繼續走。Esc／失焦凍結 carry 計時，resume 無時間跳躍。
- 向量 TV01–TV10（audit-03）＋P01–P20（audit-32）全過：含 2.39m 敲得到／2.41m 敲不到／隔牆敲不到、暫停於 15.9s 後 resume 0.1s 放下、100 個 seeded 班次 steals ≤1 且零重疊零 soft-lock。證據：每跑 log `{seed, trigger_racked, target_id, bonk_t, drop_t, drop_dist, drop_speed, rework_s}`＋TV04/TV05/TV09 各一支影片。

### 5. 評級：整數、可重現、邊界安全（audit-01、audit-28、audit-29、audit-30）
- `total = min(1000, Time[0..500] + Clean[0..300] + Perfect[0..200] + Combo[0..60])`，全整數；Time 分數先 floor 再加總，任何地方不進位（899.99→899）。
- Perfect 每件 20（perfect）／10（good）／0（normal），10 件上限 200，racking 永遠成功。Perfect＝θ≤12° 且 d≤0.45m；Good＝θ≤25° 且 d≤0.90m（採 audit-28 的較嚴門檻，因為 30° 太寬鬆會讓 good 變預設值）。θ／d 在按下 E/click 當下、snap 動畫**之前**量測，θ 為工具前軸與槽前軸夾角（非相機方向）、正規化 wrap、邊界 inclusive、用未捨入浮點比較；NaN／負 d 時 rack 仍成功、給 0 分、重置 streak、記錄一次。
- Combo：每段 perfect streak 長度 n 得 `max(0,(n-2)*10)`，非 perfect rack 重置 streak，總和上限 60；以 `toolId` 首次 rack 計一次，皮蛋偷走重 rack 不得重賺、也不打斷 streak。Combo 可把分數推進 S，但總分硬上限 1000。
- Rank：S ≥900、A 800–899、B <800（地板，無 C／失敗）。加班只鎖 rank 不改分數不失敗：t ≤180.000s 不鎖、180.000<t≤300.000 鎖 A、t>300.000 鎖 B。
- audit-01 的 12 組向量（含 899/900、combo 80→60、180.000/180.001、300.000/300.001、999s→0 分 B）必須在自動化測試全過；audit-30 的 P01–P12 量測向量（邊界、wrap、NaN、重 rack 不賺分）同為 gate。結果畫面顯示 combo 上限（`+60 max`）與加班鎖 rank 原因；loadout／貨幣輸入永遠進不了評分函數（S 不可買）；同 seed＋同輸入重播 10 次總分／rank 完全一致。

### 6. 物理與效能預算（audit-08、audit-09）
- 固定步長 120Hz 球體物理：`dt=1/120, maxFrame=0.10, maxSteps=12`，多餘時間丟棄不螺旋；render interpolation `alpha=accumulator/dt`，render／input 不得寫物理狀態（推力逐 step 取樣排隊）。
- 速度硬上限：玩家 r=0.35、vMax 3.2、vBoost 5.5、絕對上限 6.0 m/s（含 loadout／casual 升級，升級只能加推力、永不抬 `vAbsCap`）；工具 r 0.12–0.25、絕對上限 2.2 m/s（loose／陣風／magnet 拉／皮蛋放下全 clamp）；皮蛋 r=0.30、vMax 2.6、carry 1.8、放下 0.8。牆最小厚度 0.10m、restitution 0.35、friction 0.98、sleepSpeed 0.02。開機 assert `vAbsCap*dt <= min(r, wallThickness)/2`，不過＝config 錯誤；速度在推力＋陣風＋magnet＋碰撞衝量加總後、積分前 clamp。
- 向量 T1–T6：2.2 m/s 工具撞 0.10m 牆 600 步不穿、boost 撞角滑動不抖、陣風＋magnet＋反彈疊加仍 clamp 2.2、250ms 卡頓只跑 12 步不瞬移、30/60/144Hz 同輸入 10s 終點差 ≤0.02m、生成重疊牆 50% 半徑 30 步內推出且 ≤0.5 m/s。
- Stuck rescue 只救 loose 工具（永不救 held／racked／皮蛋 carrying）：速度 <0.05 m/s 持續 3.0s 且距玩家 >2.4m、或穿透未解 >1.0s、或出模組 AABB +0.5m（立即）→ 淡出 0.3s、重生於預製 free anchor（距牆／玩家 ≥1.5m）、0.2 m/s 朝模組中心、無分數／時間懲罰、不碰事件 token；每件冷卻 5s、全域 ≤1 次／s；>2 次／班＝S1 bug。
- 效能 gate：DPR ≤2 中階 PC 持續 60fps，看 p95/p99 不看平均。Frame p50 ≤8ms、p95 ≤13ms、p99 ≤16.7ms；>33ms 長幀 ≤0.5%、>100ms 為 0；物理 step 平均 ≤1.5ms、p99 ≤2.5ms；draw calls ≤120（casual 最大區 ≤180）、可見三角 ≤350k、5 分鐘 soak heap 成長 ≤5MB 且物理／粒子迴圈零配置、貼圖 ≤128MB 且單張 ≤2048²。
- 粒子固定池零配置硬上限：總存活 600（ambient dust 250、gust 180、rack sparkle 24/次、catch puff 12、皮蛋 trail 60、vent steam 80），超額回收最舊；降級順序 ambient 250→120→0、gust 180→90、trail 60→30，rack/catch 回饋粒子永不砍。DPR 起始 `min(devicePixelRatio,2)`、階梯 [2,1.75,1.5,1.25,1]，每 2s 評估：p95>14ms 降一階、p95<8ms 持續 10s 升一階；HUD 文字永遠原生 DPR。證據須含強制最壞場景（陣風＋10 loose＋皮蛋追逐＋rack burst）60s×3 跑，平均場景不算數。

### 7. Loadout 上限：不能跳過核心證明（audit-07）
- Magnet glove 與 tether 只是輔助：不能 catch、rack、打斷皮蛋、給 Perfect/combo、或延伸統一 2.4m interact 距離；核心證明永遠是手動 E/click catch ≤2.4m＋手動 rack ≤1.8m snap，loadout 貢獻 0 評分點。
- Magnet：按住拉近、工具停在距玩家 ≥0.60m、狀態維持 LOOSE、放開不自動抓／不自動 rack；2.41m 按 E 仍失敗；陣風期間規則不變、不能錨住工具抗陣風；對皮蛋 carrying 的工具拉 5s 不偷回、不放下、不中斷。
- Tether：只移動玩家，永不附著工具／槽／皮蛋、永不拉工具、racked 工具永不被拉出；tether 到槽邊不按 E 不自動 rack；tether＋Shift 速度不超過 CONFIG boost 上限、120Hz 下不穿牆。
- 向量 L01–L12 全過，重點 L10（magnet＋tether 全程亂 rack，Perfect=0、combo=0、總分 ≤800，S 不可能）與 L11（全程不按 E，racked=0/10）為 release-blocking。Debug build 每 tick assert 不變量 JSON（interact 2.4、snap 1.8、magnetAutoGrab=false、magnetMinStop 0.6、tether 不碰工具、loadoutGradingPoints=0）。

### 8. 每版證據包：缺一即 FAIL（audit-11、audit-12、audit-13、audit-14、audit-15、audit-16）
- 通則：證據包＝build 身份（commit＋可玩檔 SHA256）＋凍結 CONFIG dump＋原始 log／向量結果＋30 項 regression＋雙猴簽核；截圖單獨不算證據，seed 須事前登記、原始事件 JSON 必附、分數由獨立 recompute script 驗算。
- **v0.6**（audit-11）：`evidence/v0.6/` 16 項 MUST 全過（E06-01–16），含導演狀態 log、警告 2.2±0.1s、loose-only 與玩家 Δv=0 的速度 log、≤3 陣風／≥50s 間隔／20s Recovery 時間軸、9/10 與 10/10 零陣風、rework ≤50s、未剪輯完整班次影片、seed 重跑由非建造者執行。15/16＝FAIL，不准開始 v0.7。
- **v0.7**（audit-12）：`evidence/v0.7/` 8 件 artifact；向量含 Perfect 邊界（12.0°/0.45m 過、12.01°/0.451m 不過）、combo +60 上限、總分 cap 1000、900/899/800/799 rank 邊界、S 不可買的 grep 證明、racking 永不拒絕、≥5 班次 recompute 5/5 相符。
- **v0.8**（audit-13）：seed 確定性（5 seed ×3 跑 spawn／速度／旋轉／槽分配／陣風排程 hash 一致）、100 seed spawn 合法性（10 件、內縮 ≥0.5m、間距 ≥1.2m、距玩家與槽 ≥1.0m、初速 ≤2.2 m/s）、60s sim 零 stuck／零救援、導演與評級不變性、3 支不同 seed 未剪輯完成影片；單一 seeded PRNG 分 named substreams（`spawn`/`drift`/`director`），gameplay code 禁 `Math.random()` 並附 grep 證據。任一修正使確定性／評級／regression／manifest 檢查失效，須重跑。
- **v0.9**（audit-14）：未剪輯完整班次錄影＋JSONL 原始事件 log＋強制狀態向量（racked 4 不生、5/8 可生、9 抑制、E 2.39 過 2.41 不過、16.0±0.1s 自動放下 ≤0.8 m/s、零重疊、rework ≤50s、debug forcing hooks 在玩家版停用）＋30 句 taunt 清單（30 個唯一 ID、同班不重複）＋v0.6–v0.8 檢查在 v0.9 build 重跑。
- **v1.0**（audit-15）：`evidence/v1.0/` 14 件 artifact 全在且 regression／bugs／grading vectors 100% 才 Ship-done；含 ≥3 班導演 log、≥5 seed 重播、≥2 次皮蛋偷竊 log、三模組各一場乾淨完成、loadout 上限驗證、3 支未剪輯影片（乾淨 S/A、陣風＋皮蛋、最壞加班不 hard-fail）、雙猴簽核。Casual 證據明確排除、不能擋 v1.0。
- **v1.1**（audit-16）：入口 gate＝v1.0 證據包＋CONFIG diff 只有 casual keys（主常數不變）＋新存檔與 v1.0 遷移存檔皆可進 casual hub；向量 C01–C12（零 grief、30/90/240 RM 精確解鎖、25 次升級購買、max magnet 不自動抓、helper 40% 且第 2 隻被拒、皮蛋只幫忙不偷、解鎖順序強制、存檔重載一致、casual↔main 切換不污染主評級、最大地圖 5 分鐘 soak）全過。

### 9. Regression 與 bug 分級（audit-17、audit-18、audit-44）
- 每版 gate 在同一凍結 build／CONFIG 跑滿 30 項（R01–R30：核心 R01–08、導演＋陣風 R09–14、皮蛋 R15–19、評級 R20–24、隨機／loadout／穩健 R25–30），30/30＋S0/S1=0 才放行；修 bug 後 dev 重跑失敗項＋相鄰項、ship 重跑全 30。每項 pass 須附影片時間戳或 log 行，另一隻猴子抽查 5 項對錄影。
- 嚴重度看玩家影響不看修復難度：S0＝crash／softlock／班次完不成／資料損壞；S1＝鎖定規則被破（陣風推玩家、事件重疊、皮蛋偷兩次、rack 被拒、總分 >1000、S 誤發 <900、catch 超 2.4m、120Hz 穿牆）；S2＝可玩但明顯缺陷；S3＝純外觀。S0/S1 開放＝gate FAIL 零容忍；降級／waiver 須雙猴＋重現證據；同系統 ≥3 個 S2 升級為 S1；罕見 softlock 仍是 S0，頻率不降級。
- 每 build 附 `KNOWN-ISSUES.md`（audit-44 模板）：S0=0、S1=0 無例外，S2 ≤5 且各有實測 workaround，S3 ≤15；每筆含 repro、頻率、seed、CONFIG hash、證據；超過一版未重 triage 不准；修好的移入 Fixed 區附 regression ID、不刪除。

### 10. 交付與兩道完成 gate（audit-42、audit-48、audit-49）
- 交付物＝單一自包含可玩檔：雙擊／`file://` 在現行 Chrome＋Edge 開啟，無 server／登入／安裝／網路依賴、無外部 CDN／字型／素材、console error=0、首幀可互動 ≤3s、1080p 持續 ≥60 FPS、連跑 3 班無狀態洩漏、檔名含版本日期（如 `DriftDuty_v1.0_YYYYMMDD.html`）＋checksum 入證據包。控制向量 C01–C11 全過（pointer lock、WASD／Space／C／Ctrl／Shift、E/click catch 2.4m／rack 1.8m、Esc 暫停、M 靜音、Alt-Tab 無卡鍵、10/10 結算只出一次）；驗證者 ≠ 建造者，fresh profile＋離線 `file://` 才是有效 pass。
- **Ship-done（v1.0）**（audit-48）：12 項 checklist 全勾才算，casual 排除不擋；狀態 `NOT_READY → EVIDENCE_COMPLETE → BOTH_MONKEYS_SIGNED → SHIP_DONE`，Pingu 不需簽核（21:33 規則），但品味方向變更重置回 NOT_READY。任一未勾自動 FAIL，證據 hash 須與交付 build 完全一致。
- **Project-done（v1.1）**（audit-49）：Ship-done 證據仍完整＋casual 全功能（30 分鐘 soak 零 grief、4 區 0/30/90/240 RM 依序解鎖、25 級升級精確扣款、helper 1/區 40%、10 次存讀一致、offline gains 明確實作有上限或書面砍掉）＋效能／穩健（最大區 p95 ≤16.7ms、60 分鐘主↔casual 切換 ×10 無狀態污染）＋雙猴簽核＋給 Pingu 可玩檔與 5 行摘要。任一 FAIL＝未完成，修完重跑整道 gate。

## 第二節「下一波深挖」

- **audit-05 casual 經濟模擬**：用確定性 sim 驗 10/30/60 分鐘無 dead zone（>360s 無可買、下一目標 >2 班、TP 堆 >800 而 RM 目標 >3 班皆 FAIL），Z2 ≤7.5m、Z3 ≤22m、Z4 ≤48m，慢玩家 ×0.7 與快玩家 ×1.3 向量都要過，RM 瓶頸只准調收入不准改 30/90/240 解鎖價。
- **audit-06 helper 派彩稽核**：mochi 嚴格 40% TP-only、1 隻／區、綁區不跨界、小數累積器（7 TP×10 件＝28 不是 20）、AFK 10 分鐘 helper TP/min ≤主動玩家 40%、offline 未凍結 `OFFLINE_CAP` 前派彩＝0、存讀中斷不重複入帳。
- **audit-10 存檔 schema**：單一 versioned localStorage 存檔＋last-known-good 備份＋損壞隔離（`.corrupt.<ts>` 留 3 份）、FNV-1a checksum、原子寫入（tmp→驗證→bak→main）、未來版本唯讀不覆寫、export/import 同一驗證信封、12 組向量全過。
- **audit-19 Pingu playtest 觀察表**：15 分鐘固定流程、沉默觀察不教、事件碼 log（CATCH_FAIL ≤3、RACK_FAIL=0、工具找不到 >20s 為零）、行為優先於客套話——沒主動想再玩一局＝fun FAIL，S0/S1=0 才 ship。
- **audit-20 手感驗證**：浮力／catch／rack／bonk／陣風全用 telemetry 對凍結 CONFIG 驗（邊界 ±0.01m／±0.05s、FV-01–13、60Hz vs 144Hz 分歧 ≤2%），主觀 gate 為 3 位測試者中位數 ≥4 且零 ≤2 分。
- **audit-21 音訊驗證**：單一 WebAudio graph＋硬 limiter（峰值 ≤0.89）、P0 警告 chime（陣風 880→660Hz 於 T−2.2s、皮蛋 520→780→520Hz）不可被偷聲／遮蔽且 duck −6dB 450ms、M 靜音只是 gain 狀態不排隊不補播、A01–A08 向量全過。
- **audit-22 HUD 驗證**：5 個 persistent 元素凍結（中心點、racked 數、計時、held 標籤、context prompt），警告是 transient banner 永不推移它們；陣風 banner 精確在吹出前 2.2s、皮蛋 banner ≤3s 不留 chase bar、對比 ≥4.5:1、H1–H10 全過。
- **audit-23 選單驗證**：選單選項凍結（主選單 3 項、暫停 4 項、結算 2 項）、單一狀態機管 pointer lock／時鐘／物理／事件計時、Esc 1 幀內全凍結 10s 不變、lock 被拒留在 PAUSED 不准無鎖運行、M01–M15 全過。

## 第三節「先擱著」

### 輸入與環境穩健
- **audit-24 教學驗證**：首班一次一個非阻擋 prompt、做動作才消失、事件在 racked ≥5 且學會 rack 前抑制，5 位素人 ≥4 位 90s 內 rack 第一件。
- **audit-25 無障礙驗證**：槽位文字＋圖示不只靠顏色、對比 ≥4.5:1、三種色盲模擬＋全程靜音跑完一班為必備證據、閃爍 ≤3 次／s、慢玩 2× par 仍 B 以上完成。
- **audit-26 瀏覽器相容矩陣**：Tier-1 Chrome/Edge/Firefox（Win＋macOS Chrome/Firefox）全向量、Safari Tier-2 不 crash、手機／觸控只給不支援畫面，feature-detect 不 UA-sniff。
- **audit-27 Pointer lock 遺失**：遺失即自動暫停全凍結、點擊才 relock、尊重 Chrome ~1.25s 冷卻、暫停中 E/click 零作用、relock 丟棄第一個 mouse delta 與 >200px spike。

### Casual 與隨機化細部向量
- **audit-33 casual 經濟向量**：ECO-01–17 驗購買原子性（驗證→扣款→套用→存檔）、不可跳級／跳區／負債／雙扣，單一 `purchase(id)` 為唯一 mutation 路徑。
- **audit-34 seed 佈局 property 測試**：uint32 seed（0 重映射 `0x9E3779B9`）、golden hash fixture＋`layoutVersion`、1000–10000 seed sweep 驗間距／象限／初速 0.15–0.45 m/s、放寬只准工具間距 1.20→0.90→0.70m。
- **audit-35 Daily Shift 驗證**：seed＝`YYYYMMDD`（Asia/Taipei）、每日一次 ranked、重跑 practice 不覆寫、365 seed headless sweep 零違規、改時鐘不能重打已 ranked 日期。
- **audit-36 成就觸發驗證**：只驗 build 已有成就、缺席標 N/A 不加 scope、只在 committed events 觸發、compare-and-set 防重複 toast、零分數／貨幣影響。

### 文案與字串
- **audit-37 zh-TW 文案一致性**：鎖定詞彙表（這一班／收納槽／收好／通風陣風／皮蛋／本班評級／完美收納／輕鬆模式／整潔點／回收料／麻糬小幫手／加班時間）、同事猴子嘴砲語氣、簡體與禁用詞 grep＝0、皮蛋 30 句分級各 10 句 ≤14 字不罵人。
- **audit-38 字串表完整性**：單一 `STRINGS` 表 zh/en key 集合相等、placeholder 對等、程式碼無硬編碼使用者字串、taunt 01–30 雙語齊全、casual keys 不准在 v1.1 前出貨，任一缺漏 S1 擋 gate。

### 流程與防灌水
- **audit-41 砍功能順序**：固定 cut order（offline/helper→模組/tether→taunt/皮蛋→隨機化→combo→陣風→評級細節），核心 catch/rack、120Hz、單 token 導演永不砍，砍後下游證據自動失效須重跑。
- **audit-43 Changelog 驗證模板**：每行 changelog 是一條可證偽主張，綁向量 ID＋預期／實際＋證據，未驗證標 `UNVERIFIED` 擋 gate，驗證者 ≠ 建造者。
- **audit-45 Fat monkey build review 模板**：每版只用此表審（交付資訊、證據包 checklist、版本 gate 數字、PASS/FAIL/BLOCKED），無證據不 PASS、casual 混入 main＝FAIL，15–25 分鐘／版。
- **audit-46 證據 red-flags**：無 build＋seed＋預期／實際的證據自動 FAIL，「works／looks fine／should／probably」對鎖定常數即 S0，≥1 S0 或 ≥2 S1 gate FAIL，驗證者先盲跑再看建造者實際值。
- **audit-47 完整 playthrough 定義**：Main／Casual／Timed 三種跑法定義（乾淨 profile、seed＋hash＋log＋結算截圖），seeded audit 存檔只能驗 casual 後段區且須標記。
- **audit-50 交付後支援**：patch 只准 bugfix／平衡、單變量 ±15% 上限、不可變清單（1000 cap、S≥900、2.4m、導演間隔、皮蛋 ≤1、陣風 ≤3、永不 hard-fail）動了就是新功能須 Pingu 批准，每 patch 附證據包＋rollback build。

## 第四節「風險與防爆」

- **邊界偷分（899→900）**：浮點進位、combo 在重 rack 重賺、snap 後才量 θ/d 都會讓 S 變便宜。護欄：全整數計分、Time 先 floor、combo 以 toolId 首次 rack 計、θ/d 在 snap 前量測、audit-01／30 邊界向量進 CI。
- **事件重疊／排隊繞過間隔**：暫停或 racked 數變化後排隊觸發會破 ≥50s／20s Recovery。護欄：單 token 為唯一權威、被拒請求丟棄不排隊、暫停凍結全部計時、導演 log assert 全班驗算。
- **皮蛋變 griefing 或卡死最後一件**：護欄：1 次／班、5–8 racked、≥1.5s 預告、E 2.4m 可敲、16s 自動放下 ≤6m／≤0.8 m/s、偷竊不扣 Clean／combo，這些是 code assert 不是 tuning 值，觸發即 S0。
- **陣風吹出不可達／結團工具**：17s 事件變卡關。護欄：吹散合法性檢查（體積內、間距 ≥0.35m、抓取線存在）＋Recovery 輕推救援並記錄，>2 次輕推／場 tuning FAIL；stuck rescue 無懲罰兜底。
- **Loadout 變自動駕駛**：magnet／tether 悄悄自動抓、延伸距離、買 S。護欄：L10/L11 release-blocking 向量、每 tick 不變量 assert、評分函數無 loadout／貨幣輸入。
- **升級突破物理上限**：casual speed／magnet 升級抬高速度造成穿牆。護欄：升級只寫推力不寫 `vAbsCap`、開機 assert `vAbsCap*dt` 條件、每版重跑 T1/T3。
- **證據灌水／挑櫻桃**：只交乾淨跑次與截圖藏罕見重疊。護欄：seed 事前登記、原始 log 必附、獨立 recompute、非建造者重跑、audit-46 red-flag 掃描（模糊詞＝S0）、證據 hash 與交付 build 不符全數作廢。
- **Casual 經濟死區與 idle 雪球**：RM 瓶頸（240 解鎖）讓 TP 堆滿沒事做，或 helper／offline 刷爆解鎖。護欄：audit-05 sim checkpoint、helper 40% TP-only 1/區、offline 未凍結上限前派彩 0、修法只調 RM 收入不改解鎖價不加第三貨幣。
- **存檔損壞／降版覆寫**：護欄：原子寫入＋備份＋損壞隔離不刪除、未來版本唯讀、import 全驗證才套用，最壞情況退一版存檔、永不歸零。
- **Scope creep 拖死 Ship-done**：護欄：兩道 gate 分離、casual flag 隔離、未列功能預設 backlog、砍功能走 audit-41 固定順序且下游證據失效重跑；「差不多做完就宣布 done」明文禁止（Pingu 21:59）。
