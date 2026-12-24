# 寫實樣板證據（spec §11.8，G3／G7；美術樣板迭代 r5）

基準：main `61b5e1a`，branch `feat/fatmonkey-art-sample-r4`
（PR #8 續作，r4 三方複核不通過 id 383–389，r5 依 id 387
必修＋id 346 驗收清單＋A11 雪塊守恆／兩態雪判準）。
樣板：一棟房＋一段街道（`ArtSample` 場景，與可玩 slice
分開；樣板未過核對前不批量套材質、不擴地圖）。
build hash `bb9e6acb8aa5`（WebGL wasm sha256 前 12 碼，
見證據包 `bb9e6acb8aa5_build-hash.txt`）。

## 逐項結果

1. **A6 門廊／屋後牆（根因修正）** → 本輪最大修正。
   查明 r4/r5 初版「batten 像籠子欄杆、平台感、屋後
   暖光」的共同根因不是 batten 本身：`BoxMesh` 四個
   側面三角形 winding 全部與法線相反（幾何法線 v×u），
   側牆被 backface cull，房屋一直渲染成透視空殼——
   看到的是屋內對面牆＋foundation 頂面（＝平台感），
   batten 則懸在空殼前（＝籠條）。修正側面 winding 後
   房屋實心，籠條／平台／穿牆暖光同時消失。batten
   整組移除（水平樑＋角柱＋後門／後窗／通風口／落水管
   承載立面）；foundation 0.85→0.60m、牆基 bank drift
   peak 降至 foundation top 以下；後門石階埋入雪；
   窗 spot 11→7m、路燈 point 9→7m。證據
   `13-behind-house`、`19-porch-close`、`01-hero`。
   保留：側牆仍偏素，模型精度仍程式化。
2. **A7 雪面曝光與接觸影** → 街燈 point 4.6/10m→
   2.8/7m、spot 3.6→2.2、門燈 3.2→2.4、窗 point
   1.2→0.8、光池 decal alpha 下修。雪面陰影可讀、
   接觸影成立。保留：路燈光池近景仍偏亮，鹽融化
   斑塊（unlit decal）偏亮像光池，見第 10 項。
3. **A11 飛濺／雪塊守恆／兩態雪** → 軟圓 sprite 改
   mesh 粒子：不規則 displaced icosahedron 雪塊
   （flat facets、snow PBR、翻滾）＋稀疏細霧第二層；
   連續幀 `17a–d` 鏟子入鏡、雪塊離散可讀，不再是
   白色光錐。兩態雪：蓬鬆雪（drift/blanket 高光
   sparkle）與壓實雪（清雪路徑濕暗 cobble＋刮痕＋
   腳印）在 `02/16/17` 可區分。保留：17c 空中雪塊
   偏稀疏小顆，守恆以「拋出量≈落地堆」視覺近似，
   未做質量數值驗證；動態手感未在目標機型驗證。
4. **A10 地平線亮帶** → 遠景雪原 far 色壓至霧色以下
   （lit 結果落回霧色）、環半徑擴至 190m、兩道鋸齒
   森林脊（連續 noise strip，非 r4 移除的玩具錐體）
   擋住 HDRI 湖面亮帶。證據 `18-horizon-close`、
   `01-hero`：亮帶硬切消失。保留：森林脊偏山形
   剪影，近看仍是 strip。
5. **A5 黑線不回歸** → 同視角 `10/11/12-seam-close*`
   ＋診斷四張 `diag-seam-*`，交線無黑虛線。
6. **A8 刮痕連續** → 均勻分佈改 26 組簇狀刀痕
   （組間留白、三階 alpha、長度／角度方差加大），
   不再像刷紋。證據 `16-scrape-close`、`02`。
7. **A9 窗光邏輯** → halo alpha 0.23→0.14、窗 spot
   6.8→5.2 且射程 7m、光池 alpha 0.15→0.11；屋後
   無穿牆暖光（A6 根因修正後確認）。
8. **A12 松樹／柴堆** → 針葉 albedo 提亮去飽和
   （藍綠）、foliage wrap fill 提高、雪卡更小更稀
   且隨枝條下垂傾斜、樹芯不再黑填。證據
   `08-pine-close`：松樹可讀、不再黑剪影／白條紋。
   保留：卡片感仍在，近景針葉偏平面。
9. **鹽三態（參考採用項）** → 新增 `20-salt-states`：
   沿清雪路徑新鮮鹽粒（薄雪上鹽粒斑點）／融化中
   （暗濕核＋slush 邊＋稀疏鹽粒）／過期（淺色再凍
   crust＋雪塵，鹽粒消失）；區別靠明度＋紋理而非
   色相，附灰階／deuteranopia／protanopia 模擬三張
   （Machado 2009 矩陣，程序化生成）。保留：融化／
   過期斑塊 unlit decal 偏亮，近景像光池，交 QA 判定。
10. **A2／G7** → 本機無 GPU／目標瀏覽器，不造假。
    證據包同 hash 截圖 23 張＋鹽模擬 3 張＋診斷 4 張、
    `<hash>_g7_perf.log` checklist 全欄、route 逐幀
    CSV（暖機 10s＋量測 60s×3，中位數，原始 run 在
    `g7-runs/`）。量測環境誠實標示：headless VM
    xvfb＋llvmpipe（route 中位 avg 0.11fps、worst
    中位 avg 0.12fps），**G7 真機判定 pending**，
    門檻 avg≥50fps／p95≤25ms 不變。checker 實跑
    **RESULT: PASS**（manifest 24/24、bytes 實查）。
11. **manifest／授權** → 無新增第三方素材；森林脊／
    鹽三態／雪塊皆程序化自製。Foliage.shader 改版
    bytes 同步 1,347→1,370；manifest 總計含自製
    2,478,240 bytes（≤4.0MB）；Poly Haven CC0 16 檔
    2,344,962、第三方含 SnowFont 合計 2,466,054 不變。

## 寫實自評（對 Librarian）

仍未達 Librarian，不宣稱通過。r5 關鍵進展：房屋
實心化（winding 根因）使所有立面／門廊／屋後判定
第一次建立在正確幾何上；地平線亮帶消失；雪塊
離散；松樹可讀。差距照實列：房屋／雪堆輪廓仍
程式化規整、松樹卡片感、側牆素、鹽斑塊偏亮、
森林脊剪影感、無景深／真體積光、模型精度與光影
層次仍落後參照。交 QA／pingu 判定。

## 截圖（Linux player，1280×720，xvfb 軟體渲染，同 hash）

`01-hero`、`02-cleared-vs-uncleared`、`03-house-front`、
`04-roof-snowcap`、`05-shovel-burst`、`06-street-depth`、
`07-window-close`、`08-pine-close`、`09-light-pool`、
`10-seam-close`、`11-seam-close-low`、`12-seam-close-left`、
`13-behind-house`、`14-back-street`、`15-woodpile-close`、
`16-scrape-close`、`17a-burst-dig`、`17b-burst-throw`、
`17c-burst-air`、`17d-burst-land`、`18-horizon-close`、
`19-porch-close`、`20-salt-states`（＋gray／
deuteranopia／protanopia），加接縫診斷 `diag-seam-*` 四張。

## 驗證了什麼／沒驗證什麼

已驗：Unity 6000.7.1f1 Linux build 成功、WebGL build
成功（12,975,678 bytes ≤14MB，wasm sha256
`bb9e6acb8aa5…`）、樣板實際渲染截圖 30 張並目視核
A5/A6/A7/A8/A9/A10/A11/A12＋鹽三態、manifest bytes
實查、checker PASS。
未驗：目標機型 WebGL 幀率／載入／first-interactive
（G7 pending）、全螢幕＋pointer lock 切換（無瀏覽器
環境）、真人手感評分、飛濺動態效果、寫實是否過
Librarian（交 QA／pingu 判定）。
