# caught_by → checker 分支位置對照（v3.5，基準 commit e372f7a）

方法：AST 抽 s()/e()/issues.append 發射點 + selftest 全程 sys.settrace 行覆蓋。
checker 本機 sha256 3546cde5205b7d819e9225bfca22634c1df76ad7110584076935311d75311932（72129B，與 e372f7a 基準一致）。

## 總帳
- fixtures 99、unique caught_by 83（算術帳，非覆蓋證明，照 id3536-2）
- 靜態發射點 127（code×line 對；index() 動態碼折 1、migration_check 6 點含入）
- selftest 實跑觸及 91 對 / 89 條不同發射行；36 點從未執行
- 89 行中 TEXEL:610 僅正例 synthetic 觸發、無負例 fixture 歸屬 → 負例歸屬 88 行
- 有效分支格報區間 88–91（index() 計 1 邏輯分支=88、計 4 表呼叫點=91），不報單一數字冒充覆蓋

## 拆分（共碼但異分支，83 低估）
- N23：398 registry 查無 vs 400 class 不符（兩 fixture 各打一點，屬真兩格）
- N59：274 census independence vs 503 declared cap（兩 fixture 各打一點）
- SUBMESH_SLOT：577 fail（submesh>slot）vs 623 inconclusive（缺欄）

## 合併（多碼/多 fixture 同分支，83 高估）
- index() line286 一條 duplicate-key 分支供 N39/N51/N52/N53 四碼（呼叫點 289–292 四表）
- line391 同一條件以三元選碼 N34/N60
- KEYSET_MISMATCH 7 fixture → line317 一點；KEYSET_SHIFT 2→315；GEOM_NAN 2→539；
  N22/N4/N56/N71 各 2 fixture → 各一點（387/395/238/520）

## 共發射（co-firing，單 fixture 同時觸發多點、未隔離驗證）
N60 一 fixture 觸發 324/326/391 三點；N24 453+455、N27 482+487、N34 384+391、
N61 240+516、N68 364+370 各一 fixture 觸發兩點。caught_by 只驗碼存在，
共發射點彼此未隔離，任一點壞掉可能被另一點遮蔽。

## 從未執行 36 點
無 fixture 的碼：BAKE_COND(242,507) BAKE_REOPEN(246) CENSUS_META(278) ENTRY_ROUTE(524)
EVIDENCE(603) META(268,270) SLOT_DIM(526) TEXEL(606)。
有 fixture 但該點未打：GUID_FORMAT 621、INPUT_CLOSURE 562、MIGRATION_KEYSET 116、
MIGRATION_MATERIAL 108、N1 298、N10 427、N11 442、N18 424/440、N25 490、N27 416、
N29 266、N32 344、N33 457、N41 471、N47 379/419、N57 505、N61 512/530、N65 600、
N68 362/368、N70 339、N71 522、SUBMESH_SLOT 579。

## 結論
內容格維持 inconclusive。下一步建議（v3.6，非本輪改 checker 以免 hash 分叉）：
selftest 輸出加 per-fixture 發射行歸屬、拆共發射 fixture、補 8 個無 fixture 碼或明文 declared 上限。
帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放。
