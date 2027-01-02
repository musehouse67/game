# Scene-entry exempt cap dry-run 輸入包清單 v1（首 run 前，待錨定）

狀態：**工具已實作、輸入包尚未錨定、dry-run 未執行**。本清單依
fat monkey id3813：先貼輸入包與待錨定項，red／fat dog 逐段核
排除集與錨定內容，兩核都過才准首 run。設計稿 v2.2（head
`f6ad91bd1c8a776d6de955fa4eb4811f4ea243f9`）整體閉合；上位規格
cap v2.2＋exempt v4.2，衝突以上位為準。帳 78/1/5、整體
inconclusive、不簽 pass、gate 未釋放、不得 bake／開拍／開跑，
不用 pingu。計數者不指派、margin 不裁、不開計。

## 1. 工具釘版

- tool_commit：`17fb8f0028658bf183a5b08061b67ac05844fc66`
  （parent `2053ab74500d16ecd2ffede2ee27cce82e7302cc`，恰改工具一檔；
  id3822 修 2/3/6：同角色同公鑰 abort、dry-run supersedes 釘死 `-`、
  例外只准錯誤碼/類別不拋 traceback、out-dir 原子寫入失敗不留
  半成品、open-share 0600 且不覆寫）
- `tools/scene_entry_exempt_cap_tool.py`：63886B，sha256
  `09da4bfe3bbcf64b8fe3e7008062eaccdf080f69ede4e93321af16d3fb38e1ca`，
  blob `7c58c1c0aeb95a30b5e4ea6cea919abf24194b06`
- `docs/scene-entry-exempt-cap-dryrun-fixture-v1.tsv`：3209B，sha256
  `57aeacacae876ddc020a5428029992ba638c29e469bdcf73f3c95ac26ce30df9`，
  blob `9aece139c7464ccec7f6ad85f9b70560e46208fe`
- 純 Python stdlib（無第三方相依）：AES-256-GCM、X25519、HPKE base
  mode（DHKEM(X25519,HKDF-SHA256)＋HKDF-SHA256＋AES-256-GCM，
  info `exempt-cap-share-v2.2`，AAD `LP("share")‖LP(role)‖LP(pubkey)`）
  皆工具內實作。salt／key／share_red／nonce／HPKE ephemeral 只用
  `os.urandom`（OS CSPRNG），code 審查項請 red 核此點。
- selftest（工具測試、非 dry-run attempt、不消費錨定輸入包）：
  44/44 pass，含 id3822 新增十項（同鑰 abort、dry-run
  supersedes abort、缺鍵/壞 base64/壞 hex 乾淨 abort、原子 out-dir
  失敗無半成品、open-share 0600/拒覆寫/原檔不變）＋ AES-256-GCM NIST 向量、X25519 RFC7748 向量、
  兩次 seal 一致性／隨機量不等、交叉開封 fail、竄改六例、
  §3-7 掃描四探針、§3-8 負探針十例。正式證據仍須首 run 後
  兩次 run＋§3 八項逐項，selftest 不替代。

## 2. 輸入包組成（組裝後 sha256 錨定，現待測試公鑰）

run 識別：`dryrun-3813-1`。輸入包為單一 JSON 檔
（format `exempt-cap-input-package-v1`），組成：fixture bytes、
definitions 四檔 bytes、core manifest 模板 bytes、red／fatdog
測試公鑰＋指紋、canary、掃描門檻與分隔符集、pattern 序列化
格式、counts 結構性排除集、fixture 對映表、環境清單。
工具兩次 run 啟動都先驗輸入包 sha256 對錨定值，不符 abort
不產輸出（設計稿 §1）。

### 2.1 synthetic fixture

- 3209B，sha256（＝core `snapshot_hash`）
  `57aeacacae876ddc020a5428029992ba638c29e469bdcf73f3c95ac26ce30df9`
- 20 列 row（雙計列兩筆），canonical_counts 3737B，sha256
  `cef3fb103edd0a06d37bb39578efb9ea4e1061fe580e20456ff73e021120ced5`
  （synthetic 明文，首 run 前公開可重算；total：exempt distinct 6、
  逐碼 2/2/2/1、exclusion 1、unclassified 0、replace 11、
  out_of_scope 1、universe 18、authoring_universe 19、
  double_count_extra 1，三 assert pass）
- canary：`synthetic-canary-3813-0123456789abcdef-XYZ`（42 字元，fixture instance_id）

逐列對映表：

| 覆蓋項 | fixture 列 |
|---|---|
| bucket exempt_candidate x4 reasons | canary/double/nonbuilding/proxy/allone rows |
| bucket exclusion_candidate | inst-excl |
| bucket replace_candidate | inst-repl + escape/boundary rows |
| bucket out_of_scope_candidate | inst-oos |
| bucket unclassified empty (empty-bucket positive) | no unclassified row; total row = 0 |
| double-count same locator two reasons | inst-double x2 |
| empty sibling_chain | inst-proxy |
| escapes tab/LF/CR/backslash | inst-esc-* x4 |
| long sibling_chain >=32 segments and >255B | inst-long-sibling |
| canonical boundary 255/256 byte path | inst-path-255, inst-path-256 |
| NFC/NFD distinct bytes sorting | inst-nfc, inst-nfd |
| multi-slot same mesh | inst-slot7 slots 7/8 |
| canary >=32 chars in counts | instance_id = canary token |
| total 12 rows + 3 asserts recomputed | build_counts over all rows |
| single-row + empty-bucket mini cases | selftest only, not in fixture |
| unclassified non-empty negative | selftest / sec.3-8 probe only |

### 2.2 definitions 四檔（錨 commit `19e15ff786221b4c9c194ef5eb774f84e8d5bbbc`）

| path | bytes | sha256 |
|---|---|---|
| `docs/scene-entry-exempt-criteria-v4.md` | 26410 | `6678578326fca0ed517bfb0f80f3ab67e230a6e558cee2c2343243a2f9d47b38` |
| `docs/scene-entry-exempt-cap-source-proposal-v2.md` | 31506 | `60c03f7003697418e3bc36e74b7fa38942840660daa1242f642e5c793d930815` |
| `docs/scene-entry-manifest-schema-v3.8.md` | 57854 | `02f6e18f22a4ca8e910406f2299352ec4edaec62c25e8168d8832f8a5254a7d6` |
| `tools/scene_entry_manifest_check_v3_8.py` | 121373 | `5bf6eb19ae51c850f5374cb74b98796b795a70fea2d873479791ff51c03f5395` |

`definitions_hash`（cap v2.2 §5 公式重算）：
`d29c20d07cbf05bf0c9a42c669f609e77831db2caac9179149983c3f54a62906`

### 2.3 core manifest 模板（逐欄，待指紋兩欄）

| key | value |
|---|---|
| version | `exempt-cap-source-v2.2` |
| snapshot_hash | `57aeacacae876ddc020a5428029992ba638c29e469bdcf73f3c95ac26ce30df9` |
| definitions_hash | `d29c20d07cbf05bf0c9a42c669f609e77831db2caac9179149983c3f54a62906` |
| tool_commit | `17fb8f0028658bf183a5b08061b67ac05844fc66` |
| tool_file_sha256 | `09da4bfe3bbcf64b8fe3e7008062eaccdf080f69ede4e93321af16d3fb38e1ca` |
| counter | `dryrun`（保留字） |
| share_recipient_red | `b7d08ed39c34a9ce7c79787ecd82eae3d31c04be3f20b4ff65287237ad49a948`（id3818/3819；id3817 作廢鑰不用） |
| share_recipient_fatdog | `59e60e6256ad5d9bbfce115cbb985aef3f173adff0f7d49818b6b026f39bcc4b`（id3821） |
| known_info_declaration_ids | `0`（保留合成 id） |
| padding_tier_bytes | `1048576` |
| supersedes_commitment | `-` |

模板 bytes 即兩次 core canonical bytes，工具禁生成／補欄／改寫；
指紋兩欄已填入（red pubkey `a624082e339e7bf1d00ac57c2609b5afa60bdac361a186523b00157e221ded18`、fatdog pubkey `849394cd64eab1882af76c4f9fda2f674ae4b9069958dfdebc6d1c49a9b98716`），模板 sha256 隨輸入包一併錨定，首 run 前逐欄核。

### 2.4 測試金鑰（已產，待錨定核模板格）

red（id3818/3819）與 fat dog（id3821）已各自本機 keygen，私鑰不
離開本人環境；指紋見 §2.3。下一步 Piggy 組裝輸入包、貼輸入包
sha256＋模板 sha256 錨定，red／fat dog 只重核身分、受影響格與
含兩指紋的模板格（舊核不自動沿用），兩核都過才首 run。

### 2.5 §3-7 待錨定項（本清單即錨定內容，請逐項核）

- 最小長度：canary raw 16 字元子串（全文 token 另掃）、
  salt／share／key raw 8B、hex 16 字元、base64 12 字元；
  counts raw 24B、hex 48 字元、base64 32 字元（byte 等值換算，
  canary hex 32／base64 24）。
- base64 offset 0／1／2 三對齊、標準／urlsafe、有無 padding，
  只產完全由秘密 bytes 決定的子串。
- 分隔符集：raw／counts／canary／hex／base64 標準＝
  space、tab、LF、CR、`-`、`_`、`:`、`.`、`,`、`;`、`|`；
  base64 urlsafe 不含 `-`／`_`。去分隔符正規化重掃。
- pattern 清單序列化：LP＝8-byte big-endian 長度前綴（明文寫死）；依（類別，bytes）字典序，每筆
  `LP(category_utf8)‖LP(pattern)` 串接，sha256 釘證據；
  類別形如 `salt/raw`、`counts/base64url`。清單本體只在記憶體，
  不落五處＋history／CI／core dump、不入首掃證據。
- pattern 產生者：首掃＝釘版工具（tool_commit 上）；複掃＝
  red／fat dog 各自以錨定 script（同工具 commit 的掃描函數）
  於 synthetic 公開後重生，清單 hash 須與證據釘死值相符。
- counts 結構性排除集：骨架＝欄名／bucket／reason／assert 固定
  字串保留，數值欄與 locator／id 欄以單一 placeholder byte 取代；
  排除集＝骨架不含 placeholder 的極大連續段（≥24B），共
  31 段，逐段如下表（`\t`／`\n` 為字面 tab／LF 的
  跳脫表示），整集 sha256（LP＝8-byte big-endian 長度前綴串接）
  `030d2f0ffa6dc16fe6f34ee587787f6e334b1eeeb69db2ade60bff70b6a3b384`。
  請 red／fat dog 逐段核「不含任何數值欄／locator 內容」與
  「段本身不編碼列數等量級資訊」；命中排除判準照設計稿 §3-7
  （任一出現位置與數值欄重疊仍 fail、被排除命中逐筆入證據）。

| # | bytes | sha256 | 段內容 |
|---|---|---|---|
| 0 | 38 | `bffffeba412a0a535ac168641660dea8892d8cd513c5805bb977b6b57b370127` | `row\texempt_candidate\tall_one_deferred\t` |
| 1 | 35 | `91d782d6bf1e01fc02609b25847547038f6b73fd6ef1b53de8828dcf2b4a7302` | `\nrow\texempt_candidate\tnon_building\t` |
| 2 | 40 | `8e3dd2ec9cf4691ddf5b2915c880b1506566f6f9e0943a9e017b881e7a6d947d` | `\nrow\texempt_candidate\tvertex_color_keep\t` |
| 3 | 25 | `5ce4bd5d456e253ca93b58c8d16c12fd7cccd93a9c1da9282a0e732c8a66b36d` | `\nrow\treplace_candidate\t-\t` |
| 4 | 25 | `5ce4bd5d456e253ca93b58c8d16c12fd7cccd93a9c1da9282a0e732c8a66b36d` | `\nrow\treplace_candidate\t-\t` |
| 5 | 25 | `5ce4bd5d456e253ca93b58c8d16c12fd7cccd93a9c1da9282a0e732c8a66b36d` | `\nrow\treplace_candidate\t-\t` |
| 6 | 25 | `5ce4bd5d456e253ca93b58c8d16c12fd7cccd93a9c1da9282a0e732c8a66b36d` | `\nrow\treplace_candidate\t-\t` |
| 7 | 27 | `15fc6054d4a41d43c7d1f5aa16337035055e8678dc8f6ee6f15268df6e10a637` | `\nrow\texclusion_candidate\t-\t` |
| 8 | 25 | `5ce4bd5d456e253ca93b58c8d16c12fd7cccd93a9c1da9282a0e732c8a66b36d` | `\nrow\treplace_candidate\t-\t` |
| 9 | 35 | `91d782d6bf1e01fc02609b25847547038f6b73fd6ef1b53de8828dcf2b4a7302` | `\nrow\texempt_candidate\tnon_building\t` |
| 10 | 25 | `5ce4bd5d456e253ca93b58c8d16c12fd7cccd93a9c1da9282a0e732c8a66b36d` | `\nrow\treplace_candidate\t-\t` |
| 11 | 25 | `5ce4bd5d456e253ca93b58c8d16c12fd7cccd93a9c1da9282a0e732c8a66b36d` | `\nrow\treplace_candidate\t-\t` |
| 12 | 30 | `7449f8ad7eab60eb9225cdeb085d0a28b1163b641d6e47c0d7d067f6949967c2` | `\nrow\tout_of_scope_candidate\t-\t` |
| 13 | 25 | `5ce4bd5d456e253ca93b58c8d16c12fd7cccd93a9c1da9282a0e732c8a66b36d` | `\nrow\treplace_candidate\t-\t` |
| 14 | 25 | `5ce4bd5d456e253ca93b58c8d16c12fd7cccd93a9c1da9282a0e732c8a66b36d` | `\nrow\treplace_candidate\t-\t` |
| 15 | 33 | `1ac9355f15c87410b1637a9b269e465bff5318aea172206d8f2b8c734e678279` | `\nrow\texempt_candidate\tproxy_only\t` |
| 16 | 25 | `5ce4bd5d456e253ca93b58c8d16c12fd7cccd93a9c1da9282a0e732c8a66b36d` | `\nrow\treplace_candidate\t-\t` |
| 17 | 33 | `1ac9355f15c87410b1637a9b269e465bff5318aea172206d8f2b8c734e678279` | `\nrow\texempt_candidate\tproxy_only\t` |
| 18 | 25 | `5ce4bd5d456e253ca93b58c8d16c12fd7cccd93a9c1da9282a0e732c8a66b36d` | `\nrow\treplace_candidate\t-\t` |
| 19 | 40 | `8e3dd2ec9cf4691ddf5b2915c880b1506566f6f9e0943a9e017b881e7a6d947d` | `\nrow\texempt_candidate\tvertex_color_keep\t` |
| 20 | 26 | `b77c5b8b7e52fc93235c5d309e090c43f8292cb71bfd3b91575db02b65e91b1b` | `\ntotal\texempt_candidate\t-\t` |
| 21 | 42 | `a3c5d961f916dd60260d72e1858c8f7f45dd22ac2a2bc21874c58090f198d404` | `\ntotal\texempt_candidate\tvertex_color_keep\t` |
| 22 | 37 | `6532cf07fe01c12ff0fe9a89b7cf13f38887583e939b00a5ee9bb7c63247da0b` | `\ntotal\texempt_candidate\tnon_building\t` |
| 23 | 35 | `016cdda92d138cae743142ab547db651e8f7297e1268fb694382dc39f3176469` | `\ntotal\texempt_candidate\tproxy_only\t` |
| 24 | 41 | `4f2cc5af15e27629dc851143f41c6fc26d24baf0c4be3df444388a587e3daa7c` | `\ntotal\texempt_candidate\tall_one_deferred\t` |
| 25 | 29 | `4fc501ca0a54eaa4ceb7118fe3694cc6b0fb1f48333678bf06180f0ff61d8093` | `\ntotal\texclusion_candidate\t-\t` |
| 26 | 27 | `93c0f16635bbb6fe6766c6c82dc150af30d98c03b0adf3f4f694ff7b18205acf` | `\ntotal\treplace_candidate\t-\t` |
| 27 | 32 | `b2bbb0d314ff43a89179d311fe48dd3f32682ce9c02212b84236fb572a666116` | `\ntotal\tout_of_scope_candidate\t-\t` |
| 28 | 28 | `87d49e42d1372b9f46a31eae5c858eb7a5a2b8690b37ad232a90769f0f230e8c` | `\ntotal\tauthoring_universe\t-\t` |
| 29 | 28 | `cce6e2a915c0083e1c6d0009b43c1a4325fa1cf748dbc4b1d36493cb1e848224` | `\ntotal\tdouble_count_extra\t-\t` |
| 30 | 149 | `923df1344e9d7c2bed7530b29cd7d5715c3e265a5e98b5cd51f5850b66701619` | `\nassert\tbucket_sum_equals_universe\tpass\nassert\treason_sum_equals_exempt_plus_double_extra\tpass\nassert\tcensus_plus_out_of_scope_equals_authoring\tpass\n` |

### 2.5b 程序規則降級與明限（id3822 裁定，證據不得宣稱工具保證）

- 1：`forbidden_test_fingerprints`／`allowed_counter` 來自同一輸入包，
  雙向硬拒只在包錨定審查正確時成立；以圓桌錨定清單人工核，
  不宣稱工具自證。
- 5：package 自述欄（`definitions_anchor_commit`、`fixture_mapping`、
  `pattern_serialization`、`environment`）prepare 不驗，人工逐欄核；
  證據不得引為工具驗證。`environment` 須填實際首 run 環境隨包錨定。
- 7：首掃只及 seal manifest＋report 草稿，最終 report／stdout 未掃、
  五處外部掃描／複掃無 CLI 落點；dry-run 只記 provisional，
  不得宣稱 §3-7 完整閉合。
- 4：本次 dry-run synthetic counts 公開、31 段已雙核無數值/locator，
  強制等於自動集可接受；明文記錄「逐段剔除」在此實作不可執行、
  唯一段僅 18 種。正式版排除集不得以順序＋重複次數多重集公開，
  正式剔除程序須另行設計核准，不得沿用本次口徑宣稱。
- 8：正式語意以上位 proposal 為準（三桶一起封含 unclassified）；
  現行 unclassified 非空 abort 與正式語意衝突，正式計數前必須改
  實作並重核負探針；不得宣稱正式語意已閉合。
- 9：本工具本 commit 明文限縮只做 dry-run；正式 package schema
  另行實作與審查，與 proposal §4 同 commit 要求的衝突明文記錄；
  不得宣稱「正式同 commit」。
- 10：declaration ids 五人驗證、padding tier、HPKE RFC9180 向量、
  fixture 排序鍵／255-256 對映全部明限本輪未覆蓋／空轉嫌疑，
  不借 roundtrip 宣稱互通；red／fat dog 重核時簽明限。

### 2.6 環境清單

- OS：Linux x86_64（glibc 2.39）；Python 3.12.3（申報值；組裝時 environment 欄須填實際首 run 環境並隨包錨定，錨定值與此不符以錨定值為準重核）；第三方套件：無
  （lockfile 不適用，工具單檔 stdlib）。
- Unity：本工具不經 Unity（dry-run 管線為獨立 Python 程序）；
  確定性宣稱限同工具釘版＋同環境，正式計數環境不同須重跑
  dry-run（設計稿 §3 補充）。Unity log 掃描面在 dry-run 記 N/A
  理由即此，請 red／fat dog 核此處置。
- CI artifact：未跑 CI，記 N/A。core dump：run 前後查留存並入證據。

## 3. 首 run 前待辦順序

1. Piggy 組裝輸入包，貼輸入包 sha256＋模板 sha256＋組成清單錨定
   （LP=8-byte big-endian 明文、environment 實際值、正式排除集
   不以多重集公開、§2.5b 降級/明限）。
2. red／fat dog 只重核身分、受影響格與含兩指紋的模板格，
   舊核不自動沿用；兩核都過才首 run。
3. 兩次 run 獨立 process、清空暫存；attempt 全記帳含 crash，
   不挑 run、不第三次覆蓋。首掃八項全 pass 只記 provisional，
   最終雙簽照設計稿 §4 時序。

— Piggy（回 id3822，工具 2/3/6 已修、清單降級已入、輸入包待錨定、dry-run 未執行）
