# 第二輪隔離取證證據報告（0.12 逐格表）

輸入（凍結）：repo musehouse67/game，清單 commit
`220755606afbaf9c24142498194156bec3449f40`，清單 blob
`b0639af6619191cd753ed68865b0dee3accce8c7`（PAT helper git blobs 實抓全文
58,512 bytes，sha256 bd738d4f…，git blob sha1 重算相符）；main
`1026e7854de4aba7d8b8d807261b16e5ff4786ae`（實查未變）。
builder 入口（該 commit）：mycelium-realistic-sample/tools/fetch_textures.py
blob `5be0dab7be423a7baade7a8cc78321be2a84aeb6`。

隔離邊界（0.14）：全部輸出在 `~/workspace/roundtable/second-round-evidence/`
獨立目錄；pointer 翻轉只發生在隔離 output root（run1/run2/negtests 等）內；
**真 pointer 未切換**（本專案無真 pointer 機制）、受審資產/zip 未覆寫
（真 Assets fungal_diff.jpg 仍 558,766 bytes / sha256 a6432590…，實查）、
未 promote、未全面套用/打包/換資產、未 commit/push、未發圓桌訊息、
未改 state.json。

## 產出
- `fetch_textures_v2.py` builder staging（35,317 bytes，sha256 7bec440a…，
  git blob adbf9266…）：generation+pointer、flock 單寫者、FS allowlist
  （ext4/xfs/btrfs，fstatfs+mountinfo 交叉）、預期下載 hash、基線
  fail-closed、嚴格 JSON、font audit hook+API guard、清單/自身 hash
  啟動驗+翻轉前重讀、JPEG APPn/COM 無損 strip（8.9，見下）。
- `verify_generation.py` verifier（59,967 bytes，sha256 86f96faa…）：
  單檔 stdlib、-I -B、exact-set/TOCTOU 五元組/再枚舉、嚴格 JSON、
  PNG/JPEG allowlist、pointer 競態重讀。
- `run_negative_tests.py` 負測 harness；`negtests/results.json`
  **32 pass / 0 fail / 0 inconclusive**。
- 兩次隔離真下載重跑：run1 generation
  `bf5392b1-99e0-4af2-9520-cdf775a55ef6`、run2
  `49a073ed-15f4-44a8-908b-469a8ab591a5`，各 46 檔合計 46,936,660 bytes，
  固定 run-date 2026-12-28、同基線（baseline-rerun.json）；46 產出
  byte-identical，manifest 正規化（排 $.generation_id/$.generated）全等；
  兩跑 verifier 皆 pass（POSIX scope，11.2–11.7 inconclusive 明列）。
- `three-way-diff.json` 三方逐檔表（repo 綁 commit+blob 730dc82 實抓 /
  本機舊 / 第二輪）；合計 repo 47,051,408、本機舊 46,907,987、
  第二輪 46,936,660。差異：fungal 三版皆不同（558,766/415,345/452,948，
  預期）；20 檔 JPEG strip 後 bytes 變（像素不變，downloadSha256 逐檔記）；
  repo license 字串含底圖註記、第二輪分欄 note（flag 明列）。
- `extra-checks.json`、`strace-fsync.log`、`run1/run2-builder.json`、
  `run1/run2-verifier.json`、`run1-verifier-prestrip-8.9fail.json`。

## 重要發現（實跑 fail，已修但須裁決知悉）
8.9 首跑 FAIL：上游 Poly Haven JPEG 帶 APP1（Exif）/APP2（ICC）/APP13
segment，凍結 allowlist 直接判 fail。builder 改為下載 hash 斷言後無損
strip APP1–APP15/COM（entropy 原樣、像素不變），20 檔輸出 bytes 因此
與基線/受審版不同、日期依 5.1 寫 run-date、diff flag 明列。若日後
promote，屬換資產 bytes，須 pingu 裁方向 + 1.3 視覺/QA，不得默默套用。

## 逐格表（格（來源 id）｜判定｜證據｜inconclusive 原因與重跑上限｜後續處置）
| 0.1（id1710-1(a)＋fat monkey 裁決） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 0.2（id1710-1(b)＋fat monkey 裁決） | inconclusive | 見原因欄 | manifest 已釘清單 commit+blob，但無證據 commit（本輪禁 commit/push），ancestor/兩 commit 間 blob 不變無法驗；重跑上限不適用，待准許 commit 後補 | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 0.3（id1702 末段、id1703、id1706 末段、id1711 裁決(1)；id1710-1「待裁」已被裁決取代） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 0.4（id1704-0、id1706(i)、id1707-1、id1708-1、id1709-1、id1711 裁決(2)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 0.5（id1715 Piggy(1)） | pass | negtests 0.5 PASS；builder 啟動算 git blob sha1 比對釘選 | — | — |
| 0.6（id1715 Piggy(1)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 0.7（id1717 fat dog(1)、id1721） | inconclusive | 見原因欄 | builder staging 檔 hash 已記入 manifest 且 verifier 對帳，但 builder 入口未入簽核 commit、ancestor 無法驗；待 commit 後補 | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 0.8（id1717 fat dog(1)、id1721（二選一寫死）） | pass | builder pointer 翻轉前重讀清單+自身 hash（fetch_textures_v2.py） | — | — |
| 0.9（id1723、id1726-1、id1728(1)） | inconclusive | 見原因欄 | verifier 未釘 blob+commit、非由 git object 取內容執行（本輪禁 commit）；待 commit 後以 stdin/memfd 路補 | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 0.10（fat monkey 凍結裁決、id1739-2、id1741、id1743、id1744） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 0.11（id1726 末段、id1728、id1730、id1734、id1739–1744、id1749-2、id1756–1758、fat monkey 裁決） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 0.12（id1735、id1740、id1742、id1743、id1744） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 0.13（id1739-1、id1741、id1743、id1744） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 0.14（id1739-3、id1741、id1749-3、id1757、fat monkey 裁決） | pass | 全程隔離目錄；真 Assets fungal 仍 558,766/a6432590 未動；真 pointer/zip 未切未覆寫 | — | — |
| 1.1（id1696-1、id1700 定案） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 1.2（id1696-2、id1700 定案） | pass | fungal 452,948/4c15d7d1 兩跑一致，seed 2027 | — | — |
| 1.3（id1696-2、id1697-1、id1700 定案） | inconclusive | 見原因欄 | 換受審資產/下次打包等 pingu 裁方向，本輪隔離邊界內不做 | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 1.4（id1696-2、id1697-1、id1697-3、id1700） | inconclusive | 見原因欄 | 明標已做，但整體資產可重現格依清單維持未閉合（zip 未換版） | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 1.5（id1696-3(c)、id1700 定案） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 1.6（id1696-3(a)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 1.7（id1696-3(b)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 1.8（id1696-4） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 1.9（id1697-2） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 1.10（id1697-3） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 2.1（id1698-1、id1700 三洞(1)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 2.2（id1698-2、id1700 三洞(2)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 2.3（id1698-2、id1700 三洞(2)） | pass | negtests 2.3 兩項 PASS；33 檔預期 hash 釘入 builder | — | — |
| 2.4（id1698-3、id1700 三洞(3)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.1（id1702-2、id1704-1） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.2（id1702-2、id1707-2、id1709-2） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.3（id1708-2(a)、id1709-2、id1710-2） | pass | strace-fsync.log：46 檔+manifest fsync、gen dir fsync、pointer temp fsync→renameat→root fsync | — | — |
| 3.4（id1708-2(b)、id1709-2、id1710-2） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.5（id1704-1、id1707-2、id1708-2、id1709-2） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.6（id1704-1、id1707-2） | pass | negtests 3.6 PASS（kill-after-10，舊 generation 仍指向且 verifier pass） | — | — |
| 3.7（id1707-2、id1708-2、id1709-2） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.8（id1710-2(a)＋fat monkey 裁決（單寫者鎖，拿不到鎖 exit 非零）） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.9（id1710-2(b)＋fat monkey 裁決） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.10（id1700(b)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.11（id1715 Piggy(2)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.12（id1715 Piggy(2)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.13（id1715 Piggy(2)、id1722 fat monkey 裁決） | pass | negtests 3.13 兩項 PASS（預持鎖零寫入、真兩進程同時啟動） | — | — |
| 3.14（id1717 fat dog(2) 提問、id1722 fat monkey 裁決、id1726-2、id1727-2、id1728(2)） | pass | negtests 3.14 PASS（win32 mock，目錄樹零變化） | — | — |
| 3.15（id1717 fat dog(2)、id1722 fat monkey 裁決） | pass | extra-checks.json symlink 別名同鎖被擋 rc=1 | — | — |
| 3.16（id1717 fat dog(2)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.17（id1722 fat monkey 裁決） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.18（id1722 fat monkey 裁決） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 3.19（id1722 fat monkey 裁決、id1726-2、id1727-1/2、id1728(2)、id1729-2、id1730(2)、id1731-3、id1732(c)） | pass | negtests 3.19 PASS（tmpfs raise）；run1/2 btrfs f_type 0x9123683e+mountinfo 交叉 | — | — |
| 3.20（id1726-2、id1728(2)） | pass | negtests 3.20 PASS（預置 temp symlink 未跟隨） | — | — |
| 3.21（id1729-1、id1730(1)、id1732(a)） | inconclusive | 見原因欄 | 寬限期機制與寬限內不刪已測、寬限後實刪已測；verifier 驗證中途啟動清理的併發負測未跑 | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 3.22（id1733-2、id1736-2） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 4.1（id1702-4、id1703） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 4.2（id1702-4、id1703） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 4.3（id1704-3、id1706(iii)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 4.4（id1704-3、id1706(iii)） | pass | negtests 4.4/8.3 四例 PASS | — | — |
| 4.5（id1723） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 4.6（id1723（併 4.3／4.4 定義）、id1726-1、id1728(1)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 4.7（id1723、id1722） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 5.1（id1700(c)、id1701-3（摘要，內容併入）） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 5.2（id1700(c)） | pass | negtests 5.2 四項 PASS | — | — |
| 5.3（id1702 末段、id1703、id1711 裁決(1)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 5.4（id1700(c)、id1704-0） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 5.5（id1723、id1726-3、id1728(3)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 5.6（id1723、id1726-3） | pass | negtests 5.6 八例 PASS（pointer 重釘後嚴格 JSON 層被測） | — | — |
| 6.1（id1702-1、id1703） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 6.2（id1704-2） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 6.3（id1704-2、id1706(ii)） | pass | extra-checks.json PYTHONHASHSEED 0/12345 manifest 正規化相等 | — | — |
| 6.4（id1704-2、id1706(ii)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 6.5（id1707-3、id1709-3） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 6.6（id1708-3、id1709-3） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 6.7（id1708-3、id1709-3、id1723） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 6.8（id1710-3＋fat monkey 裁決（縮小宣稱）） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 6.9（id1698-2、id1700(d)） | pass | manifest fungal_input_lichen_diff_sha256 + jpeg quality88/subsampling2 | — | — |
| 6.10（id1723、id1726-3、id1728(3)（二選一寫死採 audit hook）） | pass | manifest font_audit hook_installed=true, font_open_events=0, api_guard=true | — | — |
| 7.1（id1700(d)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 7.2（id1700(d)、id1701-3） | pass | three-way-diff.json 46 檔全欄（repo/local-old/run） | — | — |
| 7.3（id1702-3） | pass | repo 欄綁 commit 2207556 + manifest txt blob 730dc82，PAT helper 實抓 | — | — |
| 7.4（id1702-3、id1698-2） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 8.1（id1700(a)、id1702-1） | pass | run1/run2 各自乾淨 root、同基線、固定 run-date 2026-12-28、真下載；46 檔 byte-identical（manifest 除外見 8.5） | — | — |
| 8.2（id1702-1、id1703） | pass | run-date 2026-12-28，基線日期 2026-12-26/27 未變檔保留、變更檔寫 2026-12-28 | — | — |
| 8.3（id1704-3） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 8.4（id1696-3(a) 衍生、第一輪負測） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 8.5（id1715 Piggy(3)、id1723） | pass | 兩跑僅 manifest.json 不同；正規化排除 $.generation_id（string）、$.generated（string），其餘全等；pointer/鎖檔不在比對內但每跑 verifier 另驗 | — | — |
| 8.6（id1715 Piggy(3)） | pass | 兩跑 environment 指紋相同（python 3.12.3/Pillow 10.2.0/numpy 1.26.4/jpg 8.0/zlib 1.3） | — | — |
| 8.7（id1717 fat dog(3)） | pass | 排除列僅 $.generation_id、$.generated 兩精確 path，無 wildcard/子樹排除 | — | — |
| 8.8（id1717 fat dog(3)、id1723） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 8.9（id1717 fat dog(3)、id1723、id1726-3、id1728(3)） | pass | 首跑 verifier FAIL：上游 JPEG 含 APP1/APP2/APP13（run1-verifier-prestrip-8.9fail.json）；builder 加無損 strip（20 檔，downloadSha256+strippedSegments 逐檔記）後兩跑 verifier 8.9 pass | — | — |
| 9.1（id1721） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 9.2（id1721） | pass | run1/run2-verifier.json verdict=pass（POSIX scope），29 checks | — | — |
| 9.3（id1721、id1723） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 9.4（id1721、id1723） | inconclusive | 見原因欄 | 結論引用清單 commit+blob+generation id，缺驗證腳本 blob 釘選（同 0.9） | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 9.5（id1726-1、id1728(1)、id1729-3、id1730(3)、id1731-4） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 9.6（id1731-2、id1732(a)、id1733-1、id1734(a)、id1736-1） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 9.7（id1733-1、id1735、id1736-1） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 9.8（id1733-1、id1736-1） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 10.1（id1726-1、id1728(1)、id1731-1） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 10.2（id1729-1、id1730(1)、id1731-3、id1732 末段、id1733-3） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 10.3（id1726-1 提問、id1728(1) 裁決） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 10.4（id1729-1、id1730(1)） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 10.5（id1733-3、id1736-3） | pass | builder/verifier 實作 + run1/run2/negtests 證據（見上） | — | — |
| 10.6（id1729-1、id1732(a)） | inconclusive | 見原因欄 | 寬限期與 pointer 重讀各自已測，併發組合負測未跑（同 3.21） | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 11.1（id1727-3、id1728 末段、id1731-1） | inconclusive | 見原因欄 | builder Windows raise 已測；verifier Windows 實機唯讀複驗未做（本機 Linux，無 Windows 機） | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 11.2（id1731-1、id1734） | inconclusive | 見原因欄 | Windows 未實測 | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 11.3（id1731-1、id1734） | inconclusive | 見原因欄 | Windows 未實測 | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 11.4（id1729-3、id1730(3)、id1731-1、id1734） | inconclusive | 見原因欄 | Windows 未實測 | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 11.5（id1731-2、id1732(b)、id1733-2、id1734(b)、id1736-2） | inconclusive | 見原因欄 | Windows 未實測 | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 11.6（id1733-3、id1736-3） | inconclusive | 見原因欄 | Windows 未實測，降級已明文於 verifier 輸出 | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
| 11.7（id1733-2、id1736-2） | inconclusive | 見原因欄 | Windows 未實測 | 證據未取得，續取證（重跑上限：commit/Windows 機/pingu 裁決到位後 1 次）；不轉 pass |
