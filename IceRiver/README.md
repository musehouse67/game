# 破冰長河 IceRiver — Zone 1 垂直切片

Unity 6000.7.1f1 LTS。規格：`../ICE-RIVER-SPEC.md`，實作裁決：`../ICE-RIVER-BUILD.md`（衝突以 BUILD 為準）。

## 玩法
拖曳畫裂線破冰（點按＝敲擊），冰塊漂向收集籃換冰晶；商店 3 軌×3 階
（破裂寬度／裂線長度／破冰船）；破冰船自動化三重鎖（75% 上限、前線拴繩、
閒置停機、不破厚冰、不破最後一格）；150 格（10×15）清完通關。
Esc／選單鈕暫停，回主選單永遠可達。M 靜音。

## 建置（batchmode）
```
unity license activate --personal --accept-eula   # license 會掉，build 前先跑
~/workspace/unity/run-unity.sh xvfb-run -a <Unity> -batchmode -nographics \
  -projectPath IceRiver -executeMethod BuildScript.BuildLinux -quit
# BuildWebGL 同理（約 19 分鐘，RAM 緊，勿平行重活）
# BuildScript.SelfTest 跑純邏輯 gate 檢查
```
場景由 `BuildScript.MakeScenes` 生成（Boot/Slice 各一個 bootstrap 物件），
格網/UI/音效全程式生成；中文字體為 NotoSansCJK TC subset（94KB）。

## 已驗證（2026-12-22）
- SelfTest 13/13 PASS（牌組 118/18/8/6、拖曳、滿清 150、經濟、船三重鎖、存檔往返）
- Linux build exit 0；bot 全程通關 150/150（手動 144＋船 6，auto 4%），截圖自檢
- WebGL build exit 0，7.8MB（Brotli + decompression fallback）
- 未驗：真人手感/節奏（G1–G3、G8 等 pingu 試玩）、WebGL 瀏覽器實跑

## 已知裁決偏差（待 Onkey 確認）
- Crystal 冰晶 +15→+5：BUILD 經濟表自相矛盾（118+54+120+12=304 ≠ 185–205），
  +5 時總收入約 234，商店 442 仍買不完。
- Built-in RP + legacy Input（未用 URP/InputSystem/TMP）：避開套件匯入成本，
  功能等價；冰格用 combined mesh + vertex color（1 draw call）取代 instancing。
- SliceConfig 為 static class 非 ScriptableObject（同為單一調參來源）。
