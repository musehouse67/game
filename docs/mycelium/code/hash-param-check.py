#!/usr/bin/env python3
"""Canonical-hash fixtures + locked-table vs Unity-code correspondence.

Round2 (2026-12-26): claim scope is exactly "implemented subset, 9 match
assertions". accumulatorUnit / cleanedNeverRegress have NO match
assertion; the remaining 255 keys are unimplemented and unchecked.
lockTime duplicate must hit the dedicated exactly-one branch, not the
generic duplicate-key branch.
"""
import hashlib
import importlib.util
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
VERSION = "hash-param-check 1.0.0 (2026-12-26 round2)"
EXPECTED_SHA = "4216f1516239940a7c8fd38bd0b216af9acdfce63f17977f66f9591ce10816dc"

spec = importlib.util.spec_from_file_location(
    "epsilon_checker", HERE / "epsilon-checker.py")
checker = importlib.util.module_from_spec(spec)
spec.loader.exec_module(checker)


def reject_reason(table_bytes):
    try:
        checker.table_hash(table_bytes)
        return None
    except ValueError as e:
        return str(e)


def main():
    table_path = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / "param-table.txt"
    code_path = (Path(sys.argv[2]) if len(sys.argv) > 2
                 else HERE.parent / "MyceliumPrototype/Assets/Mycelium/MyceliumProto.cs")
    table = table_path.read_bytes()
    code = code_path.read_text()
    print(f"hashParamCheckVersion={VERSION}")
    print(f"hashParamCheckSha256={hashlib.sha256(Path(__file__).read_bytes()).hexdigest()}")
    print(f"checkerVersion={checker.CHECKER_VERSION}")
    print(f"checkerSha256={checker.self_sha256()}")
    ok = True

    h = checker.table_hash(table)
    print(f"canonicalHash(locked table)= {h}")
    print(f"expected paramTableSha256= {EXPECTED_SHA}")
    print(f"match= {h == EXPECTED_SHA}")
    ok &= h == EXPECTED_SHA

    text = table.decode("utf-8")
    lock_changed = re.sub(r"lockTime=\S+", "lockTime=2099-01-01T00:00:00+08:00", text)
    print(f"fixture lockTimeChangeHashUnchanged= "
          f"{checker.table_hash(lock_changed.encode()) == h}")
    ok &= checker.table_hash(lock_changed.encode()) == h
    other = re.sub(r"epsilonPatches=\d+", "epsilonPatches=99", text)
    print(f"fixture otherValueChangeHashChanges= "
          f"{checker.table_hash(other.encode()) != h}")
    ok &= checker.table_hash(other.encode()) != h
    crlf = text.replace("\n", "\r\n")
    print(f"fixture crlfSameHash= {checker.table_hash(crlf.encode()) == h}")
    ok &= checker.table_hash(crlf.encode()) == h

    dup = reject_reason((text + "epsilonPatches=2\n").encode())
    print(f"fixture duplicateKeyReject = {dup is not None} ( {dup} )")
    ok &= dup is not None and "duplicate key" in dup
    empty = reject_reason(re.sub(r"epsilonPatches=\d+", "epsilonPatches=", text).encode())
    print(f"fixture emptyValueReject = {empty is not None} ( {empty} )")
    ok &= empty is not None
    missing = reject_reason(re.sub(r"lockTime=\S+\n", "", text).encode())
    print(f"fixture lockTimeMissingReject = {missing is not None} ( {missing} )")
    ok &= missing is not None and "lockTime must be exactly one" in missing
    # dedicated branch: duplicate lockTime must NOT report generic duplicate-key
    lock_dup = reject_reason((text + "lockTime=2099-01-01T00:00:00+08:00\n").encode())
    dedicated = (lock_dup is not None
                 and "lockTime exactly-one violated" in lock_dup
                 and "duplicate key in param table" not in lock_dup)
    print(f"fixture lockTimeDuplicateExactlyOneBranch = {dedicated} ( {lock_dup} )")
    ok &= dedicated

    locked = {}
    for raw in text.split("\n"):
        line = raw.strip(" \t")
        if line and not line.startswith("#") and "=" in line:
            k, v = line.split("=", 1)
            locked[k.strip()] = v.strip()

    def code_const(name):
        m = re.search(rf"\b{name}\s*=\s*([0-9.]+)f?\s*;", code)
        return m.group(1) if m else None

    pairs = [
        ("spreadIntervalSec", "SpreadIntervalSec"),
        ("spreadGrowPerMin", "SpreadGrowPerMin"),
        ("spreadCap", "SpreadCap"),
        ("spreadGraceSec", "SpreadGraceSec"),
        ("epsilonPatches", "EpsilonPatches"),
        ("scrapeDps", "ScrapeDps"),
        ("sawSeconds", "SawSeconds"),
        ("reachMeters", "Reach"),
        ("epsilonK", "EpsilonK"),
    ]
    match_count = 0
    for key, const in pairs:
        lv, cv = locked.get(key), code_const(const)
        match = lv is not None and cv is not None and float(lv) == float(cv)
        match_count += match
        print(f"param {key}: locked={lv} code {const}={cv} match={match}")
        ok &= match
    print(f"param accumulatorUnit: locked= {locked.get('accumulatorUnit')} "
          f"code DeltaMicro= {code_const('DeltaMicro')} (no match assertion)")
    print(f"param cleanedNeverRegress: locked= {locked.get('cleanedNeverRegress')} "
          f"code rule log=cleaned-never-regress, spread blocked onto cleaned "
          f"(no match assertion; see player log spreadOntoCleanedBlocked "
          f"under spread pressure)")
    total_kv = len(locked)
    print(f"kvLinesTotal= {total_kv}")
    print(f"claimScope: implemented subset {match_count} match assertions; "
          f"accumulatorUnit/cleanedNeverRegress no match assertion; "
          f"remaining {total_kv - match_count - 2} keys unimplemented unchecked")
    print("claimScopeZh: 已實作子集 9 項斷言吻合；accumulatorUnit／"
          "cleanedNeverRegress 無 match 斷言；其餘 255 key 未實作未核")
    sys.exit(0 if ok and match_count == 9 else 1)


if __name__ == "__main__":
    main()
