# r8-model 補件（圓桌 id741 裁決 B：補件先行）

基準：PR #8 branch `feat/fatmonkey-art-sample-r4`，r8 證據 commit
`9bb8b78e6b9cb527b18227c8bd1ffa8fb2078cb5`，main `3585189`。
本文件與同批補件只整理既有 evidence/code 可證之事；需重跑
Unity/量測者標「缺口」，不編造數字。不改門檻、不宣稱簽核。
Draw calls SetPass 735/869 > 350（ART-BIBLE 樣板街道視角 ≤350）
維持 FAIL，擋簽核/merge 不變；削減計畫見 §6，未達成前不部署
waiver 視覺試看 preview（部署由主 agent 於補件後執行）。

## 1. BUILD-INFO commit 等式

`77d2d23056f2_BUILD-INFO.txt` 原缺 commit 列，本次補上
（見該檔尾 commit_* 列）。等式鏈：

- build wasm sha256 `77d2d23056f2e6e5f…`，prefix `77d2d23056f2`
  = 證據檔名前綴 = BUILD-INFO `build_hash_prefix`。
- 該批證據（截圖/stats/g7 log/model-tris）首次進入 repo 的
  commit = `9bb8b78`（parent r7 `ae9cc09`）；BUILD-INFO 所列
  47 檔 sha256 與 repo 內檔案逐一對應（抽查 01/25 實算一致，
  全表可 `sha256sum -c` 形式核對）。
- 本地建置 commit `c9b52be` 與 `9bb8b78` tree 相同
  （`615180b575f5a62803aaa42d3b0fa3048a802840`，diff 為空），
  即經 API 推送時 commit sha 改變、內容等式成立。
- 本補件 commit 為 `9bb8b78` 的 descendant，只加文件/證據
  整理，不改場景/code/build；補件後 PR head ≠ `9bb8b78`，
  但 build 本體仍對應 `9bb8b78` tree，勿把補件 head 誤讀為
  新 build。

## 2. 逐機位 stats（出處與缺口）

新檔 `77d2d23056f2_stats-by-view.txt`。現有實測只有兩點：

| 機位 | drawcalls | SetPass | 出處 |
|---|---|---|---|
| perf 結束幀（route→worst 後 WriteStats） | 1812 | 735 | `77d2d23056f2_stats.txt`（renderer 949、lights 12、scene tris 247312、worst frustum visible 163012、textures 51/161,937,549 B） |
| worst view（5.6,2,-8.5)→(-5.5,2.8,5) stats run | 1945 | 869 | 僅 `77d2d23056f2_g7_perf.log` draw_calls 列文字；**原始 stats.txt 未入 repo（缺口）**，無法逐欄複核 renderer/texture 等欄位 |

01–25 截圖機位逐台 drawcalls/SetPass/可見面數：**未量（缺口）**。
現有 code 的 WriteStats 只在 perf 結束與 StatsOnly（worst）
寫單一 stats.txt，ShotTour 不記錄 per-view stats；(c) 逐台
可見面數同缺（只有 worst frustum 163012 一點，且為
bounds-frustum 估計、非逐台）。補法（需重跑 Unity Linux
player）：ShotTour 每機位 WaitForEndOfFrame 後讀
ProfilerRecorder（Render Draw Calls Count / SetPass Calls
Count）＋ frustum visible tris，逐機位寫 CSV；worst stats
run 原始檔一併入證據包。在此之前逐機位一律標未判，不以
1812/735 或 1945/869 外推其他機位。

## 3. pine_low 2540 定性

**靜態遠景變體（far tier），不是 LOD**：無 LODGroup、無距離
切換。`ArtSample.cs` Nature()：34 棵遠景松（|x| 13–35m、
z -18–44，seed 42/1000+i）固定用 `pine_low`；6 棵近/中景
用 pine_a/b/c 輪替。`build_r8_models.py` build_pine_low
與 build_pine 同語言（bark/foliageVol/snowCap/trunk 四材質、
join_by_material 後 4 renderer/棵），blob 較少，2540 tris
（近景 5454–5834）。

(b) 247312 **有計入**：WriteStats 對場景全部 MeshFilter
逐 submesh 加總，pine_low 34×2540=86,360 tris 佔總量
約 35%；visible 163012 同法 frustum 篩選，亦含入鏡的
pine_low。換言之 tris 預算靠遠景變體成立，但 renderer 數
不因 pine_low 減少（每棵仍 4 model renderer＋drift sheet
＋drift model＋AO decal = 7）。

## 4. ⑦事前登記機位對應表

量測 config 事前登記於 r7（config commit `0440066`，
sha256 `3b4ecc3f…`，r8 沿用未改，`r8-measurement.json`
config_sha256 相同、overall_pass=true：ROI/Michelson/seam
全過）。機位座標在 `ArtSample.cs` ShotTour views 陣列：

- 01–20（含 17a–d）：r8 與 r7（`ae9cc09`）pos/look
  **逐字相同**（diff 實查），可直接並排比對。
- 21–24：r8 新增 model 近景（house/pine/props/fence-drift），
  r7 無對應機位，標「r8 新增、無 r7 對照」。
- 25-shovel-before：r8 新增，座標同 17a–d，burst 清空的
  before 幀；對照組為 17a–d＋`shovel-before-after.png`。
- r7/r8 並排 5 張（sidebyside）：01-hero、02-cleared-vs-
  uncleared、03-house-front、08-pine-close、15-woodpile-close，
  皆屬 01–20 同座標機位；其餘機位只有 r8 單張＋r7 單張
  可自行並排，無 sidebyside 合成檔（不缺證據、缺合成檔）。

逐機位座標表以 code 為準（views 陣列 01–25 全列），本文件
不重抄座標避免雙份漂移；核對方式：`git show ae9cc09:` 與
`9bb8b78:` 同檔 views 陣列 diff。

## 5. ⑧逐資產接地清單／貼圖／玩法不退步

接地（code 實查，y offset 為 Model() 放置值；負值=埋入雪面）：

| 資產 | 放置 y | 接地輔助 |
|---|---|---|
| house（×3） | 0（root） | 屋基 drift sheet×4＋drift model、AO decal、窗光 pool decal |
| pine_a/b/c、pine_low（×40） | -0.05 | drift sheet＋drift model（-0.06）＋PineAO decal |
| fence_bay（雙線，z -13–26/2.6m，屋前缺口） | -0.03 | PostAO decal/柱 |
| rock_a/b、drift_a/b/c（街邊 scatter ×30） | -0.04 / -0.05 | 本身即接地散佈件 |
| woodpile/barrel/crate（主屋） | -0.04/-0.03/-0.03 | 各自 AO decal |
| sled | 0.10，斜靠牆（rot -64°） | 靠牆立放，非平放接地 |
| lamppost | -0.03 | drift_b（-0.05）＋LampAO decal |

缺口：無逐資產接地「量測」證據（沉陷深度/懸空檢查表）；
現有僅 code offset＋24-fence-drift-close/23-props-close/
22-pine-model-close 視覺近景。逐資產接地判定標未判，
待三方看圖或補 bounds-min-y 對雪面高度的 script 輸出。

貼圖 1K/atlas 列（`docs/asset-manifest.csv` 實查）：
5 組 Poly Haven CC0 PBR（cobblestone_05、grey_roof_tiles_02、
rustic_stone_wall_02、snow_02、wood_plank_wall），每組
diff 1024、nor_gl 512、rough 512；winter_lake_01 HDRI 1k。
**無 atlas**（15 張貼圖各自載入）；runtime texture_count=51、
texture_memory 161,937,549 B（Profiler runtime snapshot，
含 render target/程序貼圖，未逐張拆分——缺口），遠高於
ART-BIBLE ≤48MB 估列，列入 §6 計畫一併處理（壓縮格式/
mip/逐張清單需 Unity import 設定實查，本次未重跑）。

玩法不退步行為證據：
- 鏟雪 fixture：25-shovel-before→17a–d 連續 burst（Emit 78
  固定、phase/sim 寫死）＋shovel-before-after 合成；
  particles.csv 為 r7 期固定步長守恆量測（r8 未重跑——
  缺口，r8 只改模型/材質、未改粒子 code，但無 r8 數字）。
- 路徑可通行：樣板為靜態 set（snow_cells=0、無 SnowGrid
  模擬、無玩家碰撞），route perf 為相機 MoveRoute
  z -13→22 非玩家行走；**無玩法 fixture 可證路徑可通行
  （缺口）**，待主場景 SnowGrid/碰撞 fixture，不以樣板
  截圖冒充。

## 6. A10/A7 與 perf 機位

- A10（樹線帶狀）：r7 partial；r8 遠景改 pine_low 體積
  blob，但**無 r8 A10 判定紀錄**（證據文件無 r8 自評節）
  → 落列**未判**（不沿用 r7 partial 當 r8 結論，亦無證據
  判 fail）。判讀素材：01/18/22。
- A7（鹽偏藍亮）：r7 partial；r8 未改鹽、20-salt-states
  有圖但無 r8 判定 → **未判**。
- perf 機位：route（z -13→22）與 worst 靜態機位，
  llvmpipe 軟體渲染（OpenGLCore、1920×1080、xvfb、無 GPU、
  無瀏覽器），route median avg 0.08 fps / p95 15781ms、
  worst 同值（g7 log；route_frames.csv 僅 5 幀）。
  此為相對成本紀錄，**不是 G7 判定**；G7 真機
  avg≥50/p95≤25ms 仍 pending，裝置/瀏覽器欄位已於
  g7 log 註明 llvmpipe。

## 7. Draw call 削減計畫（目標 SetPass ≤350，未達成）

現況盤點（code＋stats 實查）：renderer 949、lights 12
（1 directional soft shadow 60m/2 cascades＋11 point/spot
暖光）、SetPass 735（perf 結束幀）/869（worst），
drawcalls 1812/1945。SetPass 遠低於 drawcalls 但仍 2.1–2.5×
門檻。主要來源（依 code 結構估計，逐類實測需 Frame
Debugger/Profiler 分類——缺口，先補量測再動手）：

1. 松樹群：40 棵×7 renderer ≈ 280（model 4 材質×40=160，
   drift sheet/model/AO 各 40）。材質共用（foliageVol/
   bark/trunk/snowCap/snowDrift）且 enableInstancing=true，
   但非 SRP Batcher（built-in RP＋自製 PBR shader），
   instancing 是否實際合批未驗證。
2. 房屋×3：house FBX 9 材質 renderer×3＋props/decals/
   drifts/窗光；fence 雙線約 28 bay×2 材質＋PostAO。
3. Decal 群：PineAO/PostAO/LampPool/house AO 等數十張
   quad，DecalMat 每次 new Material（同色不同實例，
   松樹每棵 new 一個 AO 材質）→ 破壞合批、SetPass 逐張。
4. 陰影 pass：Model/Box 全 shadowCastingMode=On（含遠景
   pine_low、fence、scatter 小件），2 cascades 下 caster
   近乎全場景重畫一遍；drawcalls 約 renderer 的 1.9–2×
   與此吻合。
5. 暖光 11 盞 point/spot：built-in forward 下逐光源
   additive pass 疊加受光 renderer（PBR shader 是否
   multi_compile forwardadd 需查 shader——本次未驗）。
6. 貼圖無 atlas、材質變體多（同貼圖不同 tint 的 PBR
   實例十餘個）→ SetPass 切換多。

可執行步驟（依預期降幅/風險排序，每步後重跑 stats＋
worst 機位驗證，不預先宣稱達成）：

a. Decal 材質共用＋合併：同色 AO/pool 共用單一材質實例；
   靜態 decal quad 合併為單一 mesh（vertex color 帶 alpha）
   → 預期 SetPass -40~80。
b. 陰影 caster 篩選：pine_low/fence/scatter/decal 關
   cast（保留近景松/屋/props），shadow distance 60→40m
   評估 → drawcalls 大降、SetPass -100~200（估計，需實測）。
c. 靜態合併（StaticBatchingUtility.Combine 或手動 merge
   by material）：fence bays、scatter、遠景松 drift/AO、
   房屋 props 按材質合併；注意非均勻 scale/rotY 已烘焙
   進 transform，merge 時烘焙 world matrix。
   → renderer 949 目標 <400。
d. GPU instancing 落實：確認 PBR/SoftParticle shader 支援
   instancing（#pragma multi_compile_instancing＋
   UNITY_INSTANCING_BUFFER），同 mesh+材質群（pine_low
   34、fence、drift）走 instanced draw。
e. 暖光減盞/烘焙：11 盞 point/spot 評估減至每屋 1–2 盞
   ＋emissive/decal pool 補視覺；或 light probe/烘焙
   （樣板靜態可行）。先查 forwardadd 是否為 SetPass 主因。
f. Atlas：5 組 PBR 貼圖打包 diffuse/normal/rough 三張
   atlas＋UV remap（box-projected UV 需改 tile 方式，
   風險最高、放最後）；或先降 import 尺寸/開壓縮解
   texture memory 161MB 問題。
g. 量測補齊：per-view stats CSV（§2 缺口）＋Frame
   Debugger 分類截圖，作為每步降幅依據；門檻判定機位
   以 worst（869）為準，不挑低值機位。

預期：a+b+c 合計有機會把 SetPass 869 壓至 350 附近，
但屬估計；未實測前維持 FAIL、不部署 waiver preview
簽核用途（視覺試看部署由主 agent 裁決，本計畫不背書
效能通過）。
