# Scene-entry census 量化定版規格 v1（id3662 定版數字＋id3666-3 三處＋id3668-3）

狀態：Piggy 明文定版稿，待 fat dog 逐項確認；確認前不 bake。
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

## 1. 邊界錨點與來源精度（id3666-3i）

- ±1e-9 錨點＝距半步格線的距離：半步格線位於 (k+0.5)×1e-4 m
  （k 為整數，即量化捨入邊界）。值與最近半步格線距離 ≤1e-9 m
  → GEOM_BOUNDARY inconclusive（邊界歸偶數鄰格的捨入結果不採信，
  不 fail、不 pass）。與格線本身（k×1e-4）的距離不觸發。
  與凍結 checker near_quant_boundary 同定義：
  |frac(v/1e-4) − 0.5| ≤ 1e-9/1e-4。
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
5. round6 邊界：分量距 5e-7 半步邊界 ≤1e-9 → GEOM_BOUNDARY
   inconclusive（同凍結 near_round_boundary）。

## 3. Transform 合成與 prefab 套用順序（id3666-3iii）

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
- Prefab modification 套用順序（決定性，寫死）：
  1. 實例化最內層 prefab 資產的序列化階層為基底。
  2. 由內而外逐層套用巢狀 prefab instance 的 modifications；
     同一 instance 內依序：(a) property modifications 照序列化
     順序（同 property 重複出現以最後一筆為準，且匯出證據須
     列出被覆寫筆數），(b) removed components，(c) added
     GameObjects（依序列化順序插入 m_Children），(d) added
     components。
  3. 最外層場景 instance 的 modifications 最後套用，子順序同 2。
  4. removed 後又 added 同型別 component＝新 component，
     不繼承被移除者的序列化值。
  5. sibling_chain 取全部套用完成後的最終 m_Children 順序；
     mesh_path 取最終階層名稱路徑。
  套用過程任一 modification 目標不存在/型別不符＝整包
  inconclusive，不靜默跳過。

## 4. 未解除項

- QUANT_NN：真 census 最近鄰距未驗，量化格 inconclusive。
- fat dog 逐項確認本文件前不 bake；確認後 census 由 fat monkey
  在隔離副本產出，Piggy 不先產假 census。
- 帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放。
