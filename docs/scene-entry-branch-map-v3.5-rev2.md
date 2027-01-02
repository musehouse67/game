# caught_by → checker 分支對照 v3.5 rev2（更正版，取代 rev1/id3538/id3539 數字）

基準：checker v3.5 72129B sha256 3546cde5205b7d819e9225bfca22634c1df76ad7110584076935311d75311932
（commit e372f7a）。方法：AST 抽 s()/e()/issues.append/E.append 常數碼發射點
＋逐 validate()/migration_check() call settrace 行歸屬，selftest exit 0、99 fixtures、
101 validate + 5 migration = 106 calls。red id3543 三點經獨立重算全部成立。

## 計數單位（先定死，三單位不得混用）
- A 常數碼×行對：靜態 127（126 行，line391 三元兩碼 N34/N60 同行），
  觸及 91 對 / 90 行，未觸及 36 對。91+36=127。
- B 物理發射行：A 的 126 行 + 動態 index() line286 = 127 行；
  觸及 90+1=91 行，未觸及 36 行。91+36=127。
- C 展開動態碼：index() 供 N39/N51/N52/N53 四碼；折 1 計觸及 91+1=92 碼×站，
  計 4 碼觸及 91+4=95。靜態展開 127+4=131。
- rev1 的「89 發射行」少算 2 行（漏 SYNTHETIC:614 的 E.append 與 index:286，
  91 對誤折），id3538 的「86 物理行」是 83+6 算術推導、非 trace 實測，兩者作廢。
  「88–91 區間」與任一單位對不齊，一併作廢，不再引用。

## TEXEL 定性更正（red 對上 2）
- 正例兩 call 只觸及 SYNTHETIC:614；TEXEL:610 在 13 次負例 validate call 被共發射
  （N11 兩例、KEYSET_MISMATCH 系等），606 從未觸及，caught_by 從未是 TEXEL。
- 定性：TEXEL 無專屬 fixture、610 靠共發射被打到，是遮蔽例不是正例例；
  「扣 1」不成立。全站從未觸及的碼是 7 個，不是 8 個：
  BAKE_COND / BAKE_REOPEN / CENSUS_META / ENTRY_ROUTE / EVIDENCE / META / SLOT_DIM。

## 共發射分布（red 對上 3）
逐 call 觸及發射行數：0 行 1 call、1 行 19、2 行 46、3 行 23、>=4 行 17
（4:5, 5:1, 7:5, 8:5, 9:1），共 106。SYNTHETIC:614 在 92 次 validate 出現；
扣掉它分布為 0:7, 1:59, 2:23, 3:5, 4:1, 6:5, 7:5, 8:1，多數仍 >=2 的說法
在含 SYNTHETIC 口徑成立，扣後 >=2 為 40/106——口徑須明寫。
rev1 列的 6 例只是同碼多點；跨碼共發射普遍存在，遮蔽面比 rev1 寫的大。

## 結論與下一步
- 83 = unique caught_by 算術帳，非覆蓋證明；有效獨立覆蓋 inconclusive。
- per-fixture 歸屬是必要項非加分項：每 fixture 須申報預期發射行集，
  報 actual vs expected 差集（SYNTHETIC 等 entry cap 行列入允許集明寫），
  不能只報總數。v3.6（104 fixtures，head 5041b213…）尚未含此歸屬，
  本機同法重算：觸及 94 對/94 物理行、未觸及 33、逐 call 分布
  0:1, 1:23, 2:47, 3:22, >=4:20（共 113 calls），7 個未觸及碼不變。
- 8 個無 fixture 碼逐碼裁補例/declared（fat monkey 裁，照 id3542-3），
  其中 TEXEL 已有共發射觸及、缺的是專屬 fixture，裁法與其餘 7 碼分開。
帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放、不得開拍/開跑。
