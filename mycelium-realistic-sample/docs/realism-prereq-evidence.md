# 菌毯小鎮 realism 第一刀 — 不可逆前置證據準備（放行門檻 b）

（fat monkey 執行 subagent，2026-12-31 CST；依據圓桌 id2916–2921 裁決與 `realism-entry-slice1-prep.md`（11,090 B，sha256 `ed5e295d03bade13fd62f81d33e27223c8786c723b09f88bca04ada54c266fea`）。本文件只做證據準備：**未動場景、未改 Unity scene/材質參數、未 commit/push、未下載 road_height**。帳面 78/1/5 整體 inconclusive，不簽 pass。）

## 0. 五項結論先行

| # | 項目 | 結論 |
|---|---|---|
| 1 | 11 檔 .meta GUID 對帳 + CC0 manifest | **對帳完成；入 repo 未完成**（11 檔＋.meta＋manifest 全 untracked，`git ls-files` 查 `Resources/tex` = 0）。GUID 在場景/材質零引用——runtime 靠 `Resources.Load` 字串名載入，GUID 對帳的意義是入 repo 時保住 import 設定，不是場景引用完整性。另發現 road_rough/ground_rough 兩檔 runtime 根本未載入（見 §1.3）。 |
| 2 | B2 八張 + 12 格基準凍結清單 | **清單完成**（§2、§3，逐檔 bytes+sha256）。B2 定義為同一 run 的 `evidence-v6ab/` 八張；v5c-11~13 另有一份舊副本（`evidence-v5c/`，hash 不同），需夥伴確認以哪份為準——本文件建議 v6ab 份（理由 §2.1）。12 格全有證據，但只有 log 行、無專屬截圖。 |
| 3 | sky Exposure 凍結判準預註冊 | **提案草案完成**（§4，含 B2 實測亮度基準與 pass 門檻數字），待夥伴核定後才算預註冊生效。 |
| 4 | wet ground 視覺 only 核查方法 | **草案完成**（§5）：diff 白名單 + 禁觸清單（行號級）+ 重跑格，皆有 code 實查依據。 |
| 5 | tiling 不修 / road_height 不下載 / 反射探針延後 | **明寫完成**（§6）；road_height 本機實查不存在、未下載。 |

缺口總表見 §7。

---

## 1. 十一檔 GUID 對帳 + CC0 manifest

路徑前綴：`~/workspace/mycelium-v5-fix/mycelium-realistic-sample/Assets/Resources/tex/`（下表省略）。每檔 .meta 均 3,144 B。textureType：0=Default、1=NormalMap。

| 檔名 | bytes | sha256（前 16） | .meta GUID | type/sRGB | CC0 slug（manifest 行） | runtime 載入 |
|---|---|---|---|---|---|---|
| overcast_sky.hdr | 4,335,717 | `312b1b04b7f10057` | `25f3ddad7b532e6e0b56235505e677f1` | 0 / 1 | kloofendal_overcast_puresky（:19） | `Tex("overcast_sky")` MyceliumProto.cs:2359 |
| road_diff.jpg | 4,620,918 | `4acb993f218c8af7` | `0040838fd5b1a037ebd9dc2214f1d25e` | 0 / 1 | cobblestone_floor_04（:40） | PbrMat("road") :589 → `_diff` :526 |
| road_nor.jpg | 980,112 | `32a128c921cf0311` | `0ef1d0ddfe72efef3a57090b7a3aacd3` | **1 / 0** | cobblestone_floor_04 nor_gl（:41） | `_nor` :528 |
| road_rough.jpg | 527,666 | `d94a7085a300e9d` | `1e94d888046c34786a48f44b39ed0fcd` | 0 / 0 | cobblestone_floor_04（:42） | **未載入**（§1.3） |
| road_ao.jpg | 685,815 | `ec836c09e0e6616c` | `46e376a73e1a6be3c9ef26647099febb` | 0 / 0 | cobblestone_floor_04（:43） | `_ao` :543 |
| road_smooth.png | 178,683 | `bbc2e1babade172d` | `da640de31f6f837a4883e9f62a770c53` | 0 / 0 | cobblestone_floor_04 rough 反轉衍生（:44） | `_smooth` :535 |
| ground_diff.jpg | 4,529,321 | `24b8aaf4c8547305` | `f623e134627ea99a89f953db8acabf7e` | 0 / 1 | forest_ground_04（:35） | PbrMat("ground") :588 → `_diff` :526 |
| ground_nor.jpg | 1,326,812 | `9c3a0200e02ce40e` | `27774c55b39091b2f9a91ca338fe5600` | **1 / 0** | forest_ground_04 nor_gl（:36） | `_nor` :528 |
| ground_rough.jpg | 627,507 | `89d4d50395eb9282` | `a177c667d38ffd59bbd9cf3a0776acc8` | 0 / 0 | forest_ground_04（:37） | **未載入**（§1.3） |
| ground_ao.jpg | 831,864 | `d948c7578a122fdb` | `90adee3c99b72b97b9e09cc56208596f` | 0 / 0 | forest_ground_04（:38） | `_ao` :543 |
| ground_smooth.png | 219,561 | `1aa3948cdcc871e8` | `4550b0998581f73f9845f24bb14510b6` | 0 / 0 | forest_ground_04 rough 反轉衍生（:39） | `_smooth` :535 |

合計：貼圖本體 **18,863,976 B** + 11×.meta 34,584 B = **18,898,560 B**。（prep §6 寫 18,895,416 B，與實查差 3,144 B＝恰一份 .meta，疑 prep 少算一份；以本表實查為準。）全檔 sha256 見附錄 A。import 設定共通：maxTextureSize 2048、filterMode 1（Bilinear）、aniso 1、wrapU/V 0（Repeat）、isReadable 0；normal 兩張 type=1/sRGB=0 正確，diff/sky sRGB=1，rough/ao/smooth sRGB=0。

### 1.1 GUID 引用對帳（grep 實查）

- 搜尋範圍：`~/workspace/mycelium-v5-fix/` 下全部 .unity/.mat/.prefab/.asset/.cs/.shader/.txt/.json/.meta（排除 Library/Builds/Logs/UserSettings/.git）。
- 結果：**11 個 GUID 各只命中 1 次，就是自己的 .meta 第 2 行**。場景/材質/prefab 零引用。
- 場景現況：`Assets/` 下只有一個場景檔 `Proto.unity`（5,844 B，untracked），無任何 .mat/.prefab/.asset。Proto.unity 的 RenderSettings 是 Unity 預設（m_SkyboxMaterial guid `0000000000000000f000000000000000`＝內建預設、fog 關閉），所有光照/材質都在 runtime 由 `MyceliumProto.cs` 建立（sky :2359–2385、PbrMat :524–546、MakeMaterials :573–616）。
- 結論：這 11 檔的「引用」是字串名（`Resources.Load<Texture2D>("tex/"+name)` :517），不是 GUID。入 repo 時 GUID 必須原樣保留的理由是保住 import 設定（尤其 normal 的 type/sRGB），且避免 Unity 在乾淨 clone 上重新產生 .meta 造成設定漂移；場景引用完整性不依賴這些 GUID，**不要把「GUID 對帳通過」講成「場景引用完整」**。

### 1.2 CC0 manifest

- 檔案：`Assets/Resources/asset-manifest.txt`，12,098 B，sha256 `257187f85a62cf42e6a91d0185c6aad53ca772d62b6392c65042c660c77f2018`，.meta GUID `8327e92889f14ce69b77f97e38fa8048`。
- 內容實查：檔頭明寫「All photographic textures: Poly Haven CC0. License: https://polyhaven.com/license (CC0 1.0, no attribution required)」「Downloaded via api.polyhaven.com/files/<slug>; 2026-12-27 files md5+size verified against API metadata」「Normal convention: OpenGL (nor_gl)」「Paid assets: none」。11 檔逐行登記 slug/用途/下載日/像素/bytes/license（行號見上表），bytes 與本機實查逐檔相符。
- 缺口：manifest 本身也 untracked；它同時登記了 slice1 以外的 40+ 檔，若只入 11 檔，manifest 會引用 repo 內不存在的檔案——入 repo 時需決定 manifest 全文入（登記全包、但只入 11 檔，須在 manifest 註明）或裁 slice1 子集。建議全文入＋加註，避免出處紀錄遺失。

### 1.3 新發現：rough 兩檔 runtime 未載入

`PbrMat`（:524–546）只載 `_diff`/`_nor`/`_smooth`/`_ao` 四槽，**沒有 `_rough` 載入點**（全檔 grep `Tex(` 無 rough）。road_rough/ground_rough 是 smooth 的衍生來源（manifest :39/:44 註明 rough inverted derived），runtime 不用。入 repo 決策點：(a) 照 11 檔全入（保衍生來源可重製 smooth，+1,155,173 B）；(b) 只入 runtime 9 檔，rough 留本機。任務定義是 11 檔，本文件照 11 檔對帳，但執行入 repo 前請 leader 明確選 (a)/(b)，不要默默變成 9 檔或宣稱 11 檔全在 runtime 使用。

### 1.4 入 repo 現況（未完成）

- 工作樹：`~/workspace/mycelium-v5-fix/`，branch `evidence-v6ab-20261230`，HEAD `a6ce5167be20643cf5e6d3b35e619d23dddd4964`。`git ls-files | grep Resources/tex` = **0**；`git status` 顯示 `Assets/Resources/tex/`、`asset-manifest.txt`（+.meta）、`Proto.unity` 等全為 untracked（`??`），且未被 .gitignore 擋（check-ignore 無輸出）。
- 入 repo 最小清單（執行時）：11 檔 + 11 份 .meta + `asset-manifest.txt` + 其 .meta + 資料夾 .meta 兩份（`Assets/Resources.meta` GUID `3cc5332f7bd81751bae806a617ae49ee`、`Assets/Resources/tex.meta` GUID `8820675f16bf00bb7857a37a452af866`，各 172 B）。缺資料夾 .meta 會讓 Unity 在別台機器重產 GUID。
- 本任務範圍不含 commit/push，故此項狀態是「對帳完成、入 repo 待執行」。

---

## 2. 舊光照 B2 八張截圖基準凍結清單

### 2.1 定義與存放位置

- 存放位置（凍結原地，不搬移）：`~/workspace/mycelium-v5-fix/mycelium-realistic-sample/evidence-v6ab/`。八張全為 1280×720 PNG，已 tracked，最近觸及 commit `c3692879dbc196e66123d084c6de2673d003b1b7`（2026-12-30 evidence commit）；`git status` 對 evidence-v6ab/evidence-v5c 無未提交變更。**遠端是否已有此 commit 未驗證**（本機 remote-tracking refs 無一包含 c369287；未用 PAT 查遠端、未 push）。
- 為何 B2=v6ab 份：v6-04~08 只存在於 evidence-v6ab，v5c-11~13 在 v6ab 是同一 run（2026-12-30 selftest，capture-manifest 33/33 aligned）重拍的版本，與 v6-04~08 同光照、同 build、同機位排程，是唯一能構成「單一基準集」的組合。evidence-v5c 的 v5c-11~13 是 2026-12-29 舊 run 副本，hash 不同（附錄 B），僅作歷史對照。**此定義需夥伴確認**；若夥伴原意是舊副本，附錄 B 已備齊 hash 可直接換。
- 凍結規則（提案）：evidence-v6ab/ 視為唯讀基準，realism 改版後的重跑截圖一律寫新目錄（建議 `evidence-realism-slice1/`），**禁止覆寫 evidence-v6ab**；重跑前後以本表 sha256 複核 B2 未被改動。capture-manifest.txt（7,633 B，sha256 `6441b3b291a8c87328156aca48983843df8c0e69a9245859094efb72d3a0a919`）內含 33 張的 sha256，本表八張與 manifest 逐檔相符（實查比對）。

### 2.2 八張清單

| 檔名 | bytes | sha256 | 機位（capture-manifest player 座標） |
|---|---|---|---|
| v6-04-kerf-00.png | 1,466,736 | `b35eeb0e2d59be86960c13b02d454ffc289a84b61aad179adb34bf3a90a28b0b` | (-5.54, 1.70, -10.88) |
| v6-05-kerf-25.png | 1,471,820 | `699d601f189f163a6a3bcbbc3235db60d9513ef0658faf85b6683c0943f06f66` | (-5.54, 1.70, -10.88) |
| v6-06-kerf-50.png | 1,474,491 | `411fb393bae460cd299787b130dbdf65ff34d4aa93f94d67726210e6b42f8a96` | (-5.54, 1.70, -10.88) |
| v6-07-kerf-75.png | 1,456,452 | `ee51dfbc2f55d335044f6fcd4d75195fcb720cf17bba46fd13672a2b3147a084` | (-5.54, 1.70, -10.88) |
| v6-08-saw-contact-close.png | 1,479,958 | `02f98aefabdea420c14f620ce75c70afb3caf02e1816c9dead36a9e7f933c05c` | (-5.66, 1.70, -10.50) |
| v5c-11-saw-bite-0.png | 1,396,713 | `51804ecf3939527aed178015cc78d02b349f49ba848c0e5d236131c751791873` | (-4.90, 1.70, -11.08) |
| v5c-12-saw-kerf-mid.png | 1,421,923 | `5591d6ae11eea19d2063cf903719b0633c34e72ddc8862a8e2c21700422233dc` | (-4.90, 1.70, -11.08) |
| v5c-13-after-node-wither.png | 1,148,941 | `e9e547a8a19b41b08bd9d0cb713c28e1ecf6c18a0ab42a744df91569ba23554b` | (-4.60, 1.70, -13.12) |

### 2.3 B2 亮度基準（本文件實測，供 §4 門檻定值）

方法：PNG 轉 RGB，luma = 0.2126R+0.7152G+0.0722B（0–1），全圖統計。

| 檔名 | mean | p5 | p50 | p95 | clipHi（luma≥250/255） | crushLo（luma≤5/255） |
|---|---|---|---|---|---|---|
| v6-04 | 0.3172 | 0.1382 | 0.3042 | 0.5813 | 0.031% | 0.001% |
| v6-05 | 0.3219 | 0.1390 | 0.3092 | 0.5963 | 0.031% | 0.000% |
| v6-06 | 0.3268 | 0.1390 | 0.3140 | 0.6192 | 0.035% | 0.000% |
| v6-07 | 0.3191 | 0.1384 | 0.3076 | 0.5873 | 0.034% | 0.000% |
| v6-08 | 0.3130 | 0.1370 | 0.3067 | 0.5265 | 0.030% | 0.000% |
| v5c-11 | 0.3164 | 0.1491 | 0.3101 | 0.5235 | 0.030% | 0.000% |
| v5c-12 | 0.3083 | 0.1499 | 0.3020 | 0.5073 | 0.030% | 0.000% |
| v5c-13 | 0.3482 | 0.1468 | 0.3233 | 0.6474 | 0.032% | 0.000% |

基準範圍：mean 0.308–0.348、p5 0.137–0.150、p95 0.507–0.647、clipHi ≈0.03%、crushLo ≈0%。

---

## 3. 新增 12 格重跑集基準

定義：hover 八格 + hover-s0-negative-control + hover-baseline-assert + metric-viewlag-fast + metric-viewlag-teleport = 12 格。證據來源：`evidence-v6ab/selftest.log`（986,640 B，sha256 `55066762a56ac69274ba1dd18b99f7232aaf23a2e602e4df158b1495d4575a5d`）；帳面對照 `evidence-v6ab/README.md`（34,432 B，sha256 `1bc5610bf1431c1777e9edf849bc1a366f4ac9c6b8f0055cd3d522c22d42242b`）與 `~/workspace/roundtable/v6-evidence-readme-draft.md:17-37`。

| 格名 | 基準 verdict | selftest.log 行 | 基準關鍵值 |
|---|---|---|---|
| hover-s0-negative-control | pass | 177 | delta=1（gate ≥1）、flagReset=True |
| hover-baseline-assert | pass | 188 | hoverTotalBaseline=1（gate ≥1） |
| metric-viewlag-fast | pass | 574 | yawRate 360°/s、relDevPeak 0.000°（gate ≤0.5）、settleFrames=1（gate ≤2）、samples=25 |
| metric-viewlag-teleport | pass | 585 | yawJump 90°、relDev 0.000°（gate ≤0.5） |
| hover-tool0-node-centre | pass | 1488 | hoverFrames=30、wouldHaveDrawn=30、hoverDelta=0 |
| hover-tool0-node-edge | pass | 1499 | 30 / 30 / hoverDelta=0、silhouettePlus=0.06 |
| hover-tool0-deep-patch | pass | 1510 | 30 / 30 / hoverDelta=0、patchId=2 |
| hover-tool0-empty | pass | 1521 | 30 / wouldHaveDrawn=0 / hoverDelta=0 |
| hover-tool1-node-centre | pass | 1532 | 30 / 30 / hoverDelta=0 |
| hover-tool1-node-edge | pass | 1543 | 30 / 30 / hoverDelta=0 |
| hover-tool1-deep-patch | pass | 1554 | 30 / 30 / hoverDelta=0 |
| hover-tool1-empty | pass | 1565 | 30 / wouldHaveDrawn=0 / hoverDelta=0 |

- 12 格在 CELL-SUMMARY（selftest.log:12026，raw 80/1/3）中全為 pass；reviewed 帳 78/1/5 的降級格（v6-patch-conform-gap、v6-saw-surface-stop）不在本 12 格內。
- **無專屬截圖**：capture 排程 33 張（capture-manifest）無 hover/viewlag 命名截圖；12 格證據只有 log 行。重跑集的「基準凍結」＝凍結上表 log 行與 gate 值，重跑後逐格比對同名 CELL 行；缺格或 verdict 變動即不通過（§4.3）。
- 存放位置：同 §2，evidence-v6ab/ 原地凍結；重跑 log 寫新目錄，不覆寫。

---

## 4. sky Exposure 凍結判準 — 預註冊提案草案（待夥伴核定）

> 以下為可直接貼圓桌的草案文字。數字門檻由 §2.3 B2 實測基準推導，非事後挑選；夥伴核定前不生效，核定後改門檻須重新預註冊。

### 4.1 凍結變數與候選值

- 唯一自變數：skybox material `_Exposure`（MyceliumProto.cs:2364，現值 0.78）。
- 候選集（事前定死，不增刪）：**{0.63, 0.705, 0.78, 0.855, 0.93}**（現值 ±0.15、步距 0.075）。
- 其餘光照參數全凍結於現值，量測期間不得同改：`_Rotation` 140、fog Exp2 / fogColor (0.66,0.69,0.72) / fogDensity 0.0105、ambientMode Skybox / ambientIntensity 0.85、reflectionIntensity 0.7、方向光 intensity 0.85 / shadowStrength 0.42 / Euler(52,-38,0)、雲穹兩層開（195m/155m，現況）。雲穹開/關是另一個變數，不在本輪混測；若之後切換雲穹，曝光須重新凍結。
- 選定規則（事前定死）：通過 §4.3 全部硬門檻的候選中，取 B2 八張 mean 中位數最接近 0.32 者（0.32 為 B2 基準 mean 範圍 0.308–0.348 的中點附近）；平手取較接近現值 0.78 者。若五個候選全不過硬門檻，本輪凍結失敗、維持 0.78 並回報，不得臨時擴大候選集。

### 4.2 量測方式

- 每個候選值跑一次完整 selftest 截圖排程（同 seed、同 33 張排程、1280×720——與 B2 同解析度；1920×1080 的 kerf px 格維持 inconclusive，不在本輪處理），輸出至獨立目錄 `evidence-realism-slice1/exposure-<值>/`，不覆寫 evidence-v6ab。
- 對每候選的 B2 八張同名截圖計算 §2.3 同法 luma 統計（mean/p5/p50/p95/clipHi/crushLo），與 B2 基準表逐張對照，原始數字全貼出，不只貼結論。
- 同時記錄：missing texture 計數、capture aligned 狀態、12 格 CELL 行原文。

### 4.3 Pass 門檻（硬門檻，任一不過即該候選淘汰）

1. 12 格（§3）全 pass，且 hover 八格 hoverDelta=0、wouldHaveDrawn 型態（30/30/30/0 ×2）不變；hover-s0 delta≥1、baseline≥1；viewlag 兩格 relDev ≤0.5°（fast 另 settleFrames ≤2）。
2. missing texture = 0；capture 33/33 aligned。
3. B2 八張每張：clipHi ≤ 1.0%（基準 0.03%，容許約 30 倍但防天空洗白）、crushLo ≤ 1.0%（基準 ≈0%，防暗部死黑）、p5 ≥ 0.05（基準 0.137–0.150）、p95 ≤ 0.90（基準 0.507–0.647）、mean ∈ [0.22, 0.45]（基準 0.308–0.348）。
4. kerf 序列可讀（v6-04→07）：四張同機位，kerf 由無到深的視覺遞進在選定候選下仍可辨（夥伴目視核對，附圖）；此條為目視格，不過時須指名哪張不可辨，不得以數字格通過代替。
5. 氛圍不回退：選定候選的 B2 八張與基準並排，atmosphere 維持死氣沉沉 overcast（pingu/夥伴目視）；曝光凍結點數值寫死進 code 並註明凍結日期與本預註冊 id，之後②建築材質不得再動曝光，要動先解凍重跑本流程。

---

## 5. wet ground 視覺 only — 核查方法草案

### 5.1 明寫聲明（草案）

> 本刀 wet ground 只改材質視覺參數（tint 壓暗、_GlossMapScale/_BumpScale/_OcclusionStrength 等 PbrMat 參數與貼圖槽），**不動任何 collider、物理、地面高度函數與幾何**。依據 code 現況：ground/street 是 `Box()` 建立的 Cube（MyceliumProto.cs:1830–1831），`Box()` 會 `Destroy(go.GetComponent<Collider>())`（:627）——地面本來就沒有 collider；地面高度是解析式 `GroundHeightExact`/`GroundRects`（:1324–1332：street h=0.06、curb 0.18、stream 0.08 等），與材質無關；node 的 MeshCollider（:1690）不在本刀範圍。

### 5.2 核查方法（執行時逐項打勾）

1. **Diff 白名單**：本刀 commit 的 code diff 只許出現在材質/光照段（PbrMat :524–546、MakeMaterials :573–616 中 matRoad/matGrass 相關行、sky/fog/light :2359–2385）。白名單外任何 hunk 即退回重做，不以「順手修」放行。
2. **禁觸清單（行號級，diff 中出現即 fail）**：`Box()` 定義與 collider Destroy（:621–630）、ground/street/curb/stream 幾何行（:1830–1835，位置/尺寸）、`GroundRects`/`GroundHeightExact`/`GroundStepFuncs`（:1324–1340）、node MeshCollider（:1690）、patch conform/投影/判定相關函數、tiling 值（§6）。
3. **數值不變量重跑**：改版後跑 selftest，核對 audit sunkPatches=0/54、sunkNodes=0/3、street/wall/ground gap median=p95=ringP95=0.0028（與 v6 基準同值域）、12 格全 pass（§3）、missing texture=0。材質改動理論上不影響這些數字，**但須實跑證明，不接受「理論上」**。
4. **視覺對照**：B2 八張 + 主街俯角同機位 before/after 並排，查濕地面壓暗後 patch 深淺殘留/菌索仍可讀、patch 不浮不糊；不過退參數，不動幾何補救。

---

## 6. 延後事項明寫（本刀不做）

1. **Tiling 本刀不修**：matRoad tiling (2.2, 20)（:589）、matGrass tiling (26, 26)（:588）維持現值。沿街 20 次重複的重複感是已知問題（prep §2），macro variation/第二層 UV 留待後續刀次；本刀截圖中出現重複感不算本刀 fail，但也不得宣稱已解決。
2. **road_height 未確認用途，不下載**：本機實查 `tex/road_height*` 不存在，code 無 `road_height` 引用。本刀不下載、不加 _ParallaxMap、不宣稱石縫深度已補。日後若要用，先確認用途與量測方式（parallax 對 scrape 投影/殘留可讀的影響）再下載入 manifest。
3. **反射探針 static/realtime 延後**：現況 code 無 ReflectionProbe（grep 0 命中），水窪（:2074–2110，gloss 0.95）只反射 skybox 環境。本刀不新增探針、不決定 static/realtime；反射 aliasing/內容正確性維持未驗證，不得宣稱水窪反射已正確。探針決策留待後續刀次獨立預註冊（含效能影響量測）。

---

## 7. 缺口清單（查不到/未完成，不編造）

1. **11 檔未入 repo**（§1.4）：對帳完成，commit/push 不在本任務範圍。乾淨 clone 目前會缺圖。
2. **rough 兩檔去留未定**（§1.3）：runtime 未載入，入 repo 選 (a) 全入或 (b) 9 檔，待 leader 決定。
3. **manifest 與 11 檔範圍不一致**（§1.2）：manifest 登記 40+ 檔，只入 11 檔時須加註或裁剪，待決定。
4. **B2 定義待夥伴確認**（§2.1）：本文件採 evidence-v6ab 份；舊副本 hash 在附錄 B。c369287 是否已在遠端未驗證。
5. **12 格無專屬截圖**（§3）：證據僅 log 行；若夥伴要求截圖級證據，需新增 capture 排程（屬改 code，不在本任務）。
6. **曝光判準未生效**（§4）：草案待夥伴核定；核定前不得先跑候選再補預註冊。
7. **FPS/效能未量測**：本機無 GPU，slice1 效能影響（draw call/tri/VRAM）沿用 prep 估計，未實測，不宣稱為實測值。
8. **prep 合計 bytes 差 3,144**（§1）：以本文件實查為準，prep 未回改（不在本任務範圍）。

---

## 附錄 A：11 檔完整 sha256

```
overcast_sky.hdr  312b1b04b7f10057a4f1418abc59d1166c8933cc93fc72051502edaf8d6b2fcd
road_diff.jpg     4acb993f218c8af7ca79b20a0709e1ac31818a5cad88fd5fc2ef4cadfb9cf89e
road_nor.jpg      32a128c921cf0311798ebb6c6a766db900a10419233c87cc52f8d226b2aa4cc0
road_rough.jpg    d94a7085a300e9dda0725ca935e03fdb2f9f152c6f443ee02f695b3a64287cd6
road_ao.jpg       ec836c09e0e6616c0e20a0f9e83e9526197771560bb9131132d48302f4852d01
road_smooth.png   bbc2e1babade172d3a18e2d2c2173658216d4bdf2a0cef4238d5791ede27449a
ground_diff.jpg   24b8aaf4c8547305d80b0e029ec365219ab1b90748d4ca5651bdc9e75bfde5e6
ground_nor.jpg    9c3a0200e02ce40edffbbf9f5f623ef08ea9b1b7812b556182ec978f88887151
ground_rough.jpg  89d4d50395eb92824a64132c4bc8a5a09009071e0b325ab66dc3104c7a3090ed
ground_ao.jpg     d948c7578a122fdb592d9fda5de01746a9f567e0f2981bc7f89d3358422d0ad1
ground_smooth.png 1aa3948cdcc871e8a55fb3e126ede663c80f2d78870192d2e292137bbd71ed8c
```

## 附錄 B：v5c-11~13 舊副本（evidence-v5c/，2026-12-29 run）

```
v5c-11-saw-bite-0.png       1,410,434 B  bcdd9a75f5d9f60de5efd34fd5be6417791fb6626c8f7a996b6e412c83600763
v5c-12-saw-kerf-mid.png     1,435,127 B  79365092d8904e568ddb913a067f7c78a25f68c37e9b14aa31fb7d149c91343a
v5c-13-after-node-wither.png 1,150,592 B  68d88de1993566cce86a99ecd72407f5376748711ffd00c6f8536db0962f0582
```
