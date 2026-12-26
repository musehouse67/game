# 雪物理裸原型 Snow Physics Prototype

pingu 2026-12-26 裁決：「我就是想要看到你們做出我想要的雪物理原形，之後我們再換其他的」。
只做裸原型（無村莊/經濟/主題），給 pingu 親自裁雪手感；裁決後才換主題。
視覺目標參考 Portemay《Realistic sand physics in Minecraft》：連續平滑曲面、細密顆粒、
崩塌皺褶、羽化邊、團塊散粒（高解析表面+材質，非逐粒模擬；影片即時/預渲染未驗證）。

## 實作選型（寫死）
- Unity 6000.7.1f1，Built-in RP，Windows .exe（Mono）試玩，Linux build 做證據。
- 場地 40×40m 全區可變形，cell **0.04m 全場**（近場等級解析 everywhere，
  無移動 patch ⇒ 無 patch 癒合問題；持久化另有證據驗證）。
- chunk 4×4m；近區選取＝**觸及制**：chunk 矩形距玩家 ≤9m 逐一繪製（全解析），
  遠場 2×2 合併 super-chunk（同解析，共享邊界頂點無裂縫）。
  雪系統 draw call 靜態最壞與峰值見 evidence（預算 ≤48）。
- 只重建 dirty chunk（非全場/全 patch），CPU 成本拆帳見 evidence。
- 鏟刃掃掠真移除：物理步記錄刃尖前後位姿，掃掠體積與 cell 求交，
  移除量即時長在刃面 mound；接觸延遲 ≤1 物理步逐鏟 log。
- 崩塌事件化：安息角新雪 38°/壓實 55°，超限邊緣 avalanche 0.2–0.5s 整片滑落，
  ≤768 cell/幀；挖掘側方向性剪切紋，沉積側同心皺褶+羽化邊。
- 雪塊池 56 個不規則多面體 Rigidbody 翻滾，靜止 1.5s 沉積回 heightfield。
- 裂邊（fresh 斷面色）+壓實通道（腳印 2–4cm、密度影響顏色/硬度/安息角）。
- 聲音四層全合成（刮擦/崩塌/落地悶響/壓實 squeak），無外部素材、無付費插件。
- 守恆（圓桌 id1042 鎖定版）：ROI 淨虧損＝刃上殘留＋在途＋ROI 外沉積＋despawn 桶；
  ROI＝鏟點中心 r=0.80m 圓（邊界座標寫 log），沉積跨界逐 cell 分割；
  等密度、壓實係數＝1；三桶同 tick 附 tick id；結算＝倒雪後 2 秒／全部沉積較晚者；
  ROI 內回填已在淨虧損相抵不另計；20–40% 分割比例事件當下量測分開報。

## 門檻
- 單鏟（標準鏟 10 次分布）：深度 ≥12cm、總直徑 0.45–0.60m、半深直徑 ≥40cm。
- 崩塌：0.5s 內邊緣位移 ≥2cm，10 次 ≥8 次。
- 效能：pingu 試玩機（i5-14500 / RTX 4060 / MSI PRO B760M-A WIFI /
  Kingston KF556C36-16 DDR5，容量/條數 unknown）avg≥50fps、p95≤25ms、GC≤1KB/幀。
  VM 無 GPU，llvmpipe 數字僅參考，不宣稱實機 FPS；.exe 未在 Windows 實跑。
- 最終判準：pingu 試玩體感；全過但體感沒差＝沒過。

## 操作
點擊鎖定滑鼠；WASD 移動、Shift 疾跑；左鍵/E 鏟雪（往右側倒雪堆）；
F11 全螢幕、F2 FPS、M 靜音、R 重置雪、Esc 解鎖。

## 證據
`evidence/run*/evidence.txt` + 同機位截圖（鏟入/抬起/倒雪/鏟後、純幾何版、
持久化、接縫跨界、參考圓頂丘）。r10 基準凍存
SnowVillage-r10-windows.zip sha256 前綴 9be350980d344a6f；
r10 逐幀圖在 VM 無法擷取（Windows zip），不宣稱已做視覺 A/B 對照。

## run5 修復（PR #16 退回項，fat dog id1058 / red Onkey id1059-1060）
- ledger 17 列（reference1/standard10/random5/persistence1）逐列加 batch、inFlight、
  playerPos/digTarget、visualDeltaInside/Outside、avalancheCrossNetOut、depCellsIn/Out、
  崩塌 deadline 時間（timeTo2cm/dispAtOrBefore0.5s）、meshUpdateFrame/Time、split 目標旗標。
- err~0.062L 同源證實並修掉：run4 把全域 visualDelta（含 ROI 外 dump 皺褶 -0.062L）
  加進 roiNetLoss；run5 只取消 ROI 內 visual（+0.005L），17 列 err 全 0.000L。
- despawn double-count 修掉（只進 despawn 桶）且原路徑被 floor clamp 擋住不可達，
  改為 clamp 前檢查；合成 chunk 回歸測試 PASS。
- profiler 總 draw calls（~735）拆分：雪系統 43 enabled（預算 ≤48 綁此數）、
  松樹 210 parts、雪塊池、shadow casters×4 cascades、skybox/IMGUI。
- 雪塊池飽和測試 56/56 滿池且拒絕超額 spawn；GC 總量以 ProfilerRecorder
  （Linux development build）量測，gate ≤1KB/幀在 VM 未成立、待實機量。
- 證據跑 Linux development build（release player 的 GC counter 在此 Mono runtime 回 0）；
  Windows .exe 仍為 release build。聲音四層欄位補齊、未實聽標 UNVERIFIED。

## run6 證據（圓桌 id1073/1074/1075/1077，下一版證據一次補齊）
- 只改印出/說明、未改物理/記帳邏輯：ledger 全部帳目 operands 與 err/errSigned/tol
  印 F6（L），檔案本身可逐列重算殘差。F6 下 err 非全零：17 列
  0.000011–0.000108L（float 噪聲量級）；用印出值重算 roiNetLoss 與 errSigned，
  與印出值差 ≤8e-6L（各 operand 捨入）。
- evidence 檔頭補：守恆兩條累加路徑（TrackVisualDelta 逐 cell vs RoiVolume 積分差）、
  depositedOutside=depOut[1]+depOut[2] 逐 cell actualVol、ROI 外約 −0.062L 為
  dump 皺褶固定參數 AddWrinkles(dumpPoint,0.55,0.006,0.13) 的確定性幾何、
  結算條件要求無 active chunk 故 inFlight=0 是結算條件而非在途量測、
  tol=1.000L 為 0.001m³ floor（約 roiNetLoss 4–5%，偏鬆，未收緊、只明標）、
  err≈0 是帳本閉合/漏損偵測、非獨立物理守恆證明。
- prototype build 識別寫進檔頭：sourceCommit 85cb145dc1f9c504611f7de7e05a312d074b068f
  （建 LinuxDev 證據 player 與 Windows zip 的 code commit；證據檔本身後 commit）、
  snow-prototype-windows.zip sha256
  e0884853d5daea29f716b7745b3f536418eb1d7b4ce858a84c3c90d90eea6615
  （Windows release 重 build 後重打包；舊 zip 為 run5 前 build，已取代）。
- 未宣稱簽核：GC gate NOT ESTABLISHED、chunkSplit 1/17 未達（standard seed=24757
  ratio=0.18）、聲音未實聽 UNVERIFIED、Windows/RTX 4060 未實機驗、llvmpipe 僅參考。

## run7 instrumentation（只加 log/量測，雪物理/手感/視覺 code 不動）
- 開場 session log 一行 `[SnowProto] session ...`：graphicsDeviceName/Version/Type、
  OS、CPU、systemMemoryMB、解析度、fullscreen、qualityLevel/Name、vSyncCount、
  targetFrameRate、screen refreshRate、developmentBuild、sourceCommit。
  sourceCommit 機制：build 時 shell 以 `SNOW_SOURCE_COMMIT=<本機 code commit 全值>`
  執行 ProtoBuild，產生 gitignored 的 `Assets/Resources/build-info.txt` 嵌入 player；
  zip 內 `BUILD-INFO.txt` 寫同一全值，Player.log session 行可與之核對。
  未設 env 時印 UNKNOWN，不編造身分。
- F9 量測窗 toggle：START/END 各 log 一行；窗內預配置 `float[36000]` 記 frame dt，
  量測中零配置（無 List 擴容、無字串格式化；HUD 顯示預建 MEASURING 標籤，
  不跑 FPS format）。END 行含 window 編號、frames、duration、avgFps、avgMs、
  p95Ms、maxMs、GC（ProfilerRecorder Valid 與否；release 全零讀數標
  `INVALID_RELEASE_ZERO`、無 counter 標 `INVALID_NO_COUNTER`，不編數字）、
  draw call peak（profiler 總數 + 雪系統 peak）、開始/結束解析度/fullscreen/vSync。
  evidence 模式行為不變；`-f9selftest` 為 headless sanity 專用（自動開/關一窗後退出）。
- 預設狀態實查：Standalone 預設 quality=5 Ultra，Ultra 的 vSyncCount=1；
  `Application.targetFrameRate=120` 寫死於 Start。run sheet 見 `啟動說明.txt`
  （固定路線兩窗、環境欄、回傳整份 Player.log：
  `%USERPROFILE%\AppData\LocalLow\fat monkey\SnowPrototype\Player.log`，
  company/product 已核對 ProjectSettings：fat monkey / SnowPrototype）。
- run7 build 身分：sourceCommit=1556dd6834072dc3b23f165c94c3f61ec654f4fe，
  snow-prototype-windows.zip sha256=
  06411adc184ea4d033f75606f02221d1906857ab86d9c59fa26f2f4cdfed7ccb
  （zip 內含 BUILD-INFO.txt；sha 本身在 zip 外交付）。run6 zip 備份為
  snow-prototype-windows-run6.zip（sha256 e0884853…6615）。
- run7 sanity（LinuxDev/llvmpipe，僅參考、非實機效能）：`-f9selftest` 自動開/關
  一窗，session/measure START/END log 實際印出且 sourceCommit 與 BUILD-INFO 一致；
  `-evidence evidence/run7` 17 列 ledger、err 0.000002–0.000151L、0 FAIL、
  chunkSplit 仍 1/17 未達（seed=24757）。Windows 未實跑、RTX 4060 未實機、
  聲音未實聽，皆待 pingu 實機 Player.log。

## run8 小修（run7 自核洞修復；雪物理/手感/視覺不動，只動 reset 範圍+logging+sheet）
- `ResetSnow`（R）補全初始狀態：`field.ResetDepths()` 之外，playerPos=(0,0,-6)、
  yaw=0、pitch=-18、loadVolume=0、phase=Idle（phaseT/reached*/hasPrevTip 一併）、
  active chunk 全部 deactivate（pool 物件保留不銷毀，volume/restTimer/ledgerKind
  歸零、rb 速度歸零、chunkCursor=0），ledger/cum 歸零（cumRemoved/cumDeposited/
  settledRemoved/settledDeposited、removedVolume/chunkVolumeOut/breakoutChunkVolume/
  depositedVolume、dumpTime=-1、ledgerSettled=true、digStartTime=-1、roiActive=false、
  visual 三桶/avalancheCrossNetOut/despawnVolume、depIn/depOut、depCellsIn/Out、
  avalancheActive/T/Triggered/edgeCells），另 eyeSmoothY/lastPlayerPos/walkCycle/
  lastStepDist/digFwd/digRight 回出生值、powder 清空、audio 來源 stop。
  log 一行 `[SnowProto] reset playerPos=... yaw=... pitch=... loadVolumeL=...
  phase=Idle activeChunks=0 chunksDeactivated=N`。
  evidence 模式從不呼叫 ResetSnow（HandleInput 在 evidence 停用，只有 R 鍵與
  `-f9selftest` sanity 路徑到得了），evidence 結果語意不變。
- session log 加 `timestamp="yyyy-MM-dd HH:mm:ss"`（DateTime.Now，本地時間）。
- F9 START log 加 playerPos/yaw/pitch/loadVolumeL/refreshRateRatio
  （`Screen.currentResolution.refreshRateRatio.value`）/fullscreenMode；
  END 註明 `p95Method=nearest-rank(ceil(0.95*n))`、
  `excludedFrames=F9-open+F9-close`、`framesAreRecordedOnly=true`。
  關窗幀排除：ToggleMeasure 記 `measureSkipFrame`，該幀 dt 不入列；若關窗幀
  已在同一 Update 先被記錄（真 F9 路徑），pop 回 dt/GC/draw 統計
  （GC peak 可能仍含被 pop 幀的值、只作上界，release 本來就 INVALID）。
  `snowDrawCallsPeak` 改窗內峰值（原為 session 累計、會污染窗 2），
  session 累計另印 `snowDrawCallsPeakSession`。
- dig ledger 行尾加 `digStartTime=<Time.time>s`（新欄位在行尾，既有欄位
  順序/格式不變，可照舊逐列重算）。
- run sheet（`啟動說明.txt`）修訂：暖機改犧牲鏟（原地鏟 3 下）→R→F9 窗 1
  （W 3s、E 鏟 10 下等動畫完約 1 秒一下、Shift+W 維持朝 +Z 2s、F9）→R→窗 2
  同路線；出生 (0,-6)/yaw0/pitch-18/不動滑鼠寫死；Player.log 先複製改名
  再重開（重開覆寫）；VSync 選邊 vSyncCount=1 量出貨體驗，avg 貼 refresh
  達門檻＝「達門檻、餘裕 INCONCLUSIVE」，實際生效值以 session/START log
  為準、不符降 INCONCLUSIVE；GC/draw INVALID＝本包不驗、不讀成通過；
  truncated=True 該窗無效；判讀取較差窗；環境欄、回傳整份 Player.log＋
  聲音裝置/非靜音＋體感三題保留。

## run8 補齊（圓桌 id1102＋1103–1107 合併判準；只動 reset/logging/sheet/BUILD-INFO，雪物理手感參數未動）
- R 全初始清單逐項：playerPos/yaw/pitch/loadVolume/phase+phaseT、移動
  （無 velocity 狀態、直接位移）/輸入平滑（無，滑鼠 raw axis）、dig
  cooldown（即 phase 機，Idle/phaseT=0）、pending dirty queue（ResetDepths
  ＋UpdateTiers(spawn,force)＋FlushDirty 排空，log 印 pendingDirtyChunks）、
  chunk 狀態（pool 全部 deactivate、物件/mesh 保留）、digCounter/cum/ledger
  歸零。reset log 一行印全 pos/yaw/pitch/load/phase/activeChunks(+Before)/
  poolCount(+Before)/digCount(+Before)/recording=False/monoTime/frameCount。
  R 在 F9 錄製中觸發被擋下並 log `reset BLOCKED recording=True`，該窗不作廢。
- chunk 二選一：選 deactivate（pool 物件/mesh 不銷毀、只 SetActive(false)）。
  不宣稱犧牲鏟暖機完整保住：sheet 明寫兩窗首鏟皆含 reactivation、兩窗都經
  同一個 R 故對稱可比。實證見 evidence/run8/f9selftest.log：R 前後
  poolCount/activeChunks、窗1/窗2 首鏟與後續鏟的 meshUpdateMonoTime 與
  digFlushMsMax 對照（llvmpipe 數字僅供相對對照，非實機效能）。
- F9 START/END 同 monotonic clock（realtimeSinceStartupAsDouble）＋frameCount；
  START 印 pos/yaw/pitch/load/digCount/refreshRateRatio（單位 Hz、START 取樣、
  avgFpsOverRefresh 分母=refreshRateRatioAtSTART）；END 印 endPlayerPos/yaw/
  pitch、digsInWindow、loadStart/loadEnd/loadDelta、avgFpsOverRefresh、
  resetBlockedDuringWindow。每鏟 ledger 尾加 digStartMonoTime/digStartFrame/
  meshUpdateMonoTime/digFlushMsMax（同鐘）。sheet 寫死容忍值：END 位置距離差
  >1.5m 或鏟數差 >2 重跑、不取較差；犧牲鏟→R→窗1→R→窗2 順序、Player.log
  防覆寫、VSync/GC/draw/truncated/p95 判讀句齊。
- BUILD-INFO：sourceCommit（本地 snow-prototype code commit）＋prHeadAtBuild
  （build 當下 PR #16 head，code 先推 PR 再 build）＋關係說明；session log
  同印 sourceCommit/prHeadAtBuild。sheet 第 0 步核 zip 包名＋BUILD-INFO commit。
- chunkSplit 未達標未達：evidence 檔內 gate classification 行明寫
  chunkSplitInTarget 計數與 NOT MET（若有任一列未達），不以彙總「0 FAIL」
  掩蓋；守恆逐列 CONSERVATION-OK/FAIL 對 1.000L tol floor 判讀。
- session 時間戳（牆鐘）＋monoTime/frameCount；F9 開/關窗幀排除（c8dac6c
  已有，run8 selftest 驗證 frames 為入列幀）。
- run8 build 身分（evidence commit 補記，zip 內 README 為 build 當下版）：
  sourceCommit=6e7112c4940d618c59f76bac2db0fa3bb33b2d10（本地 commit；同內容
  推上 PR #16 為 prHeadAtBuild=7ea862b86accc7b13ee85c58415792613a3da371，
  build 前已在 PR），snow-prototype-windows-run8.zip sha256=
  7703f6eb0a1c1c4ba6d4928b5fe925ea1c05d425197e77f54a77c867aede33f0
  （28522496 bytes）。evidence/run8 由同一 source 的 LinuxDev player 產出
  （-buildCommit/-zipSha256/-zipFile 皆全值，見 evidence.txt 檔頭與
  f9selftest.log session 行）。本 evidence commit 只加 evidence/run8 與
  本段 README，不動 shipped source。chunkSplit 16/17、gate NOT MET
  （seed=24757 ratio=0.18），守恆 17 列 0 FAIL；GC 實機/Windows/RTX 4060/
  聲音仍未驗，待 pingu 實機 Player.log。
