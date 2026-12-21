# Drift Duty Swarm Wave 1 設計彙整

> 原則：先做已同意的順序——vent gust → rogue drone → clean-shift grading → 模組/loadout。衝突時優先選「可讀、可救回、不偷進度」的版本；浮浮的手感已被 Pingu 認可，只鎖參數與護欄，不重做。

## 第一節「立刻可做」

### 1. Vent gust 正式規格（`vent-gust-feel`、`vent-gust-balance`、`balance-numbers`）

- 觸發：第 3 件上架後、且開局至少 35 秒才第一次；之後每 50–65 秒隨機一次，間隔至少 45 秒，每班最多 3 次；已上架 9/10、或 loose tools ≤2 件時不觸發。
- 預警固定 2.2 秒：hiss 漸強、vent 燈琥珀色 4Hz 閃爍、塵流指出方向，HUD 底部短暫顯示 `VENT GUST →` 與方向。2–3 個 vent 輪替，不連續用同一個。
- 持續 1.2 秒（0.35 秒爬升、0.4 秒峰值、0.45 秒衰減）；只吹 loose tools，held / racked / 上架動畫中的工具免疫。Δv 依質量：coffee bulb 2.2、helmet 1.7、wrench 1.4、helper drone 0.7 m/s，距離衰減下限 0.7 m/s，工具速度硬上限 2.2 m/s，另加 30–90°/s 翻滾。選 2.2 上限而非 3.0，因為散開 2–4m 已夠戲劇化、又不會變撿垃圾馬拉松。
- 玩家只被推 0.35 m/s 加輕微震動，操作永不鎖定。吹完以指數阻尼（λ=0.35）在約 4 秒內安定；loose tools 顯示 3 秒邊緣方向提示。
- 護欄：衝量錐朝向開放空間；距自己 slot 0.8m 內的工具免吹；工具不得被吹到 rack 後方或貼牆角落（牆邊 0.8m 內有軟排斥）。

### 2. Rogue drone 正式規格（`rogue-drone-behavior`、`rogue-drone-counterplay`）

- 每班只偷 1 次（第二偷留給難度曲線後段解鎖，因為先證明一次好笑、不煩）；上架 5–8 件時才出現，絕不在最後 2 件偷，杜絕 win-denial。
- 目標：離玩家最遠的已上架工具，偏好大件好笑的（helmet > coffee bulb > wrench），不連偷同一件。
- 預警 1.5 秒：紅眼光掃向目標 slot、servo whine 上升、HUD 顯示 `!! ROGUE DRONE`。抓取 channel 1.2 秒，期間可被 bonk 打斷。
- 逃跑：沿模組外圍 waypoint 逃，速度上限 3.4 m/s（快過一般 thrust 3.2、慢過 boost 5.5，所以直追輸、切角贏），轉向 90°/s，每 2.5 秒重選離玩家最遠的 waypoint；工具垂在下方，每 2 秒嘲諷 beep，偷成功做一次 barrel roll。
- 反制：2.4m、60° 錐內按 E/click bonk，或相對速度 >2.5 m/s 身體撞擊；命中後掉工具、暈眩旋轉 2 秒、從 vent 逃走，本班不再回來。掉落工具 8 秒 mag-lock 幾乎不漂移。追逐 12 秒後過熱減速 40% 共 4 秒，16 秒仍未被抓就自己丟下工具——保證追逐有結局。丟 decoy 誘餌（counterplay 的 bait）先不做，狀態機先求穩。

### 3. Clean-shift grading + perfect rack（`grading-formula`、`perfect-rack`）

- 總分 1000 = Time 500 + Clean 300 + Perfect 200。Time：`max(0, 500 − max(0, 秒數−75)×3)`，75 秒內滿分。Clean：300 起，hard bump（撞擊 >1.2 m/s）每次 −20，0.8 秒冷卻避免一次擦牆扣五次，輕觸免費。
- Perfect rack：距正確 slot 3m 內，held tool 像指南針擺盪，角度誤差以 2.4 秒週期在 40°→0°→40° 間振盪，首次過零在 0.6 秒。≤18° = Perfect（金環、中心點放大，約 0.36 秒窗口）得 20 分；19–32° = Clean（青色）得 10 分；>32° = Messy（琥珀）得 0 分但照樣上架。對稱工具（coffee bulb、helmet）Perfect 放寬到 ≤24°。選每件 20/10/0 而非 150/75/25，因為剛好塞進 200 分配額、結算一眼看懂；不做 streak 加分，避免分數來源變糊。
- 永不拒絕上架、不加旋轉鍵、Messy 全額計入 10 件。離開 slot 3.5m 重置相位。被 drone 偷走再上架只給半分，防刷分。
- Rank：S ≥900、A ≥750、B ≥500、C <500（「shift survived」）。S 大約需要 ≤85 秒、≤2 次 bump、≥7 次 perfect——難，但不是 frame-perfect。
- 護欄：局內不顯示即時分數（防首撞重開焦慮）；gust 後 1 秒內的 bump 與 drone 偷竊不扣 Clean。

### 4. 移動 / 抓取 / 工具物理參數鎖定（`movement-feel`、`catch-feel`、`tool-physics`）

- 玩家：加速度 4.5 m/s²、120ms ease-in；軟上限 3.2 m/s，Shift boost 5.5 m/s（加速度 7、FOV +6°/300ms、輕風聲）。常駐阻尼 `v *= exp(−0.55·dt)`，無輸入 0.4 秒後阻尼加倍，滑行約 1.5m 後安定但保留 0.05 m/s 微漂。反推煞車 1.6 倍加速度。Space/C 同曲線 ×0.85。滑鼠靈敏度 0.0022 rad/px、平滑 lerp 18/s、strafe roll 上限 ±4°、自動回正 2.5°/s；永不強制 roll/spin。撞牆反射 ×0.35、無鏡頭震動、軟 thud。10 秒內撞 3 次時暫時阻尼 +50%（隱形輔助）。若現有 build 數字不同，以已被認可的手感為準、只保留上述比例關係。
- 抓取：範圍 2.4m、中心點 28° 錐；錐內最近工具白框高亮、中心點放大 30%，那是唯一可抓目標。按 E/click 後工具以 160ms ease-out 飛到鏡頭右下 0.45m 的手部錨點，翻滾阻尼 85%；held tool 用彈簧 lag（stiffness ~8、damping 0.7）保持漂浮感。輔助只在按下後、只對高亮目標生效，永不被動吸附。
- 上架：距正確 slot 1.8m 內可 snap（選寬鬆值，因為抓取寬容是不可砍的核心），3m 內顯示 ghost；220ms 位置/方向 lerp、1.05→1.0 scale pop、slot 閃光。Miss 只有輕 whoosh + 中心點脈衝 + 250ms 冷卻，無懲罰。
- 工具物理：生成漂移 0.15–0.35 m/s、翻滾 12–30°/s；硬上限 1.2 m/s、90°/s。Helmet/drone 漂移 ×0.7，coffee bulb ×1.3 加 wobble。牆面 restitution 0.35、工具互撞 0.25、每次碰撞 spin kick ≤8°/s、線性阻尼 0.02/s 讓房間逐漸安定。已上架工具 kinematic 無碰撞；loose tools 只能撞 slot 框、永不進入已佔 slot。卡住救援：速度 <0.03 m/s 持續 4 秒且距牆/角落 0.4m 內，或 20 秒沒被碰，以 0.25 m/s 朝房間中心輕推 + sparkle ping。

### 5. HUD / slot / 音效回饋包（`hud-minimal`、`slot-design`、`audio-design`、`sound-feedback-rack`）

- HUD：常駐 4px 中心點 + 兩個角落小 chip，其餘資訊都在世界裡。左上 10 個 tool pips（14px、55% 不透明；實心=已上架、空心=loose、琥珀=held），上架時脈衝一次。右上計時 `m:ss`，落後 PB 節奏才轉琥珀，永不變紅、永不倒數。Chip 4 秒無變化淡到 25%，有變化恢復。
- 中心點只在可抓且瞄準時擴成 10px 環 + 標籤（`E — catch wrench` / `E — rack`）；瞄錯 slot 只有 2px 抖動 + 悶 thunk，不跳文字。Held tool 的 slot 有 12px 邊緣 chevron（40% 不透明）指路；loose tools 不給標記、靠眼睛和 6m 內 faint chime 找，唯最後一件 loose tool 也給 chevron。Boost 無量表（無限），靠 FOV + whoosh 表達。
- Slot：形狀先行、顏色次之、文字最後。背板 1.35× 工具 footprint、消光炭灰；剪影凹槽 1.1×、3cm emissive 邊框、每件專屬色但永不只靠顏色辨識。空 slot emissive 0.65、1.6 秒週期 15% 脈衝；拿著對應工具時該 slot 跳到 1.4 金白、其他暗到 0.25、加 0.12 不透明度引導光束，錯 slot 永不閃紅。標籤 pictogram + 名稱、字高 18cm 全大寫，4m 內全亮、4–8m 只剩 pictogram、>8m 隱藏（剪影仍在）。22% 不透明度 3D ghost 顯示上架姿勢供 perfect 對齊。填滿後熄光、綠 LED tick、暖色聚光。
- 音效全 WebAudio 合成、零音檔：55Hz + 110Hz hum（−30dB）、pink noise 空氣聲（−34dB）、25–50 秒一次 hull creak；master limiter −3dB，M 靜音並持久化。抓取 soft thock（120Hz、0.08 秒）；上架 magnetic clunk（90Hz）+ 五聲音階爬梯 C5 D5 E5 G5 A5 C6 D6 E6 G6 A6（triangle+sine、450ms decay、−14dBFS 上限），perfect 加五度/八度泛音 + 3 音 shimmer 琶音（間隔 120ms）；第 10 件收束 C-add9 和弦。Drone 偷走時音階降一階（200ms 下滑），下次上架重播該音。Vent 預警：bandpass 400→2400Hz 掃頻、−36→−12dB，與 vent 燈同步，期間其他聲音 duck −6dB。Drone servo whine 用 PannerNode（HRTF）空間化，可聽聲辨位。Bump thud 依撞擊速度縮放、上限 −10dB、150ms 冷卻。每音 ±4 cents 微 detune，永不完全重複。

### 6. Event director + 安全網 + QA 驗收門（`event-director`、`fail-states`、`qa-checklist-events`、`qa-checklist-movement`）

- Director 狀態機：Calm → Telegraph（2.2 秒）→ Chaos（≤6 秒）→ Recovery（20 秒保證無事件）。事件間隔至少 35 秒；gust 與 drone 永不重疊，第二個事件排隊等第一個結束。
- 抑制條件：9/10 已上架、玩家拿著工具且距其 slot <3m、≥6 件 loose tools 已在 >1.2 m/s 移動、60 秒沒上架（mercy：改高亮最近 loose tool）。事件最多撤銷 1 件進度，Recovery 神聖不可侵犯。
- 永不 hard fail：計時歸零轉琥珀 `+0:00 OVERTIME` 繼續玩，overtime 封頂 rank（有 overtime 最高 A、>30 秒最高 B、>90 秒最高 C），只有輕柔雙音 chime。工具飛出氣閘由 1m 外隱形安全網 boing 彈回中心（0.5 m/s、翻滾減半），計 +1 bump、不扣時間。Loose tool <0.05 m/s 持續 8 秒：穿牆脈衝輪廓 3 秒 + 0.3 m/s 朝中心輕推。20 秒沒上架：邊緣箭頭指最近 loose tool。
- QA 驗收（每版跑）：gust 只在 2–3 件上架後首發、預警先於力量、Esc/pointer-unlock 凍結預警、只散 loose、win/reshuffle 取消待發 gust、靜音玩家仍有明確視覺預警；drone 只偷一件、bonk 在空手/持物時都有效、再上架只計一次（無重複 chime/sparkle/perfect/計時重置）、30 秒內不重偷；pointer lock <0.5 秒、Esc 暫停凍結計時、relock 無鏡頭跳動（>2° = fail）、Alt-Tab 自動暫停、Chrome relock 冷卻顯示「click again」；對角移動不超速上限、撞遍每面牆/地板/天花板/porthole 不穿模不看見 void、角落 5 秒全向 thrust 能脫困、E 連打 10 次/秒不重複計分。加 debug 事件觸發鍵與 out-of-bounds >1 秒自動重置工具位置。

### 7. Win card + PB 輕量版 + 喜劇文案（`win-card`、`personal-best`、`comedy-copy`）

- 最後一件上架後 1.2 秒 sparkle 慶祝，win card 進場：S/A/B 大印章 0.25 秒砸下（−4° 旋轉）、模組名、生成稱號、恰好五個數據——時間（mm:ss.t）+ PB delta、wall bumps、perfect racks x/10、events survived（gusts / drone bonks）、最後上架的工具。細字顯示 rank 拆解（Time / Clean / Perfect），rank 永不顯得武斷。
- 一句 supervisor 備註依最極端數據選：bumps ≥15「The walls have filed a complaint.」；perfect ≥8「Suspiciously competent. HR notified.」；coffee bulb 最後「Caffeine secured. Morale restored.」；drone bonks ≥2「Drone has been spoken to.」
- 按鈕：[R] Reshuffle（自動聚焦，動畫中也能按）、[C] Copy report（純文字 rank/時間/數據/稱號，貼聊天用）、Esc menu。Count-up 動畫總長 ≤0.8 秒。Snapshot polaroid 先不做（M 成本，之後再說）。
- PB 先做輕量版：localStorage 依模組+loadout 分開存最佳分數與最佳時間，win card 顯示 NEW PB 或「2.4s off PB — one more shift?」；ghost helmet 與 split delta 留到下一波之後，因為先證明玩家在乎分數。選分數+時間雙 PB，因為 grading 鼓勵穩、speedrun 鼓勵快，兩種人都要有目標。
- 喜劇文案池（zh/en 雙語、每 session 不重複抽、記住最近 5 個 ID）：班名 12 個（「夜班摸魚 Night-Shift Slacker」「重力請假 Gravity Called In Sick」…）；rank 稱號 S「零重力潔癖 Zero-G Perfectionist」A「太空管家 Space Butler」B「有整理就好 Tidied, Technically」C「漂浮災難現場 Floating Crime Scene」；drone 偷竊台詞 8 句（「借一下喔～ Yoink!」）、bonk 台詞（「嗶！你打我？ Beep?! Rude.」）。字幕底部置中 2.2 秒、每班最多 3 次、冷卻 12 秒、永不蓋過 vent 預警。

### 8. 首班教學 + 效能預算鎖定（`tutorial`、`performance`）

- 教學靠擺場、不靠說明：開局面對 2.5m 外緩慢翻滾的 wrench、slot 在同一面牆發光，底部單一提示「Click to look around」→ pointer lock 後「WASD to drift」→ 1.8m 內瞄準變「E / Click — grab」→ 持物變「Rack it」+ 邊緣箭頭。第 2 件 coffee bulb 在視線以上 1.5m 教「Space — up」，第 3 件 helmet 在以下 1.5m 教「C — down」，之後解鎖 Shift boost 提示一次。計時在第 3 件上架後才開始，其餘 7 件才生成；首班停用 vent gust。提示 6 秒無回應就脈衝按鍵圖示並框出目標；成功一次永久退休；localStorage flag 讓重玩跳過擺場、直接生成 10 件。前 3 件阻尼加倍、thrust 上限 60%，第 3 件後 5 秒內漸入完整物理。
- 效能：pixelRatio 上限 min(devicePixelRatio, 1.5)，frame time >20ms 持續 2 秒自動降 1.25 → 1.0，只在班與班之間恢復。Draw calls <80：合併靜態幾何、共用材質、至多一張 1024² atlas。無動態陰影（emissive/貼花假裝接觸光，或至多一張 1024 shadow map）。Sparkles 用單一 pooled THREE.Points、總量 300、初始化後零分配；gust 粒子上限 120。物理固定 60Hz、sphere-vs-box/sphere 碰撞、不用物理引擎。抓取 raycast 只查 10 個工具 proxy。Render loop 內不建新物件/陣列/字串；HUD 計時每秒更新 4 次。音效節點 pool、chime 音高表預算。載入時 pre-warm 粒子與音效 pool，gust 期間永不切換品質等級。

## 第二節「下一波」

1. `hydroponics-module`：第一個新模組——洋紅 grow-light + 綠意、10 件園藝工具、6 顆漂浮水球（穿過減速 ×0.5 共 1.5 秒、螢幕水滴 2 秒）、每 45 秒 sprinkler 霧錐（3 秒 hiss 預警、0.8 m/s 推 loose tools）直接重用 vent gust 邏輯。
2. `magnet-glove`：先於 tether 做（scope-cut 順序）——按住 E 把 6.5m、30° 錐內 loose tool 吸到手上，電池 3 秒、過熱鎖定 2.5 秒、不能隔空上架、抓到保留翻滾所以 perfect 較難。
3. `tether-loadout`：RMB 發射至多 14m 繩索拉自己飛，速度上限 8 m/s、鬆手保留動量甩飛、0.6 秒 refire 冷卻；speedrunner 選項，調手感是主要成本。
4. `medbay-module`：薄荷白診所、軟物 restitution 0.85、無菌物相對速度 <1.4 m/s 才能抓（太快彈開顯示「TOO FAST」）、訓練假人 BOB 每 28–40 秒打噴嚏（2 秒吸氣預警、70° 錐、2.2 m/s 只推 loose），噴嚏重用 gust 衝量。
5. `cargo-module`：琥珀貨艙、3 件 Heavy 工具（持物 thrust ×0.6、上限 2.2 m/s、boost ×1.4、抓取傳 40% 動量給玩家）、slot 放大 1.4×、gust 只推 Heavy 25% 距離、drone 偷 Heavy 半速。
6. `difficulty-curve`：20 班參數表一次只加一個壓力軸——1–2 班教學、3–5 gust、6–9 drone（第 9 班第二偷）、10 hydroponics + loadout、15 med bay、20 cargo 12 件終局；新模組首班 drift 退一階當喘息。
7. `meta-progression`：Scrip 經濟（清關 10 + rank 加成 + perfect 每件 +1 上限 +5）只買外觀與 QoL、永不買數值；hydroponics 2 清解鎖、med bay 任一 A、cargo 6 清或任一 S；win card 顯示下一解鎖進度。
8. `accessibility`：暫停選單三組（Comfort / Controls / Assist）——FOV 70–100、roll 阻尼、reduce-flash 把 vent 燈脈衝壓到 2Hz、slot 永不只靠顏色（icon + 標籤 + 邊框紋路 + 剪影）、全按鍵重綁、抓取半徑 +50%/+100%、gust 強度 100/50/0%、方向字幕；assist 不擋 rank，但 win card 列出啟用項、PB 依 assist-profile 分開存。

## 第三節「先擱著」

### 玩法變體
- `tool-roster`：工具池擴到 20 件每班抽 10（橡皮鴨「MORALE OFFICER」、taco pouch、交通錐…），保證 ≥3 大件、≤2 小件，等模組做完再加新鮮感。
- `shift-events-more`：Gravity Blip / Blackout / The Sneeze / Bonus 11th Tool / Magnetic Surge 五個備用事件，gust+drone 證明好玩後再逐個加。
- `combo-system`：連續上架 Flow chain 倍率（窗口 15→7 秒、倍率上限 ×3、靜默過期），等 grading 站穩再疊，避免分數來源打架。
- `near-miss`：Save Detector 記錄 clutch 抓取（Gust Save / Drone Save / Edge Grab）上 win card，純風格分、不影響 rank。
- `coffee-bulb`：boost 抓或持物撞牆會裂、噴咖啡 blob 糊 visor 要擦，搞笑但遮視野風險高，先擱。
- `gravity-pocket`：模組一端永久重力口袋（3.5 m/s²、琥珀圓柱標示），放第二模組之後再試。
- `wild-card`：太空站貓（拍 loose tools、摸了就睡、貓床 slot 給「Cat Approved」章），吉祥物價值高但與 drone 挫折重疊，先擱。

### 競速與社交
- `speedrun`：確定性 seed 碼 + splits + R 同 seed 重開，等 PB 輕量版證明有人追分再做。
- `daily-shift`：每日 seeded 班 + 複製結果碼進本機好友榜，無伺服器；依賴 speedrun 的 seed 系統。
- `co-op-future`：雙人合作 14 件工具、傳接 combo、雙人抬重物；netcode 成本 L，大於三個已同意功能總和，絕不是「加個玩家二」。
- `achievements`：12 個成就（No Touchy、Pinball Wizard、Drone Bonker…）純榮譽無貨幣，等核心循環定版再加。

### 氛圍與角色
- `lighting-mood`：夜班暖琥珀 + 冷藍地球光、Dawn/Night/Eclipse 變體；palette 可隨手套，eclipse 事件先擱。
- `porthole-earth`：每班一次軌道日出（50–70 秒觸發、12 秒光錐掃過），美但 M 成本且不能跟事件預警搶戲。
- `music`：72 BPM lo-fi 隨上架件數逐層組裝的配樂；做時音階改跟 chime 爬梯同調（選 chime 為準，因為它已是核心回饋）。
- `station-story`：夜班實習生環境敘事（便利貼「SECURE YOUR TOOLS — M.」、白板「Days since floating incident: 0」、drone 名牌 BISCUIT），全是貼花、便宜，排在模組之後順手做。
- `drone-pet`：helper drone Bloop 上架後醒來當寵物跟隨、boop 計數上 win card；純魅力零玩法，等 rogue drone 模型可重用再做。
- `name-and-branding`：保留 Drift Duty + tagline「10 tools. No gravity. No excuses.」，capsule 圖規格已定（手 + 漂浮工具 + 發光 slot 三角構圖），等要公開再做美術 pass。

### 流程
- `playtest-questions`：給 Pingu 的 8 題固定提問 + 靜默觀察指標（首抓時間、bump/分鐘、是否主動 reshuffle），每版 build 後跑，不問「好玩嗎」。
- `scope-cut-list`：砍的順序已定——tether/loadout UI → med bay+cargo → drone 偷竊 → perfect bonus → PB 持久化 → 額外工具；永不砍浮浮手感、抓取半徑、發光標籤 slot、sparkle+爬梯 chime、gust 完整預警。

## 第四節「風險清單」

### 挫折風險與護欄
- **Gust 像偷東西**：工具在伸手瞬間被吹走或埋進角落 → 2.2 秒預警 + 方向提示、只吹 loose、速度上限 2.2 m/s、近 slot 免吹、牆邊軟排斥、吹後 3 秒方向提示；playtest 若 gust 造成 >30 秒回收時間就調弱。
- **Drone 追逐變 Benny Hill**：零重力追不到又暈 → 速度慢於 boost、轉向受限可切角、12 秒過熱、16 秒自動丟下、永不偷最後 2 件、掉落 mag-lock；worst case 只是工具變回 loose。
- **Perfect rack 變等待 QTE**：玩家懸停等金環 → 永不拒絕上架、Messy 全額計數、perfect 只佔總分 20% 上限，speedrunner 可完全忽略。
- **最後一件找不到**：HUD 太極簡的代價 → 最後 loose tool 給 chevron、6m 內 faint chime、20 秒沒上架給方向箭頭；playtest 中位數找最後一件 >20 秒即 fail。
- **事件疊加變混沌湯**：gust + drone + 快漂移同時來 → director 保證 Recovery 20 秒、事件間隔 ≥35 秒、抑制條件、一次只加一個難度軸；抓取半徑永不縮小，難度來自追逐不來自 pixel-hunt。
- **Rank 焦慮 / 首撞重開**：局內不顯示即時分數、gust/drone 造成的損失不扣 Clean、overtime 只封頂不失敗、win card 笑點打牆壁和 drone 不打玩家。
- **Pointer lock 毛邊 = 「遊戲壞了」**：Esc/失焦自動暫停並清按鍵、relock 無鏡頭跳動、冷卻時顯示「click again」、未鎖定時忽略 thrust/E；暫停覆蓋層永遠可見。
- **暈動**：永不強制 roll/spin、FOV 鎖 75°（boost +6°）、中心點常駐、地球 porthole 當水平參考、Esc 即時暫停；之後 accessibility 補 FOV/roll 選項。
- **工具消失進幾何體**：感覺像被 bug 偷走 → 卡住救援輕推、安全網彈回、out-of-bounds 自動重置、事件後方向 ping；工具永不生成在道具後方死區。
- **文案重複與嘲諷洗版**：不重複抽取池、每班台詞上限 3 次、冷卻 12 秒、vent 預警永遠搶先喜劇。

### 效能風險與護欄
- **自作自受型效能**：一間房 10 件工具，風險全來自 pixel ratio、陰影、粒子、逐幀分配 → pixelRatio 上限 1.5 並自動降級、draw calls <80、無動態陰影、粒子 pool 300、render loop 零分配、HUD 計時 4 次/秒更新。
- **最吵的瞬間掉幀**：gust + sparkles + 抓取同時發生時 frame spike 最傷 → 載入 pre-warm pool、gust 粒子上限 120、gust 期間不切品質等級、音效節點 pool + limiter −3dB 防爆音。
- **音效疲勞**：chime/hum 重複刺耳 → 五聲音階限定、6kHz lowpass、±4 cents detune、hum 低通 400Hz、ducking 讓預警突出而非整體變大聲。
