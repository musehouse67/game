# Segment 語意分類逐檔表（pixel-check/originals/ 20 檔）

範圍：`pixel-check/originals/` 20 檔上游原檔（downloadSha256 已由 pixel-check-report.json 釘）。方法：JPEG segment walk（SOS 前）+ TIFF IFD 解析 + ICC header/tag 解析 + Photoshop IRB/IPTC 解析；Pillow 僅取 size/mode。全欄位在 `segment-semantics.json`。查不到/缺席明記 absent，不推論 Unity/消費者行為（呈現等價未證，見 EVIDENCE-INDEX）。

## 總覽（實查）

- APP1 EXIF：20/20 有；XMP：0/20（無）；XMP tiff:Orientation：無。
- EXIF Orientation (0x0112)：present 無；absent 20/20（缺席 ≠ 值=1）。
- IFD1（thumbnail IFD）：present 無（20/20 無 IFD1）。
- APP2 ICC：10/20 有（ground_ao.jpg, ground_diff.jpg, ground_nor.jpg, ground_rough.jpg, lichen_ao.jpg, lichen_diff.jpg, lichen_nor.jpg, lichen_rough.jpg, plaster_diff.jpg, plaster_nor.jpg）；absent 10 檔。
- APP13 IRB：6/20 有（plaster_diff.jpg, plaster_nor.jpg, stone_ao.jpg, stone_diff.jpg, stone_nor.jpg, stone_rough.jpg）；clipping path/saved path：無；resolution block (0x03ED)：無。

## APP1 EXIF / XMP 逐檔

| 檔 | APP1 | IFD0 entries | Orientation | IFD1 thumbnail | ExifIFD | 呈現相關 tag 值 | XMP / tiff:Orientation |
|---|---|---|---|---|---|---|---|
| ground_ao.jpg | EXIF 60B | 2: XResolution, YResolution | absent | absent | absent | XResolution=72009/1000 (=72.009)@IFD0; YResolution=72009/1000 (=72.009)@IFD0 | 無 XMP |
| ground_diff.jpg | EXIF 60B | 2: XResolution, YResolution | absent | absent | absent | XResolution=72009/1000 (=72.009)@IFD0; YResolution=72009/1000 (=72.009)@IFD0 | 無 XMP |
| ground_nor.jpg | EXIF 60B | 2: XResolution, YResolution | absent | absent | absent | XResolution=72009/1000 (=72.009)@IFD0; YResolution=72009/1000 (=72.009)@IFD0 | 無 XMP |
| ground_rough.jpg | EXIF 60B | 2: XResolution, YResolution | absent | absent | absent | XResolution=72009/1000 (=72.009)@IFD0; YResolution=72009/1000 (=72.009)@IFD0 | 無 XMP |
| lichen_ao.jpg | EXIF 126B | 3: XResolution, YResolution, ExifIFDPointer | absent | absent | ExifVersion, ComponentsConfiguration, FlashpixVersion, ColorSpace | XResolution=72009/1000 (=72.009)@IFD0; YResolution=72009/1000 (=72.009)@IFD0; ComponentsConfiguration=[1, 2, 3, 0]@ExifIFD; ColorSpace=1@ExifIFD | 無 XMP |
| lichen_diff.jpg | EXIF 126B | 3: XResolution, YResolution, ExifIFDPointer | absent | absent | ExifVersion, ComponentsConfiguration, FlashpixVersion, ColorSpace | XResolution=72009/1000 (=72.009)@IFD0; YResolution=72009/1000 (=72.009)@IFD0; ComponentsConfiguration=[1, 2, 3, 0]@ExifIFD; ColorSpace=1@ExifIFD | 無 XMP |
| lichen_nor.jpg | EXIF 126B | 3: XResolution, YResolution, ExifIFDPointer | absent | absent | ExifVersion, ComponentsConfiguration, FlashpixVersion, ColorSpace | XResolution=72009/1000 (=72.009)@IFD0; YResolution=72009/1000 (=72.009)@IFD0; ComponentsConfiguration=[1, 2, 3, 0]@ExifIFD; ColorSpace=1@ExifIFD | 無 XMP |
| lichen_rough.jpg | EXIF 126B | 3: XResolution, YResolution, ExifIFDPointer | absent | absent | ExifVersion, ComponentsConfiguration, FlashpixVersion, ColorSpace | XResolution=72009/1000 (=72.009)@IFD0; YResolution=72009/1000 (=72.009)@IFD0; ComponentsConfiguration=[1, 2, 3, 0]@ExifIFD; ColorSpace=1@ExifIFD | 無 XMP |
| plaster_ao.jpg | EXIF 20B | 0: (空) | absent | absent | absent | 無 | 無 XMP |
| plaster_diff.jpg | EXIF 60B | 2: XResolution, YResolution | absent | absent | absent | XResolution=72009/1000 (=72.009)@IFD0; YResolution=72009/1000 (=72.009)@IFD0 | 無 XMP |
| plaster_nor.jpg | EXIF 60B | 2: XResolution, YResolution | absent | absent | absent | XResolution=72009/1000 (=72.009)@IFD0; YResolution=72009/1000 (=72.009)@IFD0 | 無 XMP |
| plaster_rough.jpg | EXIF 20B | 0: (空) | absent | absent | absent | 無 | 無 XMP |
| road_ao.jpg | EXIF 86B | 1: ExifIFDPointer | absent | absent | ExifVersion, ComponentsConfiguration, FlashpixVersion, ColorSpace | ComponentsConfiguration=[1, 2, 3, 0]@ExifIFD; ColorSpace=1@ExifIFD | 無 XMP |
| road_diff.jpg | EXIF 86B | 1: ExifIFDPointer | absent | absent | ExifVersion, ComponentsConfiguration, FlashpixVersion, ColorSpace | ComponentsConfiguration=[1, 2, 3, 0]@ExifIFD; ColorSpace=1@ExifIFD | 無 XMP |
| road_nor.jpg | EXIF 86B | 1: ExifIFDPointer | absent | absent | ExifVersion, ComponentsConfiguration, FlashpixVersion, ColorSpace | ComponentsConfiguration=[1, 2, 3, 0]@ExifIFD; ColorSpace=1@ExifIFD | 無 XMP |
| road_rough.jpg | EXIF 86B | 1: ExifIFDPointer | absent | absent | ExifVersion, ComponentsConfiguration, FlashpixVersion, ColorSpace | ComponentsConfiguration=[1, 2, 3, 0]@ExifIFD; ColorSpace=1@ExifIFD | 無 XMP |
| stone_ao.jpg | EXIF 157B | 4: Software, XResolution, YResolution, ExifIFDPointer | absent | absent | ExifVersion, ComponentsConfiguration, FlashpixVersion, ColorSpace | XResolution=71983592/1000000 (=71.983592)@IFD0; YResolution=71983592/1000000 (=71.983592)@IFD0; ComponentsConfiguration=[1, 2, 3, 0]@ExifIFD; ColorSpace=1@ExifIFD | 無 XMP |
| stone_diff.jpg | EXIF 157B | 4: Software, XResolution, YResolution, ExifIFDPointer | absent | absent | ExifVersion, ComponentsConfiguration, FlashpixVersion, ColorSpace | XResolution=71983592/1000000 (=71.983592)@IFD0; YResolution=71983592/1000000 (=71.983592)@IFD0; ComponentsConfiguration=[1, 2, 3, 0]@ExifIFD; ColorSpace=1@ExifIFD | 無 XMP |
| stone_nor.jpg | EXIF 157B | 4: Software, XResolution, YResolution, ExifIFDPointer | absent | absent | ExifVersion, ComponentsConfiguration, FlashpixVersion, ColorSpace | XResolution=71983592/1000000 (=71.983592)@IFD0; YResolution=71983592/1000000 (=71.983592)@IFD0; ComponentsConfiguration=[1, 2, 3, 0]@ExifIFD; ColorSpace=1@ExifIFD | 無 XMP |
| stone_rough.jpg | EXIF 157B | 4: Software, XResolution, YResolution, ExifIFDPointer | absent | absent | ExifVersion, ComponentsConfiguration, FlashpixVersion, ColorSpace | XResolution=71983592/1000000 (=71.983592)@IFD0; YResolution=71983592/1000000 (=71.983592)@IFD0; ComponentsConfiguration=[1, 2, 3, 0]@ExifIFD; ColorSpace=1@ExifIFD | 無 XMP |

EXIF 非呈現欄位（Software/Make/Model/DateTime/Copyright/UserComment 等）逐檔全值在 json `app1[].exif.*.entries`；上表只列呈現相關。GPS/Interop IFD 有無亦在 json。

## APP2 ICC 逐檔（10 檔；其餘 10 檔 absent）

| 檔 | profile 名稱 (desc) | bytes | profile sha256 | class / dataColorSpace / PCS | cmm / platform / manufacturer / model / creator | 建立時間 (header) | 影像 mode / SOF components | 與 mode 關係 |
|---|---|---:|---|---|---|---|---|---|
| ground_ao.jpg | sRGB IEC61966-2.1 | 596 | `9068d279c438164b28a6702afbcfd59217e8b6ef88ea4476098abe978ba458fa` | mntr / RGB  / XYZ  | lcms / MSFT / (zero-filled/empty) / (zero-filled/empty) / lcms | [2022, 2, 28, 10, 52, 23] | RGB / 3 | matchesModeFamily=True；RGB profile on RGB image (incl. non-color maps ao/nor/rough where applicable) |
| ground_diff.jpg | sRGB IEC61966-2.1 | 596 | `9068d279c438164b28a6702afbcfd59217e8b6ef88ea4476098abe978ba458fa` | mntr / RGB  / XYZ  | lcms / MSFT / (zero-filled/empty) / (zero-filled/empty) / lcms | [2022, 2, 28, 10, 52, 23] | RGB / 3 | matchesModeFamily=True；RGB profile on RGB image (incl. non-color maps ao/nor/rough where applicable) |
| ground_nor.jpg | sRGB IEC61966-2.1 | 596 | `9068d279c438164b28a6702afbcfd59217e8b6ef88ea4476098abe978ba458fa` | mntr / RGB  / XYZ  | lcms / MSFT / (zero-filled/empty) / (zero-filled/empty) / lcms | [2022, 2, 28, 10, 52, 23] | RGB / 3 | matchesModeFamily=True；RGB profile on RGB image (incl. non-color maps ao/nor/rough where applicable) |
| ground_rough.jpg | Greyscale D50 | 348 | `7f7b55555dc6f3166712c64a3e39a3d854cd24e097f071041ae817df79b3eb25` | mntr / GRAY / XYZ  | lcms / MSFT / (zero-filled/empty) / (zero-filled/empty) / lcms | [2022, 2, 28, 10, 52, 23] | L / 1 | matchesModeFamily=True；greyscale profile on single-component L image |
| lichen_ao.jpg | sRGB IEC61966-2.1 | 596 | `46a2c3a57f538bfb6e5f0c7a9f99a25d97173e6f2ed929f9d61d023f69f14a56` | mntr / RGB  / XYZ  | lcms / MSFT / (zero-filled/empty) / (zero-filled/empty) / lcms | [2024, 1, 24, 12, 13, 47] | RGB / 3 | matchesModeFamily=True；RGB profile on RGB image (incl. non-color maps ao/nor/rough where applicable) |
| lichen_diff.jpg | sRGB IEC61966-2.1 | 596 | `46a2c3a57f538bfb6e5f0c7a9f99a25d97173e6f2ed929f9d61d023f69f14a56` | mntr / RGB  / XYZ  | lcms / MSFT / (zero-filled/empty) / (zero-filled/empty) / lcms | [2024, 1, 24, 12, 13, 47] | RGB / 3 | matchesModeFamily=True；RGB profile on RGB image (incl. non-color maps ao/nor/rough where applicable) |
| lichen_nor.jpg | sRGB IEC61966-2.1 | 596 | `46a2c3a57f538bfb6e5f0c7a9f99a25d97173e6f2ed929f9d61d023f69f14a56` | mntr / RGB  / XYZ  | lcms / MSFT / (zero-filled/empty) / (zero-filled/empty) / lcms | [2024, 1, 24, 12, 13, 47] | RGB / 3 | matchesModeFamily=True；RGB profile on RGB image (incl. non-color maps ao/nor/rough where applicable) |
| lichen_rough.jpg | sRGB IEC61966-2.1 | 596 | `46a2c3a57f538bfb6e5f0c7a9f99a25d97173e6f2ed929f9d61d023f69f14a56` | mntr / RGB  / XYZ  | lcms / MSFT / (zero-filled/empty) / (zero-filled/empty) / lcms | [2024, 1, 24, 12, 13, 47] | RGB / 3 | matchesModeFamily=True；RGB profile on RGB image (incl. non-color maps ao/nor/rough where applicable) |
| plaster_ao.jpg | absent | — | — | — | — | — | L / 1 | 無 ICC |
| plaster_diff.jpg | sRGB IEC61966-2.1 | 596 | `57c350def1ec0054e2d43513051359fdf58fd72e3248b137edd68c8c343fd25e` | mntr / RGB  / XYZ  | lcms / MSFT / (zero-filled/empty) / (zero-filled/empty) / lcms | [2025, 4, 4, 7, 10, 45] | RGB / 3 | matchesModeFamily=True；RGB profile on RGB image (incl. non-color maps ao/nor/rough where applicable) |
| plaster_nor.jpg | sRGB IEC61966-2.1 | 596 | `57c350def1ec0054e2d43513051359fdf58fd72e3248b137edd68c8c343fd25e` | mntr / RGB  / XYZ  | lcms / MSFT / (zero-filled/empty) / (zero-filled/empty) / lcms | [2025, 4, 4, 7, 10, 45] | RGB / 3 | matchesModeFamily=True；RGB profile on RGB image (incl. non-color maps ao/nor/rough where applicable) |
| plaster_rough.jpg | absent | — | — | — | — | — | L / 1 | 無 ICC |
| road_ao.jpg | absent | — | — | — | — | — | L / 1 | 無 ICC |
| road_diff.jpg | absent | — | — | — | — | — | RGB / 3 | 無 ICC |
| road_nor.jpg | absent | — | — | — | — | — | RGB / 3 | 無 ICC |
| road_rough.jpg | absent | — | — | — | — | — | RGB / 3 | 無 ICC |
| stone_ao.jpg | absent | — | — | — | — | — | L / 1 | 無 ICC |
| stone_diff.jpg | absent | — | — | — | — | — | RGB / 3 | 無 ICC |
| stone_nor.jpg | absent | — | — | — | — | — | RGB / 3 | 無 ICC |
| stone_rough.jpg | absent | — | — | — | — | — | L / 1 | 無 ICC |

`ground_rough.jpg` 單獨標：Greyscale D50、GRAY dataColorSpace、348B、影像 mode L（單 component），與其餘 9 檔 sRGB IEC61966-2.1 / RGB / 596B 不同（若實查如此，逐檔值以上表/json 為準）。ICC tag 清單（signature/offset/size/text）逐檔在 json `app2Icc.tags`。注意 ao/nor/rough 等非顏色資料帶 sRGB ICC 屬上游標記原樣，strip 後消失；消費者是否讀取未證。

## APP13 Photoshop IRB 逐檔

| 檔 | APP13 | IRB blocks (resourceId:kind:size) | clipping path | resolution (0x03ED) | IPTC 欄位 |
|---|---|---|---|---|---|
| ground_ao.jpg | absent | — | absent | absent | — |
| ground_diff.jpg | absent | — | absent | absent | — |
| ground_nor.jpg | absent | — | absent | absent | — |
| ground_rough.jpg | absent | — | absent | absent | — |
| lichen_ao.jpg | absent | — | absent | absent | — |
| lichen_diff.jpg | absent | — | absent | absent | — |
| lichen_nor.jpg | absent | — | absent | absent | — |
| lichen_rough.jpg | absent | — | absent | absent | — |
| plaster_ao.jpg | absent | — | absent | absent | — |
| plaster_diff.jpg | Photoshop 3.0 IRB 59B | 0x0404:IPTC-NAA record:33B | absent | absent | 2:5 Object Name='damaged_wall_02_seam_removal' |
| plaster_nor.jpg | Photoshop 3.0 IRB 59B | 0x0404:IPTC-NAA record:33B | absent | absent | 2:5 Object Name='damaged_wall_02_seam_removal' |
| plaster_rough.jpg | absent | — | absent | absent | — |
| road_ao.jpg | absent | — | absent | absent | — |
| road_diff.jpg | absent | — | absent | absent | — |
| road_nor.jpg | absent | — | absent | absent | — |
| road_rough.jpg | absent | — | absent | absent | — |
| stone_ao.jpg | Photoshop 3.0 IRB 49B | 0x0404:IPTC-NAA record:23B | absent | absent | 2:65 Originating Program='Substance Designer' |
| stone_diff.jpg | Photoshop 3.0 IRB 49B | 0x0404:IPTC-NAA record:23B | absent | absent | 2:65 Originating Program='Substance Designer' |
| stone_nor.jpg | Photoshop 3.0 IRB 49B | 0x0404:IPTC-NAA record:23B | absent | absent | 2:65 Originating Program='Substance Designer' |
| stone_rough.jpg | Photoshop 3.0 IRB 49B | 0x0404:IPTC-NAA record:23B | absent | absent | 2:65 Originating Program='Substance Designer' |

## 其他 segment

- ground_ao.jpg: headerMarkers=['0xE0', '0xE1', '0xE2', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- ground_diff.jpg: headerMarkers=['0xE0', '0xE1', '0xE2', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 2048, 'width': 2048, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- ground_nor.jpg: headerMarkers=['0xE0', '0xE1', '0xE2', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- ground_rough.jpg: headerMarkers=['0xE0', '0xE1', '0xE2', '0xDB', '0xC0', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 1, 'componentIds': [1], 'samplingFactors': ['1x1']}。
- lichen_ao.jpg: headerMarkers=['0xE0', '0xE1', '0xE2', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- lichen_diff.jpg: headerMarkers=['0xE0', '0xE1', '0xE2', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 2048, 'width': 2048, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- lichen_nor.jpg: headerMarkers=['0xE0', '0xE1', '0xE2', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- lichen_rough.jpg: headerMarkers=['0xE0', '0xE1', '0xE2', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- plaster_ao.jpg: headerMarkers=['0xE0', '0xE1', '0xDB', '0xC0', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 0, 'yDensity': 0, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 1, 'componentIds': [1], 'samplingFactors': ['1x1']}。
- plaster_diff.jpg: headerMarkers=['0xE0', '0xE1', '0xED', '0xE2', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 2048, 'width': 2048, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- plaster_nor.jpg: headerMarkers=['0xE0', '0xE1', '0xED', '0xE2', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- plaster_rough.jpg: headerMarkers=['0xE0', '0xE1', '0xDB', '0xC0', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 0, 'yDensity': 0, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 1, 'componentIds': [1], 'samplingFactors': ['1x1']}。
- road_ao.jpg: headerMarkers=['0xE0', '0xE1', '0xDB', '0xC0', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 1, 'yDensity': 1, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 1, 'componentIds': [1], 'samplingFactors': ['1x1']}。
- road_diff.jpg: headerMarkers=['0xE0', '0xE1', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 1, 'yDensity': 1, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 2048, 'width': 2048, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- road_nor.jpg: headerMarkers=['0xE0', '0xE1', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 1, 'yDensity': 1, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- road_rough.jpg: headerMarkers=['0xE0', '0xE1', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 1, 'yDensity': 1, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- stone_ao.jpg: headerMarkers=['0xE0', '0xE1', '0xED', '0xDB', '0xC0', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 1, 'componentIds': [1], 'samplingFactors': ['1x1']}。
- stone_diff.jpg: headerMarkers=['0xE0', '0xE1', '0xED', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 2048, 'width': 2048, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- stone_nor.jpg: headerMarkers=['0xE0', '0xE1', '0xED', '0xDB', '0xDB', '0xC0', '0xC4', '0xC4', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 3, 'componentIds': [1, 2, 3], 'samplingFactors': ['2x2', '1x1', '1x1']}。
- stone_rough.jpg: headerMarkers=['0xE0', '0xE1', '0xED', '0xDB', '0xC0', '0xC4', '0xC4', '0xDA']，APP0 JFIF={'version': [1, 1], 'densityUnit': 0, 'xDensity': 72, 'yDensity': 72, 'thumbnailSize': [0, 0], 'retainedByStrip': True}（strip 保留），otherStripped=無，SOF={'marker': '0xC0', 'precision': 8, 'height': 1024, 'width': 1024, 'components': 1, 'componentIds': [1], 'samplingFactors': ['1x1']}。

## 異常 / 注意（實查）
- ResolutionUnit：20/20 absent（有 X/YResolution 的 14 檔亦無單位 tag）；APP0 JFIF densityUnit=0（aspect-ratio only）20/20，x/yDensity 保留於 stripped（72/72、0/0、1/1 三型，逐檔見上）。
- ColorSpace=1（sRGB）出現在 lichen/road/stone 共 12 檔 ExifIFD，含單 component L 檔 road_ao、stone_ao、stone_rough，且其 ComponentsConfiguration=[1,2,3,0] 與單 component 不相稱——上游標記原樣，strip 後消失，消費者解讀未證。
- ICC header：platform=MSFT、cmm/creator=lcms、manufacturer/model 零填充（空）；先前 pixel-check-report.md 寫 manufacturer MSFT 屬欄位名誤植，本表依 ICC header offset 實查更正（profile bytes/hash 不受影響）。
- APP13 僅單一 IPTC block，無 clipping/saved path、無 resolution、無 ICC/EXIF/XMP/thumbnail block。


## 未證 / 查不到
- 本表只證 segment 內容存在與值；不證任何消費者（Unity import、色彩管理、照片檢視器）是否讀取/套用 Orientation（本批全 absent）、ICC、IPTC、解析度標記。
- XMP：20/20 無 APP1 XMP segment（實查），故 tiff:Orientation 無從查（記 absent，非值=1）。

