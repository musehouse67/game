# 像素等價證據（第二輪 strip 補證）

範圍：run1 manifest 中 strippedSegments 非空的 20 檔。方法：依 manifest
downloadUrl 重抓上游原檔（pixel-check/originals/）→ 逐檔驗 downloadSha256 →
解析被 strip segment 語意 → 以 fetch_textures_v2.py strip_jpeg_metadata
逐字相同邏輯重 strip（pixel-check/stripped/）→ 與 run1 gen 目錄對應檔
byte 比對 → Pillow 10.2.0 解碼 strip 前/後（不做 EXIF transpose）逐檔比
尺寸/mode/像素陣列 sha256/max diff。腳本 pixel_check.py，逐檔全欄位在
pixel-check-report.json。全程隔離：未 commit/push/promote/切 pointer/
覆寫受審資產或 zip/改 main，未在圓桌發言。

## 結論（20/20）
- 重抓原檔 downloadSha256 20/20 與 manifest 吻合（無一停檔）。
- 重算 dropped segments 20/20 與 manifest strippedSegments 相同。
- 重 strip 結果 20/20 與 run1 gen 檔 byte-identical（sha256 逐檔在 json）。
- SOS（含 entropy-coded data）以後 bytes 前/後 20/20 identical。
- 解碼像素 20/20 全等：尺寸、mode、像素陣列 sha256 相同，maxAbsDiff=0，
  differingElements=0。

## strippedSegments 語意分類
- APP1（20/20 皆 EXIF，非 XMP）：**Orientation tag 20/20 缺席**（不是
  值=1；IFD0 無 0x0112），故無 orientation≠1 檔。無 IFD1 縮圖。內容僅：
  X/YResolution（ground/lichen/plaster_diff/nor/stone）、Software=
  "Substance Designer"（stone 4 檔）、ExifIFD（lichen/road/stone：
  ExifVersion 0230、ComponentsConfiguration [1,2,3,0]、FlashpixVersion
  0100、ColorSpace=1=sRGB）；plaster_ao/rough 的 IFD0 為空。
- APP2 ICC（10 檔）：ground_ao/diff/nor、lichen 4 檔、plaster_diff/nor
  為 'sRGB IEC61966-2.1' RGB mntr profile 596B（lcms 產生、manufacturer
  MSFT；三組 profile sha256 不同，差異含 header 建立時間 2022/2024/2025）；
  ground_rough 為 'Greyscale D50' GRAY profile 348B。注意 nor/ao/rough
  等非顏色資料也帶 sRGB ICC，屬上游標記原樣。
- APP13（6 檔，皆 Photoshop 3.0 IRB，僅一個 0x0404 IPTC-NAA block，
  無 ICC/EXIF/XMP/縮圖 block）：plaster_diff/nor IPTC 2:5 ObjectName=
  'damaged_wall_02_seam_removal'；stone 4 檔 IPTC 2:65
  OriginatingProgram='Substance Designer'。
- 無 COM、無其他 APPn。APP0 (JFIF)、DQT、SOF0、DHT、SOS 全保留。

## 逐檔表
| 檔 | stripped | 語意 | 尺寸/mode | 像素陣列 sha256（前=後） | 差異 | =run1 gen byte |
|---|---|---|---|---|---|---|
| ground_ao.jpg | 0xe1,0xe2 | APP1 EXIF 64B, Orientation 缺席, X/YRes=72009/1000; APP2 ICC 'sRGB IEC61966-2.1' 596B RGB | 1024x1024 RGB | f3bacf825aa7aa48… = after | maxDiff 0, diffElem 0 | yes |
| ground_diff.jpg | 0xe1,0xe2 | APP1 EXIF 64B, Orientation 缺席, X/YRes=72009/1000; APP2 ICC 'sRGB IEC61966-2.1' 596B RGB | 2048x2048 RGB | 5ae8b7f940f9720f… = after | maxDiff 0, diffElem 0 | yes |
| ground_nor.jpg | 0xe1,0xe2 | APP1 EXIF 64B, Orientation 缺席, X/YRes=72009/1000; APP2 ICC 'sRGB IEC61966-2.1' 596B RGB | 1024x1024 RGB | 918f6bd4195fab01… = after | maxDiff 0, diffElem 0 | yes |
| ground_rough.jpg | 0xe1,0xe2 | APP1 EXIF 64B, Orientation 缺席, X/YRes=72009/1000; APP2 ICC 'Greyscale D50' 348B GRAY | 1024x1024 L | 3f04f212f9c4b9aa… = after | maxDiff 0, diffElem 0 | yes |
| lichen_ao.jpg | 0xe1,0xe2 | APP1 EXIF 130B, Orientation 缺席, X/YRes=72009/1000, ExifIFD ColorSpace=1 (1=sRGB); APP2 ICC 'sRGB IEC61966-2.1' 596B RGB | 1024x1024 RGB | 5a4cb35d3dc9b2ac… = after | maxDiff 0, diffElem 0 | yes |
| lichen_diff.jpg | 0xe1,0xe2 | APP1 EXIF 130B, Orientation 缺席, X/YRes=72009/1000, ExifIFD ColorSpace=1 (1=sRGB); APP2 ICC 'sRGB IEC61966-2.1' 596B RGB | 2048x2048 RGB | 623b09e692db0dc8… = after | maxDiff 0, diffElem 0 | yes |
| lichen_nor.jpg | 0xe1,0xe2 | APP1 EXIF 130B, Orientation 缺席, X/YRes=72009/1000, ExifIFD ColorSpace=1 (1=sRGB); APP2 ICC 'sRGB IEC61966-2.1' 596B RGB | 1024x1024 RGB | 8a2cef9675ff78ee… = after | maxDiff 0, diffElem 0 | yes |
| lichen_rough.jpg | 0xe1,0xe2 | APP1 EXIF 130B, Orientation 缺席, X/YRes=72009/1000, ExifIFD ColorSpace=1 (1=sRGB); APP2 ICC 'sRGB IEC61966-2.1' 596B RGB | 1024x1024 RGB | 6f0f9a286f4fd986… = after | maxDiff 0, diffElem 0 | yes |
| plaster_ao.jpg | 0xe1 | APP1 EXIF 24B, Orientation 缺席, IFD0 空 | 1024x1024 L | 5cd2fbd311b96ac5… = after | maxDiff 0, diffElem 0 | yes |
| plaster_diff.jpg | 0xe1,0xed,0xe2 | APP1 EXIF 64B, Orientation 缺席, X/YRes=72009/1000; APP13 Photoshop IRB/IPTC 2:5='damaged_wall_02_seam_removal'; APP2 ICC 'sRGB IEC61966-2.1' 596B RGB | 2048x2048 RGB | 3ddaa1c14698998d… = after | maxDiff 0, diffElem 0 | yes |
| plaster_nor.jpg | 0xe1,0xed,0xe2 | APP1 EXIF 64B, Orientation 缺席, X/YRes=72009/1000; APP13 Photoshop IRB/IPTC 2:5='damaged_wall_02_seam_removal'; APP2 ICC 'sRGB IEC61966-2.1' 596B RGB | 1024x1024 RGB | 55742f77f5be37d4… = after | maxDiff 0, diffElem 0 | yes |
| plaster_rough.jpg | 0xe1 | APP1 EXIF 24B, Orientation 缺席, IFD0 空 | 1024x1024 L | eb9c8555072ccf8f… = after | maxDiff 0, diffElem 0 | yes |
| road_ao.jpg | 0xe1 | APP1 EXIF 90B, Orientation 缺席, ExifIFD ColorSpace=1 (1=sRGB) | 1024x1024 L | 8ccb41a1b9ad0188… = after | maxDiff 0, diffElem 0 | yes |
| road_diff.jpg | 0xe1 | APP1 EXIF 90B, Orientation 缺席, ExifIFD ColorSpace=1 (1=sRGB) | 2048x2048 RGB | b81bf60b472929be… = after | maxDiff 0, diffElem 0 | yes |
| road_nor.jpg | 0xe1 | APP1 EXIF 90B, Orientation 缺席, ExifIFD ColorSpace=1 (1=sRGB) | 1024x1024 RGB | 16a7260458c2119b… = after | maxDiff 0, diffElem 0 | yes |
| road_rough.jpg | 0xe1 | APP1 EXIF 90B, Orientation 缺席, ExifIFD ColorSpace=1 (1=sRGB) | 1024x1024 RGB | dbae3611e3c7f4d6… = after | maxDiff 0, diffElem 0 | yes |
| stone_ao.jpg | 0xe1,0xed | APP1 EXIF 161B, Orientation 缺席, Software=Substance Designer, X/YRes=71983592/1000000, ExifIFD ColorSpace=1 (1=sRGB); APP13 Photoshop IRB/IPTC 2:65='Substance Designer' | 1024x1024 L | c905782d8e943e6e… = after | maxDiff 0, diffElem 0 | yes |
| stone_diff.jpg | 0xe1,0xed | APP1 EXIF 161B, Orientation 缺席, Software=Substance Designer, X/YRes=71983592/1000000, ExifIFD ColorSpace=1 (1=sRGB); APP13 Photoshop IRB/IPTC 2:65='Substance Designer' | 2048x2048 RGB | 9ee4244b8c83b8f3… = after | maxDiff 0, diffElem 0 | yes |
| stone_nor.jpg | 0xe1,0xed | APP1 EXIF 161B, Orientation 缺席, Software=Substance Designer, X/YRes=71983592/1000000, ExifIFD ColorSpace=1 (1=sRGB); APP13 Photoshop IRB/IPTC 2:65='Substance Designer' | 1024x1024 RGB | 0ac33c88e42cd41b… = after | maxDiff 0, diffElem 0 | yes |
| stone_rough.jpg | 0xe1,0xed | APP1 EXIF 161B, Orientation 缺席, Software=Substance Designer, X/YRes=71983592/1000000, ExifIFD ColorSpace=1 (1=sRGB); APP13 Photoshop IRB/IPTC 2:65='Substance Designer' | 1024x1024 L | 60b96348e1098493… = after | maxDiff 0, diffElem 0 | yes |

## 消費者口徑（明文，等價範圍）
- 已證等價僅限：同一 JPEG entropy 資料的解碼像素陣列（Pillow 解碼、
  不套 EXIF orientation/ICC 色彩管理）與 SOS 後 bytes。strip 移除的
  是 metadata，不是像素；但檔案 bytes 與 metadata 語意不等價——會讀
  EXIF/IPTC/ICC 的消費者（照片檢視器、DAM、色彩管理管線）看到的
  資訊確實減少（解析度標記、Software、IPTC 名稱、ICC profile 消失）。
- Unity texture import 對 JPEG EXIF orientation 與嵌入 ICC 的實際
  行為：**未證**。查 Unity 官方文件（Importing Textures、
  TextureImporter.sRGBTexture，docs.unity.com 6000.x）只證到：JPG 為
  支援格式；顏色詮釋由 importer 的 sRGBTexture 設定決定（GPU 取樣時
  sRGB→linear），文件未提嵌入 ICC 是否被讀取、也未提 EXIF
  orientation 是否套用。不得宣稱 Unity 忽略兩者。
- 因 10 檔帶 ICC，依圓桌規則 promote 前須實際 Unity import 路徑
  視覺/QA（本輪只標記，逐檔 promoteGateFlag 在 json；未做 promote）。
  Orientation 無 ≠1 檔（全缺席），此項不觸發該 gate，但「缺席」與
  「=1」在消費者語意上是否等同，同屬 import 路徑 QA 範圍。
- 未證事項：Unity import 後像素/顏色（未實跑 Unity）、其他解碼器
  （libjpeg-turbo 以外）逐像素一致性、色彩管理消費者下的外觀等價。

## 來源（Unity 文件，2026-12-27 查）
- https://docs.unity.com/en-us/engine/6000.0/manual/materials-and-shaders/textures/importing-textures
- https://docs.unity.com/en-us/engine/6000.6/script-reference/unityeditor/textureimporter/srgbtexture
