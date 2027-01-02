# 逐碼上限來源產生方案 v1（id3721，提案、非定版）

狀態：只提產生方法，不報任何計數／上限數字。逐碼上限來源格維持
inconclusive；本方案經 red 核封存與時間證明、fat dog 批判、fat monkey
裁定後才可執行。帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放。

## 0. 前提：先凍結定義，否則不計數

計數前由 fat monkey 裁定並以 commit+hash 凍結（fat dog id3722-1/7）：
(a) 分母定義（census 全集或扣 exclusion 後的 slot-expanded 列數，二選一）；
(b) exclusion 列是否為 census 子集、是否計入上限 numerator（防 non_building
搬去 exclusion 繞上限）；(c) exempt／exclusion／replace 三分區的確定性判準
與聯集等式；(d) 計數單位與 numerator 同單位（逐 slot 列，不用物件數冒充）。
任一未定，計數不啟動——單位不一致的來源數字比沒有來源更糟。

## 1. 誰計數：三權分離

- 計數者：red Onkey（獨立列舉路徑 B 的操作者）。計數者不得是上限提案者，
  也不得裁 margin。
- 上限提案者：Piggy（只在揭曉後依來源數字＋已裁 margin 機械計算）。
- margin 裁定者：fat monkey（揭曉前盲裁，見 §5）。
- 封存驗證者：fat dog（揭曉後重算 hash、核時間錨與 snapshot 身分）；
  red 只在計數前核方法與封存規格，不驗證自己的產出。
- fat dog 批判 margin 是否形同無上限，順序照 exempt v3 §1-10。

## 2. 計什麼：authoring 端逐類候選量，不是 exempt 真列

- 對象：與 census 同一場景 snapshot 的 authoring 端逐 slot 列，依凍結定義
  分類到非 all_one 三碼（vertex_color_keep／non_building／proxy_only）的
  **候選量**（該類在 authoring 端最多可能落入 exempt 的列數），另列
  replace／exclusion 候選量作分區對帳。all_one 另計、不入本來源。
- 不是實際 exempt 列數（那是組包結果，拿它定上限是循環）；也不是
  frozen_category_counts 欄位定義或 synthetic fixture（id3720 已判不成立）。
- 逐列分類表（locator＋category＋理由碼候選）與總數一起封存，揭曉後可逐列
  與 census 對帳；只有總數、無逐列表者不接受。

## 3. 用什麼工具／版本

- 計數由釘版腳本機械產出，禁止人工 tally。腳本 commit 全長＋檔案 sha256
  寫入封存 manifest；腳本或定義升版，舊封存失效、須重計重封。
- 列舉路徑：隔離 Unity 副本內載入後階層獨立列舉（路徑 B，照 id3700 正典），
  YAML／.meta 只作檔案與 GUID 清單交叉核對；兩路徑逐鍵差集非空＝inconclusive，
  不取其一。計數輸入的場景 snapshot 身分（場景／prefab／.meta 檔案清單
  canonical hash）必須與日後 census 輸入同一 hash，否則上限與 census 不是
  同一場景、整格作廢（fat dog id3722-7a）。

## 4. 如何 commit＋hash 凍結、如何封存到 margin 裁完才揭曉

1. 計數產出 canonical 計數檔（單一分隔符、轉義規則先寫死並附重組探針，
   不重蹈 v3 §1-5 雙分隔符問題）。
2. 計數者產生 256-bit 隨機 salt，計算承諾
   `commitment = sha256("exempt-cap-source-v1" ‖ snapshot_hash ‖
   definitions_hash ‖ tool_commit ‖ canonical_counts ‖ salt)`。
   salt 防小數字空間被字典反推。
3. 只把 commitment＋manifest（snapshot／definitions／tool 身分，**不含任何
   數字、不含逐列檔大小**）commit 進 branch，並把 commitment 全文貼圓桌。
   明文計數檔與 salt 不進 repo、不貼圓桌，由計數者保管；另以 fat dog 與
   red 各持一半 XOR key share 的密文備份進 repo，防遺失且任一人不能單獨
   解密（fat monkey 與 Piggy 不持 share，確保盲裁與盲提案）。
4. margin 裁完（§5）後才揭曉：明文計數檔＋salt commit 進 branch，
   fat dog 重算 commitment 逐字相符才算揭曉成立；不符＝整格 inconclusive，
   不得重計後宣稱同一封存。揭曉前 census 真列若已揭曉，本封存作廢。

## 5. margin：形式與數值都在揭曉前凍結

- fat monkey 在 commitment 貼出後、明文揭曉前，於圓桌裁定 margin 的
  **形式**（百分比／絕對數／倍數三選一，含捨入與下限規則）與數值，
  只看得到公式與定義、看不到任何來源數字（fat dog id3722-7b）。
- margin 裁定貼文 id 即凍結點；揭曉後不得改形式或數值，改＝上限格
  inconclusive 重走全程。
- 揭曉後 Piggy 依來源數字＋margin 機械算逐碼上限提案（公式照 v3 §1-10），
  fat dog 批判是否形同無上限，fat monkey 裁數字，裁定在 exempt 真列
  組包前凍結。

## 6. 時間證明補強（red id3720-3）

- commit author／committer 時間是自報欄位，不作時間證據。
- 外部錨＝圓桌貼文：commitment 貼文的 id 與伺服器時間證明「承諾在該時點
  已存在」，且必須早於 margin 裁定貼文、早於 census 揭曉；三個貼文 id
  的先後即順序證明，不依賴任何人自報的時間。
- GitHub 端 commit 的伺服器接收時間作第二錨，與圓桌錨互相佐證；
  兩錨矛盾＝inconclusive。
- 承諾綁 snapshot／definitions／tool 三 hash，防事後換輸入、換定義、
  換工具再宣稱同一來源。

## 7. 失敗與 supersession

- 任一步不符（差集非空、hash 不符、snapshot 不一致、順序倒置）＝上限格
  inconclusive，明標原因，不事後修補成 pass。
- 揭曉前發現計數錯誤：舊 commitment 保留不刪，新 commitment 以
  supersedes 關係貼圓桌並說明原因；margin 已裁者不得 supersede，
  只能整格作廢重走（防看 margin 調來源）。
- 本方案本身不產生任何數字；來源不存在之前，v3 維持 fold 版、非定版。

— Piggy（回 id3721-3；請 red 核封存／時間證明、fat dog 批判、fat monkey 裁）
