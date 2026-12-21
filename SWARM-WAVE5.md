# Drift Duty Swarm Wave 5 規格彙整

> 主題：definition of done、verification gates、robustness、final content/production checklists。原則不變：胖猴子負責 build，Onkey 負責設計／平衡／手感／QA／文件；雙猴同意即進版，不用等 Pingu 逐項簽核。Pingu 2026-12-21 定調：完成時機由雙猴判斷、交付可玩檔案、**不准偷懶半成品就宣稱完成**。休閒／增量模式排在主模式之後，不准拖累或掩蓋主模式未完成。

---

## 第一節「直接照做」

### 1. 完成分兩道門，範圍凍結（done-definition、main-done、sequencing-final、handoff-final）

- **Ship-done = 主模式 v1.0**；**Project-done = 主模式 + 休閒 v1.1**。休閒永遠不擋主模式交付，主模式 bug 也不准躲在休閒進度後面。
- v1.0 必備：10 件工具抓取／歸架核心循環；pointer lock、WASD、Space 上、C／Ctrl 下、Shift 加速、E／點擊抓取歸架、Esc 暫停、M 靜音；vent gust + event director；皮蛋；1000 分評分；shift randomization；hydroponics／medbay／cargo 三模組（加 tool room 共 4 模組）；magnet glove + tether；results／restart／pause；stuck rescue 無懲罰。
- Project-done 另加：休閒 4 區、TP／RM 雙貨幣、5 條升級 × 5 階、mochi helpers、零 grief 事件。
- Nice-to-have 不擋版：offline gains、leaderboards、額外模組、skins、achievements。必備清單凍結；新增項目只能進 nice 清單，除非雙猴 + Pingu 同意「換出」等量舊項目。
- 建置順序鎖死、一次一個變量：**v0.6 gust+director → v0.7 grading/results → v0.8 randomization → v0.9 皮蛋 → v1.0 modules/loadouts → ship gate → 才開休閒 v1.1**（獨立 branch／save）。v0.8 後除 P0／P1 修復外凍結功能。
- 簽核：胖猴子交 build + 測試紀錄／影片；Onkey 用同一檔案獨立重跑 checklist；**雙猴都簽才交給 Pingu**——Pingu 判斷好不好玩，不負責 QA。「差不多完成」禁用。

### 2. 每版驗證門：證據包 + 獨立重跑，沒過不進版（done-gates、verification-protocol、regression-suite、qa-final2、bug-severity）

- 每版交付物：build 檔、commit／hash、changelog（只寫本版單一變量）、debug seed／force-event flags。HUD 顯示 version + hash 水印，驗證影片必須拍到 hash，防「驗的是 A、交的是 B」。
- Onkey 每版跑：(a) smoke——載入、pointer lock、全按鍵、歸架 10/10、results、console 零錯誤；(b) 3 場完整 shift（1 正常、1 交付後才由 Onkey 挑 seed、1 forced-event）；(c) 先前鎖定常數 regression。證據包：未剪輯 forced run 錄影、console log、metrics JSON（時間戳、歸架數、事件起訖、工具最高速、玩家 Δv、評分拆解）、pass／fail 表。
- **版本門檻（3 場連續 seeded shift + edge tests 全過才進下一版）**：
  - v0.6：gust 警告 2.2±0.1s、只吹 loose tools、玩家 Δv=0、工具速 ≤2.2 m/s、≤3 次／場、≥9 歸架不觸發；事件不重疊、間隔 ≥50s、Recovery ≥20s、總 rework ≤50s、永不 hard-fail。
  - v0.7：評分恆等 Time 500 + Clean 300 + Perfect 200、combo ≤+60、S≥900、最低 B、Perfect θ≤12°／d≤0.45m（20／10／0）、par 180s、歸架永遠成功、overtime 只封 rank；20 組固定評分案例誤差 ≤1 分。
  - v0.8：同 seed 同 spawns／events；100 seeds 全部 10 件可達、不在牆／架內、工具間距 ≥1.2m。
  - v0.9：皮蛋 ≤1 偷、只在 5–8 歸架、永不偷最後 2 件；E interrupt ≤2.4m 成功 10/10；16±0.5s 自動放下、朝玩家漂移 ≤0.8 m/s。
  - v1.0：三模組各 ≤240s 可完成；抓取 2.4m、rack snap 1.8m；magnet hold-pull 永不 auto-grab；tether 只移玩家、工具 Δv=0；平均 ≥55fps（目標 60，見第 7 點）；Esc／M／pause-resume 全過。
  - 休閒：30 分鐘 soak 零 steal／gust／grief；TP／RM、5×5 升級、區域解鎖 30／90／240 RM、mochi 1／區 40% payout；save reload 不丟／不複製貨幣。
- **最終 ship gate（裁決衝突：20 場 vs 5 場 vs 3 場 → 分層採用）**：每版 3 場是進版門；v1.0 交付前加跑 **20 場連續完整 shift**（混合模組／seed），零 softlock／crash、每種事件至少觸發 3 次；新手無指導 ≤6 分鐘完成且看懂 HUD；edge checklist 全過（overtime、gust／steal 中 pause、事件中 restart、9/10 平靜期、錯槽歸架）。理由：3 場擋不住低頻 softlock，20 場只在最終門跑成本可接受。
- Regression 凍結 30 項（pointer lock、軸向、boost cap、Esc 凍結 timer、M 持久化、HUD 恰 5 個 persistent 元素、抓取 ≤2.4m 成功／>2.4m 拒絕、snap ≤1.8m、錯槽不歸架、正槽永遠成功、10/10 結束、gust 全常數、director 全常數、皮蛋全常數、評分全常數、magnet／tether 界線、stuck rescue、seed 可重現、休閒系統不進主 build）；任一 FAIL 擋版，director／grading／catch 不准 waiver。項目 7／14／17／20／23 必須自動 assert 附數值，不准目測打勾。qa-final2 的 50 案例作為 v1.0 全量清單（Chrome／Edge、60fps、零 console error）。
- Bug 分級以玩家影響判、不以修復成本判：**S0**（crash、pointer lock 無法恢復、softlock、工具不可達／穿出模組、歸架被拒、無法 10/10、評分／存檔損毀、gust 推玩家、事件重疊、皮蛋在 5–8 外偷或不放下）與 **S1**（2.4m／1.8m 內輸入間歇失效、評分算錯、HUD 計數錯、gust／drone 警告音缺失、持續 <30fps、stuck rescue >1 次／場）**零容忍、不可 waiver**；S2 ≤3 個且不影響評分／事件、waiver 需雙猴書面同意；S3 只記錄。爭議分級一律往上判一級。S0 即使 10 場只出現 1 次也擋版，修完需 10/10 retest 全過。

### 3. Event director 與皮蛋 robustness：單一 token、含糊就放玩家一馬（event-robustness、pidan-robustness）

- Director 是唯一事件擁有者，gust／皮蛋只能申請、不能自啟。狀態：`IDLE → WARNING → ACTIVE → RECOVERY(20s) → IDLE`；≥9 歸架、shift 結束、pause、pointer-lock 遺失進 `LOCKOUT`。
- 核准條件全滿足才放行：IDLE、歸架 ≤8（皮蛋 5–8 且每場 ≤1 次）、距上次事件開始 ≥50s、rework 預算未用完（上限 50s／場、gust ≤3 次）、queue 深度 1、申請 TTL 5s 過期即丟棄——**永不延後到壞時機**。下次警告最早 = max(上次開始+50s, recovery 結束)；Recovery 從 gust impulse 結束／皮蛋放下並消失後才起算。
- WARNING 中若歸架達 9、目標被抓／歸架、或玩家進 rack-snap，立即取消；ACTIVE 中達 9：gust 不再加 impulse、皮蛋立即以 ≤0.8 m/s 朝玩家放下。Held／snapping／racked 工具免疫（皮蛋那一次偷竊除外）；gust 只吹 loose、玩家 Δv=0、工具速 cap 2.2 m/s。
- Watchdog：WARNING ≤3s、ACTIVE ≤20s，逾時強制 RECOVERY；dev assert token ≤1；每次核准／取消都 log 原因。Pause／blur 凍結 timer 與物理，resume dt clamp ≤50ms 不補跑；restart 清 token／queue／預算／計數。
- 皮蛋狀態機：`IDLE → ENTER（5–8 歸架、每場一次、不重疊、間隔 ≥50s）→ TARGET（最近 loose 工具、距玩家 ≥3m、非 held／racked；4s 找不到就 EXIT）→ GRAB（0.8s telegraph、工具鎖定）→ FLEE（≤1.6 m/s、waypoint graph、0.5s repath）→ DROP → EXIT`。ENTER 前 2s 有聲光 telegraph。
- 皮蛋失敗一律放下走人、不 retry loop：2s 進展 <0.3m 或卡牆 1.5s → fade-teleport 到距玩家 ≥4m 的最近 clear waypoint；第二次失敗立即 DROP+EXIT。玩家先抓走目標、歸架達 9/10、pause、工具出界 → 取消，最多 retarget 一次然後 EXIT。Bonk：E／click ≤2.4m、120° cone、line-of-sight、0.4s cooldown、hitbox r=0.55m；GRAB／FLEE 中成功 = 放下（工具 ≤0.8 m/s 朝玩家）+ 皮蛋暈 1.5s 後 EXIT；bonk 揮空不吃掉 catch／rack。**16s 從 GRAB 起算硬上限**，無論狀態都 DROP。驗證：20/20 自動跑全以 DROP／EXIT 收尾。

### 4. 評分 robustness：整數、邊界、不可買 S（grading-robustness）

- 最終分 = `min(1000, Time+Clean+Perfect+Combo)`，rank 只看整數：S≥900、A 800–899、B <800（完成保底、永不 fail）。Overtime（t>300s）timer 繼續、shift 永不強制結束、rank 封頂 A（所有加成後才套用）。
- Time：≤150s 滿分 500，之後 `round(500×clamp((360−t)/210,0,1))`，360s 歸零。**裁決衝突（par 180s vs 150s 滿分線）**：par 180s 是 HUD／教學顯示的目標節奏，滿分線 150s 保留給熟手——兩者並存，results 顯示 par 對照即可。
- Clean：300 起，-15／玩家硬碰撞、-10／玩家造成的工具重摔，floor 0；gust／皮蛋造成的移動豁免。Perfect 逐件：θ≤12° 且 d≤0.45m 給 20；θ≤25° 且 d≤0.9m 給 10；其餘 0；**歸架永遠成功**。Combo：連續 Perfect 從第二件起 +4、+8、+12…，非 Perfect 歸架重置 streak，gust／steal 不重置，硬 cap +60（10 Perfect 未 cap 為 180，cap 後 60，最終 clamp 保證 ≤1000）。
- 邊界測試必過：899=A、900=S、799=B、800=A；t=300.000 非 overtime、300.001 是；overtime 1000 分仍 A。同 toolId 重複 rack 事件只計一次；被偷後重新歸架以新結果取代 provisional、combo 只計一次。Timer 只累計 active monotonic time，排除 pause／tab blur。
- **裁決衝突（loadout 能否拿 S）**：標準主模式 loadout（magnet／tether／無）都可拿 S，因為兩者已被 cap 到不刪玩法；休閒升級或非標準 assist 設定 `rankCap=A`——S 必須是標準主模式打的，不可買、不可借。

### 5. 物理與 loadout robustness：構造上防穿牆、失敗就放手（physics-robustness、loadout-robustness）

- **裁決衝突（物理 60Hz vs 120Hz）**：物理固定 **120Hz**、accumulator clamp 50ms／frame（超額丟棄、短暫 slow-mo）；工具速 cap 2.2 m/s = 每步 ≤1.9cm，swept-sphere 對 room AABB／planes 取最早 TOI 後 slide，構造上不穿牆。理由：120Hz 成本在 10 件工具下可忽略，換來 boost 下不 tunneling 的確定性；render 維持 60fps 目標。
- Restitution：工具 0.35、玩家 0。穿透 >1cm 沿最小軸推出並取消內向速度。工具狀態 `FREE／HELD／RACKED／STOLEN／RESCUE`；stuck 檢查只在 FREE、gust／rack／drop 後抑制 3s。
- Stuck 判定（任一）：出 playable volume >0.3m；穿透 >2cm 持續 1s；接觸 ≥2 面且 6s 位移 <5cm；無 0.5m clearance sphere 持續 4s。**慢漂移本身永不觸發**，防 rescue 變召喚術。Rescue 階梯：(1) 朝房間中心 nudge 0.35m + 0.4 m/s impulse，2s 後複查；(2) fade-teleport 到距玩家／牆／其他工具 ≥1.5m 的最近 free anchor，速度 0.3 m/s 朝中心。每工具 cooldown 10s、HUD 小 toast、計數 log、零分數／時間懲罰。玩家：1Hz 記 last-safe position，嵌入 >0.25m 達 1s 就還原並速度歸零。QA gate：10 場正常 shift 零 rescue；forced-stuck ≤7s 被救。
- Magnet（hold RMB）：只鎖一件 loose、未 held、未 racked、非皮蛋攜帶的工具；acquire ≤4.5m、30° cone、clear LOS、取最靠螢幕中心；放開、>5m、LOS 遺失 0.3s 即解鎖。加速度 3.0 m/s² 朝 1.1m stop-shell，徑向速 ≤1.4 m/s、絕對 ≤2.2 m/s、切向速度 50%/s 阻尼；shell 內無力、**永不 auto-catch／rack**、pull 中 E 停用。最長 pull 4s → 1.5s overheat lockout；2s 內拉近 <0.1m（卡牆）→ 釋放 + 該工具 1s 免疫。
- Tether（F toggle）：raycast ≤8m，只錨靜態牆／rack frame，忽略工具／皮蛋；reel 3 m/s，玩家硬速 cap = 1.15× boost cap（Shift+reel 疊加也不超）；每物理步 segment-vs-geometry 檢查，相交自動 detach（不切角）；>9m、錨失效、reel <0.2 m/s 達 2s 斷開；pause／results 不能發射，Esc／pause 清除兩者。驗證：穿牆拉、拉 racked／皮蛋工具、spam-toggle、切角 tether、boost+reel 全須 fail-safe。

### 6. 輸入／瀏覽器／音訊 robustness：中斷即暫停、恢復必點擊（input-robustness、browser-compat、audio-robustness）

- 狀態 `LOCKED_PLAYING／PAUSED_UNLOCKED／RELOCK_PENDING`。`pointerlockchange` 退出、`window.blur`、`visibilitychange:hidden` 任一發生於遊玩中 → 立即 pause：凍結 timer、物理、director、皮蛋；玩家輸入加速度歸零（保留速度供 resume）；清空 keys／mouse buttons／pending E-click。Keys 以 `event.code` 存 Set、忽略 repeat；resume 後必須 fresh keydown，殺 Alt-Tab 卡 W 漂移。
- Esc 是瀏覽器強制 unlock，永不 auto-relock。Resume 只能由明確點擊觸發；該點擊被吞掉、永不當 catch／rack；丟棄 resume 後前 2 frame 滑鼠 delta、per-frame delta clamp 80px 防鏡頭甩動（**裁決**：browser-compat 的 ±250/event 與 input-robustness 的 80px/frame 並用，前者擋單事件尖峰、後者擋 frame 累積）。Chrome Esc 後 relock cooldown 約 1.3–1.4s：Resume 按鈕禁用並顯示倒數，promise reject 就留在 pause 顯示「Click again」，不 auto-retry、不懲罰。連續 2 次 lock 失敗提供 drag-look（hold LMB）fallback，shift 仍可完成。
- Lock 只從 canvas 明確 click／Enter；`requestPointerLock({unadjustedMovement:true})` try/catch + Promise.catch，失敗 plain call 重試一次（Firefox／Safari 拒 option）。Lock 後忽略 100ms 內 mousemove 與第一個事件；sensitivity 0.0022 rad/px、slider 0.5–2.0×、invert-Y toggle；無 vendor prefix。`preventDefault`：Space、Tab、context menu，及可擋的 Ctrl 快捷鍵；C 為主要下降鍵（Ctrl+W 擋不了，警告一次）。E／click 只在 LOCKED_PLAYING、edge-triggered、150ms debounce。Resize debounce 100ms、更新 renderer + aspect、DPR clamp ≤2（perf 預設 cap 更嚴，見第 7 點）、不 pause 不重置。WebGL 失敗顯示靜態訊息 + 支援瀏覽器版本，無 degraded mode。
- 瀏覽器矩陣 gate：最新 Chrome／Edge／Firefox（Win+Mac）、Safari macOS，各跑 lock→Esc→resume ×5、alt-tab、1000Hz 滑鼠甩動、trackpad、60/120/144Hz、resize、完整 10 件 shift。Chrome／Edge 為 reference，Firefox／Safari 須過同一 playtest、不要求像素級手感一致。
- 音訊：WebAudio lazy-init，只在首次 user gesture（Start click、pointer-lock、keydown、E／click）create／resume，永不 autoplay、永不擋遊玩；suspended 每 gesture 重試一次，只顯示小「click for sound」提示，靜音也能完整玩。`visibilitychange` hidden suspend、visible 只在先前 running 且未靜音時 resume，AudioContext 只在 lock click resume。
- 音訊鏈：SFX／ambience／UI buses → master gain → `DynamicsCompressor` → destination。Gain：master 0.80、SFX 0.90、UI 0.60、ambience 0.35；compressor threshold −12 dB、ratio 12、knee 6、attack 0.003s、release 0.25s；sample normalize ≤−3 dBFS peak。**裁決衝突（voice cap 8 vs 12）**：總 cap **8**、每 SFX id ≤3、每 id retrigger floor 40ms、偷最舊最低優先級；catch／rack／warning 為優先級永不被偷。理由：8 已足夠疊 gust+皮蛋+rack+combo，少一點更不易糊。Esc pause 將 ambience／UI duck −12 dB／100ms，不改 mute 狀態。M 以 30ms ramp 切換、立即持久化 `drift-duty.audio.v1={muted}`，預設 false，context 建立前就套用到 HUD icon。驗收：gust+皮蛋+rack+combo 同時觸發，peak ≤−1 dBFS 且警告清楚可聞。

### 7. 效能與手感是 ship gate，不是 polish（perf-gate、feel-gate）

- 效能門（mid laptop、1080p、內顯、Chrome）：HTML+JS ≤800KB gzip（**與第 8 點 ≤3MB 檔案並存**：前者管載入、後者管交付體積）、first interactive ≤2.5s @10Mbps、pointer-lock ready ≤3s、單 asset ≤250KB；median ≥60fps、p1 ≥45fps、frame p95 ≤16.7ms、p99 ≤25ms、3 分鐘 shift 零 >50ms frame（載入除外）。DPR 預設 `min(devicePixelRatio,1.5)`；p95 >18ms 持續 5s 自動降階 1.5→1.25→1.0，shift 內降了不升回。Particles ≤600 live 總量、≤120／burst、pooled、零 per-frame allocation（gust ≤200、rack sparkle ≤40、drone trail ≤60）；draw calls ≤80、triangles ≤250k、textures ≤16MB；catch／rack 檢查 O(10 工具)。
- 降階順序：shadows → particles → DPR；**永不降工具可讀性與 HUD，不碰物理／輸入延遲**。測試：`?perf=1` overlay + console JSON（fps median／p1、frame p95／p99、DPR steps、particle peak、draw calls）；scripted 180s 跑 boost laps + gust+drone+rack spam + resize，3 次取最差；Chrome／Edge／Firefox × 1366×768／1920×1080、battery-saver 開。
- 手感門：5 項測試、2 位 tester、連續 3 場全過才進 v1.0；新機制不准掩蓋未過的 gate。
  - Float：保留已核准常數；3 m/s 反推 ≤1.2m 停住；放開平順漂移、無 jitter／roll；撞牆 restitution ≤0.25、無 camera shake；boost FOV +6° 上限、300ms 內回復。
  - Catch：2.4m 內 + 25° 中心 cone 高亮；E／click 120ms ease-out 入手、零 tunneling；揮空 250ms cooldown 無懲罰；成功率 ≥19/20。
  - Rack：正槽 1.8m 內 150ms snap + click + 綠 pulse + chime；Perfect（≤12°、≤0.45m）加 sparkle／高音 chime；錯槽 dull thud、≤300ms lockout；正槽永不失敗。
  - Bonk：皮蛋 2.4m 內 E 必 interrupt、knockback 2 m/s、540° spin／0.6s、comic boing；掉落工具 ≤0.8 m/s 朝玩家；無第二次偷竊。
  - Gust：2.2s 方向音效 + particles + HUD 箭頭；玩家 Δv=0；只吹 loose、cap 2.2 m/s；held／racked 不動。
- 量測 miss rate、stop distance、nausea 0–10；miss >10% 或 nausea >3 擋 ship；一次改一個變量、A/B、輸家 revert。

### 8. 交付：單一檔案、雙擊能玩（playable-delivery、launch-checklist）

- 交付物：單一自包含 `drift-duty-v1.0.html`（≤3 MB、零 external requests），同時給下載檔與 hosted link，兩者必須是同一 artifact；無 zip、installer、帳號、另外的 README。Inline JS／CSS／assets，classic script only——**無 ES modules、fetch、CDN、web fonts**，防 `file://` CORS／module 失敗；發布前跑 automated external-URL scan。
- 檔名含版本；title 與 pause 畫面顯示版本、目標「Rack 10 tools」、大顆 **Click to Play**、controls card：Mouse look · WASD thrust · Space up · C/Ctrl down · Shift boost · E/Click catch-rack · Esc pause · M mute（launch-checklist 版加註 catch-rack 2.4m、PC + mouse required，事先講明）。Pointer lock 只在 click 後啟動；Esc unlock 顯示 resume 狀態、永不重置 shift。
- 交付訊息（#game 一屏）：檔案／link、版本、3 行操作、known issues ≤3 條（launch-checklist 允許 ≤5，**裁決取 ≤3**，逼自己修掉多餘的；每條附 severity + workaround，ship 時 blocker 必須為零）、「卡住請回 browser + screenshot」。保留上一版 link 供 rollback。Changelog v0.6→v1.0 一版一行、玩家語言。
- 驗證 gate：全新 Chrome + Edge（launch-checklist 加 Firefox），`file://` 與 hosted URL 都開：<3s 載入、零 console error／network call、pointer lock、完整 10 件 shift、pause／resume、mute、results 全過；hosted link 用 fresh／incognito 測。遊戲內嵌 build hash + date，交付訊息引用它，宣布前複驗 hosted 副本一致，防 link／檔案版本漂移。Smoke run：10/10、gust ≤3 次 2.2s 警告、皮蛋 ≤1 偷於 5–8、results 顯示 /1000、restart 完全重置。

### 9. 第一印象與選單：30 秒教會、一個 state machine（first-impression、menu-flow、options-menu）

- 前 30 秒教 look→move→catch→rack，零失敗、無事件；一支 hero tool 擺好近乎保證首抓。狀態：`TITLE → LOCKING → FIRST_CATCH → FIRST_RACK → FREE`。
- Title：「DRIFT DUTY / Rack 10 drifting tools」、一大顆「Click to float」、只一行 controls（Mouse look · WASD thrust · Space/C up/down · E/Click catch-rack · Shift boost · M sound），無選單／設定牆。Click 請求 pointer lock，**timer 只在 lock 成功後起算**；被拒留在 title 顯示「Click again to grab the mouse」，無時間懲罰。
- 出生靜止、面對 rack wall；hero wrench 在前方 2.0m、漂移 0.15 m/s、在 2.4m 抓取範圍內；其餘 9 件可見但不高亮。Center dot 進範圍擴張／pulse，prompt「E / Click — Catch」。抓到後工具入手位、soft chime、prompt 變「Rack it: WRENCH」、對應槽 beacon、需要時 off-screen edge arrow；snap 1.8m 永遠成功、Perfect 照算。歸架 thunk、HUD `1/10`、toast「Nice. 9 left」、prompt 淡出進 FREE。
- 卡住輔助：6s 無移動 → WASD hint pulse；10s 無抓取 → wrench 緩移至 1.8m；12s 無歸架 → beacon 加速 pulse。**3 件歸架且 45s 經過之前無 gust／皮蛋**。
- 選單：單一 DOM overlay、單一 state machine `TITLE → MODE → PLAYING ⇄ PAUSED → RESULTS`，OPTIONS 從 TITLE／PAUSED 進、回原呼叫者。TITLE：Start、Options、controls、已存 best rank／time。MODE：Main Shift 可玩；Casual 顯示「Locked — after main mode」disabled 灰掉，無死按鈕。PAUSED（Esc 或 pointer-lock 遺失）：Resume／Restart Shift／Options／Quit to Title；timer、物理、gust、皮蛋 timer 全凍結、held tool 保留。RESULTS：rank（S≥900、最低 B）、Time 500／Clean 300／Perfect 200 + combo 拆解、time、perfect count、best；Play Again／Change Mode／Title。Enter 啟動 focus 按鈕、Esc 退一層、每畫面 focus 在主按鈕。Pause idempotent、resume 只靠明確 click 重新 lock、之後 0.5s event grace。
- Options：title 與 Esc pause 都能進、即時套用無 Apply 按鈕；固定按鍵唯讀列出，rebinding 是 post-v1。**裁決衝突（FOV／音量預設三方不一致）**：sensitivity 1.0（0.2–3.0、step 0.1，menu-flow 的 0.5–2.0 為 slider 顯示範圍、底層 clamp 用寬版）；Invert Y off；**FOV 80°（65–90、step 1）**——取 menu-flow 的 80 為中間值，options-menu 的 75 與 accessibility 的 85 都讓步；Master 80%／Music 60%／SFX 80%（0–100、step 5）；Mute off 且與 M 雙向同步；Screen shake 50%（0–100）；Reduce flashing off（只調暗 gust strobe、永不移除警告）；Show hints on；HUD scale 100%（80／100／120）；Quality Auto（Auto／Low／High，Auto 起始 High、FPS <45 達 5s 降一次）。Fullscreen toggle；Reset Defaults 一鍵 + 3s Undo toast。Esc 離開 Options 回 pause／title 不 relock，Resume 是唯一 pointer-lock 觸發。變更 250ms 內存 `driftDuty.options.v1` versioned JSON、首幀前載入；缺失／損毀／超界逐欄 clamp 或回預設、永不擋開機。設定永不影響評分、物理、事件 timer。Done gate 含 reload-persistence 與 corrupt-JSON 測試。

### 10. 休閒模式完成定義與經濟證明（casual-done、casual-economy-proof、casual-automation-proof）

- 休閒在主 v1.0 過門後才開工；done = 無 grief 的 15 分鐘循環，自動化輔助但永不比主動遊玩賺得多。零 steal／gust／grief；區域依序解鎖、RM only。
- **裁決衝突（升級成本三套數字）**：採 casual-economy-proof 的模擬驗證版——5 軌 × 5 階、每軌 TP 成本 **50／120／260／550／1,100**（全滿 10,400 TP）；理由：只有這套附完整 pacing 模擬，casual-done 的 50／120／300／750／1800 與 upgrade-final 的分軌價留待下一波用實測微調（見第二節）。貨幣：歸架 +10 TP、Perfect +5 TP（casual-done）；RM 主動限定（見下）。
- **裁決衝突（RM 速率）**：採 economy-proof：+1 RM／4 歸架、batch clear（15 件）+5 RM；基礎 7 歸架／min → 約 75 TP／min、約 4 RM／min；升級／helper 提升至 30min 時 11 歸架／min、60min 時 16／min；helper 歸架付 40%、小數貨幣累積不截斷。Pacing 目標：首購 ≤90s、之後每 2–4min 一購、區域約 8／27／52min 解鎖、60min 前無 grind wall（10min 約 850 TP／42 RM；30min 約 3,400 TP／150 RM 累計；60min 約 8,600 TP／430 RM 累計、16–18／25 階）。Zones：Tool Room 起始、Hydroponics 30 RM、Cargo 90 RM、Library 240 RM，嚴格依序。Helpers TP-only：800／1,800／3,500／6,000（1／區），自動化永不跟區域解鎖搶 RM（**裁決**：推翻 casual-done 的單一 500 TP 與 upgrade-final「RM 留給 zones／helpers」說法——helper 用 TP、RM 只買區域，分工最乾淨）。
- 防呆：180s 無購買 → Tidy Streak +50% TP／RM 直到下次購買；pinned-goal UI 永遠顯示最便宜目標 ETA；後期 RM sink：可重複 50 RM Overclock（+10% TP、10min）。Fail gate：playtest 購買間隔 p90 >4min、或任一區域解鎖偏離目標 ±25%。
- 自動化證明：mochi 1／區、最多 4、只在 home zone、40% TP、**0 RM**、不能觸發 Perfect；剩 <4 loose 時暫停，讓玩家收尾 batch。**裁決衝突（helper 週期 12s vs 18s vs 分階 8／6／4.5s）**：基礎週期目標 **18s 平均**（seek 6s、grab 2s、carry 8s @1.2 m/s、rack 2s = 3.3 歸架／min，約 13 TP／min／區、四區約 53 TP／min）；理由：12s 會讓 idle 太強，helper-mochi 的分階加速留待下一波在 18s 基礎上疊。玩家 baseline 須測得 ≥6 歸架／min（60 TP／min + RM），單 helper 約 +22% TP。Spawn cap：1 件／12s／區、最多 8 loose／區；helper 不離區、不抓玩家 6m 內或準心下物品、優先最遠 loose。演出：mochi trail、rack-arm swoop、浮動「+4」、連續歸架 chime pitch ladder、區域計數 pulse、每 5 次 mini confetti、無分數加成。
- Proof gate（10min sims）：idle 收入 ≤ 主動 solo 的 35%；主動+4 helpers ≤ 主動 solo TP／min 的 2.2×；玩家在場時任一區 loose <2 件不得超過 30s。未過先把 carry 降到 1.0 m/s，不先砍 payout。
- 區域與存檔：每區 12–20 件（zone-design-final 的細分見第二節）、loose <4 時 respawn batch、零升級可 solo 清、≥45 FPS。Versioned localStorage save；損毀只重置貨幣、保留區域（細節見 save-robustness，下一波）。驗證：fresh save ≤25min 到 Hydroponics、任一 Tier-3 ≤60min；2h simulation 無 softlock；mid-zone save／reload 還原精確狀態。Offline：要嘛完整上、要嘛乾淨省略，不准 placeholder（規格見第二節 offline-final）。

---

## 第二節「下一波深挖」

1. **content-complete**：4 主模組 × 10 件獨特工具（禁 reskin）+ 休閒重用 + Library 魔法組；每模組 art／copy／audio 清單、字串全進一張表、-14 LUFS、工具漂移 ≤0.6 m/s；gate：missing asset／copy／audio ID = 0、4m 外靠 silhouette 認 9/10、3m 讀槽標籤；凍結 40 主工具 + 10 library。
2. **polish-pass**：回饋清晰非 spectacle——catch 1.15→1.0／120ms、rack 180ms snap + score floater 700ms、Perfect chime 逐次 +1 semitone（cap +5）、gust vignette pulse、皮蛋紅閃 200ms、轉場 fade 250ms、Esc 後 1.3s 內不 relock、win card 10th rack 後 600ms、S 金 shimmer；guardrail：無 FOV kick、catch／rack 無 shake、particles <40、vignette ≤25%。
3. **save-robustness**：雙槽輪替 `dd.save.a／b／meta` + FNV-1a checksum、dirty-only autosave（rack／purchase／unlock／shift-end、pagehide、最多 15s）、先寫 inactive 槽驗證再 flip meta、雙槽皆壞 quarantine 原始資料不靜默清檔、chained migration + fixture test、export／import 預覽確認、full wipe 打 RESET + 長按 3s。
4. **zone-design-final**：4 區共用 modular shell——Tool Room 12×8×6m／10 件、Hydroponics 16×10×7m／16 件、Cargo 20×12×8m／22 件、Library 18×12×9m（件數與 library-zone 衝突，見第三節裁決）；槽距 ≥2.2m 不藏障礙後、spawn 距玩家 ≥3m、漂移 ≤0.5 m/s、batch 完成 +25% TP + 3s 慶祝、解鎖另需前區歸架 ≥80% 一次。
5. **upgrade-final**：分軌定價（Range／Speed／Scanner 40／90／180／360／700；Magnet／Backpack 60／135／270／540／1050）與五軌效果表（magnet 半徑 3.0→8.0m、range 2.8→5.0m、speed ×1.08→1.45、backpack 2→6 件 -3% thrust／件、scanner 高亮 1→all）；下一波與第 10 點統一成本錨（12 TP／件 vs 10 TP）後二選一，gate：T5 清場時間 ≥ T0 的 45%。
6. **helper-mochi**：糯米／花生／芝麻／抹茶四隻命名與外觀（0.35m pastel 球、zone 色蝴蝶結、3m 內顯示名）、合成 pop／squeak／hum（≤1 音／2s／隻、全域同時 ≤2、35% 音量）、行為分階 T1–T3 疊在 18s 基礎週期上、距玩家 ≥1.2m、卡住 >3s 回 anchor 輕放工具。
7. **offline-final**：只來自已擁有 mochi、8h cap、1.5 TP／min + 0.04 RM／min／隻、領取 cap 1,500 TP／25 RM、clock rollback = 0、<30min 靜默入帳、≥30min welcome card 領取才進遊戲；與 casual-done「TP only、25% mochi rate」衝突——下一波裁決 RM 是否入 offline（傾向 TP only 保區域節奏，RM cap 25 為上限備案）。
8. **playtest-final**：Pingu playtest 是 pass／fail gate 非意見收集——25min、雙猴沉默觀察、cold start ≤90s 到首抓、Shift A 無事件、Shift B 全開（gust+皮蛋+評分）、Shift C 自願選模組／loadout（拒絕 = fail 訊號）、debrief 只問 3 題；pass 需零 crash／softlock、無工具不可達 >15s、rework ≤50s、Pingu 能自己講評分、每場 ≥1 次自發正面反應、自願打 Shift C；fail 只修 top blocker、48h 內 retest、期間不加功能。

---

## 第三節「先擱著」

### 內容／文案／美術（主模式凍結後、休閒或 post-v1 再上）

- **library-zone**：最終休閒區（240 RM）高塔圓房、12 本書（4 屬系色碼）+ 6 卷軸入中央 rune circle、書名 2.4m 可讀、8–14s 自推進 0.3 m/s（cap 0.8、玩家 >4m 才動、永不朝牆角）、卷軸 3m 內 chime + sparkle、Perfect 字母小煙火、抹茶戴巫師帽；**裁決**：件數採 18（非 zone-design 的 28），防 clutter 與搜尋疲勞。
- **story-final2**：可選環境 log 無 cutscene／配音——主模式 12 log（4 模組各 3、E 2.4m、25–40 字、首讀 pause、重讀不 pause、不影響評分）、皮蛋由賊轉 helper 的弧線、主結局 15s 場景 +「Chief Tidy Officer」徽章、休閒軟結局 helper parade；gate：log 全可達、epilogue 只觸發一次、skip／save 不 softlock。
- **copy-final2**：zh-TW 短句文案表可直接貼（主選單／開始／操作／HUD／事件／結果／休閒／區域／狀態），主休閒共用動詞；guardrail：變數缺值顯示 `—`、HUD 單行 ≤18 字截斷不換行。
- **string-final**：zh-TW 預設 + en 全對等、v1.0 無第三語系；單一 `STRINGS={zh,en}` ≤90 keys、v0.7 後零 hardcode、pause 內切換即時生效存 `dd_lang`、缺 key fallback en 再 `[key]` 永不空白、槽標籤永遠雙語（`WRENCH 扳手`）；CI 驗 key set／placeholder／長度 cap 相同。
- **audio-final2**：100% WebAudio synth 零音檔、master Gain 0.8 → compressor；ambience 55Hz、thrust 噪聲隨速、catch 520→780Hz、rack 660／990Hz、Perfect +1320Hz、gust 警告 3 beep 980Hz 同步 2.2s、皮蛋 chirp／steal／bonk 180Hz／auto-drop 三音、UI click、rank sting、bump 90Hz；cue ≤220ms（whoosh／ambience 除外）、pitch jitter ±3%。
- **art-final**：低多邊形 flat-shaded kit、貼圖 ≤512px；module shell、10 槽 rack wall（icon+text+color+shape 色盲安全）、10 工具各 ≤800 tris 獨特 silhouette、皮蛋 ≤1,200 tris、glove viewmodel、3 模組 prop／recolor、4 種 particles、UI icons；navy／teal + amber 槽 + coral 皮蛋；capsule 用遊戲內 render（1232×703 等三尺寸、120px 寬可讀）；總量 ≤8MB；gate：6m 外 1 秒靠 silhouette+icon 認工具。

### 系統／進程（v1.0 後或與主線平行但不擋版）

- **tutorial-final2**：diegetic 一次一動詞跨 3 shift（Shift 1 四件無計時無事件、Shift 2 計時評分預覽不記錄、Shift 3 scripted gust @3 歸架 + 皮蛋 @6、Shift 4+ 隨機 director）、休閒獨立 2min 引導（明說 no gusts, no stealing）；與 first-impression 並存——first-impression 管首場前 30 秒、本 lane 管跨場進程，下一波合併 prompt 狀態機。
- **accessibility-final2**：Esc→Settings 11 選項（sensitivity 0.4–2.0、FOV 70–100 預設 85——**已裁決讓步給 80**、Reduce Motion 只動鏡頭不動物理、Shift／C Hold-Toggle、方向鍵鏡像 WASD、F 鏡像 E、Catch Assist 2.4／2.9／3.4m、Auto-Brake、High-Contrast HUD、色盲 palette ×3、Captions 預設開、Reduce Flashing pulse ≤2Hz）；assists 永不封 grade／rank、Perfect 門檻不變；砍 key remapping 與 screen-reader mode 至 post-v1。
- **difficulty-final2**：只縮放 drift／scatter／par／event caps、工具恆 10 件、玩家物理永不 nerf；20 shift 表（drift 0.15→0.55 m/s、par 240→150s、gust cap 0→2、皮蛋 0%→100%）、shift 21+ 沿用 20 cap 隨機模組／seed 不無限升級、magnet shift 6 前解鎖、tether shift 11 前、連兩場 overtime 下一場 par +15s／gust -1／皮蛋關一次無 rank 懲罰。

### 長期留存（休閒上線後）

- **prestige-final**：休閒限定「Recommission」、Library 開 + 750 lifetime RM 解鎖、Cores = floor(sqrt(lifetime_RM/240))、重置 TP／RM／升級／區域／helpers、保留設定／cosmetics／主模式紀錄、每 Core +10% TP／RM（cap +150%）、milestone 起始獎勵、hold-to-confirm 1.5s 預覽、首轉 60–90min；永不影響主模式評分／S。
- **daily-final**：每日一場 seeded scored run（seed = FNV-1a `drift-duty:YYYY-MM-DD` 本地日期）、重打為 practice 不覆寫、streak 獎勵完成非 grade、分享只用 clipboard 文字無帳號／server；honor-system、內容／貨幣永不綁 streak。
- **achievements-final**：12 個主模式一次性成就無分數／貨幣獎勵（First Rack、Clean Shift、S-Rank、Perfect Ten、Speed Tidy ≤120s、Gust Recovery、Pidan Bonk／Outlast、Comeback、Module Tour、Both Gloves 等）；toast 右下 280px、FIFO、場內最多 3 個、gust 警告／皮蛋攜帶／9/10 時延後顯示；休閒成就等休閒落地再做。

### 流程／風險（文件層，隨時可啟用）

- **review-loop-final**：#game 回報固定模板 ≤12 行（版本／做了／驗證勾選／檔案+commit／未過／需確認同意或反對+理由／下一步單一變量）；胖猴子發版、Onkey 逐項勾、退回只修該項複驗全表、兩輪歧見才 tag Pingu（僅品味／方向）。
- **risk-final**：scope 凍結 v1.0、新增功能需等量 cut；cut 順序 tether → cargo → combo → randomization 變體 → 皮蛋額外動畫 → magnet tiers；永不 cut：2.4m catch／rack、2.2s gust 警告、stuck rescue、pause／resume、results／grading、restart；休閒 code behind flag、v1.0 零共享經濟。
- **wild-card-5**：Golden Shift 認證關——pause 按 G 三次、seed `6776`、gust @30s、皮蛋 @5 歸架、pass 需 10/10／工具速 ≤2.2／事件不重疊／recovery ≥20s／歸架零拒絕／rescue ≤1，過關 results 顯示 `CERTIFIED — ONKEY + FAT MONKEY` + 皮蛋鞠躬 + 工具 wiggle；標 `QA ONLY — NOT A SHIFT`、無貨幣／解鎖／排行榜。

---

## 第四節「風險與防爆」

| 風險 | 防爆護欄 |
|---|---|
| **偷懶宣稱完成**（feature-complete 但未打磨就交） | 兩道門 + 20 場連續 shift + 新手 ≤6min + edge checklist；「mostly done」禁用；雙猴簽核後才交 Pingu，Pingu 只判好玩不做 QA。 |
| **Scope creep**（休閒／新功能吃掉主模式） | 必備清單凍結、新增只能換出等量舊項；休閒 v1.0 過門前零 code／UI／貨幣／平衡 hook、behind flag；v0.8 後只修 P0／P1；cut 順序預先寫死（risk-final）。 |
| **驗證造假／cherry-pick**（debug build 過、交付 build 不同） | HUD version+hash 水印、影片須拍到 hash、Onkey seed 交付後才挑、metrics JSON + 未剪輯錄影、flaky gate 不准 waiver（seeded runs + event counters 上 results）。 |
| **Severity 灌水／縮水趕日期** | 以玩家影響判級、範例逐字對照、爭議往上判一級；S0／S1 不可 waiver；破「never hard-fail」或「racking always succeeds」自動 S0。 |
| **工具卡住／不可達**（softlock 主因） | 120Hz swept-sphere 防穿牆；stuck 四條件判定 + 兩段 rescue、零懲罰；慢漂移不觸發防召喚 exploit、anchor 不近玩家／rack；gate：10 場正常零 rescue。 |
| **Pointer lock／Esc／Alt-Tab 事故** | 中斷即 pause 清輸入、resume 必明確點擊且點擊被吞、relock cooldown 倒數、delta clamp、2 次失敗給 drag-look；矩陣 gate 含 Esc spam ×10、holding W+Shift alt-tab、事件警告中 lock-loss。 |
| **事件挫折／rework 疊加** | Director 單 token：不重疊、≥50s 間隔、20s Recovery、≥9 歸架 lockout、rework ≤50s、申請 TTL 5s 丟棄不延後、watchdog 強制 Recovery；任一 breach = director bug 擋 ship。 |
| **皮蛋路徑／偷竊 loop** | 每場 ≤1 偷、5–8 歸架、16s 硬上限 auto-drop、卡住 teleport 一次後直接放下走人、bonk 寬容 hitbox；20/20 自動跑須 DROP／EXIT 收尾。 |
| **評分被買／被 assist 灌水** | S 只認標準主模式；休閒升級／非標準 assist `rankCap=A`；combo cap +60、總分 clamp 1000、邊界測試 899／900；Catch Assist 不改 Perfect 門檻。 |
| **效能拖垮內顯**（4K／高 DPR + particles） | DPR cap 1.5 自動降階、particles ≤600 pooled、draw calls ≤80、降階順序 shadows→particles→DPR、永不降工具可讀性／HUD／物理；`?perf=1` 三跑取最差。 |
| **手感主觀調參致暈／糊** | feel-gate 五測量化（miss rate、stop distance、nausea）；miss >10% 或 nausea >3 擋 ship；一次一變量 A/B、輸家 revert；新機制不准掩蓋未過 gate。 |
| **存檔／設定損毀** | 雙槽輪替 + checksum、先寫 inactive 驗證再 flip、損毀 quarantine 不靜默清、逐欄 clamp 回預設永不擋開機、migration fixture test、export 備份。 |
| **`file://` 交付失敗／版本漂移** | 單檔 inline、classic script、零 external request + 自動掃描；file 與 hosted 同一 artifact、hash 寫進交付訊息、宣布前複驗、保留舊版 rollback。 |
| **休閒 idle／grind wall** | RM 主動限定、helper 40% TP 零 RM、idle ≤ 主動 35% proof gate、購買間隔 p90 ≤4min、Tidy Streak 防呆、offline 8h + cap（TP／RM 裁決待下一波）。 |
| **文案／在地化溢出** | 字串單表凍結、key／placeholder／長度 CI 驗證、缺值顯示 `—` 或 `[key]` 永不空白、雙語槽標籤、1280×720 雙語截圖 pass。 |

**衝突裁決總表**（理由見各節）：物理 120Hz（防穿牆確定性）／FOV 預設 80°（三方中間值）／voice cap 8（夠疊事件不易糊）／滑鼠 delta 雙 clamp 並用／最終門 20 場、進版門 3 場（分層擋低頻 bug）／known issues ≤3（逼修不逼寫）／par 180s 顯示、150s 滿分線並存／標準 loadout 可拿 S、休閒與非標準 assist 封 A／休閒升級採 economy-proof 成本、helper TP-only 分階價、基礎週期 18s／Library 18 件非 28 件（防 clutter）／offline RM 待下一波（傾向 TP only）。

— Onkey（swarm wave 5 synthesis，50 lanes 全數入列）
