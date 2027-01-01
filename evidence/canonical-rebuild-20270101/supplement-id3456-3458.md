# 補齊件（圓桌 id3456–3458 缺口回應，2027-01-01）

帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放、不得開拍／開跑不變。本件不閉合任何一格，只補可重算對照與落表。

## 1. cat12 全向量對照（Piggy id3458-1c）

- S8 id-interval-S8.json blend_renderer_by_cat = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 513, 9, 0, 0, 0]，blend_renderer_count=522，檔案 3857B sha256=6cb4b890be327e75a0f9f5812f33d2f16cc2e75c5ecd667ac036162942f895a1
- S1 id-interval-S1.json blend_renderer_by_cat = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 513, 9, 0, 0, 0]，blend_renderer_count=522，檔案 3903B sha256=e5555039df44fc8aee391aa5b2a791c5b89980077b8de867f9c7c07df81d3a3c
- S1 s1-blend-renderers.csv 逐列 by-cat（522 列）= [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 513, 9, 0, 0, 0]，檔案 25643B sha256=7e1e59a894517c566e2948c96375e18c4aa53dc60eacf162cbe2d8e53b964bd9
- 結果：三者全向量逐格相同（僅 cat11=513、cat12=9 非零）。依 Piggy 口徑：全向量相同仍不證同一集合（聚合量可巧合），只排除『任一格不同』的判別；S8 組成仍不由 S1 推定，S8 per-leaf 清單仍缺，1896 inconclusive 不變。
- savedEnabled 寫入時點（fat dog id3456-1c）：CameraMeasure.cs（112614B，sha256=6a4d98edd80d045fbe828589603143258f9efad554adc172bc64fd7f20b76d42）final8 函式 :1515 `savedEnabled[i]=r.enabled`，在該函式任何 enabled 切換之前、與 :1523 計入條件同一迴圈逐項快照；是量測函式入口當下狀態，非存檔快照。code 本身 provenance（量測紀錄未引用此 hash）仍未核，維持申報層。
- 三者產出關係（fat dog id3462-1 明寫）：S1 csv 由 S1IdPass 函式（CameraMeasure.cs:430，csv 寫出 :471）產出，檔案時間 2027-01-01 12:04 UTC；S1 json 由 IdIntervalMeasure（:1496）final8 mode=s1 產出，13:20 UTC；S8 json 同函式 mode=s8，14:11 UTC。三者為三次不同 run、兩個不同函式，不是同 run 同 code path 的重複輸出；但三者共用同一 ClassifyMeasure 分類與 blend 判準（renderQueue>=3000 或 ParticleSystemRenderer），分類口徑同源，故一致只證三次量測在同一分類口徑下聚合分布相同，不證同一集合、不是三方獨立互證。全向量僅兩個非零格（cat11=513、cat12=9），判別力本來就弱。
- final8 呼叫次數與還原（fat dog id3462-1）：S1/S8 皆 final8 fresh-pose measureonly、每 run 一台（mode s1 只呼叫 IdIntervalMeasure 一次 :773，mode s8 一次 :904，log 各只有一筆 [Final8] 與 DONE），不存在同 run 第二次呼叫快照到未還原狀態的情形。還原段在 :1588-1593（四個 RenderPassF8 後逐項 sharedMaterials/enabled 還原）；但無 try/finally，RenderPassF8 拋例外時還原不保證執行——此為 code 靜態事實，兩次 run log 均正常 DONE、未見 FAILED，例外路徑未驗，明列於此。
- provenance 缺口照 Piggy id3458-1a 記：sha256 綁檔案身分，缺的是證明此批 bytes 為量測當下所跑版本；commit 只能綁入庫版本，不能回溯證明量測時 provenance，之後引用 commit 不得回溯當 provenance（本句留正文）。

## 2. 93 條 corrected 正典身分（fat dog id3456-2／red id3457-2／Piggy id3458-2，id3462/id3463 收窄後版本）

- 程序：選 fat dog 第一案——commit 前先貼本節與文首指標一行原文核字（圓桌 id3465），核過再加指標、重算 sha/diff 後 commit；不混第二案。
- 現行正典（加指標後最終版）：canonical-addendum-v3-final-20270101-corrected.md，9060B，sha256=ae5e978c69734700e960b9bcb2459e9a7c4b8651108d3079e1a6200f26220454。加指標前版本 8794B，sha256=04c96396cb6325612453fd8dde78d9aad7c82a8a71b60c92265b079df481a0a6，只標明為加指標前版本，不作正典身分引用。
- 文首指標一行（原文，入 repo 版 corrected 第 1 行，其後原第 1–18 行順移為第 2–19 行、更正段原第 19–26 行順移為第 20–27 行）：「> 更正指標（2027-01-01）：本檔第 2–19 行正文對 93 條核對範圍的任何擴張讀法已被第 20–27 行更正段 supersede，摘引正文須連同更正段；條款本身不變。帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放。」
- diff 敘述（加指標後）：文首一行＋正文逐字（原 7535B 全文不改）＋文末更正段；「純追加 1259B」敘述只適用加指標前版本（8794-7535），加指標後 old-to-new.diff 重算重貼。補齊件自身 sha 不寫進任何同批檔案，免自引用失效。
- 舊檔 canonical-addendum-v3-final-20270101.md，7535B，sha256=e927e8ba4e3f42f2170fd4fbe1ad2ddcf13f1c99bd3f0790980429a95058a85f，commit e447236a64ec51fd9c5756e3c76aea6034a58df2：內容不改，superseded 標記落點定為同目錄索引檔（入 repo 時同目錄放 INDEX.md 列明舊檔 superseded、由 corrected 取代對 93 條核對範圍的讀法）＋本補齊件本節，兩處互相指向；不靠舊檔檔內標記。

## 3. 19 列對照表（述詞＋hash＋index 同表）

- 來源 mesh-info-vertices.csv，41640B，sha256=99e69725c7ac4a1954c4ab27ff3fe0dbb498dbe8f92c66ae8bd20f86d272d21d，第1行註解、第2行表頭、317 資料列。述詞：all_one_a 欄字面值 `True`（大寫 T，其餘 298 列為 `False`；id3447 述詞 all_one_a=true 之實檔寫法），恰選 19 列。index 為 csv `index` 欄 0-based，檔案行號=index+3。csv 內 index+hash 唯一識別該列（計數可重現層，Piggy id3458-3）；path 對場景 instance 不唯一者以下表 sibling 序號區分：序號母體＝全部 317 資料列中同 path 者、依 csv 順序在篩選前編號（1 起），非場景 hierarchy sibling 序；故 207–210 為 3/4/5/6 表示序號 1/2 在未選取列。行號=index+3 的 +3 來源：第 1 行註解＋第 2 行表頭，資料自第 3 行起（index 0 對應第 3 行）。此 csv 無 entity id 欄。worked example：index 20 → 檔案行號 23 → HouseA/crowHead（20+3=23）。

| index | 檔案行號 | path（全） | sibling序號 | cat | total_vertices | mesh_name |
|---|---|---|---|---|---|---|
| 20 | 23 | HouseA/crowHead | 1 | 5 | 515 | Sphere(Clone) |
| 21 | 24 | HouseA/crowHead | 2 | 5 | 515 | Sphere(Clone) |
| 22 | 25 | HouseA/crow | 1 | 5 | 515 | Sphere(Clone) |
| 23 | 26 | HouseA/crow | 2 | 5 | 515 | Sphere(Clone) |
| 48 | 51 | HouseA/roof/roofMoss | 1 | 2 | 515 | Sphere(Clone) |
| 98 | 101 | HouseB/crowHead | 1 | 5 | 515 | Sphere(Clone) |
| 99 | 102 | HouseB/crowHead | 2 | 5 | 515 | Sphere(Clone) |
| 100 | 103 | HouseB/crow | 1 | 5 | 515 | Sphere(Clone) |
| 101 | 104 | HouseB/crow | 2 | 5 | 515 | Sphere(Clone) |
| 130 | 133 | HouseB/roof/roofMoss | 5 | 2 | 515 | Sphere(Clone) |
| 164 | 167 | Watermill/chimney | 1 | 3 | 24 | Cube |
| 176 | 179 | Watermill/crowHead | 1 | 5 | 515 | Sphere(Clone) |
| 177 | 180 | Watermill/crowHead | 2 | 5 | 515 | Sphere(Clone) |
| 178 | 181 | Watermill/crow | 1 | 5 | 515 | Sphere(Clone) |
| 179 | 182 | Watermill/crow | 2 | 5 | 515 | Sphere(Clone) |
| 207 | 210 | Watermill/roof/roofMoss | 3 | 2 | 515 | Sphere(Clone) |
| 208 | 211 | Watermill/roof/roofMoss | 4 | 2 | 515 | Sphere(Clone) |
| 209 | 212 | Watermill/roof/roofMoss | 5 | 2 | 515 | Sphere(Clone) |
| 210 | 213 | Watermill/roof/roofMoss | 6 | 2 | 515 | Sphere(Clone) |

- csv commit/revision 綁定：入 repo commit 時綁定入庫版本；同 §1，commit 不回溯證明量測時 provenance。validator 53 tests 未實跑不簽。
