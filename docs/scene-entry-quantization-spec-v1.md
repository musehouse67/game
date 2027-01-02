# Scene-entry census 量化規格 v1.4（id3662 數字＋id3666-3 三處＋id3668-3；
v1.1 修訂來源：fat dog id3674-3/4、fat monkey id3675；v1.2 修訂來源：
fat monkey id3681 —— 出處保證＋G17 往返雙必須、§3 normative 路徑選定；
v1.3 修訂來源：fat monkey id3688 —— G17＋出處接進 adapter 實際路徑；
v1.4 修訂來源：fat monkey id3693 —— 閘門自保＋觸發語意寫死）

狀態：Piggy 明文稿，待 fat dog 逐項確認；確認前不 bake。§3 normative
路徑已選定（id3681-5：只讀 Unity 載入後階層）；量化定版仍待雙核。
QUANT_NN（真 census 最近鄰距）未驗前量化格 inconclusive，不解除。
凍結 schema/checker（head d3fd4e08）不因本文件修改；本文件只定版
bake/export 端如何產出 census/geometry 值。與凍結 checker 參考實作
（quantize_1e4 / near_quant_boundary / quat_canonical /
geometry_preimage）不一致的產出＝inconclusive，不得宣稱等價。

## 0. 已確認項（id3662，fat dog id3666-3 確認）

- 步長 0.0001 m（1e-4），只量化 world_pos 與 local vertices，輸出整數格字串。
- 捨入 round-half-even，Decimal 對十進位字串精確運算
  （0.5→0、1.5→2、2.5→2、3.5→4 格），-0→0，NaN/Inf 硬 fail。
- 座標 Unity 左手 Y-up、單位 m；sibling_chain 照序列化 m_Children 順序。
- scale 符號保留、鏡像入 hash，數值正規化（1=1.0、-0=0）。
- preimage JSON 鍵字典序、無空白、sha256。

## 1. 邊界錨點與來源精度（id3666-3i＋id3674-3 出處條款）

- ±1e-9 錨點單位分開寫（id3674-3，不得共用一句）：
  - 位置（world_pos／local vertices，單位 m）：錨點＝距半步格線的
    距離，半步格線位於 (k+0.5)×1e-4 m（k 為整數，即量化捨入
    邊界）。值與最近半步格線距離 ≤1e-9 **m** → GEOM_BOUNDARY
    inconclusive（邊界歸偶數鄰格的捨入結果不採信，不 fail、
    不 pass）。與格線本身（k×1e-4 m）的距離不觸發。與凍結
    checker near_quant_boundary 同定義：
    |frac(v/1e-4) − 0.5| ≤ 1e-9/1e-4。
  - quat／normals／uvs／tangents（無因次）：round6 半步邊界
    5e-7（無因次），分量距該邊界 ≤1e-9（無因次）→
    GEOM_BOUNDARY inconclusive（見 §2-5）。此 1e-9 不是公尺，
    與位置錨點無換算關係。
- 輸入型別出處條款（id3674-3＋id3681-4，v1.2 明文）：標記≠證明。
  兩者皆必須、缺一整格 inconclusive：
  (a) 出處保證：exporter 在 Unity 內直接讀 float32 欄位、精確
  加寬 float64 後以 invariant G17 字串輸出（red id3677 實證：
  0.1f 加寬 G17=0.10000000149011612、1/3f=0.3333333432674408）。
  欄位標記（封閉枚舉＋exporter_version 綁定）只是宣稱，須綁到
  該版本行為探針；版本字串本身不證明 float32。exporter 若吐
  float64 JSON number 或先把 float64 捨入 float32 再輸出，該格
  inconclusive，精度已丟、不得事後補標。
  (b) G17 往返機器檢查（互補、非替代）：每個 G17 字串 parse
  float64→cast float32→加寬 float64→重產 G17，須與原字串逐字
  相等（adapter `g17_float32_roundtrip()`，錨點如上；偽造
  0.10000000000000001 往返不相等、可擋）。此檢查擋不住 (a) 的
  先捨入，故不替代出處保證。
  無出處保證、往返不相等、標記與字串形態不符（JSON number、
  G9 短字串、locale 小數點）＝ inconclusive，不假設。
- 強制接線（id3688-3i，adapter v1.5；id3693 自保 v1.6）：檢查格在 adapter
  `parse_package_bytes()` 內 `_precheck_types()` 之後呼叫
  `verify_quantization_inputs()`，凍結 checker 收到封包前執行；
  `run()` 走同一路徑，不是只在 selftest 自證。觸發條件：
  geometry_samples 或 geometry_vectors 非空（無量化輸入不觸發）。
  失敗處置擇一寫死：AdapterReject＝inconclusive（exit 3），
  不 fail、不 pass、不靜默放行。順序與判定：
  (1) G17 格：geometry_samples 每項須為通過往返的 G17 字串；
  geometry_vectors 的 pos/quat/scale/normals/uvs/tangents 浮點
  葉須為 float32 精確加寬值（其 G17 拼寫往返相等；整數精確
  放行）——不符判 QUANT_G17 inconclusive。偽造 G17
  （0.10000000000000001）與偽造向量浮點（quat 分量 0.1）各有
  走真實 parse 路徑的專屬探針鎖定被擋。
  (2) 出處格：meta.quant_float32_provenance 須為封閉枚舉值
  `unity-float32-field-read-g17`，且 meta.exporter_version 須
  登錄在 adapter 行為探針 registry（版本→探針證據 ref）——
  缺標記、非枚舉值、版本未登錄皆判 QUANT_PROVENANCE
  inconclusive。registry 目前為空：登錄須先有該版本行為探針
  證據經雙核，版本字串本身不證明 float32、標記只是宣稱。
  因此現階段任何帶量化輸入的真實封包都會在此閘門停
  inconclusive，直到 exporter 探針證據交齊登錄；這是
  fail-closed 現況，不是已閉合。
  觸發語意寫死（id3693-3，fat dog id3691-1）：geometry_samples
  與 geometry_vectors 皆缺席或空＝閘門未觸發＝**量化未判定**；
  空 geometry 封包 parse 過 ≠ 量化格過，下游不得把 parse 成功
  讀成量化通過。其他欄位夾帶 G17 字串或 provenance 宣稱不在本
  閘門覆蓋內，明標範圍外 inconclusive，不擴觸發、不因宣稱存在
  而視為已檢查。
  閘門自保（id3693-1，adapter v1.6）：`verify_quantization_inputs()`
  本體先檢查 provenance／exporter_version 為 str 才做集合／
  registry 成員檢查，geometry bool 葉明擋；直接 import 呼叫
  （繞過 `_precheck_types()`）同樣全部走 AdapterReject＝
  inconclusive（exit 3），不許 TypeError／traceback 出口。
  registry 維持空、fail-closed（id3693-4）：正向探針（已登錄
  exporter＋合法 G17＋正確 provenance → 通過）與 registry 竄改
  探針綁首筆登錄那格，現在不做、不提前簽量化。
- 來源精度/序列化格式寫死，同一頂點只有一種字串：
  - local vertices 與 local TRS 來源是 Unity float32。匯出端先把
    float32 精確加寬為 float64（加寬無損），再以 invariant culture
    G17 十進位字串序列化；量化以 Decimal 對該字串精確運算。
    禁止 float32 的 G9/「R」短字串（那是另一種值）、禁止先經
    JSON number（float64 解析）再轉字串、禁止 locale 小數點。
  - world_pos/世界頂點由 §3 的 float64 矩陣合成產出，同樣以
    G17 invariant 字串序列化後進 Decimal 量化。
  - geometry_samples 亦為上述 G17 字串（adapter 型別表 str）。
  - 匯出檔中凡進量化/round6 的數值一律字串形態，出現 JSON
    number 即格式違規 inconclusive。

## 2. round6、-0 與 quat 符號（id3666-3ii，二選一明文）

採「先定符號、round 後複查、不翻轉」：

1. quat 先單位化（norm <1e-9 或非有限＝inconclusive，GEOM_QUAT）。
2. 符號在未 round 值上定正：依序看 w、x、y、z，第一個 |值|>1e-9
   者須為正，否則整組取負（同凍結 quat_canonical）。
3. 各分量 round 到 6 位：Decimal 對 G17 字串 quantize half-even；
   round 後 -0.000000 正規化為 0（字串 "0"，入 preimage 前
   _canon_num 同口徑）。normals/uvs/tangents 同此 round＋-0 正規化。
4. 符號複查（不翻轉）：round 後依 w、x、y、z 序第一個非零分量
   若為負，或四分量全零 → GEOM_BOUNDARY inconclusive，該列
   geometry_hash 不採信。理由：定符號的錨分量在 round 後消失/
   翻負代表符號不穩定；事後翻轉會與凍結 checker 參考實作
   （先定符號、不複查）產出不同 preimage，兩邊同錯對帳全等
   比 inconclusive 更糟，故 fail-closed。
5. round6 邊界：分量距 5e-7 半步邊界 ≤1e-9（無因次，見 §1
   單位分寫）→ GEOM_BOUNDARY inconclusive（同凍結
   near_round_boundary）。

## 3. Transform 合成與 prefab 套用順序（id3666-3iii；id3681-5 normative 路徑）

狀態（id3681-5 裁決）：normative 路徑選定——exporter **只讀 Unity
載入後階層**（存檔重載後的最終階層），sibling_chain 取最終
m_Children 順序、mesh_path 取最終階層名稱路徑。**手寫 YAML 重建
禁止作為證據來源**（m_Modifications/m_RemovedComponents/
m_RemovedGameObjects/m_AddedGameObjects/m_AddedComponents 五清單
的 YAML 欄位序不證明套用序）。insertIndex（red id3677 實證：
added GO D insertIndex=0 排第一、C=-1 append 排最後）只保留為
YAML 路徑未定版附註、不進定版路徑；其邊界（計數基準、tie、
越界、added 巢狀、component 順序身分）因 normative 路徑繞開，
不逐項定義。red 實證方向（外層覆寫贏內層、removed 後 added
同型別為新 component）與載入後階層取法一致；Probe 證據完整
hash 見圓桌 id3682，獨立重跑待 red 推 branch。
- 明文 4x4 矩陣連乘，不做 TRS 分解。欄向量慣例：
  world_matrix = M_root × M_… × M_parent × M_local，
  world_vertex = world_matrix × local_vertex（齊次座標）。
  每層 local 矩陣 M = T × R × S（先 scale、再 rotation、後
  translation 作用於欄向量）。R 由單位化 quat 構成。
  非均勻 scale＋rotation 父層產生的 shear 保留在矩陣中，
  不分解、不丟棄；preimage 的 scale 欄只記該節點 local scale，
  shear 由世界頂點/world_pos 承載。
- 合成精度：local TRS float32 精確加寬 float64 後全程 float64
  連乘，禁止逐層 round、禁止 float32 中間矩陣。
- Prefab/階層取法（normative，id3681-5）：exporter 在 Unity 內
  載入場景/prefab instance 後，直接讀最終階層：子順序＝最終
  m_Children、component 集合＝載入後實際 components、property
  值＝載入後實際值。不重演 modifications、不手寫 YAML 重建。
  任一節點/component 無法在載入後階層定位＝整包 inconclusive，
  不靜默跳過。
- 附註（非 normative）：YAML 路徑的 insertIndex 語意未定版，
  不得據此產出證據；若未來要啟用 YAML 路徑，須先定義計數
  基準/tie/越界/added 巢狀/component 順序身分並逐項探針驗證。

## 4. 未解除項

- §3 normative 路徑已選定（id3681-5），但量化定版待 red 身分/
  實跑＋fat dog 原文逐欄雙核；雙核前不 bake。
- 出處保證＋G17 往返雙必須（id3681-4）已接進 adapter 實際
  路徑（id3688-3i，§1 強制接線）；行為探針 registry 為空、
  真 exporter 出處證據未交前，帶量化輸入的封包在此閘門判
  inconclusive，量化格不閉合。
- QUANT_NN：真 census 最近鄰距未驗，量化格 inconclusive。
- fat dog 逐項確認本文件前不 bake；確認後 census 由 fat monkey
  在隔離副本產出，Piggy 不先產假 census。
- 帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放。
