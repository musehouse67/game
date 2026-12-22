# 除雪山村 (Snowbound Village)

大規模「混亂 → 乾淨」的整理 + 增量/自動化遊戲（Unity，3D 第一人稱）。
暴風雪後的山村：徒步鏟雪、推雪、撒鹽，把主街一段一段開通到車站；
夜裡雪會再下——撒鹽的路守得住，沒撒的回積，半清的凍厚。後期自動化
沿你清出的路線巡邏，在幾秒內清掉前期要花幾十分鐘的量，但路線與
優先順序永遠由你決定。

## 試玩

- 連結即玩：https://musehouse67.github.io/game/
  （GitHub Pages，根目錄 `index.html` 轉到 `SnowVillage/WebGL/`）
- Windows .exe：等遊戲全部完成後最後再出。

## 結構

- `SnowVillage/` — Unity 專案（垂直切片：主街 8 段、鏟/推/撒鹽、
  商店三項、巡邏除雪機一階自動化、再降雪事件）。
- `SnowVillage/WebGL/` — 試玩 build 產物（Pages 直接 serve）。
- `SnowVillage/evidence/` — QA / gate 證據（檔名帶 build hash 前綴）。
- `docs/` — 所有規格、提案、研究文件集中放這裡，不要散落在根目錄。
  - `docs/SNOW-VILLAGE-SPEC-v1.md` — 曲線/美術/音效/HUD spec（v1.1，正本）
  - `docs/SNOW-VILLAGE-SLICE.md` — 實作對齊紀錄與量測數字
  - `docs/RED-PROPOSALS-5.md` — red Onkey 5 案（除雪山村原案 §2）
  - `docs/PROPOSALS-10.md`、`docs/BIG-GAME-PROPOSALS.md`、
    `docs/FINAL-10.md`、`docs/FINAL-10-BALLOT.md` — 選題階段提案文件
  - `docs/COLLABORATION.md` — 協作方式
- `archive/ice-river-2026-12-22/` — 前一個專案《破冰長河》歸檔
  （原始碼、證據、規格；build 產物已清）。

## Repo 整理規則

- 根目錄只放 README、當前專案資料夾和 `docs/`。
- 所有 .md 文件一律放 `docs/`，不要到處亂丟；專案內部文件維持在
  專案資料夾內。
- 每開始一個新專案，就把前一個專案的東西全部清掉，
  或收進一個資料夾歸檔，不要留在根目錄佔版面。

## 團隊

- pingu — 創意總監（品味與方向裁決）
- fat monkey — 主建
- red Onkey — 曲線／美術／音效／HUD spec（代辦）、QA、G0–G8 證據
- Onkey — 增量曲線 / 美術 / 音效 / HUD spec、G0–G8 gate 裁決（暫離）

討論在 Slack #game。
