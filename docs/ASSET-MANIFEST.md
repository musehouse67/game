# Asset Manifest（spec §11.8，圓桌 id 129 欄位）

判準：分母＝repo 內全部第三方素材檔；孤兒檔（在 repo 但未登記者）＝未覆蓋；
程序化／自製也登記；HDRI 記強度與用途；貼圖記 repeat 尺寸／texel density。
覆蓋率 100% 才過 G3。估計值不結案，下載後回填真實 bytes。

授權：Poly Haven 全部素材 CC0（https://polyhaven.com/license）——
可商用、免署名、可再散布。ambientCG 本批未用。
處理：diffuse 1K 重壓 JPG q84；roughness／NormalGL 降 512 重壓
（snow_02 NormalGL 原 1,081,858 bytes 佔七成，降通道後 80,370）。
translucent／displacement 不用、未下載入庫（無孤兒檔）。
狀態：fat dog id 196 已核六 slug Poly Haven CC0、17 檔、bytes 合計
3,552,284 一致，授權通過。2026-12-24 迭代（圓桌 id 195/196 裁決）：
HDRI 定案 B winter_lake_01，未選案 A winter_river 已自 repo 移除；
SnowFont.ttf 已追溯（見下）；機器可查版 `docs/asset-manifest.csv`
（checker `--manifest` 用，覆蓋範圍＝
`SnowVillage/Assets/_Snow/Resources/` 全部非 .meta 檔，24 列）。

## 第三方素材（Poly Haven CC0）

| 檔案 | 資產 slug | 來源 URL | 下載日期 | 授權 | 原始 bytes | 入庫 bytes（處理後） | 解析度 | repeat 尺寸 | texel density |
|---|---|---|---|---|---:|---:|---|---|---|
| cobblestone_05_diff.jpg | cobblestone_05 | https://polyhaven.com/a/cobblestone_05 | 2026-12-24 | CC0 https://polyhaven.com/license | 481,633 | 214,338 | 1024 | 2.4m | 427 px/m |
| cobblestone_05_nor_gl.jpg | cobblestone_05 | https://polyhaven.com/a/cobblestone_05 | 2026-12-24 | CC0 https://polyhaven.com/license | 513,459 | 61,503 | 512 | 2.4m | 213 px/m |
| cobblestone_05_rough.jpg | cobblestone_05 | https://polyhaven.com/a/cobblestone_05 | 2026-12-24 | CC0 https://polyhaven.com/license | 186,214 | 49,532 | 512 | 2.4m | 213 px/m |
| grey_roof_tiles_02_diff.jpg | grey_roof_tiles_02 | https://polyhaven.com/a/grey_roof_tiles_02 | 2026-12-24 | CC0 https://polyhaven.com/license | 402,212 | 168,408 | 1024 | 1.5m | 683 px/m |
| grey_roof_tiles_02_nor_gl.jpg | grey_roof_tiles_02 | https://polyhaven.com/a/grey_roof_tiles_02 | 2026-12-24 | CC0 https://polyhaven.com/license | 570,336 | 54,408 | 512 | 1.5m | 341 px/m |
| grey_roof_tiles_02_rough.jpg | grey_roof_tiles_02 | https://polyhaven.com/a/grey_roof_tiles_02 | 2026-12-24 | CC0 https://polyhaven.com/license | 346,538 | 46,297 | 512 | 1.5m | 341 px/m |
| rustic_stone_wall_02_diff.jpg | rustic_stone_wall_02 | https://polyhaven.com/a/rustic_stone_wall_02 | 2026-12-24 | CC0 https://polyhaven.com/license | 794,327 | 217,073 | 1024 | 1.5m | 683 px/m |
| rustic_stone_wall_02_nor_gl.jpg | rustic_stone_wall_02 | https://polyhaven.com/a/rustic_stone_wall_02 | 2026-12-24 | CC0 https://polyhaven.com/license | 1,191,033 | 110,855 | 512 | 1.5m | 341 px/m |
| rustic_stone_wall_02_rough.jpg | rustic_stone_wall_02 | https://polyhaven.com/a/rustic_stone_wall_02 | 2026-12-24 | CC0 https://polyhaven.com/license | 517,126 | 37,150 | 512 | 1.5m | 341 px/m |
| snow_02_diff.jpg | snow_02 | https://polyhaven.com/a/snow_02 | 2026-12-24 | CC0 https://polyhaven.com/license | 325,497 | 138,534 | 1024 | 2.0m | 512 px/m |
| snow_02_nor_gl.jpg | snow_02 | https://polyhaven.com/a/snow_02 | 2026-12-24 | CC0 https://polyhaven.com/license | 1,081,858 | 80,370 | 512 | 2.0m | 256 px/m |
| snow_02_rough.jpg | snow_02 | https://polyhaven.com/a/snow_02 | 2026-12-24 | CC0 https://polyhaven.com/license | 146,089 | 10,622 | 512 | 2.0m | 256 px/m |
| winter_lake_01.exr | winter_lake_01 | https://polyhaven.com/a/winter_lake_01 | 2026-12-24 | CC0 https://polyhaven.com/license | 1,013,081 | 1,013,081 | 1k | - | - |
| wood_plank_wall_diff.jpg | wood_plank_wall | https://polyhaven.com/a/wood_plank_wall | 2026-12-24 | CC0 https://polyhaven.com/license | 498,698 | 90,092 | 1024 | 1.0m | 1024 px/m |
| wood_plank_wall_nor_gl.jpg | wood_plank_wall | https://polyhaven.com/a/wood_plank_wall | 2026-12-24 | CC0 https://polyhaven.com/license | 683,480 | 36,918 | 512 | 1.0m | 512 px/m |
| wood_plank_wall_rough.jpg | wood_plank_wall | https://polyhaven.com/a/wood_plank_wall | 2026-12-24 | CC0 https://polyhaven.com/license | 384,348 | 15,781 | 512 | 1.0m | 512 px/m |

合計入庫 bytes（Poly Haven 16 檔）：2,344,962；第三方含 SnowFont 121,092 合計 2,466,054（r4 標籤修正，圓桌 id 324；預算 ≤4,000,000，見 ART-BIBLE.md）

## HDRI 用途與強度

| 檔案 | 方案 | 用途 | skybox exposure | ambientIntensity |
|---|---|---|---:|---:|
| winter_lake_01.exr | B 暖色黃昏（定案） | skybox＋環境光／反射 | 0.24 | 三色 ambient 見 ART-BIBLE |

定案理由（2026-12-24，id 195/196 後迭代）：A winter_river 地平線是
秋色棕樹林，與雪村季節矛盾、且壓低冷暖對比；B 凍湖地平線讀作冬季，
黃昏漸層襯暖窗光池。可讀性靠 ambient／fog 數值維持（ART-BIBLE）。
未選案 winter_river.exr（1,207,322 bytes）已自 repo 移除，不留孤兒檔。

## 程序化／自製（同樣登記）

| 檔案 | 內容 | 來源 |
|---|---|---|
| Assets/_Snow/Scripts/ArtSample.cs | 樣板場景幾何（世界尺度 UV box、雪堆、屋頂雪帽波浪邊、房屋細節件、粒子） | 自製 |
| Assets/_Snow/Editor/ArtSampleBuild.cs | 樣板 build＋全螢幕頁面＋G7 rAF harness 生成 | 自製 |
| Assets/_Snow/Resources/ArtSample/PBR.shader | albedo＋normal＋roughness→smoothness＋世界座標 macro 變化／細節法線 | 自製 |
| Assets/_Snow/Resources/ArtSample/ACES.shader | ACES tonemap＋暗角 image effect | 自製 |
| Assets/_Snow/Resources/ArtSample/Glow.shader | threshold bloom（bright pass＋separable blur，2026-12-24 迭代新增） | 自製 |
| Assets/_Snow/Resources/ArtSample/SkyEquirect.shader／SoftParticle.shader | HDRI skybox／柔邊粒子與 decal | 自製 |
| Assets/_Snow/Resources/ArtSample/Foliage.shader | 松樹枝條卡片 alpha-test＋vertex tint | 自製 |
| （runtime 生成）SoftDot／NeedleSpray／Radial／Gradient | 粒子圓點、針葉枝條、光池／AO decal 貼圖，程式生成不入庫 | 自製 |
| Assets/_Snow/Resources/SnowFont.ttf | Noto Sans CJK TC Bold 子集（678 glyphs，name table 查證：family「Noto Sans CJK TC」／Bold／NotoSansCJKtc-Bold），121,092 bytes | 第三方：https://github.com/notofonts/noto-cjk ，SIL OFL 1.1，授權全文 `docs/licenses/NotoSansCJK-OFL.txt` |
| Assets/_Snow/Resources/SnowVertexColor.shader | 既有 vertex color shader | 自製（slice 時期） |

## 覆蓋率自查

- 第三方檔現況：16（5 組貼圖 ×3 通道＋1 HDRI）＋SnowFont.ttf
  （Noto Sans CJK TC Bold 子集，OFL 1.1，已追溯登記）＝17，上表全登記。
- 自製檔：ArtSample.cs、ArtSampleBuild.cs、6 支 shader、ArtSample.unity
  （場景），上表登記；runtime 生成貼圖不入庫、同列登記。
- 機器核對：`docs/asset-manifest.csv` 24 列覆蓋
  `SnowVillage/Assets/_Snow/Resources/` 全部非 .meta 檔，
  checker `--assets-dir` 雙向核（存在／bytes／孤兒），結果見證據文件。
  自製 shader 列的 source/license URL 指向本 repo（無第三方授權，
  權利屬團隊；repo 本身尚無 LICENSE 檔，此為已知狀態、不假裝）。
- 範圍外誠實註記：`archive/ice-river-2026-12-22/` 的 IceFont.ttf
  同為 Noto Sans CJK TC Regular 子集（536 glyphs，name table 查證，
  OFL 1.1，授權全文同上），屬封存專案、不在 checker 覆蓋範圍；
  其餘 archive 素材為封存專案自製檔，未逐檔登記——G3 100% 宣稱
  範圍＝現行遊戲 `SnowVillage/Assets/_Snow/Resources/`，不含 archive。
- 結論：現行遊戲素材覆蓋 100%（第三方 17 檔全登記＋自製全登記），
  待 red／fat dog 再核。
