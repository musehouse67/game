# 除雪山村 SnowVillage — 垂直切片

Unity 6000.7.1f1 LTS。規格正本 `../docs/SNOW-VILLAGE-SPEC-v1.md`（v1.1），
實作對齊紀錄 `../docs/SNOW-VILLAGE-SLICE.md`。

## 玩法
第一人稱徒步鏟雪：左鍵鏟、按住右鍵推、Q/F 撒鹽、B 商店。主街 8 段
逐段開通到車站（可玩遮罩 477m²≈480 粗格），村民隨開通出現。第 4 段
開通後夜間再降雪、之後每 150s 一場：鹽效 180s 內不回積、過期後回積、未撒鹽
薄層回積、半清凍厚。商店三項：寬鏟 15／鹽袋 20／巡邏除雪機 24 柴火束
（不可駕駛，沿你開通的路巡邏清回積薄雪＋自動撒鹽）。Esc 暫停，
回主選單永遠可達。M 靜音。

## 建置（batchmode）
```
unity license activate --personal --accept-eula
~/workspace/unity/run-unity.sh xvfb-run -a <Unity> -batchmode -nographics \
  -projectPath SnowVillage -executeMethod BuildScript.BuildLinux -quit
# BuildWebGL 同理；BuildScript.SelfTest 跑純邏輯 gate
# 玩家參數：-snow-bot、-snow-shotdir <dir>、-snow-menushot <dir>
```
場景由 BuildScript.MakeScenes 生成；村莊/雪面/UI/音效全程式生成；
中文字體 NotoSansCJK TC subset。
