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
