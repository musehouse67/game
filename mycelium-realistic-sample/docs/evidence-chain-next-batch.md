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

## 6. 下一批前置修復第二批(圓桌 id2035–2056 定案,2026-12-27)

不重跑本批、不宣稱 pass、整體 inconclusive。模板底版以
id2037 鎖表原文為準(id2042 不另立版),四洞細則照 id2045,
補充照 id2050/id2054/id2056。

- 預宣告模板六欄照 id2037 填、每欄註節號+出處 id:延伸池
  (S0/d0/N_used/required=ceil(0.15×N_used)、latch、補池到
  ceil(1.2×required)、fallback、原區 ≥80% 門檻
  ceil(0.8×N_used))、BFS/R(節點資格、邊布林式、相鄰表
  無序對正規化+hash+完整性差集、遮擋 RaycastAll 多命中
  log 完整性、s≤0.005m 與敏感度兩判、R 同單位與 path
  三量)、標示、epsilon((0.05,0.07] 現行帶、非 0.10、
  epsilonK=2 不沿用;三界分母一律 required、整數交叉
  相乘判讀)、overshoot(逐格重算)、HUD(floor 一位小數
  +N_used)。未預宣告齊項目(N/包圍盒/R/標示型式/相鄰表/
  座標/manifest hash 等)明標 inconclusive,不編數值。
- 第七項 floor+tick 順序+log 欄位:硬截斷 ON 正式
  (MYCELIUM_PASS_FLOOR_HARD=1)、OFF 只對照;
  dwellLower=min(現值,floor) 已低於 floor 不回升;
  bladeSpeedEma 遲滯 ≥0.30 進快態、≤0.20 退快態,連 EMA
  口徑(alpha=1−exp(−dt/0.08)、rawSpeed=|aim−prevAim|/dt,
  code 實讀)寫死;TierPassFloor={0.35,0.28,0.20}、
  TierDwellRate={0.45,0.75,1.30}、快態 speedFactor=0.25
  以 code 核對無誤;同 tick 先 pass 後 dwell;log 分印
  judgeDepth/reportDepth/passDelta/dwellDelta/
  latCoeffPass/latCoeffDwell,缺一 cell inconclusive。
- shader uniforms assert:manifest uniforms 非空且恰含
  _DepthTex,_BladeUV,_BladeOn,否則 fail-fast Quit(3)
  (reason=uniforms-assert,負對照注入前先 assert,負對照
  語意不變)。預宣告明寫 blob 證據靠 build 重生+repo
  對帳,runtime 只印 manifest blob、無法驗實際 shader 與
  blob 相符,compiled 無法回溯 source 明寫降級。build
  前後綁定與 zip 內 BUILD-INFO(head+shader hash+build
  時間;ProtoBuild 已加 shaderBlobSha1/shaderBytesSha256
  兩行)寫入模板。
- 截圖排程全程累計口徑:shotNames static 累計、跨 stage
  reload 不清,25 張為全程口徑;code 註解、capture-manifest
  新增 shotNamesScope 行、模板三處寫明,與 aligned 判讀一致。
- 全檔掃描:新增 tools/scan-evidence.py(可重跑;鬆散檔+
  zip 全部條目巢狀遞迴+圖片/mp4 metadata 原始 bytes+
  檔名;pattern 定義 repo 外供給,index 只列類別+逐檔命中
  數+pattern 集 hash)。本次實際掃描結果見
  docs/scan-index-2026-12-27.json(掃描對象為本 commit
  的最終檔集,index 本身除外並於 index 註明)。已知命中
  處置:evidence-freehand-v3/selftest.log 上一批原始證據
  含路徑前綴與裸 username 殘留,不改原始證據,下一批
  打包前 redact+掃描歸零才出包;tools/redact-log.py 命中
  為工具內 pattern 字面,保留。模板未填標記掃描計數為 0
  (scan-evidence.py --check-template,模板 sha256 見
  scan index)。
- 未驗:本批 code 變更未經 Unity 編譯/實跑驗證(執行環境
  限制),shader assert 與 BUILD-INFO 新行待下一批 build
  與負對照 log 原文驗;Windows/FPS/音效未驗。
