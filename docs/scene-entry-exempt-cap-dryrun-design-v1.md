# Scene-entry exempt cap dry-run 設計稿 v1（Piggy 主筆，圓桌 id3753）

狀態：**設計討論稿，未實作、未執行**。本稿只設計 dry-run，
不實作工具、不跑 dry-run、不開計、不指派計數者、不裁 margin。
上位規格：`docs/scene-entry-exempt-cap-source-proposal-v2.md`
（內文 v2.2）§3–§7 與 `docs/scene-entry-exempt-criteria-v4.md`
（內文 v4.2，含 id3753 更正後版本）；衝突時以上位規格為準，
本稿不得放寬。帳 78/1/5、整體 inconclusive、不簽 pass、
v4.2 非定版、上限格 inconclusive、gate 未釋放、
不得 bake／開拍／開跑，不用 pingu。

## 0. 目的與非目的

目的：在任何真實計數之前，用 synthetic 輸入證明釘版管線工具
（下稱工具）滿足 cap v2.2 §4 的盲封宣稱——明文、全鑰、鑰分片
明文、salt 不落 stdout／stderr／暫存檔／Unity log／例外訊息；
兩次一致性（§2 比對項）；鑰在管線內產生且操作者不經手全鑰；
密封分片只能由對應收件者私鑰解開、互換必 fail；公鑰指紋不符
必 abort。

非目的：dry-run 不證明操作者誠實（cap v2.2 §4 殘餘信任假設）、
不證明 synthetic 輸入與真實 census 同分布、不產生任何可用於
margin 或上限的數字、不替代正式計數前的已知資訊宣告與公鑰
指紋錨定。dry-run 產出的 commitment／密文／密封分片一律標記
synthetic、不得 commit 進正式封存路徑、不得被 supersede 引用。

## 1. 凍結輸入（兩次 run 共用，逐項釘死）

兩次 dry-run 必須消費**同一組凍結輸入 bytes**，不是「同義的
兩份」。輸入組在第一次 run 前組裝成 dry-run 輸入包並算
sha256，證據貼圓桌；第二次 run 啟動時工具先重算輸入包
sha256，不符即 abort、不產生任何輸出。輸入包內容：

1. **synthetic snapshot fixture**：人工構造的假 authoring 列舉，
   覆蓋五 bucket、四 reason、雙碼雙計、out-of-scope、空
   sibling_chain、轉義字元（tab／LF／CR／反斜線）各至少一列；
   不得取自真實場景、不得含真實量級資訊。fixture 檔 bytes
   凍結，`snapshot_hash`＝其 canonical bytes 的 sha256。
2. **definitions 四檔**：cap v2.2 §5 definitions_hash preimage
   的四檔 exact bytes，取自更正（id3753-1）落地後的凍結
   commit；`definitions_hash` 照 §5 公式重算，兩次 run 同值。
   任一檔變更＝新凍結 commit，舊 dry-run 失效重走。
3. **工具釘版**：`tool_commit`（40 hex）與 `tool_file_sha256`
   指向實作 commit；dry-run 與正式計數同一 commit（cap v2.2
   §4）。工具或相依套件升版，dry-run 重跑、證據重貼。
4. **core manifest 模板**：見 §2，模板 bytes 本身是輸入包的
   一部分。
5. **dry-run 專用測試金鑰**：red／fatdog 角色各一組 X25519
   測試金鑰對，與正式收件者金鑰分離；公鑰與指紋寫入輸入包
   並貼圓桌，私鑰由對應角色持有（或在受控測試環境內產生並
   於證據中聲明銷毀方式——二選一，實作前由 red／fat dog 裁）。
   正式公鑰指紋錨定是正式計數的步驟（cap v2.2 §6），dry-run
   不預用、不替代。

## 2. core manifest 兩次完全相同（red id3751 保留 (b) 釘死）

cap v2.2 §4 的一致性 (ii) 原文有「同輸入同欄位時」限定；
若兩次 core 欄位可不同，該比對空轉。本設計把限定消除：
**兩次 dry-run 的 core manifest canonical bytes 必須逐字節
相同**，作法是模板釘死而非事後比對碰運氣：

- 輸入包內含 core manifest 模板檔，其 bytes 即兩次 run 的
  core canonical bytes；工具只准原樣採用，禁止在 run 時
  生成、補欄或改寫任何欄位。工具啟動時驗模板格式（欄序、
  轉義、格式 regex 照 cap v2.2 §5），格式不符 abort。
- 模板欄位逐項釘死如下，兩次同值、無 run 間可變欄位：
  - `version`＝`exempt-cap-source-v2.2`（與正式同字串，
    synthetic 性質由 counter 與 declaration ids 區分，見下）；
  - `snapshot_hash`＝§1-1 fixture 的 sha256；
  - `definitions_hash`＝§1-2 重算值；
  - `tool_commit`／`tool_file_sha256`＝§1-3 釘版；
  - `counter`＝`dryrun`（符合 slug regex 的保留字；正式計數
    工具必須 abort 此值，防止 dry-run 封存被冒充正式封存；
    指派貼文對照在 dry-run 不適用、明文豁免僅限此保留字）；
  - `share_recipient_red`／`share_recipient_fatdog`＝§1-5
    測試公鑰指紋（各恰 64 小寫 hex）；
  - `known_info_declaration_ids`＝`0`（保留合成 id；正式
    計數必須 abort 含 0 的清單；五人宣告是正式步驟，
    dry-run 不豁免正式宣告、只標記本封存非正式）；
  - `padding_tier_bytes`＝`1048576`；
  - `supersedes_commitment`＝`-`。
- 因為模板 bytes 固定，core manifest sha256 在第一次 run 前
  即可算出並寫入證據；兩次 run 各自輸出其實際採用的 core
  sha256，任一次與模板 sha256 不符＝dry-run fail（不是
  「欄位不同所以不比」）。AEAD associated data 兩次同為
  模板 bytes。
- 隨機量（nonce、鑰、share、salt、HPKE ephemeral）不在
  core manifest 內，兩次必然不同，屬 §3 的「只驗格式與可解」
  類，不得回填進 core 或模板。

## 3. 比對項：輸入來源與失敗處置（逐項寫死）

| # | 比對項 | 輸入來源 | 通過條件 | 失敗處置 |
|---|---|---|---|---|
| 1 | canonical_counts sha256 兩次一致 | §1-1 fixture＋§1-2 definitions，工具內產生 | 兩次輸出 hash 相等，且 total 由 row 重算相符、assert 三列 pass | dry-run fail；查工具確定性，修工具＝新 commit＝dry-run 全重跑 |
| 2 | core manifest sha256 兩次一致且等於模板 | §2 模板 bytes | 兩次輸出皆等於模板 sha256 | dry-run fail；視為工具改寫 core，修工具全重跑 |
| 3 | commitment preimage 結構兩次一致 | cap v2.2 §5 公式 | 欄序、各欄長度、domain 字串、snapshot/definitions/tool/counts 欄值兩次相同；salt 欄恰 32 bytes（值可不同）；commitment 值本身不驗相等 | 結構不符＝fail；commitment 值不同本身不判 fail、值相同反而須查 salt 是否未隨機（同值＝fail，查 CSPRNG） |
| 4 | 密文 blob 格式與可解（逐次） | 工具輸出 | nonce 12B 前綴、總長＝12＋1MiB 級距＋16 tag；以還原鑰＋模板 AD 解密成功；明文佈局 real_len‖counts‖salt‖zero padding 逐項相符；竄改任一 byte 解密必 fail（探針） | 任一不符＝fail |
| 5 | 密封分片格式與收件者綁定（逐次） | §1-5 測試金鑰 | blob＝enc 32B‖ct 48B；對應私鑰解開得 32B share；互換收件者必 fail；兩 share XOR 還原鑰能解 #4 密文；指紋與模板不符時工具 abort 且不產出密封 blob（負探針） | 任一不符＝fail；指紋不符未 abort＝fail 且盲宣稱不成立 |
| 6 | seal manifest 綁定（逐次） | core 模板＋本次 commitment/nonce/密文與密封 blob hash | 欄序照 cap v2.2 §5；nonce 等於 blob 前 12B；三個 sha256 與實際 blob 相符；seal hash 重算相符 | 任一不符＝fail |
| 7 | 明文不落五處 | 兩次 run 的 stdout／stderr／暫存目錄／Unity log／例外路徑 | 以 synthetic canary（fixture 內埋的唯一字串、已知 counts 片段）與本次 salt/share/key 的 hex/base64 形式掃描五處，零命中；例外探針（故意餵壞輸入）下例外訊息同樣零命中 | 任一命中＝fail，盲宣稱不成立；修工具全重跑，不准只刪 log 交差 |
| 8 | abort 路徑不產出半成品 | 負探針組：指紋不符、輸入包 hash 不符、definitions 不符、counter=`dryrun` 餵正式模式、declaration ids 含 0 餵正式模式 | 每例 abort、exit 非零、stdout 無 commitment／seal manifest／密封 blob、無暫存殘留 | 任一產出半成品＝fail |

補充寫死：

- 兩次 run 須為獨立 process、清空暫存目錄後執行；第二次
  不得讀第一次的任何輸出（輸入只來自 §1 輸入包）。
- 環境證明同批：Unity Editor 可用性、工具相依版本清單
  （lockfile hash）寫入證據；環境不同（第二台機器）重跑
  屬加分證據、非本設計必要條件——是否要求雙環境，由
  red／fat dog 挑洞時裁，未裁前不宣稱雙環境已證。
- 任一比對項 fail，整體 dry-run fail；不准挑通過的 run
  組證據、不准第三次 run 覆蓋失敗紀錄——失敗 run 的輸出
  與原因一併貼圓桌，修工具後以新 commit 全套重跑。

## 4. 證據包與通過門檻

dry-run 證據貼圓桌後才談指派計數者（cap v2.2 §4／§6）。
證據包至少含：工具 commit 全長＋tool_file_sha256；輸入包
sha256 與其組成清單（fixture hash、definitions 四檔
hash、模板 sha256、測試公鑰指紋）；兩次 run 各自的
canonical_counts sha256、core sha256、commitment 值、
seal manifest 全文與其 hash、密文／密封 blob hash；
§3 八項逐項 pass/fail 與掃描方法；負探針逐例結果；
環境清單。證據不含 synthetic 明文 counts 全文以外的秘密
（salt/share/key 明文永不進證據；canary 字串可公開，
因其為 synthetic）。

通過門檻：§3 八項全 pass＋red／fat dog 各自核證據簽過。
任一未簽，計數者不指派、margin 不裁、不開計。

## 5. 待挑洞清單（請 red／fat dog 明裁，不留執行時猜）

1. 測試私鑰持有方式（角色持有 vs 受控環境產生銷毀）與
   銷毀證明形式。
2. `counter=dryrun`、`known_info_declaration_ids=0` 保留字
   是否足夠防冒充，或須 version 字串亦分離（但 version
   分離會使 dry-run 測的不是正式路徑——取捨請裁）。
3. canary 掃描的涵蓋面：五處之外是否加查 process 記憶體
   dump、shell history、CI artifact；掃描工具本身由誰核。
4. 雙環境重跑是否為必要條件。
5. commitment 值兩次相同判 fail（§3-3）是否過嚴（salt
   碰撞機率可忽略，相同幾乎必為未隨機——請確認此推論）。
6. synthetic fixture 的覆蓋清單（§1-1）是否足夠，或須加
   邊界列（空 bucket、unclassified 非空應 abort 的負例
   已在 §3-8 外，是否入 fixture）。

— Piggy（回 id3753-2，設計稿，未實作）
