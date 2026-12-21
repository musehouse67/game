# Drift Duty Swarm Wave 6 規格彙整

> 生產規格包，不是設計辯論。fat monkey 照第一節做；衝突已裁決，理由附在該條後半句。鎖定前提不變：第一人稱 3D 零重力收納、PC 瀏覽器、10 件工具、pointer lock、WASD 推進、Space 上升、C/Ctrl 下降、Shift 加速、E/左鍵抓放、Esc 暫停、M 靜音、HUD 5 元素＋中心點、漂浮手感已核准不亂改。建置順序 v0.6 陣風＋導演 → v0.7 評分 → v0.8 隨機化 → v0.9 皮蛋 → v1.0 模組＋裝備（Ship-done）→ v1.1 休閒模式（Project-done，永不擋主模式）。

## 第一節「直接照做」

### 1. 單一常數檔＋物理（constants-file、physics-constants、balance-table-final）
- 一個凍結的 `CONFIG` 為唯一真相，禁止散落 magic number；開機 assert：`timeMax+cleanMax+perfectMax=1000`、`S=900`、`interact.rangeM===pidan.bonkRangeM`。休閒數值先以 `casual.enabled=false` 睡著。
- 物理：自製球體碰撞、固定 120Hz semi-implicit Euler＋render 插值，`dt=1/120`、`maxFrame=0.10`、每幀最多 12 步、超額丟棄（慢動作不螺旋）。玩家半徑 0.35m、推力 6.0、加速推力 9.5、速度上限 3.2／加速 5.0 m/s、drag 0.14／加速 0.08、牆面 restitution 0.15。工具半徑 0.12–0.22m、出生速度 0.15–0.45 m/s、旋轉 0.20–0.80 rad/s、drag 0.015、**速度硬上限 2.2 m/s**、旋轉上限 2.5 rad/s、牆面 restitution 0.45、工具互撞 0.35。所有衝量（陣風/磁力/碰撞）之後再 clamp 一次。
- 互動統一：抓取 2.4m、歸位 snap 1.8m、敲皮蛋 2.4m、抓取錐角 35°；**歸位必定成功、永不拒絕、永不 hard-fail**，逾時只封頂評級。手持工具為 kinematic，釋放速度＝玩家速度×0.35，丟擲不是機制。
- 卡住救援：鬆散工具速度 <0.03 m/s 持續 4s 且不在可抓範圍 → 以 0.35 m/s 朝房間中心輕推，無懲罰。裁決：採 physics-constants 的 4s/0.35，捨 balance-table 的 6s/0.4，因為救援越早越少挫折且不影響評分。

### 2. 事件導演＋通風陣風 v0.6（tickets-v06、director-statemachine、qa-v06）
- 導演單一 token，狀態 `GRACE→CALM→WARNING→ACTIVE→RECOVERY→CALM`，另有終端 `ENDGAME`（已歸位 ≥9）與 `SHIFT_END`。事件永不重疊；第二個請求直接丟棄不排隊；WARNING 間隔 ≥50s；ACTIVE 結束後保證 20s Recovery；9/10 後不開新事件（進行中的皮蛋照常收尾）；暫停凍結所有計時（用 game dt，不用 wall clock）；watchdog：ACTIVE >20s 強制結束並 log bug。
- 首事件最早 35s 且已歸位 ≥1（裁決：採 tickets-v06/v0.8 的 35s，捨 director 的 30s 與 difficulty 的 45s，因為 35s 與隨機化預滾窗口一致）。下一個事件在 CALM 時以種子滾 `+0–15s` jitter，只能延後不能突破 50s/20s 地板。**皮蛋優先於陣風**，因為皮蛋 5–8 件窗口會關閉、陣風可延後。
- 重工預算固定扣點：陣風 10s、皮蛋 20s、每班上限 50s（3 陣風＋1 皮蛋＝50 剛好滿）。裁決：採固定扣點，捨「鬆散工具數×4s」，因為固定值可預測、可 assert。WARNING 開始扣點，ACTIVE 前取消則退還。
- 陣風：預警 2.2s（嘶聲＋方向氣流紋＋HUD toast 方向箭頭，靜音時純視覺也讀得懂；方向在預警開始就定死）；衝量 0.8–1.4 m/s 依距通風口距離縮放、每件工具 ≤15° 擴散、只作用鬆散工具；**手持/已歸位工具與玩家速度變化精確為 0**；工具速度 clamp 2.2 m/s；每班最多 3 次；觸發條件：已歸位 2–8、鬆散工具 ≥2、預算足夠，WARNING 開始時重新檢查資格；ACTIVE 粒子 ≤1.5s，toast 自動清除，不新增常駐 HUD。Debug：`G` 強制陣風、`Shift+G` 在 9 件時強制（必須 no-op），overlay 顯示導演狀態/計時/次數/預算。
- QA 門檻：qa-v06 的 G01–G15 全過；G01（預警 2.2±0.1s）與 G03（玩家 Δv=0）是 S0 阻擋項，預警 <2.1s 或玩家被推就不出貨。若實測重工 >30s/班，先把 impulseMax 降到 1.0，不要砍預警時間。

### 3. 評分與結算 v0.7（tickets-v07、grading-formulas、combo-formulas、qa-v07、copy-ranks）
- 總分 `min(1000, Time+Clean+Perfect+Combo)`，滿分品牌是 1000，結算明細顯示未封頂的各行（裁決：採 regression-30「combo 在 1000 內」，捨 grading-formulas 的 1060 總分，因為玩家心智模型是 /1000）。
- Time /500：par 180s；`t<=180 → 500`，之後 `max(0, 500-2*(ceil(t)-180))`，430s 歸零。計時從第一次推進開始、10/10 歸位確認結束，暫停凍結。裁決：採 qa-v07 的簡單線性，捨 balance 的分段與 grading 的 120s 全滿，因為簡單公式可重現、可邊界測試，且 180s par 是已鎖定值。
- Clean /300：起點 300、下限 0。工具撞牆 ≥1.5 m/s −20、1.0–1.49 −10（同工具 1s 冷卻）；玩家硬撞 ≥2.5 m/s −10；皮蛋完成偷竊 −30（每班最多一次）。陣風造成的撞擊在陣風後 3s 內豁免。裁決：採 tickets-v07 的分級扣分＋下限 0，捨 balance 的下限 150 與「陣風位移 −25」，因為陣風不是玩家錯、不該雙重懲罰。
- Perfect /200：歸位按下瞬間、snap 前量測工具軸與格位軸夾角 θ 與中心距 d。Perfect：θ≤12° 且 d≤0.45m＝20；Good：θ≤25° 且 d≤0.90m＝10；其餘 0，照樣歸位。邊界含等號，epsilon 1e-4。裁決：Good 採 25°/0.90m（tickets-v07 與 qa-v07 的交集），捨 constants 的 30° 與 grading 的 1.0m，因為太寬會讓 Perfect 失去鑑別度。
- Combo 上限 +60：連續 Perfect 連擊，第二件起每件 +10，Good 保持連擊不加分，0 分歸位重置。10 件全 Perfect＝200+60。裁決：採 Perfect 連擊制，捨 combo-formulas 的 15 秒時間窗制，因為連擊制不懲罰被事件打斷、且與 Perfect 教學一致；其「事件凍結」概念保留給未來。
- 評級：S≥900、A≥800、其餘 B（完成即最低 B，無 C/D）。裁決：A 門檻 800，捨 copy-ranks 的 750 與 grading 的 700，因為 800 在 tickets/qa/balance 三處一致。逾時封頂：>240s 最高 A、>360s 最高 B，分數數學不變。裝備不封頂評級（裁決：捨 grading-formulas 的 assisted 上限 A，因為 Wave 鎖定是「裝備有上限、S 靠技術」，不是「裝備禁用 S」），但 S 必須在無裝備下可達（見第 8 條）。
- 即時回饋：不顯示即時總分；歸位閃 `PERFECT +20`/`GOOD +10`/`RACKED`，連擊 ≥2 顯示 `COMBO x{n}`，扣分顯示小字 `−10 IMPACT`。結算：10/10 後 0.8s 沉澱，面板顯示大字評級＋稱號＋隨機勝利台詞（copy-ranks：S「太空收納之神」/A「無重力整理師」/B「漂浮收納員」，各 4 句不連續重複）、Time/Clean/Perfect/Combo 條、耗時、Perfect x/10、log 前三大扣分、seed＋模組；按鈕 Next Shift（Enter）/Replay（R）/Menu（Esc）。範例：165s、Clean 270、7 Perfect＋2 Good、combo 40 → 500+270+160+40＝970＝S。qa-v07 的 15 個邊界案例（12.00°/0.45m、900 精確、clean/time 下限、陣風豁免）做成 CI golden tests。

### 4. 班次隨機化 v0.8（tickets-v08）
- 每班一個顯示出來的 seed（mulberry32，uint32），控制工具出生、格位順序、陣風預滾；工具名單、par 180s、難度固定，評分才可重現。`?seed=N` 供 QA；班次生成禁用 `Math.random()`。
- 出生採樣：距牆/格位內縮 0.6m、距玩家 ≥2.5m、工具間距 ≥1.2m、距架子 ≥1.0m、最多試 200 次後用 jittered fallback grid；速度 0.15–0.45 m/s、角速度 0.10–0.35 rad/s、姿態均勻隨機。
- 格位 Fisher–Yates 洗牌，標籤/發光跟著工具走；與上一班至少 6 格不同，最多重抽 5 次。
- 陣風預滾：次數權重 {1:0.20, 2:0.50, 3:0.30}，首陣風最早 35–55s、間隔 50–70s；導演仍強制不重疊/≥50s/20s Recovery/9–10 無事件/只吹鬆散，導演可取消預滾的陣風、永不新增。班前卡顯示 seed＋預報（1=Calm、2=Breezy、3=Gusty）；`R` 在第一次抓取前可重滾 seed；結算可 Restart same seed＋Copy seed。
- 防刷：手動輸入的 seed 是 Practice，評級封頂 899（A）並標 `PRACTICE SEED`；隨機發的 seed 可拿 S。Headless 測 100 個 seed 全過不變量（距離、格位唯一、陣風界限、同 seed 可重現），不過的 seed 在班前卡顯示前就丟棄重滾。

### 5. 皮蛋 v0.9（tickets-v09、pidan-statemachine、qa-v09、copy-pidan）
- 常數：已歸位 5–8 才出現、每班最多偷 1 件、永不偷最後 2 件、預警 2.0s（啾聲＋HUD）、抓取附著 0.6s、逃跑 1.6 m/s（低於加速、高於巡航）、轉向 120°/s、敲擊範圍 2.4m、自動放下 16.0s、放下朝玩家 ≤0.8 m/s、離場 3.0s、半徑 0.28m、攜帶偏移 0.45m。裁決：預警/抓取採 tickets-v09 的 2.0/0.6，捨 pidan-statemachine 的 1.5/0.8，因為 2.0s 與陣風 2.2s 讀感一致。
- 狀態機 `IDLE→WARN→DIVE→GRAB→FLEE→DROP→EXIT`；向導演要 token 的條件：已歸位 5–8、未偷過、無事件進行、距上事件 ≥50s；拿到 token 立刻記 `steals=1`，預警期被中斷也不重試。目標只挑已歸位工具；抓取完成後工具轉鬆散攜帶、格位熄燈、已歸位 −1、該工具 Perfect/Clean 作廢（重歸位可再賺、不雙算）；HUD 顯示偷竊訊息＋圖示脈衝，不新增常駐元素。
- 逃跑 AI：路點環距牆/架 ≥2.5m，每 2.5s 從 3 個隨機點挑離玩家最遠的；不穿架子幾何，球體碰撞滑動；工具剛性攜帶不旋轉。敲擊：E/左鍵在 2.4m 內且中心點對準皮蛋（優先於抓/放）→ 工具朝玩家 ≤0.8 m/s 掉落、皮蛋暈眩旋轉 1.0s、離場。16s 到期自動放下（無暈眩）；工具距玩家 >6m 時以 0.8 m/s 朝玩家漂移直到被抓或撞牆。最壞重工約 25s，在 50s 預算內。
- 台詞 copy-pidan：30 句繁中（偷 8/追 8/被敲 7/放下 7），底部字幕 2.2s、優先序被敲/放下＞偷＞追、追擊台詞偷後 5s 起每 ≥5s 一句最多 2 句、同觸發不重複上一句、靜音只關聲音不關字幕。語氣皮但不嘲諷。休閒模式皮蛋永不偷竊（助手版另案）。
- QA：qa-v09 P01–P15 全過（5 件前不出現、9 件不出現、不重疊、2.4m 敲得到 2.41m 敲不到、16.0±0.1s 自動放下、暫停凍結）；debug 每秒 assert `tools_total==10`，被偷工具卡住/出界用救援送回中心、無懲罰。

### 6. HUD／格位／選單／操作卡（hud-spec-final、slot-spec-final、menu-spec-final、controls-card）
- HUD 恰好 5 個常駐元素：中心準星（4px 點＋14px 環；可抓 ≤2.4m 環擴大變青、可歸位 ≤1.8m 變方括號、Perfect 窗口變金且內點填滿，顏色永遠配形狀變化）、左上已歸位 `RACKED 4/10`＋10 刻度（9/10 顯示 `LAST ONE`）、頂中計時（par 後琥珀色 `OVERTIME +0:12`，不閃爍，封頂說明只在結算）、左下手持狀態（空手 55% 透明／手持圖示＋名稱，裝備圖示只出現在這裡）、準星下 +36px 情境提示（`[E] Catch/Rack/Bonk`，無動作時隱藏）。提示目標＝2.4m 內、視角中心 30° 內最近者，同距比角度；0.15m 遲滯＋80ms 去抖，鎖定後到 2.55m 才放開，防邊界閃爍。
- 暫態覆蓋：陣風警告條 2.2s 線性排空＋方向箭頭、皮蛋警報 2.5s＋追擊邊緣箭頭、歸位 toast 1.2s（佇列最多 1）、暫停/開始卡。HUD 不擋畫面中央 40%（準星/提示除外），面板 `pointer-events:none`（暫停/開始除外）。
- 格位：0.62×0.62×0.14m 凹槽、45° 倒角框、深色背板 `#1B2430`、工具剪影貼花 ≤0.40m、上方標籤（字高 0.09m）、下方形狀碼圖示（5 形狀×實心/描邊＝10 碼）、4 個角 tick 承載狀態。狀態色：idle 青 `#35C4DC` 0.55、match 琥珀 `#FFB52E` 1.2 脈衝 1.6Hz＋35% 透明幽靈預覽、near-snap 1.8 脈衝 3Hz、perfect 窗口綠 `#3DDB7A` 2.2＋`PERFECT?` 標籤＋tick 成環、racked 綠 0.8＋勾、被偷重開洋紅 `#E84FD8` 閃 3 下、拿錯工具靠近灰色輕搖（不紅、不拒絕音）。同時只有手持工具的格位脈衝；不透牆渲染；標籤 14m 可讀、14–20m 淡出；reduced-flash 時脈衝改透明度正弦、emissive 上限 1.0。狀態永遠靠形狀＋圖示＋標籤冗餘編碼，不靠顏色單獨。
- 選單：DOM overlay 五畫面 `TITLE/BRIEFING/HOW_TO/PLAYING/PAUSED/RESULTS`，pointer lock 只在 PLAYING。TITLE 選模組/裝備（鎖定灰顯不可點、跳過鍵盤焦點）、BRIEFING 顯示模組＋事件圖示、點擊才請求 lock 且計時在 lock 成功後開始、PAUSED 全凍結（Resume 必須點擊，瀏覽器要求手勢）、RESULTS 四按鈕。Esc/pointer-lock 遺失走單一 handler 進 PAUSED（去抖 250ms）；Space 永不啟動選單按鈕；Restart/Quit 兩段確認 3s；按鈕 ≥160×44px、3px 焦點框；持久化 `dd_module/dd_loadout/dd_sound/dd_sens`（0.5–2.0 預設 1.0）。v1.0 不出現休閒按鈕、不預告。
- 操作卡：開始/暫停共用一張卡（zh-TW 預設、en 字串備好），列滑鼠/WASD/Space/C·Ctrl/Shift/E·左鍵/Esc/M；遊戲中縮成左下 mini-hint，第一次歸位後降透明、3 件後隱藏、事件結束後重現 5s。關鍵護欄：Esc 在 pointer lock 下被瀏覽器保留，**用 `pointerlockchange` 退出當暫停觸發，永不監聽 Esc 鍵**；C 列為主要下降鍵，Space/Ctrl `preventDefault`。

### 7. 字串／文案／音效（strings-zhtw、strings-en、copy-shifts、audio-recipes）
- 所有玩家可見文字走單一字串表，鍵名英文 snake_case、插值 `{n}/{time}/{tool}`，程式碼禁止硬寫中文或拼接句子。zh-TW 為預設、en 為 fallback；CI parity test：兩表鍵集合必須 1:1，缺鍵顯示 en、永不空白/鍵名。工具/模組名只定義一次，格位標籤與 prompt 共用。事件字串時長：warning 2.2s、偷/被敲 2.5s、overtime 常駐小字。HUD 字串渲染 ≤28 字元、prompt ≤40、繁中 prompt ≤14 字；固定寬度＋ellipsis 防撐爆。皮蛋英文保留 Pidan。
- 班名/分享 copy-shifts：20 個班名依台北日期每日輪替（`Intl.DateTimeFormat('en-CA',{timeZone:'Asia/Taipei'})`，20 天不重複，非每日局隨機不連續重複）；結算「複製分享文案」依亮點選版（皮蛋追回＞S＞陣風≥2＞休閒＞一般），clipboard 失敗 fallback textarea，成功 toast，全文 ≤140 字、不含玩家名/seed。班名純風味，永不作機制訊號。
- 音效全程序合成、零素材：單一 AudioContext（首次 pointer-lock/點擊建立），主鏈 `master 0.8 → compressor(-18, ratio 8) → destination`，M 切換 0/0.8 並持久化 `dd_muted`，共用 1s 白噪聲 buffer，voice 上限 8、同事件節流 60ms（撞擊 120ms）、隨機 detune ±15 cents（UI/評分除外）。配方照 audio-recipes 表：抓取 sine 520→780、歸位 660→990＋高通 click、Perfect 疊 1320/1760、拒絕方波 180→140 低通、撞擊噪聲低通＋sine 90→60（增益依撞擊速度 clamp 0.04–0.16）、推進 puff、加速 loop bandpass 400→900 增益 0.05、陣風預警 triangle 740 雙脈衝＋噪聲 swell 2.2s、陣風吹 bandpass 900→400、皮蛋啾 1180→1560→1180、追擊 980 脈衝/0.8s 距離衰減、敲擊 sine 300→120＋上揚啾、自動放下 700→500、磁力 loop 鋸齒 110→165 低通、掃描 ping 1568、UI click/hover、暫停/恢復、完成琶音 523/659/784/1046（S 級加 1318/1568＋sparkle）。世界音效用 StereoPanner（clamp ±0.7），玩家/UI 音置中；無環境嗡鳴、無工具接近 loop。每 voice 增益 ≤0.22、loop ≤0.05，100% 音量疊加速＋陣風＋歸位不削波。

### 8. 模組＋裝備 v1.0（tickets-v10、tool-roster-final、magnet-formulas、tether-formulas）
- 模組註冊表 `MODULES={id,name,parSec,bounds,toolSet[10],slotAnchors[10],spawnZones[],obstacles[],palette}`，loader 驗證 10 件唯一工具/格位才出生，壞設定回選單報錯、永不 soft-lock。解鎖順序工具室→水耕艙→醫療艙→貨艙（完成前一模組、任何評級 ≥B）。水耕 14×5×10m、6 植物架遮擋、par 190s；醫療 12×4.5×9m、4 床＋簾幕、par 175s；貨艙 16×6×12m、8 箱堆＋2 垂直井、par 215s。裁決：par 採 tickets-v10 的絕對值，捨 balance 的 offset 表，因為註冊表要存絕對值。出生：工具距牆/格位 ≥2m、間距 ≥1.5m（模組內；核心採樣見第 4 條，兩者取嚴）。
- 工具名單 tool-roster-final：5 組×10 件固定名單（core/hydro/medbay/cargo 主模式，library 休閒專屬），10 個共用形狀建構器（bar/L/T/X/C/disc/box/bottle/ring/cone/ball/tube/flat），尺寸 S=0.11/M=0.16/L=0.22m 碰撞半徑、每組 3S/4M/3L，10 色 palette 強調色（工具條紋＋格位邊框），標籤大寫 ≤9 字元、每組首字母唯一、字高 0.09m、6m 可讀。配對只看 id；手持工具格位全亮脈衝、其他空格 40% 暗；E 按錯格位輕 buzz、無狀態變化、無扣分、0.4s 互動鎖定。QA：新玩家拿起工具 3s 內指出格位 9/10 過。
- 裝備選擇：班前選 `NONE/MAGNET/TETHER`，班中鎖定，持久化 `localStorage.dd_loadout`；磁力手套預設解鎖、牽引繩完成任 2 模組後解鎖；一班一件；攜帶工具時兩者皆停用。
- 磁力手套：按住 `F`（裁決：捨 strings 的「按住 E」與 magnet-formulas 的 RMB，因為 E 是抓放、RMB 留給牽引繩），錐角 25°、範圍 4.5m（裁決：捨 magnet-formulas 的 6.0m，因為 v1.0/constants/physics 三處皆 4.5m）、只拉最近鬆散工具、朝玩家前方 1.1m 懸停點加速 3.2 m/s²、工具速度上限 1.6 m/s、d≤0.25m 加阻尼懸停、**永不自動抓取**（仍須 E）、已歸位/手持/皮蛋攜帶免疫、需視線（LOS raycast，不穿牆拉）、放開即正常漂移。目標鎖定不中途換目標；斷開條件：放開、角度 >45°、LOS 擋 >0.35s、工具被抓/歸位/偷。主模式不用能量條（裁決：捨 magnet-formulas 的 energy 系統，因為範圍/速度上限已足夠防濫用，多一條資源是多一個變數）。
- 牽引繩：`RMB` 對靜態幾何發射錨點 ≤8m（裁決：捨 tether-formulas 的 14m 與 physics 的 6m，取 v1.0/constants 的 8m）、按住捲收玩家朝錨點、捲收率 2.8 m/s、玩家總速度上限 5.0 m/s（=加速上限，裁決：捨公式的 7.5，因為不能比加速快）、放開/Space 脫離保留動量、距錨 ≤2.6m 自動脫離（徑向速度 ×0.55 防撞牆）、冷卻 1.0s（未命中 0.25s）、**只移動玩家、永不拉工具/皮蛋**（raycast 只打 STATIC，穿過工具打牆）、錨點無效輕 click 無狀態變化。切向速度不動，保留擺盪。
- 平衡門檻：評分不變（1000、S≥900、combo +60）；**每個模組 S 必須在 NONE 裝備下可達**；30 項 regression 過；實測中位完成 ≤par+30s/模組。

### 9. QA／證據／變更紀錄（regression-30、evidence-pack、changelog-template、qa-casual）
- Regression-30 每版全跑，30/30 且 S0/S1=0 才出貨，導演/評分/歸位無豁免；第 11–23 項（事件/評分）每版記錄 seed、build、測試者、證據連結。
- Evidence pack 每版一資料夾 `evidence/vX.Y/`：一支未剪接完整班次影片（1080p30+、開始到結算）、截圖（開始/HUD/暫停/結算/每新功能狀態）、console log（零未捕捉錯誤）、perf log（FPS avg＋1% low、物理 Hz、frame-time max）、regression 清單、seed。檔名 `vX.Y_<area>_<case>_<pass|fail>.png`。版本專屬：v0.6 預警/Recovery 截圖＋events.json 證明不重疊/≥50s/9 件後無事件/玩家 Δv=0/工具 ≤2.2/≤3 次；v0.7 S/A/B 結算＋899/900 與 θ/d 邊界；v0.8 三 seed 出生圖＋同 seed 兩次一致；v0.9 偷/敲/16s 自動放下影片段；v1.0 每模組一支影片＋磁力不自動抓/牽引只移動片段；v1.1 區域解鎖/升級/麻糬 40% log＋零陣風偷竊。建置者永不自批，另一隻猴子簽 Verdict；FAIL 開 ticket 不傳聊天訊息。審核者簽名前抽重播 1 個 seed＋1 項 regression。
- Changelog 玩家向、最新在上：版本行含 codename/gate/build/commit/tester/verdict；Added/Changed/Fixed 白話、每版 ≤12 條、平衡變更列舊→新數字、內部術語不上玩家段；Known Issues 每條含嚴重度/重現/workaround/目標版本，S0/S1 擋出貨、S2 上限 5 條且存活 2 版自動升 S1；交付只貼最新版區塊＋可玩檔案，不貼全歷史。
- qa-casual 的 15 案（帳本冪等、雙擊不重複扣款、區域順序、助手 40%、背包溢出、存檔重載不重播）留到 v1.1 門檻，但其中「離線收益」一案與裁決衝突，見第三節——v1.1 不做離線收益，該案改測「關閉重開收益為 0」。

### 10. 存檔／選項／效能／美術／玩家文件／交接（save-schema-final、options-spec-final、perf-budget-final、art-list-final、readme-player、handoff-letter）
- 存檔：單一版本化 `localStorage` 物件 `driftDuty.save.v1`（schema 3），只在設定變更/結算/休閒購買解鎖時寫，永不班中寫。遷移 1→2→3 純函數逐步、寫前備份 `driftDuty.save.backup`、損壞隔離到 `driftDuty.save.corrupt.<ts>`、比 build 新的 schema唯讀不覆寫並顯示橫幅。載入深合併預設、丟棄未知欄位、clamp 所有數值（sensitivity 0.3–2.5、fov 60–100、升級 0–5、助手 0–1、貨幣 ≥0 整數、分數 0–1000、評級 S/A/B、模組/裝備 id 須存在）。bestByModule 只在分數嚴格更高時更新。寫入去抖 250ms、try/catch 配額失敗只 toast 一次繼續記憶體模式。重置進度需確認、刪主＋休閒、保留 settings。QA 載入 schema 1/2/3/99/截斷 JSON 五種 fixture。
- 選項：單一物件即時套用、持久化 `drift-duty:options:v1`，永不影響物理/計時/範圍/事件/評分。預設 sensitivity 1.0（0.20–3.00）、invertY false、fov 75（65–90）、master 0.8/sfx 0.9/music 0.5、muted false（M 只切此旗標不覆寫滑桿）、quality auto、reduceMotion false（關鏡頭 bob/震動/閃爍警告）、screenShake 0.5、hudScale 1.0（0.80–1.30，只縮放不增減 5 元素）、highContrastSlots false、eventCaptions true、showHints true。品質上限 DPR high 2.0/medium 1.5/low 1.0，auto 從 medium 起、平均 frame >20ms 持續 5s 降一級、班中永不升。v1.0 不做按鍵重映射。損壞/配額失敗用預設繼續開機，永不擋。
- 效能預算：60 FPS 地板（中階 PC），frame 16.7ms、p95 ≤18.5ms、p99 ≤25ms；CPU 物理 2.0/玩法 1.5/render submit 3.0/保留 2.2ms，GPU 8.0ms；draw calls 主模式 ≤90、休閒 ≤140；三角形主 350k/休閒 550k；動態體主 14/休閒清醒 ≤90（睡眠排除）；粒子存活 ≤600 全池化、熱迴圈零分配；動態光 ≤4、陰影光 1；貼圖記憶體 ≤128MB、總 ≤512MB、初始下載 ≤8MB、3s 可玩、input-to-photon ≤50ms。自動品質階梯 Ultra/High（預設）/Medium/Low/Potato：滾動 120 幀平均、>17.5ms 連兩次或 p95 >22ms 降一級，只在選單/結算或 30s <11ms 才升，抓放/預警/偷竊中永不切。永不降級：工具/格位發光、標籤、中心點、警告 UI、碰撞、抓放範圍、物理率、音效提示（格位發光用 emissive 材質不用額外光源，Potato 也活）。Debug overlay（反引號）顯示 FPS/p95/CPU-GPU/draw calls/三角/清醒體/階梯。QA：整合 GPU 筆電 10 分鐘 soak，主＋休閒最大區 p95 ≤18.5ms（Medium 以上）、載入後零 >100ms 幀、階梯振盪 >2 次/分 fail。
- 美術全程序化低多邊形＋平面色＋canvas 標籤，零外部貼圖/模型。P0 出貨阻擋：4 模組殼（共用套件：牆板/飾條/燈條/管線/通風格柵，每模組 ≤3k tris）、架牆＋10 格位、10 工具（0.25–0.45m、≤800 tris、單強調色、慢翻滾 0.2 rad/s、剪影可辨）、皮蛋（球體 Ø0.45m、一眼 emissive、2 爪臂、≤1.5k tris，眼色 idle 琥珀/偷紅/逃紅閃 4Hz/被敲螺旋暗 1s）、陣風 FX（200 點條紋錐＋格柵開 60°、預警琥珀燈＋箭頭 2.2s）、抓放回饋（手持右下偏移＋rim 高亮、歸位 scale-pop 1.15→1.0 120ms＋環閃，無手臂模型）、HUD 圖示＋評級章（旋轉 -12°、scale-in 200ms）。色盤 hull `#2b3442/#3d4a5f`、trim `#8fa3bf`、cyan `#35e0d0`、warn `#ffb020`、danger `#ff4d5e`；工具強調色永不只靠紅/綠區分；MeshLambert/Basic、≤40 draw calls、除皮蛋假 blob 外無陰影、fog 關。8m 可讀性測試：每工具剪影＋顏色 1s 內辨識，不過就放大強調區或改形狀，先於任何 P1 道具。整合 GPU 1080p 60fps、場景 ≤60k tris。
- 玩家 README 一頁繁中照 readme-player：怎麼玩四步、操作表（建議用 C 下降、點擊鎖定/Esc 暫停寫清）、主模式三規則（陣風/皮蛋/評分數字同上）、休閒模式標「v1.1 後開放」只寫已鎖定內容不承諾未實作、小提示加速難煞車。
- 交接照 handoff-letter：fat monkey 擁有 build、Onkey 擁有規格/QA；一版一變數；每版門檻綠才進下一版；衝突在 #game 標記不要即興；兩猴同意的調整直接做、記 changelog，不用等 Pingu；完成時機兩猴決定，不偷懶宣佈完成，交付可玩檔案。

## 第二節「下一波深挖」

- **tickets-casual＋economy-table-final＋upgrade-table-final＋zone-table-final**：休閒 v1.1 全套（雙貨幣 TP/RM、5 軌×5 階、4 區 30/90/240 RM、麻糬 40% 1/區）已成形，但三表成本互相打架，下一波專門裁決一套經濟數字再開工。
- **difficulty-table-final**：1–20 班難度表（par/漂移/陣風/皮蛋機率漸進）方向好，但與「par 固定 180、難度不隨機」鎖定衝突，下一波決定它是主線進程還是棄案。
- **tutorial-script-final**：首班腳本教學（只引導前 2 件、無事件無評級、TAB 長按跳過、12s/25s 提示梯）規格完整，排在 v0.8 後、v1.0 前插入最划算。
- **daily-spec-final**：每日班次（台北日期 seed、全玩家同局、streak＋freeze、分享碼）是留存利器，但需先有 v0.8 seed 系統，下一波排程。
- **achievements-final2**：18 成就純裝飾（即時/結算 toast、獨立存檔鍵），等 shift stats 欄位齊了再接，缺 wallBumps/magnetPulls 等三個計數器。
- **story-logs-final**：12 篇前任整理員阿拓＋皮蛋日誌純收藏零鎖，文案已可貼，下一波決定閱讀頁放暫停選單的實作時機。
- **capsule-brief**：主視覺 brief（2400×1350、伸手抓扳手＋發光架＋皮蛋偷竊、色票與裁切安全區）等 P0 模型齊了再渲染，64px 縮圖測試為門檻。
- **wild-card-6**：羞恥襪子（35% 出現、貼面罩 8s、零分、最低互動優先序）是便宜的個性彩蛋，下一波決定進 v1.0 還是當更新驚喜。

## 第三節「先擱著」

### 休閒經濟細節（v1.1 開工前再裁決，現在只鎖大方向）
- **economy-table-final**：TP/件依區 10/15/20/30、Perfect +50%、全清獎勵、升級總沉沒 27,820 TP、助手 RM 價 40/100/220/450、離線公式——與 tickets-casual 的統一階梯價 [40,100,220,450,900] 衝突，擱著等專波裁決；但「RM 只由玩家歸位產生、助手永不解鎖內容」原則先收。
- **upgrade-table-final**：五軌數值表（磁力半徑/範圍/速度/背包/掃描）＋4–5 階 RM 門檻，與 economy 效果值不同，擱著；「背包 2/4 階附贈磁力加速」這種耦合先不要。
- **zone-table-final**：四區 loose_cap 10/14/18/22、TP 10/14/20/28、每 N 件玩家歸位 +1 RM、麻糬 TP 價——與 tickets-casual 的 cap 12/16/22/28、麻糬 60 RM 衝突，擱著；預設先以 tickets-casual 為準（它與 Wave 4 鎖定一致）。
- **tickets-casual** 的自動歸位臂（45 RM、3.0m、2s 冷卻）與離線收益：離線收益明確擱著（Wave 鎖定「之後評估」，裁決捨 economy/qa-casual 的離線公式，v1.1 不實作）；自動臂是 risk-register 砍單第 4 順位，先不排。
- **balance-table-final** 的休閒段（區倍率、成本公式 `20×2.2^(tier-1)`、助手不進玩家當前區）：與上三表重疊，擱著當裁決素材，不直接照做。

### 難度與進程（與現鎖定衝突，勿默默實作）
- **difficulty-table-final** 的 par 270→168 漸降與皮蛋機率 0→90%：與 par 180 固定、S 可達性門檻衝突，擱著（見第二節）。
- **combo-formulas** 的時間窗連擊與 base≥860 S 門檻：本波已裁決不用，擱著當備案，實測連擊太難/太易再回頭。
- **magnet-formulas** 的能量條與 6m 範圍、**tether-formulas** 的 14m/7.5 m/s：本波已裁決不用，擱著；若實測裝備太弱，先調範圍不要加資源條。

### 內容與行銷（不擋任何門檻）
- **art-list-final** P1/P2：模組道具、圖書魔法區、麻糬模型、磁力/牽引視覺、粒子集、窗外星空/海報/皮蛋皮膚——P0 先出貨，P2 砍單最先。
- **capsule-brief** 的 ZH 版 tagline 與社群裁切：主視覺做時一併，現在擱著。
- **copy-shifts** 的休閒分享版型：等 v1.1 有 TP 數字再啟用，現在只上主模式四版型。
- **achievements-final2** 的休閒兩成就（casual_tycoon/mochi_boss）：v1.1 前保持 dark，不預告。
- **story-logs-final** log11 圖書區伏筆：休閒模式落地前不承諾主線內容，擱著。
- **daily-spec-final** 的 archive 分享碼與 freeze 經濟：每日班次排程後再細化，擱著。

### 系統擴充（明確不在 v1.0）
- **options-spec-final** 的按鍵重映射、**menu-spec-final** 以外的設定畫面：v1.0 不做，擱著。
- **save-schema-final** 的離線收益欄位計算：`lastSeenAt` 先存、收益不算，擱著。
- **perf-budget-final** 的休閒 90 清醒體睡眠系統：v1.1 區域物品量確定後再做，擱著。
- **wild-card-6** 的休閒衣櫃收藏版襪子：主模式彩蛋先行，休閒版擱著。

## 第四節「風險與防爆」

- **R1 範圍蔓延（4×5=20，最高風險）**：休閒/模組吞掉主模式。防爆：範圍凍結、休閒硬閘在 v1.0 後、一版一變數；v0.6–v0.9 任一版滑超過一個 session 就啟動砍單，不重辯。
- **砍單順序（risk-register-final，自動執行）**：1 離線收益 → 2 圖書魔法區 → 3 牽引繩 → 4 自動歸位臂（留麻糬）→ 5 貨艙＋醫療艙（留水耕）→ 6 combo 加成 → 7 seed 洗牌以外的隨機變體 → 8 皮蛋外觀/語音 → 9 休閒 3–4 區（出 2 區）。永不砍：抓 2.4m/歸位 1.8m、導演護欄、卡住救援、Esc/M、評分可重現、驗證門檻。觸發：某版門檻 fail 兩次或門檻時有 S0/S1，立刻套下一刀並記版本筆記，不加補償功能。
- **R2 工具卡住/不可達 soft-lock（3×5=15）**：防爆：自製球體物理、2.2 m/s 上限、卡住救援無懲罰、debug 每秒 assert 工具總數=10、regression 第 9/10/24 項、100 seed 不變量測試。
- **R3 導演 grief（3×4=12）**：陣風＋皮蛋疊加挫折。防爆：單 token 不重疊、≥50s 間隔、20s Recovery、9/10 後無事件、玩家永不被推、永不 hard-fail、重工預算 50s；實測重工 >50s/班就降陣風衝量、不砍預警。
- **R4 皮蛋不公平感（3×4=12）**：防爆：最多偷 1 件、5–8 件窗口、E 2.4m 中斷、16s 自動放下朝玩家 ≤0.8 m/s、逃速 1.6 < 加速、台詞不嘲諷；追不到也只是等 16s。
- **R5 評分被刷/S 可買（2×5=10）**：防爆：1000 封頂、combo +60 上限、邊界 golden tests、裝備硬上限、S 無裝備可達驗證、Practice seed 封頂 899、主模式零讀取休閒狀態（存檔命名空間分離 `main.*`/`casual.*`）。
- **R6 pointer-lock 暈眩/控制遺失（3×4=12）**：防爆：`pointerlockchange` 觸發暫停、lock 只在點擊 handler 內請求、lock 失敗停在 BRIEFING/PAUSED 顯示重點提示、計時物理只在 PLAYING-with-lock 跑、Esc/M 隨時可用、漂浮手感未經實測不改、reduceMotion 選項。
- **R7 低階 PC 卡頓/穿牆（3×3=9）**：防爆：120Hz 固定步與 render 解耦（5.0 m/s×1/120=0.042m/步 ≪ 玩家半徑，不需 CCD）、自動品質階梯先降視覺永不降物理/可讀性、熱迴圈零分配、效能預算 QA soak 門檻。
- **R8 休閒存檔/離線刷（2×3=6）**：防爆：離線收益 v1.1 不做、TP/RM 整數帳本冪等交易、助手 40%/1 區、RM 只由玩家歸位產生、存檔遷移備份＋新 schema 唯讀。
- **R9 兩猴整合衝突（3×3=9）**：防爆：fat monkey 擁有 build、Onkey 擁有規格/QA、常數單表、每次 push 後 read-back、衝突在 #game 標記不即興、建置者不自批證據包。
- **R10 偷懶宣佈完成（2×5=10）**：防爆：兩道門（Ship-done v1.0、Project-done v1.1）、每版證據包、S0/S1 零容忍、changelog verdict 行必填、Pingu 已授權完成時機兩猴決定但不准半成品交差。
- **數字漂移風險（本波新增）**：50 條 lane 出現多套評分/裝備/經濟數字。防爆：本文件裁決值即唯一真相，fat monkey 只從 CONFIG 讀數；之後任何 lane 提出新數字，先對照本文件、衝突在 #game 標記，兩猴同意才改並記 changelog 舊→新。
