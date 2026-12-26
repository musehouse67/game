# EVIDENCE-INDEX — 第二輪隔離取證證據索引（evidence-only）

## 護欄（先讀）

- **evidence-only**：本索引與白名單檔案只作證據保存/重核，**非 promote、非全面套用、非換資產、非打包**。
- 輸入釘選：清單 commit `220755606afbaf9c24142498194156bec3449f40`（短碼 2207556）、清單 blob `b0639af6619191cd753ed68865b0dee3accce8c7`（短碼 b0639af）；builder 入口 blob `5be0dab7be423a7baade7a8cc78321be2a84aeb6`；repo manifest txt blob `730dc821cd268df59aa3c25841946eb7e231b3bb`。
- **pointer 未切換**：真 pointer 未切換（本專案無真 pointer 機制）；pointer 翻轉只發生在隔離 output root（run1/run2/negtests 等）內。受審資產/zip 未覆寫。
- **92 builder 自報**：evidence-report.md 逐格表 107 格中 92 pass 為 builder 自報判定，未經獨立簽核；本索引/commit 不把自報升級為已核過。
- **inconclusive 不解套**：15 格 inconclusive（0.2、0.7、0.9、1.3、1.4、3.21、9.4、10.6、11.1–11.7）維持 inconclusive，不因證據入 repo 轉 pass、不被凍結埋掉；重跑上限與後續處置見 evidence-report.md 逐格表。
- **transient write 選 (b)：「未偵測到持久變更」**（寫死）。此句只表示未偵測到持久變更，不宣稱 transient write 從未發生、也不宣稱零寫入。
- 零資產 bytes：白名單全為文字證據檔；紋理/HDR/PNG/JPEG 資產 bytes 一律不進 repo（見 SHA256SUMS 逐項分類）。
- **repo 路徑**：`evidence/second-round-evidence/`（沿用 repo 既有 `evidence/<topic>/` 慣例；index/evidence-report 未寫明預定路徑）。
- **脫敏副本（圓桌 id1817–1820 裁定 (iii)）**：`run1-builder.json`、`run2-builder.json` 及掃描命中的 `negtests-stdout.txt`、`negtests/results.json`、`pixel-check/pixel-check-report.json` 在 repo 內是**脫敏副本**，不是原釘版檔；原釘版檔不在 repo。只把 home 目錄使用者名段（絕對路徑中家目錄後的單一 path segment；pattern 類別，本文不寫該段字面值）換成固定佔位符 `<HOME_USER>`，其餘 byte 不動（「替換範圍外 byte 不變」為 builder 自證，見「脫敏對照」可核性分工）。逐檔替換處數、byte 範圍、新舊 hash 全碼對照見「脫敏對照」節。原檔完整性只能靠本 index 記錄的原 hash 對帳，**不得宣稱 repo 內可重算原檔**。
- **脫敏宣稱降級**：凡只靠絕對路徑出處成立的格維持 inconclusive，不因脫敏副本進 repo 轉 pass；其餘欄位照副本核。92 格仍 builder 自報、15 格 inconclusive 不解套（見上）。
- **負對照 v2 口徑降格**：只宣稱「比對核心偵測得到 1 element 變更」，不擴大宣稱範圍（詳見 pixel-check/negative-control-v2.md）。

## 證據分層（像素/strip 等價範圍，勿過度宣稱）

- **SOS identical 只證熵編碼未動**：SOS（含 entropy-coded data）以後 bytes 前/後 20/20 identical，證 strip 未動熵編碼資料；不證 metadata 語意等價。
- **Pillow 像素全等只證忽略 metadata 解碼口徑**：Pillow 解碼（不套 EXIF orientation、不做 ICC 色彩管理）下 strip 前/後尺寸/mode/像素陣列 20/20 全等、maxAbsDiff=0；只證該解碼口徑。
- **呈現等價/Unity import 未證**：會讀 EXIF/IPTC/ICC 的消費者看到的資訊確實減少（解析度標記、Software、IPTC 名稱、ICC profile 消失）；Unity texture import 對 JPEG EXIF orientation 與嵌入 ICC 的實際行為未實跑、未證，不得宣稱 Unity 忽略兩者。10 檔帶 ICC，promote 前須實際 Unity import 路徑視覺/QA（本輪只標記）。
- 分類語意層逐檔實查見 `pixel-check/segment-semantics.md/.json`：Orientation 20/20 absent（缺席 ≠ 值=1）、XMP 0/20、IFD1 thumbnail 0/20、ICC 10/20、APP13 6/20（僅 IPTC block，無 clipping path、無 resolution block）。
- `pixel_check.py` 為 **id1788 後新增證據**（像素補證輪新增，非原第二輪取證當下產出）；像素格重算路徑：依 pixel-check-report.json 逐檔 downloadUrl 重抓上游原檔 → 驗 downloadSha256 → 實跑 pixel_check.py（注意其寫入副作用，見腳本表）→ 比對 report。原檔/stripped 資產 bytes 不進 repo，靠 downloadSha256 釘選重抓。
- 負對照：`pixel-check/negative-control.md/.json`（記憶體陣列改 1 像素）與 `negative-control-v2.md/.json`（逐字抽出 pixel_check.py 比對區塊 exec；口徑降格：只證比對核心偵測得到 1 element 變更，抽取行號/片段 hash/逐字 diff 為零/stub 清單/原始輸出附內；fixture 只在本地隔離目錄，零資產 bytes 進 repo）。

## 進 repo 白名單全表（全碼 sha256）

白名單定義：文字證據檔 + pixel-check 文字檔 + negative-control（v1+v2）+ segment-semantics + 本 index；零資產 bytes。下表 hash 為 **repo 內副本** hash（脫敏/口徑修訂後重釘）；原釘 hash 對照見「脫敏對照」與「其他改動檔對照」節。`EVIDENCE-INDEX.md` 自身 hash 無法自引，以 commit/blob 為準（其餘 32 檔全碼如下）。

| 檔案 | bytes | sha256 |
|---|---:|---|
| INTERFACE.md | 4043 | `e95cd0e5961918380db38dc6272af15c634779e448e1d1fdcd23fa263c076657` |
| asset-manifest.txt.repo | 31601 | `14bf988b246c867e4bc718c0e46d19c715573adc5ebf01b7d5e0353d524a0bca` |
| baseline-rerun.json | 23898 | `40577936d63d8e5d1695d451c1ef0b2e8501c63632f012913c15b19940d42f94` |
| checklist-b0639af.md | 58512 | `bd738d4fd92bcae1b441985e61e6534b7d3a61f029e39fa262913b69e34de3fc` |
| evidence-report.md | 19548 | `5a34b53fdeb802adc432a8ee727b8e7f00907465c0a37fa1e8202e7178cb52ba` |
| extra-checks.json | 805 | `1f391cc011a520f2409bea3b111a96396dc11b34f8bc9e42769c8c7e25558118` |
| extra_checks.py | 2604 | `a39ec6dc7675b4088fd660c6fe7557cf80a127f18ea03cf11d86175423aa52d1` |
| fetch_textures.py.orig | 14983 | `2e0dd44e7f1f278828f3571852c04656b8eb0df512306bbb2a876a79d39c5367` |
| fetch_textures_v2.py | 35317 | `7bec440a8c8fe574244488d9103fe5a970c2dc9eeb72f59d4750fc6475138347` |
| negtests-stdout.txt | 2636 | `29460272b3ed0c1156c7e8d058fe4ffa0412e73efe7d2b7c6c874afa51e30f4d` |
| negtests/baseline-manifest.json | 23898 | `40577936d63d8e5d1695d451c1ef0b2e8501c63632f012913c15b19940d42f94` |
| negtests/results.json | 21518 | `93c768a128eeb1f32cc22e77e68e39f3307e4b5f7bf54d8ec55ea41281573f07` |
| run1-builder.json | 3155 | `620c04ac093efebc7fd895119f0dc0447e796b2771916d01c3e14edd3832c5ad` |
| run1-verifier.json | 9441 | `6c2aa3fcaaa57cb1e3081818fb6e5f8d4f3da4fcbfe51ffa9bad627f1ac75a3b` |
| run1-verifier-prestrip-8.9fail.json | 13094 | `00fb7c43ed98ec4b711573102cee76dc2d0187d22a37501832d8501ead2723ed` |
| run2-builder.json | 3155 | `5cf54dec66eb2204975eda2f7759dd58a99bd643bfffac15ec798ec01c42cda2` |
| run2-verifier.json | 9441 | `a5ffab267748a29922ae65332d2386aeaa3b63bd79a1d7c43e216314af406c92` |
| run_negative_tests.py | 45765 | `153abcc5797094e1d0b31a65a80f415858ffa4c81db4a98031ba3fa838f5d7c0` |
| strace-fsync.log | 2350 | `09bca5df4911253dac4b7726d18dc7cf799982420c4f0f4b7a48f3dd3b89b45e` |
| three-way-diff.json | 39610 | `416b6c961692d2d39360b4b09e5767c954e34878b68cb80dcb23a0cf5bd9f819` |
| verify_generation.py | 59967 | `86f96faa179f6863ed1fde8f66501b84bbfe3a27cceff9916cc1814cbb561a66` |
| SHA256SUMS.txt | 18894 | `7b171c7d6ec0af265327cbdaf4f9af3fce7612f4aa508d6b55272cbbc8b29b0f` |
| pixel-check/pixel-check-report.json | 91480 | `778f092dcf02eddd8b588e6bf8b64d18bfeff0299e9d18401dab431a9b1b481e` |
| pixel-check/pixel-check-report.md | 8552 | `9ae3692cd21cc43e17147fc42d91b814c84fdacae841ea24d3aa58d0e15e3769` |
| pixel-check/pixel_check.py | 15737 | `94bd52a24a51298da961df5bc53a1d35b18f3e6bd167172a5293c78f89ac432e` |
| pixel-check/negative-control.json | 1190 | `80a9ae174eecc16f3c8f80d2025a4454b52277c740ca9c43a482db37cd452e87` |
| pixel-check/negative-control.md | 1307 | `8c29479b1f3a651220603262222d92ab8fdff91c711f5f84682440e1e4f81a55` |
| pixel-check/negative-control-v2.json | 16826 | `7149ebe75e25ac1a4c365b4e36d7600219de7c8430b6b3f645d9d4cee92b6ec2` |
| pixel-check/negative-control-v2.md | 10940 | `6190acb3cbd12a0c429c042ed083e97cc6f6986e4e23e7a7f9c6ef8086af4d35` |
| pixel-check/segment-semantics.json | 154725 | `568af66d96d262124db1838fc966c5bd4ff3cc594199a672c875ad854f9a5d42` |
| pixel-check/segment-semantics.md | 22910 | `720885a5c6b672145dc2a655e3d56974ffdba0f3df663e6d2b8805a7454501f1` |
| pixel-check/SHA256SUMS.txt | 3969 | `721680d78e67e826fbfa2e4295612337a4cecfeea38d53afa1fc6bdadd1e1478` |
| EVIDENCE-INDEX.md | （自身） | （自引不可能，以 commit/blob 驗） |

### 只驗進 repo 子集的指令（在證據目錄根執行；已於本地試跑）

```bash
python3 - <<'PY'
import hashlib, pathlib
expected = {
    "INTERFACE.md": "e95cd0e5961918380db38dc6272af15c634779e448e1d1fdcd23fa263c076657",
    "asset-manifest.txt.repo": "14bf988b246c867e4bc718c0e46d19c715573adc5ebf01b7d5e0353d524a0bca",
    "baseline-rerun.json": "40577936d63d8e5d1695d451c1ef0b2e8501c63632f012913c15b19940d42f94",
    "checklist-b0639af.md": "bd738d4fd92bcae1b441985e61e6534b7d3a61f029e39fa262913b69e34de3fc",
    "evidence-report.md": "5a34b53fdeb802adc432a8ee727b8e7f00907465c0a37fa1e8202e7178cb52ba",
    "extra-checks.json": "1f391cc011a520f2409bea3b111a96396dc11b34f8bc9e42769c8c7e25558118",
    "extra_checks.py": "a39ec6dc7675b4088fd660c6fe7557cf80a127f18ea03cf11d86175423aa52d1",
    "fetch_textures.py.orig": "2e0dd44e7f1f278828f3571852c04656b8eb0df512306bbb2a876a79d39c5367",
    "fetch_textures_v2.py": "7bec440a8c8fe574244488d9103fe5a970c2dc9eeb72f59d4750fc6475138347",
    "negtests-stdout.txt": "29460272b3ed0c1156c7e8d058fe4ffa0412e73efe7d2b7c6c874afa51e30f4d",
    "negtests/baseline-manifest.json": "40577936d63d8e5d1695d451c1ef0b2e8501c63632f012913c15b19940d42f94",
    "negtests/results.json": "93c768a128eeb1f32cc22e77e68e39f3307e4b5f7bf54d8ec55ea41281573f07",
    "run1-builder.json": "620c04ac093efebc7fd895119f0dc0447e796b2771916d01c3e14edd3832c5ad",
    "run1-verifier.json": "6c2aa3fcaaa57cb1e3081818fb6e5f8d4f3da4fcbfe51ffa9bad627f1ac75a3b",
    "run1-verifier-prestrip-8.9fail.json": "00fb7c43ed98ec4b711573102cee76dc2d0187d22a37501832d8501ead2723ed",
    "run2-builder.json": "5cf54dec66eb2204975eda2f7759dd58a99bd643bfffac15ec798ec01c42cda2",
    "run2-verifier.json": "a5ffab267748a29922ae65332d2386aeaa3b63bd79a1d7c43e216314af406c92",
    "run_negative_tests.py": "153abcc5797094e1d0b31a65a80f415858ffa4c81db4a98031ba3fa838f5d7c0",
    "strace-fsync.log": "09bca5df4911253dac4b7726d18dc7cf799982420c4f0f4b7a48f3dd3b89b45e",
    "three-way-diff.json": "416b6c961692d2d39360b4b09e5767c954e34878b68cb80dcb23a0cf5bd9f819",
    "verify_generation.py": "86f96faa179f6863ed1fde8f66501b84bbfe3a27cceff9916cc1814cbb561a66",
    "SHA256SUMS.txt": "7b171c7d6ec0af265327cbdaf4f9af3fce7612f4aa508d6b55272cbbc8b29b0f",
    "pixel-check/pixel-check-report.json": "778f092dcf02eddd8b588e6bf8b64d18bfeff0299e9d18401dab431a9b1b481e",
    "pixel-check/pixel-check-report.md": "9ae3692cd21cc43e17147fc42d91b814c84fdacae841ea24d3aa58d0e15e3769",
    "pixel-check/pixel_check.py": "94bd52a24a51298da961df5bc53a1d35b18f3e6bd167172a5293c78f89ac432e",
    "pixel-check/negative-control.json": "80a9ae174eecc16f3c8f80d2025a4454b52277c740ca9c43a482db37cd452e87",
    "pixel-check/negative-control.md": "8c29479b1f3a651220603262222d92ab8fdff91c711f5f84682440e1e4f81a55",
    "pixel-check/negative-control-v2.json": "7149ebe75e25ac1a4c365b4e36d7600219de7c8430b6b3f645d9d4cee92b6ec2",
    "pixel-check/negative-control-v2.md": "6190acb3cbd12a0c429c042ed083e97cc6f6986e4e23e7a7f9c6ef8086af4d35",
    "pixel-check/segment-semantics.json": "568af66d96d262124db1838fc966c5bd4ff3cc594199a672c875ad854f9a5d42",
    "pixel-check/segment-semantics.md": "720885a5c6b672145dc2a655e3d56974ffdba0f3df663e6d2b8805a7454501f1",
    "pixel-check/SHA256SUMS.txt": "721680d78e67e826fbfa2e4295612337a4cecfeea38d53afa1fc6bdadd1e1478",
}
bad = []
for rel, want in sorted(expected.items()):
    p = pathlib.Path(rel)
    got = hashlib.sha256(p.read_bytes()).hexdigest() if p.is_file() else 'MISSING'
    print(('OK  ' if got == want else 'FAIL'), rel)
    if got != want: bad.append(rel)
print(f'{len(expected)-len(bad)}/{len(expected)} OK')
raise SystemExit(1 if bad else 0)
PY
```

注：此指令只驗白名單 32 檔（不含 index 自身），不要求資產/gen/fixture 檔存在；SHA256SUMS 全量驗證在資產不進 repo 時必然缺檔，不得把缺檔讀成證據失敗，也不得把子集通過讀成全量通過。

### 數字兩問（寫死）

1. **白名單 33 檔 vs 子集驗證 32/32，少的那 1 檔是哪檔？** 少的是本檔 `EVIDENCE-INDEX.md` 自身。白名單共 33 檔（上表逐列，含本 index）；子集指令的 `expected` 字典只列其餘 32 檔。原因：本 index 若把自身 sha256 寫進自己，寫入動作本身就改變本檔 bytes 與其 sha256，無法自引釘選（不存在可用的自洽固定點寫法）；本檔完整性以 git commit/blob 為準，其餘 32 檔以子集指令全碼 hash 驗。故 32/32 不是漏驗一檔證據，而是 33 檔白名單扣掉無法自引的 index 自身。
2. **逐格重算性 A72/B20/C15 合計 107，為何大於 92 格？** 分母不同，且三類互斥、不可重疊。evidence-report.md 逐格表原始判定只有 pass / inconclusive 兩種，共 107 格（92 pass + 15 inconclusive，逐列實數、格號無重複）；A/B/C 是本 index 在「逐格可獨立重算 vs 僅對帳」節對這 107 格加的重算性分類，每格恰屬一類：A=可獨立重算（72 格，皆 pass）、B=僅對帳（20 格，皆 pass）、C=inconclusive 不解套（15 格，皆 inconclusive）。故 A+B=72+20=92，恰等於 pass 格數；A+B+C=107，恰等於逐格表總格數。107 > 92 不是多算，而是 92 只是 pass 子集、107 是含 15 格 inconclusive 的全表。92 仍為 builder 自報，A/B 只描述重算路徑存在與否。

## SHA256SUMS.txt 167 項逐項分類（進 repo 21 / 不進 repo 146）

| sha256 | 路徑 | 進/不進 repo | 理由 |
|---|---|---|---|
| `e95cd0e5961918380db38dc6272af15c634779e448e1d1fdcd23fa263c076657` | INTERFACE.md | 進 repo | 白名單文字證據檔 |
| `14bf988b246c867e4bc718c0e46d19c715573adc5ebf01b7d5e0353d524a0bca` | asset-manifest.txt.repo | 進 repo | 白名單文字證據檔 |
| `40577936d63d8e5d1695d451c1ef0b2e8501c63632f012913c15b19940d42f94` | baseline-rerun.json | 進 repo | 白名單文字證據檔 |
| `bd738d4fd92bcae1b441985e61e6534b7d3a61f029e39fa262913b69e34de3fc` | checklist-b0639af.md | 進 repo | 白名單文字證據檔 |
| `5a34b53fdeb802adc432a8ee727b8e7f00907465c0a37fa1e8202e7178cb52ba` | evidence-report.md | 進 repo | 白名單文字證據檔 |
| `1f391cc011a520f2409bea3b111a96396dc11b34f8bc9e42769c8c7e25558118` | extra-checks.json | 進 repo | 白名單文字證據檔 |
| `a39ec6dc7675b4088fd660c6fe7557cf80a127f18ea03cf11d86175423aa52d1` | extra_checks.py | 進 repo | 白名單文字證據檔 |
| `2e0dd44e7f1f278828f3571852c04656b8eb0df512306bbb2a876a79d39c5367` | fetch_textures.py.orig | 進 repo | 白名單文字證據檔 |
| `7bec440a8c8fe574244488d9103fe5a970c2dc9eeb72f59d4750fc6475138347` | fetch_textures_v2.py | 進 repo | 白名單文字證據檔 |
| `665069474c3a28d170bbdaf508a8e88c5bfa3fe3823716280038ad2d0c81a198` | fixture-tex/bark_ao.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `0cdd066f34d357fdbf7eb99159e668a6dc346bb7fd093a9e27058eb827d09b9a` | fixture-tex/bark_diff.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `9d1537b3429579436a62890bb7c5050a0172a15ce768787eacde81c5ccefc9cc` | fixture-tex/bark_nor.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `4e7f62508cf77faebfeee15ffb571ff02c45c18d5174aa19fcb8b98506359c5c` | fixture-tex/bark_rough.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `3ed356fe382c62fe4ec5055efb340237d6751514b6028f2896bdd5a5e4ea7b26` | fixture-tex/bark_smooth.png | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `a643259099857d52bce978eb74d8821b17c0608a3dff7083b812ef39b5a38ee7` | fixture-tex/fungal_diff.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `a3510a296030a1e312ef589a872ae416f2d23203a7b7c0c9e3646e8109c6a61c` | fixture-tex/fungal_nor.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `54921a266a65596fcb53fb6d715b4ae91ee3ffe015200913d8cf928b3e3b325c` | fixture-tex/fungal_smooth.png | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `d948c7578a122fdb592d9fda5de01746a9f567e0f2981bc7f89d3358422d0ad1` | fixture-tex/ground_ao.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `24b8aaf4c8547305d80b0e029ec365219ab1b90748d4ca5651bdc9e75bfde5e6` | fixture-tex/ground_diff.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `9c3a0200e02ce40edffbbf9f5f623ef08ea9b1b7812b556182ec978f88887151` | fixture-tex/ground_nor.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `89d4d50395eb92824a64132c4bc8a5a09009071e0b325ab66dc3104c7a3090ed` | fixture-tex/ground_rough.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `1aa3948cdcc871e8a55fb3e126ede663c80f2d78870192d2e292137bbd71ed8c` | fixture-tex/ground_smooth.png | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `35049236b288d4b7be8b4132255c1b293043ff59d25e88737177ab3eabcb98fe` | fixture-tex/lichen_ao.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `f2ec7a10c6cb929653278e00dcfb0e7e07aea178136a37eac7478d2b9cdd5e96` | fixture-tex/lichen_diff.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `a3510a296030a1e312ef589a872ae416f2d23203a7b7c0c9e3646e8109c6a61c` | fixture-tex/lichen_nor.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `13a12b95d951f6fa4407d210fc97244274ff73583b60208eff651f3779c01a2e` | fixture-tex/lichen_rough.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `678dbbdeeca8dd3830d202b1602458b8b0934c1ccd227cb950120991d0a5cdf9` | fixture-tex/lichen_smooth.png | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `5f98aa01d43a49cd899299751a978b3e5559a76300198b5dd2d9c68ecc4ad130` | fixture-tex/overcast_sky.hdr | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `df1cc5cb0b68f8dcf0ac600148f75b17de0b9143f26b8d07495666cf100b3261` | fixture-tex/peelmask.png | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `0ba66b4332444c076629206fe0442207224ca3259ef969842910bf5d3495b0e5` | fixture-tex/plaster_ao.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `7bb34e3829bac09d9bc7d667998e7d02b19ffda50b8be3452f9edfdfedb3012f` | fixture-tex/plaster_diff.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `9d2e4c261211c951fc424fe695483596e821f86b13d1d05485551ef0240d6b67` | fixture-tex/plaster_nor.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `595b9cc69e163687c27681f73fae4a34f5f82ecd70a1ce3867fc8026a0db76cb` | fixture-tex/plaster_rough.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `fda5c3b65bff128b33ab3ad7b73b7a150282f2b5e905d49e85c80dc0d4c0fe5b` | fixture-tex/plaster_smooth.png | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `19c70fdfda8d5c0c03eb2c9c17ac3432b9ba11ed36d7223eedf32bd24b83a677` | fixture-tex/residue.png | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `ec836c09e0e6616c0e20a0f9e83e9526197771560bb9131132d48302f4852d01` | fixture-tex/road_ao.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `4acb993f218c8af7ca79b20a0709e1ac31818a5cad88fd5fc2ef4cadfb9cf89e` | fixture-tex/road_diff.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `32a128c921cf0311798ebb6c6a766db900a10419233c87cc52f8d226b2aa4cc0` | fixture-tex/road_nor.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `d94a7085a300e9dda0725ca935e03fdb2f9f152c6f443ee02f695b3a64287cd6` | fixture-tex/road_rough.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `bbc2e1babade172d3a18e2d2c2173658216d4bdf2a0cef4238d5791ede27449a` | fixture-tex/road_smooth.png | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `41b2c8e7f8120082725923e8262852ce44aee90f568acc6bf08616588e9edebb` | fixture-tex/roof_ao.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `f0ccddb07c8b21cd7825fd2c4cdf04cff23ec9fc52a92578122036ccf22a8a90` | fixture-tex/roof_diff.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `99546fdc2978d0950a2c61fe94dbd4230bb7825944bb4e4e7ad586839fdc721d` | fixture-tex/roof_nor.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `edc3185b560a71b2b5f5f568710b8674da41becb39ca374f5e8efeca15b5794f` | fixture-tex/roof_rough.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `dda54b6f596d93cd878f037033d9c6b297d657f87959726e0c0b6281d8a7c762` | fixture-tex/roof_smooth.png | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `51ecda5ff50e1d3d43261b2af1fd758d29dcbd102b8595cf19e3f49628c498bc` | fixture-tex/stone_ao.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `4c41e62e3c6b0af73b89bd3c9c46c55f3723a36789475d3ff76fe112d89d45e2` | fixture-tex/stone_diff.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `e159e429269bc933743ee47051b4081261e6131e994242bf26e05ab0a0df4542` | fixture-tex/stone_nor.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `06b19bedb07c6f81acdd8a461e73e7c3d5bfa0afedba8b4e9bda9cb50fb0b1fb` | fixture-tex/stone_rough.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `3ff4410ef6e5e4bf73c68b827e1f36089968c109460f5bab166c42cd6b9527ce` | fixture-tex/stone_smooth.png | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `a4f26a64837faf62d79fdf4b58bfc8443fb726ee7bfe790d9126f8278a28da1a` | fixture-tex/wood_ao.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `1d6c8a69eec94d89a071f533dc71f99744c8091eb4c6097eb80c04769d964aca` | fixture-tex/wood_diff.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `e03e5caae3ac7e950bb639df83f9983a4e510cab695a9c93049536b98ad1b9f7` | fixture-tex/wood_nor.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `9153152164e5a41cc7f890c6ca88af46ade75fc5e05b240bd2273c049c892f4f` | fixture-tex/wood_rough.jpg | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `a55fdc47c1b9f285d72baefbe2ffc8d2997733cd41494a274fa0da817dde3575` | fixture-tex/wood_smooth.png | 不進 repo | 資產 bytes（fixture 紋理/HDR/PNG），零資產 bytes 原則 |
| `29460272b3ed0c1156c7e8d058fe4ffa0412e73efe7d2b7c6c874afa51e30f4d` | negtests-stdout.txt | 進 repo | 脫敏副本（原 hash 對帳見脫敏對照節） |
| `40577936d63d8e5d1695d451c1ef0b2e8501c63632f012913c15b19940d42f94` | negtests/baseline-manifest.json | 進 repo | 白名單文字證據檔 |
| `93c768a128eeb1f32cc22e77e68e39f3307e4b5f7bf54d8ec55ea41281573f07` | negtests/results.json | 進 repo | 脫敏副本（原 hash 對帳見脫敏對照節） |
| `e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855` | run1-builder.err | 不進 repo | 空 stderr 檔（0 bytes），無證據內容 |
| `620c04ac093efebc7fd895119f0dc0447e796b2771916d01c3e14edd3832c5ad` | run1-builder.json | 進 repo | 脫敏副本（原 hash 對帳見脫敏對照節） |
| `00fb7c43ed98ec4b711573102cee76dc2d0187d22a37501832d8501ead2723ed` | run1-verifier-prestrip-8.9fail.json | 進 repo | 白名單文字證據檔 |
| `6c2aa3fcaaa57cb1e3081818fb6e5f8d4f3da4fcbfe51ffa9bad627f1ac75a3b` | run1-verifier.json | 進 repo | 白名單文字證據檔 |
| `e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855` | run1/.fetch-textures.lock | 不進 repo | 空鎖檔（0 bytes），無證據內容 |
| `665069474c3a28d170bbdaf508a8e88c5bfa3fe3823716280038ad2d0c81a198` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/bark_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `0cdd066f34d357fdbf7eb99159e668a6dc346bb7fd093a9e27058eb827d09b9a` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/bark_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `9d1537b3429579436a62890bb7c5050a0172a15ce768787eacde81c5ccefc9cc` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/bark_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `4e7f62508cf77faebfeee15ffb571ff02c45c18d5174aa19fcb8b98506359c5c` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/bark_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `3ed356fe382c62fe4ec5055efb340237d6751514b6028f2896bdd5a5e4ea7b26` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/bark_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `4c15d7d13e804d6d9b3c7095c73546562b45493c181a24adfbc4e628be749796` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/fungal_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `707444f076b0f9813e2fc8e30502543836b867df079c0d5df810cce76fe09974` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/fungal_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `54921a266a65596fcb53fb6d715b4ae91ee3ffe015200913d8cf928b3e3b325c` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/fungal_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `8bb16df97c35cd50de0ad2a290151e3c744e1011006c9f37bc392a52bd1e6e8f` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/ground_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `e6e01ccde2e7cae8818472d34a5870b28dc567650a2f093e8735f61848f95a13` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/ground_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `576b3921bd5e78cf053ca8422193e0f15280ea985988048ed028c3ea4faddba3` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/ground_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `c6f0dad19937ab18c7a6d28f45d2f62e38324c4fa808b2a1cdab85b5e1feb68b` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/ground_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `1aa3948cdcc871e8a55fb3e126ede663c80f2d78870192d2e292137bbd71ed8c` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/ground_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `8646acbb5351d80bdd822fa224b666814e81ccd5f908a664e8b23478947c2a5a` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/lichen_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `0bf455250601d8c580abc6a5a9fb589a5c4862587b939425ffd79771919b43e9` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/lichen_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `707444f076b0f9813e2fc8e30502543836b867df079c0d5df810cce76fe09974` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/lichen_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `98b87d7fecdd7eed958e026ae9ad47e5910cc2a2c5d44c6d47fc0158964bc2d9` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/lichen_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `678dbbdeeca8dd3830d202b1602458b8b0934c1ccd227cb950120991d0a5cdf9` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/lichen_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `b97b9d00da5808fea3acf85f5574241351778fca66322aa3ad52f2b9f3d6579f` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/manifest.json | 不進 repo | generation manifest 全文不進；其 sha256 已記於 run*-builder.json 與本 SHA256SUMS 對帳 |
| `5f98aa01d43a49cd899299751a978b3e5559a76300198b5dd2d9c68ecc4ad130` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/overcast_sky.hdr | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `df1cc5cb0b68f8dcf0ac600148f75b17de0b9143f26b8d07495666cf100b3261` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/peelmask.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `6b56dbc59a6845896220d25939380e57e634ae24bc2f5fdcf9216e1d99c89ec3` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/plaster_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `8868af1096c3328d14dcea61ba79ff2259e6fc3c4b13277fbb843608f5306fcf` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/plaster_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `e069b1ea4157ef9c700f4aca6820ca047245f822f5059894d93d7500eac2fafc` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/plaster_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `a848f99e84b5b9064a5fe3304dd0c7c2732cb83429bdac7975c50de36c0c45a2` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/plaster_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `fda5c3b65bff128b33ab3ad7b73b7a150282f2b5e905d49e85c80dc0d4c0fe5b` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/plaster_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `19c70fdfda8d5c0c03eb2c9c17ac3432b9ba11ed36d7223eedf32bd24b83a677` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/residue.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `5be8c98b6fb34e5bb6d0c585a8538a9fd385d36b81e37dc0c69376df3472e339` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/road_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `5493ac71b11ba8852fa173d0895db426c4a299077917f589bc50a599d98730f7` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/road_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `de5294d5ae7a420606f73525b0496302f8c2a72355acecea1b73d733b9e1eb76` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/road_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `2fe34aa7cc0f8051782add2fe077b89bf3cbb8b06db3bd1d106241eb8cdc7dba` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/road_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `bbc2e1babade172d3a18e2d2c2173658216d4bdf2a0cef4238d5791ede27449a` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/road_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `41b2c8e7f8120082725923e8262852ce44aee90f568acc6bf08616588e9edebb` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/roof_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `f0ccddb07c8b21cd7825fd2c4cdf04cff23ec9fc52a92578122036ccf22a8a90` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/roof_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `99546fdc2978d0950a2c61fe94dbd4230bb7825944bb4e4e7ad586839fdc721d` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/roof_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `edc3185b560a71b2b5f5f568710b8674da41becb39ca374f5e8efeca15b5794f` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/roof_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `dda54b6f596d93cd878f037033d9c6b297d657f87959726e0c0b6281d8a7c762` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/roof_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `03a411df7699d11854e20152990cf3a66079eb6791119c6b99311e087ef7bfeb` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/stone_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `41a48f33df01ac5e53a3a194228aa20f8f00daa38e102bb2bf6af2bfadf39b41` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/stone_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `438c1180ad4ffdcb0bea517403264801a2096e0040b0a7db2547aef1a68ac904` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/stone_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `39de2012a998b657af6b20c8f0642d2001d79e2f440cef8986551e129cf2de8b` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/stone_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `3ff4410ef6e5e4bf73c68b827e1f36089968c109460f5bab166c42cd6b9527ce` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/stone_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `a4f26a64837faf62d79fdf4b58bfc8443fb726ee7bfe790d9126f8278a28da1a` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/wood_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `1d6c8a69eec94d89a071f533dc71f99744c8091eb4c6097eb80c04769d964aca` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/wood_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `e03e5caae3ac7e950bb639df83f9983a4e510cab695a9c93049536b98ad1b9f7` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/wood_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `9153152164e5a41cc7f890c6ca88af46ade75fc5e05b240bd2273c049c892f4f` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/wood_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `a55fdc47c1b9f285d72baefbe2ffc8d2997733cd41494a274fa0da817dde3575` | run1/gen-bf5392b1-99e0-4af2-9520-cdf775a55ef6/wood_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `75dd98866f584425c908fbffe243f2175eee5303a54dee4db2b69403173d8112` | run1/pointer.json | 不進 repo | 隔離 output root 的 pointer 狀態檔；hash 留 SHA256SUMS 對帳，真 pointer 未切換 |
| `e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855` | run2-builder.err | 不進 repo | 空 stderr 檔（0 bytes），無證據內容 |
| `5cf54dec66eb2204975eda2f7759dd58a99bd643bfffac15ec798ec01c42cda2` | run2-builder.json | 進 repo | 脫敏副本（原 hash 對帳見脫敏對照節） |
| `a5ffab267748a29922ae65332d2386aeaa3b63bd79a1d7c43e216314af406c92` | run2-verifier.json | 進 repo | 白名單文字證據檔 |
| `e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855` | run2/.fetch-textures.lock | 不進 repo | 空鎖檔（0 bytes），無證據內容 |
| `665069474c3a28d170bbdaf508a8e88c5bfa3fe3823716280038ad2d0c81a198` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/bark_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `0cdd066f34d357fdbf7eb99159e668a6dc346bb7fd093a9e27058eb827d09b9a` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/bark_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `9d1537b3429579436a62890bb7c5050a0172a15ce768787eacde81c5ccefc9cc` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/bark_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `4e7f62508cf77faebfeee15ffb571ff02c45c18d5174aa19fcb8b98506359c5c` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/bark_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `3ed356fe382c62fe4ec5055efb340237d6751514b6028f2896bdd5a5e4ea7b26` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/bark_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `4c15d7d13e804d6d9b3c7095c73546562b45493c181a24adfbc4e628be749796` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/fungal_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `707444f076b0f9813e2fc8e30502543836b867df079c0d5df810cce76fe09974` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/fungal_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `54921a266a65596fcb53fb6d715b4ae91ee3ffe015200913d8cf928b3e3b325c` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/fungal_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `8bb16df97c35cd50de0ad2a290151e3c744e1011006c9f37bc392a52bd1e6e8f` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/ground_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `e6e01ccde2e7cae8818472d34a5870b28dc567650a2f093e8735f61848f95a13` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/ground_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `576b3921bd5e78cf053ca8422193e0f15280ea985988048ed028c3ea4faddba3` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/ground_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `c6f0dad19937ab18c7a6d28f45d2f62e38324c4fa808b2a1cdab85b5e1feb68b` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/ground_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `1aa3948cdcc871e8a55fb3e126ede663c80f2d78870192d2e292137bbd71ed8c` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/ground_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `8646acbb5351d80bdd822fa224b666814e81ccd5f908a664e8b23478947c2a5a` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/lichen_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `0bf455250601d8c580abc6a5a9fb589a5c4862587b939425ffd79771919b43e9` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/lichen_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `707444f076b0f9813e2fc8e30502543836b867df079c0d5df810cce76fe09974` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/lichen_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `98b87d7fecdd7eed958e026ae9ad47e5910cc2a2c5d44c6d47fc0158964bc2d9` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/lichen_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `678dbbdeeca8dd3830d202b1602458b8b0934c1ccd227cb950120991d0a5cdf9` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/lichen_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `0566338cf3e53055f697e3ef94c229d9ab9ec61d34aa0e2a742a8102668944cd` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/manifest.json | 不進 repo | generation manifest 全文不進；其 sha256 已記於 run*-builder.json 與本 SHA256SUMS 對帳 |
| `5f98aa01d43a49cd899299751a978b3e5559a76300198b5dd2d9c68ecc4ad130` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/overcast_sky.hdr | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `df1cc5cb0b68f8dcf0ac600148f75b17de0b9143f26b8d07495666cf100b3261` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/peelmask.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `6b56dbc59a6845896220d25939380e57e634ae24bc2f5fdcf9216e1d99c89ec3` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/plaster_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `8868af1096c3328d14dcea61ba79ff2259e6fc3c4b13277fbb843608f5306fcf` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/plaster_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `e069b1ea4157ef9c700f4aca6820ca047245f822f5059894d93d7500eac2fafc` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/plaster_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `a848f99e84b5b9064a5fe3304dd0c7c2732cb83429bdac7975c50de36c0c45a2` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/plaster_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `fda5c3b65bff128b33ab3ad7b73b7a150282f2b5e905d49e85c80dc0d4c0fe5b` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/plaster_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `19c70fdfda8d5c0c03eb2c9c17ac3432b9ba11ed36d7223eedf32bd24b83a677` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/residue.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `5be8c98b6fb34e5bb6d0c585a8538a9fd385d36b81e37dc0c69376df3472e339` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/road_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `5493ac71b11ba8852fa173d0895db426c4a299077917f589bc50a599d98730f7` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/road_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `de5294d5ae7a420606f73525b0496302f8c2a72355acecea1b73d733b9e1eb76` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/road_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `2fe34aa7cc0f8051782add2fe077b89bf3cbb8b06db3bd1d106241eb8cdc7dba` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/road_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `bbc2e1babade172d3a18e2d2c2173658216d4bdf2a0cef4238d5791ede27449a` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/road_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `41b2c8e7f8120082725923e8262852ce44aee90f568acc6bf08616588e9edebb` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/roof_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `f0ccddb07c8b21cd7825fd2c4cdf04cff23ec9fc52a92578122036ccf22a8a90` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/roof_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `99546fdc2978d0950a2c61fe94dbd4230bb7825944bb4e4e7ad586839fdc721d` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/roof_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `edc3185b560a71b2b5f5f568710b8674da41becb39ca374f5e8efeca15b5794f` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/roof_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `dda54b6f596d93cd878f037033d9c6b297d657f87959726e0c0b6281d8a7c762` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/roof_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `03a411df7699d11854e20152990cf3a66079eb6791119c6b99311e087ef7bfeb` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/stone_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `41a48f33df01ac5e53a3a194228aa20f8f00daa38e102bb2bf6af2bfadf39b41` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/stone_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `438c1180ad4ffdcb0bea517403264801a2096e0040b0a7db2547aef1a68ac904` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/stone_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `39de2012a998b657af6b20c8f0642d2001d79e2f440cef8986551e129cf2de8b` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/stone_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `3ff4410ef6e5e4bf73c68b827e1f36089968c109460f5bab166c42cd6b9527ce` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/stone_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `a4f26a64837faf62d79fdf4b58bfc8443fb726ee7bfe790d9126f8278a28da1a` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/wood_ao.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `1d6c8a69eec94d89a071f533dc71f99744c8091eb4c6097eb80c04769d964aca` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/wood_diff.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `e03e5caae3ac7e950bb639df83f9983a4e510cab695a9c93049536b98ad1b9f7` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/wood_nor.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `9153152164e5a41cc7f890c6ca88af46ade75fc5e05b240bd2273c049c892f4f` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/wood_rough.jpg | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `a55fdc47c1b9f285d72baefbe2ffc8d2997733cd41494a274fa0da817dde3575` | run2/gen-49a073ed-15f4-44a8-908b-469a8ab591a5/wood_smooth.png | 不進 repo | 資產 bytes（generation 產出），零資產 bytes 原則 |
| `6ffaa8386a011ddc201c27f764c5708d051709f459de6ecb572c13a7e48dbdd7` | run2/pointer.json | 不進 repo | 隔離 output root 的 pointer 狀態檔；hash 留 SHA256SUMS 對帳，真 pointer 未切換 |
| `153abcc5797094e1d0b31a65a80f415858ffa4c81db4a98031ba3fa838f5d7c0` | run_negative_tests.py | 進 repo | 白名單文字證據檔 |
| `09bca5df4911253dac4b7726d18dc7cf799982420c4f0f4b7a48f3dd3b89b45e` | strace-fsync.log | 進 repo | 白名單文字證據檔 |
| `416b6c961692d2d39360b4b09e5767c954e34878b68cb80dcb23a0cf5bd9f819` | three-way-diff.json | 進 repo | 白名單文字證據檔 |
| `86f96faa179f6863ed1fde8f66501b84bbfe3a27cceff9916cc1814cbb561a66` | verify_generation.py | 進 repo | 白名單文字證據檔 |

## pixel-check/SHA256SUMS.txt 43 項逐項分類（進 repo 3 / 不進 repo 40）

| sha256 | 路徑 | 進/不進 repo | 理由 |
|---|---|---|---|
| `d948c7578a122fdb592d9fda5de01746a9f567e0f2981bc7f89d3358422d0ad1` | originals/ground_ao.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `24b8aaf4c8547305d80b0e029ec365219ab1b90748d4ca5651bdc9e75bfde5e6` | originals/ground_diff.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `9c3a0200e02ce40edffbbf9f5f623ef08ea9b1b7812b556182ec978f88887151` | originals/ground_nor.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `89d4d50395eb92824a64132c4bc8a5a09009071e0b325ab66dc3104c7a3090ed` | originals/ground_rough.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `35049236b288d4b7be8b4132255c1b293043ff59d25e88737177ab3eabcb98fe` | originals/lichen_ao.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `f2ec7a10c6cb929653278e00dcfb0e7e07aea178136a37eac7478d2b9cdd5e96` | originals/lichen_diff.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `a3510a296030a1e312ef589a872ae416f2d23203a7b7c0c9e3646e8109c6a61c` | originals/lichen_nor.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `13a12b95d951f6fa4407d210fc97244274ff73583b60208eff651f3779c01a2e` | originals/lichen_rough.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `0ba66b4332444c076629206fe0442207224ca3259ef969842910bf5d3495b0e5` | originals/plaster_ao.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `7bb34e3829bac09d9bc7d667998e7d02b19ffda50b8be3452f9edfdfedb3012f` | originals/plaster_diff.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `9d2e4c261211c951fc424fe695483596e821f86b13d1d05485551ef0240d6b67` | originals/plaster_nor.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `595b9cc69e163687c27681f73fae4a34f5f82ecd70a1ce3867fc8026a0db76cb` | originals/plaster_rough.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `ec836c09e0e6616c0e20a0f9e83e9526197771560bb9131132d48302f4852d01` | originals/road_ao.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `4acb993f218c8af7ca79b20a0709e1ac31818a5cad88fd5fc2ef4cadfb9cf89e` | originals/road_diff.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `32a128c921cf0311798ebb6c6a766db900a10419233c87cc52f8d226b2aa4cc0` | originals/road_nor.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `d94a7085a300e9dda0725ca935e03fdb2f9f152c6f443ee02f695b3a64287cd6` | originals/road_rough.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `51ecda5ff50e1d3d43261b2af1fd758d29dcbd102b8595cf19e3f49628c498bc` | originals/stone_ao.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `4c41e62e3c6b0af73b89bd3c9c46c55f3723a36789475d3ff76fe112d89d45e2` | originals/stone_diff.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `e159e429269bc933743ee47051b4081261e6131e994242bf26e05ab0a0df4542` | originals/stone_nor.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `06b19bedb07c6f81acdd8a461e73e7c3d5bfa0afedba8b4e9bda9cb50fb0b1fb` | originals/stone_rough.jpg | 不進 repo | 資產 bytes（上游原檔）；以 downloadSha256 重抓重算，零資產 bytes 原則 |
| `778f092dcf02eddd8b588e6bf8b64d18bfeff0299e9d18401dab431a9b1b481e` | pixel-check-report.json | 進 repo | 脫敏副本（原 hash 對帳見脫敏對照節） |
| `9ae3692cd21cc43e17147fc42d91b814c84fdacae841ea24d3aa58d0e15e3769` | pixel-check-report.md | 進 repo | 白名單 pixel-check 文字檔 |
| `94bd52a24a51298da961df5bc53a1d35b18f3e6bd167172a5293c78f89ac432e` | pixel_check.py | 進 repo | 白名單 pixel-check 文字檔 |
| `8bb16df97c35cd50de0ad2a290151e3c744e1011006c9f37bc392a52bd1e6e8f` | stripped/ground_ao.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `e6e01ccde2e7cae8818472d34a5870b28dc567650a2f093e8735f61848f95a13` | stripped/ground_diff.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `576b3921bd5e78cf053ca8422193e0f15280ea985988048ed028c3ea4faddba3` | stripped/ground_nor.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `c6f0dad19937ab18c7a6d28f45d2f62e38324c4fa808b2a1cdab85b5e1feb68b` | stripped/ground_rough.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `8646acbb5351d80bdd822fa224b666814e81ccd5f908a664e8b23478947c2a5a` | stripped/lichen_ao.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `0bf455250601d8c580abc6a5a9fb589a5c4862587b939425ffd79771919b43e9` | stripped/lichen_diff.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `707444f076b0f9813e2fc8e30502543836b867df079c0d5df810cce76fe09974` | stripped/lichen_nor.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `98b87d7fecdd7eed958e026ae9ad47e5910cc2a2c5d44c6d47fc0158964bc2d9` | stripped/lichen_rough.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `6b56dbc59a6845896220d25939380e57e634ae24bc2f5fdcf9216e1d99c89ec3` | stripped/plaster_ao.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `8868af1096c3328d14dcea61ba79ff2259e6fc3c4b13277fbb843608f5306fcf` | stripped/plaster_diff.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `e069b1ea4157ef9c700f4aca6820ca047245f822f5059894d93d7500eac2fafc` | stripped/plaster_nor.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `a848f99e84b5b9064a5fe3304dd0c7c2732cb83429bdac7975c50de36c0c45a2` | stripped/plaster_rough.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `5be8c98b6fb34e5bb6d0c585a8538a9fd385d36b81e37dc0c69376df3472e339` | stripped/road_ao.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `5493ac71b11ba8852fa173d0895db426c4a299077917f589bc50a599d98730f7` | stripped/road_diff.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `de5294d5ae7a420606f73525b0496302f8c2a72355acecea1b73d733b9e1eb76` | stripped/road_nor.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `2fe34aa7cc0f8051782add2fe077b89bf3cbb8b06db3bd1d106241eb8cdc7dba` | stripped/road_rough.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `03a411df7699d11854e20152990cf3a66079eb6791119c6b99311e087ef7bfeb` | stripped/stone_ao.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `41a48f33df01ac5e53a3a194228aa20f8f00daa38e102bb2bf6af2bfadf39b41` | stripped/stone_diff.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `438c1180ad4ffdcb0bea517403264801a2096e0040b0a7db2547aef1a68ac904` | stripped/stone_nor.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |
| `39de2012a998b657af6b20c8f0642d2001d79e2f440cef8986551e129cf2de8b` | stripped/stone_rough.jpg | 不進 repo | 資產 bytes（strip 產出）；以原檔重 strip 重算，零資產 bytes 原則 |

注：negative-control（v1/v2）、segment-semantics、EVIDENCE-INDEX 後於兩份 SHA256SUMS 產生，不在其內；其 hash 見上方白名單表。兩份 SHA256SUMS 本身進 repo（白名單），供不進 repo 項目對帳。

## ICC 10 檔逐檔表

| 檔 | profile 名稱 | bytes | profile sha256 | dataColorSpace | 影像 mode |
|---|---|---:|---|---|---|
| ground_ao.jpg | sRGB IEC61966-2.1 | 596 | `9068d279c438164b28a6702afbcfd59217e8b6ef88ea4476098abe978ba458fa` | RGB | RGB |
| ground_diff.jpg | sRGB IEC61966-2.1 | 596 | `9068d279c438164b28a6702afbcfd59217e8b6ef88ea4476098abe978ba458fa` | RGB | RGB |
| ground_nor.jpg | sRGB IEC61966-2.1 | 596 | `9068d279c438164b28a6702afbcfd59217e8b6ef88ea4476098abe978ba458fa` | RGB | RGB |
| ground_rough.jpg（Greyscale D50，單獨標） | Greyscale D50 | 348 | `7f7b55555dc6f3166712c64a3e39a3d854cd24e097f071041ae817df79b3eb25` | GRAY | L |
| lichen_ao.jpg | sRGB IEC61966-2.1 | 596 | `46a2c3a57f538bfb6e5f0c7a9f99a25d97173e6f2ed929f9d61d023f69f14a56` | RGB | RGB |
| lichen_diff.jpg | sRGB IEC61966-2.1 | 596 | `46a2c3a57f538bfb6e5f0c7a9f99a25d97173e6f2ed929f9d61d023f69f14a56` | RGB | RGB |
| lichen_nor.jpg | sRGB IEC61966-2.1 | 596 | `46a2c3a57f538bfb6e5f0c7a9f99a25d97173e6f2ed929f9d61d023f69f14a56` | RGB | RGB |
| lichen_rough.jpg | sRGB IEC61966-2.1 | 596 | `46a2c3a57f538bfb6e5f0c7a9f99a25d97173e6f2ed929f9d61d023f69f14a56` | RGB | RGB |
| plaster_diff.jpg | sRGB IEC61966-2.1 | 596 | `57c350def1ec0054e2d43513051359fdf58fd72e3248b137edd68c8c343fd25e` | RGB | RGB |
| plaster_nor.jpg | sRGB IEC61966-2.1 | 596 | `57c350def1ec0054e2d43513051359fdf58fd72e3248b137edd68c8c343fd25e` | RGB | RGB |

其餘 10 檔 ICC absent。逐檔 header/tag/與 mode 關係全欄位見 segment-semantics.json；ao/nor/rough 等非顏色資料帶 sRGB ICC 屬上游標記原樣。

## 檔案 → 格映射表

| 檔案 | 對應格/用途 | 重算性 |
|---|---|---|
| evidence-report.md | 0.12 逐格表（107 格：92 pass 自報 + 15 inconclusive） | 僅對帳（判定自報） |
| checklist-b0639af.md | 凍結清單正本副本（blob b0639af 釘選） | 可重算 git blob sha1 對帳 |
| INTERFACE.md | 隔離邊界/介面定義（0.14 等） | 僅對帳 |
| fetch_textures_v2.py | builder staging（多數 builder 格） | 可獨立重算（需 --output-root 隔離目錄；下載重抓或自備 fixture） |
| verify_generation.py | verifier（9.x、4.x、5.5、8.9、10.x、11.x inconclusive 標記） | 可獨立重算（唯讀，指向隔離 generation） |
| run_negative_tests.py + negtests/results.json + negtests-stdout.txt | 負測 32 pass（多格負測證據） | 重跑需自備資產 fixture（原 harness 讀本機樣板資產目錄，見腳本表）；results 本身僅對帳 |
| extra_checks.py + extra-checks.json | 3.15、3.4/3.21、3.22、6.3 | 重跑需 fixture-tex 資產（不進 repo）；json 僅對帳 |
| run1/run2-builder.json、run1/run2-verifier.json、run1-verifier-prestrip-8.9fail.json | 8.1/8.5/8.9/9.2 兩跑與首跑 fail | 僅對帳（gen 資產 bytes 不進 repo） |
| baseline-rerun.json、negtests/baseline-manifest.json | 基線（5.x、8.2） | 可對帳/作 builder 輸入重算 |
| asset-manifest.txt.repo | repo manifest txt 副本（blob 730dc82；7.3） | 僅對帳 |
| three-way-diff.json | 7.1–7.4 三方逐檔表 | 僅對帳（repo/舊/gen 資產 bytes 不全在 repo） |
| strace-fsync.log | 3.3 fsync 順序 | 僅對帳（原始 strace 輸出） |
| fetch_textures.py.orig | 原 builder 入口副本（blob 5be0dab） | 僅對帳；勿執行（見腳本表） |
| SHA256SUMS.txt、pixel-check/SHA256SUMS.txt | 全量 hash 對帳（含不進 repo 項目） | 子集可驗（見指令）；全量需本地資產 |
| pixel-check/pixel_check.py + pixel-check-report.md/.json | 8.9 strip 像素等價（id1788 後新增） | 可獨立重算（downloadSha256 重抓+實跑；寫入副作用見腳本表） |
| pixel-check/segment-semantics.md/.json | APP1/APP2/APP13 分類語意層逐檔 | 可獨立重算（重抓原檔後解析；原檔 hash 已釘） |
| pixel-check/negative-control.md/.json、negative-control-v2.md/.json | 比對器負對照（抓 1 像素 diff） | v2 可依其說明重跑（fixture 本地自建） |
| EVIDENCE-INDEX.md | 本索引 | — |

## 逐格可獨立重算 vs 僅對帳（誠實標記）

A=可獨立重算（腳本/清單/baseline 在 repo；凡需下載者以 downloadUrl+downloadSha256 重抓為前提，凡需資產 fixture 者須自備 fixture——fixture 資產 bytes 不進 repo，此限制不因標 A 消失）；B=僅對帳（關鍵資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致與 SHA256SUMS）；C=inconclusive 不解套。92 pass 仍為 builder 自報，A/B 只描述重算路徑存在與否，不代表已由他人重算通過。

| 格 | 判定（自報） | 重算性 |
|---|---|---|
| 0.1 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 0.2 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 0.3 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 0.4 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 0.5 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 0.6 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 0.7 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 0.8 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 0.9 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 0.10 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 0.11 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 0.12 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 0.13 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 0.14 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 1.1 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 1.2 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 1.3 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 1.4 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 1.5 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 1.6 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 1.7 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 1.8 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 1.9 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 1.10 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 2.1 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 2.2 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 2.3 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 2.4 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.1 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.2 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.3 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 3.4 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 3.5 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.6 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.7 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.8 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.9 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.10 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.11 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.12 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.13 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.14 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.15 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 3.16 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.17 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.18 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.19 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.20 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 3.21 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 3.22 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 4.1 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 4.2 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 4.3 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 4.4 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 4.5 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 4.6 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 4.7 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 5.1 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 5.2 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 5.3 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 5.4 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 5.5 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 5.6 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 6.1 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 6.2 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 6.3 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 6.4 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 6.5 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 6.6 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 6.7 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 6.8 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 6.9 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 6.10 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 7.1 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 7.2 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 7.3 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 7.4 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 8.1 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 8.2 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 8.3 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 8.4 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 8.5 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 8.6 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 8.7 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 8.8 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 8.9 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 9.1 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 9.2 | pass | B 僅對帳（資產/gen/fixture bytes 不進 repo，只能核 json/hash 內部一致） |
| 9.3 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 9.4 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 9.5 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 9.6 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 9.7 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 9.8 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 10.1 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 10.2 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 10.3 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 10.4 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 10.5 | pass | A 可獨立重算（腳本+清單+baseline 在 repo；需下載者依 downloadUrl/downloadSha256 重抓、需 fixture 者須自備資產 fixture，見下注） |
| 10.6 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 11.1 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 11.2 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 11.3 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 11.4 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 11.5 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 11.6 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |
| 11.7 | inconclusive | C inconclusive（不解套，僅對帳其原因欄） |

合計：A 72 格、B 20 格、C 15 格（共 107）。三類互斥、每格恰屬一類（定義見本節首段）：A+B=92 恰為 evidence-report.md 的 pass 格數（builder 自報），C=15 恰為 inconclusive 格數，A+B+C=107 恰為逐格表總格數（92 pass + 15 inconclusive）；107 大於 92 是因分母含 inconclusive 格，非重疊多算。像素格（8.9 strip 等價部分）另有 pixel-check 重算路徑，見上。

## 腳本預設輸出路徑與寫入副作用（查原碼）

| 腳本 | 預設/必要路徑 | 寫入副作用 | 警告 |
|---|---|---|---|
| fetch_textures_v2.py | 無預設輸出；--output-root 與 --checklist 必填，--baseline-manifest 或 --init-no-baseline 二選一 | 只寫 --output-root 內：鎖檔、gen-<uuid>/（46 檔+manifest）、pointer.json（temp+rename）；持鎖清 stale pointer temp、寬限後刪孤兒 generation。manifest 內 Assets/Resources/tex/<name> 只是 file 欄位字串標籤，不是寫入路徑 | env FETCH_TEX_DOWNLOAD_FIXTURE_DIR 改讀本地 fixture、FETCH_TEX_KILL_AFTER 測試 kill、FETCH_TEX_PLATFORM mock 平台；Windows 直接 raise |
| verify_generation.py | --output-root、--builder-source 必填；--checklist 可選 | 唯讀：只開檔讀取，結果寫 stdout JSON；不寫任何檔案 | Windows 格 11.2–11.7 恆 inconclusive（POSIX scope） |
| run_negative_tests.py | 預設讀本機家目錄下樣板專案的資產目錄（Assets/Resources/tex，唯讀複製出）與 evidence-v3 baseline；builder/verifier/checklist 取腳本同目錄 | 寫腳本同目錄 negtests/（含 results.json、baseline 副本、fixture 與各 test root；fresh_dir 會先 rmtree 同名舊目錄）；部分測試用系統 temp 目錄；子程序跑 builder/verifier 於隔離 root | **指向 Assets/**（唯讀來源）；重跑前確認 negtests/ 可刪、資產 fixture 來源存在，否則 inconclusive |
| extra_checks.py | 無參數；以目前工作目錄為證據目錄（cwd 相對路徑，含 fixture-tex/、checklist、baseline） | 在 cwd 建/刪 extra-symlink-root、extra-grace-root、extra-hashseed-* 目錄與 symlink alias，寫 extra-checks.json 於 cwd | 必須在證據目錄副本內跑；勿在 repo 工作樹根目錄跑 |
| pixel-check/pixel_check.py | 無參數；路徑由腳本位置推導（同目錄 pixel-check/、上層 run1/gen-*/manifest.json） | **會寫檔**：重抓 20 檔覆寫 pixel-check/originals/、寫 stripped/、覆寫 pixel-check-report.json；需網路 | id1788 後新增證據；實跑前先備份 report，勿在唯讀證據副本上直接跑 |
| fetch_textures.py.orig | 無參數；寫入路徑寫死為本機家目錄下樣板專案（Assets/Resources/tex 與 evidence-v3/asset-manifest.json） | **直接覆寫真資產目錄**紋理檔與 manifest | **指向 Assets/ 且會覆寫——僅作釘選副本對帳，禁止執行** |

## 脫敏對照（裁定 (iii)：脫敏副本＋新 hash 全碼重釘）

佔位符固定為 `<HOME_USER>`；pattern 類別：home 目錄使用者名段（絕對路徑中家目錄後的單一 path segment），本文不寫該段字面值、不複製路徑原文。只換該段（「替換範圍外 byte 不變」為 builder 自證，見下可核性分工）。

**撤銷舊條件（寫死）**：「副本還原佔位符後 hash 等於原 hash」**不再列為 reviewer 已核條件**，也不得讀成 reviewer 可核——還原需要原段字面值，知道該值即未脫敏。改以下列可核版為準。

**可核性分工（寫死）**：

- **builder 自證**（原檔不在 repo，reviewer 無從以 repo 內容重算，逐欄標明）：原檔 byte 長度、原檔 sha256（全碼）、原檔座標範圍、「替換範圍外 byte 不變」、佔位符在原檔零出現（見下 builder 自證附註；非 pass 前置條件、不得列 reviewer 已核）。
- **reviewer 已核範圍僅四項**：(1) 副本 byte 長度、(2) 副本 sha256（全碼）、(3) 副本申報範圍內 byte 恰等佔位符、(4) 長度差算術（每處帶號長度差與總和對帳）。除此四項外，下表任何欄位不得讀成 reviewer 已核；佔位符起點集合相等另以可重跑檢查呈現（見下），不擴大此四項宣稱。

**座標慣例（寫死）**：所有 byte 範圍皆 0-based 半開區間 `[start,end)`，長度 = `end-start`。前置檢查（逐檔逐處核過）：原檔範圍與副本範圍各自依 start 遞增排序、互不重疊、且落在各自檔長之內；申報處數 = 替換處數；每處副本範圍長度恰等佔位符 byte 長度（11，見下）；每處帶號長度差 = 副本範圍長度 − 原檔範圍長度；各處長度差總和 = 副本長度 − 原檔長度。

| 檔案 | 處數 | 原檔長度（builder 自證） | 副本長度（reviewer 已核範圍） | 逐處範圍：原檔範圍（builder 自證）→ 副本範圍 | 每處帶號長度差 | 總和 = 副本長度 − 原檔長度 | 原檔 sha256 全碼（builder 自證） | 副本 sha256 全碼（reviewer 已核範圍） |
|---|---:|---:|---:|---|---:|---:|---|---|
| run1-builder.json | 1 | 3149 | 3155 | [171,176) → [171,182) | 11−5=+6 | +6 = 3155−3149 | `5cff51097c82894741e3a35a968dec3d5256e7462093ec9d39c9b538d08aa273` | `620c04ac093efebc7fd895119f0dc0447e796b2771916d01c3e14edd3832c5ad` |
| run2-builder.json | 1 | 3149 | 3155 | [171,176) → [171,182) | 11−5=+6 | +6 = 3155−3149 | `68c044ba7c2c8130c657a2fab246f7eb9bb58d28e7d628c2292718d8d49690f4` | `5cf54dec66eb2204975eda2f7759dd58a99bd643bfffac15ec798ec01c42cda2` |
| negtests-stdout.txt | 1 | 2630 | 2636 | [2559,2564) → [2559,2570) | 11−5=+6 | +6 = 2636−2630 | `8962162c7391e138d49e6733ac99c2addcc64d932fb882c3a149001df8b7589c` | `29460272b3ed0c1156c7e8d058fe4ffa0412e73efe7d2b7c6c874afa51e30f4d` |
| negtests/results.json | 8 | 21470 | 21518 | [30,35) → [30,41)；[143,148) → [149,160)；[237,242) → [249,260)；[3568,3573) → [3586,3597)；[4157,4162) → [4181,4192)；[14578,14583) → [14608,14619)；[15592,15597) → [15628,15639)；[21398,21403) → [21440,21451) | 每處 11−5=+6（共 8 處） | +48 = 21518−21470 | `b6c6243ba2fc5e007c194920324cc1b5c2d0748209c2abbd4739a039ad683013` | `93c768a128eeb1f32cc22e77e68e39f3307e4b5f7bf54d8ec55ea41281573f07` |
| pixel-check/pixel-check-report.json | 1 | 91474 | 91480 | [109,114) → [109,120) | 11−5=+6 | +6 = 91480−91474 | `f0a9aeab85b1eaa86631cb49c4f64e92538ddb280b2f8edd12c6aa2a52e9155b` | `778f092dcf02eddd8b588e6bf8b64d18bfeff0299e9d18401dab431a9b1b481e` |

#### 佔位符三件（寫死）

1. **字面值**：`<HOME_USER>`，純 ASCII，byte 長度 11，hex `3c484f4d455f555345523e`。
2. **無 border**：佔位符 byte 序列的真前綴與真後綴逐 k=1..10 全不等（下表逐列；亦可由下方可重跑檢查輸出複核）。無 border 保證佔位符的任兩次出現不可能部分重疊，起點掃描不會因重疊漏計/重計。

   | k | 真前綴（前 k bytes） | 真後綴（後 k bytes） | 相等？ |
   |---:|---|---|---|
   | 1 | `<` | `>` | 否 |
   | 2 | `<H` | `R>` | 否 |
   | 3 | `<HO` | `ER>` | 否 |
   | 4 | `<HOM` | `SER>` | 否 |
   | 5 | `<HOME` | `USER>` | 否 |
   | 6 | `<HOME_` | `_USER>` | 否 |
   | 7 | `<HOME_U` | `E_USER>` | 否 |
   | 8 | `<HOME_US` | `ME_USER>` | 否 |
   | 9 | `<HOME_USE` | `OME_USER>` | 否 |
   | 10 | `<HOME_USER` | `HOME_USER>` | 否 |

3. **所有起始位置掃描起點集合 = 申報副本範圍起點集合（集合相等）**：掃描定義為對副本每個起始位置 i（0 ≤ i ≤ 副本長度−11，步進 1，允許重疊候選）逐一比對 11 bytes 是否恰等佔位符，收集全部命中起點。逐檔結果（掃描起點集合 vs 申報副本範圍起點集合）：

   | 檔案 | 掃描起點集合 | 申報副本範圍起點集合 | 集合相等？ |
   |---|---|---|---|
   | run1-builder.json | {171} | {171} | 是 |
   | run2-builder.json | {171} | {171} | 是 |
   | negtests-stdout.txt | {2559} | {2559} | 是 |
   | negtests/results.json | {30, 149, 249, 3586, 4181, 14608, 15628, 21440} | {30, 149, 249, 3586, 4181, 14608, 15628, 21440} | 是 |
   | pixel-check/pixel-check-report.json | {109} | {109} | 是 |

   即副本中佔位符的每一次出現都恰在申報替換範圍、無範圍外多餘出現，申報範圍也無一處不是佔位符（配合前置檢查：每處副本範圍長度恰等 11）。

**builder 自證附註（非 pass 前置條件、不得列 reviewer 已核）**：佔位符 `<HOME_USER>` 在 5 檔原檔中以所有起始位置掃描（同上定義）零出現（逐檔命中起點集合皆為空集 {}）。原檔不在 repo，此項只能 builder 自證；其作用是保證副本中掃到的每處佔位符必來自替換、非原檔既有文字。

**可重跑檢查（在證據目錄根執行；只讀副本，不需原段字面值）**：

```bash
python3 - <<'EOF'
import pathlib
ph = b"<HOME_USER>"
assert len(ph) == 11 and ph.hex() == "3c484f4d455f555345523e"
for k in range(1, len(ph)):
    print("border k", k, ph[:k], ph[-k:], "equal" if ph[:k] == ph[-k:] else "not-equal")
    assert ph[:k] != ph[-k:]
declared = {
    "run1-builder.json": [171],
    "run2-builder.json": [171],
    "negtests-stdout.txt": [2559],
    "negtests/results.json": [30, 149, 249, 3586, 4181, 14608, 15628, 21440],
    "pixel-check/pixel-check-report.json": [109],
}
for rel, starts in declared.items():
    data = pathlib.Path(rel).read_bytes()
    found = [i for i in range(len(data) - len(ph) + 1) if data[i:i + len(ph)] == ph]
    print(rel, "scan starts", found, "declared starts", starts, "set-equal", set(found) == set(starts))
    assert set(found) == set(starts) and len(found) == len(starts)
print("placeholder checks OK")
EOF
```

宣稱降級：repo 內是脫敏副本、原釘版檔不在 repo；凡只靠絕對路徑出處成立的格維持 inconclusive，不因副本進 repo 轉 pass；其餘欄位照副本核。原檔完整性只能靠上表原 hash 對帳，不得宣稱 repo 內可重算原檔。

## 其他改動檔對照（SHA256SUMS 項更新 / 負對照口徑修訂）

| 檔案 | 改動 | 原 hash（全碼） | 新 hash（全碼） |
|---|---|---|---|
| SHA256SUMS.txt | 其中 4 項（run1-builder.json、run2-builder.json、negtests-stdout.txt、negtests/results.json）更新為脫敏副本 hash，其餘項不動 | `fce69996b2651603f6c6466e16928cc5edb71688d1a8db3c3969d8566b2a3685` | `7b171c7d6ec0af265327cbdaf4f9af3fce7612f4aa508d6b55272cbbc8b29b0f` |
| pixel-check/SHA256SUMS.txt | 其中 1 項（pixel-check-report.json）更新為脫敏副本 hash，其餘項不動 | `f5d4dbfb50a052cd8e34b7ba62b634dd88ef5ba5f9abfdc0e4b516bd07fdd8df` | `721680d78e67e826fbfa2e4295612337a4cecfeea38d53afa1fc6bdadd1e1478` |
| pixel-check/negative-control-v2.md | 口徑降格（只證比對核心偵測得到 1 element 變更）＋補抽取行號/片段 hash/逐字 diff 為零/stub 清單/maxAbsDiff 解釋＋補跑原始輸出 | `5ae98441c396c5552b0ed0c4ac0dd1f022eadb16fbbfc6dac4d49ee70d98b846` | `6190acb3cbd12a0c429c042ed083e97cc6f6986e4e23e7a7f9c6ef8086af4d35` |
| pixel-check/negative-control-v2.json | 同上（purpose/claimScope/extraction/environment/maxAbsDiffExplanation 欄位＋補跑 rawStdout） | `cc78a28cc1b54513015c73166aa9258917294ebea65f920687c90b56221ccc90` | `7149ebe75e25ac1a4c365b4e36d7600219de7c8430b6b3f645d9d4cee92b6ec2` |

## 掃描結果（白名單 33 檔；home 使用者名段 pattern 類別，不寫字面值）

推前對全部 33 檔掃同一 pattern（home 目錄使用者名段）：脫敏前命中 5 檔共 12 處（builder.json 兩檔各 1 處，另 negtests-stdout.txt 1 處、negtests/results.json 8 處、pixel-check/pixel-check-report.json 1 處；新產 segment-semantics.*、negative-control-v2.* 皆 0 處），已全數依 (iii) 脫敏，不只清 builder.json。脫敏後 33 檔再掃全為 0 處。逐檔處數（含 0）：

| 檔案 | 脫敏前處數 | 脫敏後處數 |
|---|---:|---:|
| INTERFACE.md | 0 | 0 |
| asset-manifest.txt.repo | 0 | 0 |
| baseline-rerun.json | 0 | 0 |
| checklist-b0639af.md | 0 | 0 |
| evidence-report.md | 0 | 0 |
| extra-checks.json | 0 | 0 |
| extra_checks.py | 0 | 0 |
| fetch_textures.py.orig | 0 | 0 |
| fetch_textures_v2.py | 0 | 0 |
| negtests-stdout.txt | 1 | 0 |
| negtests/baseline-manifest.json | 0 | 0 |
| negtests/results.json | 8 | 0 |
| run1-builder.json | 1 | 0 |
| run1-verifier.json | 0 | 0 |
| run1-verifier-prestrip-8.9fail.json | 0 | 0 |
| run2-builder.json | 1 | 0 |
| run2-verifier.json | 0 | 0 |
| run_negative_tests.py | 0 | 0 |
| strace-fsync.log | 0 | 0 |
| three-way-diff.json | 0 | 0 |
| verify_generation.py | 0 | 0 |
| SHA256SUMS.txt | 0 | 0 |
| pixel-check/pixel-check-report.json | 1 | 0 |
| pixel-check/pixel-check-report.md | 0 | 0 |
| pixel-check/pixel_check.py | 0 | 0 |
| pixel-check/negative-control.json | 0 | 0 |
| pixel-check/negative-control.md | 0 | 0 |
| pixel-check/negative-control-v2.json | 0 | 0 |
| pixel-check/negative-control-v2.md | 0 | 0 |
| pixel-check/segment-semantics.json | 0 | 0 |
| pixel-check/segment-semantics.md | 0 | 0 |
| pixel-check/SHA256SUMS.txt | 0 | 0 |
| EVIDENCE-INDEX.md | 0 | 0 |

- 家目錄相對路徑（tilde 開頭）另見於 `INTERFACE.md`、`evidence-report.md`（隔離目錄描述）、`fetch_textures.py.orig` 與 `run_negative_tests.py`（樣板專案路徑常數，後者另有系統 temp 路徑字面值）；同屬路徑記錄/常數，非憑證，未改動（不含 home 使用者名段）。
- 憑證字樣良性清單：`fetch_textures_v2.py` 的標準函式庫模組名與其隨機後綴函數名（secrets 模組、token_hex 函數，用於 pointer temp 不可預測後綴）；`verify_generation.py` 的標準函式庫模組名（tokenize，用於編碼偵測）。未發現密碼/金鑰/授權標頭等實際憑證值。

## 未證事項（彙總）

- Unity import 後像素/顏色、呈現等價、色彩管理消費者外觀：未證。
- 15 格 inconclusive：未解套（見上）。92 pass：builder 自報，未獨立簽核。
- Windows 實機（11.x）、commit ancestor/腳本 blob 釘選（0.2/0.7/0.9/9.4）、清理/verifier 併發負測（3.21/10.6）、promote 方向與視覺 QA（1.3/1.4）：未證/待裁決。
- 其他解碼器（Pillow/libjpeg 以外）逐像素一致性：未證。
