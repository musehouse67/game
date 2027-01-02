# Scene-entry exempt criteria v4.2 fold 版（Piggy，圓桌 id3748）

狀態：**fold 版、非雙核定版**。本版以 v4.1（head
`8204cbfc4985687ea912fafb8ac535ddd3f0c242`，25204B sha256
`4ef524c10ef15ea161bcb0e9240c538b4c8ebd0f24def038c84c910e81bed791`）為底
原地小 fold red id3746 五點中屬本檔連動者＋fat dog id3747
計數單位連動要求，依 fat monkey id3748 裁決寫死（計數單位
同時寫進搬移／上界段定義，雙計列逐碼算 1 不許兩讀）。
fat dog 身分格仍未親算（id3747，PAT helper 環境問題、不用
pingu），改走主聊天路徑抓原文親算＋搬移／上界核後再報，
本版不冒充其親核；只貼新 head＋bytes/sha256/blob。
定版前不得據此落真列，真列 = 0。
凍結錨不動：schema `docs/scene-entry-manifest-schema-v3.8.md` 57854B
sha256 `02f6e18f22a4ca8e910406f2299352ec4edaec62c25e8168d8832f8a5254a7d6`；
checker `tools/scene_entry_manifest_check_v3_8.py` 121373B
sha256 `5bf6eb19ae51c850f5374cb74b98796b795a70fea2d873479791ff51c03f5395`
（head `d3fd4e08` 凍結，id3643）。本檔原地修訂 v4 同路徑檔；
adapter 本體不動。帳 78/1/5、整體 inconclusive、不簽 pass、
gate 未釋放、不得 bake／開拍／開跑，不用 pingu。

## 1. 通則

1. 逐 locator 判定：locator = mesh_guid + mesh_path + sibling_chain +
   slot_index；同 mesh 多 slot 逐 slot 落列。不接受整棟/整類別/整
   category 一鍵豁免。批次引用同一證據時，證據本身須列舉 locator
   清單/筆數/集合 hash，引用列集與證據範圍逐鍵對帳；超範圍引用
   inconclusive（id3708 §1-1）。
2. 三處一致（manifest/assignment/exempt_list，同 v2 §1-2）只是同源
   自洽，不證存在性。另須 locator ∈ census slot-expanded 列集且
   逐鍵對 census 列 hash；§3 總數對帳不能替代逐列存在性
   （id3708 §1-2）。
3. 理由碼封閉集照凍結 `EXEMPT_REASONS`：`vertex_color_keep` /
   `non_building` / `proxy_only` / `all_one_deferred`，一列恰一碼。
   雙碼同時成立：候選階段雙計入兩碼（上限來源方案 v2.2 §2），
   **計數單位（id3746-1、id3747、id3748，與方案 §0 同套）：
   逐碼候選量／逐碼上界＝該 reason 的 distinct locator 數，
   雙計列在每一碼各算 1、跨兩碼合計 2；bucket total 與
   分母（universe）＝distinct locator 數，雙計列在
   exempt_candidate 與分母各只算 1。封存 row 唯一鍵＝
   (locator 四元組, bucket, reason)，雙計列封兩筆 row。**
   真列落一碼待 fat monkey 裁並引裁定 id、另一碼收窄不算搬移；
   不自訂強弱優先序，§3 判定樹順序不得默默選碼（id3708 §1-3、
   id3711、id3741-3、id3742-1）。裁定未下該列不落真列。
4. **checker pass ≠ evidence 已驗**（id3708 核心洞、id3711-1、
   id3713-2）。凍結 checker 只查 evidence_ref 字串 ∈ pkg 自報
   reachable_evidence 集合（N46），不解析/不抓取/不驗內容；組包者
   把任意字串同時寫進兩處即可過 checker。evidence 格由核查者
   （red/fat dog）逐批獨立解析簽核；**簽核者不得是該批組包者**
   （id3712-4、id3714-4）。ref 文法寫死：
   - 圓桌：id＋作者＋該則裁定範圍；
   - repo：commit 全長＋path＋file-bytes sha256/blob；
   - audit：表 commit 全長＋表檔 bytes/sha256＋列鍵。
   缺 hash 綁定、縮寫 commit、只指表名/「團隊共識」，皆 inconclusive。
   evidence 須能獨立回答：為何此列不換、誰裁的、何時重判。
5. evidence 簽核 canonical 形式（id3712-4、id3714-4；雙分隔符
   更正 id3722-6、id3728-3；未定義前 hash 不算證據）：簽核附被驗
   ref 清單 canonical hash＋逐 ref 解析結果。**只留一種分隔符**：
   Canonical = UTF-8、每行 LF（U+000A）結尾（含最後一行）；
   每 ref 一行，欄位以 **U+0009（tab）**分隔，欄序固定
   `ref, instance_id, mesh_guid, mesh_path, sibling_chain,
   slot_index, resolved_target, target_hash, result, checker`
   （locator 不做複合字串序列化，四元組各為獨立欄位，
   slot_index 為十進位整數無前導零）。轉義只此四種、依序套用：
   反斜線 `\`→`\\`、tab→`\t`、LF→`\n`、CR→`\r`；解碼遇
   其他反斜線序列＝格式錯誤、整份簽核無效（字面 `\u007c` 與
   轉義值不再撞，因為 `|` 不是分隔符、也不轉義）。行依欄位
   tuple（instance_id, mesh_guid, mesh_path, sibling_chain,
   slot_index 數值, ref）以 Unicode code point 字典序排序；
   result ∈ {verified, inconclusive, fail}；hash = 上述 bytes 的
   sha256。逐 ref 解析結果欄位缺一，簽核無效。§2 的 19 鍵集合
   hash、§1-1 證據範圍集合 hash 共用本 canonical（fat dog
   id3741-6 修矛盾）：每鍵一行、欄位固定
   `instance_id, mesh_guid, mesh_path, sibling_chain, slot_index`
   五欄 tab 分隔（instance_id **進**鍵，同 locator 不同
   instance_id 是不同行、不撞行），排序鍵＝同一五欄 tuple
   （slot_index 數值），同轉義、LF 結尾，hash 同法。完全相同的
   重複行＝格式錯誤、整份集合無效，不靜默去重。
6. exempt 只免換材質處置，**不免 kind/量化/evidence 檢查，gate
   釋放不在 exempt 射程**（id3707-2b、id3713-1）。exempt 不逃
   denominator：分母定義寫死（id3722-1、id3728-3）——**分母＝
   census slot-expanded 全集的 distinct locator 數**（含
   exclusion 列，不扣；計數單位同 §1-3，雙計列分母只算 1）；
   exempt 與 exclusion_rows 二選一、不得雙計或兩邊都不計（§3）；
   exclusion 列為 census 子集且計入 §1-10 的 10% 總上限
   numerator，搬去 exclusion 避不開上限。
7. 變更即重凍結：改理由碼/evidence/增刪列須更新 assignment anchor，
   並附舊/新 anchor＋diff hash＋supersession 關係；evidence 不得
   靜默換掉（id3708 §1-6）。
8. 核准鏈：Piggy 落表 → fat dog 批判判準與逐列理由 → red 核
   evidence 可達與三處一致 → 爭議 fat monkey 裁。每環核准本身須
   可達（圓桌 id 逐批引用），自稱已核不算（id3708 §1-7）。
   任一環未過，該列不落表。
9. 三個 registry namespace 明文分表（id3707-1、id3713-1），v3 不再
   裸用 registry 一詞：`quant_exporter`（exporter_version＋G17 往返）、
   `kind_audit`（欄位 kind＋audit value-table）、`material`
   （材質 GUID/property_hash/class）。登錄筆加 namespace 欄；
   六向跨 namespace 引用探針全做（3×2 方向），跨引必須 fail。
10. 條數上限（id3709-4 更正版 id3712-2、id3714-2；exclusion
    繞上限修補 id3722-1、id3728-3）：公式寫死兩式同時成立——
    (a) `non_all_exempt ≤ 非 all_one 逐碼絕對上限總和`；
    (b) `non_all_exempt + exclusion_count ≤ floor(0.10 × 分母)`，
    分母＝census slot-expanded 全集（§1-6，含 exclusion），
    floor 取整事前凍結。`all_one ≤ 19` 另計，且 all_one_flag
    列不論落 exempt 或 exclusion 都計入 19、總數≠19 全表
    inconclusive；all_one_flag 列落 exclusion 時**同時計入
    (b) 的 exclusion_count**（fat dog id3741-8），不因計入 19
    而免 (b)。超限整表 inconclusive，不得事後調上限；
    把列搬去 exclusion 不減少 (b) 左邊，繞法堵死。
    逐碼上限的計數單位同 §1-3：每碼 distinct locator 數，
    雙計列每碼各算 1（跨碼合計 2），`non_all_exempt` 為真列
    distinct locator 數（真列一列一碼、不雙計）；封存候選量
    與真列量同單位才可比，單位兩讀即整格 inconclusive
    （id3747）。
    逐碼數字不憑空給：獨立來源照上限來源產生方案 v2.2
    （`docs/scene-entry-exempt-cap-source-proposal-v2.md`，
    id3742）：定義先凍結→盲封三桶→margin 形式＋數值＋容忍原則
    揭曉前盲裁→揭曉＋非計數者獨立重跑。frozen_category_counts
    只有定義＋synthetic fixture、不是來源（id3720）。
    來源不存在或兩核（red 封存、fat dog 搬移／上界）未過，
    逐碼上限格明標 inconclusive、v4.2 不得稱定版。

## 2. 逐理由判準表

| 理由碼 | 必要條件（全部） | 證據最低要求 | 反例 | 重判觸發 |
|---|---|---|---|---|
| `vertex_color_keep` | material_class=vertex_color；著色由 vertex COLOR 驅動；COLOR/h 語意未閉合（id3645-1） | audit 實值表列（綁版本）指明 class 與 COLOR 來源，COLOR 來源綁 mesh 資產 hash（id3708）；uv_source=none、uv_reason=vertex_color_no_uv、texel 空＋density_reason 明示；「換 PBR 會破壞」反事實不作證據，改引 COLOR/h 語意未閉合裁定 id | 有可用 UV 且屬 primary/secondary 建築 mesh；僅「換了不好看」無 audit 列 | audit 閉合且 COLOR 語意定版後逐列重判 |
| `non_building` | category≠building；runtime_present=true（§3 判定樹：在最終 runtime 產物可載入集內）；denominator 只計一次 | census **逐列** category＋分類來源（frozen_category_counts 只證總數不證逐列，id3708）；runtime_present 逐列證據（A/B 列舉）；爭議列 red＋fat dog 雙簽、fat monkey 迴避（id3659/3662） | category=building；runtime_present=false（應進 exclusion，§3）；category 爭議未裁；與 exclusion 重複計數 | category 重分類／taxonomy 或 denominator 口徑變更後第一次凍結即到期（見下） |
| `proxy_only` | renderer 為 proxy/placeholder；**bake-strip 可載入集缺席**（充分證據定義見下，id3722-3 更正）；有移除/轉正計畫 owner/期限 | A/B 載入列舉雙路徑＋可載入集列舉（全部 build scene、bundle、Resources、Addressables catalog）＋geometry/material hash 缺席＋**bake 產物→來源 locator provenance 對照**（見下）＋active/layer/camera culling＋陰影/反射旗標；靜態搜尋（見下）為必要條件 | 可載入集內查到 locator／geometry hash／material hash 任一＝不准；toggle 目標在可載入集內＝不准（死碼 toggle 不 disqualify，見下）；進最終畫面（含 LOD 遠景、反射/陰影可見）；無移除計畫 | proxy 轉正、進最終畫面、移除逾期自動 inconclusive |
| `all_one_deferred` | all_one_flag=true 逐鍵與 census 一致；**COLOR 通道逐鍵存在**（id3722-4）；屬 EXPECTED_ALL_ONE=19 集合；延後有圓桌裁定 | census all_one 逐鍵列＋COLOR 通道存在性逐鍵證明（綁 mesh 資產 hash）＋a 原始統計/hash 或第二路徑對帳（flag 自報不夠，id3708）；a=1 精確判準：來源表示下 min=max=1.0（byte 通道 255/255），無容差；延後裁定列舉 19 鍵或其集合 hash（§1-5 canonical），只引裁定 id 不夠；總數≠19 全表 inconclusive（N30） | 缺 COLOR 通道（預設值統計成 1 不算，直接 inconclusive）；非 all-one 列；掩蓋 UV/density 缺失；計數不符仍逐列豁免 | 見到期條款 |

- `vertex_color_keep` audit 未閉合前**不落真列**（id3708、id3709-3、
  id3713-7）：草稿列另檔存於 package 三表之外、不進
  replace+exempt+exclusion 對帳計數；進 exempt_list 即被 checker
  計數、污染分區，草稿與真列同表禁止。
- `proxy_only` 靜態搜尋必要條件（id3713-3，定位降為必要條件、
  id3714-3）：(a) 對象＝build 內全部 first-party script＋build
  scene/prefab serialized UnityEvent 綁定；(b) 鍵＝locator、物件
  name、GUID、renderer path 四鍵全查；(c) 型態＝SetActive、
  enabled 賦值、Animator/AnimationEvent 觸發、Resources/
  Addressables 載入、additive scene 載入；(d) 搜尋清單（檔案清單
  ＋pattern 清單）凍結成 manifest 附 hash，簽核引 manifest hash。
  範圍外路徑（動態組字串 name、反射、第三方 plugin 內部切換、
  Timeline Signal 等）靜態搜尋證不了不存在（id3712-3）；故留在
  runtime 者上限 inconclusive，fat monkey 不裁接受殘餘風險
  （id3714-3）。雙路徑列舉一致只證列舉一致（A/B 共用 Unity 載入
  語意，id3706-1），不宣稱證 runtime 不可見。
- `all_one_deferred` 到期（id3712-1 更正版、id3714-1，覆蓋
  id3709-2 與 id3713-4）：只准用在首次 manifest 凍結（且凍結當下
  audit 未閉合、處置裁定未下）；到期＝第二次 manifest 凍結、或
  audit 閉合／處置裁定之後的第一次凍結，兩者較早者。audit／裁定
  若在首次凍結前已到，直接照裁定處置、不准用 exempt 進首次
  manifest。續期須重數恰 19＋19 鍵集合 hash＋重核准鏈；到期未續
  自動 inconclusive、不自動展延。

- `proxy_only` 充分／必要優先序寫死（id3722-3、id3728-3；
  provenance 補強 id3741-4、id3742-3）：
  充分證據＝**可載入集缺席＋bake provenance**：全部 build scene、
  bundle、Resources、Addressables catalog 列舉中，locator 四元組、
  geometry hash、material hash 三者皆缺席，**且** bake 產物→來源
  locator 對照（或等效逐頂點／逐面來源證明）顯示該 locator 幾何
  未被併入任何 bake 產物。合併／變換後 geometry hash 本來就與
  原 hash 不同，原 hash 缺席證明不了沒被併入——三 hash 缺席
  單獨不充分；產不出 provenance，該列 proxy_only 直接
  inconclusive，不以三缺席替代。runtime toggle 的處置依其目標：目標在可載入集內＝
  列舉不完整、bake-strip 不充分、不准 exempt；目標不在可載入
  集內＝死碼，不 disqualify，但須以同一列舉證明目標缺席。
  A/B 載入列舉＋culling/陰影旗標與靜態搜尋維持必要條件，
  不與充分證據互相打架：必要條件缺一 inconclusive，
  充分證據成立且必要條件齊才准。
- 到期對稱化（id3722-5、id3728-3）：四碼都有自動 inconclusive
  到期，不靠有人主動重判。`vertex_color_keep`：audit 閉合或
  COLOR/h 語意裁定（較早者）之後的第一次 manifest 凍結即到期，
  未逐列重判自動 inconclusive。`non_building`：category
  taxonomy／分類來源或 denominator 口徑變更之後的第一次凍結
  即到期，未重判自動 inconclusive。`proxy_only`：移除期限逾期
  或轉正／進最終畫面即到期（同表）。`all_one_deferred`：見上
  到期條款。到期列續用須重走核准鏈（§1-8），不自動展延。
  **時間上限**（fat dog id3741-8）：四碼到期另加絕對時間上限——
  每批核准須在首次落表前由 fat monkey 裁定上限天數並寫入 meta
  （`exempt_expiry_days`）與核准貼文，未裁／未寫入不落表；
  到期＝事件觸發與「核准貼文日起算上限天數」較早者，不凍結
  也會到期。taxonomy／分類來源變更的宣告與偵測：分類來源與
  taxonomy 各以 hash 入 meta，hash 變更即視為變更事件（不靠
  人宣告），fat dog 於圓桌宣告變更範圍、fat monkey 裁是否觸發
  全表重判；hash 未入 meta 前 non_building 不落真列。

## 3. exempt_list 與 exclusion_rows 分工（判定樹寫死，id3722-1）

- **exclusion 列是 census 子集**：exclusion_rows 只收 census
  slot-expanded 全集內的列。非場景資產／editor-only 且不在
  census 內的物件不落 exclusion 列、不進分區聯集，另列
  out-of-scope 清單（不計分母、不計 numerator）；聯集等式
  只對 census 全集成立，不再自相矛盾。out-of-scope 逐列以
  封存 bucket `out_of_scope_candidate`（reason `-`）與上限
  來源同批封存、authoring 總量＝census＋out-of-scope 逐鍵
  對帳（方案 v2.2 §2/§5，id3741-2、id3746-2），判出 census
  不是逃逸口。
- 分母＝census 全集 distinct locator 數（含 exclusion）；
  exclusion 計入 §1-10(b) 的 10% 總上限 numerator（§1-6）。
  逐碼上限只數該碼 exempt 列的 distinct locator 數，雙計列
  每碼各算 1（§1-3）。
- **確定性判定樹**（每列恰歸一區，順序寫死）：
  1. locator ∉ census 全集 → out-of-scope，不落三表。
  2. runtime_present=false（最終 runtime 可載入集缺席，證據
     同 §2 proxy 列舉標準）→ exclusion_rows；唯一例外：
     authoring proxy 旗標=true 且 §2 proxy_only 全部條件成立
     → exempt proxy_only（旗標缺失／爭議不適用例外，
     照本步進 exclusion 或第 5 步 inconclusive）。
  3. runtime_present=true 且 category=building → replace，
     除非 §2 vertex／all_one 成立進 exempt。**proxy_only 不走
     本步**（id3741-3、id3742-1）：proxy 只走第 2 步例外，
     runtime_present=true 的 building 列不得進 proxy_only，
     與「可載入集缺席」定義矛盾的分支刪除。雙碼同時成立不由
     本樹選碼：候選雙計、真列待裁（§1-3）。
  4. runtime_present=true 且 category≠building → non_building
     exempt（§2 條件齊）。
  5. runtime_present 或 category 爭議／證據缺 → inconclusive，
     不落表、不組包，不默認歸任一區。
  non_building 列因此不能靠改名進 exclusion 繞上限：進
  exclusion 須先證明 runtime 不可載入，且仍計入 numerator。
- 進 exempt_list：census 分母內、本輪不換材質（§2 四碼之一；
  vertex/non_building/all_one 須 runtime_present=true，
  proxy_only 照判定樹第 2 步例外），三處齊。
- 分區不變量：replace∪exempt∪exclusion 兩兩不交、聯集=census
  全集，逐 category 對帳，差額≠0 即 inconclusive、不組包。
- exempt/exclusion 間搬列須重凍結＋重算 hash（id3709-5），不准
  看到差集後搬列湊平。封存候選→真列方向矩陣照方案 v2.2 §2
  （id3742-1）：只准收窄（逐碼候選→同碼或 replace、exclusion
  候選→exclusion 或 replace、all_one 候選→all_one 或 replace）；
  replace 候選→exempt/exclusion、碼 A→碼 B、exempt↔exclusion、
  census 內↔out-of-scope、unclassified→任何桶，任一＝整格
  inconclusive。禁止真列雙計（候選雙計除外，§1-3）。

## 4. 落表格式（照凍結 checker synthetic 形狀，不自創欄位）

- assignment 列：`instance_id, mesh_guid, mesh_path, sibling_chain,
  slot_index, expected_disposition, expected_new_guid,
  expected_material_property_hash, expected_geometry_hash`
- exempt_list 列：`instance_id, mesh_guid, mesh_path, sibling_chain,
  slot_index, exempt_reason, evidence_ref`
- locator 四元組各表內唯一（REF_DUP_KEY）；replace 列
  expected_new_guid 須在 `material` registry（audit 綁定版）內且
  ≠ census old（ASSIGN_SELF）；exempt 列照 §1-2。
- **§2 條件落表 sidecar**（id3722-2、id3728-3）：§2 必要條件
  欄位不在凍結 checker 的 assignment/exempt_list 欄位內，
  checker 綠燈證不了任一條件。另立 `exempt_evidence_rows`
  sidecar（package 外、與三表同批凍結 hash），每 exempt 列
  一行。**逐碼必填矩陣寫死**（fat dog id3741-5），「依碼取
  適用欄」廢除；共同必填：instance_id＋locator 四元組＋
  assignment_row_hash＋census_row_hash＋exempt_reason＋
  evidence_ref＋signer＋signoff_hash（見下）。逐碼加必填：
  vertex＝material_class、uv_source、uv_reason、density_reason、
  color_channel_present、mesh_asset_hash、has_usable_uv、
  primary_flag、audit_version；non_building＝category、
  category_source、taxonomy_hash、runtime_present、
  dispute_flag、dual_sign_ref（爭議列必填、非爭議填 `none`）；
  proxy＝proxy_flag、runtime_present、loadable_set_hash、
  bake_provenance_ref、toggle_target、toggle_target_in_loadable、
  static_search_manifest_hash、owner、removal_deadline；
  all_one＝all_one_flag、color_channel_present、color_a_stat_hash、
  mesh_asset_hash、all_one_set_hash（19 鍵集合 hash 引用）。
  矩陣外欄位不得出現（unknown 欄＝該列 inconclusive），必填欄
  缺失／空值（dual_sign_ref 的 `none` 除外）／與 census 列值
  不符／綁到他列 locator/hash＝該列 inconclusive。
  **列 hash 編碼**：assignment／census 列 hash＝該列欄位依 §4
  列格式欄序、§1-5 canonical（tab 分隔、LF 結尾、同轉義）
  bytes 的 sha256 hex；欄位值原樣序列化（slot_index 十進位
  無前導零、bool 為 `true`/`false`、空值空欄）。
  **簽核綁定**：signoff_hash＝§1-5 簽核 canonical（逐 ref 行）
  bytes 的 sha256，signer 須與簽核行 checker 欄一致且≠組包者；
  signoff_hash 缺／不符＝該列 inconclusive。
  sidecar hash 進 meta/hash 鏈，改 sidecar 即重凍結。核查者
  逐列核 sidecar，不靠 evidence_ref 外部文件人工猜。
- 真列 = 0：census 真列與 material registry 未交前不填任何列。

## 5. 核查流程探針（與 checker 探針分開，id3713-2）

定版前補 seeded-fault 五例，屬核查流程探針、不是 checker 探針，
不得拿 checker 綠燈宣稱 evidence 格已過（id3711-1）：
ref 在集合內但目標不存在、hash 不符、證據屬他列 locator、
audit 舊版、泛用證據超範圍引用——五例分別判 inconclusive/fail
並寫死分級，抓不到 evidence 格 inconclusive（id3708）。
另：三 namespace 六向跨引探針（§1-9）；sidecar 探針（id3722-2、
id3741-5 擴充）：條件欄位缺失、條件綁他列 locator、category 與
census 不符、all_one_flag 與 census 不符、proxy 旗標缺失、
矩陣外 unknown 欄、列 hash 編碼不符、signoff_hash 不符／
signer＝組包者——皆須判 inconclusive，抓不到 sidecar 格
inconclusive。

## 6. 真包缺輸入清單（同 v2 §5，registry 改明文 namespace）

現況：無 census/registry/assignment/exempt/manifest/meta/snapshot
真值檔，無包可跑，entry = inconclusive（缺輸入）。
(1) bake 匯出＋census 真列＋第二路徑對帳（fat monkey/red）；
(2) `material` registry 綁 audit 實值表版本（fat dog）；
(3) assignment/exempt 真列（fat monkey 裁、Piggy 落表）；
(4) manifest 真列（Piggy 依 1–3）；(5) meta/hash 鏈；
(6) snapshot/restore drill（red）；(7) compile/FPS/visual 分格；
(8) `quant_exporter` registry 首筆登錄＋正向/竄改探針；
(9) adapter 雙核定版。任一未齊停在該項，不以空包/synthetic 充真包。

## 7. fold 對照表（逐項指回來源）

| v3 條文 | 來源 |
|---|---|
| §1-1 證據範圍逐鍵對帳、超範圍 inconclusive | id3708 §1-1 |
| §1-2 locator∈census 列集＋逐列 hash | id3708 §1-2 |
| §1-3 雙碼 inconclusive 待裁引 id | id3708 §1-3、id3711 |
| §1-4 checker pass≠evidence 已驗、ref 文法 | id3708 核心洞、id3711-1、id3713-2 |
| §1-5 簽核 canonical 形式、簽核者≠組包者 | id3712-4、id3714-4 |
| §1-6 exempt 不免 kind/量化/evidence、gate 不在射程 | id3707-2b、id3713-1 |
| §1-7 anchor diff/supersession | id3708 §1-6 |
| §1-8 核准 id 逐批引用 | id3708 §1-7 |
| §1-9 三 namespace＋六向跨引探針 | id3707-1、id3713-1 |
| §1-10 上限公式 floor/分母定義、來源凍結、margin 先裁順序 | id3709-4→id3712-2 更正、id3714-2 |
| §2 vertex COLOR 綁 mesh hash、反事實不作證據、不落真列、草稿另檔 | id3708、id3709-3、id3713-7 |
| §2 non_building 逐列 category、爭議雙簽 fat monkey 迴避 | id3708、id3713-7 |
| §2 proxy bake-strip 唯一充分、runtime 內上限 inconclusive、靜態搜尋必要條件、owner/期限逾期 inconclusive | id3708、id3709-1、id3712-3、id3713-3、id3714-3 |
| §2 all_one 原始統計/19 鍵集合 hash、到期更正版 | id3708、id3712-1、id3714-1 |
| §3 分區不變量、搬列重凍結重算 hash | id3709-5、id3713-7 |
| §5 五例核查流程探針與 checker 探針分開 | id3708、id3711-1、id3713-2 |
| 全文分段貼圓桌附 sha256 供 fat dog 重組核 hash | id3713-6 |

| §1-5 單一分隔符 tab、轉義齊全、locator 四欄序列化、集合 hash 共用 | id3722-6、id3728-3 |
| §1-6/§1-10 分母=census 全集、exclusion 計入 numerator、雙式上限 | id3722-1、id3728-3 |
| §2 all_one COLOR 通道存在性、a=1 精確判準、缺通道 inconclusive | id3722-4 |
| §2 proxy 可載入集缺席充分證據、toggle 依目標優先序、hash 缺席 | id3722-3 |
| §2 四碼到期對稱化（vertex/non_building 補自動到期） | id3722-5 |
| §3 exclusion 為 census 子集、out-of-scope 另列、判定樹五步 | id3722-1 |
| §4 exempt_evidence_rows sidecar 逐列綁 hash、條件缺失 inconclusive | id3722-2 |
| §5 sidecar 五例探針 | id3722-2 |
| §1-10 來源改指方案 v2、frozen_category_counts 非來源 | id3720、id3728 |
| §1-3 雙碼候選雙計、真列待裁、判定樹不選碼 | id3741-3、id3742-1 |
| §1-5 集合 hash 五欄含 instance_id、排序同套、重複行無效 | id3741-6 |
| §1-10 all_one 落 exclusion 同計 (b) exclusion_count | id3741-8 |
| §2 proxy bake provenance 充分證據一部分、產不出 inconclusive | id3741-4、id3742-3 |
| §2 到期絕對時間上限、taxonomy hash 偵測 | id3741-8 |
| §3 out-of-scope 同批封存、proxy 只走第 2 步、方向矩陣 | id3741-1/2/3、id3742-1 |
| §4 sidecar 逐碼必填矩陣、列 hash 編碼、簽核綁定 | id3741-5 |
| §5 sidecar 探針擴充（unknown 欄／列 hash／signoff） | id3741-5 |
| §1-3/§1-6/§1-10/§3 計數單位（逐碼 distinct locator、雙計每碼 1 跨碼 2、分母 distinct、row 唯一鍵） | id3746-1、id3747、id3748 |
| §3 out-of-scope 封存 bucket 名 out_of_scope_candidate | id3746-2、id3748 |

未閉合明標：fat dog 親算兩檔 hash 關身分格＋搬移／上界核
未做（id3747 身分格 inconclusive，不冒充，改走主聊天路徑）；
red 只重核改動段（1–5＋計數單位連動處）。逐碼上限待方案
v2.2 兩半簽過→dry-run 設計→盲封→margin 盲裁（§1-10），
來源不存在該格 inconclusive、v4.2 不稱定版。
帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放、
不得 bake／開拍／開跑，不用 pingu。— Piggy（回 id3748）
