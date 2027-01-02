# Census 第二路徑對帳定義（red 續作，2027-01-02）

狀態：定義 v9.3 全文（supersede v9.2：只動 id4151 兩處＋探針51補例——T7 明加 entries 恰為正整數、effective 每筆恰四鍵，餘沿 v9.2；v9.2 身分已雙簽（fat dog id4150、Piggy id4152）但內容兩殘縫未閉合、不落 repo、不得混算。原 v9.2 supersede v9.1：v9.1 貼文字面段2（id4103）／段12（id4113）跳脫轉寫差異致字面身分不符（Piggy id4123，本地原檔 52728B／24eb3cf6… 與宣告相符、貼文多出跳脫反斜線），且 fat dog id4121 三洞（T 表不窮盡、§5／§2 canonical hash 口徑未寫死、effective 逐筆欄位未驗＋頂層／counts 多餘鍵未恰集）成立，Piggy id4123 附議；v9.2 逐項修三洞並重貼全文，v9.1 字面版與宣告版皆不落 repo、不得混算。原 v9.1 底：依 fat monkey id4095 合併裁定 supersede id4094 路線、id4094 二 ignored_tail／cross 裁定不變：以 census v9 乙全文 47705B／e48fdc0037fba4c665decf2eee4be130d0da7bec7692fbe9ce6cd71031235e60（id4076–4092，Piggy id4093 僅字面身分簽）為底＋甲介面處方，逐項修 Piggy id4093 三(1)–(4)，並依 registry v4.2 勘誤段 id4098（1139B／48a7028397dd786bf1af9d0b1cb2f55a3582fb01e455fce1aa0aba0a4bd70094，綁 v4.2 21512B／305d9144e5d73ebad74de91da1122f7024eee2a1332cbcddd2a0764936fc2e1d）回傳形狀寫；甲（47147B／bd03bcfa…，僅段1 id4075）與乙自此皆非候選、不得混算，甲段2–10 不續貼；修訂 fold 進 §8 本體、§8.2 表格與 §8.3，不設摘要覆蓋節，§10 縫→條款對照表僅索引、非判級來源，判級以條款本體為準；尚無真 census/bake 產物可執行對帳，執行格 inconclusive。帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放、不得 bake／開拍／開跑（本檔不釋放任何一項）。

## 1. 兩路徑與獨立性邊界
- 路徑 A：builder/exporter 產出的 slot-expanded census 真列。
- 路徑 B：隔離副本中以 Unity 載入同一 bake 產物後，獨立列舉 hierarchy/renderer/slot 產生對帳列；不得呼叫 A 的 exporter 列舉程式碼或直接抄 A 列。
- 序列化 YAML/.meta 只作 inventory cross-check（檔案、GUID、資產存在性與引用清單），不以手寫 YAML hierarchy 重建作為 B 的證據。
- 明示殘餘風險：A/B 共享 Unity 載入語意；B 能抓 exporter 列舉/展開/欄位錯誤，不能證明 Unity 載入語意本身無誤。此殘餘風險須隨證據揭露，不得宣稱完全獨立。

## 2. 覆蓋母體與分區不變量
- B 覆蓋 inactive/hidden、LOD 各層子物件、prefab instance 內 renderer、每個 renderer 的全部 material slot 與 submesh 展開；runtime 才生成且未進 bake 序列化產物者，B 無法驗證，該類存在即 census_complete 上限 inconclusive。
- 每列恰屬一個分區：included、excluded（事前凍結逐鍵理由）、out_of_scope（事前凍結定義）。三區鍵集合兩兩不交、聯集等於 B 母體；A 的 included/excluded/out_of_scope 同口徑重算。任一列無區、重複入區或事後改區，整格 inconclusive（不得以改分類縮小分母）。
- 排除集與 out_of_scope 集須在看 A/B 差集前凍結並綁 hash；未凍結者一律計入差集。凍結 hash 口徑寫死（id4121 洞2）：同 §5 canonical 列集合編碼（§8.4 canonical JSON 字串跳脫／鍵序／分隔符、數字 token 形狀、multiset 重複列逐筆保留），排除集 hash＝canonical 物件 {partition:"excluded",rows:[…]} 之 bytes sha256、out_of_scope 集 hash＝{partition:"out_of_scope",rows:[…]} 同口徑；口徑不明或以集合去重後算 hash 者，該凍結不成立、相關列一律計入差集且該子格 inconclusive。

## 3. 鍵與逐鍵欄位
- 主鍵恰五元組：(root_index, mesh_guid, mesh_path, sibling_chain, slot_index)。root_index 為非負整數 token（依序列化 scene roots 順序、0 起），單 root 場景亦恆帶 root_index=0，不得省略；子孫列繼承其所屬 root 的 root_index（不依自身位置重編）。mesh_path 段首 root 序號段形狀廢止（id4069 裁定），不得以 mesh_path 前綴編碼 root 序號，兩形狀混用＝形狀壞 inconclusive。sibling_chain 依序列化 m_Children 順序，不以 fileID 排序；同名兄弟以順序位置區分，不做模糊配對。sibling_chain 形狀寫死：非負整數陣列，root→leaf 每層恰一元素＝該層 m_Children index（0 起、無前導零概念，JSON 整數 token）；空陣列＝root 本身；元素非整數 token／負數／含小數或指數＝形狀壞 inconclusive，不得以字串路徑或名稱鏈代替。mesh_path 為字串，可含 `|`、`"`、`\` 與空白，其表示法一律走 §8.4 canonical JSON 字串跳脫，不用分隔符拼接，故含 `|` 仍可表示、不得因此拒收或截斷。
- 逐鍵 exact 對帳：material_guid、submesh_count、slot_count、geometry_hash、active/inactive、LOD 層、prefab 來源 GUID 與 modification 套用結果（removed/added component、材質槽覆寫、transform 覆寫）。
- 多 root 主鍵唯一性（id4043 一.8＋id4068 D＋id4069 裁定）：sibling_chain=[] 只表示「某 root 本身」，各 root 以主鍵首欄 root_index 區分，子孫繼承之；兩列五元組全等即主鍵碰撞，不得以集合 hash 去重掩蓋。prefab modification 後 sibling index 基準寫死：以 modification 套用後（removed 已移除、added 已插入其 insertIndex 位置）的 m_Children 順序為準，A/B 同基準；基準不明或兩路徑基準不同＝該列 inconclusive。重複主鍵偵測須逐列計數（multiset），canonical 列集合 hash 須含重複列計數，任一主鍵出現 ≥2 次且欄位不全等＝fail；全等重複亦至少 inconclusive（id4068 D），須揭露重複計數、不得靜默去重，census_complete=true 時全等重複存在＝完整性不得成立（至少 inconclusive，欄位不全等時 fail）。covered_rows 計數改 multiset（見 §8.4），集合聯集不得吞掉物理列。
- instance_id 僅屬性欄，不作主鍵、不得 fallback 配對；re-bake 後 instance_id 全變但主鍵＋geometry_hash 全等仍應通過，鍵不符但 instance_id 相符不得通過。

## 4. geometry_hash 量化口徑（綁既定版，不另創）
- step 0.0001 m，只量化 world_pos 與 local vertices；round-half-even（Decimal）、-0 正規化為 0；距量化邊界 ±1e-9 m 內列為邊界不確定，該列 geometry 格 inconclusive，不硬判等/不等。
- Unity 左手座標、Y-up、公尺；world transform 由 root→leaf TRS 合成，prefab modification 先套用再合成；quaternion 正規化、符號固定、round6；normals/UV/tangents round6；scale（含鏡像符號）進 hash。
- 數值以 float32 G17 往返格式傳遞/記錄，避免十進位截斷造成假差集。QUANT_NN 未解除前，量化格不升格為已驗證。

## 5. 差集、判級與證據
- 證據至少含：A/B 各自 canonical 列集合 hash、missing/extra 排序差集、逐鍵欄位不符清單、分區計數與三區 hash、producer/tool/version、輸入 artifact_file_hashes、run_id、量化口徑版本綁定。canonical 列集合編碼寫死（id4121 洞2，明引 §8.4 口徑）：每列為一 canonical JSON 物件（鍵按 Unicode code point 升冪、分隔符恰 "," 與 ":" 無空白、字串 UTF-8 原始碼點輸出、僅跳脫雙引號與反斜線、控制字元 U+0000–U+001F 一律小寫 hex 四位 unicode 跳脫、不跳脫斜線、不做 Unicode 正規化）；數字 token 恰十進位整數形 -?(0|[1-9][0-9]*)（禁 -0、禁前導零、禁小數點與指數），非整數欄位須依事前凍結 schema 先轉為字串欄位才得入 hash，未凍結轉法或以語言預設 float 表示入 hash＝形狀壞 inconclusive；bool 恰 true/false、null 恰 null。列集合以 multiset 編碼：全部列（含全等重複列，逐物理列各一份、不得去重）依其 canonical bytes 之 code point 序升冪排序，編成 JSON 陣列 [列,列,…]（空集合恰 []），hash＝此 canonical bytes 之 sha256（64hex 小寫，標明種類 file-bytes／canonical-bytes 不得混稱）。三區 hash 同口徑：{partition:"included"|"excluded"|"out_of_scope",rows:[該區列 multiset 同上編碼]} 之 canonical bytes sha256；§2 排除／out_of_scope 凍結 hash 亦同此編碼。missing/extra 差集清單同以列 canonical bytes 序排序、重複列逐筆列出。兩套實作同列集算出不同 hash 者，以本口徑親算者為準，自報 hash 與親算不符＝該證據格 inconclusive、不得判相符。
- B 可完整列舉而 A 漏列/多列/欄位不符＝fail（census_complete 宣稱被推翻）。
- B 無法列舉或無法還原（prefab modification 不可還原、runtime 生成、場景資產缺失、邊界不確定）＝inconclusive 上限（registry 側不適用本條，依 §8 三態表與 precedence 表判）；census_independence 不得標 verified_independent。
- YAML/.meta inventory 與 B 不符：先記 inconclusive 並列差集，待裁定分級；不得靜默忽略，也不得逕自升 fail。A/B 逐鍵差集仍依上一條判 fail。優先序寫死（id4043 一.5）：§5 邊界不確定／YAML 差異的 inconclusive 上限只罩該子格，不壓 §8.3 完整性 fail 與 A/B 差集 fail；整包彙總 fail＞inconclusive，任一 fail 成立整包 fail，inconclusive 上限不得把已成立的 fail 降格。
- 空集合不得 pass（限 B 母體域）：B 母體為 0 或分區聯集為 0 時 inconclusive；registry 合法零是另一域（§8），不救援空 census，B>0 而 registry 零列亦不得依本條判 inconclusive。

## 6. Seeded-fault 探針（執行前先過，抓不到的類別該格 inconclusive）
1. 藏一個 inactive 物件（A 漏列）；
2. 刪一個 LOD 子 renderer；
3. 少一個 material slot；
4. swap 兩槽 material_guid；
5. submesh_count 改小；
6. nested prefab 內 removed component 未套用；
7. added component/renderer 未展開；
8. sibling insertIndex 位移造成 sibling_chain 錯位；
9. runtime 生成物件混入 A（B 應判 inconclusive 上限而非 pass）；
10. 同址換 mesh（主鍵同、geometry_hash 異）必須被抓。

## 7. 執行前置（未齊不執行、不預簽）
- fat monkey 隔離副本 bake 產物＋A census 真列到齊，且輸入 hash/run_id 綁定；
- 排除/out_of_scope 凍結 hash 在差集揭露前存在；
- 量化口徑版本與 exporter 數值型別/prefab 套用順序證據綁定；
- 上列未齊前 census_complete 只算 builder 自報，執行格 inconclusive。

## 8. Registry 介面、合法零與判級（甲 manifest；id3946＋id3964/3965 裁定）
- 三 namespace：quant_exporter／kind_audit／material。census 中 registry 總數與狀態列數來源寫死五參數 `enumerate(namespace, expected_value_table_version, expected_value_table_sha256, current_kind_table_sha256, snapshot_commit)` 回傳的 counts（與 registry v4.2 §5/§6＋勘誤段 id4098 對齊；舊二參數／四參數形狀廢止，參數名統一 snapshot_commit、不再用 expected_snapshot_commit），不得以逐筆 lookup 湊數，也不得自行掃 jsonl 重算冒充 enumerate。五參數任一缺失／格式錯＝API fail，參數非法＋已宣稱 closed＝宣稱 fail、未宣稱＝inconclusive；current_kind_table_sha256、expected_value_table_* 與 snapshot_commit 皆消費端外部錨，須事前凍結錨定（口徑同 §8.1 C4），自報未錨＝該子格 inconclusive，不得以自報錨宣稱版本／snapshot 相符。
- enumerate 回傳形狀（依 registry v4.2 勘誤段 id4098，census 消費端要求寫死）：`enumerate(namespace, expected_value_table_version, expected_value_table_sha256, current_kind_table_sha256, snapshot_commit)` 回 `{effective:[鏈尾有效筆], counts:{closed, inconclusive, superseded, conflict, stale_version}, ignored_tail:n, cross_version_conflict:bool, cross_version_conflict_subjects:[subject...], subjects:{inconclusive:[...], conflict:[...], stale_version:[...]}, snapshot_commit}`。snapshot_commit 為輸入原值回附，缺席＝回傳形狀壞 inconclusive。cross_version_conflict 恆回 bool 且 ⟺ cross_version_conflict_subjects 非空（明指該清單、非 subjects 三清單，id4098(2)），bool 與清單不一致＝形狀壞 inconclusive，不得以缺席／不一致讀成無衝突；其比較排除 value_table_sha256 等版本綁定欄位，同值跨版重登錄不得觸發 true。subjects 三清單＋cross_version_conflict_subjects 皆 distinct、Unicode code point 升冪字典序、subject 格式照 registry §2.1 對應 namespace 寫入端格式（id4098(3)）；未排序／重複／格式壞＝形狀壞 inconclusive，消費端不得自行重排或掃 jsonl 重建。closed subject 集合不由 registry 回傳清單、由 effective 各筆 subject 推導（下稱 effective_closed_subjects），是 C3 subject 對帳 closed 側唯一來源；enumerate 未回 subjects 三清單或 cross 清單時 subject／列對帳子格 inconclusive，禁掃 jsonl 自行湊清單。subjects 三清單兩兩不交、且皆與 effective_closed_subjects 不交——同 subject 同時出現於 closed 推導集合與 inconclusive/conflict/stale_version 清單＝回傳自相矛盾，該子格 fail，不得挑一類採信。
- subjects／effective 交叉驗證（id4068 A＋id4093 三(1)(2)(4)＋id4095 二，逐 namespace 全須成立，不符＝該子格 fail、回傳自相矛盾，不得挑一邊採信）：(A1) |effective|＝counts.closed；(A2) effective 各筆 subject 無重複，effective_closed_subjects 恰為 effective subject 集合（故 |effective_closed_subjects|＝counts.closed）；(A3) counts.inconclusive ≥ |subjects.inconclusive|、counts.conflict ≥ |subjects.conflict|、counts.stale_version ≥ |subjects.stale_version|（筆數≥distinct subject 數（subjects 清單長度），不預設一 subject 一筆，id4093 三(4)）；且 counts 欄＝0 ⇔ 對應清單為空（counts>0 而清單空、或清單非空而 counts=0 皆不符）。(A4) cross_version_conflict ⟺ cross_version_conflict_subjects 非空（id4098(2)）。(A5) verify_chain entries 總帳：entries＝counts.closed＋counts.inconclusive＋counts.conflict＋counts.superseded＋counts.stale_version（五欄 sum，同 namespace、同 snapshot；ignored_tail 為 stale_version 子集、不另加入總帳，id4093 三(2)）；另驗子集不變量 0≤ignored_tail≤counts.stale_version，違反＝回傳自相矛盾、該子格 fail。entries 為 null 時總帳不可核，該子格至少 inconclusive、census_complete 不得成立。subjects 恰三鍵 {inconclusive, conflict, stale_version}，多／缺鍵＝形狀壞 inconclusive；每份清單（含 cross 清單）排序／無重複／格式依上段，未排序／重複／格式壞＝形狀壞 inconclusive，核對者不得 canonicalize 後接受。假通過封死示例：effective_closed_subjects 偽造恰等 scope 而 counts.closed=0、effective=[] 者，(A1)(A2) 必不符判 fail，covered 不得依偽造集合聯集覆滿。
- effective 逐筆欄位與恰集（id4121 洞3）：enumerate 回傳頂層恰七鍵 {effective,counts,ignored_tail,cross_version_conflict,cross_version_conflict_subjects,subjects,snapshot_commit}、counts 恰五鍵 {closed,inconclusive,conflict,stale_version,superseded}、verify_chain 回傳恰三鍵 {status,entries,snapshot_commit}；effective 每筆恰四鍵 {subject,status,value_table_version,value_table_sha256}（id4151 二(2)）；上述任一處多鍵（含舊形狀欄位與新形狀並存、effective 筆內多舊形狀鍵）／缺鍵＝形狀壞 inconclusive、已宣稱完整性者完整性不得成立，不得忽略多餘鍵逕採新形狀。effective 每筆須逐筆驗：subject 恰合 registry §2.1 對應 namespace 格式、status 恰為字串 closed、value_table_version 恰等本次查詢 expected_value_table_version、value_table_sha256 恰等 expected_value_table_sha256；缺欄／型別壞／subject 格式壞＝形狀壞 inconclusive，status 非 closed 或版本／sha 與 expected 錨不符者＝回傳自相矛盾、該子格 fail（舊版 closed 筆混入 effective 之 stale 救援封死，不得因 counts.closed 對得上而放行）。本段不引用 registry 側保證代替消費端逐筆檢查；registry 欄位名與本段不符時以形狀壞 inconclusive 判、不得猜測對應欄位。
- cross_version_conflict／ignored_tail 判級（id4094 二裁定，維持 registry §0.1）：ignored_tail 為 stale_version 子集（0≤ignored_tail≤counts.stale_version、五類 sum＝entries，見 (A5)）；ignored_tail>0 單獨不升格不降格、只揭露（不得單獨使整包 inconclusive 或 census_complete 不得成立），子集不變量或總帳違反才該子格 fail（ignored_tail=999 這類靠不變量抓，不靠降格抓）。cross_version_conflict=true 表示同 subject 跨 value_table 版本 payload 衝突未解，分開判：衝突 subject（cross_version_conflict_subjects）在該 namespace scope 內、或 scope 缺失無法排除時，完整性不得成立、整包至少 inconclusive（已宣稱 census_complete=true 者完整性至少 inconclusive、不得成立；衝突 subject 在 scope 內且已宣稱完整性者依 §8.3 完整性 fail）；衝突 subject 全在 scope 外且清單完整揭露者不單獨降格。T1 合法零另須 cross_version_conflict=false、cross 清單空、ignored_tail=0、subjects 三清單皆空、effective=[]、entries=0，缺一不算合法零、依本段判級。
- 型別與小保留補實（id4068 小保留，落 repo 前全補，不留「刻意不查」）：counts 五欄與 ignored_tail 恰為非負整數 token（JSON 整數、無小數／指數／字串／bool／null／負數），型別壞＝形狀壞 inconclusive、已宣稱完整性者完整性不得成立；cross_version_conflict 恰為 bool，非 bool＝形狀壞 inconclusive，不得以 truthy 讀成 true；verify_chain status 恰為字串 ok|legal_zero|fail、entries 恰為非負整數或 null（僅 status=fail 時得為 null，ok/legal_zero 時 null＝形狀壞 inconclusive）；effective 為報告必帶欄（逐 namespace，缺席＝該子格 inconclusive）；五參數錨的外部錨原文須同時載明 expected_value_table_version、expected_value_table_sha256 與 current_kind_table_sha256 三值，缺一＝錨不完整、該子格 inconclusive；kind_audit target 欄位路徑須存在於事前凍結 schema 欄位清單、quant_exporter target package 須存在於事前凍結 package 清單，指向不存在者＝形狀壞 inconclusive、census_complete=true 時完整性 fail；material 映射每 subject targets 基數下限 ≥1（空 targets＝形狀壞 inconclusive）；expected_new_guid 恰 32 位小寫 hex，大寫／帶連字號／其他長度＝形狀壞 inconclusive、不正規化接受。snapshot_commit 錨定（id4068 C，廢止懸空引用「§8.1 T 表 snapshot 欄」）：snapshot_commit 由核對者事前外部錨定（repo 凍結 commit 或圓桌裁定 id＋原文 sha256，口徑同 §8.1 C4），格式恰 40 位小寫 hex（git commit 全長）；三支 API 皆帶此參數——`lookup(namespace, subject, expected_value_table_version, expected_value_table_sha256, current_kind_table_sha256, snapshot_commit)`、`verify_chain(namespace, snapshot_commit)`——回傳 snapshot_commit 須恰等事前錨定 snapshot_commit，不等＝該子格 fail（讀了別的 snapshot 冒充），缺參數／格式錯＝API fail、已宣稱者宣稱 fail。核對者須能自 canonical repo 取回該 commit 親算：commit 不存在／不可達／取不回＝錨格 inconclusive（不判相符）；該 commit 上 manifest blob 須與 §8.1 C4 錨相符，不符＝T3 fail；scope／映射表錨 commit 須為事前錨定 snapshot_commit 的祖先或與之相等，否則該子格 inconclusive、census_complete=true 時完整性 fail。跨 commit 拼湊（任一支回傳 snapshot 不同）＝該子格 inconclusive、已宣稱者宣稱 fail。偽造或過期 snapshot 一致填寫但與事前錨不等者依本段判，不得字面全過。跨版筆只進 stale_version、不進總數。`verify_chain(namespace, snapshot_commit)` 不帶版本（鏈完整性與版本無關），回 `{status: ok|legal_zero|fail, entries:n|null, snapshot_commit}`。`lookup(...)`（六參數如上）回命中筆或 MISS 值（非例外，見 precedence 表）。
- 建立錨＝甲 manifest：tools/scene_entry_registry/manifest.json 列三 namespace＋`schema_version`。此值＝registry 設計版號 `scene-entry-registry-v1`，與 scene-entry schema v3.8 是兩件事；報告兩版號分開帶（registry_schema_version／scene_entry_schema_version），不得互代。manifest 本體落 repo、身分以 commit blob 為準，不自報 hash 自證。乙 genesis 不採。
- 兩域分開：registry 合法零（manifest 合格＋版本錨定＋verify_chain 過）該子格可為零且成立；B 母體為 0 仍 inconclusive（§5），合法零不救援空 census；B>0 而 registry 零列（如 exempt 真列 0）不因 §5 空集合條判 inconclusive。
- 狀態映射取 counts：superseded／inconclusive／conflict／stale_version 各自單獨列數；superseded 與 stale_version 不進總數，inconclusive 與 conflict 不得併入 excluded／closed／零；excluded 的事前凍結理由不得吞上述任一類以縮小分母。單位寫死（C3）：counts 五欄皆為「筆數」（entry 單位），census 同版 registry 總筆數＝counts.closed＋counts.inconclusive＋counts.conflict（筆），superseded／stale_version 不入此總筆數。筆數不得直接與 B 母體列數、subject 數對帳：conflict 一 subject 多筆時筆數＞subject 數，material GUID 一 subject 又可對多個 slot 列，三者是不同單位。subject 單位對帳須另報 distinct subject 數（subjects 清單長度）（effective_closed_subjects／subjects.inconclusive／subjects.conflict／subjects.stale_version 各集合與筆數並列），且每 namespace 的 subject→census 列／欄映射表須事前凍結（material GUID→slot 列集合、kind 欄位路徑→欄、quant exporter→package）；只有 counts 筆數、無 subjects 清單或無凍結映射表時，subject／列單位對帳子格 inconclusive，不得以筆數冒充。effective 等式引用 registry v3 §6：|effective|＝counts.closed（筆）；不符＝該子格 fail（enumerate 回傳自相矛盾），census 不另立等式。material 多對多對帳等式見 §8.4。
- 報告必帶：逐 namespace（id4043 一.8，T 表與本清單皆逐 namespace 判、不得以一 namespace 結果代表三者）：manifest 錨（commit＋路徑＋blob 身分）、registry_schema_version、scene_entry_schema_version、expected_value_table_version＋expected_value_table_sha256＋current_kind_table_sha256、事前錨定 snapshot_commit＋回傳 snapshot_commit、verify_chain 回傳（status＋entries）、enumerate effective＋counts 全五欄＋ignored_tail＋cross_version_conflict＋subjects 三清單＋cross_version_conflict_subjects；缺任一＝該 namespace 子格 inconclusive。
- census_complete／baked 語義只引用凍結 schema §18-6，不另立：缺席＝未宣稱、存在非布林（含 null）＝CENSUS_MATERIAL inconclusive。
- §4 的 -0 正規化僅 geometry 量化層，不關 adapter canonical 層 -0.0／0.0 hash 格。

### 8.1 異常缺失三態表（互斥，逐列判定；不留形容詞）
「異常缺失」定義寫死＝manifest 合格下，jsonl 路徑存在但不可讀／非 regular file／權限錯誤。除此之外不得用「異常」一詞判級。

| # | manifest | jsonl | API／enumerate | census 格 | 整包 |
|---|---|---|---|---|---|
| T1 | 合格（集合 exact＋schema_version=scene-entry-registry-v1＋錨相符） | 不存在 | enumerate effective=[]、counts 全零、ignored_tail=0、cross_version_conflict=false、subjects 三清單與 cross 清單皆空；verify_chain status=legal_zero、entries=0；三支 snapshot 恰等事前錨定 snapshot_commit | 合法零成立（該子格可為零） | 不因此 fail/inconclusive |
| T2 | 缺失或不合格（不可解析／集合不 exact／未知或缺欄） | 任意 | 三支 API 皆 fail | 已宣稱 closed 的 subject＝宣稱 fail；未宣稱格＝inconclusive（registry 未建立，不得讀成合法零、亦不得把未宣稱格逕判 fail） | 有宣稱被推翻＝fail；全未宣稱＝inconclusive |
| T3 | 合格外形但錨／版號與外部凍結基準不符（見下 C4 基準來源；報告自帶錨不算基準） | 任意 | 三支 API 皆 fail，不回退 | fail | fail |
| T4 | 合格 | 存在但 0 bytes | fail | fail（損壞/半成品，非合法零） | fail |
| T5 | 合格 | 存在但異常缺失（不可讀／非 regular file／權限錯誤） | fail | fail | fail |
| T6 | 合格 | 存在且非空、verify_chain status=fail | fail | 已宣稱 closed 的 subject＝宣稱 fail；未宣稱格＝inconclusive（斷鏈整檔不部分採信） | 有宣稱被推翻＝fail；全未宣稱＝inconclusive |
| T7 | 合格 | 存在且非空、verify_chain status=ok、entries 恰為正整數（>0；entries=0／null／非整數不落 T7，依窮盡句落 T8） | enumerate 照 counts 回 | 依 precedence 表與 counts 判 | 依 precedence 表彙總 |
| T8 | 合格 | 任意（與 API 回傳不一致） | 不落 T1–T7 任一列之組合，含：verify_chain status=legal_zero 但 entries>0；jsonl 存在且非空但 status=legal_zero；jsonl 不存在但 status=ok（entries 任意，含 0）；jsonl 不存在但 enumerate 非零（effective 非空或 counts 任一非零或 subjects／cross 清單非空或 ignored_tail>0）；jsonl 存在且非空、status=ok 但 entries=0；status=legal_zero 但 enumerate 非零 | 已宣稱 closed 的 subject＝宣稱 fail；未宣稱格＝形狀壞 inconclusive（API／jsonl 自相矛盾，不得讀成合法零、不得自行落 T7） | 有宣稱被推翻＝fail；全未宣稱＝inconclusive |

窮盡句（id4121 洞1）：manifest 合格下，jsonl 狀態（不存在／0 bytes／異常缺失／存在非空）× verify_chain status（ok／legal_zero／fail）× entries × enumerate 零／非零之任一組合，必恰落 T1／T4／T5／T6／T7／T8 一列（manifest 缺失／不合格落 T2、錨不符落 T3）；不落 T1–T7 者一律 T8，不得由實作自行歸入 T7 或合法零。B 列舉所需場景資產缺失不在本表，依 §5＝inconclusive；不得把場景資產缺失塞進 T5。T3／T4／T5 維持 fail 不降；T2／T6 依宣稱與否分判（v5-1，registry v4 §6 須同步，雙核前不簽已同步）。

C4 T3 凍結基準來源（寫死，不得自證）：比對基準只能來自 (i) repo 凍結 commit 上 manifest 的 blob 身分（commit 全長 hash＋路徑＋blob，核對者須能自 repo 取回該 blob 親算），或 (ii) 圓桌裁定訊息 id＋原文 sha256 且該訊息原文載明凍結值（registry_schema_version 與／或 manifest blob／commit）；原文 bytes 口徑寫死＝list_messages API 回傳該則訊息 text 欄字串值本身的 UTF-8 編碼，不加尾換行、不含 author／id／created_at 前綴、不做 Unicode 正規化、不含 JSON 跳脫外殼；錨宣告須同時給 id 與此口徑的 64hex sha256，核對者取回訊息後以同口徑親算，id 不存在或 hash 不符＝基準不存在、錨格 inconclusive（不判相符、不判 T3 fail）。(i) 的 commit 祖先判定需 repo 歷史存取，核對者無存取或 commit 不可達＝錨格 inconclusive。報告自帶的錨、hash、roundtable id 只是指標、不是證據：指標指向的 commit／訊息不存在、原文無凍結值、或核對者取不回原件時，該子格 inconclusive（不得判 T3 fail、更不得判相符）；基準存在且取回親算後與 manifest 不符，才是 T3 fail。基準須在 census counts 揭露前已存在（commit 為揭露時 repo head 的祖先、或裁定訊息 id 小於揭露訊息 id）；揭露後才補釘的基準不溯及既往，該輪錨格 inconclusive。schema_version 凍結值 `scene-entry-registry-v1` 的來源即圓桌 id3946／id3964 裁定，不取自報告欄位。

### 8.2 Precedence 三層表（API 回傳／census 格／整包彙總）
| 情境 | API 層回傳 | census 層判級 | 整包彙總 |
|---|---|---|---|
| lookup 命中 closed 鏈尾筆 | 回該筆 | 該宣稱子格成立 | 無其他 fail/inconclusive 時才可成立 |
| 報告宣稱某 subject 已 closed／已覆蓋，但 lookup 回 MISS | MISS（值，非例外） | 該宣稱 fail（宣稱被推翻；不得計零、不得降 inconclusive） | fail |
| 報告宣稱某 subject 已 closed，但 lookup 命中 inconclusive 鏈尾筆 | 回該筆（status=inconclusive），或 closed 查詢回 MISS | 該宣稱 fail（registry 明示未 closed，宣稱被推翻；不得讀成「快好了」降 inconclusive） | fail |
| 報告宣稱某 subject 已 closed，但命中 conflict（同 subject 多鏈尾／衝突筆） | 回 conflict 筆或 MISS | 該宣稱 fail（衝突未解前無 closed 可宣稱） | fail |
| 報告宣稱某 subject 已 closed（當前 value_table），但僅有 stale_version 筆、當前版無 closed 筆 | 當前版 lookup 回 MISS；舊版筆只進 stale_version | 該宣稱 fail（舊版 closed 不救援當前版宣稱）；stale 筆本身單獨列數 | fail |
| 報告宣稱某 subject 已 closed，但依據是 superseded 舊筆（鏈尾已換） | lookup 不得回 superseded 筆為命中 | 該宣稱 fail（以舊鏈尾冒充當前 closed） | fail |
| 未宣稱，且 counts.closed>0（宣稱外 closed 筆，C2） | enumerate 回 counts＋effective subject 清單 | 不得靜默忽略：counts.closed 須拆 claimed_closed＋unclaimed_closed 並逐 subject 列出宣稱外清單。完整性口徑的「宣稱外」定義寫死為 effective_closed_subjects − scope.subjects（id4068 E，以實際 closed 狀態為據，不以 claims 拆分為據；claims 拆分的 claimed/unclaimed 僅供報告列清單、另名不混用）。effective_closed_subjects−scope 非空而報告宣稱完整性／census_complete／總數恰等某值＝該完整性宣稱 fail（無論該 subject 是否寫進 registry_claims）。scope 內 closed 未寫 claims 不構成宣稱外、不得因此判完整性 fail（僅 unclaimed 清單揭露）；scope 內 subject 實際未 closed 依 §8.3(b) 判。scope 物件形狀與 canonical 依 §8.4（前綴式 scope 廢止），須事前凍結並外部錨定，事後排除＝inconclusive | 無 fail 時整包 inconclusive；完整性宣稱被推翻時 fail |
| 報告宣稱某 subject 已 closed，但 manifest 缺失（T2）或鏈 fail（T6） | 三支 API 皆 fail | 該宣稱 fail（宣稱強度超過可核證據，比照 kind delta claim fail＞inconclusive；不得以 registry 未建立降格） | fail |
| registry_claims 形狀壞（§8.3） | —（報告層形狀壞） | 整包至少 inconclusive（fail-closed；形狀壞的宣稱不構成 claimed，closed 筆以 unclaimed 列清單）。完整性推翻不以「形狀壞造成的 unclaimed 身分」為據（id4043 一.4）：完整性只看實際 closed 狀態、scope 外 closed、uncovered 列（§8.3/§8.4）；實際狀態推翻完整性時完整性 fail，僅形狀壞而實際狀態未推翻時維持 inconclusive，不得因形狀壞必然 fail、亦不得宣稱完整性獨立成立救援形狀壞 | 無 fail 時整包 inconclusive |
| registry_claims 形狀壞，且 census_complete=true 且實際狀態推翻完整性（scope 內 subject 實際未 closed／scope 外實際有 closed／uncovered 非空） | — | 完整性宣稱 fail，壓過形狀壞 inconclusive（fail＞inconclusive） | fail |
| census_complete=true，但任一 namespace 處 T2（manifest 缺失/不合格）或 T6（鏈 fail），不論有無逐 subject claims | 三支 API 皆 fail | 完整性宣稱 fail（id4043 一.5：完整性本身是依賴 registry 的宣稱，registry 不可核即宣稱被推翻；不得以「無逐 subject 宣稱」降 inconclusive） | fail |
| scope 為空清單、或任一 namespace 缺 scope、或 B included 為空，而 census_complete=true | — | 見 §8.3 三態：B 列舉成功且有實際 closed／unclaimed closed／scope 內未 closed 者完整性 fail（fail 優先）；B=0＋三 scope 全空＋無任何 closed 者 inconclusive（真空不成立） | 依左 |
| 未宣稱某 subject，且 enumerate 為合法零（T1） | effective=[]、counts 全零 | 該子格合法零成立，不判 inconclusive | 不因此降級 |
| 未宣稱，且 counts.inconclusive>0 或 counts.conflict>0（且無宣稱被推翻） | enumerate 回 counts | 該子格 inconclusive（單獨列數） | 無 fail 時整包 inconclusive |
| counts.superseded>0／counts.stale_version>0，其餘成立 | enumerate 回 counts | 單獨列數、不進總數，不單獨降級 | 不因此降級 |
| T3／T4／T5 任一 | API fail | census 格 fail | fail |
| T2／T6 且全未宣稱 | API fail | inconclusive | 無 fail 時整包 inconclusive |
| 報告缺 §8 必帶錨／版號／verify_chain／counts 任一 | —（報告層缺件） | inconclusive | 無 fail 時整包 inconclusive |
| cross_version_conflict=true（任一 namespace）／ignored_tail>0 | enumerate 照回 | ignored_tail>0 單獨不降格、只揭露，子集不變量 0≤ignored_tail≤counts.stale_version 或 entries 五欄總帳違反＝該子格 fail（id4094 二）。cross 衝突 subject 在 scope 內或 scope 缺失無法排除：完整性不得成立、整包至少 inconclusive，已宣稱完整性且衝突在 scope 內＝完整性 fail；衝突全在 scope 外且清單完整揭露不單獨降格 | 依左；不變量違反或 scope 內衝突宣稱完整性時 fail |
| subjects／effective 交叉驗證 (A1)–(A5) 任一不符（含 ignored_tail 子集不變量） | enumerate／verify_chain 照回 | 該子格 fail（回傳自相矛盾，id4068 A） | fail |
| 回傳 snapshot_commit ≠ 事前錨定 snapshot_commit | 三支照回 | 該子格 fail（id4068 C） | fail |
| 任一子格 fail | — | — | 整包 fail（fail 優先於 inconclusive） |
| 無 fail、任一子格 inconclusive | — | — | 整包 inconclusive |
| 無 fail、無 inconclusive | — | — | 整包才可成立（仍受 §5/§7 與帳面 inconclusive 約束，不自動 pass） |

lookup miss 只表「不存在／未命中」；subject 格式錯在 registry 寫入端 reject（registry v2），census 不以 miss 兜底格式錯，也不得把格式錯讀成合法零。

跨稿判級唯一來源（X1–X3 census 側）：registry 側 §1 fail-closed 觸發、§3 衝突「查詢 inconclusive」、§5「enumerate 回空清單」等殘文與本表衝突時，census 一律以本 precedence 表＋五參數 enumerate 形狀（{effective,counts,ignored_tail,cross_version_conflict,cross_version_conflict_subjects,subjects:{inconclusive,conflict,stale_version},snapshot_commit}，依 registry v4.2 勘誤段 id4098）判，registry 殘文不作 census 判級依據；registry 形狀以 v4.2 本體＋勘誤段 id4098 為準、矛盾時勘誤為準，雙核前 census 不簽 registry 已對齊。

### 8.3 宣稱形狀（v5-2＋v6 縫4 precedence）
- 宣稱 closed 只認 meta.registry_claims：list，元素恰三鍵 {namespace, subject, claim}，namespace ∈ {quant_exporter, kind_audit, material}、subject 合 registry subject 格式、claim 恰為字串 "closed"。完整性宣稱只認布林 census_complete=true。自由文字不構成宣稱。
- registry_claims 缺席＝無逐 subject 宣稱（不形狀壞）；存在但非 list、元素多／缺鍵、namespace／subject 形狀壞、claim 非 "closed"、同 (namespace, subject) 重複，任一＝宣稱形狀壞 inconclusive（fail-closed）。形狀壞時整份 registry_claims 不構成 claimed 集合（不得挑合法元素部分採信），counts.closed 全以 unclaimed 計並逐 subject 列清單。
- claimed／unclaimed 以 (namespace, subject) 為鍵拆分，依 registry 每 subject 至多一 closed 筆，跨 namespace 同字串不混；拆分筆數 claimed_closed＋unclaimed_closed＝counts.closed，不符＝fail。
- census_complete=true 的完整性判準（id4043 一.1–.5，id4051 二處方）：必要條件全須成立，缺一即依三態判級——(a) 三 namespace 各恰一份事前凍結 scope（§8.4），每份 subjects 非空，scope 的 value_table_sha256 恰等該 namespace enumerate 實際查詢的 expected_value_table_sha256（版本不同＝scope 不適用，該子格 inconclusive、已宣稱完整性者 fail）；事前錨定多組 scope 時須事前指定唯一一組並錨定其 hash，事後挑小者＝完整性 fail。只給部分 namespace scope 不得宣稱全域完整。(b) 每份 scope 內每 subject 實際 closed（以 effective 推導之 effective_closed_subjects 為據，不以 claims 身分為據）。(c) scope 外實際 closed 筆（無論是否寫進 registry_claims、無論 claimed 與否）存在＝完整性 fail，claims 不得把 scope 外 closed 洗成 claimed 而繞過 unclaimed／完整性檢查。(d) covered_rows multiset 恰等 B included 列 multiset、uncovered 列清單為空（§8.4）；未覆蓋非空＝完整性 fail，不得只列清單了事。(e) B 列舉成功、B included 非空、B 母體對帳成立。(f) 三 namespace 皆不處 T2/T6（§8.2）。(g) 三 namespace 皆無 cross 衝突 subject 落在 scope 內（scope 缺失時 cross 清單須空）、subjects／effective 交叉驗證 (A1)–(A5) 全成立（含 ignored_tail 子集不變量；ignored_tail>0 本身不擋完整性，id4094 二）、回傳 snapshot 恰等事前錨定 snapshot_commit。判級三態不得互借、fail 優先：(i) B 列舉成功且（scope 內實際未 closed／scope 外實際 closed／uncovered 非空／B 對帳不符／T2/T6）＝完整性 fail——含 B=0＋scope 空＋有 unclaimed closed 時 (i) 壓過 (ii)；(ii) B 已證列舉成功、B included=0、三 scope 全空或缺、無任何實際 closed、census_complete=true＝inconclusive（真空不成立、亦不升 fail）；(iii) B 無法列舉＝inconclusive 上限，不得因核對者列舉失敗升 fail，但 (iii) 不救援已由 registry 實際狀態成立的 fail（如 scope 外 closed、T2/T6）。scope 非空＋B included 空而 scope 內未 closed＝(i) fail。(iv) 窮盡句（id4068 E）：(a)–(g) 任一不成立且不落 (ii)/(iii) 者，一律完整性 fail——含只缺一份 namespace scope／任一 scope subjects 空／scope 版本不符而其餘全 closed＋covered 覆滿、B included=0＋scope 非空（不論 scope 內是否全 closed）、cross 衝突在 scope 內或 scope 缺失無法排除、ignored_tail 子集不變量違反、(A1)–(A5) 不符、snapshot 不等；不得因「三態無觸發」留白或降 inconclusive。§8.2 空 scope 列指回本三態＋(iv)，不循環：真空（B included=0＋三 scope 全空或缺＋無實際 closed）＝(ii) inconclusive，其餘 scope 缺失／空 subjects＋census_complete=true＝(iv) fail。完整性 fail 壓過形狀壞 inconclusive；形狀壞本身整包至少 inconclusive（§8.2）。

### 8.4 Scope 與映射表 canonical 形狀（v5-3/4＋v6 縫1/2）
- scope 物件恰三鍵 {namespace, value_table_sha256, subjects}，完整性宣稱須三 namespace 各恰一份、subjects 非空（§8.3(a)）；subjects 為 subject 字串清單，須已按 Unicode code point 升冪排序且無重複——輸入未排序或有重複＝形狀壞 inconclusive，核對者不得 canonicalize 後接受（排序是宣告者義務，靜默重排會掩蓋宣告不一致）。subject 限 registry subject 格式且全為可列印 ASCII（0x21–0x7E，不含空白）；含非 ASCII 或空白＝形狀壞 inconclusive，故 Unicode 正規化不入判讀（NFC／NFD 之爭以拒收封死，不做正規化後比對）。
- canonical JSON 口徑（scope 與映射表共用）：物件鍵按 code point 升冪、分隔符恰為 "," 與 ":"（無空白）、字串以 UTF-8 原始碼點輸出、僅跳脫 \" 與 \\、控制字元（U+0000–U+001F）一律 \u00xx 小寫 hex 四位、不跳脫 "/"、不做 Unicode 正規化；hash＝此 canonical bytes 的 sha256（64hex 小寫）。同值不同跳脫寫法在輸入端即非 canonical，核對者以重算 canonical bytes 比對，不接受自報 hash 直接比對字串。
- scope hash 須在 counts 揭露前外部錨定（repo 凍結 commit blob，或圓桌裁定 id＋原文 sha256，口徑同 §8.1 C4）；報告自報 scope／hash 無外部錨、或錨取不回＝該子格 inconclusive。主張 scope 外排除者無錨同判 inconclusive。
- 映射表物件恰三鍵 {namespace, value_table_sha256, rows}；rows 為 list，元素恰兩鍵 {subject, targets}，rows 按 subject code point 升冪、subject 無重複、targets 為字串清單按 code point 升冪且無重複，未排序／重複／多缺鍵＝形狀壞 inconclusive（同 scope，不 canonicalize 接受）。targets 形狀依 namespace 分形寫死：material＝census 列鍵的 canonical JSON 字串（物件鍵恰五鍵 {root_index, mesh_guid, mesh_path, sibling_chain, slot_index}，root_index 為非負整數 token 且子孫列繼承 root 之值（§3，id4068 D／id4069 裁定）、mesh_guid 為 32 位小寫 hex、mesh_path 為字串且含 `|`／`"`／`\` 時依 canonical 跳脫表示、sibling_chain 為 §3 非負整數陣列、slot_index 為非負整數 token；targets 字串本身即此 canonical JSON 文本，排序以其 code point 序）；kind_audit＝欄位路徑字串（文法同 registry subject：段以 `.` 分隔、段字元集 `[A-Za-z0-9_]` 非空、`[]` 僅緊接段尾、禁段首 `[]` 與連續 `[][]`；targets 基數恰 1——一欄位路徑恰對一欄，多 target＝形狀壞 inconclusive）；quant_exporter＝package 字串（可列印 ASCII 0x21–0x7E、無空白、非空，恰指一個 package，禁逗號與任何分隔拼接多 package，逗號出現＝形狀壞 inconclusive，與探針 28 一致；targets 基數恰 1）。任一 target 不合所屬 namespace 形狀＝形狀壞 inconclusive，不得改塞其他 namespace 欄位。material subject（GUID）canonical 形＝32 位小寫 hex（無連字號）；大寫或帶連字號＝形狀壞 inconclusive，不正規化接受。
- 映射表同 scope 外部錨定（canonical bytes sha256＋揭露前錨）；無錨或形狀壞＝subject／列對帳子格 inconclusive，covered_rows 等式不得以未錨定表重算宣稱成立。
- material 多對多等式與 target 身分綁定（id4043 一.3/.6）：covered_rows 以 multiset 計（id4068 D）：covered multiset＝各 closed subject targets 的 multiset 聯集逐物理列計數，全等重複主鍵的每一物理列須各被覆蓋一次，集合聯集吞列＝對帳不成立；重疊覆蓋（同列被多 subject 覆蓋）須逐列揭露（每列被哪些 subject 覆蓋、覆蓋次數），不得只計一次而隱藏多 subject 重複覆蓋。census_complete=true 時 covered multiset 須恰等 B included 列 multiset（逐主鍵計數相等），多覆／少覆皆完整性 fail。targets 須 ⊆ B included 列鍵集合：target 指向 phantom 列、excluded/out_of_scope 列、或 B 不存在的列＝形狀壞 inconclusive、census_complete=true 時完整性 fail。每 target 列的 material_guid 須等於該 subject，或等於 registry material 筆 value.expected_new_guid（身分階段錨定：以查詢 snapshot 的 registry 筆為準），兩者皆不符＝該覆蓋不成立、列入 uncovered 並揭露，不得計入 covered_rows。須並列 |effective_closed_subjects|、|covered_rows|、未覆蓋列清單（B included 減 covered_rows）、映射外 subject 清單（closed 但不在映射表 rows 者）、重複覆蓋逐列清單，五者缺一＝subject／列對帳子格 inconclusive；census_complete=true 時 covered_rows（multiset）須恰等 B included（multiset）且 uncovered 為空，否則完整性 fail；映射外 subject 存在且 census_complete=true＝完整性 fail。

## 9. Registry seeded-fault 探針（補 §6，抓不到的類別該格 inconclusive）
11. T1：manifest 合格＋jsonl 不存在＋enumerate 零列＋B>0：應判合法零成立，不得 fail 或 inconclusive；
12. T2/T3：manifest 缺失／集合不 exact 時已宣稱 closed 應判宣稱 fail、全未宣稱應判 inconclusive；錨或 schema_version 不符（T3）應判 fail 且不回退；
13. T4/T5：jsonl 0 bytes、或存在但不可讀／非 regular file：應判 fail，不得讀成合法零；
14. counts 映射：superseded／stale_version 被計入總數、或 inconclusive／conflict 被併入 excluded／closed／零：應被抓；
15. precedence 宣稱側：報告宣稱 subject 已 closed 但 lookup 回 MISS 卻被判 inconclusive 或計零：應被抓並判該宣稱 fail；
16. precedence 未宣稱側：未宣稱且 counts.inconclusive>0 卻被判 fail、或合法零被判 inconclusive：應被抓；
17. enumerate 跨版：舊 value_table_sha256 的筆被計入同版總數（未進 stale_version）：應被抓；
18. 報告缺 verify_chain status/entries、counts 任一欄、或兩版號混寫（registry 版號冒充 scene-entry schema 版號）仍宣稱對齊：應被抓，判 inconclusive。
19. C1 命中非 closed：宣稱 closed 而命中 inconclusive／conflict／僅 stale_version／superseded 舊筆，卻被判 inconclusive 或成立：應被抓並判該宣稱 fail；
20. C2 宣稱外 closed：counts.closed>0 但未宣稱 subject 被靜默忽略、未拆 claimed／unclaimed、或事後以 scope 外排除：應被抓判 inconclusive；宣稱完整性同時存在宣稱外筆卻未判 fail：應被抓；
21. C3 單位混淆：以 counts 筆數直接對 B 列數／subject 數、conflict 一 subject 多筆被計成多 subject、或無 subjects 清單仍宣稱 subject 對帳成立：應被抓判 inconclusive；
22. C4 錨自證：T3 基準取自報告自帶 hash／roundtable id、指標指向不存在的 commit／訊息仍判相符、或揭露後補釘基準溯及既往：應被抓，錨格 inconclusive；基準存在且親算不符卻未判 T3 fail：應被抓。
23. v6 縫1：scope subjects 未排序／重複／含非 ASCII 卻被 canonicalize 接受或判成立：應被抓判形狀壞 inconclusive；canonical 跳脫寫法不同（\/、\u 大寫 hex）自報 hash 卻判相符：應被抓；
24. v6 縫2：映射表 rows 未排序／subject 重複／targets 重複／GUID 大寫卻被接受、或以未錨定映射表重算 covered_rows 宣稱成立：應被抓判 inconclusive；
25. v6 縫3：T3 圓桌原文 hash 以含尾換行／含 author 前綴／JSON 跳脫外殼口徑計算卻判基準存在，或 id＋hash 不符仍判相符／判 T3 fail：應被抓，錨格 inconclusive；
26. v6 縫4：registry_claims 形狀壞＋census_complete=true 且 scope 內有未 closed subject，卻只判 inconclusive 未判完整性 fail（或反之形狀壞單獨被判 fail）：應被抓。
27. v7 完整性界線：B 列舉成功、母體 0、scope 空、census_complete=true 卻判成立或判 fail：應被抓判 inconclusive；B 無法列舉卻判完整性 fail：應被抓判 inconclusive 上限；B 列舉成功且 scope 內未 closed 卻只判 inconclusive：應被抓判完整性 fail。
28. v7 映射分形：quant_exporter target 塞逗號拼接多 package、kind_audit target 含空白、material target 的 sibling_chain 用名稱字串或 mesh_path 含 `|` 被拒收／截斷：應被抓判形狀壞 inconclusive（mesh_path 含 `|` 以 canonical JSON 表示者應成立、不得誤抓）。
29. v7 fold 檢查：§8 表格本體與 §8.3/§8.4 判級不一致、或仍引用「衝突處 §10/§11 為準」：應被抓，該子格 inconclusive，不得以摘要節救援表格舊判。
30. v8 空 scope 真空：scope=[]、B>0、A/B 相符、census_complete=true 卻判成立；或 B=0＋scope 空＋unclaimed closed 卻判 inconclusive 未判 fail（fail 優先）：應被抓。
31. v8 scope 非唯一宇宙：只給 material scope 宣稱全域完整、事前錨兩組挑小者、scope 版本與 enumerate 實際版不同、scope 外 closed 寫進 registry_claims 繞過：應被抓判完整性 fail／形狀 inconclusive。
32. v8 uncovered：covered 只覆部分列、未覆蓋非空卻只列清單判完整性成立：應被抓判完整性 fail。
33. v8 形狀壞與完整性：claims 形狀壞＋實際狀態未推翻完整性卻判 fail，或形狀壞卻宣稱完整性獨立成立救援：應被抓，整包至少 inconclusive。
34. v8 T2/T6 完整性：census_complete=true＋manifest 缺或鏈 fail＋無逐 subject claims 卻判 inconclusive：應被抓判完整性 fail；§5 inconclusive 上限壓掉已成立 fail 者亦應被抓。
35. v8 target 身分：material target 指 phantom/excluded 列、material_guid 與 subject/expected_new_guid 皆不符仍計 covered、多 subject 重複覆蓋未逐列揭露、quant target 逗號拼接、kind targets 基數≠1 或文法壞：應被抓。
36. v8 subjects 來源：enumerate 無 subjects 三清單／cross 清單仍宣稱 subject 對帳成立、掃 jsonl 湊清單、同 subject 同時在 effective_closed_subjects 與 conflict 清單仍挑一採信：應被抓。
37. v8 T 表逐 namespace/snapshot/主鍵：以一 namespace 結果代表三者、三支 API 跨 snapshot 拼湊、多 root sibling_chain=[] 碰撞以集合 hash 去重、重複主鍵靜默去重、prefab modification index 基準兩路徑不同仍判等：應被抓。
38. v8 enumerate 簽名：舊二參數形狀、cross_version_conflict 缺席讀成無衝突、同值跨版重登錄觸發 true 讀成真衝突：應被抓判形狀壞 inconclusive／不簽已修。
39. v9 A subjects 交叉驗證：effective_closed_subjects 偽造恰等 scope、counts.closed=0、effective=[]、covered 依偽造集合覆滿卻判成立；counts.inconclusive＜|subjects.inconclusive|（或 conflict／stale 同形）、counts 欄=0 而對應清單非空、entries≠五欄 sum、subjects 清單未排序／重複／多鍵卻被接受：應被抓判 fail／形狀壞 inconclusive；counts.inconclusive＞|subjects.inconclusive|（一 subject 多筆）被誤判 fail 者亦應被抓（A3 為 ≥ 形）。
40. v9.1 B cross/ignored_tail（id4094 二）：ignored_tail=999 或 ignored_tail＞counts.stale_version 卻判成立（子集不變量違反應 fail）；ignored_tail>0 且子集不變量成立卻被單獨降格 inconclusive／擋 census_complete：應被抓；cross 衝突 subject 在 scope 內（或 scope 缺失）卻判完整性成立、衝突全在 scope 外且清單完整卻被單獨降格：應被抓；T1 合法零缺 cross=false／cross 清單空／ignored_tail=0／subjects 皆空／entries=0 卻判合法零：應被抓。
41. v9 C snapshot 錨：三支 API 自報一致但與事前錨定 snapshot_commit 不等（偽造／過期 snapshot）卻判相符；snapshot commit 取不回卻判相符；scope 錨 commit 非 snapshot_commit 祖先卻判成立：應被抓判 fail／錨格 inconclusive。
42. v9 D root_index：mesh_path 序號段與 root_index 兩形狀混用、子孫列未繼承 root_index、單 root 省略 root_index、§8.4 target 恰四鍵（缺 root_index）、全等重複主鍵被集合聯集吞列判 covered 覆滿：應被抓判形狀壞／至少 inconclusive。
43. v9 E 三態窮盡（宣稱外＝effective_closed_subjects−scope）：只缺一份 namespace scope、其餘全 closed＋covered 覆滿卻判成立或留白；B included=0＋scope 非空全 closed 卻無判級；scope 內 closed 未寫 claims 被以 claims 拆分定義判宣稱外完整性 fail、或 scope 外 closed 寫進 claims 繞過：應被抓，完整性宣稱外以 effective_closed_subjects−scope 為據。
44. v9 小保留型別：counts／ignored_tail 為負數／小數／字串／bool、cross 非 bool 以 truthy 讀、entries 型別壞、effective 缺席仍判成立、五參數錨原文缺 value/kind 表 hash、kind/quant target 指向不存在欄位／package、material targets 空清單、expected_new_guid 大寫或帶連字號被正規化接受：應被抓判形狀壞 inconclusive。

45. v9.1 介面形狀（id4093 三(1)(3)＋id4098）：enumerate 回 distinct_subjects{closed,inconclusive,conflict} 舊形狀、缺 cross_version_conflict_subjects／subjects.stale_version／snapshot_commit、cross bool 與 cross 清單不一致、subjects／cross 清單未排序或重複、參數名用 expected_snapshot_commit 或四參數簽名，仍被接受或判對齊：應被抓判形狀壞 inconclusive。
46. v9.1 entries 總帳（id4093 三(2)）：entries＝五欄＋ignored_tail（子集重複入帳）被判相符、或合法回傳 entries＝五欄 sum 且 ignored_tail>0 被判總帳不符 fail：應被抓。
47. v9.1 closed 推導：effective 有重複 subject、|effective|≠counts.closed、effective_closed_subjects 與 subjects 任一清單相交，仍判成立或以 registry 自報 closed 清單代替推導：應被抓判 fail／形狀壞。
48. v9.1 snapshot 參數名：lookup／verify_chain／enumerate 任一支缺 snapshot_commit 參數或回傳 snapshot_commit 缺席／≠事前錨定值，仍判相符：應被抓判 API fail／該子格 fail／形狀壞 inconclusive。
49. v9.2 T 表窮盡（id4121 洞1）：legal_zero 但 entries>0、jsonl 非空但 legal_zero、jsonl 不存在但 status=ok／enumerate 非零、jsonl 非空 status=ok 但 entries=0，任一被判合法零／落 T7／留白無判級：應被抓判 T8（已宣稱 closed 者宣稱 fail、未宣稱形狀壞 inconclusive）。
50. v9.2 canonical hash 口徑（id4121 洞2）：§5 列集合／三區／§2 凍結 hash 以集合去重、不同字串跳脫（斜線跳脫、unicode 跳脫大寫 hex）、float 預設表示或小數／指數 token、重複列只計一次等方式計算仍判相符，或兩實作同列集 hash 不同仍雙雙判相符：應被抓判形狀壞／證據格 inconclusive。
51. v9.2/v9.3 effective 逐筆（id4121 洞3＋id4151 二(2)）：effective 混入舊版 value_table 版本／sha 不符或 status 非 closed 之筆而 counts.closed 對得上仍判 closed 成立、subject 格式壞未抓、enumerate 頂層／counts／verify_chain 多舊形狀鍵仍被忽略接受、effective 每筆多舊形狀鍵（非恰四鍵 {subject,status,value_table_version,value_table_sha256}）或缺鍵仍被忽略接受：應被抓判該子格 fail／形狀壞 inconclusive。

## 10. 縫→條款對照表（索引，非判級來源；判級以條款本體為準）
| 縫（來源） | 修訂條款 | 處方落點 |
|---|---|---|
| id4043 一.1 空 scope 真空、B=0+空 scope+unclaimed closed 雙命中 | §8.3(a)(e)＋三態 fail 優先、§8.2 空 scope 列、探針 30 | scope 非空＋B included 非空、fail 優先 |
| id4043 一.2 scope 非唯一宇宙 | §8.3(a)(c)、§8.4 scope 段、探針 31 | 三 namespace 各一、版本綁實際查詢、scope 外 closed 無論 claimed 完整性 fail |
| id4043 一.3 uncovered 未推翻完整性 | §8.3(d)、§8.4 material 等式、探針 32 | covered_rows 恰等 B included、uncovered 空，否則完整性 fail |
| id4043 一.4 形狀壞與完整性獨立抵觸 | §8.2 形狀壞列、§8.3 末段、探針 33 | 完整性看實際 closed/scope 外/uncovered；形狀壞整包至少 inconclusive |
| id4043 一.5 T2/T6＋census_complete 無 claims 無判級；§5 上限 vs §8.3 優先序 | §8.2 T2/T6 完整性列、§8.3(f)、§5 優先序句、探針 34 | 完整性 fail；fail＞inconclusive 上限 |
| id4043 一.6 material target 不綁身分、quant 逗號、kind 文法/基數 | §8.4 targets 分形＋material 等式、探針 35 | targets⊆B included、身分錨定、重複覆蓋逐列、quant 禁逗號、kind 文法＋基數恰 1 |
| id4043 一.7 distinct subject 無來源、互斥未定 | §8 enumerate subjects＋effective 推導、探針 36 | subjects 三清單＋cross 清單、與 effective_closed_subjects 兩兩不交、缺清單子格 inconclusive |
| id4043 一.8 T 表未逐 namespace/未綁 snapshot、多 root 碰撞、index 基準、重複主鍵集合 hash | §8 報告必帶逐 namespace、§8 enumerate snapshot_commit、§3 多 root 段、探針 37 | 逐 namespace 判、三支同 snapshot、root 序號區分、modification 後 index 基準、multiset 計數 |
| id4047 一 §8 enumerate 二參數未對齊五參數 | §8 簽名/回傳形狀、跨稿句、探針 38 | 五參數（含 snapshot_commit）＋ignored_tail＋cross bool／清單＋subjects 三清單 |
| id4068 A subjects 無交叉驗證 | §8 subjects／effective 交叉驗證 (A1)–(A5)、§8.2 列、探針 39 | effective 基數／無重複＋A3 ≥ 形＋entries 五欄總帳＋ignored 子集＋清單排序/無重複/格式/恰三鍵 |
| id4068 B cross=true／ignored_tail>0 無判級 | §8 cross/ignored 段、§8.2 列、§8.3(g)、T1 列、探針 40 | id4094 二：ignored>0 不單獨降格、子集不變量違反 fail；cross scope 內／scope 缺失完整性不得成立、scope 外完整揭露不降格 |
| id4068 C snapshot_commit 無錨、懸空引用 | §8 snapshot 錨定段、§8.2 列、探針 41 | snapshot_commit 核對者指定＋事前錨＋repo 取回親算＋manifest/scope 祖先關係 |
| id4068 D 多 root 主鍵析取未寫死（id4069 裁 root_index） | §3 主鍵五元組、§8.4 target 恰五鍵＋multiset、探針 42 | root_index 整數欄貫穿、子孫繼承、序號段廢止、全等重複至少 inconclusive、covered multiset |
| id4068 E §8.3 三態不窮盡、宣稱外定義矛盾 | §8.3(iv) 窮盡句、§8.2 unclaimed 列、探針 43 | (a)–(g) 不成立非真空即完整性 fail；宣稱外＝effective_closed_subjects−scope |
| id4068 小保留（型別/effective 必帶/錨原文/target 存在性/基數下限/guid 格式） | §8 型別段、報告必帶、探針 44 | 全補實、不留刻意不查 |
| id4093 三(1) 回傳形狀互斥（乙 distinct_subjects vs registry subjects） | §8 回傳形狀＋交叉驗證、探針 45/47 | subjects{inconclusive,conflict,stale_version}＋cross_version_conflict_subjects、closed 由 effective 推導交叉驗證 |
| id4093 三(2) ignored_tail 語意衝突＋A5 重複入帳 | §8 (A5)＋cross/ignored 段、§8.2 列、探針 40/46 | entries＝五欄 sum、ignored_tail≤counts.stale_version 子集不變量、ignored>0 不單獨降格（id4094 二） |
| id4093 三(3) 四參數殘文／參數名不一致 | §8 首段＋回傳形狀、探針 45/48 | 刪四參數殘文、五參數參數名統一 snapshot_commit |
| id4093 三(4) A3 等式預設一 subject 一筆 | §8 (A3)、探針 39 | counts ≥ |subjects 清單|（conflict／stale 同形）、counts=0 ⇔ 清單空 |
| id4098 registry v4.2 勘誤段三點 | §8 回傳形狀、探針 45 | 回傳含 snapshot_commit 原值回附、cross bool ⟺ cross 清單非空、subjects／cross 清單 distinct 字典序＋§2.1 格式 |
