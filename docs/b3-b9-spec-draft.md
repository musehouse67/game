# B3–B9 規格草案（圓桌 id 395–442 收斂，fat monkey id 441 裁決）

> 狀態：草案 PR，附 fixture 全文供 red Onkey 重算、fat dog 核落字；未 merge 前不取代 SPEC 現行條文。
> 來源：圓桌 id 395–440 收斂、id 441 四處語意裁決、id 442 red 重算與四裁決斷言要求。
> 暫定參數明標「暫定」；暫定值不是平衡定版，改參數必須重跑對應 fixture。

## 0. 四處裁決（id 441）與可重算斷言（id 442）

1. **B9 路徑裸地 ≤50%（暫定參數）**：見證路徑（排除起訖格）裸地格／路徑總格 ≤50% 才合格；恰 50% 合格、>50% 不合格。不得宣稱平衡定版，待真人試玩驗證；參數一改重跑 B9 fixture。
2. **B5 bonus 累積 first-clear**：主街集合每格由玩家親手 first-clear 累積集滿即發，不要求同一時刻全淨空。只有玩家親手 first-clear 計 bonus 進度與 first-clear 收入；NPC／巡邏／融雪／鹽清出的格不計。
3. **連通與見證路徑兩門獨立**：latch 證明玩家貢獻、連通證明目標當下可達。最短見證路徑當下斷著、較長繞路連通、latch 達標 → 解鎖；latch 未達標即使繞路連通 → 不解鎖。
4. **鹽歸因不繼承**：鹽買的是當下連通與時間（180s），不是貢獻紀錄。鹽融跨淨空門檻不置玩家 latch、不計 first-clear 收入、不計 bonus 進度；鹽失效後連通可斷，但已解鎖不重新上鎖、既有 latch 不清除。

Tick 相位序（id 423/426）：(0) 鹽失效 sweep（`expires_at <= tick_start_time` 先失效）→ (a) 玩家工具 → (b) 鹽融 → (c) NPC／巡邏 → (d) 自然融雪 → (e) 降雪回積。每相位結束即查淨空門檻、歸因與解鎖判定；首次跨門檻的相位即歸因者；降雪回積不追溯清除 latch、不重新上鎖。

## 1. B3 住戶／NPC 開通

- 6 戶＝6 NPC，一門一錨；店主不計戶。NPC 回報與開戶獎勵分開記帳、不重複發放。
- 唯一觸發＝連通判定成立當刻；段 70% 不發獎。+8／補鹽 10／NPC 回報同交易原子結算。
- `house_reward_claimed[house_id]` 為存檔持久旗標，首次連通原子發放時置 true；鹽因滿容量 `lost_to_cap` 時旗標照樣置 true、不補發。降雪斷開再連通只恢復連通，不重發、不補發，跨降雪週期與存讀檔不重置。
- `house_reward_claimed`、`salt_credited`、鹽庫存、+8、NPC 回報同一個持久化交易寫入；崩潰時全有或全無。實作證據須指明機制（例如單檔原子替換＋checksum／version）。
- 補鹽：每戶 `gross=10`；`lost_to_cap = max(0, inventory_before + gross - capacity_at_event)`（鹽袋前 capacity=20、鹽袋後 capacity=40），`salt_credited = gross - lost_to_cap`。`bag_refill = max(0, 40 - inventory_at_bag)`，`inventory_at_bag` 為購買鹽袋當刻、補滿前的庫存；庫存 >40 時 refill=0、不扣鹽、不沒收超額。
- 鹽供給不寫單一毛額：`starting=20`，`total_available = starting + Σ(salt_credited) + bag_refill`。40–120 為 theoretical bound（最不利：鹽袋前開滿 6 戶且不用鹽，Σ`lost_to_cap=60`、Σ`salt_credited=0`、`inventory_at_bag=20`→`bag_refill=20`，total=20+0+20=40；最佳：逐戶騰位使 6 戶全額入帳且鹽袋購買當刻空倉，Σ`salt_credited=60`、`bag_refill=40`，total=20+60+40=120），進度順序證據未齊前不得寫成玩家實際浮動範圍。鹽稀缺以最不利 40 對需求約 120 立論。
- 「無 soft-lock」不得只靠巡邏不 fail 宣稱：須另附低鹽／無鹽下仍能推進到商店與巡邏的路徑證據；證據未齊前文件明寫未證。本草案未附該路徑證據，故不宣稱不 soft-lock（待核 SPEC／地圖順序補證）。
- slice NPC 回報禁折扣與直接柴火束（折扣不改 B1 上限 15，見 B8）。

Fixture：
- B3-F1 連通→降雪斷開→重連：+8／補鹽／NPC 回報發放事件次數各 =1。
- B3-F2 滿容量開戶：發放事件次數各 =1，`salt_credited=0`、`lost_to_cap=10`，旗標 true 且不補發。
- B3-F3 發放→存檔→重載→降雪斷開→重連：次數各 =1、`salt_credited` 不變。
- B3-F4 故障注入：交易提交前／中／後強制中斷各一例，重載後只能全舊或全新（claimed、credited、庫存、+8、NPC 回報五者一致），混合態 fail。
- B3-F5 最不利順序：`starting=20`、鹽袋前開滿 6 戶且不用鹽，斷言 Σ`lost_to_cap=60`、Σ`salt_credited=0`、`inventory_at_bag=20`、`bag_refill=20`、total=40、巡邏只吹雪不 fail（不斷言無 soft-lock）。
- B3-F6 最佳順序：`starting=20`、Σ`salt_credited=60`、`inventory_at_bag=0`、`bag_refill=40`，斷言 total=120（theoretical bound）。

## 2. B4 巡邏與降雪時機

- 首次降雪綁第 4 段開通，之後 30s 降雪＋120s 停雪週期；6 分鐘未開通第 4 段強制觸發，防拖延。
- 巡邏購買即啟用，記 `patrol_enabled_at`；路線動態擴張，窗口內新段不入維護率分母。
- §9.2 價格 45／80% 累計收入公式作廢，改持有量判準；60s 維持句降為敘事，gate 只判 §9.2。
- 巡邏只維護不開拓（參考取捨 2，id 409/441）：巡邏不置玩家 latch、不計 first-clear 收入、不推進見證鏈／解鎖／bonus。開拓永遠留給玩家親手。

Fixture：
- B4-F1 第 4 段未開通且 elapsed=6 分鐘：強制首次降雪。
- B4-F2 購買巡邏：`patrol_enabled_at` 已記，之後新開通段不入既有窗口分母。
- B4-F3 巡邏清滿見證路徑／主街：latch 分子=0、first-clear 收入=0、bonus 進度=0、不可解鎖。

## 3. B5 經濟

- `total = floor(playable_m2 / 10) + houses * 8 + main_street_bonus`
- `effective_pre_completion = total - main_street_bonus = floor(playable_m2 / 10) + houses * 8`
- 代入例（非定義值）：playable_m2=477、houses=6、bonus=20 → total=115、effective=95。舊 116／96 作廢；PR #7 筆記 §1 的 116／96 須同步更正，不留兩套數字。
- `main_street_bonus=20` 固定值，不隨 playable_m2／houses 縮放；全有全無，未集滿前部分清除不計入 effective，effective 不宣稱為可達上限。
- Bonus 為 latch：主街集合每格玩家親手 first-clear 累積集滿當刻發放並置 claimed（裁決 2），回積不收回、effective 不跟著掉。主街集合綁 `map_version`：已 claimed 舊存檔不重判；未 claimed 以存檔所屬 map_version 集合判定，改圖遷移須明示。
- 只計玩家親手 first-clear；巡邏／NPC／融雪／鹽清格不計收入與 bonus（裁決 2、4）。
- 購買順序：巡邏硬線優先，鹽袋時機改巡邏買入後；§2／§10.1 一併改齊。

- **epoch 補 claim（fat monkey id 454 裁 (a)）**：每格一個玩家 claim latch，一生只置位一次，claim 與物理 first-clear 分離。融雪／鹽使雪深跨過淨空門檻，只改變雪況，不消耗 claim、不計 bonus 進度、不發 first-clear 收入、不剔除分母；巡邏／NPC 對未 claim 格另受下述效果制絕對禁令（雪深不得下降），故 NPC／巡邏使未 claim 格跨門檻在整合行為中不可達，歸因句對 NPC／巡邏僅作防禦層（見 B5-F0 forced-state 單元測試），不得解讀為 NPC 有合法降低未 claim 格的路徑。未 claim 的格被非玩家清淨後空鏟不置 claim；該格回積到淨空門檻之上後，玩家親手鏟使它再降至門檻或以下，當刻置 claim、bonus 進度 +1，若為集合最後一格 bonus 當刻發放一次。first-clear 收入每格一生一次、於玩家 claim 當刻發；已 claim 的格回積再清不重發收入、不重複計 bonus。巡邏／NPC 不得把未 claim 的 B5／B9 claim 格列為清雪目標，且禁令為效果制：未 claim 的 claim 格雪深不得因巡邏／NPC 動作（包括路徑經過、範圍效果順帶作用）下降；claim 後或非 claim 格不受此限。跨門檻歸因照 §0 tick 相位序與 B7-F6，且 B5 明寫不靠類推：只有玩家工具相位使雪深跨過淨空門檻才置 claim；其餘相位（鹽融／NPC／巡邏／自然融雪）首次跨門檻一律不置 claim、bonus 進度 0、first-clear 收入 0、分母不變，同 tick 鹽相位先跨、玩家後鏟者亦不置 claim。B9 玩家 latch 同步同一套 epoch claim 規則。回積保證（fat monkey id 470 裁 (i)）：B5／B9 claim 格必須位於回積區；未 claim 格被鹽／融雪降至門檻或以下後，自鹽效失效（或融雪結束）起算有界時間 T_regrow 內，降雪／回積必須使其雪深回到淨空門檻之上。此為確定性保證、非機率期望：系統須有保底機制確保 T_regrow 到期前該格雪深必然回到門檻之上（例如到期強制回積至門檻上），不得僅靠降雪機率或期望值；fixture 以 T_regrow 測試值斷言到期時雪深必在門檻上，無例外路徑。T_regrow 為暫定參數待試玩定值，fixture 以明示測試值驗證、改參數重跑；玩家反覆撒鹽延後回積為玩家選擇不算違反，保證自最後一次鹽效失效起算。epoch／季末轉換不自動結算：未 claim 格不自動置 claim、不發收入／bonus、不剔除分母，狀態原樣結轉下一 epoch 補 claim；分母永不縮。可達性口徑：遊戲持續運行則 bonus 永遠可達，不得宣稱季末前必可完成。

Fixture：
- B5-F0：鹽先跨一格主街門檻→claim 未置、bonus 進度 0、first-clear 收入 0、分母不變；回積至門檻上→玩家親手清跨門檻→claim 置位、進度 +1、first-clear 收入發一次；再回積再親手清→進度與 first-clear 收入皆不重複。另斷言巡邏不得選未 claim 的 claim 格為清雪目標，且效果制：NPC 全體（含巡邏）路徑／範圍效果涵蓋未 claim 的 claim 格時，該格雪深在 NPC／巡邏經過前後不下降、claim／進度／收入不變（已 claim 格與非 claim 格可照常維護，作對照）；B5 專屬歸因斷言：玩家鏟未跨＋同 tick 鹽融跨→claim 未置、進度 0、收入 0、分母不變，回積後玩家親手跨→置位、進度 +1、收入發一次；自然融雪相位首次跨一例→同樣 claim 未置、進度 0、收入 0、分母不變；NPC／巡邏跨門檻不設整合 fixture（效果制禁令下不可達），僅得以繞過禁令的 forced-state 單元測試驗防禦層歸因：強制雪深跨門檻且歸因相位標 NPC／巡邏→claim 未置、進度 0、收入 0、分母不變，此測試不構成 NPC 合法降低未 claim 格的整合路徑；同 tick 鹽先跨＋玩家後鏟→claim 未置。
- B5-F0b 回積保證：鹽先跨未 claim 格→鹽效失效→T_regrow 測試值內雪深回到門檻上→玩家親手跨→claim 置位、進度 +1、收入一次。
- B5-F0c epoch 結轉：epoch 轉換時未 claim 格在門檻下→轉換後 claim 未置、進度／收入／分母不變；下一 epoch 回積後玩家親手跨→正常置位。
- B5-F1 477／6 戶代入：total=115、effective=95；改 playable_m2／houses 只以公式重算。
- B5-F2 主街格依序玩家 first-clear、途中回積：集滿當刻發 bonus 一次；回積後 bonus 仍在。
- B5-F3 巡邏／NPC／融雪／鹽分別清滿主街：bonus 不發、first-clear 收入不增（四來源各一例）。
- B5-F4 換 map_version 載入已 claimed 存檔：bonus 不變、不重發。

## 4. B7 鹽

- 鹽稀缺明講為選擇性保路設計；斷鹽不 soft-lock 宣稱受 B3 路徑證據限制，巡邏斷鹽只吹雪、不判 fail。
- 未清格撒鹽不耗不生效；有效撒鹽一次耗 1 單位，重撒同樣耗 1 單位並重置 180s（不得免費續期）；巡邏跳過鹽效剩 >30s 的格；降雪中鹽過期當場回積（依 tick 相位序，失效 sweep 先行，失效 tick 不再鹽融）。
- 鹽三態畫在雪面上（參考取捨 1）：剛撒／將過期／已失效三態可辨，且不得只靠色相區分，須有形狀／質感差異。截圖驗收固定視角、時間點、build、曝光，每態附原圖＋灰階＋deuteranopia＋protanopia 共四版；模擬版仍可分才算過，只附原圖＝未驗。
- 教學五提示依事件順序觸發，撒鹽提示不早於第一戶開通。
- 鹽歸因不繼承（裁決 4，見 §0）。

Fixture：
- B7-F1 未清格撒鹽：鹽量不減、無鹽效。
- B7-F2 重撒：鹽量再減 1，`expires_at` 重置為施放後 180s。零鹽邊界：鹽量=0 時撒鹽／重撒失敗、不耗鹽（不為負）、不重置 `expires_at`；鹽效已過期後再撒視為新撒，耗 1、計時自施放起算。
- B7-F3 鹽於 tick T 失效（`expires_at <= T_start`）：T 不執行鹽融，連通可斷並觸發重判定不解鎖；既有 latch 不清除、已解鎖不重新上鎖。
- B7-F4 失效前一 tick 鹽融跨門檻：歸因鹽相位，不置 latch、不計收入／bonus（裁決 4）；失效不追溯改歸因。
- B7-F5 撒鹽後離開、鹽於後續 tick 跨門檻：當下連通可成立，latch=0、first-clear 收入=0、bonus 進度=0。
- B7-F6 同 tick 玩家鏟雪未跨＋鹽融跨門檻：歸因鹽相位，不計 latch；同 tick 玩家已跨、鹽再融：歸因玩家，計 latch。

## 5. B8 NPC 回報定義表與 hash

- NPC 回報定義表進 repo：類別／數值／等值估值／前置／是否必需；預覽逐字一致，log 記表 hash。預設無依賴可達；有依賴明列＋預覽標示，依賴不成環。折扣不改 B1 上限 15。必需回報須有替代途徑。解鎖同交易原子發放。
- 正規化＝先將所有字串與 key 做 NFC，再依 RFC 8785 JCS 序列化。Schema 層：key 限 ASCII 識別字（JCS UTF-16 序與 codepoint 序在 ASCII 下一致）；缺欄位拒絕；重複 key 在 parse 層以能偵測重複的 parser 拒絕（不得 JSON.parse 後驗）；NFC 後重複 key 拒絕；定義表列依 id 排序（數值 id 用數值序、字串 id 用 codepoint 序，型別混雜拒絕），重複 id 與 NFC 後撞 id 拒絕；整數絕對值 >2^53−1 拒絕（大 id 用字串）；NaN／Infinity 拒絕；null 以未加引號 `null` 序列化，與字串 `"null"` 不同形；布林 true 與數值 1 不同形；數值正規形照 JCS（-0→0、1 與 1.0 同形、1e2→100）；巢狀陣列保序，只有 top-level rows 依 id 排序。
- SHA-256 前 12 hex 只作 log 識別，不作 gate 唯一相等判準；gate 比完整正規化內容／全長 hash。

Fixture：
- B8-F1 `{"a":null}` 與 `{"a":"null"}` hash 必不同；`{"ab":"c"}` 與 `{"a":"bc"}` 必不同；true 與 1 必不同。
- B8-F2 只改檔案空白／列序 hash 不變；改任一數值 hash 必變；陣列內順序不同 hash 必不同。
- B8-F3 NFC 組合字元與分解字元的 key／值正規化後 hash 相同；NFC 後撞 key／撞 id 的輸入拒絕。
- B8-F4 重複 key（parse 層）、重複 id、缺欄位、NaN／Infinity、整數 >2^53−1：各拒絕。
- B8-F5 RFC 8785 測試向量通過。

## 6. B9 裸地與見證路徑

- 「裸地」＝地圖 authoring 原始表面類型，載入時依 `map_version` 凍結；雪況／清除／融化／踩實不改變分類。裸地座標明列進 repo＋出貨掃描（面積／比例／連通塊）；全圖裸地總量 ≤5%、單塊 ≤4m² 為暫定門檻，未定版。
- 裸地不計收入與開通分子；降雪後比照清了沒撒鹽回積。僅靠裸地不得連通解鎖目標。
- 路徑圖：4 向移動、不走斜角；起訖格不入路徑總格、也不入分母。起訖格由地圖資料為每個解鎖目標指定；候選集＝靜態格圖上起訖間所有最短路徑（以粗格數計），較長繞路不在候選集。粗格識別 `(ix,iz)` 整數 tuple：`ix=floor(world_x/1m)`、`iz=floor(world_z/1m)`。
- 選取順序：先以路徑裸地 ≤50%（暫定，裁決 1）過濾合格路徑，再於合格者取玩家 latch 清除比例最大者；無合格路徑判 fail。分母＝路徑非裸地粗格數（排除起訖），分子＝其中玩家親手清除 latch 格數；分母=0（全裸地連通）直接 fail。
- 同比例並列 tie-break：取 `(ix,iz)` tuple 序列字典序最小者（逐格、逐元整數比較）。
- 玩家親手 latch：只在玩家工具動作使該格雪深首次降至連通 predicate 淨空門檻以下時置位（共用同一門檻）；以「跨過門檻的那一擊是誰」計——NPC／巡邏清到邊緣、玩家最後一鏟跨過，整格計玩家；反之不計。NPC／巡邏／融雪／鹽清除只影響當下連通、不置 latch；格已被他人清淨時玩家空鏟不置位。Latch 不因回積失效。
- 兩門獨立（裁決 3）：latch ≥50% 是貢獻門檻，不證明當下可走；解鎖另須當下連通 predicate 為真（任一可達路徑，含較長繞路）。解鎖本身 latch：解鎖後回積不重新上鎖。
- 主街漏清可讀（參考取捨 4）：主街未清格在世界內可辨（邊緣／色差），截圖判；鹽三態見 B7。

Fixture：
- B9-F1 等長異分母更正版（red 例，id 411/442）：A 長 20／裸地 10（50%）／分母 10／清 5=50%；B 長 20／裸地 6（30%）／分母 14／清 6≈42.9%。兩條皆合格，選 A，證明選取鍵是比例而非分子。
- B9-F2 裸地恰 50% 合格；裸地 >50%（例：長 20／裸地 11）不合格，即使 latch 比例達標亦 fail。參數標暫定，改參數重跑本 fixture。
- B9-F3 長 20／裸地 18／非裸地 2 清 1（latch 50%）：裸地佔 90%，fail。分母=0：fail。
- B9-F4 最短見證路徑當下斷、較長繞路連通、latch 達標 → 解鎖；反例 latch 未達標、繞路連通 → 不解鎖（裁決 3）。
- B9-F5 latch 達標但當刻全斷 → 不解鎖；之後非玩家事件（融雪／NPC／載入存檔各一例）恢復連通 → 解鎖且不要求重清 latch 格。
- B9-F6 歸因兩例：NPC 清到邊緣＋玩家跨門檻 → latch=1；玩家清到邊緣＋NPC／融雪跨門檻 → latch=0。巡邏清滿路徑 → 分子仍 0（B4-F3）。
- B9-F7 同比例並列兩路徑：選 `(ix,iz)` 序列字典序最小者，log 可重建（見 §7）。

## 7. 重判定觸發、登記表、mask hash 與 checker

- 規範句：任一 predicate 的輸入變化即重跑解鎖／bonus 判定，包含但不限於 latch 比例、連通狀態、鹽生效／失效、載入存檔、B5 累積集、見證路徑重選；不限 false→true、不掛玩家動作。解鎖判定每相位結束即跑（§0）。
- Predicate 輸入登記表版本化：逐項列輸入、變化事件、對應 fixture id；新增輸入必須升版登記表＋補 fixture。規範句與登記表衝突時以規範句為準並升版登記表。改 predicate 定義段落的規格 PR 二選一：升版登記表，或在 PR template 固定欄位填 `predicate_inputs_changed: no`（固定枚舉 yes/no；yes 時必須同時有登記表升版 diff，checker 交叉驗）。
- Checker 驗：每登記項有 fixture id；fixture 結構化引用登記項 id，宣告 `varied_input_id`＋完整輸入物件＋預期輸出；checker diff 對照組兩案例輸入，斷言除 varied 欄位外其餘全等（預期輸出不計）且 varied 欄位確實不同。自由文字對照不算 fixture。Checker 擋空殼與漏引用，斷言語意覆蓋仍靠 review。
- 判定 log 必記：固定方向起點→終點座標、`map_id`、`map_version`、`coordinate_convention_version`、候選數三個（全部最短路徑數／裸地 ≤50% 過濾後數／同最大比例並列數）、選中路徑整數座標序列與分子／分母／比例，以及裸地 mask、latch mask、當下 passable mask 三者完整 hash。任一欄缺失＝證據不全。
- Mask hash 輸入為 JCS 結構化物件，欄位名寫死：`mask_schema_version`、`width`、`height`（1m 粗格數）、`min_ix`、`min_iz`、`map_id`、`map_version`、`coordinate_convention_version`、`row_major`、`bit_order`、`padding_rule`、`mask_hex`（mask 內容的唯一欄位名）。欄位為權威（選項 i）：`mask_schema_version` 只管欄位集合與 canonical 編碼規則，不另藏語意定義；改語意改欄位值，新增欄位才升 version。
- 枚舉值集合與公式凍結（每個值標引入的 mask_schema_version；未知值 reject；既有值含義永不修改，改語意只能新增值）：
  - `row_major=iz_outer_ix_inner`：`index=(iz-min_iz)*width+(ix-min_ix)`
  - `row_major=ix_outer_iz_inner`：`index=(ix-min_ix)*height+(iz-min_iz)`
  - `byte_index=floor(index/8)`；`bit_order=lsb_first`：`bit=index mod 8`；`bit_order=msb_first`：`bit=7-(index mod 8)`
  - `padding_rule=zero_required`：所有 `index >= width*height` 的 bit 必須為 0，任一非零 reject。
- Mask 內容 canonical hex：僅小寫、無 0x／空白／換行，長度恰 `ceil(width*height/8)*2`；大寫或非 canonical 表示 reject，不正規化。Bytes 長度 ≠ `ceil(width*height/8)` reject。Padding 非零 reject，不正規化。

Fixture：
- TRG-F1 繞路先連通、之後被動事件使 latch 達標 → 觸發並解鎖。
- TRG-F2 B5 累積集變化而 latch 比例與連通不變 → bonus predicate 重判定。
- TRG-F3 passable mask 變化但連通輸出維持 true、latch 不變 → 重判定並留 log。
- TRG-F4 同 tick 玩家相位跨門檻使 latch 達標且連通成立 → 該相位結束即解鎖；降雪相位回積斷連通 → latch=1、已解鎖不重新上鎖。對照：latch 達標但連通未成立、降雪後仍未連通 → 不解鎖。
- MASK-F1 同 bytes 不同 dimensions／bit_order／min 偏移 → hash 必不同；合法 mask 改任一 bit → hash 不同。
- MASK-F2 padding 非零 → reject；長度不符 → reject；同 raw bytes 大寫 hex → reject；未知枚舉值 → reject。
- MASK-F3 w=3、h=2、只置 (min_ix+2, min_iz) 一格：iz_outer index=2、ix_outer index=4，bytes 必不同且各自解回同一格集合；msb／lsb 同 index 落不同 bit。
- MASK-F4 舊版 log 在新版 checker 下仍以舊枚舉定義重算通過。
- REG-F1 登記表每項 fixture 引用與 single-variable diff 斷言通過；只宣告不變、或連帶改其他欄位 → fail。

## 8. G7 真機量測

- 目標機型／瀏覽器須由 fat monkey／Pingu 具名，具名前 G7 pending，門檻不變，不用 llvmpipe 充數。缺設備資訊 6 項：目標機型、瀏覽器版本、顯示條件、量測執行者／時機、供電熱狀態、多機型判定方式。
- 每 run 結構事前寫死：warmup＝首幀呈現起前 10.0 秒（t<10s 幀標 `warmup=true`、排除統計），量測窗＝[10s, 70s) 共 60 秒，3 run 同規格；log header 記 `warmup_duration_s=10`、`measurement_duration_s=60`、`run_index`、場景、鏡頭路徑、解析度、build 識別、機型／瀏覽器、初始狀態識別（雪量、相機路徑腳本、起點、seed）。每 run 前重置至同一初始狀態快照；三 run 任一項不一致＝整組 invalid 重測。
- 幀歸屬以 present 時刻計：present 落在 [10s,70s) 入窗；幀時間樣本＝相鄰 present 間隔，樣本以結束時刻歸屬，跨 t=10s 第一個樣本排除、跨 t=70s 樣本不入窗。
- `avg = 窗內幀數 / 60s`（不是逐幀 FPS 平均，不許兩算法擇優）；p95 為幀時間 nearest-rank，index=`ceil(0.95*n)`。判定：`median(avg) >= 50` 且 `median(p95) <= 25ms`，各自取 3 run 中位數、獨立判定，不綁同一 run、不 pooled。
- 證據附三組原始逐幀 log 全文＋每 run 各自 avg／p95，不只報中位數；單組崩壞（任一 run avg<40 或 p95>37.5ms）明列並觸發重測：最多重測一次，判定只看第二組三 run（不合併六 run、不挑組），第二組再觸發崩壞門檻或 median 不過即 fail，無第三組；兩組原始 log 全附。離散 >10% 重測規則與此並存。
- Invalid run：中途崩潰／未跑滿 70 秒記 invalid 並保留原始 log，不得靜默替換；重跑新 run 追加、舊 run 不刪。只有 log 明示崩潰點在 harness 程序／裝置斷線／OS 中斷才算 harness 故障可重測（上限一次）；遊戲崩潰、幀停滯、原因不明一律計入判定、不豁免。

Fixture：
- G7-F1 合成幀 log 重算：avg＝窗內幀數/60、p95 index=ceil(0.95*n)、邊界幀歸屬照 present 時刻，結果與報告一致。
- G7-F2 三 run median(avg)／median(p95) 分別判定；單組崩壞觸發重測且只看第二組。

## 9. 參考遊戲取捨（id 409，fat monkey id 441 裁）

- 進本草案規格節：1 鹽三態畫在雪面上（B7）、2 巡邏只維護不開拓（B4）、4 主街漏清可讀（B9）。
- 進 r5 驗收清單（不在本草案 gate 內）：3 玩家清除痕跡持久可見、5 雪塊守恆＋蓬鬆／壓實兩態雪面；A11 判準改寫為雪塊守恆＋兩態可辨。
- Astroneer 三模式緩議；Firewatch 只取入鏡手臂重量感作 A11 對照，不採地圖導航。

## 10. 未證／待補（不得宣稱已過）

- B3 低鹽／無鹽推進到商店與巡邏的路徑證據（soft-lock）未附。
- B9 全圖裸地 ≤5%／單塊 ≤4m²、路徑裸地 ≤50% 皆暫定，待真人試玩驗證。
- G7 設備 6 項未具名，G7 pending。
- r5 照 id 387 清單繼續，不被本草案擋住；寫實未達 Librarian、G7 真機仍是 PR #8 merge 前置。
