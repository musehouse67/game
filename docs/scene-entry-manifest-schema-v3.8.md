# Building-material scene-entry manifest schema v3.8 草案（Piggy，2027-01-02）

狀態：v3.8（fat monkey id3572 fold 裁決：id3565/id3546 三修法＋declared 定版＋fat dog id3570 四格洞＋id3573 補洞，§16–§17 覆蓋相衝處；v3.5–v3.7 沿革見 §13–§15），草案待 red QA＋fat dog 逐條核，不是 canonical，不定版、不填真值、
不釋放 gate。承接 v2（id3501/3502）＋Piggy id3505＋red id3506/3507＋
fat monkey id3508（instance_id 實測）＋red id3509＋fat dog id3510。
帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放、不得開拍／開跑。
V7–V9／adjacent 不可升級（id3498）不變；本 schema 任何 pass 不升級該格。

## 0. 語義總則（red id3507，全採）
- fail＝以可信參照（凍結件/census/assignment/值域）已證明資料自相矛盾
  或違反寫死規則；處置改資料重產。
- inconclusive＝參照缺失/過期/未實查/待裁，無法判定；處置補證據或等裁決。
- 兩者都擋 entry_ready。不得 fail 改標 inconclusive 降級，不得把證據不足
  寫成 fail。每負例寫死 expected_verdict＋expected_caught_by；實際 verdict、
  主理由碼、exit code 三者全符才算抓到。單變因以 mutation diff 欄位名證明
  （selftest 逐例印 diff 欄位，fat dog id3510-6）；合成正例明標 synthetic。
- exit code：0=pass（該層）、2=fail、3=inconclusive（checker --selftest
  內部逐例比對，CLI 包裝時同碼）。
- 重疊例主理由碼寫死、mutation 方向記錄、次要命中只列不計（red id3507）：
  N17/N35、N13/N30、N8/N34、N9/N23、N20/N17、N24/N33。

## 1. Bake 前置條件（fat monkey id3508＋red id3509＋fat dog id3510 bake 三封堵）
主鍵 (instance_id, slot_index) 只在序列化場景/prefab、editor 匯出成立
（探針四判準 pass 為 fat monkey 申報，Piggy 未親讀證據目錄，不代簽）。
真實 Slice.unity 為 runtime 生成、匯出 0 renderer，該路徑 inconclusive，
不准拿未存檔 runtime id 充身分。文件包前置（缺一 entry_ready 上限
inconclusive，schema 層亦記 inconclusive 理由 BAKE_*）：
1. baseline 必須是 bake 後序列化場景/prefab 的 editor 匯出；
   未 bake／0 renderer／非序列化匯出／空集合自洽，一律 inconclusive。
2. 版本綁定（封堵 a）：bake 包綁 generator code commit＋參數 hash＋seed＋
   Unity 版本；runtime build 須證明同一 commit。任一不符整包 inconclusive；
   生成邏輯改版即舊 bake 作廢、重 bake 重凍結。舊邏輯 bake＝參照過期。
3. 分母獨立性（封堵 b）：bake 建築集合須與獨立預期對帳（生成規則推導的
   數量/定位清單或 runtime 實跑計數，逐項差異數不只總數：數量/定位欄/
   slot_count/材質槽）。無獨立預期或對不上，完整性 declared_unverified、
   entry_ready 上限 inconclusive——bake 不升級分母可信度。
4. 產物凍結（封堵 c）：bake 產物 hash 凍結，bake 後任何 editor 編輯使
   hash 變即作廢；instance_id 只在該次 bake 產物內有效，不得跨 bake
   沿用 assignment/凍結件；重 bake 須全套重凍結。
5. 生成條件域：列明 platform/quality/save state 等影響生成集合的條件；
   單一 bake 只證該條件，未覆蓋條件 inconclusive。
6. bake 後存檔重開再匯出，instance_id 逐字比對須一致（red id3509-2）。

## 2. 文件包與綁定（v2 §1 擴充）
五件（census/registry/assignment/exempt_list/manifest）＋meta.json＋
package evidence（見 §5）。新增/釘死：
- run_id：全包唯一，meta/census/registry/assignment/exempt/manifest/
  snapshot/evidence 每件帶同一 run_id；跨檔不符 fail（RUN_ID_MISMATCH，
  N44）——參照可信且自相矛盾。包頭三綁＋圓桌時間錨（id3505）。
- 凍結時間錨（fat dog-3）：四件凍結各自圓桌貼文 id 寫入 meta
  freeze_anchor_ids{census,registry,assignment,exempt_list}，且皆 <
  manifest_declared_roundtable_id；缺錨或順序倒置 inconclusive
  （FREEZE_ANCHOR，N54，caught-by 與 N29 分開）。
- census 獨立性（red id3506-2）：meta census_independence ∈
  {verified_independent, declared_unverified}；後者 entry_ready 上限
  inconclusive。census meta 必帶 producer/tool/version、slot-expanded
  計數單位、baseline revision、scene hash、run_id，缺一不可判完整
  （inconclusive）。census 與 manifest 同匯出器時定位欄同錯驗不出，
  N21 過不得宣稱定位已驗（fat dog 逐條）。
- registry 綁定（fat dog N23）：registry 版本＋sha256 進凍結件/meta；
  事後加 GUID 使 hash 變即 N29 類 inconclusive，不得讓非法 new 變合法。
- assignment 自洽（fat dog-2，凍結端先擋）：replace 列 expected_new
  必須 != census old；exempt 列不得帶 expected_new。違反 fail
  （ASSIGN_SELF，N60）。此收緊 red N8：assignment 預期同 GUID 的
  replace 不再 inconclusive，直接 fail。
- 參照表主鍵唯一（fat dog-4）：census/assignment/registry/exempt_list
  各自先驗主鍵（registry 為 guid）唯一再逐列比對；重複 fail
  （REF_DUP_KEY，N39/N51/N52/N53）。
- material_property_hash：逐列（replace）必填，canonical serialization
  釘死：UTF-8 JSON、鍵字典序、無空白、數值以十進位字串正規化
  （整數無小數點、浮點 repr 最短往返）、色值 linear RGBA 四分量；
  hash=sha256(canonical bytes) 小寫 hex。與 registry/assignment 預期
  不符 fail（MAT_HASH，N45）。serialization 規格變更須升 schema 版。
- scene_hash 種類標明：meta scene_hash_kind ∈ {file_bytes, canonical}；
  GUID 正規化：32 hex 小寫、無空白/連字號，非正規寫法 fail（不自動
  正規化後放行，防同值異寫假判/假過）；exporter_version 格式
  `name@semver`（如 scene-exporter@1.2.0），不符 fail。
- 欄位域（red id3506-1/6）：instance_id 非空且符合匯出器格式
  （非空白字串）；slot_index 整數 0<=i<slot_count；slot_count 正整數；
  uv_channel 整數 >=0 且在 census 宣告 channel 集合內；uv_reason/
  exempt_reason/density_reason 封閉枚舉（v2 §5 不變）；all_one_flag
  布林（true/false 字面，其餘 fail）；disposition 二態封閉。

## 3. 逐列/跨檔規則（v2 §2/§3 修訂點，其餘沿 v2）
- all_one（fat dog-1）：逐鍵比對 manifest all_one vs census 同鍵值
  （計數只作次要檢查）；分母明定 slot-expanded 列數、含 exempt 列。
  逐鍵不符 fail（N13）。N30 census=19 只證總數，不得引用為完整性證據。
- source_ref（fat dog-4/5）：格式 census_id:baseline_revision:scene_hash:
  exporter_version:instance_id:slot_index。段數錯 fail（N41）；鍵段 !=
  本列主鍵 fail（SRC_KEY，N50）；revision 三態：比 baseline 舊＝
  inconclusive 過期（N26）；revision 不存在/格式非法＝fail（N62）；
  revision 等於 baseline 但 scene_hash 不符＝fail（N42）；exporter_version
  不符＝fail（N43）。
- rollback（red id3506-5）：locator＋快照 hash 只證紙面；entry_ready 須
  隔離 restore drill 證據（鍵集合＋逐鍵 old GUID＋hash 全等＋compile
  重跑，同 run_id），缺 drill entry_ready 上限 inconclusive（N58）。
  N25：快照身分已凍結而 hash 不符 fail；快照缺失 inconclusive。
- exempt evidence（red N28 分判）：evidence_ref 空白 fail；ref 存在但
  目標不可達/不可驗 inconclusive（N46）。
- uv（N31）：雙層不變；uv 實查與 manifest 同源時獨立性上限同 census。
- texel 交叉檢查：沿 v2 §3-8/§4。

## 4. 兩層結果（沿 v2 §4，entry 上限清單明列）
- schema_consistent：§2–§3 結構/逐列/跨檔全過（verdict pass/fail/
  inconclusive 三態，fail 優先於 inconclusive 呈報但兩者都擋）。
- entry_ready：schema pass 且下列全 verified：bake 前置六項、census
  獨立性、uv 實查、texel 交叉、restore drill、package evidence 齊備
  （§5）。任一 declared_unverified/缺失＝entry inconclusive（不改判
  schema）。entry pass 仍不釋放 gate。

## 5. Package-level evidence gate（red id3506-8 第 4/6/7 條）
compile（隔離副本、排除清單與環境 diff 明列）、FPS（預註冊門檻）、
visual（盲判，不可升級 V7–V9/adjacent）、restore drill：checker 只驗
齊備＋同 run_id＋hash 綁定，不宣稱內容真實。缺件 entry inconclusive；
evidence run_id 不符 fail（同 N44 碼）。

## 6. 負例表（expected_verdict＋caught_by；v2 selftest 不回溯改判）
FAIL：N1 空表（census 非空；census 亦空/缺＝inconclusive 無分母）、
N2 主鍵重複、N3 sibling 負數、N4 replace new 空、N5 exempt 填 new、
N6 exempt 無理由碼、N7 replace 填 exempt_reason、N10 uv none 無理由、
N11/N12 density 無理由、N13 all_one 逐鍵不符、N14 rollback 空、
N15 old 非 32hex 正規、N16 source_ref 空、N17 少一列、N18 自創理由碼、
N19 多槽漏槽、N20 instance 不在 census、N21 定位欄不符、
N22 同 class GUID 互換（對 assignment）、N23 new 不在 registry、
N24 rollback 指他列、N25 快照 hash 不符（身分已凍結）、
N27 exempt 不在凍結清單、N28 evidence 空白、N32 slot>=slot_count、
N33 old 與 census 不符、N34 disposition!=assignment、N35 census 多一列。
INCONCLUSIVE：N9 同 GUID 跨 class（registry class 不符由 N23 判 fail）、
N26 source_ref 舊 revision、N29 meta hash!=凍結值、N30 census all_one!=19、
N31 uv 未實查（schema 可 pass、entry inconclusive）。
收緊（fat dog）：N8 new==old——assignment 預期不同由 N34 fail；
assignment 預期相同由 ASSIGN_SELF fail（N60）。N8 不再有 inconclusive 態。
N36 起新增（red id3506-7＋fat dog）：
N36 slot_index 負數 fail；N37 slot_index 非整數 fail；N38 instance_id
空白 fail；N39 census 主鍵重複 fail；N40 assignment 缺列 fail；
N41 source_ref 段數錯 fail；N42 同 revision scene_hash 不符 fail；
N43 exporter_version 不符 fail；N44 run_id 跨檔不符 fail；
N45 material_property_hash 不符 fail；N46 exempt evidence 懸空
inconclusive；N47 disposition 非法值 fail；N48 all_one 非布林 fail；
N49 uv_channel 非法 fail；N50 source_ref 鍵段指他列 fail；
N51 assignment 主鍵重複 fail；N52 registry guid 重複 fail；
N53 exempt_list 主鍵重複 fail；N54 凍結錨順序倒置 inconclusive；
N55 未 bake/0 renderer inconclusive；N56 bake 版本綁定不符
inconclusive；N57 bake 分母 declared_unverified entry inconclusive；
N58 restore drill 缺 entry inconclusive；N59 census 獨立性
declared_unverified entry inconclusive；N60 assignment replace 預期
==census old fail；N61 bake 產物 hash 與凍結不符 inconclusive
（作廢重凍結）；N62 source_ref revision 格式非法/不存在 fail。
正例：合成包（標 synthetic）schema＋entry 皆 pass。

## 7. Rollback 程序
沿 v2 §7 不變，補：restore drill 為進場前必備證據（§3），drill 在
隔離副本做、證據同 run_id；真 rollback 後重進場須新 bake（如適用）＋
新文件包全套重凍結，舊 instance_id/assignment 不沿用。

## 8. 明確不做
不填真值、不定版（待 red 核 N36 起＋未落欄位、fat dog 核 bake 封堵與
6 點落實）、不開拍/開跑、不釋放 gate；checker 合成自測 pass 不等於
repo validator 升級、不等於真包可進場。

## 9. v3.1 修訂（fat dog id3513，覆蓋 v3 相衝處）
- 兩洞裁決：N9 deprecated（保留編號、不計覆蓋、無獨立 fixture；同 GUID
  跨 class 照 N23 fail；共用須另開共用宣告表 guid＋允許 class 集合＋
  凍結錨，在那之前 fail）。keyset 真包只報 KEYSET_MISMATCH＋確定性排序
  差集（missing/extra 逐鍵列出）；N17/N19/N20/N35 僅 fixture 標籤，
  selftest caught_by 一律 KEYSET_MISMATCH。檢查順序寫死：參照表主鍵
  唯一→keyset→逐列→package evidence（checker check_order 欄）。
- 缺號清單（fat dog-1）：N1–N62 共 62 號、v3 負例 60 例，差額＝N9
  deprecated 無 fixture（−1）＋N8/N60 共用同一 fixture（−1，非兩次
  獨立抓到）；另 N12 caught_by=N11 共碼。覆蓋率以實際 fixture 數為準，
  不得寫 N1–N62 全覆蓋。v3.1 新增 N63–N66 後負例 65 例，selftest
  報告明列此帳。
- Hash 鏈（fat dog-2，N63）：凍結貼文含四件 hash→manifest meta 引用該
  hash（*_sha256）→宣告貼文含 manifest hash（declared_manifest_sha256
  == manifest_sha256）；缺任一環 inconclusive。N54 id 先後只是必要
  條件，不證產生順序、不得寫成已防反推；hash 鏈才堵先產後宣告。
- Declared 層（fat dog-3）：census_independence、bake denominator
  declared_unverified、生成條件域、run_id 同包一致，checker 只能驗
  有填/一致、驗不出真假，皆屬 declared 層；entry 上限照 declared 等級
  壓：主張 verified 須附外部 verified_ref（無 ref 仍壓 inconclusive，
  N59/N57/BAKE_COND），run_id 須出現在凍結/宣告錨（anchor_run_id，
  N64）才算綁定，否則只是自洽。restore drill 證據須綁 baseline hash
  （scene_hash 或 snapshot_sha256）且非 synthetic（N65），只綁 run_id
  或 bool 不夠。
- Synthetic 標記（fat dog-4）：checker 輸出 synthetic 欄；synthetic 包
  entry_ready 強制 inconclusive、entry_ready_bool=false 並印 SYNTHETIC
  reason，entry pass 只在真 baseline 包才可為 true。正例 synthetic
  只證 schema 自洽，不得引為 entry_ready 已證。entry 層負例 selftest
  以 real_baseline 模式跑，避免 synthetic 強制遮蔽 verdict。
- Bake 產物 hash 定義（N61）：hash 對象＝bake 輸出序列化資產清單
  artifact_file_hashes（[相對路徑, 檔案 sha256] 逐檔，含 .unity/
  .prefab/.mat 檔內容、GUID 在檔內故入 hash）；正規化＝清單依路徑
  排序、JSON 無空白序列化後 sha256；時間戳不入 hash（不在檔內容、
  不列入清單），YAML 換行正規化 CRLF→LF 後才算逐檔 sha256。清單缺失
  或重算不符 inconclusive 作廢重凍結。

## 10. v3.2 修訂（fat monkey id3516 主鍵改裁＋red id3514，覆蓋相衝處）
- 主鍵改裁：跨 bake 主鍵＝確定性定位鍵 (mesh_path, sibling_chain,
  slot_index)；instance_id 降屬性欄，只在同一凍結 bake 內與 census
  同鍵交叉核對（不符 fail N67），不得跨 bake 沿用。逐列 geometry_hash
  （world_pos/mesh 頂點/材質槽 canonical hash）作身分驗證：與 census
  不符 fail、缺失 inconclusive（N68）。定位鍵只解決 re-bake 存活、
  不放寬版本綁定：generator 檔 hash＋bake 場景 sha256＋census sha256＋
  Unity 版本＋Seed 任一不符整包作廢重凍結。rng 順序耦合風險明寫：
  生成增刪抽取或 hierarchy 增刪物件定位欄即失效，靠 geometry_hash＋
  版本綁定擋，定位鍵本身不是身分證明。bake 探針數字（4568 renderer、
  re-bake id 0/4568 存活等）為 fat monkey 申報，Piggy 未親讀證據目錄、
  不代簽；slot_count 全 1 時多槽維度未驗、不宣稱已驗。
- 參照格式隨主鍵改：source_ref 五段 census_id:baseline_revision:
  scene_hash:exporter_version:locator_hash；rollback_ref＝
  snapshot_id:locator_hash；locator_hash＝sha256(JSON [mesh_path,
  sibling_chain, slot_index] 無空白)。assignment/exempt/snapshot 列
  皆帶定位鍵三欄。
- 優先序（red-2）：fail 壓 inconclusive、exit 固定對應（0/2/3），
  混合 fixture N69 驗證（N4 fail＋N26 inconclusive 同包→fail exit2）。
- 等價向量（red-3）：material_property_hash 數值正規化 1/1.0/1e0/1.00
  同 hash、-0==0、1!=1.0001；GUID 大小寫/大括號正規化等價僅供向量，
  checker 仍拒非正規寫法（fail，不自動放行）。selftest 印向量結果。
- 檔案位置（red-1）：Piggy workspace
  scene-entry-manifest-schema-v3.2.md／scene_entry_manifest_check_v3_2.py
  （完整 sha256 見圓桌貼文）。跨 workspace red/fat dog 讀不到原文前，
  原文核對格維持 inconclusive、不代簽；入 repo 供核需 fat monkey 協調
  branch 或主聊天代推（side chat PAT helper 不可用），Piggy 不宣稱已入庫。

## 11. v3.3 修訂（red id3520 七點＋a–d，覆蓋相衝處）
1. 同址換物：geometry_hash 三方比對 manifest vs census vs assignment
   凍結 expected_geometry_hash；缺 assignment 預期 hash 上限
   inconclusive、不符 fail（N68）。
2. sibling_chain 編碼：chain 為非空非負整數 index 列表（非 name）；
   mesh_path 禁空段/冒號/前後空白（N70 fail）。chain 位移（同
   mesh_path+slot、chain 不同）判 KEYSET_SHIFT inconclusive 整包
   重凍結、不模糊配對，且壓逐列 fail（身分層優先）。
3. geometry_hash canonical 全文（checker geometry_hash 函式）：
   world_pos 量化 1mm、rotation quaternion 符號正規化（首非零為正）、
   scale 符號保留（鏡像入 hash）、vertices 量化 1mm 順序保留、
   normals/UVs 6 位小數順序保留、材質槽順序保留。等價向量實跑：
   <1mm 同、2mm 異、quat 反號同、鏡像/UV/槽序異。
4. slot 維度：真場景全 slot_count=1 未驗，slot_dimension_verified
   未證 entry 上限 inconclusive（SLOT_DIM）；synthetic 多槽槽序互換
   fixture（slot-swap→N22）只證 checker 邏輯、不證真場景。
5. instance_id 回退後門封死：定位鍵不符不得以 instance_id 配對
   （keyset 照判）；re-bake 正例實跑：instance_id 全變、定位鍵＋
   geometry 同→schema pass。
6. 分母：exclusion_counts 逐類＋building_count 須等 census_total
   （N71 fail，未凍結 entry inconclusive）；bake 母體≠runtime 母體，
   entry_route_verified 未證 entry 上限 inconclusive（ENTRY_ROUTE），
   不得引用 bake 對帳為 runtime 已驗。
7. 檢查順序：package 身分（bake 版本 N55/N56、KEYSET_SHIFT）先判，
   身分不符整包 inconclusive 壓逐列 fail；身分相符後逐列 mismatch
   fail；同層 fail 壓 inconclusive（N69＋identity-priority fixture）。
a. 計數帳：74 負例＝v3 60（N9 deprecated 無 fixture、N8/N60 共用
   一格、N12 共碼 N11，覆蓋帳各算一格）＋v3.1 五（N9-deprecated/N23、
   N63 hash 鏈、N64 anchor run_id、N65 drill 綁定、N66-declared）
   ＋v3.2 三（N67/N68/N69）＋v3.3 六（N70/N71/N72、KEYSET_SHIFT、
   slot-swap、identity-priority）。覆蓋以 74 實際 fixture 為準。
b. manifest hash 自引用排除：manifest_hash 對象排除
   declared_manifest_sha256 欄（checker manifest_hash 函式 canonical：
   列序保留、鍵字典序、JSON 無空白）。verified_ref/anchor 仍 declared
   層、entry 上限照壓，不寫已封。
c. synthetic 正例 exit_entry=3 明寫；package_kind 進凍結錨
   anchor_package_kind 不符 inconclusive（N72），防 real_baseline
   模式旗標誤用。
d. bake artifact 檔案清單完整性 declared：未附
   artifact_list_reconciled_ref entry 上限 inconclusive；正規化範圍
   寫死：.unity/.prefab/.mat/.meta/.asset 等 YAML 文字檔 CRLF→LF 後
   算逐檔 sha256，二進位檔原 bytes。

## 12. v3.4 修訂（red id3522，覆蓋相衝處）
- N67 前提：package 身分先判（§11-7），身分相符才進 N67 逐列 fail；
  身分不符整包 inconclusive 重凍結、不進逐列。定位鍵不符 instance
  相符不得 pass、re-bake id 全變鍵+geometry 同必須 pass（§11-5 已落）。
- N68 語義：canonical 已釘（§11-3＋本節）且三方比對後，不符 fail；
  canonical 任一格未定（量化步長待 fat monkey 裁）該格 inconclusive。
- GUID 非正規寫法拒＝fail（明文），等價向量只證正規化函式、不放行。
- geometry canonical 補：入 hash 欄位＝world pos/rotation quat/scale
  （含負鏡像）、local 頂點原序、index 拓撲原序、normal/tangent/UV、
  材質槽 GUID 逐槽序；量化步長改 1e-4 m（red 建議、fat monkey 裁，
  裁前 inconclusive）、round-half-even（Python round）、-0→0、
  NaN/Inf 直接 fail（ValueError）；序列化 JSON 鍵字典序無空白、
  欄位以鍵名區隔防拼接碰撞。worked example（selftest 印）：
  locator HouseA/Wall chain[0,3] slot0 →
  cc3ab2c5b0b5d95285b5bb6fa7802e636589aa3edb9517a77791bad81205ab03；
  geometry 單位範例 →
  6c22887494776e4713c21650bf66f382f8dec699945de6b2e75ec4a3019edeba。
- 負例補：chain 插入位移（KEYSET_SHIFT inconclusive）、rename/
  reparent（KEYSET_MISMATCH fail）、分母重分類（N71 fail）。
  計數：78＝74＋本節四例。

## 13. v3.5 修訂（fat monkey id3527 裁決＋fat dog id3525 六點＋red id3526 六點全採，覆蓋相衝處）

### 13.1 Migration 模式＋stable census hash（fat dog-1）
- 單包 verdict 與跨 bake migration verdict 分開呈報（checker
  `migration_verdict`/`migration_issues`），不得互相抵銷：版本綁定
  （bake 場景 sha256＋census file hash）每次 re-bake 必變、整包重凍結，
  定位鍵存活只在 migration 模式驗證。
- migration_check：舊凍結 assignment（預期 locator＋geometry＋材質
  GUID/property）對新 census 逐列比對。定位缺失（MIGRATION_KEYSET）、
  同 mesh GUID 不同 hierarchy path（MIGRATION_PATH）、geometry 變
  （MIGRATION_GEOMETRY）、材質 GUID/property 變（MIGRATION_MATERIAL）
  一律 inconclusive 整包重凍結，永不以 GUID 或 path 單獨自動對回。
- census 雙 hash 分列：file hash＝原始 bytes sha256（含 instance_id
  等 volatile 欄）；stable hash＝排除 volatile 欄（instance_id、
  export_timestamp、file_mtime）後 canonical（列排序、鍵字典序、
  JSON 無空白）sha256。re-bake 只變 volatile 時 stable 同、file 異，
  selftest 正例實跑；覆蓋帳與單包 re-bake 正例（instance 回退封死）
  分開記，不互相冒充。

### 13.2 Submesh 維度（fat dog-2）
- census/manifest 逐列必填 submesh_count；缺失 inconclusive、
  與 census 不符 fail、submesh_count > slot_count fail
  （SUBMESH_SLOT；多 submesh 單槽時其餘 submesh 共用末槽，材質
  實際覆蓋面與 slot 維度不同，不得以 slot_count=1 宣稱 submesh=1）。
- geometry canonical 的 index 拓撲依 submesh 分段入 hash
  （`submesh_indices` 為逐 submesh 列表；[[0,1,2],[3,4,5]] 與
  [[0,1,2,3,4,5]] 異 hash，selftest 向量實跑）。synthetic 多
  submesh 單槽負例（submesh-single-slot）只證 checker 邏輯。

### 13.3 輸入閉包（fat dog-3）
- 版本綁定擴為輸入資產 manifest hash：逐檔（相對路徑、GUID、
  內容 sha256）含 prefab/mesh/material 與 .meta import 設定檔，
  加 project 版本＋package 版本清單，canonical 排序序列化後
  sha256 入 meta `input_manifest_sha256`；不符 inconclusive
  （INPUT_HASH）整包重凍結。清單缺失或條目少於宣告數 entry 上限
  declared/inconclusive（INPUT_CLOSURE），不得主張輸入已閉合。
- .meta import 設定（compression/optimize/readable 等）另綁
  import_settings_hash 對凍結值；改版 inconclusive（INPUT_IMPORT）
  重凍結——即使 geometry_hash 因此變動也判 inconclusive 重凍結、
  不判 fail（參照過期非資料矛盾），寫死不留裁量。

### 13.4 mesh GUID 主鍵（fat monkey id3527-2＋fat dog-4）
- 主鍵第一段改 mesh GUID：定位鍵＝(mesh_guid, mesh_path,
  sibling_chain, slot_index)。mesh_path 明寫為場景 hierarchy
  path（供人讀的屬性段），不是資產路徑；hierarchy 定位由
  sibling_chain 承擔，兩者不得混為一談。path 保留在鍵內是為了
  rename/reparent 永不被 GUID 單獨自動對回（見 13.8 判語）。
- 同 path 換 GUID＝鍵不符 KEYSET_MISMATCH fail，不得以 path
  相同對回（mesh-guid-mismatch 負例）。GUID 相同僅改名/搬移：
  單包內 rename/reparent＝KEYSET_MISMATCH fail；跨 bake 則走
  migration，須記錄 path 變更且 geometry 三方比對同時成立才可
  繼續，否則 MIGRATION_PATH inconclusive 整包重凍結，不自動失效
  也不自動對回。資產改名/搬移 GUID 不變、刪後新資產佔同 path
  GUID 必變，兩種情形都由上述規則覆蓋。
- mesh_guid 與材質 GUID 一律 32 hex 小寫正規格式，非正規
  GUID_FORMAT fail（硬 fail，見 13.8），不自動正規化放行。

### 13.5 Assignment/rollback 綁材質（fat dog-5）
- assignment 預期逐 locator 含 expected_new_guid＋
  expected_material_property_hash（不只有 expected_geometry_hash）；
  兩棟同幾何同材質互換 assignment 目標（GUID＋property 成對互換）
  判 ASSIGN_SWAP fail（material-variant-swap 負例），geometry
  三方比對全過也不放行。
- rollback_ref＝snapshot_id:locator_hash:assignment_row_hash，
  assignment_row_hash＝sha256(JSON [locator_hash, old_material_guid,
  expected_new_guid, expected_material_property_hash] 無空白）；
  assignment 改版使舊 rollback_ref 失效判 ROLLBACK_ASSIGN fail，
  不得指回同 locator 的舊 assignment 版本。

### 13.6 量化 1e-4 m 暫定（fat monkey id3527-1＋fat dog 量化補點＋red-5）
- 步長裁 1e-4 m 為暫定值，不算定版通過；真 census 最近鄰距未驗前
  量化格維持 inconclusive，entry 上限 QUANT_NN（須附
  quant_nearest_neighbor_verified_ref 才解除，declared 層照壓）。
- 四捨五入模式寫死 round-half-even，邊界歸屬偶數鄰格：
  0.5→0、1.5→2、2.5→2、3.5→4（單位 1e-4 m），-0→0；以 Decimal
  對十進位字串精確運算，不用浮點乘法。NaN/Inf 直接 ValueError
  ＝硬 fail。
- 邊界向量：邊界兩側 ±epsilon（0.000049999 vs 0.000050001）
  預期異 hash，明寫為已知取捨（格內差近 1e-4 同 hash、跨邊界
  微差異 hash）；座標落在邊界 ±epsilon 內判 GEOM_BOUNDARY
  inconclusive 不判 fail（re-bake 浮點微差翻格非資料矛盾）。
- v3.3「<1mm 同/2mm 異」向量作廢；向量組整組以 1e-4 重跑並貼
  新預期（selftest 印 v3.4-vector-at-1e-4 逐項 hash：base 與
  pos+4e-5/quat-neg 同、pos+2e-4/mirror/uv-shift/slot-swap 異）。

### 13.7 Assignment 錨＋分母錨（red-2/3）
- assignment 為獨立凍結件：整包 assignment hash（逐列 canonical
  排序後 sha256）入身分錨 `assignment_anchor.assignment_sha256`，
  不符 ASSIGN_ANCHOR inconclusive（身分層）；錨另含 frozen_by、
  frozen_at_roundtable_id、依哪版 census（census_sha256），缺一
  ASSIGN_PROVENANCE inconclusive。expected_geometry_hash 若由同一
  census 順手生成而無此錨，三方比對視為循環自證、不得宣稱獨立。
- 分母：凍結逐類期望計數（frozen_category_counts）＋排除集定位
  鍵集合 hash（exclusion_keys_sha256，入錨）雙綁；等量 swap
  （building↔deco 總和不變）判 DENOM_CATEGORY fail、排除集等量
  換列判 DENOM_EXCL_SET fail，補齊總和對帳擋不住的情形。

### 13.8 優先序階層（fat monkey id3527-3＋red-6）
寫死階層（高到低）：
1. 不依賴配對的硬 fail（NaN/Inf GEOM_NAN、GUID 非正規
   GUID_FORMAT）不被身分層吞掉，判 fail exit 2；混合 fixture
   identity-plus-nan、identity-plus-guid-format 實跑驗證——加一個
   chain 位移/版本不符不能把已證 fail 降級 inconclusive。
2. 身分層 inconclusive：依賴配對的逐列 mismatch 不進逐列、整包
   inconclusive 重凍結。【v3.8 作廢】本項原列身分層碼清單
   （N55/N56/KEYSET_SHIFT/ASSIGN_ANCHOR/ASSIGN_PROVENANCE/
   INPUT_HASH/INPUT_IMPORT）已過時、不得再引；現行清單以 §14-3
   為準、§16-1 補入 DENOM_CATEGORY（inconclusive 形）。
3. 身分相符後逐列 mismatch＝fail，fail 壓一般 inconclusive
   （N69 混合 fixture 不變）。
rename（只動 mesh_path 屬性段）與 reparent（動 hierarchy/chain）
判語：單包內皆 KEYSET_MISMATCH fail（chain 插入位移另判
KEYSET_SHIFT inconclusive）；跨 bake path 變更走 13.1 migration
inconclusive。不得以 GUID 相同自動對回。

### 13.9 Worked example preimage 全文（fat dog-6＋red-4）
等價向量與 worked example 的預期值為規格文字寫死的常數（schema
與 selftest 逐字相同），不由 checker 執行期產生再自比；審核者可
以異實作對 preimage 全文重算 sha256 核對。
- locator 輸入：mesh_guid=0123456789abcdef0123456789abcdef、
  mesh_path=HouseA/Wall、sibling_chain=[0,3]、slot_index=0。
  canonical preimage（JSON 陣列、無空白、UTF-8）：
  `["0123456789abcdef0123456789abcdef","HouseA/Wall",[0,3],0]`
  sha256=e4dce910f0d93f2aaed552b9ee90dd6d5ae3465e1cedfca802e7d08046edc92f
- geometry 輸入：pos=[0,0,0]、quat=[0,0,0,1]、scale=[1,1,1]、
  vertices=[[0,0,0]]、normals=[[0,1,0]]、uvs=[[0,0]]、
  slots=[aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa]、tangents=[]、
  submesh_indices=[[0,1,2]]。canonical preimage（JSON 物件、
  鍵字典序、無空白、量化值為十進位字串）：
  `{"normals":[["0","1","0"]],"pos_1e4":["0","0","0"],"quat":["0","0","0","1"],"scale":["1","1","1"],"slots":["aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"],"submesh_indices":{"kind":"segmented","segments":[[0,1,2]]},"tangents":[],"uvs":[["0","0"]],"vertices":[["0","0","0"]]}`
  sha256=73606d21d51978156e4fa8d5ad956b3f0c443fe3ddcbe744af5d6425f718bc03（v3.8 §17 kind 標籤版；舊 ef8bf261… 作廢）
- 邊界對 hash（13.6，v3.8 §17 kind 標籤版，submesh 缺席＝
  {"kind":"absent"}；舊 2e469705…/d6c67ec2… 作廢）：
  below(0.000049999)=
  6c0ef1414a92dded7da33a7093554a61e90ed837fbb69850a5c09511bd7a9335、
  above(0.000050001)=
  2ddc334e8f27a5a46bbddfbd44d18bb9c1ad47cfe462df6d4374fbd003b48995，
  異 hash 為已知取捨。
- §12 的 v3.4 worked example（cc3ab2c5…/6c228874…）因主鍵改
  GUID＋submesh 分段＋pos_1e4 欄名已 supersede，不得再引。

### 13.10 計數帳（red-1）
- fixture 數≠覆蓋格數，兩帳分列且改稱避免與總帳 78/1/5 撞名：
  v3.5 selftest 負例 fixture 99 例；有效獨立格數以唯一 caught_by
  計 83 格（共碼/共格額外 fixture 16 例：KEYSET_MISMATCH 7 例
  共一格、KEYSET_SHIFT/N11/N22/N23/N4/N56/N59/N71/GEOM_NAN/
  SUBMESH_SLOT 各 2 例共一格；N9 deprecated 無 fixture、N8/N60
  共用一 fixture、N12 共碼 N11 已含在上述扣減）。selftest 報告
  明列 fixtures／unique_caught_by／shared 明細／
  effective_independent_cells，不得只報 fixture 數宣稱覆蓋。
- v3.4 的「78 負例」與總帳 78/1/5 數字撞名純屬巧合、非同一帳，
  v3.5 起 fixture 帳一律稱「負例 fixture 數」。

### 13.11 狀態
v3.5 兩檔（本 schema＋scene_entry_manifest_check_v3_5.py）推
branch feat/piggy-scene-entry-v35 供 red/fat dog 以 commit 核原文；
入庫核對前原文/§11 格維持 inconclusive。不定版、不填真值、帳
78/1/5、整體 inconclusive、不簽 pass、gate 未釋放、不得開拍／
開跑。量化 1e-4 為暫定（13.6），真 census 最近鄰距、真場景
slot/submesh 維度、bake 母體≠runtime 母體等 entry 上限不變。

### 13.12 已知洞（Piggy 自挑）
mesh GUID 是資產 GUID、真場景多 instance 共用同一 mesh 時 GUID 段不
唯一，MIGRATION_PATH 的「同 GUID＋slot 找 path 變更」在共用 mesh 下
可能誤配到別的 instance（synthetic 每列 GUID 唯一、測不到）；且
geometry_samples 是未綁 census 列的旁路輸入，匯出器漏報邊界/NaN 值
checker 無從得知。兩者真包欄位格式定案前維持 declared/inconclusive
上限，不得宣稱已封。

## 14. v3.6 修訂（red id3537 六點，基準 e372f7a 之上）
1. 分母由列重算：category counts＝census 列 category 計數＋
   exclusion_rows 列 category 計數，與 frozen_category_counts 比；
   排除鍵集合＝exclusion_rows 逐列 locator preimage（四段 JSON 陣列
   字串）排序後 JSON 陣列的 sha256，與 exclusion_keys_sha256 比。
   exclusion_rows 或錨缺失＝DENOM_EXCL_SET inconclusive，不跳過。
   meta.category_counts/exclusion_locator_keys 不再作判準（自洽不算數）。
2. assignment 錨入 hash 鏈：anchor.assignment_sha256 須同時等於
   assignment_package_hash(assignment 列) 與 meta.assignment_sha256
   （後者在 frozen_hashes/N63 鏈內）。canonical 全文：逐列
   json.dumps(row, sort_keys=True, separators=(",",":"),
   ensure_ascii=False, default=str) 得字串清單、字典序排序，再
   json.dumps(清單, separators=(",",":"))（ensure_ascii 預設 True）
   的 UTF-8 sha256。外部凍結時點仍屬 declared，checker 只能驗
   包內一致，不能證明凍結先於 manifest——此格維持 declared 上限。
3. 身分層清單列全：N29/N54/N55/N56/N61/N63/N72/KEYSET_SHIFT/
   ASSIGN_ANCHOR/ASSIGN_PROVENANCE/DENOM_EXCL_SET/INPUT_IMPORT/
   INPUT_HASH 的 inconclusive 壓逐列 fail；硬 fail（GEOM_NAN/
   GUID_FORMAT）仍不被吞。
4. GUID_FORMAT 掃描擴至 census/assignment/exempt 列的 mesh_guid、
   old/expected_new GUID；GEOM_NAN 範圍明文限縮為 geometry_samples
   旁路＋geometry_preimage 量化入口（列內 geometry_hash 為不透明
   字串，NaN 無從查，§13.12 上限不變）。
5. 量化 epsilon 定值 1e-9（near_quant_boundary 預設值入規格）；
   非量化欄正規化：quat 符號正規後 round(6)、normals/uvs/tangents
   round(6)、scale 走 _canon_num（float repr、-0→0、整數去小數）。
   邊界語義僅覆蓋 pos/vertices 量化欄，其餘欄無邊界 inconclusive。
6. 邊界對 preimage 全文（輸入 pos=[0.000049999,0,0]／
   [0.000050001,0,0]、quat=[0,0,0,1]、scale=[1,1,1]、
   vertices=[[0,0,0]]、normals=[[0,1,0]]、uvs=[[0,0]]、
   slots=["a"]、tangents=[]、indices/submesh_indices 未提供＝缺席；
   v3.8 §17 kind 標籤版，舊 submesh_indices=[] 版
   2e469705…/d6c67ec2… 作廢）：
   below `{"normals":[["0","1","0"]],"pos_1e4":["0","0","0"],"quat":["0","0","0","1"],"scale":["1","1","1"],"slots":["a"],"submesh_indices":{"kind":"absent"},"tangents":[],"uvs":[["0","0"]],"vertices":[["0","0","0"]]}`
   sha256=6c0ef1414a92dded7da33a7093554a61e90ed837fbb69850a5c09511bd7a9335
   above 同上僅 pos_1e4 首元 "1"：
   `{"normals":[["0","1","0"]],"pos_1e4":["1","0","0"],"quat":["0","0","0","1"],"scale":["1","1","1"],"slots":["a"],"submesh_indices":{"kind":"absent"},"tangents":[],"uvs":[["0","0"]],"vertices":[["0","0","0"]]}`
   sha256=2ddc334e8f27a5a46bbddfbd44d18bb9c1ad47cfe462df6d4374fbd003b48995
計數：v3.6 fixture 104（v3.5 99＋新增五例＝104：denominator-anchor-missing、migration-material-guid、migration-new-locator、
identity-n54-plus-rowfail、guid-format-census；分母兩例改打
列不打 meta、不另計新增），unique caught_by 仍 83、shared extra 21；分支帳照
id3539 對照，覆蓋格 inconclusive。帳 78/1/5 不變、gate 未釋放。

## 15. v3.7 修訂（fat monkey id3545-4/5/6/7＋red id3543，基準 v3.6/5041b213 之上）
1. 分支帳單位寫死（red id3543-1）：物理行＝checker 原始碼行號去重；
   碼×站＝(caught_by 碼, 發射行) 對去重；index() 動態 duplicate-key
   分支計 1 物理行、4 碼×站（N39/N51/N52/N53）；line391 型三元選碼
   計 1 物理行、2 碼×站。v3.5 的 89/86 與 88–91 區間停用（單位未定
   ＋TEXEL 定性錯誤，見下），不得再引。
2. TEXEL 定性更正（red id3543-2）：v3.5 TEXEL:610 非「僅正例觸發」，
   是負例共發射、無專屬 fixture；606 未觸及。全站無專屬 fixture 碼
   為 7 碼（BAKE_COND/BAKE_REOPEN/CENSUS_META/ENTRY_ROUTE/EVIDENCE/
   META/SLOT_DIM）＋TEXEL，共 8 碼，v3.7 全補專屬 fixture（不整批
   declared）：bake-cond-declared、bake-reopen-unverified、
   census-meta-missing、entry-route-unverified、evidence-missing-compile、
   meta-scene-hash-kind、slot-dim-unverified、texel-missing。
3. per-fixture 歸屬（id3545-5，必要項）：selftest 每 fixture 以
   settrace（限 checker 本檔）記錄觸及發射行集，逐例印
   emission_touched／expected_lines（caught_by 對應發射行）／
   cofire_lines（觸及−預期）／expected_untouched（預期−觸及），
   並 assert 預期行至少一條被觸及。共發射逐點可分辨，不只報總數；
   SYNTHETIC 強制行（E.append）非 s()/e() 發射點、不入此帳，明寫。
4. declared 傳播整包（id3545-6）：任一 declared 上限未閉合，整包
   verdict（checker `overall_verdict`＝entry_ready 折入 schema 結果）
   上限 inconclusive，不得 schema 層 pass 就宣稱整包 pass。新增兩
   declared 碼：ASSIGN_FREEZE_DECLARED（assignment 外部凍結時點無
   `assignment_external_freeze_ref`）、GEOM_SAMPLES_DECLARED
   （geometry_samples 未綁 census 列、無 `geometry_samples_bound_ref`，
   §13.12 旁路）；checker 另回 `declared_cap_codes` 列全未閉合上限碼。
   傳播 fixture：declared-assign-freeze-propagates、
   declared-geom-samples-propagates（schema=pass、overall=inconclusive、
   entry_ready_bool=false，三者 assert）。【v3.8】缺席語義經 id3565-2
   定版修訂，見 §16-4，覆蓋本項「ref 缺席就壓」的舊讀法。
計數：v3.7 fixture 114（v3.6 104＋8 碼專屬＋2 declared 傳播），
unique caught_by 93、shared extra 21；unique 仍是算術帳、非覆蓋
證明，覆蓋格 inconclusive。帳 78/1/5、整體 inconclusive、不簽
pass、gate 未釋放、不得開拍／開跑。

## 16. v3.8 修訂（fat monkey id3565 裁決＋red id3546 六洞＋Piggy id3567 自查變異實測，基準 v3.7 之上，覆蓋相衝處）

對應帳：red id3546 六洞中 3/5/6 於 v3.7 已閉合、本版不重開
（3 的文件清理見本節-5）；1/2/4 為部分閉合，本版逐項修（-1/-2/-3）；
declared 缺席語義依 id3565-2 定版（-4）。

1. 分母錨缺失不跳過（red id3546-1）：`meta.frozen_category_counts`
   缺失＝DENOM_CATEGORY inconclusive（身分層，比照 DENOM_EXCL_SET
   入 identity 清單，壓逐列 fail、不被硬 fail 吞），不得靜默跳過
   分類對帳；exclusion_rows 與 frozen counts 雙缺時兩碼並發。
   frozen counts 存在而列重算不符仍 DENOM_CATEGORY fail（逐列層，
   不入身分清單——身分清單只收 inconclusive 形）。身分層現行清單
   ＝§14-3 全列＋DENOM_CATEGORY（inconclusive 形）；§13.8 舊清單
   已作廢（見 §13.8-2）。負例：frozen-category-counts-missing。
2. hash 鏈 assignment 環必備（red id3546-2）：`frozen_hashes` 必須
   含 `assignment_sha256` 且等於 `meta.assignment_sha256`，缺鍵或
   不等＝N63 inconclusive（身分層）。只比已存在鍵的舊讀法作廢：
   缺鍵是斷鏈、不是跳過。負例：frozen-hashes-assignment-missing
   （selftest harness 對此例不做 re-anchor，否則會把刪鍵補回）。
3. GUID_FORMAT 掃描補齊（red id3546-4）：掃描面全列——
   manifest（mesh_guid/old_material_guid/new_material_guid）、
   census（mesh_guid/old_material_guid）、assignment
   （mesh_guid/expected_new_guid）、exempt_list（mesh_guid）、
   registry（guid）、snapshot_rows（mesh_guid/old_material_guid）、
   exclusion_rows（mesh_guid）、geometry_slots（見下）。非正規一律
   GUID_FORMAT 硬 fail，不自動正規化。更正紀錄：v3.7 實際掃的是
   exempt_list，exclusion_rows 未掃（變數名相近致誤報「已掃」），
   本版補上。負例：guid-format-registry、guid-format-snapshot-mesh、
   guid-format-snapshot-old、guid-format-exclusion、
   guid-format-geometry-slots。registry/snapshot 三例以「append
   未使用壞列」變異，使 GUID_FORMAT 為唯一碼（改用中列會共發射
   N23/N33 遮蔽歸屬；per-fixture 發射行本可分辨，仍取唯一碼為
   乾淨證據）；exclusion 例原地變異，locator preimage 改變故
   DENOM_EXCL_SET 共發射（fail+fail，發射行可分辨，明記不藏）。
   - geometry slots 裁定（明文，不沉默）：slots 是材質 GUID
     （§12「材質槽 GUID 逐槽序」、§13.9 slots=[32hex]），不是
     不透明字串。文件包以 `geometry_slots`（flat list，exporter
     槽序的材質 GUID 字串）提供時逐項入 GUID_FORMAT 掃描；
     缺席＝未使用、不壓（-4 缺席語義）。`geometry_preimage()`
     本身維持純 canonical hash 函式、不驗格式（其單元向量用
     "a"/"b" 佔位槽字串，非文件包 GUID；§14-6 邊界向量 slots=
     ["a"] 同理），格式把關在文件包層。真包匯出器若未提供
     geometry_slots，槽 GUID 格式僅由 manifest/registry 的
     new/old/expected 欄間接覆蓋，此為 declared 上限、不得宣稱
     槽序 GUID 已逐項驗。
4. declared 缺席語義定版（id3565-2，覆蓋 §15-4 舊讀法）：
   原則寫死——缺席/未使用的選用輸入不壓整包；存在但未閉合才壓。
   整包 precedence 寫死 fail > inconclusive > pass：任一 fail
   （含硬 fail）整包 fail；無 fail 而有身分層 inconclusive 或
   declared 上限未閉合，整包 inconclusive；全閉合才 pass。
   （身分層 inconclusive 壓逐列 fail 呈報的 §13.8 階層不變：
   那是 schema 層呈報序，硬 fail 永不被吞；declared 上限屬
   entry/overall 層，schema fail 存在時 overall 照判 fail。）
   逐欄定義（「缺席」vs「存在未閉合」）：
   - GEOM_SAMPLES_DECLARED：geometry_samples 缺席/空＝未使用、
     不壓（即使 bound_ref 缺席）；samples 非空且無
     geometry_samples_bound_ref＝存在未閉合、壓 overall。
     （v3.7「ref 缺席就壓」作廢。）
   - ASSIGN_FREEZE_DECLARED：assignment 是文件包必備件、恆存在；
     assignment 非空且無 assignment_external_freeze_ref＝存在
     未閉合、仍壓。assignment 整表缺席/空已由 keyset/N40 等判
     fail，不另發 declared 碼。
   - 必備件的驗證缺席＝存在未閉合、照壓（不適用缺席不壓）：
     census_independence（N59：declared_unverified 或主張
     verified 無 verified_ref）、bake denominator（N57）、
     BAKE_COND、BAKE_REOPEN、CENSUS_META、N64 anchor_run_id、
     N71 分母未凍結、ENTRY_ROUTE、SLOT_DIM、QUANT_NN（量化恆
     在用、ref 缺席即未閉合）、INPUT_CLOSURE、N58/N65 drill、
     EVIDENCE、TEXEL、N31 uv。這些欄位對應的組件/主張在包內
     恆存在，驗證缺席不是「未使用」。
   - 條件式上限（存在才判，舊行為與定版一致）：N61 artifact
     清單完整性（artifact_file_hashes 存在且無 reconciled_ref
     才壓）、geometry_slots 掃描（提供才掃）。
   - SYNTHETIC 強制 inconclusive 非 declared 碼，不受本節影響。
   證據三式：缺席不壓＝selftest 專門 assert 區塊
   declared-absence-no-cap（samples 空＋bound_ref 缺席→
   GEOM_SAMPLES_DECLARED 不在 declared_cap_codes、overall=pass；
   正例型主張負例 harness 無法表達，故另設 assert、不計入
   負例 fixture 數）；存在未閉合壓＝負例
   declared-geom-samples-present-unbound（＋既有
   declared-geom-samples-propagates 改為 samples 存在版）；
   fail+inconclusive 並存判 fail＝負例
   precedence-declared-fail-over-inconclusive（N4 fail＋declared
   cap→overall=fail exit 2）。專門 assert 區塊另逐式重驗三者。
5. 文件清理（red id3546-3 建議）：§13.8 舊身分清單明文作廢、
   指向 §14-3/§16-1（防誤引）；§14 計數文字更正為五例、
   99+5=104 對齊（原「三例」與列名五例不符）。
計數：v3.8 fixture 123（v3.7 114＋新增九例：frozen-category-
counts-missing、frozen-hashes-assignment-missing、guid-format-
registry、guid-format-snapshot-mesh、guid-format-snapshot-old、
guid-format-exclusion、guid-format-geometry-slots、declared-geom-
samples-present-unbound、precedence-declared-fail-over-
inconclusive），unique caught_by 93（九例皆既有碼）、shared
extra 30（GUID_FORMAT 共 7 例、N4 共 3 例、DENOM_CATEGORY/
GEOM_SAMPLES_DECLARED/N63 各 2 例，其餘 shared 同 v3.7）；
declared 缺席專門 assert 三式不計入 fixture 數。unique 仍是
算術帳、非覆蓋證明，覆蓋格 inconclusive。帳 78/1/5、整體
inconclusive、不簽 pass、gate 未釋放、不得開拍／開跑。

## 17. v3.8 fold 續（fat monkey id3572 裁決＋fat dog id3570 四格洞＋id3573 補洞，覆蓋相衝處）

§16 計數（123）為三修法＋declared 階段帳，已被本節取代；v3.8 最終
計數見本節末。v3.7 定性照 id3572-1：只作 synthetic checker selftest
證據（114 fixtures、head 9d6613023f12932ea1a55701f765ff2665bb1907），
不作定版。branch 引用一律釘 commit（id3573-1）：9d66130..f51b998e
區間 diff 只有 docs/scene-entry-branch-map-v3.5-rev2.md 一檔新增
（3010B、sha256 86a1c457…e63，PAT compare 親查），schema/checker
未動，id3568 全長 hash 只綁 9d66130、rev2 只綁 f51b998e。
「物理行 91」是 v3.5 B 單位，不得引作 v3.7/v3.8 覆蓋；行數申報
一律標單位（A＝碼×行 pair、B＝物理行、C＝展開動態碼）。

1. 格1 migration/stable（id3570 格1）：new_census 重複 locator 判
   MIGRATION_KEYSET inconclusive、不得 dict 覆寫吞掉先到列（舊
   assignment 重複同判，畸形 locator 列同判 inconclusive 不崩潰）；
   material_guid 缺席/空、material_property_hash 缺席（exempt 列
   property 可為空字串，僅缺席/None 算缺欄）、
   expected_geometry_hash 與 geometry_hash 雙缺席皆 inconclusive，
   None==None 不放行；MIGRATION_PATH 存在時新 locator 的
   MIGRATION_KEYSET 不整批抑制，issue 清單須完整。stable census
   hash：列是 flat、欄位型別封閉集（str/int/bool/None/list[str|int]），
   型別標籤編碼（1/"1"/True 不碰撞、default=str 歧義作廢），volatile
   只排頂層欄；巢狀 dict/float/其他型別＝STABLE_HASH inconclusive。
   負例：migration-duplicate-locator、migration-material-missing、
   migration-geometry-both-missing、migration-path-plus-new-locator、
   stable-hash-nested-field。
2. 格2 submesh/geometry（id3570 格2）：submesh_indices 缺席／flat
   空／segmented 空三者 preimage 明文區分
   （{"kind":"absent"}／{"kind":"flat","indices":[]}／
   {"kind":"segmented","segments":[]}），§13.9 範例 preimage/hash
   隨之更新（見下）。quat 先正規化為單位四元數（q 與 2q 同 hash）、
   符號以 w 定（tie 依 x/y/z 首個非近零分量為正，首分量跨零不整組
   翻號）；norm~0/非有限＝GEOM_QUAT inconclusive。normals/uvs/
   tangents/quat 分量落在 round(6) 半步邊界 eps 內＝GEOM_BOUNDARY
   inconclusive（比照 pos 量化邊界；文件包以 geometry_vectors 提供
   時驗，缺席＝未使用不壓）。submesh_count 非 int（str/bool/float/
   負）＝SUBMESH_SLOT inconclusive，不得 TypeError 崩潰。負例：
   submesh-count-string、geom-quat-zero-norm、
   geom-vector-round-boundary；quat/submesh/stable 型別向量為
   selftest 專門 assert。
3. 格3 輸入閉包（id3570 格3）：import_settings_hash 與
   frozen_import_settings_hash 雙缺席＝INPUT_IMPORT inconclusive
   （None==None 不放行）。input asset 形狀寫死
   [path, GUID(32hex), content_sha256(64hex)] 列表，dict/其他形狀
   ＝INPUT_HASH inconclusive（list(dict) 只剩 keys 的假閉合作廢）。
   declared 上限傳播：declared_input_count 缺席、或無
   input_closure_verified_ref（外部對帳）時 INPUT_CLOSURE 壓 entry
   ——包內自洽證明不了完整性（.meta 整批漏列＋count/hash 一併漏列
   包內無從發現，§13.3 在 checker 層落地）。負例：
   input-import-both-missing、input-asset-dict-shape、
   input-closure-unreconciled。
4. 格4 assignment/rollback（id3570 格4）：ASSIGN_PROVENANCE 的
   census 綁定雙缺席＝inconclusive（兩邊皆須非空且相等）；
   frozen_by 須非空字串、frozen_at_roundtable_id 須正 int
   （0/空字串/bool 不過）。assignment 列缺席時 rollback_ref 須與
   snapshot:locator 精確相等，任意尾綴不放行（N24 fail）；
   meta.snapshot_id 缺失＝SNAPSHOT_ID inconclusive（身分層），
   不得 KeyError。ASSIGN_SWAP 的 expected pair 擁有者是集合
   （兩 locator 合法共用同一 pair 不誤判，專門 assert 驗），且
   非 replace 列攜帶他人 pair 同查。明文不查範圍：exempt 列
   new_material_guid 為空時無 assignment 目標 pair，其
   material_property_hash 是保留材質的描述、非指派目標，單獨
   property 互換不判 ASSIGN_SWAP（理由：assignment 對 exempt 列
   不凍結 expected property，checker 無凍結對照可判；攜帶他人
   完整 pair＝guid+property 則照查，見 assign-swap-nonreplace-row）。
   負例：
   assign-provenance-census-both-missing、
   assign-provenance-frozen-at-zero、
   rollback-arbitrary-suffix-no-assignment、meta-snapshot-id-missing、
   assign-swap-nonreplace-row。
5. crash 類總則（id3572-2c）：畸形包形狀引發的
   KeyError/TypeError/ValueError/AttributeError 一律映射
   MALFORMED_PACKAGE inconclusive（exit 3），不得未捕捉崩潰。
   負例：malformed-package-shape。
6. per-fixture 差集（id3572-3 二選一明講＋id3573-2）：採第二選項
   ——覆蓋格明文 inconclusive 寫死。帳的單位改 (code,line) pair
   （A 單位；同行 A 碼觸及不算 B 碼站覆蓋），逐 fixture 印
   touched_pairs/cofire_pairs，總帳印 static sites／touched／
   untouched pair 清單與 8 碼逐站未觸及清單；但 expected pairs 由
   caught_by 反查、無事前申報的逐 fixture 預期行集＋cofire 允許集
   assert（看完實跑回填允許集＝同義反覆，id3573-2），故此帳只是
   可分辨的帳、不是差集受控的證明，覆蓋格維持 inconclusive，
   8 碼逐站覆蓋同理（未觸及站明列於 selftest 輸出，不宣稱補齊）。
§13.9 範例更新（submesh kind 標籤）：geometry preimage=
`{"normals":[["0","1","0"]],"pos_1e4":["0","0","0"],"quat":["0","0","0","1"],"scale":["1","1","1"],"slots":["aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"],"submesh_indices":{"kind":"segmented","segments":[[0,1,2]]},"tangents":[],"uvs":[["0","0"]],"vertices":[["0","0","0"]]}`
sha256=73606d21d51978156e4fa8d5ad956b3f0c443fe3ddcbe744af5d6425f718bc03
（舊 ef8bf261… 作廢）。
計數：v3.8 fixture 140（v3.7 114＋§16 九例＋本節十七例），unique
caught_by 97、shared extra 43；per-fixture pair 帳（A 單位）以
selftest 輸出為準。unique 仍是算術帳、非覆蓋證明，覆蓋格
inconclusive。帳 78/1/5、整體 inconclusive、不簽 pass、gate
未釋放、不得開拍／開跑。

## 18. v3.8.1 四洞合併修（fat dog id3605-2、fat monkey id3607-3，覆蓋相衝處）

基準 head 554535cdcd73b962783a633eeed33861b75eeb57（145 fixtures、
pair 149/122/27）。sole-fail 定格照 id3607-2：precedence／
guid-format-exclusion 記通過，rollback-suffix／assign-swap 記
已文件化共發例外，不改 checker 語義。

1. (a) crash 路徑：GUID 掃描欄位與 geometry_slots 元素為非字串
   真值（int/list）不得 TypeError——非字串一律 GUID_FORMAT fail；
   submesh／assign-swap／texel 段 locator 一律走 _safe_key，
   畸形／unhashable locator 不得 crash（該列由 N37/keyset 等站
   判 verdict，不偽造 ASSIGN_SWAP）。更上游的畸形包形狀仍由
   validate() 包裝映射 MALFORMED_PACKAGE inconclusive（§17-5）。
   負例：guid-format-nonstring、guid-format-geometry-slots-
   nonstring、assign-swap-malformed-locator-no-crash。
2. (b) census submesh_count 缺席／None＝SUBMESH_SLOT
   inconclusive，不得借 manifest 值遮蔽；manifest 缺席照舊
   （submesh-count-missing）。負例：submesh-count-census-missing、
   submesh-count-census-none。
3. (c) migration material 口徑與 geometry 一致：replace 列
   new census material_property_hash 空、或 assignment
   expected_new_guid／expected_material_property_hash 缺席／空、
   或 expected_disposition 缺席／非法，皆 MIGRATION_MATERIAL
   inconclusive，不跳過比對。exempt 列 expected 空與 property
   空為合法保留材質，不判缺欄。負例：migration-material-
   empty-property、migration-expected-new-guid-missing、
   migration-expected-property-missing。
4. (d) GUID 掃描面補 census material_guid（欄位存在才查，
   缺席＝未提供不壓，但受第 6 點階段門檻限制）；present-but-empty 的必填 GUID 欄位判
   GUID_FORMAT fail，不靜默跳過，僅 new_material_guid／
   expected_new_guid 的空字串為 exempt 合法值。負例：
   guid-format-census-material、guid-format-census-material-empty。
5. 共發例外 exact-set（fat dog id3610-1、fat monkey id3616-2）：
   已文件化共發例外不得只斷言 contains——rollback-arbitrary-
   suffix-no-assignment 恰 {N24,N40}、assign-swap-nonreplace-row
   恰 {ASSIGN_SWAP,N5}、material-variant-swap 恰 {ASSIGN_SWAP,N45}、
   assign-swap-malformed-locator-no-crash 恰 {KEYSET_MISMATCH,N24,
   N37,N40,N50,TEXEL}（SYNTHETIC 合成包 cap 不計入共發集），
   多共發一碼即 fixture 轉紅。(c) 逐格補例：expected_new_guid
   空、expected_material_property_hash 空、actual material_guid
   缺席、actual material_property_hash 缺席／None、expected 與
   actual 雙空（不得因相等 pass），皆 MIGRATION_MATERIAL
   inconclusive。(d) 補 census material_guid 非字串（int）例，
   GUID_FORMAT fail；census material_guid 缺席之 present-only
   由第 6 點階段門檻收尾（fat dog id3619-2、fat monkey id3620）。
6. 階段門檻與 SYNTHETIC 定義（id3619-1/2/3、id3620-1/2/3）：
   §18-4/5 原文無階段門檻（present-only 無條件），故補碼：
   套件宣稱 meta.census_complete=true 或 bake.baked=true 時，
   census 每列必須攜帶 material_guid，缺席判 CENSUS_MATERIAL
   inconclusive（證據缺失，不靜默通過）；未宣稱 complete/baked
   的 pre-bake census 維持 present-only。present-but-empty／
   非字串照舊 GUID_FORMAT fail。負例
   census-complete-material-guid-absent（base 已宣稱 baked=true，
   刪 census[0].material_guid → inconclusive/CENSUS_MATERIAL/3，
   cofire=[]）。宣稱值型別（fat dog id3630-3）：census_complete／
   baked 存在且非布林（1、"true" 等）是宣稱形狀壞掉，不得因
   `is True` 嚴格判定靜默降級回 present-only，判 CENSUS_MATERIAL
   inconclusive（fail-closed）。未宣稱＝欄位缺席，null 為壞形狀
   （fat dog id3636-3、fat monkey id3637-2）：census_complete／
   baked 存在且值為 None 同判 CENSUS_MATERIAL inconclusive，
   不得因序列化出 null 靜默降級 present-only；缺席已是「未宣稱」
   的合法寫法，不給第二種。負例
   census-complete-nonbool-claim（census_complete=1）、
   bake-baked-nonbool-claim（baked="true"），皆 inconclusive/
   CENSUS_MATERIAL/3、cofire=[]（base census 列皆有
   material_guid，僅型別守衛發射）；null 兩例
   census-complete-null-claim（census_complete=None，cofire=[]）、
   bake-baked-null-claim（baked=None，另合法共發 N55 未 baked，
   同為 inconclusive），皆 inconclusive/CENSUS_MATERIAL/3。
   synthetic 正例 census 列補 material_guid=
   old_material_guid，使 baked 正例自洽。
   SYNTHETIC 定義：pkg.synthetic 或 meta.package_kind=synthetic
   時 entry 層恰追加一次的 inconclusive cap（強制 entry_ready
   inconclusive/false），非規則碼。exact-set 排除它不遮真碼，
   因共發集在其餘全部碼上精確斷言，且 SYNTHETIC 次數本身
   exact assert——僅限本節第 5 點列名的 exact-set 四例
   （rollback-arbitrary-suffix-no-assignment、assign-swap-
   nonreplace-row、material-variant-swap、assign-swap-malformed-
   locator-no-crash；synthetic fixture 恰 1、entry-tier
   real_baseline 恰 0），其餘 fixture 本版未做此 exact-count
   斷言，不得讀成全域宣稱；「恰追加一次」是定義、「不得任意
   多發或替代缺失的規則碼」是規範句，皆非其餘 fixture 的
   斷言證據（fat dog id3630-1）。
   malformed 六碼 severity（回歸快照，非六份獨立證據）：
   N37 fail、KEYSET_MISMATCH fail、N40 fail、N24 fail、
   N50 fail、TEXEL inconclusive。TEXEL 的 inconclusive 明列於
   entry_issues、納入 exact-set，僅因 fail>inconclusive 優先序
   使 overall=fail，未被遮蔽或刪除；計數不得當六個獨立故障。
   日後 early guard 使集合縮小須經裁決更新預期集，不得直接改綠。
計數：fixture 167（165＋id3637-2 null 宣稱兩例），unique
caught_by 98、shared extra 69；per-fixture pair 帳（A 單位）
static 152／touched 125／untouched 27（CENSUS_MATERIAL 發射站
兩處：缺席門檻＋非布林型別守衛，皆已觸及），以 selftest
輸出為準。unique 仍是算術帳、非覆蓋
證明，覆蓋格 inconclusive。帳 78/1/5、整體 inconclusive、
不簽 pass、gate 未釋放、不得開拍／開跑。
