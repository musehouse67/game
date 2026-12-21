# Drift Duty Swarm Wave 2 規格彙整

> 基礎不變：第一人稱 3D 零重力整理、PC 瀏覽器、Pointer Lock、WASD 推力、Space 上、C/Ctrl 下、Shift 加速、E/點擊抓取與歸位、Esc 暫停、M 靜音、極簡 HUD＋中央點。抓取 2.4m、歸位吸附 1.8m、永不拒絕歸位、事件不重疊、事件後保證 20s Recovery、永不硬失敗、超時只壓等級。fat monkey 負責 build，Onkey swarm 負責設計／平衡／手感／QA／文件；兩隻猴子同意即可做，不必等 Pingu 簽核。

## 一、直接照做（Top 10）

### 1. 事件導演與全域常數（event-director-spec、balance-table-2）
- 單一 `EventDirector`：`CALM → WARNING → ACTIVE → RECOVERY → CALM`，另有 `LOCKOUT`（已歸位 ≥9、超時或班次結束）；暫停凍結所有計時器；每秒 tick 2 次，只在 CALM 擲骰；vent／drone 只回報 `onEventEnd`。
- 依已歸位數分段：0–1 無事件；2–4 只 vent，間隔 45–70s；5–6 vent/drone 60/40，間隔 35–55s；7–8 vent/drone 50/50，間隔 30–45s，drone 未用且到 8 件時下一個強制 drone；9–10 LOCKOUT。上限 vent ≤3、drone ≤1／班；第一個事件 ≥25s；WARNING 時若到 9 件立即取消進 RECOVERY；ACTIVE 中 vent 跑完、drone 放下工具並離場。
- Recovery 硬性 20s：不擲骰、不警告、不生成，歸位不能縮短；結束回 CALM 並重擲間隔；不顯示 HUD 倒數，安靜本身就是安全訊號。
- 凍結常數表 `BALANCE`（單位 m／s／m/s／分）：工具 10 件；catch／bonk 2.4m；rack snap 1.8m；catch 冷卻 0.25s；巡航上限 3.2m/s；boost 1.6×；線性阻尼 0.35/s；工具速度上限 2.2m/s；drone 速度 2.6m/s、自動放下 16s。試玩一次只改一族常數。
- 裁決：difficulty-20 的「首事件 45s」不採用，因為 Wave 1 已定 25s 且導演分段已保護開局。

### 2. Vent gust 噴氣（gust-spec、gust-edge-cases、qa-gust）
- 狀態 `IDLE → WARNING 2.2s → ACTIVE 2.8s → COOLDOWN`；最多 3 次／班、首次 ≥25s、相隔 ≥35s、9–10 件時不觸發、不與其他事件重疊、之後 20s Recovery。選距玩家 ≥4m 的一面牆 vent，方向＝vent 法線 ±15°。
- WARNING：vent 燈琥珀色 2Hz→6Hz 閃爍、細粒子流顯示方向、空間 hiss −18dB→−6dB、開始一聲柔和 beep。ACTIVE：紅橘恆亮、密集粒子流、whoosh 峰值 −4dB 後衰減。
- 只推鬆散工具：9m 內、70° 錐內，加速度 3.5m/s² × 距離衰減（1.0→0.35），0.4s 漸入／0.6s 漸出，另加 0.6m/s² 垂直渦流；工具速度硬上限 2.2m/s；牆面反彈 restitution 0.45。
- 免疫：手持中、歸位中（≤0.6s）、已歸位、或位於自己正確 slot 的 1.8m 吸附半徑內的工具；錯 slot 附近不免疫。gust 中途放下工具：繼承 0 gust 速度，0.8s 寬限後才受力。玩家零速度改變（鏡頭晃動 ≤0.15°、只有粒子／音效），boost 不受影響。
- drone 追逐中 gust 完全抑制；若 WARNING 在 drone 生成前 <0.5s 才開始，取消警告並退還次數、不排隊，Recovery 從 drone 放下工具起算。工具若 gust 後貼牆 <0.3m 持續 4s，以 0.8m/s 朝房間中心輕推。
- 裁決：玩家推力採 gust-spec／qa-gust 的「零速度改變」，不用 gust-edge-cases 的 0.6m/s 漂移，因為已核准的漂浮手感不能被事件改寫。ACTIVE 採 2.8s 不採 balance-table-2 的 1.4s，因為要讓方向與粒子流讀得清楚。
- QA 門檻：警告 2.2s 內工具速度不變；手持／已歸位位移 <0.02m；連噴 3 次同向速度仍 ≤2.2m/s 且不穿牆；暫停／恢復不重複施力、不卡警告。用 debug `Force Gust(dir)`＋固定步長＋10Hz log 驗證。

### 3. Rogue drone 偷工具（drone-spec、drone-personality、comedy-copy-2、qa-drone）
- 每班最多偷 1 次：已歸位數首次到隨機 5–8 件時觸發，不與 vent 重疊、距上一事件 ≥20s；若抓取前到 9 件則中止。從距玩家 ≥6m、視錐外 >70° 的 vent 生成，chirp＋琥珀 HUD blip。
- 狀態 `ENTER 1.2s → PEEK 2.0s → STEAL → FLEE ≤16s → BONKED/EXIT`；PEEK 在目標 rack 前 3m 懸停、眼睛琥珀慢眨；抓取：停在 slot 前 0.8m，爪子伸出 0.4s、抓握搖晃 0.6s、抽出 0.5s，slot 熄光、計數 −1、工具掛在 drone 下方 0.35m 並舉過頭像獎盃。目標為隨機已歸位工具，但不偷最近歸位的那件。
- 移動：kinematic、貼牆夾限 0.6m、上下 bob 0.15m／1.4Hz、轉向 180°/s；接近 2.0m/s、逃跑 2.6m/s（boost 追得上）；往最遠角落 waypoint 逃，盡量距玩家 ≥4m、保持 4–7m、不離開模組；身體 wobble ±8°／2Hz、柔和 rim light、攜帶時螢幕邊緣箭頭。
- Bonk：E／點擊、中央射線、2.4m、25° 錐、優先於 catch／rack、冷卻 0.35s。命中或抓取後 16s 到期：放下工具，速度朝玩家方向且 ≤0.8m/s、溫和翻滾、夾限距牆 ≥0.8m；bonk 時 drone 螺旋眼暈眩 1.2s 後由 vent 離場；自動放下時聳肩（身體傾斜）離場。不再偷第二次。
- 個性：圓身體、單眼（琥珀＝盤算、紅＝偷竊中、螺旋＝被敲暈 1.5s）；合成音 ≤−18dB、M 靜音：進場兩音 chirp、偷前 0.6s 上升 warble、抓到三音 toot、被敲／放下下降滑音、逃跑每 4s 小 giggle（最多 3 次）。文字泡每班最多 2 句、每句 1.8s：抓到「已登錄為遺失物。」、追逐 8s「流程跑完了，還你。」之類行政流程笑話；vent、暫停、最後歸位時不說；玩家剛失手或追逐 >10s 不嘲諷。字幕右下、≤18 字、≥16px、M 靜音仍顯示，每班最多 4 句、間隔 ≥8s、不遮準星。
- 裁決：放下速度採 ≤0.8m/s 朝玩家，不採 drone-spec 的 1.2m/s 上限，因為被偷後的回收要在 10s 內可完成。bonk 維持 2.4m 不放大到 2.8m，因為與 catch 同一肌肉記憶。
- QA 門檻：4 件等 60s 不生成、到 8 件必已生成、每班 ≤1 次；永不偷手持／最後 2 件／vent／Recovery 期間；16.0±0.5s 自動放下；放下後 20s 無新事件；重新歸位不重複計 Perfect。

### 4. 計分：Time／Clean／Perfect（grading-spec、perfect-rack-spec、bumps-spec、qa-grading）
- 總分 1000＝Time 500＋Clean 300＋Perfect 200；歸位在 1.8m 內永遠成功，分數只影響成績。Time＝`clamp(round(500 × (300 − elapsedSec) / 210), 0, 500)`：≤90s 得 500，≥300s 得 0。超時 >300s 等級上限 B、>420s 上限 C；原始分照常顯示並加 OT 徽章；上限在查等級後套用。
- Perfect 每件 20／10／0，在按下歸位瞬間、吸附動畫前取樣：工具朝向與 slot 目標四元數夾角 θ、工具原點到 slot anchor 距離 d。Perfect 20：θ≤12° 且 d≤0.45m；Good 10：θ≤30° 且 d≤1.0m；Sloppy 0：其餘（仍歸位成功）。滾轉對稱工具（螺絲起子、鑽頭）只比 forward 軸；180° 對稱工具取兩目標的最小 θ。手持朝向＝相機四元數 × 固定 hold offset，不自動對齊；判定鎖定後 180ms slerp 到 slot。
- 即時回饋：在歸位範圍內 slot ghost ring 金＝會 Perfect、白＝Good、暗＝Sloppy，實時更新；Perfect 金閃＋亮 chime＋「+20 PERFECT」；Good 軟 click＋「+10」；Sloppy 悶 clunk＋工具輕晃，不用紅色、不顯示懲罰字。
- Clean 從 300 起扣，地板 0：以接觸法線方向的接近速度計。玩家撞牆／slot 框 <0.8m/s 免費、0.8–2.49m/s −15、≥2.5m/s −30；身體撞鬆散工具 ≥1.2m/s −10；手持工具撞牆／工具 ≥0.8m/s −20；玩家造成的工具互撞 −10；抓到後又掉落 −15。vent／drone 造成的撞擊豁免（impulse 來源標籤）；玩家速度 <0.3m/s 且工具主動撞上來不扣；已歸位工具惰性。
- 寬限與防抖：出生 3s、抓取後手持工具 0.5s、歸位吸附前後 0.75s、vent 期間＋結束後 1.5s、bonk 後 1s；全域每 0.6s 最多扣一次；同一物件需分離 0.4s 或間距 0.15m 才重新武裝；貼牆滑行 >1.5s 且持續推向牆面、或切向速度 >1.5m/s，每 2s −5；boost 無豁免。回饋：thud、Clean HUD 閃爍、鏡頭輕推，無暈眩。
- 裁決：Perfect 採 perfect-rack-spec 的「角度＋距離」，不用 grading-spec 的「距離＋接近速度」與 qa-grading 的「撞擊次數」，因為 ghost ring 能在按下前教玩家對齊、且速度已由 Clean 計價。Clean 採 bumps-spec 分級，不採 balance-table-2 的每次 −50，因為 −50 會讓兩次失誤就毀掉整柱分數。
- QA 門檻：確定性模式（seeded spawn、傳送、注入速度、強制事件）；邊界 catch 2.39/2.40/2.41m、rack 1.79/1.80/1.81m、θ 12°/30°、d 0.45/1.0m；錯 slot／反向／高速歸位永遠成功（Perfect 0）；第 10 件連按 E 只計一次並結束；暫停凍結計時；vent／drone 撞擊不扣 Clean／Perfect。

### 5. HUD 與結算卡（hud-spec、win-card-spec）
- DOM overlay，持久元素只有 5 個：中央點 4px（可抓 ≤2.4m 時 ring 擴到 18px、歸位吸附 ≤1.8m 時變實心勾）；左上 `RACKED 3/10`＋10 個 pips；上中計時 `MM:SS` 向上數（小數只在結算）；右上分數預覽（Time／Clean／Perfect 圖示，不顯示即時總分）；下中情境提示 `[E] Catch Wrench`／`[E] Rack Wrench`，否則 `CARRYING: Wrench`。左下操作提示只顯示前 15s。
- 淡出：pips／計時常駐 70% 不透明；分數／提示 4s 無變化淡到 0、變化時 100% 顯示 1.5s；提示即時出現、120ms 淡出；toast（+20 PERFECT 等）右下、最多疊 2 個、1.6s。
- 警告同時最多 1 個（導演排隊），在計時下方、圖示＋文字＋bar：vent「VENT GUST」＋方向箭頭＋2.2s 遞減 bar＋琥珀色；drone「ROGUE DRONE」洋紅，之後「IT HAS THE SAW — E TO BONK」＋16s 放下計時；超時計時變琥珀＋「OVERTIME — rank capped」，永不紅色閃爍。無中央橫幅、閃爍 ≤2Hz、文字＋圖示不只靠顏色、24px 安全邊距、字體 clamp 14–20px。
- 結算卡：第 10 件歸位後 0.8s 自動出現、退出 pointer lock；520×640px 深色半透明卡，標題 SHIFT COMPLETE＋模組＋時間；數字滾動列 Time／500、Clean／300、Perfect 件數／200、Total／1000；小統計：撞牆次數、drone bonk、重新抓取；按鈕 `[R] Next Shift`（主）、`[Esc] Menu`、小字 Copy Result。
- 等級：S ≥900、A ≥750、B ≥550、C ≥350、D <350；超時上限依第 4 節。列滾完 1.2s、停 0.3s、印章 1.6→1.0 縮放 180ms ease-out、旋轉 −8°、thud＋2px 震動；confetti 只給 S／A；破 localStorage 該模組最佳顯示 NEW BEST。底部斜體笑話依等級隨機、近 5 次不重複、每級至少 6 句（如 S「NASA called. They said nice.」）。任意點擊／按鍵跳到最終狀態，未跳過總長 ≤2.0s。
- 裁決：等級門檻採 grading-spec／win-card-spec 合併版，不採 comedy-copy-2 的 S≥920 等，因為 900 已需近乎完美且文案可直接套新門檻。

### 6. Slot 語言與燈光（slot-language、lighting-spec）
- 身分靠形狀＋標籤，永不只靠顏色；狀態靠亮度＋動態＋rim 數量；只有手持工具的 slot 大聲，其餘低語。10 個獨特 glyph（●▲■◆⬢✚▬≫✦◎）同時出現在 slot 背板（0.20m）、工具握把標籤、HUD 攜帶圖示。
- 標籤：大寫短名、字高 0.14m、白字近黑底（對比 ≥7:1）、billboard 在 slot 上方 0.28m、不受霧影響、depth-test 開。距離 LOD：>9m 只 glyph beacon（0.32m）；4–9m glyph＋名稱；<4m 名稱＋完整 rim；標籤螢幕高度 ≥18px、上限 2×。
- 狀態：空 slot 待機青白 rim、emissive 0.35、恆亮；手持對應工具時琥珀 rim、emissive 1.6、1.4Hz 脈衝、glyph 填實、向內 chevron 動畫；可吸附（≤1.8m 且瞄準）脈衝停止、白核心、雙 rim 擴大 1.15×、「E — RACK」提示；手持錯工具時其他 slot 暗到 0.15，瞄準 <2.4m 的錯 slot glyph＋斜線閃一次、永不拒絕；已歸位熄光（0.08）＋白勾，Perfect 額外一圈 0.6s 擴散 ring。
- 燈光＝模組身分＋事件預告，永不用黑暗當難度；每模組 1 ambient＋2–3 point light。色票（ambient／accent／slot glow）：Base `#b8c7d9`／`#ffb347`／青 `#35e0ff`；Hydroponics `#cfe8c8`／洋紅 `#ff5fd2`＋葉綠 `#5ee06e`／萊姆 `#b6ff4d`；Medbay `#e8f2f5`／teal `#2dd4bf`＋稀疏紅 `#ff4d4d`／薄荷 `#7dffd4`；Cargo `#d9c9a8`／警戒黃 `#ffd23f`＋箱橘 `#ff7a29`／琥珀 `#ffc233`。鬆散工具有 0.9 emissive 條紋、不給 per-tool point light。
- 事件燈光：vent 警告 vent 處琥珀 strobe 2Hz 持續 2.2s＋ambient −20%，gust 加白藍粒子流；drone 紅眼 point light 半徑 4m、追逐 3Hz 脈衝、bonk／放下綠閃；Recovery 1.5s 淡回色票；超時去飽和 −15%、ambient 永不低於 70%。每模組一扇 porthole：星空＋行星光每 45–75s 掃過 8s、ambient +15%、無玩法效果，首次歸位保證觸發一次。暫停選單有 reduce-flashing 開關。
- 裁決：slot emissive 採 slot-language 的 0.35 待機，不採 lighting-spec 的 1.6，因為只有目標 slot 超過 1.0 才能避免十個光圈糊成一團；歸位綠閃 0.4s 保留。

### 7. 音效與音樂（audio-spec、music-spec）
- 全程序化 WebAudio（振盪器＋濾波噪聲）、零音檔；資訊優先：警告 > 成功 > 環境。M 切換 master mute 並存 localStorage；首次點擊／按鍵後才啟動（autoplay 政策）。
- 優先級：P0 vent 警告（2.2s 上升 hiss＋880Hz 雙 beep 於 T−2.2s／T−1.1s）、drone 偷竊警報（740/988Hz 交替、最多 3 循環）、班次完成 sting；P1 歸位 chime、Perfect sparkle、bonk／放下、抓取 whoosh-thunk；P2 boost loop、推力 puff、撞牆／工具（依速度、120ms 冷卻）、UI click／暫停；P3 太空站 hum（55+110Hz、−32dB）、空氣 loop（−38dB）、遠處 creak（隨機 20–40s、−36dB）。
- 混音：master limiter −3dBFS；P0 −8dB、P1 −14dB、P2 −22dB、P3 如上；P0 duck P2／P3 8dB、P1 duck P3 4dB、release 300ms；最多 8 voices，搶最低優先／最舊；工具／drone／vent 用 PannerNode 空間化（HRTF off、inverse、refDistance 2m），chime 非空間；同音 90ms 內不重觸發。
- 歸位音階梯（第 1–10 件，sine+triangle、0.9s decay）：C5 D5 E5 G5 A5 C6 D6 E6 G6 A6；Perfect 加 +12 半音泛音＋柔和三音琶音（根-三-五、間隔 60ms）；最後一件音階音後接 C 大調解決 C6-E6-G6-C7。
- 音樂：程序化四 stem、92 BPM、A 小調、8 小節 loop（每 2 小節 Am9–Fmaj7–Cmaj7–G6）：warm pad、soft sub-bass pulse、sparse pluck arpeggio、brushed-noise percussion；全部同時啟動、只改 gain、量化到下一小節、2.6s crossfade。依已歸位數加層：0–2 pad；3–5 ＋bass；6–8 ＋arpeggio；9 ＋percussion；10 在最後小節停 loop 播 Am9 解決和弦。選單 pad 50% gain；暫停 lowpass 800Hz、−12dB；stinger 時音樂 duck −6dB 持續 0.8s；音樂 gain 上限 0.32、stinger 0.5；arpeggio 每 loop 變換圖案；永不在小節中途換層。
- 裁決：歸位音高採 audio-spec 的 C 大調階梯，music-spec 的 A 小調五聲音階只作 stinger 參考，因為兩套階梯並存會讓玩家學不到進度音高。

### 8. 新手教學與卡關救援（tutorial-spec、onboarding-fail）
- 第一班是真的 10 件班：事件／計分關閉、工具依教學順序生成、一次一個 ≤4 字提示、永不跳面板。腳本（狀態門控，時間是目標不是計時器）：0:00–0:30 扳手在前方左 4m 發光逼轉頭，「WASD — drift.」，移動 1m 才前進；0:30–1:15 進 2.4m「E — catch」，手持後對應 slot 脈衝＋邊緣箭頭，進 1.8m「E — rack」，第 2 件只留箭頭重做一次；1:15–2:00 第 3 件在視線高 2.5m、第 4 件在下方，面對時才提示「Space — up」／「C — down」；2:00–2:45 第 5 件在模組另一端（≥10m），推力 3s 後「Shift — boost」，接近且 closing >1.5m/s 時「S — brake」；2:45–4:30 第 6–10 件正常生成、提示關閉，8/10 時一次腳本 vent gust（完整 2.2s 警告、只推鬆散工具、上限 1.2m/s）＋「Vent gust!」，無 drone。
- 提示升級：狀態未解 10s 提示脈衝；20s 顯示 ghost keycap＋虛線路徑；永不自動完成。Esc／M 只在暫停畫面顯示一次。任何亂序抓取都推進狀態；第 2 件後可跳過；回訪玩家（localStorage 旗標）直接進 FREE。
- 卡關偵測（全程適用）：`NORMAL → NUDGE → GUIDE → RESCUE`，任何抓取／歸位重置；一次最多一個提示；vent／drone＋Recovery 期間抑制非關鍵提示。無 pointer lock 8s「Click to look.」；無推力 10s 或 15s 移動 <0.5m 顯示 WASD＋Space/C 動畫；45s 未抓或 3 次在 2.4m 外按 E，最近鬆散工具 ping-ring，進 3.5m 顯示「E — catch」；手持 25s 或 3 次錯 slot，對應 slot 脈衝＋邊緣箭頭＋標籤放大 1.5×；75s 無歸位進度顯示穿牆 beacon＋距離；150s 無進度、20s 內撞牆 8 次、或持續旋轉 >180°/s 達 3s，跳非模態救援卡：F 穩定（速度歸零、roll 水平）、G 把最近鬆散工具帶到前方 3m（手持時輕轉向對應 slot）、H 關閉／延後提示 60s。之後班次門檻 ×2；設定可關提示；長按 H 2s 永遠開救援。提示免費；穩定／傳送／轉向輔助只讓受影響工具失去 Perfect 20。
- 裁決：教學班計分關閉但救援的 Perfect 代價保留，因為教學不該計分、救援不該變成刷分捷徑。

### 9. Hydroponics 模組（hydroponics-spec、hydroponics-tools）
- 模組 2：同樣 10 件歸位 loop，半透明漂浮水球是軟障礙＋工具煞車。首次完成 Base 10/10（任何等級／時間）永久解鎖。
- 房間 12×5×4m；北端出生、南牆標籤 rack、兩座 3×1×2.2m 植物架島形成左／中／右三巷、無死巷。工具生成距玩家／rack ≥2m、彼此 ≥1m。
- 10 件工具（剪影先於顏色／標籤，slot 暱稱）：Pruning Shears 開 X 刃「SNIP-SNIP」；Misting Bottle 圓筒＋扳機「MISTY BOI」；Watering Wand 長管＋圓盤頭「RAIN STICK」；pH Probe 細桿＋球尖＋螢幕「ACID CHECK」；Root Comb 扁柄＋5 齒「ROOT RAKE」；Seed Tray 扁 3×2 格「BABY PODS」；Grow Bulb 球＋螺紋座「SUN EGG」；Hose Coil 雙 torus「NOODLE」；Nutrient Scoop 杯＋短柄「SOUP SCOOP」；Leaf Scanner 槳＋中空環「LEAF PEEKER」。原語建模、長 0.35–0.55m（tray／coil 寬 0.6m、厚 ≤0.08m）；無兩件同主形狀；各一飽和 accent＋白色 emissive 尖端／邊；slot 顯示深色剪影 icon＋暱稱（1080p ≥28px），手持 HUD 顯示正式名；慢翻滾 10–25°/s，tray／coil 阻尼避免側面朝向 >2s；歸位 toast 只顯示暱稱 0.8s、不重複笑話。
- 水球 3 顆、半徑 0.35–0.55m、初速 0.12–0.2m/s、上限 0.4m/s、restitution 0.85、撞擊軟晃；永不進 rack／出生點 2m 內。工具進球速度 ×0.35、穿出不黏；手持工具不受影響。玩家進球推力／阻尼 ×0.55、離開後水滴 overlay 1.5s、無分數懲罰。球球相撞：合併半徑 ≤0.65m 就合併、否則反彈；合併球 20s 後分裂回復數量。vent 以 40% 工具力推球；drone 無視水球。catch 2.4m、rack 1.8m、計分／事件不變。
- 護欄：水球 35% 不透明＋亮 rim／highlight、不進 rack 區、最多 3 顆、玩家永不完全停住；工具出貨前過 6m 剪影辨識測試（≥90% 一眼認出），wand／probe／scanner 頭部放大 ×1.5。
- 裁決：工具名單採 hydroponics-tools 的 10 件，不採 hydroponics-spec 的舊名單與 tool-roster-2 的 5 件，因為剪影辨識已逐件設計好。

### 10. 存檔與無障礙基礎（save-system、accessibility-spec）
- 只存進度／設定，永不存班次中狀態。localStorage keys：`driftDuty.save.v1`、`.bak`、損壞隔離到 `driftDuty.save.corrupt.<timestamp>`（只留最新 1 份）。Schema：`{version:1, settings:{sensitivity:1.0, fov:85, volume:0.8, muted:false}, progress:{unlockedModules:['workshop'], unlockedLoadouts:[], tutorialSeen:false}, bests:{<moduleId>:{score,rank,timeMs,perfects,plays,wins}}, totals:{shifts,toolsRacked,perfects,droneBonks}, updatedAt, checksum}`。
- 載入 clamp：sensitivity 0.5–2.0、FOV 70–100、volume 0–1；未知 module／loadout ID 丟棄；分數／時間 floor 且 ≥0。寫入時機只有班次結束、解鎖、設定變更（debounce 500ms），永不每幀；先寫 `.bak`＝上一份好存檔再寫主檔；checksum＝不含 checksum 欄位的 JSON 之 FNV-1a。載入順序主檔驗證 → `.bak` → 預設；永不 throw 進 game loop、只 log 一次。Migration 用純函數 `migrateVnToVn1()`；未知未來版本唯讀預設、不覆寫。Storage 全部 try/catch，失敗退回 session 記憶體存檔並顯示一次性 toast「Saving unavailable in this browser.」
- 無障礙 v1 就進 Settings，輔助永不壓等級或 Perfect：FOV 75–110（預設 90）、滑鼠靈敏度 0.2–2.0×、Invert Y、鏡頭平滑 0–100%、Reduce Motion（移除 roll／bob、boost FOV kick 減半）、中央點大小／不透明、HUD 縮放 80–150%、高對比 HUD。
- 全鍵位重綁（推力、上下、boost、catch／rack、暫停選單、靜音）可綁鍵／滑鼠：點動作→按輸入、衝突互換、Esc 取消重綁（同時是瀏覽器 pointer-lock 退出）、Reset Defaults、存 localStorage；boost 與 catch 支援 Hold／Toggle。
- 輔助開關（獨立）：Catch Assist 2.4→3.2m、Rack Assist 1.8→2.6m、Tool Ping（邊緣箭頭＋距離每 4s）、Slow Drift（鬆散工具速度 ×0.6）、Calm Events（vent 力／drone 速度 ×0.6，Off 停用兩者）。Slot 永不只靠顏色：icon＋2–3 字母標籤＋條紋圖案、Okabe–Ito 色票、3px outline、對應 slot 脈衝 ≤2Hz；vent／drone 警告有文字＋方向箭頭，不只靠音效／顏色。
- 裁決：預設 FOV 採 accessibility-spec 的 90，不採 save-system schema 的 85，因為漂浮感已核准且 schema 只是範例值；loadout 預設不解鎖，採 loadout-balance 的 None 起步，不採 save-system 的預設 magnetGlove，因為裝備應是進度獎勵。

## 二、下一波深挖（Next 8）

1. **magnet-glove-spec＋loadout-balance**：磁力手套採單目標版（RMB／F、6m、18° 錐、LOS、能量 100 耗 28/s 回 18/s、1.2m 內自動抓、磁力抓取 Perfect 上限 10），與 loadout-balance 的雙目標弱版二選一後做手感原型；None +12% 推力作對照組。
2. **tether-spec**：繩索 9m 射線、工具 spring k=18／reel 3.5m/s、2.0m 內自動脫離仍須 E 抓、牆錨拉玩家 accel 6m/s² 上限 4.5m/s；先驗證 slingshot／brake-anchor 是否破壞漂浮感再定冷卻。
3. **medbay-spec**：精準模組 14×7×4m、medpod 中央島、掃描拱門提示 slot、rack 分東西各 5、3 件脆弱工具（撞擊 >1.4m/s 手持／>1.8m/s 鬆散只裂掉 Perfect、boost 手持脆弱工具 0.6s 警告後自動放下）。
4. **cargo-spec＋tool-roster-2**：Cargo 18×8×8m、4 件重工具（手持推力 −35%、boost −50%、阻尼減半、抓取相對速度 ≤1.2m/s、歸位 hold-E 0.7s、drone 不偷重工具）；tool-roster-2 的每模組 5 件備選工具作第二套 roster，過 4m 辨識 ≥90% 才用。
5. **difficulty-20＋module-unlock-flow＋meta-progression-spec**：20 班難度表（工具 8→16、drift 0.25→1.25m/s）與模組二選一解鎖、Credits 經濟三者只能留一套主軸，下一波定案後再排數值。
6. **daily-shift-spec＋speedrun-spec**：共用 seeded RNG（xmur3＋mulberry32、固定消耗順序、golden-snapshot 測試），Daily 分享碼與 Speedrun 分段計時共用同一套確定性基礎。
7. **combo-spec＋achievements-spec**：Combo 只回收 Perfect／par 時間（鏈上限 5、倍率至 ×2.0、Perfect 柱仍 cap 200、S 在 ×1 可達）與 12 成就（事件期間排隊 toast）一起評估是否稀釋計分。
8. **perf-budget＋feel-checklist＋playtest-script＋frustration-audit＋exploit-hunt**：效能預算（Iris Xe／M1 1080p 60fps、DPR ≤1.5、≤80 draw calls、≤250k tris、粒子 ≤600、降級階梯）與 12 分鐘手感驗收、Pingu A/B/C 試玩腳本、挫折預算（負面事件 ≤1/45s、mercy 觸發 log）、防 cheese（effective progress、LOS＋facing dot ≥0.65）組成每版出貨門檻。

## 三、先擱著（依主題分組）

- **新事件**：coffee-event-spec——咖啡球洩漏喜劇事件（6 顆 blob、螢幕汙漬 ≤35% 邊緣、E 舀起 +30 Clean），等 vent／drone 手感定版再加第三種事件動詞。
- **新事件**：gravity-pocket-spec——重力口袋氣泡（半徑 2.5m、18s、工具下墜聚攏、玩家弱拉力），與水球機制重疊，擇一先行。
- **新事件**：wild-card-2——Miso 太空貓（拍工具 1.6m/s、最多 3 下、E 摸貓即睡、零分數影響），吉祥物價值高但需新模型與 AI，排在核心事件之後。
- **陪伴／敘事**：drone-pet-spec——PIP 寵物 drone（純裝飾跟隨、反應動畫、零玩法影響），等 rogue drone 剪影定版避免混淆。
- **陪伴／敘事**：story-beats——Juno 與 Biscuit 的 20 班 cozy mystery（每班一 beat、≤140 字、永不擋玩法），等班次結構（difficulty-20）定案。
- **終局／行銷**：endgame——Shift 20 後 Endless Drift＋Prestige I–V＋金色工具（3% 掉率、保底 30），沒有 20 班主線就沒有終局。
- **終局／行銷**：marketing-capsule——膠囊圖（1260×1000、手套＋扳手＋發光 rack、184×69 縮圖 1 秒可讀測試），等 hydroponics 場景可截圖再做。

## 四、風險與防爆

- **工具被噴到角落／rack 後**：速度上限 2.2m/s＋距離衰減＋貼牆 4s 朝中心輕推 0.8m/s；QA 連噴同向驗證不穿牆、不卡死。
- **Drone 追逐挫折或工具掉進幾何**：每班只偷 1 次、永不偷最後 2 件、逃跑 2.6m/s boost 追得上、16s 保證放下、放下點距牆 ≥0.8m 且朝玩家 ≤0.8m/s；任一 QA soft-lock 即擋版。
- **計分誘導龜速或亂衝**：Time 佔一半、S 需 ≤約 132s 且近乎完美；Perfect 有 ghost ring 即時教學、Sloppy 只少分不懲罰；只調 90／300 兩個 par 常數。
- **物理抖動誤扣 Clean**：新接觸事件＋法線速度門檻＋分離遲滯＋全域 0.6s 冷卻；debug log 記錄每次扣分 type／speed；vent／drone 來源標籤豁免。
- **事件連鎖螺旋**：上限 vent ≤3／drone ≤1、20s Recovery、9/10 LOCKOUT 三者是固定常數，永不拿去調難度；負面事件預算 ≤1/45s。
- **Slot 光污染／只靠顏色**：只有目標 slot emissive >1.0；glyph＋標籤＋條紋三重編碼；出貨前驗 deuteranopia／protanopia／tritanopia＋灰階可讀；閃爍 ≤2Hz。
- **警告疲勞／音訊遮蔽**：P0 警報有上限且導演保證不重疊；hum／thrust 永不超過 −22dB；M 即時靜音；音樂 gain ≤0.32、stinger duck。
- **效能尖峰（vent／drone 生成時 GC／shader 編譯）**：物件／向量池化、班次載入時離屏 warm-up 預編譯所有材質與事件特效；滾動 120 幀 >16.7ms 依階梯降級（DPR→陰影→粒子→emissive 脈衝），班次中永不升回。
- **存檔遺失（無痕／配額／清除）**：主檔＋.bak＋checksum＋損壞隔離；storage 失敗退記憶體並一次性 toast；永不存班次中狀態避免計分作弊。
- **教學變走廊／提示嘮叨**：亂序抓取推進狀態、第 2 件後可跳過、H 延後 60s、事件期間抑制提示；救援只扣該工具 Perfect。
- **Loadout 變真空吸塵器**（下一波）：單目標＋錐角＋能量＋手持鎖定＋磁力抓取 Perfect 上限 10；tether 仍須手動 E 抓、永不自動歸位。
- **Staging cheese**（下一波）：effective progress（已歸位＋slot 2.5m 內停 ≥3s 的鬆散工具）決定 drone 窗口與 gust 抑制，只改事件資格、不扣分、不移動工具。
