# 菌毯小鎮 freehand-v3 證據鏈修復(下一批前置,2026-12-27)

背景:圓桌 id2024–2029 三夥伴重驗 freehand-v3 整體 inconclusive。
本文件記錄不依賴 pingu 手感裁決、現在就能修的證據鏈缺口修復。
不重跑本批救格、不改已交付 zip、不宣稱 pass。

## 1. PASS-FLOOR 成因(查證結論:dwell 混入,非格均值)

selftest log:`centre 0.643 -> 0.342 -> 0.335`,floor=0.35。

- centre 是**單格** depth,不是格均值:量測點為 grid centre 一格
  (`MyceliumProto.cs` PASS-FLOOR 段,`depth[(gridH/2)*gridW + gridW/2]`)。
- pass 通道有硬截斷:`FreehandV3.cs` FreehandTick pass 分支
  `depth > TierPassFloor[tier]` 才扣,且 `Mathf.Max(floor, ...)`。
  pass2 起點 0.643,扣 0.35*latCoeff(centre latCoeff=1.0)後
  本應截在 0.35。
- dwell 通道**無 floor**,且與 pass 在同一 tick 內接續執行
  (pass 分支後緊接 dwell 分支):快 pass 時 speedFactor=0.25,
  dwellRate 0.45*0.25=0.1125/s,centre 在 footprint 內約 4 tick
  (dt=1/60)漏扣約 0.007–0.008。pass2 結尾 0.342 = 0.35 - dwell 漏扣。
- pass3 起點 0.342 <= floor,pass 分支被 `depth > floor` 擋下
  (passDelta=0),但 dwell 照扣,再降 0.007 到 0.335。
- 結論:判定語意問題——floor 是 pass 通道 floor,不是格深絕對
  地板;舊 log 只印回報值且 hitFloor 帶 +0.06 slack,掩蓋了通道
  混雜。「第三下不做事」的舊宣稱不成立(dwell 仍在扣)。

修復:
- log 分開印判定值(judgeDepth,footprint 進入時 floor 檢查看到的
  格深)與回報值(reportDepth,整趟 pass 後同格格深)、passDelta /
  dwellDelta 分通道、latCoeffPass / latCoeffDwell 原值、entries。
  新 log 行:`PASS-FLOOR-PASS` x3 + `PASS-FLOOR` 彙總
  (含 passChannelBlockedAtFloor)。
- tunable 硬截斷:`passFloorHardClamp`(env
  `MYCELIUM_PASS_FLOOR_HARD=1` 或 selftest 直接切換)。ON 時 blade
  快速(dwellDecayed)dwell 也不得把格深壓到 floor 以下(下限
  `min(現值, floor)`,不回升);慢速/靜止 dwell 仍可清到 floor
  以下,不破壞 dwell 清深。預設 OFF = 預宣告語意不變,下一批
  預宣告二選一定案(模板 floorSemantics 欄)。
- selftest 硬地板驗證格:`PASS-FLOOR-HARD` 段用新 tile
  (buildings[0].patches[6])開 clamp 跑三趟,驗 centre 停在
  floor 精確值、pass3 passDelta=0 且 dwellDelta=0
  (`hardFloorHeld`)。

## 2. Shader fail-fast(id1973/1976)

- `Assets/Resources/shader-manifest.txt` 釘
  MyceliumLayer.shader blob sha1
  `369e466dcd2765d28134115fc1186a20c3659f16`、bytes sha256、
  byte 數與 uniform 清單 `_DepthTex,_BladeUV,_BladeOn`;
  ProtoBuild 每次 build 重生 manifest(計算 git blob sha1)。
- 啟動 `ValidateMyceliumShader()`(FreehandV3.cs,Start 最前):
  逐一 `Material.HasProperty` 驗 uniform;manifest 缺失、shader
  找不到、任一 uniform 缺失 -> log `SHADER-FAILFAST abort
  reason=...` 並 `Application.Quit(3)`。FungalMat 不再靜默
  fallback Standard。
- 負對照:`MYCELIUM_SHADER_NEGATIVE_TEST=1` 注入不存在的
  `_DepthTexMissingXYZ`,必須中止並 log missing-uniforms。

## 3. 截圖管線

- capture schedule 明寫在 `MyceliumProto.cs` `CaptureSchedule`
  (固定時點 25 張,順序固定):spawn、before-scrub、seq x3
  (1.1s 橫刮每 18 step)、contact/arm closeup、depth 四態、
  saw kerf stroke 0..5(事件固定時點,一 stroke 一張,不再同名
  覆寫)、node wither、upgrade 三張、density、spawn-return、
  reset x2。
- 每張 log shot 行帶 shotSeq / scheduleName / scheduleMatch。
- DONE 時產 `capture-manifest.txt`:每檔名 + sha256 + 對應 log
  shot 行,並列 filesPresent / extraFiles(排程外多檔,如舊 run
  殘留)/ aligned;log 印 `CAPTURE-MANIFEST ... aligned=`。
  張數、檔名、log 三者對齊才算 aligned。
- 挑幀規則(供下一批預宣告引用,亦寫入模板):**不挑幀**——
  排程內全部幀皆為證據;幀只能因 manifest 標記 missing/corrupt
  並附理由而排除,且排除理由須在看結果前宣告。同名覆寫、排程
  外多檔、張數與 log 不對齊 = 該批截圖證據 inconclusive,不得
  補造或事後挑選。本批(freehand-v3)截圖不補造。

## 4. Selftest log 表頭與路徑遮蔽

- `HEADER` 行:stage、codeCommit 全碼(build-info,ProtoBuild 由
  env `MYCELIUM_CODE_COMMIT` 寫入;env 可覆寫)、unityVersion、
  seed、dtRaw、dtCapMaximumDeltaTime、selftestDtFixed、
  startMarkerPostId(env `MYCELIUM_START_MARKER_POST_ID`,下一批
  填;未填印 UNSET-next-batch)、preMarkerRuns(env
  `MYCELIUM_PRE_MARKER_RUNS`,marker 前 run 申報)、
  passFloorHardClamp / floorSemantics、evidenceDir 遮蔽、
  captureScheduleCount。
- 自家 log 行不印本機絕對路徑(evidenceDir 只印
  `<redacted>/<dirname>`)。Unity 引擎 preamble 的絕對路徑用
  `tools/redact-log.py` 在打包時遮蔽。

## 5. 預宣告模板

`docs/predeclaration-template.txt`:錨鏈欄位(commit 全碼 /
blob sha1 / bytes sha256 分欄、start marker post id、外部
時間)、dwell 容差與量測起訖定義欄位、floor 語意欄位、
capture/挑幀、shader fail-fast 負對照欄位。
id1978–2022 鎖表欄位(延伸池 / R 上限 / 標示 / epsilon /
overshoot / HUD)無法從 repo 文件確認原文,模板留 TODO;
缺的是鎖表原文(定義/數值/出處 id),跑前須由圓桌原文填入。
註:predeclaration-freehand-v3 有 epsilonK=2,但是否即鎖表
epsilon 未確認,模板明示不得直接沿用。
