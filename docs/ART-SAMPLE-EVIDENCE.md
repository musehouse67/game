# 寫實樣板證據（spec §11.8，G3／G7；PR #4 迭代輪 r2）

基準：PR #4 head `96ab676`（main `0f5481f`）。樣板：一棟房＋
一段街道（`ArtSample` 場景，與可玩 slice 分開；樣板未過核對前
不批量套材質、不擴地圖）。build hash `854202e06420`（WebGL
wasm sha256 前 12 碼，見證據包 `854202e06420_build-hash.txt`）。

## 對圓桌 id 303/304 裁決逐項

1. **接縫黑線（checklist A5）** → 已修並目視驗證。作法：雪面
   改統一高度場（雪毯／雪脊／雪堆同一 heightfield 取樣，不再
   是互相交疊的單面雪片），交線處幾何連續、無懸空邊。證據：
   同機位診斷四張（`diag-seam-normal/noshadow/noblanket/
   nodecal`）＋近拍 `10-seam-close`、`11-seam-close-low`、
   `12-seam-close-left`＋hero。目視結論：雪脊與雪毯交線、
   雪堆邊緣的黑虛線在 normal／noshadow／nodecal 均已消除
   （noblanket 關雪毯後露出的是石板街面、無黑帶）；hero 與
   02 近拍路面交界亦無黑線。**誠實保留**：雪堆輪廓仍偏圓潤
   規律（寫實差距，見下），但黑線本身已不在上述機位出現；
   未驗機位（背街／屋後）不宣稱。
2. **目標機型 G7（A2）** → 本機仍無 GPU／目標瀏覽器，無法
   產出目標機型數字，不造假。證據包同 hash 截圖 12 張＋診斷
   4 張、`<hash>_g7_perf.log` checklist 全欄、route＋worst
   逐幀 CSV（暖機 10s＋量測 60s×3，中位數報告，原始 run 在
   `g7-runs/`；頂層 `<hash>_route_frames.csv` 為 route 中位
   run）。量測環境誠實標示：headless VM xvfb＋llvmpipe 軟體
   渲染 Linux player（route 中位 avg 0.10fps、worst 中位 avg
   0.10fps），**不是目標機型 WebGL，不得作 G7 判定**。
   `tools/check_evidence_pack.py` 實跑 **RESULT: PASS**
   （manifest 24/24、bytes 實查、claimed metrics 與 CSV
   一致）。A2 門檻 avg ≥50fps／p95 ≤25ms 不變、無豁免；
   正式 G7 須目標機型瀏覽器以 `?perf=route|worst` harness
   量同 hash。**此項仍擋 merge，直到目標機型首測。**
3. **寫實未達 Librarian** → 本輪延續並加強：threshold bloom
   （自製 Glow shader，窗／燈暖光暈）、低霧層（mist sheets）、
   路燈光錐（alpha 已下修，避免天空三角面）、統一雪原高度
   場、雪面 sparkle、冰柱／煙囪煙等細節件。自評仍未達
   Librarian，差距照實列：松樹背光面近乎純黑剪影、房屋
   輪廓與雪堆仍程式化規整、柴堆端面是平色圓盤、路燈座
   光池 decal 偏白圓盤、雪面 sparkle 粒子近看偏大顆、
   無景深／真體積光、霧為均勻 Exp2＋霧片。冷暖對比與
   材質細節已接近參照氛圍，但模型精度與光影層次仍有
   明顯落差。**不宣稱已達 Librarian 水準，交 QA 判定。**
4. **manifest／授權**（id 303 已通過）→ 新增自製
   `Glow.shader` 已登記；ACES／PBR shader bytes 依實檔
   更新。`docs/asset-manifest.csv` 24 列雙向覆蓋
   `SnowVillage/Assets/_Snow/Resources/` 全部非 .meta 檔，
   checker 實查 PASS。第三方仍只 Poly Haven CC0（16 檔）
   ＋SnowFont（Noto Sans CJK TC Bold 子集，OFL 1.1），
   第三方合計 2,344,962 bytes；manifest 總計含自製
   2,478,026 bytes（≤4.0MB 預算）。

## 截圖（Linux player，1280×720，xvfb 軟體渲染，同 hash）

`01-hero`、`02-cleared-vs-uncleared`、`03-house-front`、
`04-roof-snowcap`、`05-shovel-burst`、`06-street-depth`、
`07-window-close`、`08-pine-close`、`09-light-pool`、
`10-seam-close`、`11-seam-close-low`、`12-seam-close-left`，
加接縫診斷 `diag-seam-*` 四張。

## 驗證了什麼／沒驗證什麼

已驗：Unity 6000.7.1f1 Linux build 成功、WebGL build 成功
（12,974,649 bytes ≤14MB，wasm sha256 `854202e06420…`）、
樣板實際渲染截圖 16 張並目視核黑線、manifest bytes 實查、
checker PASS、HDRI 載入。
未驗：目標機型 WebGL 幀率／載入／first-interactive（A2
仍擋 merge）、全螢幕＋pointer lock 切換（無瀏覽器環境）、
真人手感評分、未拍機位的接縫、寫實是否過 Librarian
（交 QA／pingu 判定）。
