# fetch_textures.py 流程閉合驗收清單（正本）

本檔是驗收正本，不再靠圓桌訊息 id 公式口傳（id1708/1709；公式已三次掉格）。
每格標來源 id 與狀態。狀態用語：`已實作（第一輪，待第二輪驗收重核）`／`證據（第一輪）`／
`未做`／`待簽核`。第一輪 head：`fb12b5d75ac1199b6bbfdd6c52adc3407840c6e3`
（branch `feat/fatmonkey-mycelium-realistic-sample`）。
本修訂併入圓桌 id1726–1735 逐格（來源標於各格，狀態一律未做；id1735
inconclusive 逐格列出格見 0.12，防凍結後被埋），再併入 id1739–1744
凍結澄清（處置表附錄 A、重開三類 0.10、inconclusive 逐格表格式 0.12、
簽核≠開跑授權 0.14；id1736–1738 為流程格，見附錄 A 區分），
並加 fat monkey 凍結裁決條款（0.10）。本修訂依圓桌 id1745–1758
補正：0.11 supersede 四版列全碼 commit＋blob（id1749-2，不豁免，
id1758 選 (b)）、0.14 寫入第二輪隔離約束（id1749-3）、附錄 A 補
id1745 列。修訂基準 head
`05cfd2732065f3ed572e513b00f7ef8300000a7a`、修訂前清單 blob
`c0c920e657192d03ccdf5a340a46e650e8e8de9b`（該版因 0.11 僅短碼、
0.14 未寫隔離約束擋凍結，id1756–1758）。本版明文 supersede
0.11 所列四版與修訂基準版（0.11），簽核只認本版 commit＋blob；
修訂後舊簽核不沿用（0.6），重新簽核前不開跑取證；
本修訂只改清單，不改腳本、不取證。

## 正本防竄改與簽核順序（id1710-1，fat monkey 裁決）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 0.1 | 清單檔先單獨 commit 推 branch；該 commit 先經 red Onkey／fat dog 逐格對 id1696/1697/1698/1700/1702/1703/1704 原文簽核，才准開跑取證；簽核前不改腳本取證、不開跑兩跑/負測。builder 自抄清單、措辭軟化＋標來源 id 外觀合格不算數。 | id1710-1(a)＋fat monkey 裁決 | 待簽核（本 commit 即此步；簽核前停在此點） |
| 0.2 | 證據 manifest 釘本清單檔 blob hash＋其 commit，且該 commit 為證據 commit 的 ancestor、兩 commit 間清單 blob 不變（比照先前 config 的 AND 規則）。清單在取證後被改，證據自動失效重跑，不得事後改清單遷就證據。 | id1710-1(b)＋fat monkey 裁決 | 未做（取證時實作） |
| 0.3 | license 裁定格：fat monkey 已裁（非待裁）——hash 同、license/note 變 → 日期保留（provenance）＋diff 表獨立 flag license/note 變更，不得因日期未變讀成「無變更」。 | id1702 末段、id1703、id1706 末段、id1711 裁決(1)；id1710-1「待裁」已被裁決取代 | 已裁定；腳本/ diff 實作未做（見 5.x） |
| 0.4 | 正本範圍＝id1696＋1697（裁決前提）＋1698＋1700(a)–(d)＋1702 四洞＋1703 license 裁定格＋1704(ii)(iii)＋1707/1708 codec 與 generation 等價格＋1710 三格＋id1715 三組＋id1717 三組＋id1721 驗證端獨立重算＋id1722 平台/鎖裁決＋id1723 JSON/字型/集合完整性＋id1726–1734（TOCTOU/ctime、FS allowlist 分欄、builder/verifier 平台拆分與 Windows verifier 附則、pointer 競態/inconclusive）＋id1735 inconclusive 逐格列出＋id1739–1744 凍結澄清（處置表／重開三類／逐格表格式／簽核與開跑授權分開，0.10／0.12／0.14／附錄 A）；id1736–1738 為流程格不作內容格（附錄 A）；id1701／1705 皆摘要、不得替代，只照摘要交件視同缺格。之後以本檔 commit 為準，圓桌修訂只改本檔。 | id1704-0、id1706(i)、id1707-1、id1708-1、id1709-1、id1711 裁決(2) | 本檔即正本，待簽核 |
| 0.5 | builder 啟動時實讀本清單檔、算其 blob hash 並寫入證據 manifest；與簽核釘選的清單 blob hash 不符即 abort，不得只在證據表事後抄錄 hash 充數。 | id1715 Piggy(1) | 未做 |
| 0.6 | 簽核訊息須明引清單 commit＋blob hash；清單改版後舊簽核不沿用，須對新 commit/blob 重新簽核才准開跑。 | id1715 Piggy(1) | 未做（本修訂後待重新簽核） |
| 0.7 | 同時釘 builder 入口檔 blob hash／commit，且該 commit 為證據 commit 的 ancestor（比照 0.2 清單 AND 規則）；驗證端由簽核 commit 的 git object 獨立重算清單與 builder 入口檔 hash（第 9 節），builder 自報值只作對帳，對不上 fail，不採信自報。 | id1717 fat dog(1)、id1721 | 未做 |
| 0.8 | TOCTOU 防護二選一寫死採「結束前重讀」路：builder 啟動讀清單（0.5）算 hash，結束前（pointer 翻轉前）重讀清單與 builder 入口檔重算 hash，任一不符 abort 且不翻 pointer；不採 builder 從 git object 讀取路（builder 須可獨立於 repo checkout 執行，git object 獨立重算屬驗證端，見 9.1）。不得只在啟動時驗一次、其後檔案被換仍照跑。 | id1717 fat dog(1)、id1721（二選一寫死） | 未做 |
| 0.9 | 驗證腳本本身釘 blob hash＋commit；執行時腳本內容從該 commit 的 git object 取（git cat-file／PAT git blobs endpoint），不執行工作樹副本；取回內容 hash 與釘選不符 abort。取回內容經 stdin／memfd 直接餵 interpreter 執行，禁止先抽到 temp 檔再 exec（抽出與執行之間可被換）；若平台無 memfd 且 stdin 不可用，須在 exec 前即時重算 hash 並在證據明示殘餘競態，不得默認等價。驗證腳本改版須重新簽核釘選，舊釘選不沿用。 | id1723、id1726-1、id1728(1) | 未做 |
| 0.10 | 凍結裁決與重開三類（fat monkey 凍結裁決；id1739-2、id1741、id1743 更正 id1740、id1744）：本版經逐格簽核後清單凍結。簽核後新發現的洞，原則先記為 post-closure hardening（另檔記錄，不改本清單、不擋已簽核範圍的實作取證）；**僅以下三類觸發重開清單修訂並重新簽核，寫死不得增減**：(1) **實跑 fail**——證據實跑出現實際失敗（實跑 fail／產出錯誤／判讀錯誤的具體證據，非假設性攻擊面）；(2) **硬格 inconclusive 重跑耗盡**——硬格判 inconclusive 且其寫死的重跑上限耗盡仍未取得判定（見 0.12／9.7；上限內「證據未取得」續取證、不觸發重開，耗盡本身即重開理由，不得只寫續取證、不得被凍結埋掉、不得轉默認 pass）；(3) **假 pass 路徑**——靜態發現某格其實沒驗到、或判準存在可讓未驗／不合格產出被判 pass 的具體路徑（與一般 hardening 區分：能指出哪格、哪條路徑如何假 pass 才屬此類，泛稱攻擊面不屬）。三類以外的新洞一律 post-closure hardening，不重開、不擋已簽核範圍。id1737「除非實跑實際失敗才重開」的單類寫法已被本三類取代（附錄 A）。凍結不豁免本版任一格：未做格照做、inconclusive 格照 0.12 逐格列出，不得以凍結為由把未驗格讀成已核過。 | fat monkey 凍結裁決、id1739-2、id1741、id1743、id1744 | 待簽核（簽核後生效） |
| 0.11 | supersede 明文（id1749-2：四版列全碼 commit＋blob，不只短 hash；id1758 不豁免）：本版 supersede 以下四版——(1) commit `321f2cb22201126ac7996f303758d484e510baaa`／清單 blob `643aa3ef4b851350ecd9e341d0745ed7571434ea`；(2) commit `e586f33b129f4c0fe540ca24be1b6f66411d1770`／清單 blob `9aec19f05794e8c970e94092e9e2c6e147431455`；(3) commit `853398a94af5918ff351a665749fa4bde2967b57`／清單 blob `62df03759235a6def8d189a6db71764913e71ef6`；(4) commit `049afd22e7d47f19ef1e20a7f076a1a43fd40ac4`／清單 blob `9f00e4f5bb20f0fb81726964b94a600b3e2c588a`（未併入 id1739–1744 凍結澄清）。另 supersede 修訂基準版 commit `05cfd2732065f3ed572e513b00f7ef8300000a7a`／清單 blob `c0c920e657192d03ccdf5a340a46e650e8e8de9b`（0.11 僅短碼、0.14 未寫隔離約束，擋凍結，id1756–1758）。五版皆不簽；簽核只認本版 commit＋blob hash，簽核訊息須明引兩者（0.6）。對上述五版的任何簽核或同意不計入本版簽核，證據 manifest 釘的清單 blob 亦只認本版（0.2）。 | id1726 末段、id1728、id1730、id1734、id1739–1744、id1749-2、id1756–1758、fat monkey 裁決 | 待簽核（本 commit 即此步） |
| 0.12 | inconclusive 逐格表（id1735、id1740 格式、id1742 採用、id1743／1744 後續處置欄須標重開三類）：簽核與驗收結論須附逐格表，欄位寫死為「格（來源 id）｜判定｜證據（commit＋blob／實跑輸出）｜inconclusive 原因與重跑上限｜後續處置」；判定只准 `pass`／`fail`／`inconclusive` 三值。inconclusive／未驗格必須逐格列（格號＋來源 id＋原因＋重跑上限＋後續處置），不得彙總成「整體未閉合」帶過，不得因清單凍結或 post-closure hardening 轉成默認 pass，不計入已核過，下一輪不得誤讀為通過。後續處置欄須能標明 0.10 重開三類觸發：實跑 fail 直接標「重開(1)」；硬格 inconclusive 上限內標「證據未取得，續取證（已用／上限次數）」、耗盡標「重開(2)」；發現假 pass 路徑標「重開(3)」並指明格與路徑；其餘標 post-closure hardening。競態重跑耗盡的 inconclusive 見 9.7。 | id1735、id1740、id1742、id1743、id1744 | 未做（簽核／驗收時執行） |
| 0.13 | 處置表與簽核範圍（id1739-1、id1741）：簽核逐格對 id1696–1735 內容格，依附錄 A 處置表核（硬格／superseded／路由／流程逐格處置、重複計一次、矛盾以附錄 A 標明格為準）；id1736（補收 1733）、id1737（凍結裁決）、id1738（範圍更正）是流程格不是清單內容格，不另計內容格，其效力僅如附錄 A 與 0.10／0.14 所寫。缺處置表或只寫「併入至 1735」不算全覆蓋。id1739–1744 為凍結澄清，落點為 0.10／0.12／0.14 與附錄 A，不另開內容格。 | id1739-1、id1741、id1743、id1744 | 待簽核（附錄 A 即此表） |
| 0.14 | 簽核≠開跑授權，fat monkey 裁決寫死（id1739-3、id1741 提問、fat monkey 裁決）：簽核只凍清單，本身不授權任何實作。裁決：**第二輪腳本實作取證與 pingu 方向裁決無關，簽核（凍結）後可先跑**，不待 pingu 裁方向；**全面套用／重新打包／換受審資產仍等 pingu 裁方向**，簽核與第二輪取證皆不得擴讀為該三者的授權（換受審資產另照 1.3 重跑視覺／QA）。id1737「簽核後立刻開跑」與「等 pingu 裁方向」並存的歧義以本格為準。**第二輪隔離約束（id1749-3，寫死）**：第二輪只在隔離副本／staging 執行，輸入釘本版清單 commit＋blob；輸出寫獨立 generation／證據目錄；不覆寫受審資產／zip、不切 current pointer、不 promote；回報須寫輸入 hash、輸出位置與「pointer 未切換」。逾此邊界（覆寫受審資產、切 pointer、promote、全面套用、重新打包）一律等 pingu 裁方向，不得以第二輪取證擴讀授權。 | id1739-3、id1741、id1749-3、id1757、fat monkey 裁決 | 已裁定；待簽核後依此開跑 |

## 1. 裁決前提（id1696/1697）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 1.1 | fungal 單檔差已逐檔定位：重跑 415,345 bytes／sha256 `f083413c…44a3bf` vs 打包版 558,766／`a6432590…a38ee7`，差 143,421；重跑 vs 本機舊 manifest 46 檔 bytes/hash 逐檔零差異（非只對合計），無一增一減抵銷。 | id1696-1、id1700 定案 | 證據（第一輪三方表，本機 `evidence-v3/fetch-textures-closure-diff-2026-12-27.md`；repo 欄綁 commit/blob 見 7.3，未做） |
| 1.2 | 558,766 版額外菌絲步驟未入腳本、不可逐 byte 重現，不硬湊參數假裝重現。採腳本為唯一真相：菌絲/孢子繪製以固定 seed 寫回腳本。 | id1696-2、id1700 定案 | 已實作（第一輪：seed 2027 寫回，新產出 452,948 bytes、sha256 `4c15d7d13e804d6d9b3c7095c73546562b45493c181a24adfbc4e628be749796`，合計 46,945,590） |
| 1.3 | 下次打包改用腳本產出並更新 manifest；換用腳本產出 fungal＝換受審資產，須重跑該檔視覺/QA 核對，不只改 manifest，不可沿用打包版審核結論。 | id1696-2、id1697-1、id1700 定案 | 未做（下次打包時；本輪不重打包、不改場景、不覆寫本機 Assets 紋理與舊 asset-manifest.json） |
| 1.4 | zip 內紋理維持 builder-attested 明標；「zip 已驗」不含紋理來源項，像素級比對不做；換版打包前不得宣稱 zip 內容可由腳本重現。資產可重現格未閉合、授權格照收窄判法（判定邏輯閉合、失敗狀態待補），整體不升級。 | id1696-2、id1697-1、id1697-3、id1700 | 已明標（第一輪證據與腳本 docstring）；整體維持未閉合 |
| 1.5 | note 11/13 交代：note 只動 11 檔、未動 2 檔是 residue.png 與 peelmask.png，兩檔純程序生成、note 已寫明生成方式、無底圖，故沒加「底圖 Poly Haven CC0」，不是漏註。 | id1696-3(c)、id1700 定案 | 已交代 |
| 1.6 | license exact-match 檢查：`""`／空白／未知值都 raise。 | id1696-3(a) | 已實作（第一輪 record()＋preflight）；負測見 8.4 |
| 1.7 | manifest 全部跑完才一次寫入、中途 raise 不產半份 manifest，但檔案本身會寫一半——補 preflight 配對驗證＋manifest atomic rename。 | id1696-3(b) | 已實作（第一輪：preflight 46 產出配對、manifest temp+fsync+atomic rename、recorded==planned）；staging/generation 見第 3 節，未做 |
| 1.8 | localMtimeDate 語意定案：provenance 日期——hash 未變保留舊日期、新增或 hash 變才寫新日期，避免每次重跑 46 條全 churn。 | id1696-4 | 已實作（第一輪：45 檔保留 2026-12-26、僅 fungal 寫 2026-12-27）；比對鍵/fail-closed 見第 5 節，未做 |
| 1.9 | 保留舊日期前提寫明：重跑須帶入既有 `evidence-v3/asset-manifest.json` 作舊基線；空目錄重跑全 churn 是預期、不算漂移。 | id1697-2 | 已寫明（第一輪腳本 docstring）；基線 fail-closed 行為見 5.2，未做 |
| 1.10 | 失敗狀態格：preflight＋atomic rename 之外，腳本註明失敗後 TEX 目錄視為污染須整批重跑，不得從中打包。 | id1697-3 | 已註明（第一輪）；機制化（staging/generation＋孤兒斷言）見第 3 節，未做 |

## 2. id1698 三洞

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 2.1 | 孤兒檔：「失敗後整批重跑」光寫註明不夠；覆寫同一 TEX 目錄時舊版多出的孤兒檔（新 manifest 已無此檔）會留著，manifest 與目錄不一致、打包還可能撿到。驗收要嘛腳本先清／用 staging 目錄成功才換入，要嘛 dump 前斷言 TEX 檔集合與 manifest 檔集合完全相等（無多、無缺、含遞迴子目錄）。preflight＋atomic rename 不替代此格。 | id1698-1、id1700 三洞(1) | 未做 |
| 2.2 | seed≠可重現：seed 之外 lichen 底圖輸入 hash、Pillow/numpy 等繪製函式庫版本都會改 bytes。manifest 或證據表記下輸入 hash＋函式庫版本；隔離重跑至少兩次、兩次 fungal bytes/sha256 相同才算閉合；只跑一次只證明「產得出來」。 | id1698-2、id1700 三洞(2) | 未做（第一輪同機兩次重跑零差僅為初步證據，非乾淨隔離兩跑，見 8.1） |
| 2.3 | 下載檔預期 hash 斷言：無預期 hash 斷言時上游換檔會被 localMtimeDate 更新默默吸收成新基線；更新基線應是明示模式，不是預設行為。預期 hash 不符預設 raise/fail。 | id1698-2、id1700 三洞(2) | 未做 |
| 2.4 | localMtimeDate 保留舊日期比對鍵寫死：path＋hash 相同才保留（改名/搬移不保留）；基線 manifest 缺該 path 或格式壞掉時 raise 或寫新日期，跑前定明。 | id1698-3、id1700 三洞(3) | 未做（定案見 5.1/5.2） |

## 3. staging / generation 換入機制與崩潰窗（id1700(b)、1702-2、1704-1、1707-2、1708-2、1709-2、1710-2）

選定路徑（id1721–1723 討論與 fat monkey 裁決前提）：generation 目錄＋manifest
pointer。staging 兩段 rename 路不採，3.5 保留為不採路徑記錄、不列驗收。
output root 佈局：鎖檔（3.13）、pointer 檔、pointer temp（固定前綴＋不可預測後綴，3.20）、
generation 目錄（內含 46 產出＋manifest）；root 層允許清單見 4.7。

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 3.1 | 目錄換入不是原子操作：非空目錄不能一次 rename 蓋掉，實作必然兩次 rename（舊目錄移走＋staging 移入／舊 TEX 改名備份→staging 改名就位→刪備份），中間 crash/kill/斷電會留下 TEX 缺失／無 TEX 或雙份／半套，atomic rename 單檔 manifest 救不了。只寫「不得留半套」是願望不是機制。 | id1702-2、id1704-1 | 未做（generation 路已選定，機制未實作） |
| 3.2 | generation＋manifest 指向 generation id：舊 generation 保留到新 manifest 落地；驗 pointer 翻轉原子性。 | id1702-2、id1707-2、id1709-2 | 未做 |
| 3.3 | generation 路 fsync 順序：新 generation 內檔案與 manifest 先 fsync、pointer 檔 temp+rename 後 fsync parent 目錄；順序反了斷電後 pointer 可能指向未落盤的 generation。pointer temp 檔本身 rename 前也要 fsync（temp 內容落盤）。 | id1708-2(a)、id1709-2、id1710-2 | 未做 |
| 3.4 | 孤兒 generation 清理不得刪掉舊 manifest 仍指向的那代；清理中斷後重跑要能分辨「可刪的孤兒」與「pointer 已翻但清理未完」，不能靠目錄新舊/時間戳猜。 | id1708-2(b)、id1709-2、id1710-2 | 未做 |
| 3.5 | 若採兩段 rename 路：寫死換入協議與復原規則（備份目錄命名、啟動時偵測半套狀態是還原舊版還是續完換入、parent 目錄 fsync）；staging 內檔案與 manifest 須在 rename 前 fsync、刪備份順序寫死。 | id1704-1、id1707-2、id1708-2、id1709-2 | 不採（generation 路選定，見本節首） |
| 3.6 | kill-mid-swap 或等價 fixture 實測：證明任一時點舊版或新版至少一套完整可用；只測成功路徑不算閉合。generation 路用 pointer 翻轉原子性＋孤兒 generation 清理/復原的等價 kill fixture。 | id1704-1、id1707-2 | 未做 |
| 3.7 | kill-mid-swap 只證 process 被殺，斷電一致性靠 fsync 順序斷言，兩者分開驗、不混為一談。 | id1707-2、id1708-2、id1709-2 | 未做 |
| 3.8 | 單寫者鎖：兩個 builder 同時跑，pointer 翻轉與孤兒清理會互相刪對方剛翻好的那代，fsync 全對也救不了。寫死單例執行＋拿不到鎖 exit 非零，或明示不支援併發並在啟動斷言擋下。 | id1710-2(a)＋fat monkey 裁決（單寫者鎖，拿不到鎖 exit 非零） | 未做（機制見 3.13–3.15、3.17–3.19） |
| 3.9 | generation 身分自證：manifest 內須含自己的 generation id，pointer 指向的目錄名與 manifest 內 id 不一致即 fail-closed；只靠目錄名/時間戳分辨孤兒不算。 | id1710-2(b)＋fat monkey 裁決 | 未做 |
| 3.10 | preflight 須在任何下載/寫檔前驗完全部呼叫點授權表；manifest atomic 須 temp 檔同檔案系統＋rename，失敗時舊 TEX＋舊 manifest 保持可用且一致，generation／pointer 翻轉失敗不得留半套（舊 generation 保持可用）。 | id1700(b) | 部分已實作（第一輪 preflight 46 產出＋manifest temp 同目錄 fsync+rename）；「失敗時舊 TEX＋舊 manifest 一致」未做（待 3.x 機制） |
| 3.11 | pointer 同時釘 manifest hash（不只指向 generation id）；讀取端驗 hash，不符 fail-closed，不得照用該 generation。 | id1715 Piggy(2) | 未做 |
| 3.12 | generation id 唯一性：用 uuid，或單調序＋nonce；禁用時間戳當唯一性來源（同秒/時鐘回撥會撞）。 | id1715 Piggy(2) | 未做 |
| 3.13 | 單寫者鎖（3.8）機制寫死（fat monkey 裁決）：POSIX `flock(2)` advisory lock（`fcntl.flock` LOCK_EX\|LOCK_NB），鎖檔固定名 `.fetch-textures.lock` 放 output root 內，fd 全程持有至 pointer 翻轉與孤兒清理完成；拿不到鎖 exit 非零，且不碰 pointer、不碰孤兒清理、不寫 generation。flock 語意範圍僅及此：同機、支援 flock 的本機 FS、守規矩的 builder 進程之間；不宣稱擋非合作進程、不宣稱跨機。負測須真併發兩跑同時啟動（一跑持鎖、另一跑 exit 非零且零寫入，以 root 快照比對），非先後跑。 | id1715 Piggy(2)、id1722 fat monkey 裁決 | 未做 |
| 3.14 | builder 平台裁決（builder／verifier 拆分，見 11.1）：builder 不支援 Windows。啟動第一步做平台檢查，Windows（`os.name=="nt"`／`sys.platform` 為 win32）即 raise，時點在任何寫入、建目錄、下載、建鎖檔之前，且須含 import 期副作用——平台檢查須在會寫 `__pycache__`／建目錄／logging 建檔的 import 之前，或明定以 `-B`（不寫 bytecode）唯讀方式啟動，豁免範圍逐項明列、不得默認；不實作 msvcrt／LockFileEx 路。負測：以平台注入／mock 模擬 Windows，驗 raise 且目錄樹零變化（遞迴快照比對名稱＋型別＋內容 hash：不建 output root、不建鎖檔、不寫 `__pycache__`、不寫任何檔），不只驗 exit 非零；文件與證據明標 builder 不支援 Windows，不得以 Linux 鎖測試宣稱 Windows 閉合，亦不得把 builder 排除默默擴大為 verifier 排除（11.1）。 | id1717 fat dog(2) 提問、id1722 fat monkey 裁決、id1726-2、id1727-2、id1728(2) | 未做 |
| 3.15 | canonical output root（POSIX 範圍）：root 路徑先 realpath 解析 symlink 別名再推導鎖檔路徑，同一實體目錄經 symlink 別名啟動的兩跑落同一鎖檔、同一把鎖，不得各拿各的；大小寫別名在 case-insensitive FS 上指向同一 inode 時 flock 自然同鎖，casefold 碰撞檢查另見 4.1。Windows junction／大小寫別名不適用（3.14 不支援 Windows）。 | id1717 fat dog(2)、id1722 fat monkey 裁決 | 未做 |
| 3.16 | pointer 釘的是 manifest 原始 bytes 的 hash，hash 演算法與編碼寫死；讀取端先驗 hash、驗過才解析 manifest，不得先解析後驗。 | id1717 fat dog(2) | 未做 |
| 3.17 | 鎖檔永不刪除／替換：鎖檔一經建立永不 unlink／rename／換 inode（持鎖中刪檔會讓後來者建新 inode、各拿各的鎖）；孤兒 generation 清理掃描排除鎖檔與 pointer temp（固定前綴＋不可預測後綴，3.20），禁止以萬用字元掃刪 output root。鎖檔跑完後保留（殘留鎖檔≠仍持鎖，flock 隨 fd 關閉／進程死亡釋放）；pointer temp crash 殘留下次持鎖跑可依 3.20 清理／重用，孤兒清理不得刪未確認的 temp。 | id1722 fat monkey 裁決 | 未做 |
| 3.18 | 負測（清理後鎖仍有效）：一跑持鎖執行孤兒清理後、釋放鎖前，第二進程啟動仍被擋（exit 非零、零寫入），且清理前後鎖檔 inode 相同，證明清理未刪／未換鎖檔。 | id1722 fat monkey 裁決 | 未做 |
| 3.19 | FS allowlist（不用 denylist）：只准已驗證 flock 鎖語意與 fsync／rename 耐久語意的 FS 型別，未知型別 fail-closed raise，不得列舉排除 NFS／SMB 後其餘默認放行。判型對象是已開啟的實際 root fd：open root 後對 dir_fd 做 fstatfs 判型、鎖檔建在該 fd 之下（dir_fd 相對開啟），並比對 dev＋inode 與判型當下一致；禁止只對路徑字串判型（root 不存在時先查 parent 再 mkdir，兩步之間路徑可被換成 symlink 指向 SMB／DrvFs）。判準落在實際 root 所在 FS 而非 OS 名稱：WSL／Cygwin／MSYS 跑在 `/mnt/c`（DrvFs）或 SMB 掛載上，`sys.platform` 不是 win32 亦須擋。allowlist 寫死：ext4／xfs／btrfs（鎖語意已驗＋耐久語意已驗，兩欄分開標示、不得互相背書）；tmpfs 鎖語意成立但耐久不成立（斷電全失），列耐久未驗、builder 須 raise 不得產出宣稱耐久的 generation；NFS／SMB／CIFS／FUSE／virtiofs／overlayfs／DrvFs（9p）／未知型別一律 fail-closed。statfs 判型只是宣稱（FUSE 可呈現 ext4 magic、bind mount／overlay 實際後端與 statfs 型別不一致）：判定依據須含 statfs f_type 原文＋mount 資訊（mountinfo 中與 root dev 對應的掛載來源／型別／選項）交叉核對，兩者不一致或查不到即 fail-closed。manifest 記 FS 型別原文＋判定依據＋鎖語意／耐久語意兩欄各自結論，審查端據此拒收或降級；耐久不在範圍時須明文排除，不得讓 allowlist 默默背書兩件事。raise 時點在 generation 寫入與 pointer 翻轉前；偵測不到的型別不宣稱保證。 | id1722 fat monkey 裁決、id1726-2、id1727-1/2、id1728(2)、id1729-2、id1730(2)、id1731-3、id1732(c) | 未做 |
| 3.20 | pointer temp 檔：以 `O_EXCL\|O_NOFOLLOW` 建立、檔名固定前綴＋不可預測後綴（隨機 nonce，禁用固定名／可預測序號），建立於 output root dir_fd 之下；預置同名檔／symlink 時建立須失敗並換名重試或 abort，不得跟隨預置 symlink 使 rename／fsync 落到別處。temp 內容 fsync 後 rename 翻轉 pointer、再 fsync parent 目錄（3.3）；crash 殘留 temp 須在證據表明列（4.7），下次持鎖跑確認為本工具前綴且非 symlink 後才可清理。負測：預置 temp 前綴 symlink 指向 root 外檔案，builder 不得寫入／rename 覆蓋該目標。 | id1726-2、id1728(2) | 未做 |
| 3.21 | 清理／verifier 競態二選一寫死採清理寬限期路（不採共享鎖路）：孤兒清理不得刪除仍可能被 verifier 驗證中的 generation——generation 自停止被 pointer 指向起須經過寫死的寬限期、且其後至少一跑成功 builder 完成 pointer 翻轉，才可清理；寬限期長度寫死於腳本並記入 manifest／證據，不得為零、不得只靠目錄新舊／時間戳猜（3.4）。寬限期擋刪除、pointer 重讀擋混判（9.6），兩者互補不互相替代。負測：verifier 驗證中途啟動清理，verifier 釘住的 generation 不得被刪／被換，verifier 結論只能是完整 pass／fail 或 inconclusive 競態重跑（9.7），不得混判。 | id1729-1、id1730(1)、id1732(a) | 未做 |
| 3.22 | generation 不可原地改寫：已發布（曾被 pointer 指向）的 generation 檔案只准唯讀使用，內容變更一律新 generation＋rename 切換 pointer，禁止原地覆寫／truncate／utimens 還原 mtime 等原地改寫；builder 對已發布 generation 的唯一允許操作是寬限期後整代清理（3.21）。此不可變性是 Windows verifier share mode 判準（11.5）與 TOCTOU 判準（10.x）的保證來源，違反即該 generation 驗證結論失效。 | id1733-2、id1736-2 | 未做 |

## 4. 檔集合相等定義（id1702-4、1704(iii)、1706(iii)）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 4.1 | 集合比對加 casefold 後無重複檢查：Linux case-sensitive 通過的兩檔（只差大小寫）到 Windows 會互相覆蓋。 | id1702-4、id1703 | 未做 |
| 4.2 | manifest path 一律正規化為 POSIX 分隔符再比。 | id1702-4、id1703 | 未做 |
| 4.3 | 集合定義逐項寫死：symlink 算不算檔、跟不跟隨目標；空目錄、.meta、.part／暫存檔、manifest 本體（若在 TEX 內，自引用 hash 與集合成員身分如何處理）在不在集合內；路徑正規化（分隔符、大小寫碰撞、Unicode NFC/NFD）在 Windows 與 Linux 結論可能不同，逐項寫明。 | id1704-3、id1706(iii) | 未做（symlink／非 regular／空目錄已由 4.6 寫死 fail，manifest 身分見 4.5，root 層見 4.7） |
| 4.4 | 負例 fixture：多一個孤兒 .meta／symlink／空目錄時斷言必須 FAIL，否則集合相等只是口號。 | id1704-3、id1706(iii) | 未做 |
| 4.5 | 期望路徑集合推導：期望集合＝46 產出路徑＋manifest 路徑，由簽核清單所釘來源推導（簽核 commit 內 builder 入口檔 blob 的產出表／簽核 config，驗證端自行讀 git object 推導）；不得以 generation 內 manifest 自報清單或 builder 自報清單當期望集合（多塞檔再改 manifest 即可自洽，不算完整性）。manifest 本體在 generation 內屬期望集合成員，其 hash 由 pointer 釘（3.16），不自引用入 manifest。 | id1723 | 未做 |
| 4.6 | 集合完整性 exact-set：驗證端遞迴枚舉 generation 目錄（lstat、不跟隨 symlink），與 4.5 期望集合 exact-set 比對：多檔、少檔、symlink（含指向 regular file 或目錄者）、非 regular file（目錄佔檔位、fifo／socket／device）、空目錄、.meta／.part／暫存檔混入，任一即 fail；路徑經 NFC 正規化＋POSIX 分隔符＋casefold 無碰撞（4.1／4.2）後比對。枚舉與 hash 的 TOCTOU 協議見第 10 節（dir_fd＋O_NOFOLLOW＋fstat 五元組＋hash 後重讀＋再枚舉），只枚舉後另行開檔 hash 不算閉合；hardlink（nlink＞1）直接 fail，generation 應自足、不認外部內容等價（10.3）。 | id1723（併 4.3／4.4 定義）、id1726-1、id1728(1) | 未做 |
| 4.7 | output root 層枚舉：root 僅允許鎖檔、pointer 檔、pointer temp（固定前綴＋不可預測後綴，3.20）、generation 目錄；其他任何條目（多檔、symlink、非 regular）fail。鎖檔／pointer 須為 regular file 且非 symlink。pointer temp 殘留須在證據表明列（crash 殘留），不得默默忽略或當 pointer 用，temp 為 symlink 或前綴不符者 fail；鎖檔／pointer／temp 不屬 generation exact-set（4.6），分開驗。 | id1723、id1722 | 未做 |

## 5. localMtimeDate / 基線 fail-closed（id1700(c)、1702 末段、1703）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 5.1 | 比對鍵寫死 path＋hash：path＋hash 相同才保留舊日期；改名/搬移（path 變、hash 同）視為新 path 寫新日期；新 path 不在舊基線寫新日期並在 diff 表標 added。 | id1700(c)、id1701-3（摘要，內容併入） | 未做（第一輪以 basename 比對，未寫死 path 鍵） |
| 5.2 | 基線 fail-closed：有指定基線但檔案缺失／JSON 壞掉／path 重複一律 raise；只有明示 init／bootstrap／無基線模式才全寫新日期。 | id1700(c) | 未做 |
| 5.3 | hash 同但 license/note 變：日期保留（provenance，非授權核查日），diff 表獨立 flag license/note 變更。fat monkey 已裁，照此寫死（非待裁）。 | id1702 末段、id1703、id1711 裁決(1) | 已裁定；實作未做 |
| 5.4 | 舊日期字串原樣保留並驗格式（+08、YYYY-MM-DD），不重新格式化洗掉。 | id1700(c)、id1704-0 | 未做 |
| 5.5 | JSON 嚴格性（產生端保證＋驗證端拒絕）：所有 JSON（manifest、基線 manifest、pointer 若為 JSON）產生端保證無 duplicate key（dict 建構＋序列化 `allow_nan=False`、`ensure_ascii` 寫法寫死）、UTF-8 無 BOM、無 NaN／Infinity／-Infinity、無 lone surrogate；驗證端以原始 bytes 解析：拒非 UTF-8 位元組序列、拒 BOM 前綴、object_pairs_hook 拒任一層 duplicate key（duplicate 判定除原始字串外，於 Unicode NFC 正規化後亦查，NFC／NFD 同名 key 視為 duplicate）、parse_constant 拒 NaN／Infinity／-Infinity、拒溢位成 inf 的數字字面值（如 `1e999`，parse_float 後非有限即 fail）、拒 lone surrogate（`\ud800` 等未配對 surrogate escape 或解碼後含 lone surrogate 即 fail），任一出現即 fail，不得以預設 json.loads 默默後蓋前或接受常數。 | id1723、id1726-3、id1728(3) | 未做 |
| 5.6 | JSON 負測 fixture：duplicate key（原始與 NFC／NFD 正規化後撞名各一）、BOM、非 UTF-8、lone surrogate、NaN、Infinity、溢位 inf 數字字面值各一 fixture，驗證端必須 fail；產生端 fixture 證明序列化不產出上述各者。 | id1723、id1726-3 | 未做 |

## 6. 時鐘、排序、版本/codec 釘選（id1702-1、1704(ii)、1706(ii)、1707-3、1708-3、1709-3、1710-3）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 6.1 | 兩次隔離重跑釘時鐘：注入/固定 run date（env），或明標兩跑同日且 added 檔日期不作可重現證據；跨午夜/added 寫當日會假失敗，同日相同也證明不了日期邏輯。 | id1702-1、id1703 | 未做 |
| 6.2 | 日期以 Asia/Taipei 計、測試可注入固定日期；runner 時區不同不得使新檔日期漂移。 | id1704-2 | 未做（第一輪用 +08 固定偏移，未提供注入） |
| 6.3 | manifest 排序確定：PYTHONHASHSEED／目錄列舉順序若影響 manifest 排序一併釘（排序輸出即可，不必釘 seed，但要證明不受列舉順序影響）。 | id1704-2、id1706(ii) | 未做 |
| 6.4 | 環境釘選二選一寫明：(a) 腳本啟動即斷言 Python/Pillow/numpy 版本與釘選值相符、不符 raise；或 (b) 明標可重現範圍僅限該釘選環境。記錄版本≠強制。 | id1704-2、id1706(ii) | 未做 |
| 6.5 | codec 層：Pillow 版本≠底層 libjpeg encoder 版本，不同 wheel/系統函式庫下 fungal JPEG bytes 可漂移。啟動斷言或「僅限釘選環境」標示須含 codec 版本（Pillow features 的 jpg 版本，PNG 另計 zlib）。 | id1707-3、id1709-3 | 未做 |
| 6.6 | 只記版本號仍可能歧義（libjpeg-turbo 與 mozjpeg、wheel 內建與系統函式庫，版本字串相同不保證 encoder 相同）：斷言/標示含 Pillow features jpg 版本字串原文＋zlib 版本，證據表原樣抄錄不改寫；只比版本號、放行不同 encoder 實作，可重現宣稱不成立。 | id1708-3、id1709-3 | 未做 |
| 6.7 | fungal 繪製若用到字型或 numpy RNG：字型檔 hash 與 RNG 演算法名（Generator 種類）屬輸入，一併記，seed 數字本身不夠。「無文字繪製／無字型」為條件式主張，不得由入口綁定（builder 入口 blob 釘選、import 清單、docstring／呼叫點表）背書；證明方式見 6.10 擇一寫死（runtime audit hook）。現腳本用 random.Random(2027)、無 numpy RNG 之事實亦須證據支撐，不只明標。 | id1708-3、id1709-3、id1723 | 未做 |
| 6.8 | 宣稱範圍二選一寫死：fat monkey 裁 (a) 宣稱縮小到「同一釘選環境兩跑 byte-identical」，證據表照抄版本字串原文；不宣稱跨環境可重現（同字串不同 encoder 仍可能）。(b) 跨環境宣稱（encoder 參數全集 JPEG quality/subsampling/optimize/progressive、PNG compress_level/optimize、ICC/EXIF 去留＋numpy 版本＋PYTHONHASHSEED/排序確定性＋字型 hash/Generator 種類輸入全集）不採。 | id1710-3＋fat monkey 裁決（縮小宣稱） | 已裁定；證據抄錄未做 |
| 6.9 | fungal 輸入 lichen hash 記錄；JPEG quality/subsampling 記錄。 | id1698-2、id1700(d) | 未做（quality=88 在腳本內，subsampling 未明示記錄） |
| 6.10 | 字型條件式證明二選一寫死採 runtime audit hook 路（不採依賴閉包證明路；靜態 import 清單證明不了沒載字型，依賴閉包若採須含動態載入／plugin／fontconfig 系統字型路徑，本版不採此路）：繪製期間安裝 runtime audit hook（sys.addaudithook）攔截字型檔 open 與動態載入事件，並保留產出端 API guard（PIL 文字繪製／字型載入 API：ImageDraw.text*、ImageFont.truetype／load_default 等實際入口一經呼叫即 raise）；audit hook 偵測到字型檔 open／系統字型路徑存取即 raise。hook＋guard 安裝事實與零觸發結果入證據（證據形狀寫死：hook 安裝記錄＋攔截事件計數為零）。任一觸發即該跑 fail（字型 hash 要求隨之啟動，須修清單重簽才准改走字型路）；hook／guard 未安裝或被繞過的跑，「無文字繪製／無字型」主張不成立。 | id1723、id1726-3、id1728(3)（二選一寫死採 audit hook） | 未做 |

## 7. 三方逐檔 diff 表（id1700(d)、1702-3）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 7.1 | fungal 新產出預期與 415,345、558,766 兩版都不同，證據表明標新 bytes/sha256＋JPEG 編碼參數（quality/subsampling），不得宣稱「重現舊版」。 | id1700(d) | 部分證據（第一輪明標 452,948／`4c15d7d1…749796`、不宣稱重現舊版；JPEG 參數未全記，見 6.9） |
| 7.2 | 三方逐檔 diff 表（repo／本機舊／重跑）附 path+bytes+sha256+license+localMtimeDate 全欄，不只總數；added 檔標 added（5.1）、license/note 變更獨立 flag（5.3）。 | id1700(d)、id1701-3 | 部分證據（第一輪表有 bytes/sha12/date/status，缺全欄 license 與完整 sha256 欄位對照）；更新未做 |
| 7.3 | repo 欄綁 commit SHA＋該 commit 的 manifest blob hash；審查期間 repo 一動，表須仍對得上版本。repo manifest 用 PAT helper 實抓（git blobs endpoint），不只用 red 報告值。 | id1702-3 | 未做（第一輪 repo 欄為 red 報告值） |
| 7.4 | 下載檔預期 hash 若跟腳本同 commit 一起改，等於自我核准：預期 hash 變更須在 diff 表單獨標出、走人工核，不得只看「斷言通過」。更新基線須明示模式（env/flag），diff 表標出預期 hash 變更。 | id1702-3、id1698-2 | 未做 |

## 8. 兩次隔離重跑與負測（id1700(a)、1702-1）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 8.1 | 兩次隔離重跑各自乾淨目錄＋同一份基線輸入＋固定 run date，逐檔比全部 46 檔 bytes/hash/license/localMtimeDate 全欄，不只 fungal；同目錄第二跑會吃快取、掩蓋上游漂移，不算。 | id1700(a)、id1702-1 | 未做（第一輪同 scratch 第二跑零差，不符此格） |
| 8.2 | 負測：基線日期≠run date、hash 未變→保留舊日期（不然保留邏輯沒被測到）。 | id1702-1、id1703 | 未做 |
| 8.3 | 負測：孤兒檔集合斷言 FAIL（見 4.4）。 | id1704-3 | 未做 |
| 8.4 | 負測：preflight 空 license raise（下載前、未建任何目錄/檔案）。 | id1696-3(a) 衍生、第一輪負測 | 證據（第一輪已測）；第二輪重跑時重測 |
| 8.5 | byte-identical 比對範圍定義：46 產出＋manifest 正規化後比對；pointer 檔明列不在比對內（內含 generation id／manifest hash，兩跑必然不同），鎖檔亦不在比對內。pointer 排除比對≠免驗，每跑 pointer 另依 3.11／3.16／9.3 驗。正規化僅排除明列欄位（generation id／run date），不得整檔排除 manifest 或任一產出。 | id1715 Piggy(3)、id1723 | 未做 |
| 8.6 | 兩跑各自擷取環境指紋（版本字串原文＋字型 hash）並互比；指紋不一致時 byte-identical 結論不成立，不得只比產出 bytes。 | id1715 Piggy(3) | 未做 |
| 8.7 | 正規化排除列逐項寫精確 JSON path＋型別＋固定值；禁 wildcard、禁子樹排除（不得以一條規則整段抹掉未知欄位差異）。 | id1717 fat dog(3) | 未做 |
| 8.8 | 字型 fallback：依 6.10 runtime audit hook＋產出端斷言，文字繪製／字型載入／字型檔 open 即 raise，無 fallback 空間；若日後改走字型路（修清單重簽），須關閉 fallback 或留實際載入字型檔 hash 證據，不得只記指定字型名、實際卻 fallback 到別的字型。 | id1717 fat dog(3)、id1723 | 未做 |
| 8.9 | 產出內嵌時間欄位 allowlist 掃描斷言：逐檔掃描全部 PNG／JPEG 產出的 chunk／segment 序列並入證據，每個 chunk／segment 須在 allowlist 內且型別＋順序＋條件全符，未知者／順序錯／條件不符即 fail（不得忽略、不得只列型別名）。PNG：簽名後 IHDR 須為第一個且恰一個；PLTE 至多一個、須在 IDAT 前（color type 3 必有，0／4 禁止，2／6 可選）；tRNS 至多一個、須在 PLTE 後（若有 PLTE）且 IDAT 前（color type 4／6 禁止）；gAMA／cHRM／sRGB 各至多一個、須在 PLTE 與 IDAT 前；pHYs 至多一個、須在 IDAT 前；IDAT 須連續成段、至少一個；IEND 須為最後一個且恰一個、其後無尾隨 bytes；每 chunk CRC 須驗證通過、長度須與實際相符。tIME／tEXt／iTXt／zTXt／eXIf／iCCP 等時間、文字或 ICC chunk 出現即 fail（iCCP 內含 profile 亦不准，無例外）。JPEG：SOI 恰一個居首；APP0 至多一個且僅 JFIF 識別（identifier 為 JFIF、縮圖尺寸為零，JFXX／其他 APP0 內容 fail）；DQT／DHT 須在 SOS 前，SOF 僅准 SOF0（baseline）且恰一個、須在 SOS 前，SOF／SOS 引用的量化／Huffman 表須已定義；SOS 恰一個，其後為 entropy 資料至 EOI；EOI 恰一個居末、其後無尾隨 bytes。APP1（Exif／XMP）／APP2（ICC）／其他 APPn／COM／DRI／SOF2（progressive）等未列 segment 出現即 fail。未明定欄位造成兩跑 bytes 差，不得事後以正規化掩蓋；allowlist 型別／順序／條件增刪須修清單重簽（凍結後依 0.10）。 | id1717 fat dog(3)、id1723、id1726-3、id1728(3) | 未做 |

## 9. 驗證端獨立重算（id1721）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 9.1 | 驗證端由簽核 commit 的 git object 讀清單 blob、獨立重算其 hash 與簽核釘選比對；builder 自報清單 hash 只作對帳，對不上 fail。清單讀取路二選一寫死見 0.8（builder 結束前重讀；git object 重算屬驗證端）。 | id1721 | 未做 |
| 9.2 | 驗證端獨立重算 generation 實檔 46 檔 bytes＋sha256（逐檔，非合計），與 manifest 條目及三方 diff 表對帳；builder 自報 bytes／hash 只作對帳，任一對不上 fail（非警告）。 | id1721 | 未做 |
| 9.3 | 驗證端由 pointer 釘選重算 manifest 原始 bytes hash（3.16），驗過才以 5.5 嚴格 JSON 解析；pointer 指向的 generation id 與 manifest 內 id 一致（3.9）一併重驗。 | id1721、id1723 | 未做 |
| 9.4 | 驗證結論引用簽核 commit＋清單 blob＋驗證腳本 blob（0.9）＋generation id；任一釘選缺失或對不上，驗證結論不成立，不得以 builder 證據表自述替代。 | id1721、id1723 | 未做 |
| 9.5 | verifier 執行環境釘版：launcher 在 interpreter 啟動前設定 PYTHONHASHSEED（固定值寫死）與 locale（固定值寫死），腳本內改不了、不得宣稱腳本內設定生效；以 `-I -B` 啟動（隔離 sys.path／user site、不寫 bytecode）。二選一寫死採 verifier 單檔零本地 import 路（不採相依由 git object 取路）：verifier 只准 stdlib import，禁止 import 同 repo／worktree／user site 模組，import 清單入證據；同一腳本不同環境判讀須一致，輸出強制排序（不依賴 hash 順序／目錄列舉順序）。Python 版本釘版或明標驗證結論僅限該版本，證據抄錄版本／locale／PYTHONHASHSEED 原文。 | id1726-1、id1728(1)、id1729-3、id1730(3)、id1731-4 | 未做 |
| 9.6 | verifier pointer 釘版與競態重讀：verifier 先讀 pointer 取得 generation id＋manifest hash 釘值，實讀該 generation manifest 原始 bytes 並重算 hash、與 pointer 釘值比對一致才算釘住（3.11／3.16／9.3；pointer 釘了但 manifest 被原地換掉、hash 不符即 fail，不得照驗舊清單）；驗完重讀 pointer，generation id／manifest hash 任一與先讀不一致判「競態重跑」，不判 pass 亦不判 fail 混判。此重讀與清理寬限期（3.21）互補不替代：寬限期擋刪除、重讀擋 pointer 已切換的混判。 | id1731-2、id1732(a)、id1733-1、id1734(a)、id1736-1 | 未做 |
| 9.7 | 競態重跑上限與 inconclusive 裁決：競態重跑次數上限寫死（次數與間隔記入證據），不得無限重跑；重跑耗盡仍競態者判第三種裁決 inconclusive／未驗，不得默認 pass、不得計入簽核通過，簽核訊息逐格列出 inconclusive 格（0.12）。 | id1733-1、id1735、id1736-1 | 未做 |
| 9.8 | pointer 原子讀取與撕裂判定：builder 以 rename 原子切換 pointer（3.3／3.20）；verifier 讀到撕裂／半截／格式不完整 pointer 內容判競態重跑（9.6／9.7）而非 fail，完整但 hash／id 對不上者判 fail，兩者不得混判。 | id1733-1、id1736-1 | 未做 |

## 10. TOCTOU 協議：枚舉／hash 同一趟（POSIX，id1726–1734）

builder 與 POSIX verifier 共用本節判準；Windows verifier 等價判準見第 11 節，
不得把本節 POSIX API 抄到 Windows 宣稱可比（11.6）。

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 10.1 | exact-set 枚舉與逐檔 hash 同一趟完成：以 dir_fd 逐層開啟目錄（openat 語意）、每層與每檔以 `O_NOFOLLOW` 開啟，不跟隨 symlink；禁止先枚舉完再以路徑字串逐檔開檔 hash（兩步之間檔案可被換成 symlink／另一 regular file，集合比對已過、hash 比到的是新檔）。目錄本身亦須驗非 symlink、型別為目錄。 | id1726-1、id1728(1)、id1731-1 | 未做 |
| 10.2 | 每檔 hash 前後 fstat 比對五元組 dev＋inode＋size＋mtime＋ctime_ns，任一變化 abort／fail；ctime_ns 為主防線（不可任意設定，擋同 inode 同 size 原地覆寫＋utimens 還原 mtime），hash 後重讀一次比對內容一致為必要輔助（非可選、順序不得寫反：重讀只能證明兩次讀到同一內容，寫者在兩次讀之間改完並還原 mtime 時靠 ctime_ns 變化偵測）。 | id1729-1、id1730(1)、id1731-3、id1732 末段、id1733-3 | 未做 |
| 10.3 | hardlink 明定：generation 內任一檔案 nlink＞1 直接 fail（generation 應自足，不認指向 generation 外的內容等價）；manifest／pointer／鎖檔同理 nlink＞1 fail。 | id1726-1 提問、id1728(1) 裁決 | 未做 |
| 10.4 | hash 完再枚舉一次 exact-set，比對名稱＋inode 與第一次枚舉完全一致（防枚舉後新增／刪除／換 inode 的檔案不在集合內）；兩次枚舉或任一檔五元組不一致即 abort／fail，不得以第一次枚舉結果出結論。 | id1729-1、id1730(1) | 未做 |
| 10.5 | ctime 解析度邊界明寫：ctime_ns 解析度依 FS 而異，同 tick 內原地改寫＋還原 mtime 可能 ctime 不變，判準不得宣稱 ctime 單獨擋住所有原地改寫；hash 後重讀比對（10.2）在此為必要輔助，兩者併用仍偵測不到的同 tick 改寫屬明示殘餘風險，證據須抄錄 FS 型別與此邊界，不得宣稱 TOCTOU 完全閉合。 | id1733-3、id1736-3 | 未做 |
| 10.6 | 清理／verifier 併發競態依 3.21 寬限期＋9.6 pointer 重讀併用擋下，不得只擋一半（只擋 pointer 切換不擋刪除、或只擋刪除不擋混判皆不算閉合）；負測見 3.21。 | id1729-1、id1732(a) | 未做 |

## 11. builder／verifier 平台拆分與 Windows verifier 附則（id1727–1734）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 11.1 | 平台拆分寫死：builder 僅 POSIX、Windows 啟動 raise（3.14）；verifier 須能在 Windows 實機唯讀複驗 generation（唯讀不取 flock、鎖檔只讀不刪不替換），複驗環境（OS／Python 版本）記入證據。若 verifier 做不到 Windows 複驗，須明寫複驗環境與限制，不得默默擴大成全工具鏈不支援 Windows；Windows 複驗結論須與 Unix 簽核可比，判準差異逐項列於本節，不得以「唯讀複驗」四字帶過。 | id1727-3、id1728 末段、id1731-1 | 未做 |
| 11.2 | Windows 不跟隨 reparse point：以 CreateFile `FILE_FLAG_OPEN_REPARSE_POINT` 開啟逐層目錄與檔案，junction／symlink／其他 reparse point 一律 fail，不得跟隨目標；枚舉結果與開啟對象須為同一實體（11.3 比對）。 | id1731-1、id1734 | 未做 |
| 11.3 | Windows 身分前後比對：GetFileInformationByHandle 取 volume serial＋file id（及 size／時間欄位），hash 前後比對一致、hash 後重讀比對（比照 10.2 主輔關係），不一致 abort／fail；枚舉完再枚舉一次 exact-set 比對名稱＋volume/file id（比照 10.4）。 | id1731-1、id1734 | 未做 |
| 11.4 | Windows exact-set 額外檢查＋負測：alternate data streams（ADS，非預設 data stream 出現即 fail，防目錄枚舉看不到的第 47 份內容）、8.3 短名碰撞、保留名（CON／NUL／PRN／AUX／COM1–9／LPT1–9 等，含加副檔名形式）、大小寫碰撞（case-insensitive 下同名即 fail，比照 4.1）、長路徑（超過 MAX_PATH 的路徑須以 `\\?\` 前綴正確處理或明文 fail，不得截斷／默默跳過）。每項附對應負測 fixture，Windows 端必須 fail。 | id1729-3、id1730(3)、id1731-1、id1734 | 未做 |
| 11.5 | Windows share mode 二選一寫死：verifier 開檔 share mode 含 `FILE_SHARE_DELETE`（唯讀複驗不擋 builder rename／清理）、不含 `FILE_SHARE_WRITE`（保證來源為 generation 不可原地改寫 3.22：builder 不原地寫已發布 generation，故不含 write 不擋生產；若偵測到原地改寫，該 generation 結論失效）。含 write 造成撕裂讀的路不採。 | id1731-2、id1732(b)、id1733-2、id1734(b)、id1736-2 | 未做 |
| 11.6 | Windows ChangeTime 降級明文：Windows 無 POSIX ctime 等價物，ChangeTime 語意不同，不得把 Unix ctime_ns 判準（10.2／10.5）抄到 Windows 宣稱可比；Windows 附則以 volume＋file id 前後比對（11.3）＋hash 後重讀＋generation 不可變（3.22）為判法，並明文承認此格在 Windows 降級（同 tick 原地改寫偵測力弱於 POSIX ctime 主防線），簽核訊息須逐格註明此降級，不得讀成與 Unix 等價閉合。 | id1733-3、id1736-3 | 未做 |
| 11.7 | delete-pending 命名避讓＋負測：verifier 開著的檔案被 builder 刪除後名稱在關閉前仍佔位（delete-pending 殭屍名），exact-set 枚舉會看到殭屍名、下一輪同名建立會撞；generation 命名須唯一（3.12 uuid／單調序＋nonce）且清理須避開 delete-pending 名稱（清理失敗／名稱佔位時跳過該代並記錄，不得強刪或誤判 exact-set fail／pass）。負測：verifier 持開檔時 builder 清理該代，下一輪建立新 generation 不撞名、枚舉不誤判。 | id1733-2、id1736-2 | 未做 |

## 附錄 A. 逐格處置表（id1739-1／id1741；簽核依此逐格核）

處置用語：`硬格`＝須落入清單格並驗收；`superseded`＝已被後格取代、不另驗，
以「以哪格為準」欄為準；`路由`＝更正範圍／指派落點，本身不另開內容格；
`流程`＝確認／派工／版本狀態，不計內容格。重複格只計一次，計在首次提出
或裁決落點，後續確認列為流程／重複。矛盾一律以後出裁決格為準（下表標明）。

### A.1 id1696–1735 內容格

| 來源 id | 處置 | 落點／以哪格為準 |
|---|---|---|
| 1696 | 硬格（裁決前提） | 1.1–1.3、1.5–1.8 |
| 1697 | 硬格（裁決前提） | 1.3、1.4、1.9、1.10 |
| 1698 | 硬格（三洞） | 2.1–2.4 |
| 1699 | 流程（確認 1696/1697） | 重複，不另計 |
| 1700 | 硬格（定案＋(a)–(d)） | 1.1–1.5、3.10、5.1–5.2、5.4、7.1–7.2、8.1；與 1701 矛盾以 1700 為準 |
| 1701 | superseded（摘要） | 不得替代 1698＋1700；其 path+hash／added 內容已併 5.1、7.2，只計一次 |
| 1702 | 硬格（四洞） | 3.1–3.4、4.1–4.2、5.3、6.1、7.3–7.4、8.1–8.2 |
| 1703 | 硬格＋重複確認 | license flag 硬格落 5.3（待裁部分 superseded，以 1711 裁決為準）；其餘重述 1702，只計一次 |
| 1704 | 硬格＋路由＋superseded | (ii) 落 6.2–6.4、(iii) 落 4.3–4.4；(0) 正本公式 superseded，以 0.4＋本附錄為準；(1) 兩段 rename 與 1702 同題，路徑選擇 superseded，以 generation 路（第 3 節首、3.5 不採）為準 |
| 1705 | superseded（摘要） | 不得替代；內容重述 1704，只計一次 |
| 1706 | 路由＋硬格 | 同題段 superseded，以 1702＋1703 為先；(i) 路由落 0.4、(ii) 落 6.3–6.4、(iii) 落 4.3–4.4 |
| 1707 | 硬格＋superseded | generation 替代路／kill 等價落 3.2、3.6–3.7，codec 落 6.5；正本公式 superseded，以 1708 後 0.4＋本附錄為準 |
| 1708 | 硬格＋superseded | codec/generation 等價落 3.3–3.4、6.5–6.7，清單檔正本落 0.4；公式 superseded，以 0.4＋本附錄為準 |
| 1709 | 流程＋重複 | 確認 1707/1708，fsync 細節已併 3.3–3.4，只計一次 |
| 1710 | 硬格（三格） | 0.1–0.3、3.8–3.9、6.8；license「待裁」superseded，以 1711 裁決為準 |
| 1711 | 硬格（裁決）＋流程（第一輪報告） | license 裁決落 0.3／5.3、codec 縮小宣稱落 6.8，為準格；第一輪證據狀態見各格「第一輪」欄 |
| 1712 | 流程（裁決轉達／派工） | 重述 1710/1711，只計一次 |
| 1713 | 流程（QA 確認） | 重述 1710–1712，只計一次；fb12b5d 未推 repo 未閉合見未驗項 |
| 1714 | 流程（確認） | 不另計 |
| 1715 | 硬格（三組） | 0.5–0.6、3.11–3.13、8.5–8.6 |
| 1716 | 流程（QA 確認 1715） | 重複，只計一次 |
| 1717 | 硬格＋superseded | (1) 落 0.7–0.8、(3) 落 8.7–8.9；(2) Windows 鎖無條件要求 superseded，以 1721/1722/1725「builder 不支援 Windows」裁決（3.14）為準；字型 fallback 寫法 superseded，以 1723/1726 audit hook（6.10）為準 |
| 1718 | 流程（QA 確認 1717） | 重複，只計一次；Windows 部分同 1717 superseded |
| 1719 | 流程（321f2cb 不請簽核） | 版本 superseded，見 0.11 |
| 1720 | 流程（確認） | 不另計 |
| 1721 | 硬格（兩處修正）＋superseded | 驗證端獨立重算落第 9 節、平台二選一落 3.14–3.15、JSON/字型/pointer 範圍落 5.5、6.7、8.5；「無文字繪製由入口綁定背書」superseded（1726 自認作廢），以 1723/1726 audit hook（6.10）為準；verifier 相依由 git object 取的替代路不採，以單檔零本地 import（9.5）為準 |
| 1722 | 路由 | 併入指示，內容即 1721，只計一次 |
| 1723 | 硬格（三組） | 集合完整性落 4.5–4.7、鎖檔永不刪落 3.17–3.18、FS/JSON/allowlist 落 3.19、5.5–5.6、8.9、驗證腳本釘版落 0.9 |
| 1724 | 流程（QA 彙總 1715–1723） | 重複，只計一次 |
| 1725 | 硬格（裁決）＋流程 | builder 平台裁決落 3.14 為準格；e586f33 superseded（0.11）；「FS 明文排除或 fail-closed」superseded，以 1726–1728 allowlist fail-closed（3.19）為準 |
| 1726 | 硬格（三組）＋superseded 指示 | TOCTOU 落 0.9、9.5、10.1、10.3；FS allowlist／import 副作用／pointer temp 落 3.14、3.19–3.20；粒度落 5.5、8.9、6.10；supersede 兩舊版落 0.11；依賴閉包替代路不採，以 audit hook（6.10）為準 |
| 1727 | 硬格（三口） | FS 二選一寫死／DrvFs 判準／verifier 範圍落 3.14、3.19、11.1 |
| 1728 | 硬格（選擇）＋重複彙總 | nlink>1 fail 落 10.3、verifier Windows 複驗落 11.1 為準格；其餘重述 1726/1727，只計一次 |
| 1729 | 硬格（三口） | ctime/再枚舉/競態落 3.21、10.2、10.4、10.6；FS 分欄落 3.19；Windows 附則/launcher 落 9.5、第 11 節 |
| 1730 | 流程（QA 彙總 1729） | 重複，只計一次；共享鎖替代路不採，以清理寬限期（3.21）為準 |
| 1731 | 硬格＋重複 | Windows 等價判準落 11.2–11.4、pointer 重讀/share mode 落 9.6、11.5、FS fd 判型落 3.19、verifier 隔離落 9.5；ctime/附則/-I 與 1729/1730 重疊，以 1729/1730 為準（1732） |
| 1732 | 路由＋硬格 | 重疊部分以 1729/1730 為準；新增 (a)(b)(c) 落 9.6、11.5、3.19；ctime 主防線、重讀輔助落 10.2 |
| 1733 | 硬格（三活口） | pointer 釘版/撕裂/上限/inconclusive 落 9.6–9.8；不可原地改寫/share write/delete-pending 落 3.22、11.5、11.7；ctime 邊界/Windows 降級落 10.5、11.6 |
| 1734 | 路由＋重複 | 內容重述 1731/1732，只計一次；簽核範圍「至 1731」superseded，以 1735/1738「至 1735」為準 |
| 1735 | 路由＋硬格 | 範圍更正（1733 為硬格）落本附錄；inconclusive 逐格列落 0.12；範圍「至 1733」superseded，以 1738「至 1735」為準 |

### A.2 id1736–1738 流程格（非內容格，id1739-1）

| 來源 id | 處置 | 效力／以哪格為準 |
|---|---|---|
| 1736 | 流程（補收 1733） | 內容即 1733，只計一次；範圍「至 1732」superseded，以 1738 為準 |
| 1737 | 流程（凍結裁決） | 凍結效力落 0.10；「僅實跑失敗重開」superseded，以 id1739–1744 三類（0.10）為準；開跑/等方向歧義 superseded，以 0.14 為準 |
| 1738 | 流程（範圍更正） | 簽核範圍至 id1735 為準格，落 0.13／本附錄；凍結重開寫法同 1737 superseded |

### A.3 id1739–1745 凍結澄清

| 來源 id | 處置 | 落點／以哪格為準 |
|---|---|---|
| 1739 | 硬格（澄清三點） | 處置表落 0.13／本附錄、重開三類落 0.10、簽核≠開跑落 0.14 |
| 1740 | 硬格（逐格表格式）＋superseded | 表格式落 0.12；重開寫窄部分 superseded，以 1743 為準 |
| 1741 | 流程（QA 確認＋提問） | 重述 1739，只計一次；開跑提問由 0.14 裁決 |
| 1742 | 流程（採用表格式） | 重複，只計一次；上限內續取證／耗盡重開落 0.10／0.12 |
| 1743 | 硬格（更正 1740） | 重開三類為準格，落 0.10；後續處置欄標三類落 0.12 |
| 1744 | 流程（確認三類） | 重複，只計一次 |
| 1745 | 流程（supersede＋開跑裁決） | 049afd22 版 supersede、簽核後第二輪可先跑／全面套用等 pingu，實質落 0.11／0.14；附錄原缺此列屬形式缺列、不擋凍結（fat monkey id1760 明文確認），本版補列 |

矛盾總則：摘要（1701/1705）不敵原文（1698/1700/1704）；待裁不敵裁決
（1711 license、1725 平台、6.8 codec 縮小宣稱）；舊路徑不敵選定路徑
（generation 路、audit hook 路、清理寬限期路、verifier 單檔路、結束前
重讀路，各節首或該格已寫死）；範圍公式不敵 0.4＋本附錄；凍結/重開/
開跑以 0.10／0.14 為準，不以 1737 原文為準。


## 未驗項（不因本清單改判）

zip hash 外部閉合／texel／v1.4／遊戲 Windows 實機／FPS／音效未驗（builder 不支援 Windows 為 id1722 裁決，與遊戲 Windows 未驗分開，不得混讀），pingu 方向裁決未定
（id1696–1710 一致維持）。整體維持「授權判定邏輯閉合、資產可重現／失敗狀態
未閉合」，等清單簽核＋新 head＋三方表＋兩跑證據實抓再改判。
