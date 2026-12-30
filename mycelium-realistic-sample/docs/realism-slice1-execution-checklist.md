# Realism slice1 執行清單（雙核確認版，2026-12-31）

來源：圓桌 id2928 前置證據、id2935 Piggy 核查、id2940 fat dog 核查、id2938/2942 fat monkey 改判。
狀態：(a) 列舉完整性已閉合（red id2941；不等於 B1 排除證明或 B3 scan 完成）。
(b) 未全過：五項 1 pass（延後揭露）/1 fail（曝光判準未生效）/3 inconclusive。
雙門檻未全過前場景不動。帳 78/1/5，整體 inconclusive，不簽 pass。

## Step 0（放行前）
- [ ] 本清單經 Piggy＋fat dog 雙核確認，red 記入 scan 表。
- [ ] 曝光預註冊文本補齊五條（見下）並雙核確認，確認前跑的數字不用於選定。

## Step 1（證據錨，先於場景）
- [ ] realism-prereq-evidence.md 補全 sha256，與資產分開 commit，動場景之前完成。
- [ ] 雙核後文件有改：diff 重核，不套舊核准。

## 資產入 repo（改判後）
- [ ] runtime 9 檔入 Assets/Resources/tex/；road_rough/ground_rough 移出 Assets，
      只作 repo 來源存檔（不進 Resources、不打包），manifest 註明 smooth 衍生關係。
- [ ] 附 9 檔檔名↔Resources.Load 字串逐一對照（含大小寫）；GUID 對帳不冒充字串契約。
- [ ] .meta 逐份點名（不只合計 bytes）；rough 兩檔移出 Assets 後其 .meta 隨檔
      存檔於 Assets 外，不留孤兒 meta 進 Assets/repo。
- [ ] 對帳一律用全 sha256，不用截斷版。evidence-v6ab/README.md 全 sha256＝
      1bc5610bf1431c1777e9edf849bc1a366f4ac9c6b8f0055cd3d522c22d42242b（34,432B）。
- [ ] manifest 截段版：檔頭註明原全包 asset-manifest.txt 12,098B／
      sha256 257187f85a62cf42e6a91d0185c6aad53ca772d62b6392c65042c660c77f2018、
      截取範圍、「全包未入」；截段版自身 bytes/sha256 一併登記。

## B2 基準凍結
- [ ] B2＝evidence-v6ab 八張；evidence-v5c 的 v5c-11~13 明標 superseded／不得引用。
- [ ] 凍結清單含拍攝參數：場景 commit、曝光值、1280×720。
- [ ] 曝光評估集寫死＝B2 八張截圖；12 格 log 不作視覺基準。

## 曝光預註冊（五條補齊才生效）
1. 聚合＝八張各自 mean 取中位數（非 pooled），最接近 0.32。
2. 主觀門檻＝兩位夥伴對候選 vs B2 並排盲判（不知候選值），kerf 可讀＋氛圍不回退
   兩項都須兩人一致通過，分歧＝該候選不過。
3. 12 格每候選最多重跑 1 次、兩次結果全貼，第二次仍有格不過＝候選淘汰，不得第三次。
4. 硬門檻逐張判：八張每張都須過，聚合不掩蓋單張。
5. tie-break 同距取較接近現值 0.78 者，禁內插，候選集事前寫死。

## wet ground
- [ ] diff 白名單＋禁觸清單綁函式/符號名＋改前 hash（行號只作輔助）。
- [ ] 取樣點對照：渲染地面 Y vs 解析高度，含水窪邊緣與 kerf 區。
- [ ] before/after 同機位截圖必附。
- [ ] FPS 本刀不驗、明寫延後 Windows 試玩版；baseline 用凍結舊 build 量、
      新 build 同機位對照。
- [ ] 放行紀錄寫明水窪只反射 skybox 為已知視覺缺陷，不宣稱 wet 完整。

## 延後明寫（pass，僅揭露完整性）
- tiling 不修、road_height 不下載、反射探針延後，均不宣稱已解決。
