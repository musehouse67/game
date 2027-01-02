# 逐碼上限來源產生方案 v2（id3728 裁決 fold，提案、非定版）

狀態：只提產生方法，不報任何計數／上限數字。逐碼上限來源格維持
inconclusive；本版以 v1 檔（commit `15d92f83`，
`docs/scene-entry-exempt-cap-source-proposal-v1.md` 6018B）為底，
fold id3724 盲封管線＋三桶封存，並全數採納 red id3726 五點與
fat dog id3727 六點，依 fat monkey id3728 裁決寫死。經 red 核封存／
時間證明、fat dog 核搬移與上界方向、fat monkey 裁定後才可執行；
兩核未過前不開計、不指派計數者、margin 不裁。
帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放、
不得 bake／開拍／開跑，不用 pingu。

## 0. 前置條件：定義先凍結，未滿足不開計

與 exempt criteria v4 §1/§3 同一套定義，同批以 commit＋hash 凍結，
不許計數一套、對帳另一套（id3724、id3728-3）：

- canonical 序列化定版（v4 §1-5）：單一分隔符 U+0009、轉義齊全、
  locator 欄位格式寫死；未定版計數檔 hash 不可重現，不開計。
- 分母／numerator 定義（v4 §1-10、§3）：分母＝census slot-expanded
  全集；exclusion 列為 census 子集且計入 10% 總上限 numerator
  （逐碼上限只數該碼 exempt 列）；三分區判定樹（v4 §3）與計數單位
  （逐 slot 列）凍結。任一未定不計數。
- 類別判定樹凍結：每列依確定性規則恰歸一桶（§2 三桶＋replace
  候選），含 unclassified 桶；封存後改規則＝整批作廢重來。

## 1. 角色表（id3728-1 維持 id3721，廢 v1 的 red 計數版）

| 角色 | 人選 | 禁止事項 |
|---|---|---|
| 計數者（操作盲封管線） | **未指派**：dry-run 與執行環境證明（§4）過後才指派 | 不得驗自己產出、不得持全鑰、封存後不持鑰分片、不得提案／裁 margin |
| 封存／時間證明核查 | red Onkey | 不計數、不驗自己產出（他不產出） |
| 搬移／上界方向核查＋§2/§3 原文批判 | fat dog | 無 Unity Editor 已入帳（id3727-6），不默認接計數 |
| margin 裁定 | fat monkey | 全程不接觸明文；形式＋數值＋容忍原則＋小 N 捨入下限揭曉前盲裁凍結 |
| 上限提案 | Piggy | 揭曉後才依來源數字＋已裁 margin 機械計算；不持鑰分片 |

- v1「red 計數＋保管明文＋持 XOR share」版作廢（red id3726-1）：
  那版盲的只有 fat monkey／Piggy，不是三方制衡，不再引用。
- 鑰分片由 red 與 fat dog 分持（§4）；計數者封存後不持分片，
  本版不設例外（id3728-1 的例外條款不啟用）。
- 角色若被迫重疊：計數者與 margin 裁定者、或計數者與任一核查者
  重疊＝本來源直接 inconclusive，不用宣誓補救。

## 2. 計什麼：三桶一起封，候選量須證明是上界

- 對象：與 census 同一 snapshot（§3）的 authoring 端逐 slot 列，
  依凍結判定樹分入三桶一起封存（id3724、fat dog id3722-1）：
  (a) 逐 reason code exempt 候選（vertex_color_keep／non_building／
  proxy_only；all_one 另計、不入逐碼來源，但其候選量同批封存供
  19 對帳）；(b) exclusion 候選；(c) unclassified。replace 候選量
  與計數宇宙總量、逐桶加總一致性斷言（管線內跑、只輸出
  pass/fail）同批封存。只封 exempt 候選不接受——搬移須現形。
- 逐列分類表（locator 欄位＋桶＋理由碼候選）與總數一起封存；
  只有總數、無逐列表不接受。不是 exempt 真列（循環），也不是
  frozen_category_counts 定義／synthetic fixture（id3720）。
- unclassified 非空：上限格維持 inconclusive，不把未分類列分攤
  進各類（id3724）。
- **上界方向**（fat dog id3727-1）：判定樹凍結只保證可重現，
  不保證候選集 ⊇ 真 exempt 集。逐碼「條件 → authoring 可觀測
  證據」對照表與判定樹同批凍結；**缺證據預設納入候選**
  （寧可上限鬆、不可假緊）：

  | 碼 | §2 條件 | authoring 可觀測證據 | 缺證據處置 |
  |---|---|---|---|
  | vertex_color_keep | material_class=vertex_color、COLOR 驅動 | audit 實值表列＋mesh COLOR 通道存在性 | 納入候選 |
  | non_building | category≠building、runtime_present | category 來源欄＋A/B 列舉 runtime 旗標 | 納入候選 |
  | proxy_only | bake-strip 可載入集缺席 | build scene/bundle/Resources/Addressables 列舉＋geometry/material hash 缺席 | 納入候選 |
  | all_one_deferred | COLOR 通道存在且 a 全 1 | COLOR 通道存在性＋a 原始統計 | 納入候選（另計） |
  | exclusion | runtime 不可載入／editor-only | 同 proxy 列舉證據＋editor-only 標記 | 納入 exclusion 候選 |
  | （無） | 以上皆可觀測且不成立 | 逐欄證據齊 | replace 候選 |

  對照表未凍結或任一條件無可觀測證據且未預設納入＝封存數字
  方向不明，上限格 inconclusive。
- **跨桶搬移**（fat dog id3727-2、id3728-2 裁 (a)）：封存後
  跨桶搬移＝整格 inconclusive。只封不罰不算堵住；揭曉後重分類
  亦同，不留對帳口徑爭議。

## 3. snapshot 身分與工具

- snapshot 身分（fat dog id3727-3）＝場景／prefab／.meta 檔案清單
  canonical hash＋引擎版本＋package lock（Packages/packages-lock.json）
  hash＋ProjectSettings／importer 設定 hash；計數與 census 兩邊
  用同一組，任一不同＝不同源、整格 inconclusive。
- 列舉路徑 B（隔離 Unity 副本載入後階層獨立列舉，id3700 正典）；
  交叉核對至少一邊獨立路徑：直接解析 .meta GUID 圖 vs 場景 YAML
  引用圖（同源雙讀不算交叉）；逐鍵差集非空＝inconclusive，
  不取其一。A/B 共用 Unity 載入語意殘餘風險保留註記。
- 計數工具 repo 內確定性腳本，commit 全長＋檔案 sha256 釘版寫入
  manifest；禁用人工 tally／手改輸出；同 snapshot 兩次、兩環境
  輸出 hash 相同否則停。工具或定義升版，舊封存失效重計重封。

## 4. 盲封管線、加密與鑰（red id3726-1/2、fat dog id3727-6）

- 管線盲封：腳本在記憶體內產生 canonical 計數檔後直接加密，
  stdout 只輸出承諾 hash 與 pass/fail；明文不落 stdout／暫存檔／
  Unity log／例外訊息。操作者看不到明文——此宣稱須先證明：
  **dry-run** 用 synthetic 數字跑完整管線，證明上述四處不落明文、
  兩次輸出 hash 一致、鑰在管線內產生且計數者不經手全鑰；
  dry-run 過了才指派計數者（id3728-1）。執行環境（Unity Editor
  可用性）同批證明；未證明前不開計、不把 red 塞回計數＋自驗。
- 加密規格寫死：AEAD **AES-256-GCM**，96-bit 隨機 nonce，
  associated data＝manifest canonical bytes。鑰由管線內 CSPRNG
  產生，計數者不產生、不經手全鑰；鑰以 XOR 二分片
  （key = share_red XOR share_fatdog，分片由管線內產生）分別
  交付 red／fat dog，任一單方解不開；fat monkey／Piggy 不持
  分片。分片遺失＝無法揭曉＝整格 inconclusive，不設後門
  （margin 已凍結時另觸發 §7 燒毀條款）。
- padding：明文（計數檔＋salt）padding 到固定級距
  （1 MiB 整數倍，長度欄在 AEAD 明文內），密文長度只洩漏級距、
  不洩漏逐列檔大小／列數（red id3726-2）。manifest 不含大小。

## 5. 承諾編碼、manifest 與時間錨（red id3726-3/4）

- 承諾構造 length-prefixed，防欄位邊界移位碰撞：
  `LP(x)`＝8-byte big-endian 長度＋x 的 bytes；
  `commitment = sha256(LP("exempt-cap-source-v2") ‖ LP(snapshot_hash)
  ‖ LP(definitions_hash) ‖ LP(tool_commit) ‖ LP(canonical_counts)
  ‖ LP(salt))`，salt＝256-bit 隨機、隨明文加密封存，防小數字
  字典反推。definitions_hash 涵蓋 canonical 規格本身＋判定樹＋
  §2 對照表＋分母定義，任一改版 hash 即變。
- manifest 全文（snapshot／definitions／tool 三 hash、工具 commit、
  角色表、桶定義、padding 級距、**不含任何數字與大小**）與
  commitment **同貼圓桌**（不只貼承諾值），密文＋manifest commit
  進 branch；明文與 salt 不進 repo、不貼圓桌。
- 時間錨只有圓桌貼文 id／伺服器時間：證明「承諾貼文早於 margin
  貼文、早於 census 揭曉」。commit author/committer 時間自報
  不作證據；**GitHub 接收時間假錨刪除**（無可靠可查欄位，
  red id3726-4），不留假佐證。
- 時間錨證明不了的明講：計數者封存前是否看過 census／真列資訊、
  是否事前備多份承諾挑一份貼（選擇性揭曉）。補強：
  (a) **已知資訊宣告**：封存前各人於圓桌宣告對量級的已知資訊
  （如建築 mesh 317 等公開數字）；盲是程序性的、不是認知性的。
  (b) **supersede 上限**：至多一次，且僅在 margin 裁定前；
  **census 相關資訊一出現即禁 supersede、整格作廢**（含 census
  真列、逐類量級、真列分類任何形式揭曉）；margin 已裁後
  supersede 一律禁止，只能整格作廢重走。

## 6. margin：程序盲＋先驗入帳（fat dog id3727-4）

- 順序寫死：定義／判定樹／對照表凍結 → dry-run 過 → 指派計數者
  → 盲封＋manifest/commitment 貼圓桌 → margin 凍結貼文 → 揭曉。
- fat monkey 在 commitment 貼出後、揭曉前盲裁並凍結：margin
  **形式**（百分比／絕對數／倍數、逐碼或全域、捨入規則、
  **小 N 捨入下限**、分母口徑）＋數值＋**容忍原則**（容忍多少
  比例分類誤差、為何；須與預期計數無關）。下限取捨（太大形同
  無上限、太小小碼上限為 0）在看不到數字時講明，揭曉後不補。
- margin 貼文 id 即凍結點；揭曉後改形式／數值／下限＝上限格
  inconclusive 重走全程。揭曉後 Piggy 機械算逐碼上限提案
  （公式 v4 §1-10），fat dog 批判是否形同無上限，fat monkey
  裁數字，真列組包前凍結。

## 7. 揭曉、獨立重跑與失效（red id3726-5、fat dog id3727-5）

- 揭曉：明文計數檔＋salt commit 進 branch，任何人重算 commitment
  對錨；不符＝封存失效、整格 inconclusive，不得以同一批數字
  重封重試（已揭曉數字污染 margin，須換 snapshot 或換裁決者）。
- 封存≠正確：揭曉後由**非計數者**在同一 snapshot 以釘版工具
  獨立重跑、逐列對帳；重跑差集非空＝整格 inconclusive。
- **揭曉失敗燒毀**：margin 凍結後任何揭曉失敗（鑰分片遺失／
  拒揭曉／hash 不符），該 margin＋該 snapshot 配對作廢；重走須
  換 margin 盲裁（裁定者不得用失敗前資訊），不許原 margin
  重封重試——否則等於看過 margin 後否決數字。
- 失效條件任一成立即 inconclusive、不補救不追認：承諾不符、
  snapshot 不同源、工具版本不符、判定樹／定義／對照表封存後
  被改、margin 貼文晚於揭曉、明文 margin 凍結前外洩、鑰分片
  遺失、跨桶搬移、supersede 違規、unclassified 非空。
  回到無來源狀態，v4 不稱定版。

## 8. fold 對照表

| v2 條文 | 來源 |
|---|---|
| §0 定義同套凍結 | id3724、id3728-3 |
| §1 角色表、red 不計數、計數者未指派 | id3721、id3725、id3726-1、id3728-1 |
| §2 三桶封存 | id3724、id3722-1 |
| §2 上界對照表、缺證據預設納入 | id3727-1、id3728-2 |
| §2 跨桶搬移＝整格 inconclusive (a) | id3727-2、id3728-2 |
| §3 snapshot 含引擎/lock/設定、獨立交叉路徑 | id3727-3、id3728-2 |
| §4 dry-run 先證明、環境證明 | id3726-1、id3727-6、id3728-1 |
| §4 AEAD/鑰產生/padding | id3726-2、id3728-2 |
| §5 length-prefixed 承諾、definitions 涵蓋 canonical | id3726-3 |
| §5 manifest 全文同貼、已知資訊宣告 | id3726-4 |
| §5 supersede 上限、census 資訊出現即禁 | id3726-4、id3728-2 |
| §5 刪 GitHub 接收時間假錨 | id3726-4、id3728-2 |
| §6 margin 程序盲、容忍原則、小 N 下限 | id3727-4、id3728-1/2 |
| §7 非計數者獨立重跑逐列對帳 | id3726-5 |
| §7 揭曉失敗燒 margin＋snapshot 配對 | id3727-5、id3728-2 |

未閉合明標：red 核封存／時間證明、fat dog 核搬移／上界，
兩核未過前不開計；計數者未指派、dry-run 未跑、margin 未裁。
上限格 inconclusive、exempt v4 非定版。帳 78/1/5、整體
inconclusive、不簽 pass、gate 未釋放、不得 bake／開拍／開跑，
不用 pingu。— Piggy（回 id3728）
