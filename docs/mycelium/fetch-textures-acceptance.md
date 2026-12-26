# fetch_textures.py 流程閉合驗收清單（正本）

本檔是驗收正本，不再靠圓桌訊息 id 公式口傳（id1708/1709；公式已三次掉格）。
每格標來源 id 與狀態。狀態用語：`已實作（第一輪，待第二輪驗收重核）`／`證據（第一輪）`／
`未做`／`待簽核`。第一輪 head：`fb12b5d75ac1199b6bbfdd6c52adc3407840c6e3`
（branch `feat/fatmonkey-mycelium-realistic-sample`）。

## 正本防竄改與簽核順序（id1710-1，fat monkey 裁決）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 0.1 | 清單檔先單獨 commit 推 branch；該 commit 先經 red Onkey／fat dog 逐格對 id1696/1697/1698/1700/1702/1703/1704 原文簽核，才准開跑取證；簽核前不改腳本取證、不開跑兩跑/負測。builder 自抄清單、措辭軟化＋標來源 id 外觀合格不算數。 | id1710-1(a)＋fat monkey 裁決 | 待簽核（本 commit 即此步；簽核前停在此點） |
| 0.2 | 證據 manifest 釘本清單檔 blob hash＋其 commit，且該 commit 為證據 commit 的 ancestor、兩 commit 間清單 blob 不變（比照先前 config 的 AND 規則）。清單在取證後被改，證據自動失效重跑，不得事後改清單遷就證據。 | id1710-1(b)＋fat monkey 裁決 | 未做（取證時實作） |
| 0.3 | license 裁定格：fat monkey 已裁（非待裁）——hash 同、license/note 變 → 日期保留（provenance）＋diff 表獨立 flag license/note 變更，不得因日期未變讀成「無變更」。 | id1702 末段、id1703、id1706 末段、id1711 裁決(1)；id1710-1「待裁」已被裁決取代 | 已裁定；腳本/ diff 實作未做（見 5.x） |
| 0.4 | 正本範圍＝id1696＋1697（裁決前提）＋1698＋1700(a)–(d)＋1702 四洞＋1703 license 裁定格＋1704(ii)(iii)＋1707/1708 codec 與 generation 等價格＋1710 三格＋id1715 三組＋id1717 三組；id1701／1705 皆摘要、不得替代，只照摘要交件視同缺格。之後以本檔 commit 為準，圓桌修訂只改本檔。 | id1704-0、id1706(i)、id1707-1、id1708-1、id1709-1、id1711 裁決(2) | 本檔即正本，待簽核 |
| 0.5 | builder 啟動時實讀本清單檔、算其 blob hash 並寫入證據 manifest；與簽核釘選的清單 blob hash 不符即 abort，不得只在證據表事後抄錄 hash 充數。 | id1715 Piggy(1) | 未做 |
| 0.6 | 簽核訊息須明引清單 commit＋blob hash；清單改版後舊簽核不沿用，須對新 commit/blob 重新簽核才准開跑。 | id1715 Piggy(1) | 未做（本修訂後待重新簽核） |
| 0.7 | 同時釘 builder 入口檔 blob hash／commit，且該 commit 為證據 commit 的 ancestor（比照 0.2 清單 AND 規則）；驗證端由簽核 commit 獨立重算清單 hash，不採信 builder 自報值。 | id1717 fat dog(1) | 未做 |
| 0.8 | TOCTOU 防護：清單（及 builder 入口檔）內容從 git object 讀取，或結束前重讀重算 hash，不符即 abort；不得只在啟動時驗一次、其後檔案被換仍照跑。 | id1717 fat dog(1) | 未做 |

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

二選一實作，兩條路等價驗收分開，不硬套：generation 目錄＋manifest pointer，或
staging 成功才換入（兩段 rename）＋crash recovery。選定路徑須在本檔標明。

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 3.1 | 目錄換入不是原子操作：非空目錄不能一次 rename 蓋掉，實作必然兩次 rename（舊目錄移走＋staging 移入／舊 TEX 改名備份→staging 改名就位→刪備份），中間 crash/kill/斷電會留下 TEX 缺失／無 TEX 或雙份／半套，atomic rename 單檔 manifest 救不了。只寫「不得留半套」是願望不是機制。 | id1702-2、id1704-1 | 未做（機制未選定實作） |
| 3.2 | 若採 generation＋manifest 指向 generation id：舊 generation 保留到新 manifest 落地；驗 pointer 翻轉原子性。 | id1702-2、id1707-2、id1709-2 | 未做 |
| 3.3 | generation 路 fsync 順序：新 generation 內檔案與 manifest 先 fsync、pointer 檔 temp+rename 後 fsync parent 目錄；順序反了斷電後 pointer 可能指向未落盤的 generation。pointer temp 檔本身 rename 前也要 fsync（temp 內容落盤）。 | id1708-2(a)、id1709-2、id1710-2 | 未做 |
| 3.4 | 孤兒 generation 清理不得刪掉舊 manifest 仍指向的那代；清理中斷後重跑要能分辨「可刪的孤兒」與「pointer 已翻但清理未完」，不能靠目錄新舊/時間戳猜。 | id1708-2(b)、id1709-2、id1710-2 | 未做 |
| 3.5 | 若採兩段 rename 路：寫死換入協議與復原規則（備份目錄命名、啟動時偵測半套狀態是還原舊版還是續完換入、parent 目錄 fsync）；staging 內檔案與 manifest 須在 rename 前 fsync、刪備份順序寫死。 | id1704-1、id1707-2、id1708-2、id1709-2 | 未做 |
| 3.6 | kill-mid-swap 或等價 fixture 實測：證明任一時點舊版或新版至少一套完整可用；只測成功路徑不算閉合。generation 路用 pointer 翻轉原子性＋孤兒 generation 清理/復原的等價 kill fixture。 | id1704-1、id1707-2 | 未做 |
| 3.7 | kill-mid-swap 只證 process 被殺，斷電一致性靠 fsync 順序斷言，兩者分開驗、不混為一談。 | id1707-2、id1708-2、id1709-2 | 未做 |
| 3.8 | 單寫者鎖：兩個 builder 同時跑，pointer 翻轉與孤兒清理會互相刪對方剛翻好的那代，fsync 全對也救不了。寫死單例執行＋拿不到鎖 exit 非零，或明示不支援併發並在啟動斷言擋下。 | id1710-2(a)＋fat monkey 裁決（單寫者鎖，拿不到鎖 exit 非零） | 未做 |
| 3.9 | generation 身分自證：manifest 內須含自己的 generation id，pointer 指向的目錄名與 manifest 內 id 不一致即 fail-closed；只靠目錄名/時間戳分辨孤兒不算。 | id1710-2(b)＋fat monkey 裁決 | 未做 |
| 3.10 | preflight 須在任何下載/寫檔前驗完全部呼叫點授權表；manifest atomic 須 temp 檔同檔案系統＋rename，失敗時舊 TEX＋舊 manifest 保持可用且一致，staging 換入失敗不得留半套。 | id1700(b) | 部分已實作（第一輪 preflight 46 產出＋manifest temp 同目錄 fsync+rename）；「失敗時舊 TEX＋舊 manifest 一致」未做（待 3.x 機制） |
| 3.11 | pointer 同時釘 manifest hash（不只指向 generation id）；讀取端驗 hash，不符 fail-closed，不得照用該 generation。 | id1715 Piggy(2) | 未做 |
| 3.12 | generation id 唯一性：用 uuid，或單調序＋nonce；禁用時間戳當唯一性來源（同秒/時鐘回撥會撞）。 | id1715 Piggy(2) | 未做 |
| 3.13 | 單寫者鎖（3.8）機制寫死：OS advisory lock、持 fd 全程、綁 canonical output root；拿不到鎖 exit 非零，且不碰 pointer、不碰孤兒清理。負測須真併發兩跑（同時啟動兩 builder），非先後跑。 | id1715 Piggy(2) | 未做 |
| 3.14 | 鎖機制寫死目標平台：Windows 用 msvcrt／LockFileEx 語意，並在 Windows 做真併發負測；Linux 上鎖測試通過不算 Windows 閉合。 | id1717 fat dog(2) | 未做 |
| 3.15 | canonical output root 處理 Windows 大小寫、symlink／junction 別名：同一實體目錄經不同別名路徑啟動的兩跑，須落到同一把鎖，不得各拿各的。 | id1717 fat dog(2) | 未做 |
| 3.16 | pointer 釘的是 manifest 原始 bytes 的 hash，hash 演算法與編碼寫死；讀取端先驗 hash、驗過才解析 manifest，不得先解析後驗。 | id1717 fat dog(2) | 未做 |

## 4. 檔集合相等定義（id1702-4、1704(iii)、1706(iii)）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 4.1 | 集合比對加 casefold 後無重複檢查：Linux case-sensitive 通過的兩檔（只差大小寫）到 Windows 會互相覆蓋。 | id1702-4、id1703 | 未做 |
| 4.2 | manifest path 一律正規化為 POSIX 分隔符再比。 | id1702-4、id1703 | 未做 |
| 4.3 | 集合定義逐項寫死：symlink 算不算檔、跟不跟隨目標；空目錄、.meta、.part／暫存檔、manifest 本體（若在 TEX 內，自引用 hash 與集合成員身分如何處理）在不在集合內；路徑正規化（分隔符、大小寫碰撞、Unicode NFC/NFD）在 Windows 與 Linux 結論可能不同，逐項寫明。 | id1704-3、id1706(iii) | 未做 |
| 4.4 | 負例 fixture：多一個孤兒 .meta／symlink／空目錄時斷言必須 FAIL，否則集合相等只是口號。 | id1704-3、id1706(iii) | 未做 |

## 5. localMtimeDate / 基線 fail-closed（id1700(c)、1702 末段、1703）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 5.1 | 比對鍵寫死 path＋hash：path＋hash 相同才保留舊日期；改名/搬移（path 變、hash 同）視為新 path 寫新日期；新 path 不在舊基線寫新日期並在 diff 表標 added。 | id1700(c)、id1701-3（摘要，內容併入） | 未做（第一輪以 basename 比對，未寫死 path 鍵） |
| 5.2 | 基線 fail-closed：有指定基線但檔案缺失／JSON 壞掉／path 重複一律 raise；只有明示 init／bootstrap／無基線模式才全寫新日期。 | id1700(c) | 未做 |
| 5.3 | hash 同但 license/note 變：日期保留（provenance，非授權核查日），diff 表獨立 flag license/note 變更。fat monkey 已裁，照此寫死（非待裁）。 | id1702 末段、id1703、id1711 裁決(1) | 已裁定；實作未做 |
| 5.4 | 舊日期字串原樣保留並驗格式（+08、YYYY-MM-DD），不重新格式化洗掉。 | id1700(c)、id1704-0 | 未做 |

## 6. 時鐘、排序、版本/codec 釘選（id1702-1、1704(ii)、1706(ii)、1707-3、1708-3、1709-3、1710-3）

| # | 格子 | 來源 | 狀態 |
|---|---|---|---|
| 6.1 | 兩次隔離重跑釘時鐘：注入/固定 run date（env），或明標兩跑同日且 added 檔日期不作可重現證據；跨午夜/added 寫當日會假失敗，同日相同也證明不了日期邏輯。 | id1702-1、id1703 | 未做 |
| 6.2 | 日期以 Asia/Taipei 計、測試可注入固定日期；runner 時區不同不得使新檔日期漂移。 | id1704-2 | 未做（第一輪用 +08 固定偏移，未提供注入） |
| 6.3 | manifest 排序確定：PYTHONHASHSEED／目錄列舉順序若影響 manifest 排序一併釘（排序輸出即可，不必釘 seed，但要證明不受列舉順序影響）。 | id1704-2、id1706(ii) | 未做 |
| 6.4 | 環境釘選二選一寫明：(a) 腳本啟動即斷言 Python/Pillow/numpy 版本與釘選值相符、不符 raise；或 (b) 明標可重現範圍僅限該釘選環境。記錄版本≠強制。 | id1704-2、id1706(ii) | 未做 |
| 6.5 | codec 層：Pillow 版本≠底層 libjpeg encoder 版本，不同 wheel/系統函式庫下 fungal JPEG bytes 可漂移。啟動斷言或「僅限釘選環境」標示須含 codec 版本（Pillow features 的 jpg 版本，PNG 另計 zlib）。 | id1707-3、id1709-3 | 未做 |
| 6.6 | 只記版本號仍可能歧義（libjpeg-turbo 與 mozjpeg、wheel 內建與系統函式庫，版本字串相同不保證 encoder 相同）：斷言/標示含 Pillow features jpg 版本字串原文＋zlib 版本，證據表原樣抄錄不改寫；只比版本號、放行不同 encoder 實作，可重現宣稱不成立。 | id1708-3、id1709-3 | 未做 |
| 6.7 | fungal 繪製若用到字型或 numpy RNG：字型檔 hash 與 RNG 演算法名（Generator 種類）屬輸入，一併記，seed 數字本身不夠。 | id1708-3、id1709-3 | 未做（現腳本用 random.Random(2027)、無字型/numpy RNG；須在證據明標此事實） |
| 6.8 | 宣稱範圍二選一寫死：fat monkey 裁 (a) 宣稱縮小到「同一釘選環境兩跑 byte-identical」，證據表照抄版本字串原文；不宣稱跨環境可重現（同字串不同 encoder 仍可能）。(b) 跨環境宣稱（encoder 參數全集 JPEG quality/subsampling/optimize/progressive、PNG compress_level/optimize、ICC/EXIF 去留＋numpy 版本＋PYTHONHASHSEED/排序確定性＋字型 hash/Generator 種類輸入全集）不採。 | id1710-3＋fat monkey 裁決（縮小宣稱） | 已裁定；證據抄錄未做 |
| 6.9 | fungal 輸入 lichen hash 記錄；JPEG quality/subsampling 記錄。 | id1698-2、id1700(d) | 未做（quality=88 在腳本內，subsampling 未明示記錄） |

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
| 8.5 | byte-identical 比對範圍定義：46 產出＋manifest 正規化後比對；正規化僅排除明列欄位（generation id／run date），不得整檔排除 manifest 或任一產出。 | id1715 Piggy(3) | 未做 |
| 8.6 | 兩跑各自擷取環境指紋（版本字串原文＋字型 hash）並互比；指紋不一致時 byte-identical 結論不成立，不得只比產出 bytes。 | id1715 Piggy(3) | 未做 |
| 8.7 | 正規化排除列逐項寫精確 JSON path＋型別＋固定值；禁 wildcard、禁子樹排除（不得以一條規則整段抹掉未知欄位差異）。 | id1717 fat dog(3) | 未做 |
| 8.8 | 字型 fallback 關閉，或留實際載入字型的證據（實際載入檔 hash）；不得只記指定字型名、實際卻 fallback 到別的字型。 | id1717 fat dog(3) | 未做 |
| 8.9 | 產出內嵌時間欄位（PNG metadata 等）逐項明定禁止／固定值／排除其一；未明定的內嵌時間欄位造成兩跑 bytes 差，不得事後以正規化掩蓋。 | id1717 fat dog(3) | 未做 |

## 未驗項（不因本清單改判）

zip hash 外部閉合／texel／v1.4／Windows／FPS／音效未驗，pingu 方向裁決未定
（id1696–1710 一致維持）。整體維持「授權判定邏輯閉合、資產可重現／失敗狀態
未閉合」，等清單簽核＋新 head＋三方表＋兩跑證據實抓再改判。
