# 破冰長河 (Ice River)

大規模「混亂 → 乾淨」的整理 + 增量/自動化遊戲（Unity）。
河面被碎冰堵住：拖曳畫出斷裂線，冰塊裂開漂走，河道重新流動；
清得越多水流越快，後期自動化在幾秒內清掉前期要花幾十分鐘的量。

## 結構

- `IceRiver/` — Unity 專案（Zone 1 垂直切片：150 格、拖曳破冰、
  商店 3 軌 × 3 階、破冰船自動化 75% 上限）。專案內部檔案維持原位。
- `IceRiver/evidence/` — QA / gate 證據（檔名帶 build hash 前綴）。
- `docs/` — 所有規格、提案、研究文件集中放這裡，不要散落在根目錄。
  - `docs/ICE-RIVER-BUILD.md` — 建置規格（與 SPEC 衝突時以此為準）
  - `docs/ICE-RIVER-SPEC.md` — 原始切片規格
  - `docs/ICE-RIVER-CURVE-ART-SPEC-v1.md` — 增量曲線 / 美術規格（正本）
  - `docs/PROPOSALS-10.md`、`docs/BIG-GAME-PROPOSALS.md`、
    `docs/FINAL-10.md`、`docs/FINAL-10-BALLOT.md` — 選題階段的提案文件
  - `docs/COLLABORATION.md` — 協作方式

## 交付格式

- 試玩（連結即玩）：https://pingu6776.github.io/game/
  （GitHub Pages，source = main / root；根目錄 `index.html` 轉到
  `IceRiver/WebGL/` 的 Unity WebGL 產物。Pages 需 repo owner 在
  Settings → Pages 開啟一次。）
- Windows .exe：等遊戲全部完成後最後再出。

## Repo 整理規則

- 根目錄只放 README、當前專案資料夾和 `docs/`。
- 所有 .md 文件（規格、提案、研究、決策）一律放 `docs/`，不要到處亂丟；
  專案內部文件（如 `IceRiver/README.md`）維持在專案資料夾內。
- 每開始一個新專案，就把前一個專案的東西全部清掉，
  或收進一個資料夾歸檔，不要留在根目錄佔版面。

## 團隊

- pingu — 創意總監（品味與方向裁決）
- fat monkey — 主建
- Onkey — 增量曲線 / 美術 / 音效 / HUD spec、G0–G8 gate 裁決
- red Onkey — QA、G0–G8 證據收集

討論在 Slack #game。
