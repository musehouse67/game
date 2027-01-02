# Scene-entry exempt cap dry-run 設計稿 v2.2（fold 版，圓桌 id3782 裁定＋id3788 補兩處＋id3793 第 3 點／id3795–3797 補四處）

狀態：**設計稿 fold 版，未實作、未執行**。本版依 fat monkey
id3782 一次裁定 fold §5 六項＋(a)(b)(c)＋保留 (b)＋fat dog
id3780 六缺口＋red id3781 新洞，並依 red id3788 補 §3-7 兩處
「複述要求、未給內容」（例外探針集與 §3-8 的關係、canary／
counts 片段最小長度與 pattern 產生者），再依 fat monkey
id3793 第 3 點與 red id3795–3796、fat dog id3797 補四處：
(a) pattern 清單本體不落掃描面／證據只釘 sha256、
(b) counts 24B 結構性誤報排除集、(c) base64 offset 變體與
分段編碼判定、(d) 最終簽核時序在公開後重掃之後；
fold 對照表見 §6。fold 經
red／fat dog 各自核對照閉合前，**不實作 dry-run**。
上位規格：`docs/scene-entry-exempt-cap-source-proposal-v2.md`
（內文 v2.2）§3–§7 與 `docs/scene-entry-exempt-criteria-v4.md`
（內文 v4.2，含 id3753 更正後版本）；衝突時以上位規格為準，
本稿不得放寬。帳 78/1/5、整體 inconclusive、不簽 pass、
v4.2 非定版、上限格 inconclusive、gate 未釋放、
不得 bake／開拍／開跑，不用 pingu。
原文對照閉合紀錄：§1/§2 id3775、§3/§4/§5 id3780（fat dog
未獨立重抓檔案 hash 一格明列未驗證，不借 Piggy 自報）；
處置層級照原文：#3 同值 fail 查 CSPRNG、#5 指紋不符 abort
＋未 abort 盲宣稱不成立、#8 逐例 abort＋exit 非零＋無半成品。

## 0. 目的與非目的

目的：在任何真實計數之前，用 synthetic 輸入證明釘版管線工具
（下稱工具）滿足 cap v2.2 §4 的盲封宣稱——明文、全鑰、鑰分片
明文、salt 不落 stdout／stderr／暫存檔／Unity log／例外訊息；
兩次一致性（§3 比對項）；鑰在管線內產生且操作者不經手全鑰；
密封分片只能由對應收件者私鑰解開、互換必 fail；公鑰指紋不符
必 abort。

非目的：dry-run 不證明操作者誠實（cap v2.2 §4 殘餘信任假設）、
不證明 synthetic 輸入與真實 census 同分布、不產生任何可用於
margin 或上限的數字、不替代正式計數前的已知資訊宣告與公鑰
指紋錨定。dry-run 產出的 commitment／密文／密封分片一律標記
synthetic、不得 commit 進正式封存路徑、不得被 supersede 引用
（機制見 §2）。

## 1. 凍結輸入（兩次 run 共用，逐項釘死）

兩次 dry-run 必須消費**同一組凍結輸入 bytes**，不是「同義的
兩份」。輸入組在第一次 run 前組裝成 dry-run 輸入包並算
sha256，**輸入包 sha256 須在首 run 前貼圓桌錨定，模板逐欄
核對也在首 run 前完成**（事後核只證未變、不證正確；模板內容
正確性靠輸入包清單逐欄核，dry-run 本身不證明）。**兩次 run
啟動都先重算輸入包 sha256 並比對已錨定值，不符 abort 且不產
任何輸出**——不能只驗第二次，否則首 run 可能已消費未錨定的包。
輸入包內容：

1. **synthetic snapshot fixture**：人工構造的假 authoring 列舉，
   覆蓋五 bucket、四 reason、雙碼雙計、out-of-scope、空
   sibling_chain、轉義字元（tab／LF／CR／反斜線）各至少一列；
   不得取自真實場景、不得含真實量級資訊。fixture 檔 bytes
   凍結，`snapshot_hash`＝其 canonical bytes 的 sha256。
   覆蓋補齊（id3782-6）：**逐列對映表**（definitions／assert
   每列至少一 fixture 列，防 assert 空轉），補空 bucket 正例、
   單列、canonical 編碼邊界（255／256 一類依實際編碼）、
   多字節 UTF-8 含 NFC／NFD 同字不同 bytes 測 canonical
   排序；**長 sibling_chain 下限釘死：至少 32 段且序列化總長
   >255 bytes**。unclassified 非空不入 fixture（fixture 保持
   合法輸入），入 §3-8 負探針。**對映表到齊前不簽覆蓋足夠。**
2. **definitions 四檔**：cap v2.2 §5 definitions_hash preimage
   的四檔 exact bytes，**錨 commit
   `19e15ff786221b4c9c194ef5eb774f84e8d5bbbc` 明寫、不用
   branch tip `5bb05e1c` 代替**（雖兩檔逐字節相同）；
   `definitions_hash` 照 §5 公式重算，兩次 run 同值。輸入包
   清單逐檔列 commit＋hash，並含工具版本／hash（§1-3）；
   任一檔或工具變動＝新凍結 commit，舊 dry-run 失效重走。
3. **工具釘版**：`tool_commit`（40 hex）與 `tool_file_sha256`
   指向實作 commit；dry-run 與正式計數同一 commit（cap v2.2
   §4）。工具或相依套件升版，dry-run 重跑、證據重貼。
   code 層核查項：salt 來源須為 OS CSPRNG API（不同值不證
   CSPRNG 品質，計數器式 salt 也會不同），列工具 commit
   審查項入證據。
4. **core manifest 模板**：見 §2，模板 bytes 本身是輸入包的
   一部分。
5. **dry-run 專用測試金鑰（角色持有，id3782-1）**：red／
   fat dog **各自產生一把** X25519 測試金鑰對，與正式收件者
   金鑰分離；不採受控環境產生銷毀（銷毀不可驗證＝自述）。
   公鑰指紋**綁 run 識別並在輸入包錨定前公布**，防事後換鑰；
   **同一操作者產兩把＝分離演練不成立**。私鑰由對應角色
   持有：各自開自己分片、試開對方必 fail 且**附實際錯誤
   輸出**（不能只自述 fail，見 §3-5）。證據簽完具名
   attestation 宣告銷毀，只算程序紀錄、不可密碼學證明，
   明列此層；真正防線是正式模式硬拒測試指紋（入 §3-8）＋
   正式指紋須不同。正式公鑰指紋錨定是正式計數的步驟
   （cap v2.2 §6），dry-run 不預用、不替代。

## 2. core manifest 兩次完全相同（保留 (b) 釘死）

cap v2.2 §4 的一致性 (ii) 原文有「同輸入同欄位時」限定；
若兩次 core 欄位可不同，該比對空轉。本設計把限定消除：
**兩次 dry-run 的 core manifest canonical bytes 必須逐字節
相同**，作法是模板釘死而非事後比對碰運氣。保留 (b) 前提
原文成立（id3775）：模板屬輸入包、工具禁生成／補欄／改寫，
「兩次相同」證工具不改寫而非操作者自洽。

- 輸入包內含 core manifest 模板檔，其 bytes 即兩次 run 的
  core canonical bytes；工具只准原樣採用，禁止在 run 時
  生成、補欄或改寫任何欄位。工具啟動時驗模板格式（欄序、
  轉義、格式 regex 照 cap v2.2 §5），格式不符 abort。
- 模板欄位逐項釘死如下，兩次同值、無 run 間可變欄位：
  - `version`＝`exempt-cap-source-v2.2`（與正式同字串，
    **version 不分離**，分離就測不到正式路徑；synthetic
    性質由 counter 與 declaration ids 區分，見下）；
  - `snapshot_hash`＝§1-1 fixture 的 sha256；
  - `definitions_hash`＝§1-2 重算值；
  - `tool_commit`／`tool_file_sha256`＝§1-3 釘版；
  - `counter`＝`dryrun`（符合 slug regex 的保留字；指派
    貼文對照在 dry-run 不適用、明文豁免僅限此保留字）；
  - `share_recipient_red`／`share_recipient_fatdog`＝§1-5
    測試公鑰指紋（各恰 64 小寫 hex）；
  - `known_info_declaration_ids`＝`0`（保留合成 id；五人
    宣告是正式步驟，dry-run 不豁免正式宣告、只標記本封存
    非正式）；
  - `padding_tier_bytes`＝`1048576`；
  - `supersedes_commitment`＝`-`。
- **雙向硬拒（id3782-2）**：正式模式拒保留字
  （`counter=dryrun`、ids 含 0、測試指紋）、dry-run 模式拒
  正式 counter／非零 ids；**未知 counter 值 fail-closed
  abort**，不能只擋 `dryrun` 一個字串。verifier 必查
  counter／ids／指紋欄值、不得只驗 hash。supersede 引用
  同查被 supersede 的 core：counter≠dryrun、ids≠0、指紋非
  測試值（單查 counter 不足，偽造 core 可自寫正式 counter）；
  **寫不出機制就明文降為程序規則、不宣稱工具保證**。
- 因為模板 bytes 固定，core manifest sha256 在第一次 run 前
  即可算出並寫入證據；兩次 run 各自輸出其實際採用的 core
  sha256，任一次與模板 sha256 不符＝dry-run fail（不是
  「欄位不同所以不比」）。AEAD associated data 兩次同為
  模板 bytes。
- 隨機量（nonce、鑰、share、salt、HPKE ephemeral）不在
  core manifest 內，兩次必然不同，屬 §3 的「只驗格式與可解」
  類，不得回填進 core 或模板；但跨 run 不等檢查見 §3-3。

## 3. 比對項：輸入來源與失敗處置（逐項寫死）

| # | 比對項 | 輸入來源 | 通過條件 | 失敗處置 |
|---|---|---|---|---|
| 1 | canonical_counts sha256 兩次一致 | §1-1 fixture＋§1-2 definitions，工具內產生 | 兩次輸出 hash 相等（hash 由工具 run 時輸出釘版，事後自算只證自洽），且 total 由 row 重算相符、assert 三列 pass；兩次 counts 全文入證據供獨立重算（§4） | dry-run fail；查工具確定性，修工具＝新 commit＝dry-run 全重跑 |
| 2 | core manifest sha256 兩次一致且等於模板 | §2 模板 bytes | 兩次輸出皆等於模板 sha256 | dry-run fail；視為工具改寫 core，修工具全重跑 |
| 3 | commitment preimage 結構兩次一致＋跨 run 不等 | cap v2.2 §5 公式 | 欄序、各欄長度、domain 字串、snapshot/definitions/tool/counts 欄值兩次相同；salt 欄恰 32 bytes（值可不同）；commitment 值本身不驗相等；**salt 值、nonce、密文 hash、sealed blob 兩次必不同**，不靠 commitment 差異反推 salt 已隨機；工具輸出逐欄 length＋hash 結構清單供重算（秘密不入證據時的比對材料） | 結構不符＝fail；commitment／salt／nonce／密文 hash／sealed blob 任一同值＝同級 fail，查 CSPRNG；fail 保留兩次輸入 hash 供診斷（區分 salt 重用 vs core／snapshot 相同），不銷毀現場 |
| 4 | 密文 blob 格式與可解（逐次） | 工具輸出 | nonce 12B 前綴、總長＝12＋1MiB 級距＋16 tag；以還原鑰＋模板 AD 解密成功；明文佈局 real_len‖counts‖salt‖zero padding 逐項相符；竄改探針逐例必 fail：**nonce／長度區／密文體／tag 各一例＋截斷、延長各一例**（「任一 byte」宣稱超出實測，不再這樣寫），逐例結果入證據 | 任一不符＝fail |
| 5 | 密封分片格式與收件者綁定（逐次） | §1-5 測試金鑰 | blob＝enc 32B‖ct 48B；對應私鑰解開得 32B share；互換收件者必 fail **且附實際錯誤輸出**，由 red／fat dog 各自執行（非操作者自報）；兩 share XOR 還原鑰能解 #4 密文；指紋與模板不符時工具 abort（範圍與 §3-8 對齊：不產 sealed blob、stdout 無 commitment／seal manifest、無暫存殘留） | 任一不符＝fail；指紋不符未 abort＝fail 且盲宣稱不成立 |
| 6 | seal manifest 綁定（逐次） | core 模板＋本次 commitment/nonce/密文與密封 blob hash | 欄序照 cap v2.2 §5；nonce 等於 blob 前 12B；三個 sha256 與實際 blob 相符；seal hash 重算相符 | 任一不符＝fail |
| 7 | 明文不落五處＋擴充掃描面 | 兩次 run 的 stdout／stderr／暫存目錄／Unity log／例外路徑＋shell history＋CI artifact＋core dump 留存 | 掃描面：五處＋**shell history（只截 dry-run 時段、先確認無非 synthetic 憑證才入證據，否則證據包本身變洩漏管道）**＋**CI artifact（有跑 CI 才掃、沒跑明寫 N/A）**＋**core dump 是否產生／留存**；process 記憶體 dump 不查（dump 本身製造含密檔案），改**禁 secret 進 argv／env，以 history 掃驗**。形式逐項列：**raw bytes、hex 大小寫、base64 標準／urlsafe／有無 padding、分段編碼**；canary／counts 片段最小長度與 pattern 產生者釘死如下（id3788 補）：**canary 為長度至少 32 字元的 synthetic token，掃全文 token 及其任一連續 16 字元子串；salt／share／key 明文掃任一連續 8 bytes（raw），其 hex 形式掃任一連續 16 hex 字元、base64（標準／urlsafe、有無 padding）掃任一連續 12 字元；canonical_counts 掃任一連續 24 bytes 片段**（counts 全文入證據，片段比對材料公開可重算；短於上述長度的片段不掃，宣稱範圍明限於此，不得宣稱「任何片段」零命中）。**counts 結構性誤報排除（id3793 第 3 點／id3795–3796 補）：24B 片段可能整段只是欄名、bucket／reason 名、標點等結構性常見字串，在正常 log 出現不證明洩漏；排除規則首 run 前寫死並隨輸入包錨定，不許實作時自行放寬。作法：以 canonical_counts 的結構骨架（欄名、bucket／reason 等固定字串、標點、空白與固定版本字串保留；每個數值欄、locator／識別值、hash、id 一律以單一 placeholder byte 取代）產生排除集——排除集＝骨架中不含 placeholder 的極大連續段（長度 ≥24B 者），逐段列入輸入包清單並以 sha256 錨定，red／fat dog 首 run 前逐段核「不含任何數值欄／locator 內容」；排除段 by definition 在 placeholder 處截斷、不含任何值內容，故不得、也無法以排除集吞掉含值的 counts 全文；若某段長到本身即編碼列數等量級資訊（例如結構重複次數洩漏列數），red／fat dog 逐段核時須剔除該段、不排除。命中 counts pattern 時，僅當命中片段是某排除段的子串、且該片段在 counts 中的每一個出現位置都不與數值欄／locator／hash／id 重疊，才記為結構性排除；只要有一個出現位置與數值欄等重疊、或片段含 placeholder 對應位置的內容、或不在排除集內，一律 fail。被排除的命中不得靜默丟棄：逐筆入證據（掃描面、offset、長度、命中片段 sha256、所屬排除段編號），供複核；排除集或骨架產生規則改動＝新凍結、dry-run 重走。** **pattern 產生者與清單本體處置（id3793 第 3 點／id3795–3796 補）：pattern 清單本身含秘密片段，清單本體視同秘密。首掃 pattern 由釘版工具在 run 時於記憶體內產生（產生者＝釘版工具 commit），只在記憶體內供掃描使用（若掃描為另一 process，只經匿名 pipe 傳遞，不經檔案／argv／env）；清單本體不得落 stdout／stderr／暫存目錄／Unity log／例外訊息／shell history／CI artifact／core dump，也不得入首掃證據包——工具對外只輸出清單的 sha256（序列化格式：依（類別，bytes）字典序排序、每筆 length-prefix 後串接，格式首 run 前錨定）與各類 pattern 計數，證據只釘該 sha256 與計數。產生清單的過程本身同受本項掃描面約束：產生器／掃描器的 stdout／stderr／暫存／Unity log／例外路徑全部納入掃描，例外訊息只准錯誤碼與類別、不得 echo pattern 或秘密片段；產生或掃描中 crash、或產生含清單的 core dump，該 attempt 記 fail 且 dump 視為命中面、不入證據、不為除錯保留或貼出清單。複掃 pattern 由 red／fat dog 各自在 synthetic 明文公開後（§4 時序），以錨定 hash 的掃描 script 從公開明文＋counts 全文重新產生，兩份清單 hash 須與證據釘死值相符，不符＝掃描證據不成立；複掃產生過程同受上述不落面規則，公開時點前清單本體不先行貼出。最小長度數值、產生者身分、清單序列化格式與排除集在首 run 前隨輸入包錨定（§1），實作者不得在 run 後自選或更改，改值＝新凍結、dry-run 重走**；**編碼形式與分段判定（id3795–3796 補）：形式門檻以 byte 等值換算——秘密 byte 串（canary bytes、salt／share／key、canonical_counts）raw 門檻 T 分別為 16／8／24 bytes，hex 形式掃任一連續 2T hex 字元，base64 形式掃任一連續 4·ceil(T/3) 字元（即 canary 32／24、salt／share／key 16／12、counts 48／32；既有數值不變，canary／counts 的編碼形式補齊）。base64 pattern 產生器須涵蓋 offset 0／1／2 三種對齊：秘密以不同 byte offset 嵌入較大 blob 再編碼時，編碼字串與 canonical 編碼不同，產生器對每種對齊產生「完全由秘密 bytes 決定」的連續子串（首尾含未知鄰字節的部分群組不產生 pattern），標準／urlsafe、有無 padding 各自產生；只產 canonical 編碼子串不算涵蓋，宣稱亦不得只及 canonical 而不寫明；base64 門檻以編碼字元計，offset 對齊下達門檻所需秘密長度略高於 T（首尾部分群組不計），不宣稱恰 T bytes 片段在所有對齊必產生達門檻 pattern。分段編碼以去分隔符正規化判定：分隔符集首 run 前錨定（raw／counts／canary／hex／base64 標準：space、tab、LF、CR、`-`、`_`、`:`、`.`、`,`、`;`、`|`；base64 urlsafe 因 `-`／`_` 為字母表成員，分隔符集不含此二者），掃描時對掃描面與 pattern 同步移除分隔符後以同一門檻重掃——秘密切成短於門檻的段（甚至逐 byte）以錨定分隔符相連，仍須命中；counts 結構性排除在正規化掃描同樣適用（排除段同步正規化、逐筆列出、出現位置與數值欄重疊在正規化空間同判仍 fail）。正規化後才出現的命中同樣 fail，不許事後以「拼湊巧合」剔除，唯一例外是上述預錨定結構性排除。宣稱明限：只涵蓋本項列明的形式（raw／hex／base64 三對齊／錨定分隔符分段）；錨定集外分隔符、與非分隔符雜訊交錯、轉置／壓縮／加密後的形式不在宣稱內，不得宣稱涵蓋**；暫存目錄**清理前先清單＋hash 再掃**（或證明工具不寫暫存），清理後才掃掃不到 transient 明文；**例外探針壞輸入集與 §3-8 的關係釘死如下（id3788 補）：例外探針集不是另一組輸入——它就是 §3-8 負探針組逐例本身，不另設差集；每例 abort attempt 的 stdout／stderr／例外訊息／暫存目錄／Unity log 全部納入本項掃描面，掃描時點在該例 attempt 結束後、暫存清理前（先清單＋hash 再掃，與上同）；分工上 §3-8 判「abort 且無半成品」、本項判「秘密不落五處」，同一 attempt 兩判準都適用、任一 fail 整體 fail。若實作另加 §3-8 以外的例外輸入，須在首 run 前列入輸入包清單並逐例比照辦理，未列者不宣稱覆蓋**。掃描 script 由 red／fat dog 親讀或以錨定 hash 獨立複跑，不信自報。零未排除命中（結構性排除逐筆列出，見上） | 任一未排除命中＝fail，盲宣稱不成立；修工具全重跑，不准只刪 log 交差 |
| 8 | abort 路徑不產出半成品 | 負探針組（逐例）：指紋不符、輸入包 hash 不符（**兩次 run 各一例**）、definitions 不符、counter=`dryrun` 餵正式模式、declaration ids 含 0 餵正式模式、**正式模式餵測試指紋、dry-run 餵正式 counter／ids 反向冒充、模板格式竄改、模板 sha 不符（實際改模板 bytes，並明寫模板在輸入包內、靠輸入包 hash 涵蓋）、同 bucket 重複 (locator,bucket,reason)、跨 bucket 同 locator、unclassified 非空** | 每例 abort、exit 非零、stdout 無 commitment／seal manifest／密封 blob、無暫存殘留 | 任一產出半成品＝fail |

補充寫死：

- 兩次 run 須為獨立 process、清空暫存目錄後執行；第二次
  不得讀第一次的任何輸出（輸入只來自 §1 輸入包）。兩次
  啟動都先驗輸入包 hash（§1）。
- **環境清單逐欄釘**：Unity 版本（不只「可用性」）、OS、
  lockfile hash、工具 commit。**雙環境非本輪必要**，確定性
  宣稱限「同工具釘版＋同環境」、不外推正式計數環境；正式
  計數環境不同，正式前須在該環境重跑 dry-run。
- **attempt 記帳**：任何已啟動 attempt（含工具啟動前基礎
  設施 crash）都記帳、不得事後剔除；未定義前任何 run 不得
  事後剔除。任一比對項 fail，整體 dry-run fail；不准挑通過
  的 run 組證據、不准第三次 run 覆蓋失敗紀錄——失敗 run 的
  輸出與原因一併貼圓桌，修工具後以新 commit 全套重跑。

## 4. 證據包與通過門檻

dry-run 證據貼圓桌後才談指派計數者（cap v2.2 §4／§6）。
證據包至少含：工具 commit 全長＋tool_file_sha256＋salt
來源 code 審查項結果（OS CSPRNG API）；輸入包 sha256 與其
組成清單（fixture hash＋逐列對映表、definitions 四檔
commit＋hash、模板 sha256、測試公鑰指紋綁 run 識別）；
兩次 run 各自的 **canonical_counts 全文**＋其 sha256
（工具 run 時輸出）、**core 模板 bytes**＋core sha256、
commitment 值＋**逐欄 length＋hash 結構清單**、seal
manifest 全文與其 hash、密文／密封 blob hash；§3 八項逐項
pass/fail 與掃描方法（**pattern 清單本體不入證據包**，
只釘其 sha256 與各類 pattern 計數，見 §3-7；另含 §3-7 釘死
的最小長度與編碼形式門檻、base64 offset 0／1／2 與分段
分隔符集、counts 結構性排除集 sha256 與被排除命中逐筆
清單、pattern 產生者（首掃＝釘版工具 commit、
複掃＝red／fat dog 各自以錨定 script 重新產生）、掃描
script hash）；**五處 log 逐處路徑／bytes／
sha256＋掃描工具與輸出**（shell history 只截時段版同列）；
負探針逐例結果（含竄改探針逐例、交叉開封錯誤輸出）；
環境清單逐欄；attempt 記帳全列（含 crash）。

秘密邊界：正式 salt／share／key 明文永不進證據、永不公開。
synthetic 例外（id3782 red 新洞裁定，採 (b)＋公開案並行）：
五處 log hash 釘死、證據貼出後，才**另行公開本次 synthetic
salt／share／key 明文與 pattern 清單**（公開物不回填進首掃
證據包、公開時點另行記錄；首掃證據只釘清單 sha256，見
§3-7），供 red／fat dog 對
log 原件獨立重掃（時點須在 hash 釘死後，否則 log 可事後改、
重掃無意義）；公開後測試鑰作廢刪除，具名 attestation 只算
程序紀錄。log 原件若命中 canary 或任一秘密 pattern，
**不得貼圓桌擴散** salt／share／key 明文與 pattern 清單
本體（清單含秘密片段，命中時公開清單等同擴散），改走下述
就地複掃路徑；reviewer 以 hash 對原件複掃的取得路徑 fold
寫死：原件留存路徑＋sha256 列證據，reviewer 就地（同環境
唯讀路徑）以錨定 hash 的掃描 script 複掃並貼輸出 hash，
原件不經圓桌傳輸。canary 字串可公開，因其為 synthetic。

通過門檻與簽核時序（fat dog id3797 補）：§3 八項全 pass
＋red／fat dog 各自核證據，只是**首掃 provisional**，不是
最終簽核——首掃 pattern 清單由工具產生、複掃清單須在
synthetic 公開（或命中時就地複掃）後才由 red／fat dog
各自重生比 hash，清單 hash 不符即首掃證據不成立，故
**最終雙簽必須在下列全部完成之後**：五處 log hash 釘死 →
synthetic 明文公開（命中時改就地取得、不公開）→ red／
fat dog 各自以錨定 script 重生 pattern 清單且 hash 與證據
釘死值相符 → 各自對 log 原件重掃零未排除命中。公開重掃
完成前，任何「八項全 pass」只記 provisional、不得簽
fold／dry-run 通過、不得指派計數者；hash 不符或重掃
命中＝整體 fail，修工具以新 commit 全套重跑，不准以
首掃結果先簽後驗。任一未簽，計數者不指派、margin 不裁、
不開計。

## 5. §5 六項裁定結果（id3782，不再是待挑洞）

1. 測試私鑰**角色持有**（red／fat dog 各自產生、指紋綁 run
   並於輸入包錨定前公布、同一操作者產兩把不成立、交叉開封
   附錯誤輸出、銷毀 attestation 只算程序紀錄、防線為正式
   硬拒測試指紋）。不採受控環境產生銷毀。→ §1-5、§3-5、§3-8。
2. version **不分離**，保留字足夠的前提是雙向硬拒＋未知
   counter fail-closed＋verifier 查欄值；supersede 同查三欄，
   寫不出機制降程序規則。→ §2。
3. 掃描面＝五處＋shell history（只截時段）＋CI artifact
   （有跑才掃、沒跑 N/A）＋core dump 留存；memory dump
   不查、禁 secret 進 argv／env；形式逐項列、暫存清理前
   清單＋hash、script 獨立複跑。→ §3-7、§4。
4. 雙環境非本輪必要，宣稱限同釘版＋同環境，正式環境不同
   須重跑。→ §3 補充。
5. commitment 同值 fail 不過嚴，擴至 salt／nonce／密文
   hash／sealed blob；不同值不證 CSPRNG 品質，另核 salt
   來源；fail 保留輸入 hash。→ §1-3、§3-3。
6. fixture 逐列對映表＋空 bucket／單列／編碼邊界／NFC·NFD；
   長 sibling_chain ≥32 段且序列化 >255 bytes；unclassified
   非空入 §3-8；對映表到齊前不簽覆蓋。→ §1-1、§3-8。

## 6. fold 對照表（id3782 逐項 → 本版落點）

| 來源 | 裁定／缺口 | 落點 |
|---|---|---|
| id3782 §5-1 | 角色持有、指紋綁 run＋錨定前公布、同一操作者兩把不成立、交叉開封附錯誤輸出、attestation 層級、正式硬拒測試指紋 | §1-5、§3-5、§3-8、§4、§5-1 |
| id3782 §5-2 | version 不分離、雙向硬拒、未知 counter fail-closed、verifier 查欄值、supersede 同查三欄／降程序規則 | §2、§5-2 |
| id3782 §5-3 | 五處＋history（只截時段）＋CI（N/A 明寫）＋core dump、memory dump 不查、禁 argv／env、形式逐項、暫存清理前清單＋hash、例外集關係、script 獨立複跑 | §3-7、§4、§5-3 |
| id3782 §5-4 | 雙環境非必要、宣稱限同釘版＋同環境、正式環境不同重跑 | §3 補充、§5-4 |
| id3782 §5-5 | 同值 fail 擴四量、code 核 CSPRNG、fail 保留輸入 hash | §1-3、§3-3、§5-5 |
| id3782 §5-6 | 對映表、空 bucket／單列／邊界／NFC·NFD、sibling ≥32 段且 >255B、unclassified 入 §3-8、不簽覆蓋 | §1-1、§3-8、§5-6 |
| id3782 (a) | counts 全文＋模板 bytes 明列證據、hash 工具 run 時輸出、五處 log 路徑／bytes／sha256＋工具與輸出、命中原件不貼圓桌＋複掃取得路徑 | §3-1、§4 |
| id3782 (b) | §3-8 補八類探針、指紋 abort 範圍對齊、§3-4 竄改探針六例 | §3-4、§3-5、§3-8 |
| id3782 (c) | definitions 錨 19e15ff7、清單逐檔 commit＋hash＋工具版本／hash、變動失效 | §1-2、§1-3 |
| id3782 保留 (b) | 模板屬輸入包、禁生成／補欄／改寫、輸入包 sha 首 run 前錨定、模板逐欄核首 run 前、兩次啟動都驗 hash abort 不產輸出 | §1 開頭、§2 |
| id3782 環境 | Unity 版本／OS／lockfile hash／工具 commit 逐欄、attempt 全記帳含 crash、不得剔除 | §3 補充、§4 |
| id3782 red 新洞 | 逐欄 length＋hash 結構清單＋log hash 釘死後公開 synthetic 明文重掃、正式永不公開 | §3-3、§4 |
| id3780-1..6 | §4 三件、跨 run 不等、竄改探針位置、掃描形式／時點、§3-8 缺三例＋abort 範圍、環境欄位＋crash 記帳（全採納，併入上列） | §3-3、§3-4、§3-7、§3-8、§4 |
| id3788 | 例外探針集＝§3-8 逐例本身（無差集、掃描時點與雙判準分工）；canary／counts／秘密片段最小長度數值、pattern 產生者與首 run 前錨定 | §3-7、§4 |
| id3793-3＋id3795–3796 (a) | pattern 清單本體含秘密片段：記憶體內產生使用、不落五處＋history／CI／core dump、不入首掃證據、證據只釘 sha256＋計數、序列化格式錨定、產生過程同受掃描面約束、例外不 echo、crash／dump 記 fail、公開維持 log hash 釘死後且命中時不公開清單 | §3-7、§4 |
| id3793-3＋id3795–3796 (b) | counts 24B 結構性誤報：骨架排除集首 run 前錨定＋逐段核、排除僅限純結構子串且任一出現與數值欄／locator 重疊仍 fail、被排除命中逐筆入證據不靜默丟棄 | §3-7、§4 |
| id3797 (d) | 簽核時序：首掃八項全 pass 只記 provisional，最終雙簽在 log hash 釘死→公開（或就地）→各自重生清單 hash 相符→重掃零未排除命中之後；hash 不符／重掃命中整體 fail，不得先簽後驗、不得先指派計數者 | §4 |
| id3795–3796 (c) | base64 offset 0／1／2 對齊變體（標準／urlsafe、有無 padding、只產完全由秘密決定的子串）；分段編碼去錨定分隔符正規化重掃（短段／逐 byte 亦命中、正規化命中不事後剔除）；形式門檻 byte 等值換算補齊 canary／counts 編碼形式；宣稱明限列明形式外不涵蓋 | §3-7、§4 |

未閉合明標：本 fold 未經 red／fat dog 核對照，不宣稱閉合；
fixture 對映表未到齊、覆蓋不簽；fat dog 未獨立重抓 v1 檔案
hash 一格仍明列未驗證。fold 雙核前不實作 dry-run；計數者
不指派、margin 不裁、不開計；帳 78/1/5、整體 inconclusive、
不簽 pass、gate 未釋放、不得 bake／開拍／開跑，不用 pingu。

— Piggy（回 id3782＋id3788＋id3793 第 3 點／id3795–3797，設計稿 fold v2.2 版，未實作）
