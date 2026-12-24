# 寫實樣板證據 r6（PR #8，基準 main e7e5b26）

build hash `42f6abf4cc73`（WebGL wasm sha256
`42f6abf4cc733c05f65cb5ff13fd86ae58bad500a1b07e92edc72b10bfe953c6`，
WebGL 總量 12,994,213 bytes ≤14MB；Linux build 成功
105,846,442 bytes）。截圖 1920×1080 原始 PNG 23 張
（01–20 含 17a–d）＋鹽三態灰階/deuteranopia/protanopia
模擬＋diag-seam A/B 4 張＋ROI 標註 2 張，同 hash 前綴。
checker PASS；manifest 24/24 雙向覆蓋、bytes 實查，
無新增第三方素材（Foliage.shader 自製修改後 bytes 不變）。

## 事前登記與腳本綁定

- config commit `61f88984c17bab7b81420738d84396865b5d9185`
  （`docs/measurement/r6-measurement-config.json`，
  config_sha256 `91f91e21e6ac59bdafee83f55860321efe0280b0a3dfec88761a1ae51c59a3f4`）
  於任何 r6 截圖/量測前推上 PR #8 branch。
- script-schema config commit
  `1aff74b3d1e503983cc5f3dbb4445b7b6dcc7eff`
  （`docs/measurement/r6-measure-config.json`，座標與上相同，
  config_sha256 `2cbfd1b2c4d721d8df32070ca65dc18f628433fd1272ab648bb5851fabc41267`）
  同樣於截圖前推上。證據 commit 為兩者的 descendant
  （merge 納入），兩份 config blob 未改。
- 量測腳本：main e7e5b26 定版 `tools/r6-measure.py`
  （PR #13 head 95bc7c2，兩簽 merge），完整 sha256
  `9c0104bc556c5f07ca4924bc15d0125f2ececf3a7ac560168bd96fd2991ed417`。
  未用 clip 洞版、未引用作廢的 id572 簽核。
- 重跑：把證據 PNG 以 plain view 名 symlink 到一目錄，
  `python3 tools/r6-measure.py docs/measurement/r6-measure-config.json`
  （cwd 為該目錄）即得 `42f6abf4cc73_measurement.json`；
  CSV 表 `measurement/r6-measurement.csv`，A/B
  `measurement/ab-measurement.json`，負測
  `measurement/negative-tests.md`（`tools/r6-negative-tests.py`，
  8 案全 OK，含 clip 出界、Δ 邊界、偶數 median、四組違規，
  附 exit code 分辨規則擋下 vs 崩掉）。

## 量測數值表（凍結門檻，誠實判讀）

ROI（最差對判）：**PASS**
- pair-A：mean Y 差 88.83（≥51）、median 差 89.35（≥40）、
  dRB_mean +10.19（≥+8）、dRB_median +9（>0，方向
  median（已清 R−B）−median（未清 R−B），id578/579）。
- pair-B：mean 66.53、median 69.52、dRB_mean +19.54、
  dRB_median +21。

Michelson（min C 判，offset 8 / width 64，區間 [8,72]）：**FAIL**
- m1 C=0.090（平台均值 56.4/67.5）、m2 C=0.100（68.8/56.3）、
  m3 C=0.018（58.0/60.1），門檻 ≥0.30。邊界雪堤＋陰影
  過渡帶寬，平台兩側明度接近；與 ROI 明度差聯立判，
  本項不過即量測不過，不以 ROI 抵銷。

黑點（2 側×offset 16/32 四組各自判、禁 pool）：**FAIL/未量**
- seam-1：side −1 frac 0.0323（>0.02）fail；side +1
  平台帶出界 unmeasured（中心線終點 y=1065，+64px
  平台帶超出 1080；登記幾何錯誤，照 id592 記未量不縮值）。
- seam-2：side +1 frac 0.0112/0.0160 pass；side −1
  平台帶出界 unmeasured。
- seam-3：side +1 frac 0.210/0.337 fail（中心線穿
  陰影/路面）；side −1 unmeasured。
- A/B diag（seam-1 座標）：normal frac 0.0705、
  noshadow 0.0、noblanket 0.0103/0.0、nodecal 0.0749；
  side +1 同樣 unmeasured。黑線主要來自陰影，
  de-black-line 版（noblanket）接近門檻但整體未過。

結論：量測 overall **FAIL**（ROI pass、Michelson fail、
黑點 fail/未量）。不宣稱通過；r7 須先修正登記幾何
（線終點留平台帶空間）並處理邊界過渡帶對比，
新 config 仍須截圖前登記。

## A11 粒子（measurement/particles.csv）

固定步長 1/60s 模擬計 alive（ShovelBurst+ShovelMist，
無 sub-emitter，maxParticles 240/160）：
單事件峰值 114 ≤120（78 雪塊＋36 細霧）；
連續 10s、最短 cooldown 0.7s、15 事件，
同屏峰值 301 ≤600，累計發射 1710。
環境系統另列：Snowfall 穩態估 ~252（max 420）、
Smoke ~32（max 90），不計入事件峰值。
守恆：發射雪塊體積 0.0627 m³ vs 鏟取 0.030 m³，
比 2.09（隨機尺寸，另一跑 1.79）——蓬鬆拋雪膨脹，
非質量守恆證明，保留。17c 空中雪塊可讀。
render fps：llvmpipe <50，固定步長計數 exact，
render 可信度隨 G7 真機 pending。

## 逐項自評（id550 必修）

1. A11：17c 可讀、峰值數值過；守恆比偏高保留。
2. A10：深色山形剪影改霧色補償樹線（18/01），
   仍偏帶狀，partial。
3. A7：鹽斑/光池 alpha 與 spot 全面下修，鹽讀作
   鹽斑非探照燈（20/09）；鹽斑仍偏藍亮，partial。
4. A6：側牆 macro/detailNormal 提升、雙側窗/通風/
   落水管、橫樑變薄變亮去黑條（13）；不回歸空殼/
   籠條/平台。側牆仍程式化，partial。
5. A12：松枝 195→265、卡片變窄、針葉密度↑、
   wrap fill↑（08）；仍讀得出卡片，partial。
   A5 黑線同視角未回歸為虛線（量測見上，陰影主因）；
   A8/A9 維持。
6. 量測：全量數值表如上，overall FAIL 誠實保留。
7. G7：真機 pending；llvmpipe route median avg
   0.11 fps / p95 12200ms、worst 0.12 / 8516ms，
   不算通過，門檻 avg≥50/p95≤25ms 不變。
   Librarian 差距仍在（程式化模型/材質），不宣稱通過。

---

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
