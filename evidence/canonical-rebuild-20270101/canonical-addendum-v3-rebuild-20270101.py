#!/usr/bin/env python3
"""canonical 補遺三版重建：93條最新版 -> 重建全文 + bytes/sha256。
輸入: canonical-clause-messages-20270101.json（id3344-3349,3364,3366,3367,3378,3379,3397-3399 全文）
      + 本檔內嵌補遺三版四條修訂文。
行式(3375-0a補遺三版): [<條款id>]<單一空格><正規化條文><單一空格>#sha256=<條款hash>
不含src/supersedes metadata、含尾端#sha256；UTF-8 NFC、LF、每行LF結尾(含末行)、無表頭表尾、無空行。
條款hash輸入=條款id+LF+正規化條文(UTF-8 NFC、CR/CRLF轉LF、去每行行尾空白與文首文末空行)，sha256小寫hex。
順序=首次出現序 v1(84)->v2新增(4)->補遺一版新增3375-0a->補遺二版新增3391-1a/3391-6a/3392-5a/3392-1a，共93。
用法: python3 canonical-addendum-v3-rebuild-20270101.py  # 重建並驗證，印bytes/sha256/93順序表
"""
import hashlib, json, re, sys, unicodedata
from pathlib import Path

HERE = Path(__file__).resolve().parent
SRC = HERE / "canonical-clause-messages-20270101.json"
OUT = HERE / "canonical-addendum-v3-rebuild-20270101.txt"

# 補遺三版四條修訂文（與圓桌貼文逐字相同，hash由本腳本親算）
ADDENDUM_V3 = {
"3340-9b": "COLOR資訊頂點門檻改逐棟聚合（取代補遺二版3340-9b逐mesh>=1門檻與豁免二選一待裁，其餘照補遺二版3340-9b不變）：資訊頂點=0<a<1且距飽和邊界之worldY等值距離>容差等值（容差×6m）者（即min(a,1-a)>容差），飽和頂點（a=0或a=1）不計入資訊頂點數；每棟至少1個此類敏感資訊頂點驗證該棟地面Y，缺者該棟COLOR格inconclusive。事前申報之合法全飽和mesh（預期a恆1或恆0，且其worldY區間對帳通過）豁免逐mesh資訊頂點門檻，事後分類不算豁免；豁免不免逐頂點對帳與逐棟聚合門檻。單位明寫：逐mesh對帳317/317、逐頂點對帳87019/87019，兩者不得互換或只報其一。builder須依本定義重算逐mesh資訊頂點表並附csv hash，另附facade vert 88368與總頂點87019差1349之口徑說明、逐棟footprint地面Y取樣座標；上述未到齊前COLOR格未閉合，red不代填。",
"3341-17a": "ID觀測分子計數單位鎖定（builder交八台數字前生效，其餘照3341-17a/3341-16b不變）：觀測分子與不確定像素一律以unique resolved pixel計（MSAA resolve後、同像素多fragment只計1），區間下界與上界同一單位；alpha discard門檻須逐材質明寫數值並在builder交數前鎖定（照3341-16b），與wet計數口徑分開、不得互借，wet之alpha>0不自動成為ID門檻。門檻數值未明寫或區間兩端單位不一致者，該台ID格inconclusive。八台ID區間（含S1逐條件表）與量測檔hash未到齊前列待補（見3341-21c）。",
"3375-0a": "delta列舉更正為九項：3375-0a=new、3315-9a=partial（只首列）、3341-21a=partial（只S1判定句）、3341-21b=whole、3340-9b=partial（只解除條件）、3341-16e=partial（只分子判準）、3341-16d=partial（只sentinel）、3343-1a=partial（只後果）、3341-21c=whole。十處對照表之「十」指對照表項數、非delta條數；該表為註解、非canonical、不hash、不作判定依據。partial存活文本：3315-9a套用訊息id3378，存活行「其餘欄序、列式、編碼照v1-3315-9a不變」；3341-16d套用訊息id3379，存活行「其餘照v2-3341-16d不變（歐氏距離、逐像素對齊、匯出精度小數6位、嚴格<5.0、overlay套3341-17a區間）」。重建全文格式鎖定（取代3391-1a行式部分，其餘照3391-1a與3375-0a不變）：每條一行「[<條款id>]<單一空格><正規化條文><單一空格>#sha256=<條款hash>」，不含src/supersedes metadata、含尾端#sha256，條款hash照3341-20b（條款id+LF+正規化條文）；UTF-8 NFC、LF、每行LF結尾（含末行）、無表頭表尾、無空行，條文去行尾空白；順序照本補遺附93條款id順序表（條款id@最新套用訊息id，補遺三版條款標@補遺三版），順序表本身不入重建全文。先前28886 bytes、sha256=57d149978893fc921bae6e9e0e7abdbe75801537312ddce073d3cb4600f77834為red申報且格式未定，不作重建依據；新格式重建bytes+sha256以93條最新行重算貼出，未貼出前重建hash未閉合。",
"3341-21c": "未閉合清單whole更新（COLOR豁免已裁(a)逐棟聚合、不再列待裁；其餘照補遺二版3341-21c不變）：(1)builder依補遺三版3340-9b定義重算之逐mesh資訊頂點表+csv hash、facade vert 88368與總頂點87019差1349口徑說明、逐棟footprint地面Y取樣座標；(2)八台ID區間（含S1逐條件表）+量測檔hash，計數單位照補遺三版3341-17a；(3)FPS runtime實載對帳（3301-1a）；(4)builder量測檔commit/hash。未閉合前規格未閉合、不得開拍/開跑；帳78/1/5、整體inconclusive、不簽pass、gate未釋放。",
}

CLAUSE_RE = re.compile(r"^\[([^\]|]+)\|([^\]]*)\]\s(.*)\s#sha256=([0-9a-f]{64})\s*$")
REBUILD_RE = re.compile(r"^\[([^\]]+)\] (.*) #sha256=([0-9a-f]{64})$")

def normalize(text: str) -> str:
    t = unicodedata.normalize("NFC", text).replace("\r\n", "\n").replace("\r", "\n")
    lines = [ln.rstrip() for ln in t.split("\n")]
    while lines and lines[0] == "":
        lines.pop(0)
    while lines and lines[-1] == "":
        lines.pop()
    return "\n".join(lines)

def clause_hash(cid: str, text: str) -> str:
    return hashlib.sha256((cid + "\n" + normalize(text)).encode("utf-8")).hexdigest()

def main() -> int:
    messages = json.loads(SRC.read_text(encoding="utf-8"))
    order, latest = [], {}  # cid -> (applying_msg_id, text, posted_hash)
    checked = 0
    for msg in messages:
        for line in msg["text"].splitlines():
            m = CLAUSE_RE.match(line.strip())
            if not m:
                continue
            cid, _meta, text, posted = m.groups()
            assert clause_hash(cid, text) == posted, f"clause hash mismatch {cid}@{msg['id']}"
            checked += 1
            if cid not in latest:
                order.append(cid)
            latest[cid] = (str(msg["id"]), normalize(text), posted)
    assert len(order) == 93 and len(set(order)) == 93, f"order count {len(order)}"
    # 套用補遺三版四條
    for cid, text in ADDENDUM_V3.items():
        assert cid in latest, cid
        latest[cid] = ("補遺三版", normalize(text), clause_hash(cid, text))
    lines = [f"[{cid}] {latest[cid][1]} #sha256={latest[cid][2]}" for cid in order]
    data = ("\n".join(lines) + "\n").encode("utf-8")
    OUT.write_bytes(data)
    # 自驗:逐行parse回來重算條款hash + 檔案hash
    raw = OUT.read_bytes()
    assert raw == data and raw.endswith(b"\n") and b"\r" not in raw and b"\n\n" not in raw
    for line in raw.decode("utf-8").splitlines():
        m = REBUILD_RE.match(line)
        assert m and clause_hash(m.group(1), m.group(2)) == m.group(3), line[:80]
    print(f"source clause lines hash-verified: {checked}")
    print(f"clauses: {len(order)} (unique {len(set(order))})")
    print("order: " + ",".join(f"{cid}@{latest[cid][0]}" for cid in order))
    for cid in ADDENDUM_V3:
        print(f"addendum-v3 {cid} #sha256={latest[cid][2]}")
    print(f"rebuild bytes: {len(raw)}")
    print(f"rebuild sha256: {hashlib.sha256(raw).hexdigest()}")
    return 0

if __name__ == "__main__":
    sys.exit(main())
