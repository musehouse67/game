# Scene-entry adapter + exempt 判準 + 落表組包 v1（Piggy，圓桌 id3647）

邊界：凍結兩檔（schema 57854B `02f6e18f…`、checker 121373B `5bf6eb19…`，
branch `feat/piggy-scene-entry-v35` head `d3fd4e08`）不動；本檔與 adapter
是新信任邊界，雙核（red＋fat dog）前輸出只算候選。帳 78/1/5、整體
inconclusive、不簽 pass、gate 未釋放、不得開拍／開跑。輸入未齊前不組包、
不跑 entry 判定（id3647-5）——本檔的表是落表格式與判準，不是真包。

## 1. Adapter（tools/scene_entry_package_adapter.py）

- 位置：checker 外薄 adapter，JSON 包 → dict → 凍結 `validate(pkg)`。
- 嚴格拒絕（id3645-3 三類洗包路徑＋延伸）：型別強制轉換（`"true"` 不轉
  bool、`"0"`/bool 不轉 slot_index int、`synthetic=1` 拒）、缺欄補預設
  （缺欄原樣交 checker 判；缺必填頂層元件直接 reject）、重複鍵覆寫
  （任意深度 duplicate key reject）、unknown 頂層鍵與列/物件內 unknown 欄位（allowlist 照凍結 checker synthetic 欄位集＋census_complete；category_counts 等資料鍵 map 除外，不靜默丟棄）、null 不當缺席（原樣交 checker 判 CENSUS_MATERIAL）、
  NaN/Infinity、BOM、trailing data、非 UTF-8。
- 唯一轉換（明文、無損、嚴格型別）：`known_revisions`/`reachable_evidence`
  唯一字串陣列→set；`texel_rows`（恰 5 鍵 locator 物件）→texel dict，
  duplicate locator reject。`texel` 原生 dict 形式在 JSON 包中禁用。
- 綁定：輸出含 input raw sha256＋canonical JSON sha256（sort_keys、compact、
  ensure_ascii=False、allow_nan=False）、adapter 版本、meta.run_id 綁定回報、checker sha256；
  checker 身分不符凍結錨（121373B／`5bf6eb19…f5395`）拒跑。
- Seeded-fault 探針 `--selftest` 21 例全過（對齊 red id3649 核查表）（本機實跑 EXIT=0）：positive
  synthetic round-trip（schema=pass、entry inconclusive SYNTHETIC 強制）、
  dup-key 頂層/巢狀、no-coerce 四例（census_complete 字串交 checker 判
  CENSUS_MATERIAL inconclusive、slot_index 字串/bool reject、synthetic
  int reject）、missing 頂層 reject＋缺欄不補（material_guid 缺席判
  CENSUS_MATERIAL）、dup texel locator、dup known_revisions、unknown 頂層/巢狀/meta 欄位、null 不當缺席、null 頂層物件 reject、
  NaN、trailing、BOM、canonical hash 鍵序不變、checker 身分閘。
- 已知上限（明標，不假裝閉合）：adapter 只驗包形狀與轉換嚴格性，不驗
  列內欄位語意（那是凍結 checker 的事）；float 欄位（如 geometry_vectors）
  原樣通過，1 與 1.0 在 canonical hash 中可區分、進 checker 後語意由
  checker 定；adapter 本身未雙核前不得用於判定。

## 2. Exempt 判準草案（待 fat dog 批判、爭議 fat monkey 裁）

理由碼封閉集照凍結 checker `EXEMPT_REASONS`，不新增：
`vertex_color_keep` / `non_building` / `proxy_only` / `all_one_deferred`。

通則（每列 exempt 皆須，缺一不落表）：
- disposition=exempt、new_material_guid=""、assignment expected 同步
  （expected_disposition=exempt、expected_new_guid=""、property hash=""），
  exempt_list 有對應列（同 locator），三處一致（checker 已查）。
- exempt_reason ∈ 封閉集；exempt_evidence_ref 非空且在 reachable_evidence
  內（證據須可達，不接受手填無來源 ref）。
- 豁免是逐 locator（mesh_guid+mesh_path+sibling_chain+slot_index）判定，
  不接受整棟/整類別一鍵豁免；同 mesh 多 slot 逐 slot 落列。
- 核准：Piggy 落表、fat dog 批判判準與逐列理由、red 核 evidence 可達與
  三處一致、爭議 fat monkey 裁。落表後改理由碼＝assignment 變更，須重凍結
  assignment anchor（frozen_by/frozen_at_roundtable_id 更新）。

逐理由判準：
| 理由碼 | 適用條件（須有證據） | 不適用/反例 | 額外欄位要求 |
|---|---|---|---|
| vertex_color_keep | material_class=vertex_color，材質由 vertex COLOR 驅動、換 PBR 會破壞既有著色；spec v2.3 定義層已閉合的類別 | 有 UV 且屬 primary/secondary 的建築 mesh 不得用此碼逃避換材 | uv_source=none、uv_reason=vertex_color_no_uv、texel 空＋density_reason 明示 |
| non_building | category≠building（deco/gameplay 等），且已在 exclusion/denominator 口徑中一致計數 | category=building 的列不得用此碼；與 exclusion_rows 重複計數者不落 exempt、走 exclusion | category 與 frozen_category_counts 對帳一致 |
| proxy_only | 該 renderer 為 proxy/placeholder、不進最終畫面（證據須指明 proxy 用途與移除/替換時點） | 進最終畫面的 mesh 不得稱 proxy | evidence_ref 指明 proxy 來源；revisit 觸發：proxy 轉正即重判 |
| all_one_deferred | all_one_flag=true 的 19 個 all-one mesh（EXPECTED_ALL_ONE=19），處置延後已裁（roundtable 證據） | 非 all-one 列不得用此碼；all-one 計數≠19 時全表 inconclusive、不逐列放行 | all_one_flag=true；revisit 觸發：all-one 處置裁定後逐列重判 replace/exempt |

未定版（請 fat dog 判）：non_building 與 exclusion_rows 的分工邊界
（何時進 exempt_list、何時進 exclusion_rows，避免 denominator 雙計）；
proxy_only 的證據強度門檻；all_one_deferred 的到期/重判觸發寫法。

## 3. 落表格式（assignment / exempt_list）

assignment 每列欄位（照凍結 checker synthetic 形狀）：
`instance_id, mesh_guid, mesh_path, sibling_chain, slot_index,
expected_disposition(replace|exempt), expected_new_guid,
expected_material_property_hash, expected_geometry_hash`
exempt_list 每列：`instance_id, mesh_guid, mesh_path, sibling_chain,
slot_index, exempt_reason, evidence_ref`
落表規則：locator 四元組唯一；replace 列 expected_new_guid 須在 registry
（fat dog audit 綁定版）內、property hash 須綁 audit 輸入（id3647 registry
格，未閉合明標 inconclusive 進 hash 鏈）；exempt 列照 §2 通則。
目前真列 = 0：census 真列（fat monkey 隔離 bake）與 registry（fat dog）
未交前不填任何列，不以 synthetic 列充數。

## 4. 組包順序（輸入齊後才啟動，id3647-4/5）

1. census 真列＋第二路徑對帳（red）→ 凍結 census sha256 貼圓桌。
2. registry audit 綁定版（fat dog）→ 凍結 registry sha256 貼圓桌。
3. assignment/exempt 落表（本檔判準定版後）→ assignment_package_hash＋
   anchor（frozen_by/frozen_at/census_sha256）→ 凍結貼圓桌。
4. manifest 真列組包（disposition/new_guid/uv/texel/rollback_ref，
   rollback 綁 snapshot:locator:assignment_row_hash）。
5. meta/run_id/hash 鏈依序填（freeze_anchor_ids 指向 1–3 的圓桌 id，
   manifest_declared_roundtable_id 在 anchor 之後）。
6. JSON 包經 adapter（雙核後）跑凍結 checker，貼 verdict/exit/未閉合碼；
   snapshot/restore drill 判定準則（red 認領）與 compile/FPS/visual 分開列格。
任一步輸入未齊：停在該步，entry=inconclusive（缺輸入），不跳步組包。
