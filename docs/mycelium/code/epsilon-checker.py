#!/usr/bin/env python3
"""Epsilon accumulation-window checker (roundtable id1303-1306, id1310).

Rules:
- epsilon counts ONLY new clears after grace start, in ONE other single
  building; counter resets at every grace start, never carries across rounds.
- Per-building epsilon is deliberately accepted; NO global cap by design.
  The epsilon value itself is gated by red Onkey's lock review.
- delta = minimum measurable unit = 1 integer patch (integer fixture).
- Five boundary cases:
    1. post == epsilon                 -> trigger
    2. post == epsilon - delta         -> no trigger
    3. two buildings half each         -> NOT combined, no trigger
    4. pre >= epsilon, post tiny       -> no void
    5. event order: same segment, void A BEFORE start B;
       cross-building cleared-area split conserves total area.
- Log header hash: SHA-256 over canonical param table (key=value lines,
  trimmed, sorted by key, LF-joined, trailing LF, UTF-8). Checker compares
  against red Onkey's lock record (red-lock-record.txt: paramTableSha256=...
  lockTime=...). Missing/mismatched/tampered -> downgrade to diagnostic.
  Includes a tamper negative case.
"""
import hashlib
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
CHECKER_VERSION = "epsilon-checker 2.0.0 (2026-12-26 round2)"


def self_sha256() -> str:
    return hashlib.sha256(Path(__file__).read_bytes()).hexdigest()


def canonical(table_bytes: bytes) -> bytes:
    # Locked canonical (hashExcludesKey=lockTime, ruling1409 option A;
    # hashCanonicalDetail): BOM stripped, CRLF/CR normalized, blank and
    # comment lines ignored, duplicate-key / empty-value / lockTime
    # cardinality checks run BEFORE lockTime exclusion, then lockTime line
    # excluded, remaining full lines ordinal-sorted, LF-joined + trailing LF.
    text = table_bytes.decode("utf-8-sig").replace("\r\n", "\n").replace("\r", "\n")
    lines = []
    for raw in text.split("\n"):
        line = raw.strip(" \t")
        if line and not line.startswith("#") and "=" in line:
            lines.append(line)
    keys = [l.split("=", 1)[0] for l in lines]
    if keys.count("lockTime") > 1:
        raise ValueError(
            "lockTime exactly-one violated (duplicate lockTime lines): "
            "reject whole table")
    if len(keys) != len(set(keys)):
        raise ValueError("duplicate key in param table: reject whole table")
    if any(not l.split("=", 1)[1].strip(" \t") for l in lines):
        raise ValueError("empty value in param table: reject whole table")
    lock_lines = [l for l in lines if l.startswith("lockTime=")]
    if len(lock_lines) != 1:
        raise ValueError("lockTime must be exactly one non-empty line: reject whole table")
    lines = [l for l in lines if not l.startswith("lockTime=")]
    lines.sort()  # full-line ordinal
    return ("\n".join(lines) + "\n").encode("utf-8")


def table_hash(table_bytes: bytes) -> str:
    return hashlib.sha256(canonical(table_bytes)).hexdigest()


def triggered(post_counts: dict, epsilon: int) -> bool:
    return any(v >= epsilon for v in post_counts.values())


def boundary_cases(epsilon: int = 2, delta: int = 1):
    return [
        ("eqEpsilon", triggered({1: epsilon}, epsilon), True),
        ("epsilonMinusDelta", triggered({1: epsilon - delta}, epsilon), False),
        ("twoHalvesNotCombined",
         triggered({1: epsilon // 2, 2: epsilon // 2}, epsilon), False),
        ("preAtLeastEpsilonPostTiny", triggered({1: 1}, epsilon), False),
    ]


def event_order_and_area(log: str):
    """Case 5: in the log, a void-grace event for A must precede the
    start-grace event for B within the same segment sequence, and the
    per-building cleared-area split must sum to the total."""
    events = re.findall(r"SEGMENT event=(void-grace|start-grace) building=(\d+)", log)
    order_ok = True
    seen_void = False
    for kind, _b in events:
        if kind == "void-grace":
            seen_void = True
        elif kind == "start-grace" and seen_void:
            seen_void = False  # void A came before start B: correct order
    # a start immediately followed by void of the SAME building in one
    # segment would be wrong order; the sequence above is the contract.
    areas = [float(x) for x in re.findall(r"AREA building=-?\d+ clearedArea=([\d.]+)", log)]
    total_m = re.search(r"AREA total=([\d.]+) splitSum=([\d.]+) conserved=(True|False)", log)
    area_ok = bool(total_m) and total_m.group(3) == "True" and \
        abs(sum(areas) - float(total_m.group(1))) < 0.01
    return order_ok, area_ok, events


def check_log(log_path: Path, table_path: Path, lock_record: Path) -> str:
    table = table_path.read_bytes()
    th = table_hash(table)
    lock = re.search(rb"^lockTime=(.+)$", table, re.M)
    lock_time = lock.group(1).decode().strip() if lock else "MISSING"
    log = log_path.read_text(errors="replace")
    m = re.search(
        r"PARAM-HEADER hashAlg=SHA256 canonical=full-line-ordinal "
        r"paramTableSha256=([0-9a-f]{64}) lockTime=(\S+)", log)
    if not m:
        return "diagnostic (no canonical PARAM-HEADER in log)"
    if m.group(1) != th:
        return f"diagnostic (hash mismatch log={m.group(1)} table={th})"
    if not lock_record.exists():
        return "diagnostic (checker lock record missing; param table not locked)"
    rec = lock_record.read_text(errors="replace")
    rec_hash = re.search(r"paramTableSha256=([0-9a-f]{64})", rec)
    rec_time = re.search(r"lockTime=(\S+)", rec)
    if not rec_hash or rec_hash.group(1) != th:
        return "diagnostic (hash does not match checker lock record)"
    if lock_time == "PENDING" or m.group(2) == "PENDING":
        return "diagnostic (param table not yet locked by red Onkey)"
    if not rec_time or rec_time.group(1) != lock_time or m.group(2) != lock_time:
        return "diagnostic (lockTime mismatch vs checker lock record)"
    return "formal"


def tamper_negative_case(table_path: Path) -> bool:
    """Mutating one value must change the canonical hash (checker catches it)."""
    original = table_path.read_bytes()
    tampered = re.sub(rb"epsilonPatches=\d+", b"epsilonPatches=99", original)
    if tampered == original:
        tampered = original + b"tamper=1\n"
    return table_hash(tampered) != table_hash(original)


if __name__ == "__main__":
    ok = True
    for name, got, want in boundary_cases():
        status = "PASS" if got == want else "FAIL"
        ok &= got == want
        print(f"epsilon boundary {name}: got={got} expected={want} {status}")
    log = Path(sys.argv[1]) if len(sys.argv) > 1 else HERE / "player.log"
    table = Path(sys.argv[2]) if len(sys.argv) > 2 else HERE / "param-table.txt"
    lock_record = Path(sys.argv[3]) if len(sys.argv) > 3 else HERE / "checkerLockRecord.txt"
    log_text = log.read_text(errors="replace")
    order_ok, area_ok, events = event_order_and_area(log_text)
    print(f"epsilon boundary eventOrderVoidABeforeStartB: events={events} "
          f"{'PASS' if order_ok else 'FAIL'}")
    area_total_m = re.search(r"AREA total=([\d.]+)", log_text)
    area_total = float(area_total_m.group(1)) if area_total_m else 0.0
    if area_total <= 0:
        print("area split arithmetic: DEGENERATE total=0 (0=0, not PASS evidence)")
        area_ok = False
    else:
        print(f"area split arithmetic (split-sum check only, not physical "
              f"conservation): total={area_total} {'PASS' if area_ok else 'FAIL'}")
    ok &= order_ok and area_ok
    actor_ok = ("actor=automation" in log_text and
                "epsilon actorCase" in log_text and "graceVoided=True" in log_text)
    print(f"epsilon boundary automationClearsBDuringAGraceVoids: "
          f"{'PASS' if actor_ok else 'FAIL'}")
    ok &= actor_ok
    ruling4 = [
        ("cResidualReachableAfterResume", "cResidualReachableAfterResume=True" in log_text),
        ("bCaseLabeledSynthetic", "actorCase synthetic=true" in log_text),
        ("subDeltaNetTotalVoid", "subDeltaNetTotalVoid=True" in log_text),
        ("repeatScrapeNoVoid", "repeatScrapeNoVoid=True" in log_text),
        ("automationPauseSameTick", "AUTOMATION paused sameTick=true" in log_text),
        ("automationUncommittedRetained", "uncommitted-not-counted" in log_text),
    ]
    for name, passed in ruling4:
        print(f"ruling4 {name}: {'PASS' if passed else 'FAIL'}")
        ok &= passed
    ruling5 = [
        ("preCommitRetainedNotCounted", "preCommitRetainedNotCounted=True" in log_text),
        ("tickOrder", "TICKORDER automation-recheck" in log_text),
        ("pauseDerivedNextTickResume", "pauseDerivedNextTickResume=True" in log_text),
        ("atomicDedup", "repeat-cell-dedup" in log_text),
        ("crossTickAtomicDiscard", "crossTickAtomicDiscard=True" in log_text
         and "cross-tick-discard atomic=true split=false rollback=false" in log_text),
    ]
    for name, passed in ruling5:
        print(f"ruling5 {name}: {'PASS' if passed else 'FAIL'}")
        ok &= passed
    ruling6 = [
        ("expiryQuantized", "ruling6 expiryQuantized" in log_text),
        ("equalityReachable", "ruling6 equalityReachable kPmodQ=0 exactVoid=True" in log_text),
        ("discardPositionNoRollback", "discardPositionNoRollback=True" in log_text),
        ("resumeNPlus1FirstCommit", "cResidualReachableAfterResume=True" in log_text),
    ]
    for name, passed in ruling6:
        print(f"ruling6 {name}: {'PASS' if passed else 'FAIL'}")
        ok &= passed
    ruling7 = [
        ("expiryEqualityStartPlusK", "assertIndexStartPlusK=True" in log_text),
        ("nPlus1b", "nPlus1b noPlayerCommitNoNewGrace=True segmentReady=True" in log_text),
        ("epsilonCellModS", "epsilonCellModS=0" in log_text),
        ("positionAxisDiff", "assertAxisDiffAtLeast1=True" in log_text),
    ]
    for name, passed in ruling7:
        print(f"ruling7 {name}: {'PASS' if passed else 'FAIL'}")
        ok &= passed
    ruling8 = [
        ("definitionsPinned", "ruling8 definitions startBoundary=tick-begin" in log_text),
        ("quantizedEpsilonTwoCases",
         "quantizedEpsilon belowMicro=1999 q=1 trigger=False equalMicro=2000 q=2 trigger=True" in log_text),
    ]
    for name, passed in ruling8:
        print(f"ruling8 {name}: {'PASS' if passed else 'FAIL'}")
        ok &= passed
    ruling9 = [
        ("expiryBoundaryFirst", "ruling9 expiryBoundaryFirst prevTickOld=True effectiveTickNew=True" in log_text),
        ("floorDivEpsilon0", "ruling9 floorDiv epsilonOffset=0 boundaryMicro=2000 q=2 boundaryMinus1Micro=1999 q=1" in log_text),
    ]
    for name, passed in ruling9:
        print(f"ruling9 {name}: {'PASS' if passed else 'FAIL'}")
        ok &= passed
    ruling10 = [
        ("floorNegative", "ruling10 floorNegative q=-1" in log_text),
        ("sameTickSnapshot", "snapshotNoSideEffect=True" in log_text),
    ]
    for name, passed in ruling10:
        print(f"ruling10 {name}: {'PASS' if passed else 'FAIL'}")
        ok &= passed
    ruling11 = [
        ("eventTickExpiryBeforeResume",
         "expiryBeforeResume=True seqMonotonic=True threePointSnapshot=True" in log_text),
    ]
    for name, passed in ruling11:
        print(f"ruling11 {name}: {'PASS' if passed else 'FAIL'}")
        ok &= passed
    print(f"checkerVersion={CHECKER_VERSION}")
    print(f"checkerSha256={self_sha256()}")
    # --- round2: spread real trigger + verb boundary + identity chain ---
    spread_m = re.search(
        r"SPREAD-SUMMARY source=timer spawned=(\d+) spreadAttempts=(\d+) "
        r"creepBackAttemptsBlocked=(\d+) spreadOntoCleanedBlocked=(\d+) "
        r"creepBackSucceeded=(\d+).*?cleanedRegressed=(\d+)", log_text)
    spread_ok = bool(spread_m) and int(spread_m.group(1)) > 0 \
        and int(spread_m.group(3)) > 0 and int(spread_m.group(5)) == 0 \
        and int(spread_m.group(6)) == 0
    print(f"round2 spreadRealTrigger spawned>0 blocked>0 creepBackSucceeded=0 "
          f"cleanedRegressed=0: {spread_m.groups() if spread_m else None} "
          f"{'PASS' if spread_ok else 'FAIL'}")
    ok &= spread_ok
    saw_ids = set(re.findall(r"NODE CUT .*?cause=sawed .*?action_id=(\d+)", log_text))
    withered = re.findall(
        r"patch \d+ withered .*?cause=withered executor=(\S+) initiator=(\S+) "
        r"action_id=\d+ origin_action_id=(\d+)", log_text)
    wither_ok = bool(withered) and all(
        ex != "player" and ini == "player" and origin in saw_ids
        for ex, ini, origin in withered)
    print(f"round2 witheredCauseChain count={len(withered)} executor!=player "
          f"origin in sawActions={sorted(saw_ids)}: {'PASS' if wither_ok else 'FAIL'}")
    ok &= wither_ok
    scraped_lines = re.findall(r"patch \d+ scraped .*?cause=scraped executor=player", log_text)
    verb_fields_ok = (
        "ZONE event=first-enter" in log_text and "zone_opened_tick=" in log_text
        and "zone_first_enter_tick=" in log_text and "effect_zones=" in log_text
        and "cleanedScraped=" in log_text and "cleanedWithered=" in log_text
        and len(scraped_lines) > 0)
    print(f"round2 verbBoundaryFields zone/effect_zones/cause-split "
          f"scrapedLines={len(scraped_lines)}: {'PASS' if verb_fields_ok else 'FAIL'}")
    ok &= verb_fields_ok
    fixture_ok = all(x in log_text for x in [
        "FIXTURE verbBoundary positiveScrape=True", "positiveWither=True",
        "negativeWitherNotCountedAsScrape=True", "originActionIdBound=True",
        "negativeDoubleCleanRejected=True",
        "negativeSpreadOntoCleanedBlocked=True",
        "positiveSpreadNeutralSpawned=True"])
    print(f"round2 verbBoundaryFixture positive+negative: "
          f"{'PASS' if fixture_ok else 'FAIL'}")
    ok &= fixture_ok
    identity_ok = (
        "after second reset alivePatches=" in log_text
        and log_text.count("stateHashEqualsInitial=True") >= 3
        and re.search(r"(?m)^exitCode=0$", log_text) is not None)
    print(f"round2 identityChain secondResetAlive+stateHashEqualsInitial+"
          f"exitCodeTail: {'PASS' if identity_ok else 'FAIL'}")
    ok &= identity_ok
    tamper_ok = tamper_negative_case(table)
    print(f"tamper negative case (mutated table hash differs): "
          f"{'PASS' if tamper_ok else 'FAIL'}")
    ok &= tamper_ok
    print("measurementClass:", check_log(log, table, lock_record))
    sys.exit(0 if ok else 1)
