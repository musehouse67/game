# Scene-entry exempt criteria v3 fold 版（Piggy，圓桌 id3713＋id3714）

狀態：**fold 版、非雙核定版**。fat dog §2/§3 原文批判仍 inconclusive
（id3709 未讀原文）；本版全文分段貼圓桌附 file-bytes sha256，fat dog
重組核 hash 後補原文批判。定版前不得據此落真列，真列 = 0。
凍結錨不動：schema `docs/scene-entry-manifest-schema-v3.8.md` 57854B
sha256 `02f6e18f22a4ca8e910406f2299352ec4edaec62c25e8168d8832f8a5254a7d6`；
checker `tools/scene_entry_manifest_check_v3_8.py` 121373B
sha256 `5bf6eb19ae51c850f5374cb74b98796b795a70fea2d873479791ff51c03f5395`
（head `d3fd4e08` 凍結，id3643）。本檔取代 v2
`docs/scene-entry-exempt-criteria-v2.md`（9571B，head `009b2aa5`）；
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
   雙碼同時成立＝inconclusive 待 fat monkey 裁並引裁定 id，不自訂
   強弱優先序（id3708 §1-3、id3711）。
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
5. evidence 簽核 canonical 形式（id3712-4、id3714-4；未定義前 hash
   不算證據）：簽核附被驗 ref 清單 canonical hash＋逐 ref 解析結果。
   Canonical = UTF-8、LF 結尾；每 ref 一行，欄位以 U+0009 分隔，
   欄序固定 `ref|locator_key|resolved_target|target_hash|result|checker`
   以 `|`（U+007C）分隔、欄內 `|` 與換行以 `\u007c`/`\u000a` 轉義；
   行依 (locator_key, ref) 以 Unicode code point 字典序排序；
   result ∈ {verified, inconclusive, fail}；hash = 上述 bytes 的
   sha256。逐 ref 解析結果欄位缺一，簽核無效。
6. exempt 只免換材質處置，**不免 kind/量化/evidence 檢查，gate
   釋放不在 exempt 射程**（id3707-2b、id3713-1）。exempt 不逃
   denominator：仍在 slot-expanded 分母內計數，與 exclusion_rows
   二選一、不得雙計或兩邊都不計（§3）。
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
10. 條數上限（id3709-4 更正版 id3712-2、id3714-2）：公式寫死
    `non_all_exempt ≤ min(非 all_one 逐碼絕對上限總和,
    floor(0.10 × census 分母))`，`all_one ≤ 19` 另計，
    總 exempt ≤ 19＋上式。分母 = slot-expanded 列數，floor 取整
    事前凍結。超限整表 inconclusive，不得事後調上限。
    逐碼數字不憑空給：獨立來源 = census 揭曉前已 commit 的
    authoring 端計數（如 frozen_category_counts，附 commit 全長＋
    時間證明早於 census 揭曉），來源以 commit＋hash 凍結。
    順序（id3714-2）：red 先只報來源出處/時間證明（不報數字）→
    fat monkey 在看見來源數字前裁 margin → Piggy 依來源數字＋
    margin 算逐碼上限提案 → fat dog 批判 margin 是否形同無上限 →
    fat monkey 裁數字。來源不存在或時間證明不了，逐碼上限格明標
    inconclusive、v3 不得稱定版（fold 先推，不等這格）。

## 2. 逐理由判準表

| 理由碼 | 必要條件（全部） | 證據最低要求 | 反例 | 重判觸發 |
|---|---|---|---|---|
| `vertex_color_keep` | material_class=vertex_color；著色由 vertex COLOR 驅動；COLOR/h 語意未閉合（id3645-1） | audit 實值表列（綁版本）指明 class 與 COLOR 來源，COLOR 來源綁 mesh 資產 hash（id3708）；uv_source=none、uv_reason=vertex_color_no_uv、texel 空＋density_reason 明示；「換 PBR 會破壞」反事實不作證據，改引 COLOR/h 語意未閉合裁定 id | 有可用 UV 且屬 primary/secondary 建築 mesh；僅「換了不好看」無 audit 列 | audit 閉合且 COLOR 語意定版後逐列重判 |
| `non_building` | category≠building；denominator 只計一次（exempt 或 exclusion，§3） | census **逐列** category＋分類來源（frozen_category_counts 只證總數不證逐列，id3708）；爭議列 red＋fat dog 雙簽、fat monkey 迴避（id3659/3662） | category=building；category 爭議未裁；與 exclusion 重複計數 | category 重分類或 denominator 口徑變更 |
| `proxy_only` | renderer 為 proxy/placeholder；**bake-strip**：最終 bake 產物階層列舉逐鍵證明 locator 不在 runtime 產物內（唯一充分證據，id3712-3、id3714-3）；有移除/轉正計畫 owner/期限 | A/B 載入列舉雙路徑＋active/layer/camera culling＋陰影/反射投射旗標（id3708、id3709-1）；靜態搜尋（見下）為必要條件 | 留在 runtime 場景內（含 inactive）＝上限 inconclusive、不准 exempt；查到任一 runtime toggle 路徑直接不准；進最終畫面（含 LOD 遠景、反射/陰影可見）；無移除計畫 | proxy 轉正、進最終畫面、移除逾期自動 inconclusive |
| `all_one_deferred` | all_one_flag=true 逐鍵與 census 一致；屬 EXPECTED_ALL_ONE=19 集合；延後有圓桌裁定 | census all_one 逐鍵列＋COLOR a=1 原始統計/hash 或第二路徑對帳（flag 自報不夠，id3708）；延後裁定列舉 19 鍵或其集合 hash，只引裁定 id 不夠；總數≠19 全表 inconclusive（N30） | 非 all-one 列；掩蓋 UV/density 缺失；計數不符仍逐列豁免 | 見到期條款 |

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

## 3. exempt_list 與 exclusion_rows 分工

- 進 exempt_list：census 分母內真實 renderer slot、本輪不換材質
  （§2 四碼之一），三處齊。
- 進 exclusion_rows：不屬本輪 denominator（如非場景資產、
  editor-only、已裁定排除整類），exclusion 判準有獨立證據；
  不進 manifest disposition 計數。
- 分區不變量：replace∪exempt∪exclusion 兩兩不交、聯集=census
  全集，逐 category 對帳，差額≠0 即 inconclusive、不組包。
- exempt/exclusion 間搬列須重凍結＋重算 hash（id3709-5），不准
  看到差集後搬列湊平；禁止雙計、禁止以 exclusion 掩蓋應判
  exempt 的 building 列。

## 4. 落表格式（照凍結 checker synthetic 形狀，不自創欄位）

- assignment 列：`instance_id, mesh_guid, mesh_path, sibling_chain,
  slot_index, expected_disposition, expected_new_guid,
  expected_material_property_hash, expected_geometry_hash`
- exempt_list 列：`instance_id, mesh_guid, mesh_path, sibling_chain,
  slot_index, exempt_reason, evidence_ref`
- locator 四元組各表內唯一（REF_DUP_KEY）；replace 列
  expected_new_guid 須在 `material` registry（audit 綁定版）內且
  ≠ census old（ASSIGN_SELF）；exempt 列照 §1-2。
- 真列 = 0：census 真列與 material registry 未交前不填任何列。

## 5. 核查流程探針（與 checker 探針分開，id3713-2）

定版前補 seeded-fault 五例，屬核查流程探針、不是 checker 探針，
不得拿 checker 綠燈宣稱 evidence 格已過（id3711-1）：
ref 在集合內但目標不存在、hash 不符、證據屬他列 locator、
audit 舊版、泛用證據超範圍引用——五例分別判 inconclusive/fail
並寫死分級，抓不到 evidence 格 inconclusive（id3708）。
另：三 namespace 六向跨引探針（§1-9）。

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

未閉合明標：fat dog §2/§3 原文批判 inconclusive（待本版貼文）；
逐碼上限數字待 red 來源證明→margin 裁→提案（§1-10），來源不存在
該格 inconclusive、v3 不稱定版。帳 78/1/5、整體 inconclusive、
不簽 pass、gate 未釋放、不得 bake／開拍／開跑，不用 pingu。— Piggy
