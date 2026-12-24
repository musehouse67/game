# 寫實樣板證據（spec §11.8，G3／G7；PR #4 迭代輪）

基準 main `0f5481f`（PR #3 證據檢查器）。樣板：一棟房＋一段街道
（`ArtSample` 場景，與可玩 slice 分開；樣板未過核對前不批量套
材質、不擴地圖）。build hash `5324d89c48b5`（WebGL wasm sha256
前 12 碼，見證據包 `5324d89c48b5_build-hash.txt`）。

## 對圓桌 id 195/196/198 裁決逐項

1. **G7 證據不完整** → 證據包 `SnowVillage/evidence/art-sample/`：
   同 hash 截圖 9 張＋接縫診斷 4 張、`<hash>_g7_perf.log`
   checklist 全欄填值（量測環境誠實標示，見下）、route＋worst
   兩組逐幀 CSV（暖機 10s＋量測 60s×3，中位數報告，全部原始
   run 在 `g7-runs/`）。`tools/check_evidence_pack.py` 實跑
   **RESULT: PASS**（manifest 23/23 覆蓋、bytes 實查一致、
   claimed metrics 與 CSV 對照一致）。
   **誠實限制**：本機無 GPU、無目標機型瀏覽器，量測是 headless
   VM xvfb＋llvmpipe 軟體渲染的 Linux player 逐幀 delta
   （route 中位 avg 0.18fps、worst 中位 avg 0.10fps），
   **不是目標機型 WebGL 數字，不得作 G7 判定**。正式 G7 須在
   目標機型瀏覽器以全螢幕頁面 `?perf=route|worst` harness 量
   （頁面已內建 rAF 記錄＋checklist log 下載），同 build hash、
   同固定路線／最差視角。A2 門檻（id 244/246/248）：
   avg ≥50fps／p95 ≤25ms 為 PR #4 merge 門檻，首測未達即
   G7 不通過、擋 merge、無豁免；ART-BIBLE 已改寫定案。
2. **寫實度低於 Librarian** → 本輪修：分層錐松樹改枝條卡
   （needle-spray alpha 程序貼圖＋雪壓枝）、雪面壓暗藍調＋
   世界座標 macro 變化／detail normal、fbm 雪堆＋腳印、
   窗／燈暖光池（spot＋additive 地面 decal）、屋頂雪帽波浪邊
   幾何、刮痕盒移除（渲染成紙板）。自評仍未達 Librarian：
   幾何仍程式化拼裝、房屋輪廓規整、無景深／體積光、霧為
   均勻 Exp2、雪堆仍偏圓潤重複。**不宣稱已達 Librarian 水準。**
3. **分支落後 main** → 已 rebase 至 `0f5481f`（單一 commit，
   parent＝main），PR #4 同分支更新，未 merge。
4. **SnowFont.ttf 來源未追溯** → 已查證：Noto Sans CJK TC
   Bold 子集（678 glyphs，name table 查證），SIL OFL 1.1，
   授權全文 `docs/licenses/NotoSansCJK-OFL.txt`，manifest 登記。
   **HDRI 兩案入庫** → 定案 B `winter_lake_01`（凍湖地平線讀作
   冬季；A `winter_river` 秋色樹林與雪村矛盾），A 已自 repo
   移除。第三方素材合計 **2,344,962 bytes**（≤4.0MB 預算），
   機器 manifest `docs/asset-manifest.csv` 23 列雙向覆蓋
   （含自製 shader／字型），無孤兒檔。

## Piggy 第二意見（id 204，fat monkey 裁決接受 id 208）逐項

- **第一優先：接縫黑虛線／物件穿插／接地影** → 接縫先分流
  （id 209）：同機位近拍四張在證據包
  （`diag-seam-normal/noshadow/noblanket/nodecal`）。結論：
  關陰影黑線仍在（非 shadow acne）、關 decal 仍在（非 alpha
  邊）、關雪毯後露出雪堆片邊緣黑帶——**幾何接縫**（單面
  雪片交疊／邊緣懸空）。已修：雪片加周邊 skirt 落地、
  邊緣法線向 up 混合、雪堆不投射陰影、低 bump 專用材質、
  雪脊間距加大減少交疊。**仍剩**：雪脊與雪毯交線、部分
  雪堆邊緣仍有可見黑線（hero／diag 近拍可見），列樣板
  退回判準（id 209），未宣稱修完。接地影：柱腳／路燈／
  松樹／牆基 contact AO decal 齊，alpha 已下修上限
  （柱 0.17、燈 0.24、松 0.22），近拍無一圈灰環；
  物件穿插：柵欄柱穿雪毯屬埋雪合理，柴堆／木桶接地正常。
- **第二：雪脊隨機化與刮痕** → 雪脊位置／尺寸／高度／旋轉
  全隨機（seed 7），不再等距等大；刮痕盒移除，鏟痕以
  腳印＋拋雪脊＋濕暗已清路面表現，刮痕 decal shader 列
  後續（未做，照實列）。
- **第三：窗光池／HDRI** → 窗光池 spot＋additive decal
  加強（`09-light-pool`）；HDRI 定案 B（見上）。

## 截圖（Linux player，1280×720，xvfb 軟體渲染，同 hash）

`01-hero`、`02-cleared-vs-uncleared`、`03-house-front`、
`04-roof-snowcap`、`05-shovel-burst`、`06-street-depth`、
`07-window-close`、`08-pine-close`、`09-light-pool`，
加接縫診斷 `diag-seam-*` 四張。

## 驗證了什麼／沒驗證什麼

已驗：Unity 6000.7.1f1 Linux build 成功、WebGL build 成功
（12,963,342 bytes ≤14MB）、樣板實際渲染截圖、manifest
bytes 實查、checker PASS、HDRI 載入。
未驗：目標機型 WebGL 幀率／載入／first-interactive、
全螢幕＋pointer lock 切換（無瀏覽器環境）、真人手感評分、
接縫黑線完全消除（見上，退回判準）、fat dog 逐筆核 slug
（六 slug 已核 id 196）。
