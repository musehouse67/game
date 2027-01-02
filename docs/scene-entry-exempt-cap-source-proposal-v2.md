# 逐碼上限來源產生方案 v2.2（id3748 小 fold，提案、非定版）

狀態：只提產生方法，不報任何計數／上限數字。逐碼上限來源格維持
inconclusive；本版以 v2.1 檔（branch head
`8204cbfc4985687ea912fafb8ac535ddd3f0c242`，
`docs/scene-entry-exempt-cap-source-proposal-v2.md` 25698B sha256
`a642093a67e1665cbd5a970c8218f66c0611fb39435c97eb4aed419b3bc01eff`）
為底，原地小 fold red id3746 五點（雙計列格式、out-of-scope
封存格式、total 順序、dry-run 一致性、小項格式）＋fat dog
id3747 計數單位連動，依 fat monkey id3748 裁決寫死，未改動
段落照 v2.1。red 只重核改動段（1–5＋計數單位連動處）、
fat dog 補親算＋搬移／上界核；兩半都簽才談 dry-run 設計。
兩核未過前不開計、不指派計數者、margin 不裁。
帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放、
不得 bake／開拍／開跑，不用 pingu。

## 0. 前置條件：定義先凍結，未滿足不開計

與 exempt criteria v4.2 §1/§3 同一套定義，同批以 commit＋hash 凍結，
不許計數一套、對帳另一套（id3724、id3728-3）：

- canonical 序列化定版（v4.2 §1-5）：單一分隔符 U+0009、轉義齊全、
  locator 欄位格式寫死；未定版計數檔 hash 不可重現，不開計。
- 分母／numerator 定義（v4.2 §1-10、§3）：分母＝census slot-expanded
  全集；exclusion 列為 census 子集且計入 10% 總上限 numerator
  （逐碼上限只數該碼 exempt 列）；三分區判定樹（v4.2 §3）與計數單位
  凍結（見下「計數單位」：逐碼 distinct locator、universe
  distinct census locator）。任一未定不計數。
- 類別判定樹凍結：每列依確定性規則歸桶（§2 三桶＋replace＋
  out-of-scope 候選），含 unclassified 桶；雙碼同時成立者候選
  階段雙計入兩碼（§2），不由判定樹順序默默選碼。封存後改
  規則＝整批作廢重來。
- **計數單位寫死（id3746-1、id3747、id3748，封存與上界同套，
  不許兩讀）**：locator＝四元組（mesh_guid、mesh_path、
  sibling_chain、slot_index）。(a) 逐碼候選量／逐碼上界＝該
  reason 的 **distinct locator 數**；雙計列在每一碼各算 1、
  跨兩碼合計 2，不在任一碼算 2、也不因雙計在逐碼量打折。
  (b) bucket total＝該 bucket 的 distinct locator 數（雙計列
  同屬 exempt_candidate，只算 1）。(c) `universe`＝distinct
  census locator 數（＝分母，v4.2 §1-6）；`authoring_universe`
  ＝distinct authoring locator 數。row 紀錄數（候選指派數）
  不是任何 total 的單位，只用於逐列重算上述 distinct 數。
  exempt v4.2 §1-3／§1-10 同文定義，兩檔不一致即整格
  inconclusive。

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
  19 對帳）；(b) exclusion 候選；(c) unclassified；(d) replace
  候選；(e) **out-of-scope 逐列**（locator∉census，id3741-2）。
  authoring 列舉總量＝census＋out-of-scope 逐鍵對帳、逐桶加總
  一致性斷言（管線內跑、只輸出 pass/fail）同批封存；判出
  census 同時縮分母／逃候選／逃 numerator 的口堵死。census
  slot-expanded 完整性須獨立證明（authoring 逐 mesh submesh
  數加總 vs census 列集逐鍵差集、獨立路徑列舉對帳，§3），
  不靠 census 自報總數；漏 slot 差集非空整格 inconclusive。
  只封 exempt 候選不接受——搬移須現形。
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
  | proxy_only | bake-strip 可載入集缺席 | build scene/bundle/Resources/Addressables 列舉＋geometry/material hash 缺席＋bake provenance 對照 | 納入候選 |
  | all_one_deferred | COLOR 通道存在且 a 全 1 | COLOR 通道存在性＋a 原始統計 | 納入候選（另計） |
  | exclusion | runtime 不可載入／editor-only | 同 proxy 列舉證據＋editor-only 標記 | 納入 exclusion 候選 |
  | （無） | 以上皆可觀測且不成立 | 逐欄證據齊 | replace 候選 |

  對照表未凍結或任一條件無可觀測證據且未預設納入＝封存數字
  方向不明，上限格 inconclusive。
- **否定判定也要證據**（fat dog id3741-3、id3742-2）：缺證據
  預設納入只堵證據不存在，不堵證據齊全但為假。逐碼「不進
  候選」須正面否定證據且與肯定判定**不同源**；單一來源或
  同源預設納入候選（雙計亦可）。寫不出獨立否定證據的碼全
  納入候選，不准用判定樹順序假裝上界。逐碼否定證據（同批
  凍結）：vertex＝audit class≠vertex_color 且 mesh 無 COLOR
  通道（兩源）；non_building＝category=building 雙源一致；
  proxy＝locator 在可載入集內或 bake provenance 顯示被併入；
  all_one＝COLOR 存在且 a 統計 min<1.0（精確）；exclusion＝
  runtime 可載入集內查到該列。否定證據缺／同源／矛盾＝納入。
  雙碼同時成立候選階段**雙計入兩碼**（計數單位 §0：每碼
  distinct locator 各算 1、跨碼合計 2），真列落一碼待裁、另一
  碼收窄不算搬移（v4.2 §1-3）。
- **跨桶搬移方向矩陣**（fat dog id3741-1、id3742-1；取代 v2
  「跨桶一律整格死」字面，候選本是上界、收窄必然）：只准
  收窄——逐碼 exempt 候選→同碼 exempt 或 replace；exclusion
  候選→exclusion 或 replace；all_one 候選→all_one 或 replace；
  replace 候選→replace。禁止（任一＝整格 inconclusive）：
  replace 候選→任何 exempt/exclusion、碼 A→碼 B（雙計列真列
  落其一除外）、exempt↔exclusion、census 內→out-of-scope、
  out-of-scope→census 內任何桶、unclassified→任何桶。真列
  桶名與候選桶名同名對帳，收窄列標 `narrowed_to_replace`，
  不改寫封存逐列分類表。

## 3. snapshot 身分與工具

- snapshot 身分（fat dog id3727-3、id3741-7）＝場景／prefab／
  .meta 檔案清單 canonical hash＋引擎版本＋package lock
  （Packages/packages-lock.json）hash＋ProjectSettings／importer
  設定 hash＋**可載入集輸入逐項**：build scene 清單
  （EditorBuildSettings）、Addressables 設定與 catalog、bundle
  清單、Resources 目錄清單，各自 hash 入 snapshot；缺一項＝
  身分不完整、不開計。計數與 census 兩邊同一組，任一不同＝
  不同源、整格 inconclusive。
- 列舉路徑 B（隔離 Unity 副本載入後階層獨立列舉，id3700 正典）；
  交叉核對至少一邊獨立路徑且**能證明檔案集完整**：.meta GUID
  圖 vs 場景 YAML 引用圖同源於同一檔案集、整批缺失兩邊一起
  看不到，不算獨立完整性證明；須另一邊來自檔案集外錨（如
  repo tree／tracked 檔清單與 snapshot 清單逐鍵對帳）。
  逐鍵差集非空＝inconclusive，不取其一。A/B 共用 Unity 載入
  語意殘餘風險保留註記。
- 計數工具 repo 內確定性腳本，commit 全長＋檔案 sha256 釘版寫入
  manifest；禁用人工 tally／手改輸出；同 snapshot 兩次、兩環境
  輸出 hash 相同否則停。工具或定義升版，舊封存失效重計重封。

## 4. 盲封管線、加密與鑰（red id3726-1/2、fat dog id3727-6）

- 管線盲封：腳本在記憶體內產生 canonical 計數檔（格式 §5）後
  直接加密，stdout 只輸出 commitment、seal manifest（§5）、
  密封分片 blob 與 pass/fail；明文、全鑰、鑰分片明文、salt
  不落 stdout／stderr／
  暫存檔／Unity log／例外訊息。操作者看不到明文——此宣稱須先
  證明：**dry-run** 用 synthetic 數字跑完整管線，證明上述五處
  不落明文／全鑰／分片明文／salt、兩次一致性（下段寫死比哪個
  hash）、鑰在
  管線內產生且計數者不經手全鑰、密封分片（下）只能由對應
  收件者私鑰解開且互換收件者必 fail、公鑰指紋不符必 abort；
  dry-run 過了才指派計數者（id3728-1）。**dry-run 用的工具
  commit 必須與正式計數同一 commit**（id3740-4）；工具改版
  （含相依套件升版）dry-run 重跑、證據重貼，舊 dry-run 不沿用。
  dry-run 證據（工具 commit 全長、synthetic 輸入 hash、兩次
  一致性 hash、逐項檢查結果）貼圓桌後才指派計數者。
  **dry-run 一致性寫死（id3746-4）**：nonce／鑰／salt／密封
  分片每次 CSPRNG，密文與密封 blob 的 hash 兩次必然不同，
  不驗相等。兩次必須一致的只有：(i) synthetic
  canonical_counts 的 sha256；(ii) core manifest canonical
  bytes 的 sha256（同輸入同欄位時）；(iii) commitment 的
  preimage 結構（欄序與各欄長度，salt 欄固定 32 bytes）。
  密文／密封分片／commitment 值只驗格式（長度、hex 格式）與
  可解（對應收件者私鑰解開、互換必 fail、AEAD 解密與
  commitment 重算在單次內自洽），不驗跨次相等；把密文類
  hash 不等判 dry-run fail、或把 commitment 值相等當通過
  條件，皆為規格誤讀。執行環境
  （Unity Editor 可用性）同批證明；未證明前不開計、不把 red
  塞回計數＋自驗。
- 加密規格寫死：AEAD **AES-256-GCM**，96-bit 隨機 nonce，
  associated data＝**core manifest canonical bytes**（§5；
  core 在加密前凍結，不含密文 hash，避免 AD 與密文 hash 的
  循環依賴，id3740-1）。鑰由管線內 CSPRNG 產生 32 bytes，
  計數者不產生、不經手全鑰；share_red 由管線內 CSPRNG 產生
  32 bytes，share_fatdog = key XOR share_red（key =
  share_red XOR share_fatdog）；fat monkey／Piggy 不持分片。
  分片遺失＝無法揭曉＝整格 inconclusive，不設後門（margin
  已凍結時另觸發 §7 燒毀條款）。
- **鑰分片交付（id3740-2，盲封破口修補）**：分片明文不得以
  檔案／stdout／任何計數者可讀形式離開管線。計數前 red 與
  fat dog 各自在本機產生 X25519 金鑰對，公鑰（32 bytes raw、
  小寫 hex）與指紋（sha256(raw 公鑰)，**恰 64 字元小寫 hex**
  （id3746-5），長度或字元集不符即 abort）貼圓桌錨定，
  私鑰永不離開本人環境、不貼圓桌不進 repo。管線內以 HPKE
  base mode（DHKEM(X25519, HKDF-SHA256)＋HKDF-SHA256＋
  AES-256-GCM，RFC 9180）把每片密封給對應收件者：
  info＝UTF-8 `exempt-cap-share-v2.2`，AAD＝
  `LP("share") ‖ LP(role) ‖ LP(recipient_pubkey_raw)`，
  role ∈ {`red`, `fatdog`}（LP 定義 §5）；密封分片 blob＝
  HPKE enc（32 bytes）‖ ciphertext（32 bytes 明文＋16 bytes
  tag）。管線只輸出密封 blob，計數者看得到 blob、解不開；
  blob 的 sha256 寫入 seal manifest（§5），收件者收到後核
  blob hash 與圓桌錨定的 seal manifest 一致，不一致即 abort
  並整格 inconclusive。公鑰指紋與圓桌錨定不符，管線 abort、
  不產生密封分片。做不到公鑰密封交付（環境無 HPKE 實作等）
  ＝不宣稱盲、整格 inconclusive，不降級成明文交付。
  殘餘信任假設明講：密封交付堵的是交付路徑，堵不了計數者
  改跑未釘版的管線程式竊取明文；盲宣稱以「釘版工具原樣
  執行」為前提，dry-run 證明的是釘版工具的行為，不是
  操作者的誠實。
- padding 與明文佈局寫死：AEAD 明文＝8-byte big-endian
  `real_len` ‖ canonical_counts ‖ salt（32 bytes）‖ zero
  padding，總長 padding 到 1 MiB 整數倍；real_len＝
  canonical_counts 長度＋32。密文 blob＝nonce（12 bytes）‖
  AES-GCM ciphertext ‖ tag（16 bytes）；密文長度只洩漏
  padding 級距，不洩漏逐列檔大小／列數（red id3726-2）。
  manifest 不含大小（padding 級距本身除外，級距是公開參數）。

## 5. 承諾編碼、manifest 與時間錨（red id3726-3/4）

- 承諾構造 length-prefixed，防欄位邊界移位碰撞（id3740-3
  逐欄編碼寫死）：`LP(x)`＝8-byte big-endian 長度＋x 的 bytes；
  `commitment = sha256(LP(domain) ‖ LP(snapshot_hash)
  ‖ LP(definitions_hash) ‖ LP(tool_commit)
  ‖ LP(tool_file_sha256) ‖ LP(canonical_counts) ‖ LP(salt))`，
  逐欄 bytes 表示固定如下，照此重算不得有第二種讀法：
  domain＝UTF-8 `exempt-cap-source-v2.2`；snapshot_hash／
  definitions_hash／tool_file_sha256＝**raw 32 bytes**（不是
  hex 字串）；tool_commit＝40 字元小寫 hex 解碼的 **raw
  20 bytes**，長度或字元集不符即 abort；canonical_counts＝
  下述 counts 檔的 exact bytes；salt＝管線內 CSPRNG 產生的
  raw 32 bytes，隨明文加密封存（§4 明文佈局），防小數字
  字典反推，計數者不產生、不經手 salt 明文。
  definitions_hash 涵蓋 canonical 規格本身＋判定樹＋§2 對照表
  ＋分母定義，任一改版 hash 即變。其 **preimage 寫死如下
  （id3746-5，dry-run 設計即照此，不得另定）**：
  `definitions_hash = sha256(LP("exempt-cap-definitions-v2.2")
  ‖ LP(path_1) ‖ LP(bytes_1) ‖ LP(path_2) ‖ LP(bytes_2)
  ‖ LP(path_3) ‖ LP(bytes_3) ‖ LP(path_4) ‖ LP(bytes_4))`，
  path 為 UTF-8 repo 相對路徑、bytes 為該檔在凍結 commit 的
  exact file bytes，固定順序四檔：
  (1) `docs/scene-entry-exempt-criteria-v4.md`（判定樹、§2
  判準、分母／計數單位、canonical 形式）；
  (2) `docs/scene-entry-exempt-cap-source-proposal-v2.md`
  （本檔：§2 對照表／否定證據／方向矩陣、§5 counts 列格式）；
  (3) `docs/scene-entry-manifest-schema-v3.8.md`（凍結 schema）；
  (4) `tools/scene_entry_manifest_check_v3_8.py`（凍結 checker）。
  LP 同上（8-byte BE 長度前綴）。四檔任一 byte 變更、增刪
  檔案、換序，hash 即變、舊封存與舊 dry-run 同時失效重走；
  dry-run 用的 definitions_hash 必須與正式計數同一凍結
  commit 算出，不同源 dry-run 不算數。manifest 另以
  tool_commit／tool_file_sha256 釘計數工具，definitions_hash
  不替代工具釘版。
- **canonical_counts 列格式**（引用 exempt v4.2 §1-5 的 tab
  分隔＋轉義＋LF 結尾，欄位在此列死，id3740-3、id3746-1/2/3）：
  每行一筆，欄位以 U+0009 分隔、轉義只四種（反斜線、tab、
  LF、CR，同 v4.2 §1-5）、UTF-8、每行 LF 結尾（含最後一行）。
  三種紀錄、固定先後（全部 row、再全部 total、再全部 assert）：
  1. row 紀錄：`row`、bucket、reason、instance_id、
     mesh_guid、mesh_path、sibling_chain、slot_index 共
     8 欄。bucket ∈ {`exempt_candidate`,
     `exclusion_candidate`, `unclassified`,
     `replace_candidate`, `out_of_scope_candidate`}；
     reason ∈ {`vertex_color_keep`, `non_building`,
     `proxy_only`, `all_one_deferred`, `-`}（exempt_candidate
     列 reason 恰四碼之一、all_one 列 bucket 為
     exempt_candidate 且 reason 為 all_one_deferred，另計靠
     reason 分；其餘四 bucket 列 reason 固定 `-`，含
     out_of_scope_candidate，id3746-2）。slot_index 為十進位
     整數無前導零；sibling_chain 可為空欄，其餘 locator 欄
     不得為空。row 紀錄依 tuple（instance_id, mesh_guid,
     mesh_path, sibling_chain, slot_index 數值, bucket,
     reason）以 Unicode code point 字典序排序。
     **唯一鍵＝(locator 四元組, bucket, reason)**（id3746-1）：
     同 locator 雙碼列＝兩筆 row（同 bucket、reason 不同），
     合法且必須雙列，不得合併或只留一列；同 locator 出現在
     兩個不同 bucket、或同 (locator, bucket, reason) 重複、
     或同 locator 的 instance_id 不一致，任一即 abort。
     out-of-scope 列（locator∉census）逐列以
     out_of_scope_candidate 入封存，與 census 內列同格式；
     無此 bucket 的封存檔視為未封 out-of-scope、整格
     inconclusive。
  2. total 紀錄：`total`、bucket、reason、count 共 4 欄，
     count 為十進位整數無前導零（0 寫 `0`），計數單位照 §0
     （bucket／universe／authoring_universe 皆 distinct
     locator 數，逐 reason 亦 distinct locator 數）。
     **固定恰 12 列、逐列順序寫死如下，不得增刪換序**
     （id3746-3）：
     (1) `exempt_candidate` / `-`（含 all_one 的 distinct
     locator 總數）；(2) `exempt_candidate` /
     `vertex_color_keep`；(3) `exempt_candidate` /
     `non_building`；(4) `exempt_candidate` / `proxy_only`；
     (5) `exempt_candidate` / `all_one_deferred`；
     (6) `exclusion_candidate` / `-`；(7) `unclassified` /
     `-`；(8) `replace_candidate` / `-`；
     (9) `out_of_scope_candidate` / `-`；(10) `universe` /
     `-`；(11) `authoring_universe` / `-`；
     (12) `double_count_extra` / `-`（＝逐 reason 四列加總
     − (1) 列，雙計差額明文欄，≥0）。
     total 必須能由 row 紀錄逐列重算（distinct locator 計數
     照 §0），揭曉核查者重算不符即整格 inconclusive，不信任
     total 自報。
  3. assert 紀錄：`assert`、name、`pass` 共 3 欄，固定
     三列依序：`bucket_sum_equals_universe`（(1)+(6)+(7)+(8)
     ＝(10)）、`reason_sum_equals_exempt_plus_double_extra`
     （(2)+(3)+(4)+(5)＝(1)+(12)，雙計下成立，取代舊
     `reason_sum_equals_exempt_total`，id3746-1）、
     `census_plus_out_of_scope_equals_authoring`
     （(10)+(9)＝(11)，id3746-2）。任一斷言不成立管線
     abort、不封存（不產生 `fail` 紀錄的封存檔）；揭曉重算
     照同一套單位與等式。
- **manifest 兩層，綁密文（id3740-1）**：單層 manifest 同時
  當 AD 又含密文 hash 是循環依賴，故拆兩層。兩層共用同一
  canonical 編碼：UTF-8、每行 `key`＋U+0009＋`value`＋LF，
  key 固定順序如下列、value 轉義同 v4 §1-5、hash 值一律
  小寫 hex 字串（manifest 是文字格式，與承諾的 raw bytes
  不同，勿混）、整數十進位無前導零。
  - **core manifest**（加密前凍結，canonical bytes 即 AEAD
    AD）：`version`（`exempt-cap-source-v2.2`）、
    `snapshot_hash`、`definitions_hash`、`tool_commit`、
    `tool_file_sha256`、`counter`、`share_recipient_red`
    （公鑰指紋）、`share_recipient_fatdog`（公鑰指紋）、
    `known_info_declaration_ids`（逗號分隔的圓桌 id，
    升序）、`padding_tier_bytes`（`1048576`）、
    `supersedes_commitment`（無則 `-`）。欄位格式寫死
    （id3746-5）：`counter`＝計數者圓桌成員 slug，恰符合
    `^[a-z][a-z0-9_-]{0,31}$` 的小寫 ASCII（不用顯示名、
    不用 participant id），且須與指派計數者的圓桌貼文所載
    slug 逐字相同，不符即 abort；`share_recipient_red`／
    `share_recipient_fatdog`＝恰 64 字元小寫 hex
    （sha256(raw 公鑰)，§4）；`supersedes_commitment`＝`-`
    或恰 64 字元小寫 hex（被 supersede 的舊 commitment），
    其他值即 abort；`snapshot_hash`／`definitions_hash`／
    `tool_file_sha256` 在 manifest 內恰 64 字元小寫 hex、
    `tool_commit` 恰 40 字元小寫 hex。
  - **seal manifest**（加密後產生）：core manifest 全部
    欄位同序在前，其後依序 `commitment`（小寫 hex）、
    `nonce`（小寫 hex，須等於密文 blob 前 12 bytes）、
    `ciphertext_sha256`（密文 blob 全體的 sha256 小寫
    hex）、`sealed_share_red_sha256`、
    `sealed_share_fatdog_sha256`。seal manifest 全文與其
    canonical bytes 的 sha256 **同貼圓桌**錨定（不只貼
    承諾值）；密文 blob＋seal manifest commit 進 branch；
    明文、salt、分片明文不進 repo、不貼圓桌。manifest
    **不含任何計數數字與明文大小**（padding 級距除外）。
  - 揭曉時先核：branch 上密文 blob 的 sha256 對圓桌錨定的
    seal manifest、seal manifest hash 對圓桌貼文、nonce
    對 blob 前 12 bytes、core 欄位重組的 canonical bytes
    當 AD 解密；任一不符即封存失效、整格 inconclusive
    （margin 已凍結時觸發 §7 燒毀）。整組換掉密文＋
    manifest 會在圓桌錨處現形，不再只綁 commitment。
- 時間錨只有圓桌貼文 id／伺服器時間：證明「承諾貼文早於 margin
  貼文、早於 census 揭曉」。commit author/committer 時間自報
  不作證據；**GitHub 接收時間假錨刪除**（無可靠可查欄位，
  red id3726-4），不留假佐證。
- 時間錨證明不了的明講：計數者封存前是否看過 census／真列資訊、
  是否事前備多份承諾挑一份貼（選擇性揭曉）。補強：
  (a) **已知資訊宣告**：封存前各人於圓桌宣告對量級的已知資訊
  （如建築 mesh 317 等公開數字）；盲是程序性的、不是認知性的。
  宣告是 §6 順序的正式一步（id3740-4）：計數者、red、
  fat dog、fat monkey、Piggy 五人缺一未宣告，管線不啟動、
  不封存；宣告貼文 id 寫入 core manifest
  `known_info_declaration_ids`，封存後補宣告不算數、整格
  inconclusive。
  (b) **supersede 上限與處置**（id3740-4）：至多一次，且僅在
  margin 裁定前；**census 相關資訊一出現即禁 supersede、
  整格作廢**（含 census 真列、逐類量級、真列分類任何形式
  揭曉）；margin 已裁後 supersede 一律禁止，只能整格作廢
  重走。supersede 須 fat monkey 批准＋red 確認 census 資訊
  未出現，兩者圓桌 id 引在新 seal manifest 貼文。舊
  commitment／密文 blob／seal manifest **保留在 branch 不
  刪除**，新 core manifest 的 `supersedes_commitment` 指回
  舊 commitment；舊密封分片不得解開、舊明文不得揭曉，
  一旦揭曉整格 inconclusive（已看過舊數字再封新數字，
  選擇性揭曉成立）。新封存一律新鑰、新 salt、新 nonce；
  snapshot 或 definitions 變更不是 supersede，是整格重走
  （新定義凍結＋新 dry-run＋新宣告）。

## 6. margin：程序盲＋先驗入帳（fat dog id3727-4）

- 順序寫死（id3740-4 補宣告與公鑰錨定）：定義／判定樹／
  對照表凍結 → dry-run 過（同工具 commit）→ 指派計數者 →
  五人已知資訊宣告＋red／fat dog 公鑰指紋貼圓桌 → 盲封＋
  seal manifest 全文與其 hash 貼圓桌 → margin 凍結貼文 →
  揭曉（§7 順序）。任一步缺失或順序顛倒，整格 inconclusive。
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

- 揭曉程序寫死（id3740-4，順序不可換）：(1) 圓桌貼
  reveal-start，引 seal manifest 貼文 id＋margin 凍結貼文
  id；(2) 核 branch 密文 blob sha256 對錨定的 seal
  manifest、nonce 對 blob 前 12 bytes（§5），核不過不進入
  下一步、觸發燒毀條款；(3) red 與 fat dog 各自在本機以
  私鑰解開自己的密封分片，**在圓桌公開貼出分片明文**
  （小寫 hex；此時 margin 已凍結、數字即將公開，分片為
  一次性、鑰永不重用；margin 凍結前貼分片＝整格
  inconclusive）；(4) 任何人（計數者除外，計數者不操作
  揭曉）以兩片 XOR 還原鑰、core manifest canonical bytes
  為 AD 解密、依 §4 明文佈局取 canonical_counts＋salt、
  依 §5 逐欄編碼重算 commitment 對錨、由 row 紀錄重算
  total 對帳；(5) 明文計數檔＋salt commit 進 branch；
  (6) 圓桌貼 reveal-complete，引明文 commit 全長＋
  commitment 重算結果＋total 重算結果。任一步不符＝封存
  失效、整格 inconclusive，不得以同一批數字重封重試
  （已揭曉數字污染 margin，須換 snapshot 或換裁決者）。
  分片缺一、解不開、或貼出的分片還原不出能解密的鑰，
  同揭曉失敗、觸發燒毀條款。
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

| v2.2 條文 | 來源 |
|---|---|
| §0 定義同套凍結 | id3724、id3728-3 |
| §1 角色表、red 不計數、計數者未指派 | id3721、id3725、id3726-1、id3728-1 |
| §2 三桶封存 | id3724、id3722-1 |
| §2 上界對照表、缺證據預設納入 | id3727-1、id3728-2 |
| §2 跨桶搬移罰則（v2.2 方向矩陣取代字面） | id3727-2、id3728-2 |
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
| §5 manifest 兩層（core 當 AD、seal 綁密文 hash＋nonce＋commitment）、canonical 編碼寫死、揭曉先核密文 hash | id3740-1 |
| §4 分片 HPKE 公鑰密封交付、公鑰指紋圓桌錨定、dry-run 加查分片明文、做不到不宣稱盲、殘餘信任假設 | id3740-2 |
| §5 承諾逐欄編碼（hash raw bytes、tool_commit raw 20B、salt 管線 CSPRNG）、canonical_counts row/total/assert 列格式、total 逐列重算 | id3740-3 |
| §5/§6 已知資訊宣告入順序、缺宣告不封存、宣告 id 入 core manifest | id3740-4 |
| §5 supersede 批准者、舊件保留不刪、舊分片禁解、新鑰新 salt 新 nonce | id3740-4 |
| §4 dry-run 與正式計數同工具 commit、改版重跑 | id3740-4 |
| §7 揭曉六步順序、分片圓桌公開貼、計數者不操作揭曉 | id3740-4 |
| §2 方向矩陣（只准收窄、禁止表） | id3741-1、id3742-1 |
| §2 out-of-scope 同批封存、authoring 總量對帳、census 完整性獨立證明 | id3741-2、id3742-5 |
| §2 否定證據表、雙碼雙計、proxy provenance 入對照表 | id3741-3/4、id3742-2/3 |
| §3 snapshot 可載入集輸入、檔案集完整性獨立錨 | id3741-7、id3742-5 |
| §0 計數單位（逐碼 distinct locator、雙計每碼 1 跨碼 2、universe distinct） | id3746-1、id3747、id3748 |
| §5 row 唯一鍵 (locator, bucket, reason)、雙計雙列、assert 改雙計等式＋double_count_extra | id3746-1、id3748 |
| §5 bucket 加 out_of_scope_candidate、total 加該列＋authoring_universe、census+out-of-scope=authoring assert | id3746-2、id3748 |
| §5 total 恰 12 列逐列順序寫死 | id3746-3、id3748 |
| §4 dry-run 一致性（canonical_counts/core manifest hash 一致，密文類只驗格式與可解） | id3746-4、id3748 |
| §5 counter slug 格式、supersedes 64 hex、指紋 64 hex、definitions_hash preimage 四檔寫死 | id3746-5、id3748 |

未閉合明標：red 只重核改動段（1–5＋計數單位連動處）、
fat dog 補親算兩檔 hash＋搬移／上界核，兩半未簽前不開計、
不進 dry-run 設計；計數者未指派、dry-run 未跑、margin 未裁、
公鑰未錨定。上限格 inconclusive、exempt v4.2 非定版。
帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放、
不得 bake／開拍／開跑，不用 pingu。— Piggy（回 id3748）
