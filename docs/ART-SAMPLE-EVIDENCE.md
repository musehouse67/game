# 寫實樣板證據（spec §11.8，G3／G7；PR #4 迭代輪 r3）

基準：PR #4 head `b08d5d9`（r2，main `0f5481f`）。樣板：一棟房＋
一段街道（`ArtSample` 場景，與可玩 slice 分開；樣板未過核對前
不批量套材質、不擴地圖）。build hash `f8b6eec3ac6a`（WebGL
wasm sha256 前 12 碼，見證據包 `f8b6eec3ac6a_build-hash.txt`）。
r3 依圓桌 id 317 裁定優先序逐項修 A6/A12/A8/A7/A9/A11＋A5
未拍機位抽查；A2/G7 目標機型實測仍擋 merge（見下）。

## 逐項結果（對 id 312–317 複核）

1. **A6 雪帽厚度** → 已加厚。屋頂雪帽 segT 6→8、覆蓋長
   1.85+1.15→2.25+1.10m、厚度 0.20→0.36m（脊）漸薄至
   ~0.17m（簷）、裙邊 0.22→0.42；脊雪段 0.40×0.20→
   0.48×0.30；門廊雪 0.10→0.17。證據 `04-roof-snowcap`、
   `01-hero`：簷口雪層邊緣厚度可讀，不再是薄片。保留：
   雪帽表面仍偏平滑規整。
2. **A12 松樹補光／雪壓枝＋柴堆年輪** → 已修。針葉貼圖
   提亮、ambient sky/equator 上抬（ambientIntensity
   1.15→1.28）、松樹 tint 區間上抬、Foliage shader 加
   wrap-fill emission（背光面保留藍綠層次，不再純黑
   剪影）；枝條下垂加大（雪壓感）、枝上雪卡機率
   0.42→0.64 且加大。柴堆端面改程序化年輪貼圖（同心
   擾動年輪＋放射裂紋＋樹皮圈，逐根隨機旋轉），樹皮
   材質加深。證據 `08-pine-close`、`15-woodpile-close`、
   `01-hero`。保留：近看雪卡仍偏白塊狀、針葉卡片感
   明顯；年輪可讀但木紋仍程式化。
3. **A8 刮痕可讀** → 已修。新增程序化刮痕貼圖 decal：
   清雪路徑 46 條（淺色雪抹痕＋深色濕溝）＋門前路 14 條；
   腳印加深（alpha 0.34→0.46）。證據 `16-scrape-close`、
   `02-cleared-vs-uncleared`、`09-light-pool` 左下：
   刮痕方向與路徑一致、可讀。保留：刮痕仍偏均勻條紋。
4. **A7 接觸影** → 已加強。接觸 AO alpha 全面上調
   （柵欄柱 0.17→0.27、房屋 0.22→0.31、路燈
   0.24→0.33、松樹 0.22→0.30），WallShade 0.40→0.50，
   sun shadowStrength 0.82→0.88；新增柴堆／木桶／木箱
   AO decal；房屋四周加雪堤貼基礎（屋後抽查發現基礎
   邊緣懸空感，基礎收至牆面 +0.06m＋四面雪堤）。
   證據 `13-behind-house`、`15-woodpile-close`、`01-hero`。
5. **A9 窗光** → 已加強。玻璃 emission 2.8→3.5、窗簾
   提亮偏暖、halo alpha 0.16→0.23、窗 spot 6→6.8、
   光池 decal 0.13→0.15、bloom threshold 0.72→0.64／
   strength 0.55→0.66。窗 point 燈反而下修（4.4→2.6、
   range 4.2）與門燈（7→5、range 7）：無陰影 point 燈
   穿牆在屋後雪面打出亮矩形，屋後抽查抓到後修正。
   證據 `07-window-close`、`09-light-pool`、`01-hero`。
6. **A11 飛濺** → 已加大。鏟雪 burst 粒子壽命
   0.5–1.0s、速度 1.9–3.9、尺寸 0.04–0.23、
   maxParticles 700、burst 200+170、gravity 1.02。
   證據 `05-shovel-burst`、`16-scrape-close` 中景。
   保留：單層粒子，無細霧第二層；靜幀可讀性有限，
   動態效果未在目標機型驗證。
7. **A5 屋後／背街抽查** → 新增機位 `13-behind-house`、
   `14-back-street`，加同機位診斷四張
   （`diag-seam-normal/noshadow/noblanket/nodecal`）與
   近拍 `10/11/12-seam-close*`。目視：背街與屋後雪面
   交線無黑虛線；屋後抽查另抓到基礎懸空感與 point 燈
   穿牆亮矩形，均已修（見 A7/A9）。保留：屋後牆面
   素、側窗偏暗，屬寫實差距。
8. **A2 目標機型 G7** → 本機仍無 GPU／目標瀏覽器，
   不造假。證據包同 hash 截圖 16 張＋診斷 4 張、
   `<hash>_g7_perf.log` checklist 全欄、route＋worst
   逐幀 CSV（暖機 10s＋量測 60s×3，中位數，原始 run
   在 `g7-runs/`；頂層 `<hash>_route_frames.csv` 為
   route 中位 run）。量測環境誠實標示：headless VM
   xvfb＋llvmpipe 軟體渲染 Linux player（route 中位
   avg 0.11fps、worst 中位 avg 0.10fps），**不是目標
   機型 WebGL，不得作 G7 判定**。checker 實跑
   **RESULT: PASS**（manifest 24/24、bytes 實查、
   claimed metrics 與 CSV 一致）。A2 門檻
   avg ≥50fps／p95 ≤25ms 不變、無豁免；正式 G7 須
   目標機型瀏覽器以 `?perf=route|worst` harness 量
   同 hash。**此項仍擋 merge，直到目標機型首測。**
9. **manifest／授權** → 本輪無新增第三方素材；年輪／
   刮痕皆程序化自製（runtime 生成，不入庫檔案）。
   Foliage.shader 補光後 1,347 bytes，manifest 已同步。
   `docs/asset-manifest.csv` 24 列雙向覆蓋
   `SnowVillage/Assets/_Snow/Resources/` 全部非 .meta
   檔，checker PASS。第三方仍只 Poly Haven CC0
   （16 檔）＋SnowFont（Noto Sans CJK TC Bold 子集，
   OFL 1.1），第三方合計 2,344,962 bytes；manifest
   總計含自製 2,478,217 bytes（≤4.0MB 預算）。

## 寫實自評（對 Librarian）

仍未達 Librarian，不宣稱通過。r3 改善：松樹不再純黑
剪影且有雪壓枝、雪帽有厚度、柴堆有年輪、刮痕可讀、
窗光池更暖、接觸影更實。差距照實列：房屋與雪堆輪廓
仍程式化規整、松樹近看雪卡白塊＋卡片感、屋後牆面素、
側窗暗、雪面 sparkle 近看偏大、無景深／真體積光、
霧為 Exp2＋霧片、模型精度與光影層次仍落後參照。
交 QA／pingu 判定。

## 截圖（Linux player，1280×720，xvfb 軟體渲染，同 hash）

`01-hero`、`02-cleared-vs-uncleared`、`03-house-front`、
`04-roof-snowcap`、`05-shovel-burst`、`06-street-depth`、
`07-window-close`、`08-pine-close`、`09-light-pool`、
`10-seam-close`、`11-seam-close-low`、`12-seam-close-left`、
`13-behind-house`、`14-back-street`、`15-woodpile-close`、
`16-scrape-close`，加接縫診斷 `diag-seam-*` 四張。

## 驗證了什麼／沒驗證什麼

已驗：Unity 6000.7.1f1 Linux build 成功、WebGL build
成功（12,974,567 bytes ≤14MB，wasm sha256
`f8b6eec3ac6a…`）、樣板實際渲染截圖 20 張並目視核
A5/A6/A7/A8/A9/A11/A12、manifest bytes 實查、
checker PASS。
未驗：目標機型 WebGL 幀率／載入／first-interactive
（A2 仍擋 merge）、全螢幕＋pointer lock 切換（無
瀏覽器環境）、真人手感評分、飛濺動態效果、寫實
是否過 Librarian（交 QA／pingu 判定）。
