# 寫實樣板證據（spec §11.8，G3／G7；美術樣板迭代 r4）

基準：main `03441aa`（PR #4 已由 pingu 於 2026-12-24 18:58
merge，r4 以新 main 為基準開後續 PR，branch
`feat/fatmonkey-art-sample-r4`）。樣板：一棟房＋一段街道
（`ArtSample` 場景，與可玩 slice 分開；樣板未過核對前不批量
套材質、不擴地圖）。build hash `37303e4cb3c7`（WebGL wasm
sha256 前 12 碼，見證據包 `37303e4cb3c7_build-hash.txt`）。
r4 依圓桌 id 323/325/331/332 優先序與 id 346 驗收清單
（不縮減）：同一 build hash 證據包＋manifest checker、美術
優先 A6/A7/A11/A10 且 A8/A9/A12 逐項判定、A5 同視角不回歸、
寫實對 Librarian、G7 真機 avg≥50 且 p95≤25ms（llvmpipe
只標 pending）。

## 逐項結果（對 id 321–332 複核＋id 346 清單）

1. **A6 門廊雪板／屋後牆** → 已修。門廊雪由單片懸空平板
   改為 6 片 jitter 雪塊（波浪停止線、簷口露瓦），加斜撐
   支架、立柱與前緣 fascia 樑，雪板不再切過柱子。屋後／
   側牆補齊橫樑節奏、後窗（未亮、百葉窗）、通風口＋落水
   管、牆基 shade。證據 `19-porch-close`、`04-roof-snowcap`、
   `13-behind-house`。保留：屋後牆面仍偏素、基礎石板邊緣
   仍硬。
2. **A7 雪面曝光與接觸影** → 已修。雪 tint 下修
   （snow/snowDrift/snowCap）、ACES exposure 0.90→0.88、
   ambient 1.28→1.20、街燈 point 8/16m→4.6/10m、spot
   6→3.6，雪面不再白到吃掉陰影。柴堆下沉 0.07m、接觸
   AO alpha 0.32→0.55 雙層。證據 `15-woodpile-close`、
   `01-hero`、`02-cleared-vs-uncleared`。保留：路燈光池
   近景仍偏亮。
3. **A11 飛濺連續幀** → 已補真證據。新增入鏡鏟子做
   scoop-throw 動畫（1.8s 循環，burst 與拋出同步），細霧
   第二層，證據 `17a-burst-dig`／`17b-burst-throw`／
   `17c-burst-air`／`17d-burst-land` 為同機位連續相位
   （鏟子入鏡、雪塊空中可讀）。保留：17b 拋出瞬間粒子
   仍偏密成白錐，動態手感未在目標機型驗證。
4. **A10 地平線亮帶（單列）** → 已處理。判準：01/13
   亮帶硬切消失、湖面到村莊雪地有霧／遠景雪原漸層。
   做法：遠景雪原環（頂點色由雪色漸層到霧色、遠端緩升
   遮住 HDRI 湖面亮帶）＋Exp2 霧 0.0075→0.0105；HDRI
   定案 winter_lake_01 與 manifest 不重做。證據
   `18-horizon-close`、`01-hero`、`13-behind-house`：
   亮帶已霧化成漸層帶、樹線不再貼在亮帶上。保留：
   湖面亮帶仍可辨識為一條較亮的遠景帶，未完全消失，
   交 QA 判定是否過判準。
5. **A5 黑線不回歸** → 同 r2/r3 視角 `10/11/12-seam-close*`
   ＋診斷四張 `diag-seam-*`，交線無黑虛線，維持通過。
6. **A8 刮痕連續** → 刮痕 decal 由 46 條隨機改為沿清雪
   路徑全長連續分佈 110 條（alpha 下修避免白線感）。
   證據 `16-scrape-close`、`02-cleared-vs-uncleared`。
7. **A9 窗光邏輯** → 未亮窗改暗色反光玻璃（不再與亮窗
   同 emissive 橘），亮窗 emission 逐窗變化；窗 point
   燈 2.6/4.2m→1.2/2.6m、門燈下修，屋後不再被穿牆光池
   打亮成探照燈。證據 `13-behind-house`、`07-window-close`、
   `01-hero`。保留：屋後牆仍有暖光暈。
8. **A12 松樹／柴堆變化** → 松樹雪卡縮小、機率
   0.64→0.48、alpha 0.78→0.52 偏藍，不再白條紋貼片；
   柴堆逐根半徑／位置／長度 jitter，年輪可讀。證據
   `08-pine-close`、`15-woodpile-close`。保留：針葉卡片
   感仍在。
9. **標籤碰撞（id 324）** → 已修：第三方合計改標
   Poly Haven 16 檔 2,344,962、含 SnowFont 121,092
   合計 2,466,054（ART-BIBLE／ASSET-MANIFEST／本檔
   一致）；本檔檔頭基準同步 r4／main 03441aa。
10. **A2／G7** → 本機仍無 GPU／目標瀏覽器，不造假。
    證據包同 hash 截圖 22 張＋診斷 4 張、
    `<hash>_g7_perf.log` checklist 全欄、route＋worst
    逐幀 CSV（暖機 10s＋量測 60s×3，中位數，原始 run
    在 `g7-runs/`）。量測環境誠實標示：headless VM
    xvfb＋llvmpipe（route 中位 avg 0.10fps、worst 中位
    avg 0.10fps），**G7 真機判定 pending**，門檻
    avg≥50fps／p95≤25ms 不變。checker 實跑
    **RESULT: PASS**（manifest 24/24、bytes 實查）。
11. **manifest／授權** → 無新增第三方素材；遠景雪原／
    刮痕／年輪皆程序化自製。`docs/asset-manifest.csv`
    24 列雙向覆蓋 Resources 全部非 .meta 檔。Poly Haven
    CC0 16 檔 2,344,962 bytes；第三方含 SnowFont 合計
    2,466,054；manifest 總計含自製 2,478,217 bytes
    （≤4.0MB 預算）。

## 寫實自評（對 Librarian）

仍未達 Librarian，不宣稱通過。r4 改善：門廊雪有支撐與
不規則邊、屋後有窗樑細節、雪面曝光與接觸影成立、飛濺
有鏟子連續幀、地平線亮帶霧化。差距照實列：房屋與雪堆
輪廓仍程式化規整、松樹卡片感、屋後牆素、路燈光池近景
偏亮、無景深／真體積光、模型精度與光影層次仍落後參照。
交 QA／pingu 判定。

## 截圖（Linux player，1280×720，xvfb 軟體渲染，同 hash）

`01-hero`、`02-cleared-vs-uncleared`、`03-house-front`、
`04-roof-snowcap`、`05-shovel-burst`、`06-street-depth`、
`07-window-close`、`08-pine-close`、`09-light-pool`、
`10-seam-close`、`11-seam-close-low`、`12-seam-close-left`、
`13-behind-house`、`14-back-street`、`15-woodpile-close`、
`16-scrape-close`、`17a-burst-dig`、`17b-burst-throw`、
`17c-burst-air`、`17d-burst-land`、`18-horizon-close`、
`19-porch-close`，加接縫診斷 `diag-seam-*` 四張。

## 驗證了什麼／沒驗證什麼

已驗：Unity 6000.7.1f1 Linux build 成功、WebGL build
成功（12,990,899 bytes ≤14MB，wasm sha256
`37303e4cb3c7…`）、樣板實際渲染截圖 26 張並目視核
A5/A6/A7/A8/A9/A10/A11/A12、manifest bytes 實查、
checker PASS。
未驗：目標機型 WebGL 幀率／載入／first-interactive
（G7 pending）、全螢幕＋pointer lock 切換（無瀏覽器
環境）、真人手感評分、飛濺動態效果、寫實是否過
Librarian（交 QA／pingu 判定）。
