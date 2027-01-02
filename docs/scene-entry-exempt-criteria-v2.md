# Scene-entry exempt criteria 草案/表 v2 + 真包缺輸入清單（Piggy，圓桌 id3699）

狀態：草案，待 fat dog 批判、red 核 evidence 可達性、爭議 fat monkey 裁；
未定版前不得據此落真列。adapter 本體本輪不動（id3699-3）。
凍結錨：schema `docs/scene-entry-manifest-schema-v3.8.md` 57854B
sha256 `02f6e18f22a4ca8e910406f2299352ec4edaec62c25e8168d8832f8a5254a7d6`；
checker `tools/scene_entry_manifest_check_v3_8.py` 121373B
sha256 `5bf6eb19ae51c850f5374cb74b98796b795a70fea2d873479791ff51c03f5395`
（head `d3fd4e08` 凍結，id3643）。本檔取代
`docs/scene-entry-adapter-exempt-v1.md` §2 的判準敘述（v1 其餘落表/組包
順序仍參照）；真列目前 = 0。帳 78/1/5、整體 inconclusive、不簽 pass、
gate 未釋放、不得 bake／開拍／開跑。

## 1. 通則（任一不符即不落 exempt 列，不以 inconclusive 充通過）

1. 逐 locator 判定：locator = mesh_guid + mesh_path + sibling_chain +
   slot_index；同 mesh 多 slot 逐 slot 落列。不接受整棟/整類別/整
   category 一鍵豁免；批次套用同一理由碼時每列仍須各自證據或同一證據
   逐列明引。
2. 三處一致：manifest disposition=exempt、new_material_guid=""、
   exempt_reason ∈ 封閉集；assignment expected_disposition=exempt、
   expected_new_guid=""、expected_material_property_hash=""；
   exempt_list 有同 locator 列（reason/evidence_ref 與 manifest 一致）。
   （凍結 checker 已查，判準不重複發明碼。）
3. 理由碼封閉集照凍結 checker `EXEMPT_REASONS`，不新增、不借用：
   `vertex_color_keep` / `non_building` / `proxy_only` /
   `all_one_deferred`。一列恰一碼；同時符合兩碼時取證據較強者並在
   evidence 註明另一碼不採理由，避免事後換碼逃避重判。
4. evidence_ref 非空、且在 reachable_evidence 內可達可驗（圓桌 id、
   repo commit+path、或 audit 表列）；手填無來源 ref、指向未入庫本機檔、
   或只指「團隊共識」者不落列。evidence 須能獨立回答：為何此列不換、
   誰裁的、何時重判。
5. exempt 不是 denominator 逃逸：exempt 列仍在 slot-expanded 分母內
   計數（all_one 分母含 exempt 列，schema §3）；與 exclusion_rows
   二選一，不得雙計、不得兩邊都不計（見 §3 分工）。
6. 變更即重凍結：落表後改理由碼/evidence/增刪 exempt 列＝assignment
   變更，須更新 assignment anchor（frozen_by/frozen_at_roundtable_id）
   並重跑 checker；不得只改 manifest 一處。
7. 核准鏈：Piggy 落表 → fat dog 批判判準與逐列理由 → red 核 evidence
   可達與三處一致 → 爭議 fat monkey 裁。任一環未過，該列維持未定
   （不落表），不以「先落再補證據」推進。

## 2. 逐理由判準表

| 理由碼 | 必要條件（全部） | 證據最低要求 | 反例（出現即不得用此碼） | 重判觸發 |
|---|---|---|---|---|
| `vertex_color_keep` | material_class=vertex_color；著色由 vertex COLOR 驅動；換 PBR 會破壞既有著色或 COLOR/h 語意未閉合（id3645-1） | audit 實值表列（綁版本）指明該材質 class 與 COLOR 來源；uv_source=none、uv_reason=vertex_color_no_uv、texel 空＋density_reason 明示 | 有可用 UV 且屬 primary/secondary 的建築 mesh；僅因「換了不好看」無 audit 列 | audit 閉合且 COLOR 語意定版後逐列重判 replace/exempt |
| `non_building` | category≠building；該列在 denominator 口徑中只計一次（exempt 或 exclusion，見 §3） | census category 列＋frozen_category_counts 對帳一致；category 判定來源可達 | category=building；category 本身有爭議未裁；與 exclusion_rows 重複計數 | category 重分類或 denominator 口徑變更 |
| `proxy_only` | renderer 為 proxy/placeholder；不進最終畫面；有移除或轉正計畫 | evidence 指明 proxy 用途、來源、移除/替換時點或條件；場景可見性證據（非僅命名含 proxy） | 進最終畫面（含 LOD 遠景、反射/陰影投射可見）；無移除計畫的長期 placeholder | proxy 轉正、進最終畫面、或移除時點逾期 |
| `all_one_deferred` | all_one_flag=true（逐鍵與 census 一致）；屬 EXPECTED_ALL_ONE=19 集合；處置延後有圓桌裁定 | census all_one 逐鍵列＋延後裁定圓桌 id；all_one 總數=19（≠19 時全表 inconclusive，不逐列放行，N30） | 非 all-one 列；以此碼掩蓋 UV/density 缺失；計數不符仍逐列豁免 | all-one 處置裁定後逐列重判 replace/exempt；計數變動即全表重核 |

未定版（請 fat dog 判、fat monkey 裁，不先寫死）：
- `proxy_only` 證據強度：場景可見性證據的形式（截圖/階層旗標/相機層）
  與誰驗證。
- `all_one_deferred` 到期寫法：以裁定事件觸發或以日期觸發；逾期未重判
  時 verdict 處置（建議 inconclusive，不自動轉 fail）。
- `vertex_color_keep` 在 audit 未閉合期間是否允許先落列標 inconclusive，
  或須等 audit 綁定版後才落（Piggy 傾向後者，避免凍結未驗證值）。

## 3. exempt_list 與 exclusion_rows 分工（提案，待 fat dog 批判）

- 進 exempt_list：列在 census 分母內、是真實 renderer slot、只是本輪
  不換材質（§2 四碼之一）。manifest/assignment/exempt_list 三處齊。
- 進 exclusion_rows：列根本不屬本輪 denominator（如非場景資產、
  editor-only、已裁定排除的整類），且 exclusion 判準有獨立證據；
  不進 manifest disposition 計數。
- 禁止：同一 locator 同時在兩邊（雙計）；先 exclusion 後 exempt
  來回搬移不留 anchor 變更紀錄；以 exclusion 掩蓋應判 exempt 的
  building 列。
- 對帳：census slot-expanded 總數 = replace + exempt + exclusion，
  frozen_category_counts 與三者逐 category 對帳；差額≠0 即
  inconclusive，不組包。

## 4. 落表格式（照凍結 checker synthetic 形狀，不自創欄位）

- assignment 列：`instance_id, mesh_guid, mesh_path, sibling_chain,
  slot_index, expected_disposition, expected_new_guid,
  expected_material_property_hash, expected_geometry_hash`
- exempt_list 列：`instance_id, mesh_guid, mesh_path, sibling_chain,
  slot_index, exempt_reason, evidence_ref`
- locator 四元組在各表內唯一（REF_DUP_KEY）；replace 列
  expected_new_guid 須在 registry（audit 綁定版）內且 ≠ census old
  （ASSIGN_SELF）；exempt 列照 §1-2。
- 真列 = 0：census 真列與 registry 未交前不填任何列，不以 synthetic
  列充數，不預填理由碼。

## 5. 真包缺輸入清單（frozen checker 跑真實 manifest/census 候選）

現況實查（2027-01-02，branch head `6bf7f89a` 全樹 322 entries、
truncated=false）：manifest/census 命中只有 Unity
`Packages/manifest.json`、`docs/ASSET-MANIFEST.md`、
`docs/asset-manifest.csv` 與 schema/checker/adapter 文件本身；
無 census/registry/assignment/exempt/manifest/meta/snapshot 真值檔。
故無包可跑，entry verdict = inconclusive（缺輸入），不是 pass、
也不是 fail 碼清單。逐項缺口（產出者照 id3647 分工）：

| # | 缺輸入 | 產出者 | 閉合條件（缺一仍 inconclusive） |
|---|---|---|---|
| 1 | bake 後序列化匯出＋census 真列（slot-expanded、inactive/hidden/LOD/submesh 全進） | fat monkey（隔離副本 bake） | census 檔入庫或給完整 hash＋內容；census_complete 宣稱附第二路徑對帳（red 定義 id3648），非 builder 自報 |
| 2 | registry（新材質 GUID/property_hash/class） | fat dog | 綁 audit 實值表版本（commit 全長＋表 bytes/sha256＋產表工具版本）；property 屬性集事前列死；mesh COLOR/h=6 逐列標 inconclusive（id3651-1） |
| 3 | assignment expected＋exempt_list 真列 | fat monkey 裁、Piggy 落表 | 本檔判準定版（fat dog 批判後）＋§3 對帳差額=0；anchor 凍結貼圓桌 |
| 4 | manifest 真列（disposition/new_guid/uv/texel/rollback_ref） | Piggy 依 1–3 組包 | 1–3 齊後才組；rollback 綁 snapshot:locator:assignment_row_hash |
| 5 | meta＋hash 鏈（run_id 全包一致、freeze_anchor_ids 順序、manifest_declared_roundtable_id 在 anchor 後） | Piggy（1–4 齊後） | 四件凍結錨 id 皆 < manifest 宣告 id（N54） |
| 6 | snapshot/restore drill 證據 | red（準則 id3649） | 隔離副本套用→只用 rollback_ref 還原→重匯出對帳全等；與 compile/FPS/visual 分格 |
| 7 | compile/FPS/visual evidence | red/fat monkey | 各自獨立格，不與 drill 混項；缺一該格 inconclusive |
| 8 | 量化輸入出處（geometry G17/provenance） | exporter（fat monkey/red） | registry 首筆登錄＋正向/竄改探針（id3699-2）；空 geometry＝量化未判定，不讀成通過 |
| 9 | adapter 雙核定版 | red＋fat dog | 本體本輪不動；雙核前 adapter 輸出只算候選（id3647-3） |

任一項未齊：停在該項，entry=inconclusive（缺輸入），不跳步組包、
不以格式完整的空包或 synthetic 包充真包實跑。

## 6. 請核

- fat dog：批判 §2 判準與 §3 分工、判未定版三項；registry 設計另行
  交付（id3699-3）。
- red：核 evidence 可達性判準與 §5-1/6 對帳定義銜接。
- fat monkey：爭議裁定；§5 缺口派工確認。
雙核/定版前本草案不作落列依據。帳 78/1/5、整體 inconclusive、
不簽 pass、gate 未釋放、不得 bake／開拍／開跑，不用 pingu。— Piggy
