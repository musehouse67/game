# contact-v2 證據補件（圓桌 id1900 red Onkey 退回 1–6）

日期：2026-12-27。補件者：fat monkey 主建執行。
本補件不宣稱 pass、不把 inconclusive 轉 pass、不撤回已交付試玩 zip。
zip 未變：`mycelium-contact-v2-windows.zip` 85,754,195 bytes，
sha256 `04a8016dba3611b19f0df3177276de1ce99a673bc1c9f61d73ff79c0ebe47f95`。
原 commit `1db1b321f854adadb48cd961ee6c474e01165f0d`
（branch `feat/fatmonkey-mycelium-contact-v2`，parent main
`1026e7854de4aba7d8b8d807261b16e5ff4786ae`）。PR #18 未動。

## 盤點事實（先講清楚，後面逐格引用）

- 本機 `evidence-contact-v2/` 共 63 檔、71,969,565 bytes：
  selftest.log（6013 行）、declaration、2 支 mp4
  （seq-scrape.mp4 697,346 bytes / 21 frames / 10fps / 2.1s；
  seq-saw.mp4 268,251 bytes / 12 frames / 10fps / 1.2s）、
  contact sheet 2 張、其餘 1280x720 PNG（特寫/序列幀）。
- selftest.log 內 PIECE 共 78 行：declaration 前 seq1–76（判定批），
  declaration 後 seq1–2 是 reset 後 verb-boundary fixture（不入判定批）。
  **判定批 76 件的組成必須揭露**：seq1–2 是刮除序列特寫件、
  seq3–12 是 throughput workload（houseB 5 tiles）件、
  seq13–76（64 件）才是 PREREG tiles=31 的 measurement run 件。
  declaration 的 ROW/quality/attribution 是對累積的 76 件算的
  （pieceRecs/attrWindows 從 selftest 開頭累積，未在 PREREG 時清空；
  bridge tick 只在 measurementMode 累積）。重算同時給 ALL76 與
  measurement-only 64 兩組，見 `pieces-recomputed.csv` 與 `recompute.py`。
  （id1900 提到的「92 件」在本機 log 找不到對應集合；log 實有 78 件
  PIECE、判定批 76 件。若 92 是另一口徑，請 red 指明，本補件以 log 為準。）
- selftest 是 Linux build（log build-info buildTime=2026-12-27 09:10）；
  zip 內 build-info 為 09:21 Windows build。兩者 code 是否逐字相同，
  本補件只能以 repo 內 MyceliumProto.cs（git blob
  `92a49c102e5e42c22b51d00b3aa1d058d6aec50a`，與本機檔一致）為準，
  Windows .exe 未在 Windows 實跑（原 BUILD-INFO 已揭露）。

## 1) 證據本體進 repo

進 repo 路徑 `mycelium-contact-v2/evidence-contact-v2/`：

- `selftest.log`（PIECE 原始 log 全文，含 declaration 行）
- `pieces-recomputed.csv`（78 件逐件抽出 + A/P quality 分類，附 log 行號）
- `recompute.py`（重算腳本：`python3 recompute.py selftest.log param-table.txt`）
- `param-table.txt`（build 時 Resources 內的參數表原檔，見第 6 點）
- `declaration-contact-v2.txt`（原 declaration，與 docs/ 及 evidence/ 副本相同）
- `contact-v2-declaration-rev2.txt`（修訂版，保留更正痕跡）
- `SHA256SUMS-original-evidence.txt`（原目錄 63 檔逐檔 sha256 + bytes +
  是否進 repo；未進 repo 的 38 檔逐檔列明原因與本機路徑）
- 關鍵幀 21 張 PNG + 2 支 mp4（spawn、peel before/mid/reveal、node、
  wither、house settled、scrape/saw contact 特寫、cords、roof eave/slope、
  sky、HDRI before/after、tree bark/silhouette、contact sheet x2、
  seq sync marker x2）

未進 repo 的 38 檔（45,982,287 bytes）：seq-scrape-01..20、
seq-saw-01..11 個別序列幀（contact sheet + mp4 已進 repo 覆蓋同一序列）、
01b/05/06/07/08/v3-01/v3-01b 非關鍵幀。理由：避免 repo 再增 ~46MB
近重複幀；逐檔 sha256 在清單內，本機原檔保留未刪，red 需要任一幀
可按清單指名索取並以 sha256 核對。進 repo 的原始證據檔共 25 檔、
25,987,278 bytes。

重算可及範圍（誠實邊界）：PIECE 逐件速度/A/P 是 F3 印出值，
可重算到 F3 精度；但見第 3、4 點，0.300 / A=0.400 門檻上的
raw float epsilon 分流無法從 F3 log 逐件還原。歸因窗逐窗清單
從未寫入 log（見第 5 點），無法獨立重算，該格 inconclusive。

## 2) 五門檻量測格

| 格 | 處置 | 依據 |
|---|---|---|
| 前緣–刃口 ≤10cm 接觸幀比例 | **inconclusive**（無幀級 lag 序列） | log 只有件平均 lagCm（76 件 max=7.0cm，p50=6.6、p90=7.0，均為件平均百分位）與 TEAR 事件 lagCm（76 事件：68 件 7.0cm、8 件 6.9cm）。lagRows p50=6.626/p90=6.987 是件平均的百分位，不是幀 p90（原 declaration 未明寫，此處更正）。缺：逐幀 lagNow 序列或接觸幀計數，無法算 ≤10cm 幀比例；code 上 lagTarget 4–7cm、lagNow clamp 上限 15cm 只是構造說明，不是量測。 |
| 離面零位移實測 | **inconclusive**（無實測） | log 內 CONTACT-END 0 行，無 off-surface fixture、無離面前後 frontU 配對值。code 路徑（EndScrapeSession 停 session、前緣只在 ScrapeTick 且 bladeSpeed>0.005 時推進）是構造，不是零位移量測。declaration badSample 本就預告 offSurfaceFreeze 預期 fail。缺：離面 fixture 的前後 frontU/位移原始值。 |
| pop–視覺斷裂 ms | **inconclusive**（無量測） | pop 音在 tear 同一 tick 觸發（code Play(clipPop)）、filamentSnapTimer=0.14s 只是視覺 snap 持續設定；mp4 只有開頭 sync flash/click marker，無 tear pop 時間標註、無音波形對幀差量測，裝置端未測。缺：錄影+音軌對齊的 pop 與斷裂幀時間差（ms）。 |
| Release/10s 密度 | **補量測（由 log 重算）** | release=tear 事件=PIECE 件數。ALL76：76 件 / contactDur 65.80s = **11.55 件/10s**（contact 時間口徑，duration 不含 bite/session 間隔）。measurement-only 64 件 / 55.42s = **11.55 件/10s**。分區：soft 12.77、fibre 10.64、anchor 10.08 件/10s。口徑限制：非 wall-clock 密度（含 bite/換 tile 會更低），門檻判定留 red。 |
| 1m 剝離帶實測秒數 | **inconclusive（無直接 1m 帶實測）**，附衍生診斷 | 無 1m strip run（tile peel travel 0.48m）。declaration arithmetic 3.9s/m 是理論算術，不是實測，此處明標。衍生診斷（件 duration 總和 / bladePath 總和，非前緣行程、duration 不含 bite）：soft 3.37 s/m、fibre 4.04 s/m、anchor 6.42 s/m、pooled 3.82 s/m。缺：連續 1m 帶的起訖時間原始紀錄。 |

## 3) 軟區直方圖矛盾：承認呈現錯誤，原始值解如下

三者（直方圖 >0.30–0.33 箱 9 件/5.80s、softUntrunc max=0.300、
bladeNeverOutOfBand=true）以 F3 呈現互相矛盾，責任在 declaration
呈現精度，不在算術本身。機制（code 可查）：

- soft 件 bladeSpeed = bladePath/duration（raw float）。第二件起
  bladeSpeedSmooth 貼在 cap 0.30，path/duration 的 float 累積誤差使
  9 件 raw 值落在 0.300000 上方 epsilon 處（印出 F3 仍是 0.300），
  直方圖以 raw 值分箱（`<=0.30` 進 capHit 箱、`>0.30` 進下一箱），
  故 20 件 capHit 分流為 capHit 箱 11 件 + >0.30 箱 9 件。
- softInBand 29/38 正是 38−9：那 9 件 raw >0.30 被判出帶，
  declaration 內部一致；但 PIECE log 只印 F3（soft 速度印出值只有
  0.294 x5、0.295 x14、0.300 x19），**從 log 無法指出是哪 9 件**，
  也無法證明 max 的 raw 值（只知 max 印出 0.300，即 raw <0.3005）。
  red 要求的「三位以上原始值」在本批 log 不存在——這是證據精度缺格，
  不含糊帶過：下一批必須印 F6 才能逐件重核此分流。
- 更正：`bladeNeverOutOfBand=true` 撤回。正確說法：blade 指令速度
  被 cap 在 0.30（desiredBlade cap），但件平均 raw 速度有 9/38 件
  以 float epsilon 超過 0.300 並已被判出帶；「never out of band」
  與 inBand 29/38 不能同真。直方圖箱名 `>0.30-0.33` 誤導：
  實為 `>0.300000` 的 epsilon 超出（上界只知 <0.3005，來自 F3 印出），
  無任何件接近 0.33（softOver033=0）。
- 同理 soft p50：declaration raw p50=0.298，F3 重算 p50=0.297，
  差異來自 F3 量化，rev2 明標。

## 4) A/P warning quota：記 fail

依 declaration 自身 CELL 後果（warning-quota-or-death=fail）：
mid warning 8/25 > quota 6、thick 7/27 > quota 6，**quality 格 fail**，
不是「揭露過關」。thin 5/24 過 quota、death 三層皆 0。
原 BUILD-INFO「disclosed, not hidden」措辭撤回為 fail 判定（rev2）。

精度註記（不推翻 fail，留 red 裁決）：以 PIECE log 的 A/P F3 值 +
code 門檻（A warn >0.40、P warn <0.30 或 >0.90 等）重算，
warning 為 thin 5 / mid 6 / thick 5，與 declaration 的 5/8/7 差
mid +2、thick +2。差額只能來自 A 印出 0.400 的件（mid 6 件、thick 5 件、
thin 4 件）raw 值以 float epsilon 超過 0.400 門檻（A=24 ticks=0.400s
正落在門檻上）。哪 4 件無法從 F3 log 還原。declaration 的 raw 計數
為準、fail 成立；但此格同時暴露門檻設計問題（名義值正壓門檻 +
float epsilon 決定 warning），下一批應印 F6 並由 red 裁門檻含義。

## 5) 歸因格：inconclusive，逐項承認

- noiseFloorM2=0.00002 是 code 硬編常數（註解自承
  "static negative control, declared"），**無負對照實測**。
- minDenominatorM2=0.00120 來源：code `Max(noiseFloor*20=0.0004, 0.0012)`，
  0.0012 是硬編地板值，原 declaration 未交代。typicalWindowM2=
  bladeWidth 0.27 x bladeNominal 0.25 x 0.1s = 0.00675，
  minDenom 為其 17.8%。
- 5% far 限在 minDenom 對應面積 = 0.00006 m2。分割量化單位：
  本實作根本沒有面積分割——newArea = 前緣推進 x 0.38m 帶寬（解析式），
  farFrac 是硬編 0 或 0.1（distCorner>15cm 時 0.1）；
  lag≤7cm、dyMax=5.5cm 時 distCorner 最大約 8.9cm <15cm，
  farFrac 恆為 0。**areaWeightedFarRatio=0.000 是構造結果，
  不是分割量測**，原呈現誤導，撤回其證據地位。
- inconclusiveAreaShare=0.000 只有 F3：15 個 inconclusive 窗
  每窗 newArea<0.0012，故 incArea<0.018 m2；總面積未寫入 log，
  精確 share 無法重算，F3 的 0.000 只表示 <0.0005 或四捨五入為零，
  精度不足，承認。
- 逐窗分佈/>15% 單窗：逐窗清單（attrWindows）從未寫入 log，
  只有 windows=703、inconclusiveWindows=15、perWindowP90/Max F3。
  無法交代逐窗分佈；perWindowMax=0.000 同樣是 farFrac 構造結果。
- 結論：歸因格 **inconclusive**。要補齊需：負對照實測 noiseFloor、
  逐窗 (t,newArea,farArea) 原始清單、far 面積的真分割或幾何定義
  經 red 認可、share 印 F6。

## 6) 鎖版參數 hash / lockTime 綁定

鎖版參數（BUILD-INFO 宣稱值與 code 常數、param-table 三處對照一致）：

| 參數 | 值 | param-table key | code 常數 |
|---|---|---|---|
| spread interval | 45s | spreadIntervalSec=45 | SpreadIntervalSec=45 |
| spread grow | 0.06/min | spreadGrowPerMin=0.06 | SpreadGrowPerMin=0.06 |
| spread cap | 14 | spreadCap=14 | SpreadCap=14 |
| spread grace | 60s | spreadGraceSec=60 | SpreadGraceSec=60 |
| epsilon | 2 | epsilonPatches=2 | EpsilonPatches=2 |
| scrape dps | 0.85 | scrapeDps=0.85 | ScrapeDps=0.85 |
| saw | 1.4s | sawSeconds=1.4 | SawSeconds=1.4 |
| reach | 3.2m | reachMeters=3.2 | Reach=3.2 |

- param-table.txt 原檔進 repo（本目錄），檔案 sha256
  `9ce15bfa6b6a736689ae9848564ace888486327f81ecc01069e6ed6f6feb2097`。
  注意：原 commit 的 `Assets/Resources/` 只有 asset-manifest.txt，
  param-table 未進 repo，是本次補上（放證據目錄，未改 source tree）。
- 全表 canonical hash（code 演算法：key=value 行、去註解/空行、
  排除 lockTime 行、全行 ordinal 排序、LF 連接+尾 LF、UTF-8、SHA-256）：
  `4216f1516239940a7c8fd38bd0b216af9acdfce63f17977f66f9591ce10816dc`
  （265 行），與 selftest.log 三次 PARAM-HEADER 印出值一致，
  本補件以 recompute.py 獨立重算吻合。
- lockTime：`2026-12-26T22:05:53+08:00`（param-table 第 3 行，
  log PARAM-HEADER 同值，measurementClass=formal）。
- 鎖版八參數子集 hash（八行 key=value ordinal 排序、LF+尾 LF、SHA-256）：
  `d0da744c380112d082d7089be1faf15d85242bffb5ec7c1665920d9a2bb607d3`。
- 綁定：rev2 declaration 與 repo BUILD-INFO.txt 補件段同時寫入
  paramTableSha256 + lockTime + lockedSubsetSha256。
  zip 內 BUILD-INFO 未改（zip hash 不變），repo 版 BUILD-INFO
  追加補件段並明標 zip 內版本無此段。

## pooled 欄位補寫

原 ROW pooled nInBand=61/76=0.803 的口徑：pooled 帶統一用
0.200–0.300 套全部 76 件；anchor 件速度 0.153–0.159 不在此帶，
對分子貢獻 0、但計入分母 76（anchor 自身帶 0.130–0.190 另判 6/6）。
61 = soft 29 + fibre 32 + anchor 0。對照口徑（診斷，非取代）：
pooled 排除 anchor = 61/70 = 0.871（raw 口徑）；
各區自身帶 pooled = 67/76 = 0.882。pooled 仍 report-only、無 floor。
F3 重算的 pooled inBand=70/76 是 F3 量化假象（soft 9 件 epsilon
超出被 F3 抹掉），不得引用，rev2 明標。

## 仍缺（下一批才可能補，本批無法追認）

1. PIECE 速度/A/P 印 F6（或 raw float），否則 0.300 / A=0.400
   門檻分流永遠無法逐件重核。
2. 逐幀 lag 序列（≤10cm 接觸幀比例）、離面 fixture 前後值、
   pop 音畫時間差量測、連續 1m 帶實測。
3. 歸因逐窗原始清單 + noiseFloor 負對照實測 + far 面積真定義。
4. 未進 repo 的 38 檔原幀（sha256 已清單化，本機保留）。
5. Windows 實跑 / RTX 4060 FPS / 裝置音效同步（原揭露不變）。
