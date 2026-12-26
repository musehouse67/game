# 負對照 v2（比對核心偵測得到 1 element 變更；口徑降格）

## 口徑（圓桌 id1817–1820 裁定，寫死）
本檔只宣稱：**比對核心偵測得到 1 element 變更**。不得擴大解讀：抽出區塊以外的下載、strip、寫檔、manifest
處理都不在本負對照範圍內。

## 為何不能 import / 不能直接跑 CLI
`pixel_check.py`（sha256 `94bd52a24a51298da961df5bc53a1d35b18f3e6bd167172a5293c78f89ac432e`，跑前跑後不變）沒有
`__main__` guard、也沒有獨立比對函數：module 頂層就讀 run1 manifest、
重抓 20 檔上游、覆寫 `pixel-check/originals/`、`stripped/` 與
`pixel-check-report.json`。import 它等於整條流程重跑（網路+寫檔）；
其 CLI 亦無 fixture 參數（路徑寫死 manifest/run1），無法直接對 fixture
跑。故不改原腳本，改用 subprocess harness 逐字抽出比對區塊 exec。

## 抽取範圍與逐字證明
- `def sha`：pixel_check.py 第 18 行，sha256 `3ea48342e54325e20d98aef3ce7225e40b2df469f377f640bdf4778efae31c21`
- 解碼三行：pixel_check.py 第 254–256 行，sha256 `2e3d66fe65b9251f8f9950d021e9de049dd31f0e6d106fc624fed163e4e78445`
- 比對區塊 `entry["pixels"] = {...}`：pixel_check.py 第 257–268 行，sha256 `930ee27d483c3e9aa9fb53b231bb8b4a81009b888f5d954970ff07d8e688ab62`
- 三片段串接 sha256 `7fcacfa1c406a95f13d684dc3689bf040011568011bfc7e6a769a9d8628ebf64`
- 逐字 diff 為零：harness 重新切同一行號範圍與抽出片段做 unified diff，
  三片段 diff 行數皆 0（見原始輸出 EXTRACTION_PROOF）；重核者可自行切
  第 18、254–256、257–268 行比對上列 sha256。解碼/比對片段放在 harness
  wrapper 函數內執行，原縮排 byte-for-byte 保留。
- stub/注入變數全清單：globals `hashlib`、`io`（stdlib import）、`np`
  （numpy）、`Image`（PIL.Image）；每對注入 `data=<fixture bytes>`、
  `stripped=<fixture bytes>`（參數名同原碼）、`entry={}`（harness 在比對
  區塊前新建的空 dict）；wrapper `def run_pair(data, stripped):` 為
  harness 專有；`sha` 由抽出的第 18 行定義；無其他 stub。
  harness 內沒有另寫平行比對式。

## Fixture（零資產 bytes 進 repo）
- 無損 PNG 對：64x64 RGB、seed 20261227（numpy
  `default_rng(seed).integers(0,256,(64,64,3),dtype=uint8)`）；mutated 版僅改
  1 個 channel element（pixel [0,0] ch0：99 → 156，delta 57）。
  base sha256 `396520ea65be67956f7f1f6744e89e8ef3a39ed2a705a6702db61bf6d51916b5`，
  mutated sha256 `01b694fad9572fde2e5698feee958b03a27ca42cf8ad566287308639891de07d`。
- JPEG 資產衍生對（補充，非 1-element 宣稱依據）：`stripped/ground_ao.jpg`
  （sha256 `8bb16df97c35cd50de0ad2a290151e3c744e1011006c9f37bc392a52bd1e6e8f`）
  解碼改 1 pixel（[0,0] ch0：246 → 9）後 JPEG q95 重編碼；
  重編碼會擴散差異，differingElements>1 為預期。
- fixture 只存在本地隔離目錄/記憶體，不進 repo；本檔只記 hash。
- harness sha256 `e96a8847fa608018400062aaaa1e343c95760780de7afcd5489cc563efe73b9a`；環境 Python 3.12.3 / Pillow 10.2.0 /
  numpy 1.26.4；未改對照與改版在同一 process、同一抽出區塊執行。

## 結果（預期 fail = 抓到 diff）
- identical control（PNG）：arrayEqual=true、maxAbsDiff=0、differingElements=0。
- mutated PNG（1 element）：arrayEqual=false、differingElements=1、maxAbsDiff=57 → DIFFERS，detected=true。
- identical control（JPEG）：0/0；mutated JPEG（補充）：arrayEqual=false、maxAbsDiff=104、differingElements=2460430 → DIFFERS。
- maxAbsDiff 與先前 Pillow 版（v1）數值不同原因：v1 記憶體陣列改
  246→9，故 maxAbsDiff=237、differingElements=1；v2 PNG 改 99→156，
  故 maxAbsDiff=57（=|156−99|）、differingElements=1；v2 JPEG 補充對
  pre-encode 246→9 後經 q95 重編碼+解碼擴散，maxAbsDiff=104。
  差異來自改值量與 JPEG 重編碼，非比對式不同。
- 結論（降格口徑）：比對核心偵測得到 1 element 變更（exit code 0）。
  全欄位見 negative-control-v2.json。

## 原始輸出（subprocess stdout verbatim）
```text
EXTRACTION_PROOF_BEGIN
defSha: pixel_check.py lines 18-18 sha256=3ea48342e54325e20d98aef3ce7225e40b2df469f377f640bdf4778efae31c21 verbatimDiffLines=0
decode: pixel_check.py lines 254-256 sha256=2e3d66fe65b9251f8f9950d021e9de049dd31f0e6d106fc624fed163e4e78445 verbatimDiffLines=0
comparator: pixel_check.py lines 257-268 sha256=930ee27d483c3e9aa9fb53b231bb8b4a81009b888f5d954970ff07d8e688ab62 verbatimDiffLines=0
combinedExtractedSha256=7fcacfa1c406a95f13d684dc3689bf040011568011bfc7e6a769a9d8628ebf64
pixelCheckPySha256=94bd52a24a51298da961df5bc53a1d35b18f3e6bd167172a5293c78f89ac432e
STUBS_AND_INJECTED_BEGIN
globals: hashlib, io (stdlib imports); np (numpy); Image (PIL.Image)
injected per pair: data=<fixture bytes>, stripped=<fixture bytes> (parameter names as in original), entry={} (fresh dict created by harness immediately before comparator block)
wrapper: def run_pair(data, stripped): (harness-only); sha defined by extracted line 18; no other stubs
STUBS_AND_INJECTED_END
EXTRACTED_COMPARATOR_BLOCK_BEGIN
    entry["pixels"] = {
        "decoder": f"Pillow {Image.__version__ if hasattr(Image,'__version__') else ''}".strip(),
        "before": {"size": list(im_a.size), "mode": im_a.mode,
                   "arrayShape": list(a.shape), "arraySha256": sha(a.tobytes())},
        "after": {"size": list(im_b.size), "mode": im_b.mode,
                  "arrayShape": list(b.shape), "arraySha256": sha(b.tobytes())},
        "sizeEqual": im_a.size == im_b.size, "modeEqual": im_a.mode == im_b.mode,
        "arrayEqual": bool(a.shape == b.shape and np.array_equal(a, b)),
        "maxAbsDiff": int(np.abs(a.astype(np.int32) - b.astype(np.int32)).max())
                      if a.shape == b.shape else None,
        "differingElements": int(np.count_nonzero(a != b)) if a.shape == b.shape else None,
    }
EXTRACTED_COMPARATOR_BLOCK_END
FIXTURE basePngSha256=396520ea65be67956f7f1f6744e89e8ef3a39ed2a705a6702db61bf6d51916b5 mutatedPngSha256=01b694fad9572fde2e5698feee958b03a27ca42cf8ad566287308639891de07d mutation=pixel[0,0] channel0 99->156 delta=57
FIXTURE jpegSourceSha256=8bb16df97c35cd50de0ad2a290151e3c744e1011006c9f37bc392a52bd1e6e8f mutatedJpegSha256=034671fcd8705ead10049724a9b7c4e17a5c409d3ce9676de2683e6a49c992eb preEncodeMutation=pixel[0,0] channel0 246->9 jpegQuality=95
ENV python=3.12.3 Pillow=10.2.0 numpy=1.26.4 sameProcess=true sameExtractedBlock=true
identical-control (lossless PNG, same file pair): arrayEqual=True maxAbsDiff=0 differingElements=0 sizeEqual=True modeEqual=True verdict=pixel-identical
mutated-1-element (lossless PNG, exactly 1 channel element changed): arrayEqual=False maxAbsDiff=57 differingElements=1 sizeEqual=True modeEqual=True verdict=DIFFERS (expected fail for mutated fixture)
identical-control-jpeg (stripped ground_ao vs itself): arrayEqual=True maxAbsDiff=0 differingElements=0 sizeEqual=True modeEqual=True verdict=pixel-identical
mutated-jpeg (stripped ground_ao, 1 pixel changed pre-encode, JPEG re-encode q95): arrayEqual=False maxAbsDiff=104 differingElements=2460430 sizeEqual=True modeEqual=True verdict=DIFFERS (expected fail for mutated fixture)
RESULT_JSON_BEGIN
[
  {
    "label": "identical-control (lossless PNG, same file pair)",
    "pixels": {
      "decoder": "Pillow 10.2.0",
      "before": {
        "size": [
          64,
          64
        ],
        "mode": "RGB",
        "arrayShape": [
          64,
          64,
          3
        ],
        "arraySha256": "6cd9608ccae3e7403f98e0422599d0c1dddf49a88fca3a520c44cd2556b68d25"
      },
      "after": {
        "size": [
          64,
          64
        ],
        "mode": "RGB",
        "arrayShape": [
          64,
          64,
          3
        ],
        "arraySha256": "6cd9608ccae3e7403f98e0422599d0c1dddf49a88fca3a520c44cd2556b68d25"
      },
      "sizeEqual": true,
      "modeEqual": true,
      "arrayEqual": true,
      "maxAbsDiff": 0,
      "differingElements": 0
    },
    "verdict": "pixel-identical"
  },
  {
    "label": "mutated-1-element (lossless PNG, exactly 1 channel element changed)",
    "pixels": {
      "decoder": "Pillow 10.2.0",
      "before": {
        "size": [
          64,
          64
        ],
        "mode": "RGB",
        "arrayShape": [
          64,
          64,
          3
        ],
        "arraySha256": "6cd9608ccae3e7403f98e0422599d0c1dddf49a88fca3a520c44cd2556b68d25"
      },
      "after": {
        "size": [
          64,
          64
        ],
        "mode": "RGB",
        "arrayShape": [
          64,
          64,
          3
        ],
        "arraySha256": "9386bb29d5d9a1e8dad59a12d21ecf2d4a011425fbabed5ffc6c5df0a5dd14a6"
      },
      "sizeEqual": true,
      "modeEqual": true,
      "arrayEqual": false,
      "maxAbsDiff": 57,
      "differingElements": 1
    },
    "verdict": "DIFFERS (expected fail for mutated fixture)"
  },
  {
    "label": "identical-control-jpeg (stripped ground_ao vs itself)",
    "pixels": {
      "decoder": "Pillow 10.2.0",
      "before": {
        "size": [
          1024,
          1024
        ],
        "mode": "RGB",
        "arrayShape": [
          1024,
          1024,
          3
        ],
        "arraySha256": "f3bacf825aa7aa48d9a631f99d38d547818cce5aa429f735c60dd27184275193"
      },
      "after": {
        "size": [
          1024,
          1024
        ],
        "mode": "RGB",
        "arrayShape": [
          1024,
          1024,
          3
        ],
        "arraySha256": "f3bacf825aa7aa48d9a631f99d38d547818cce5aa429f735c60dd27184275193"
      },
      "sizeEqual": true,
      "modeEqual": true,
      "arrayEqual": true,
      "maxAbsDiff": 0,
      "differingElements": 0
    },
    "verdict": "pixel-identical"
  },
  {
    "label": "mutated-jpeg (stripped ground_ao, 1 pixel changed pre-encode, JPEG re-encode q95)",
    "pixels": {
      "decoder": "Pillow 10.2.0",
      "before": {
        "size": [
          1024,
          1024
        ],
        "mode": "RGB",
        "arrayShape": [
          1024,
          1024,
          3
        ],
        "arraySha256": "f3bacf825aa7aa48d9a631f99d38d547818cce5aa429f735c60dd27184275193"
      },
      "after": {
        "size": [
          1024,
          1024
        ],
        "mode": "RGB",
        "arrayShape": [
          1024,
          1024,
          3
        ],
        "arraySha256": "c7a49f139172b3293eec8f25941f9ee7bd871ca5338ef203832e199b24197192"
      },
      "sizeEqual": true,
      "modeEqual": true,
      "arrayEqual": false,
      "maxAbsDiff": 104,
      "differingElements": 2460430
    },
    "verdict": "DIFFERS (expected fail for mutated fixture)"
  }
]
RESULT_JSON_END
NEGATIVE_CONTROL_V2_DETECTED=true
CLAIM_SCOPE=comparator core detects a 1-element change only
```
stderr：`(空)`
