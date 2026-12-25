# A/B 同框 + rig/retarget 報告（圓桌 id 776/792/825/830/831/838，baseline 3585189）

Worktree HEAD 35851898608846afd02c57d1b55bfa94138cb86c（= main 3585189）。Unity 6000.7.1f1 built-in RP（無 URP package、無 ACES post）。本 PR 只含證據截圖＋report＋license 全文，**不含任何原始資產檔**（FBX/貼圖未 commit，照 id 787）。

## 鎖定參數（A/B 相同，僅資產家族換）
- 相機 pos (6.0,2.2,-9.0) LookAt (-0.5,1.2,3.0)，FOV 55，1920x1080（100%）/ 480x270（25%，無銳化/調色）
- 佈局：房子中心 (-1,0,4)、樹 (3.2,0,3.5)、雪岸 x=-2.6 五段、清雪路徑、角色 (0.9,0,-1.4)
- Fog ExponentialSquared，color (0.50,0.56,0.70)，density 0.0075
- Ambient Trilight sky (0.24,0.31,0.48)/equator (0.36,0.38,0.50)/ground (0.22,0.24,0.31)，intensity 1.28
- Sun directional intensity 1.6，color (1,0.95,0.88)，soft shadow 0.85，rot (38,-32,0)
- 底部 AO：接觸陰影圓盤 alpha 0.55 色 (0.30,0.36,0.52) + 實陰影
- 曝光：built-in RP 無 ACES post（ArtSample 自訂 shader 未套用）——結論範圍限本次預覽，進正式管線須同機位重拍

## 接觸陰影 AO 圓盤是否進正式管線（id 838 要求寫明）
**不進。AO 圓盤是測試場 cheat**（程序化扁圓柱、alpha 0.55），只為同框比較時給接地參考。B 的接地／輪廓分離有一部分靠它；正式版若拿掉、或改用正式接觸陰影方案，B 接地判詞必須重判，不能沿用本包結論。

## 結果（誠實標 FAIL）
- B KayKit：房子+樹可讀，雪帽/接觸陰影可見；25% 縮圖房子輪廓仍在、樹冠綠塊明顯。僅 provisional 可讀，非定調、非雪三點全過（雪帽邊緣垂落不足，扁球雪帽）。
- A Quaternius：**FAIL（組裝）**。模組牆 FBX pivot/scale 與 2m 網格假設不符（scale 50 後牆體懸空、屋頂缺失），房子不可判讀；Pine_1 葉片全白與雪帽白對白。裁示（id 823/825/831）：不重跑模組拼裝、不反推參數、不買付費 SOURCE、整棟件本輪不開——這是組裝成本放棄對照，**不是 A 風格輸 B**，風格錨未定。
- 雪三點：雪帽厚度/邊緣垂落——兩案皆扁球雪帽、垂落不足；陰影面藍灰——有；底部接觸陰影——有（靠 AO 圓盤 cheat，見上）。

A/B 圖 sha256：
- A100 cdf8a5b78b9d8248c717742439caa8adef6fbe2cb1379c1dd93a8a1cd880dc9a
- A25 b29923dbe222b81de20d7d17df15345d37a9f4341d1c4fa472557de4e5247b84
- B100 b74b54b6b7db29ecd778bca80d508538bd4721f21b914ac0cde161d08d5e4381
- B25 f7d00226939fc861611f418108ecce85d852ddaf8ad350b1cc1647ceeb9dc06d

## Rig/retarget（KayKit Rig_Medium）— 含更正與重取樣（id 828/830）
- 【更正】第一版 rig 五圖（walk＋dig 1-4）sha256 全同 ce14edcc…232d5，取證作廢。根因已查明：clip 綁定路徑是 `Rig_Medium/root/hips/...`，Knight 階層內骨架根叫 `Rig`，SampleAnimation 對不上任何綁定、姿勢不動。重取樣把 `Rig` 改名 `Rig_Medium` 後在 Knight 根取樣，姿勢正常變化。
- 重取樣（本 PR `3585189_rig2_*.png`，劍盾已隱藏：1H_Sword/2H_Sword/1H_Sword_Offhand/四盾；Knight 材質未套貼圖、灰模，照實記）：
  - Walking_A（1.067s）t=0/0.267/0.533/0.800s 四幀，hash 互異（71884daa…/9d40ab11…/f43f9485…/bd6d112a…）
  - Dig（4.667s）t=0.467/1.633/2.800/3.967s（10/35/60/85%）四幀，hash 互異（4be42a98…/2dd080a4…/40d69f2a…/584c6895…）
  - 逐幀 hips 世界座標與取樣時間見 `3585189_rig2_log.txt`
- Root motion 量測：Walking_A 與 Dig 皆為原地 clip——t=0 與 t=end 取樣 hips/root 世界位移 delta=(0,0,0)（scale 0.62），hasRootCurves=False。移動需程式驅動或另找 root-motion clip。
- 骨架：root/hips/spine/chest/head、upperarm.l/r、lowerarm、wrist、hand、handslot、upperleg、lowerleg、foot、toes + IK 控制骨。T-Pose clip 存在。Knight scale 0.62 約 1.6m，頭身比約 1:2.5（chibi）。
- Dig 仍不是可直接用鏟雪 loop：雙手未握鏟（無鏟道具綁定）、姿勢是通用挖掘。缺口工時估（未實作）：上半身 blend 0.5–1 天、雙手 IK 鎖鏟柄 1–2 天、自製 loop 2–4 天。等 r9 viewmodel 方向一起裁。

## Manifest（FREE/Standard 子集，CC0）— license 全文在 licenses/，完整 sha256
| 資產 | pack | tier | license 檔 | license sha256（完整） |
|---|---|---|---|---|
| Wall_Plaster_*/Roof_RoundTiles_4x4 | Quaternius Medieval Village MegaKit | Standard FREE | licenses/quaternius-medieval-village-megakit-standard.txt | ec6fd5004514cb0515a7dc1065f474644d31698861597b32e1745945ffec71de |
| Pine_1 | Quaternius Stylized Nature MegaKit | Standard FREE | licenses/quaternius-stylized-nature-megakit-standard.txt | 120710e542c3ebaf83856c4eb55b4a1e680593b39302eba7fdc5d942dfe78c58 |
| building_home_A_red | KayKit Medieval Hexagon | FREE | licenses/kaykit-medieval-hexagon.txt | 881e50d3629fba90629bedc65e9e6f47cfab3609598c296dcb7f70ea83174360 |
| Tree_2_A_Color1 | KayKit Forest Nature | FREE | licenses/kaykit-forest-nature.txt | 987811fa42c7548ad487324531813b0210ee6d1ebd410089e881820630e3be54 |
| Knight | KayKit Character Pack Adventurers | FREE | licenses/kaykit-adventurers.txt | ae322141814056dda0deea7540d74c41d87aee1da319977cd1bd84ee5a923629 |
| Rig_Medium_Tools/MovementBasic | KayKit Character Animations 1.1 | Free 1.1 | licenses/kaykit-character-animations.txt | 373b159044d1a886ed15f57ca5a7673ba14e2623c460283452705f2056912ed9 |

原始資產檔僅在本地 worktree，未 commit 公開 repo。
