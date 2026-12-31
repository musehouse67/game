#!/usr/bin/env python3
"""Seeded-fault tests for check_building_shader_v23.py (id3114).

Injects each fault into a temp copy of the shader/docs tree (originals
untouched) and requires the checker to exit non-zero AND to be caught
by the expected named check. The pristine tree also runs from a temp
copy and must pass. Run from repo root:

    python3 tools/test_building_shader_v23_faults.py [--root .]
"""
import argparse
import collections
import re
import pathlib
import shutil
import subprocess
import sys
import tempfile

SHADER = "SnowVillage/Assets/_Snow/Resources/ArtSample/PBR.shader"
DOCS = "docs/building-shader-v23.md"
CHECKER = "tools/check_building_shader_v23.py"

# name -> (anchor, replacement, expected caught-by check name)
FAULTS = {
    "A remove normalize(geomWorldNormal)": (
        "float3 geomN = normalize(IN.geomWorldNormal);",
        "float3 geomN = IN.geomWorldNormal;",
        "geomN normalized in surf"),
    "B ny from normal-mapped o.Normal.y": (
        "float ny = geomN.y;",
        "float ny = o.Normal.y;",
        "classification ny from geomN"),
    "C ny overwritten with o.Normal.y": (
        "float ny = geomN.y;",
        "float ny = geomN.y;\n            ny = o.Normal.y;",
        "ny assigned exactly once"),
    "D ny same-source overwrite": (
        "float ny = geomN.y;",
        "float ny = geomN.y;\n            ny = geomN.y;",
        "ny assigned exactly once"),
    "E-component geomN.y overwrite": (
        "float ny = geomN.y;",
        "float ny = geomN.y;\n            geomN.y = geomN.y;",
        "geomN assigned exactly once"),
    "E-swizzle triW.xyz overwrite": (
        "float3 triW = triWRaw / max(triWRaw.x + triWRaw.y + triWRaw.z, 1e-5);",
        "float3 triW = triWRaw / max(triWRaw.x + triWRaw.y + triWRaw.z, 1e-5);"
        "\n            triW.xyz = triW.xyz;",
        "triW assigned exactly once"),
    "E-compound ny += overwrite": (
        "float ny = geomN.y;",
        "float ny = geomN.y;\n            ny += 0.0;",
        "ny assigned exactly once"),
    "F geomN isolated overwrite": (
        "float ny = geomN.y;",
        "float ny = geomN.y;"
        "\n            geomN = normalize(IN.geomWorldNormal);",
        "geomN assigned exactly once"),
    "G triW isolated overwrite": (
        "float3 triW = triWRaw / max(triWRaw.x + triWRaw.y + triWRaw.z, 1e-5);",
        "float3 triW = triWRaw / max(triWRaw.x + triWRaw.y + triWRaw.z, 1e-5);"
        "\n            triW = triWRaw / max(triWRaw.x + triWRaw.y + triWRaw.z, 1e-5);",
        "triW assigned exactly once"),
    "H northFactor isolated overwrite": (
        "dot(xz / xzLen, normalize(_NorthDirXZ.xy)));",
        "dot(xz / xzLen, normalize(_NorthDirXZ.xy)));"
        "\n            northFactor = northFactor;",
        "northFactor assigned exactly once"),
    # 4th element True: caught-by must equal exactly this one check.
    "I-component-compound geomN.y += overwrite": (
        "float ny = geomN.y;",
        "float ny = geomN.y;\n            geomN.y += 0.0;",
        "geomN assigned exactly once", True),
}


# Per-run checker stderr expectations, hardcoded verbatim for all
# 12 run_checker runs (pristine + 11 faults A-I): default "" --
# the checker writes only to stdout; any run that ever emits
# stderr must have its full stderr text written out here per case.
EXPECTED_CHECKER_STDERR = {
    "pristine": "",
    "A remove normalize(geomWorldNormal)": "",
    "B ny from normal-mapped o.Normal.y": "",
    "C ny overwritten with o.Normal.y": "",
    "D ny same-source overwrite": "",
    "E-component geomN.y overwrite": "",
    "E-swizzle triW.xyz overwrite": "",
    "E-compound ny += overwrite": "",
    "F geomN isolated overwrite": "",
    "G triW isolated overwrite": "",
    "H northFactor isolated overwrite": "",
    "I-component-compound geomN.y += overwrite": "",
}
CHECKER_RUNS = []


def run_checker(root, name):
    CHECKER_RUNS.append(name)
    r = subprocess.run(
        [sys.executable, str(root / CHECKER), "--root", str(root)],
        capture_output=True, text=True)
    expected = EXPECTED_CHECKER_STDERR.get(name)
    stderr_ok = expected is not None and r.stderr == expected
    if not stderr_ok:
        print(f"FAIL checker stderr expectation: run={name!r} "
              f"stderr={r.stderr!r} (want {expected!r})")
    return r, stderr_ok


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", default=".")
    args = ap.parse_args()
    root = pathlib.Path(args.root).resolve()
    shader = (root / SHADER).read_text(encoding="utf-8")
    ok = True

    def temp_tree(shader_text):
        td = tempfile.TemporaryDirectory()
        troot = pathlib.Path(td.name)
        for rel in (SHADER, DOCS, CHECKER,
                    "tools/audit_building_materials_v23.py",
                    "tools/test_building_shader_v23_faults.py"):
            dst = troot / rel
            dst.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(root / rel, dst)
        (troot / SHADER).write_text(shader_text, encoding="utf-8")
        return td, troot

    td, troot = temp_tree(shader)
    with td:
        pristine, pristine_stderr_ok = run_checker(troot, "pristine")
    pristine_ok = pristine.returncode == 0 and pristine_stderr_ok
    print(f"{'PASS' if pristine_ok else 'FAIL'} "
          f"pristine (temp copy) checker exit={pristine.returncode} (want 0); "
          f"stderr verbatim {EXPECTED_CHECKER_STDERR['pristine']!r}: "
          f"{pristine_stderr_ok}")
    ok &= pristine_ok
    for name, fault in FAULTS.items():
        old, new, expected = fault[:3]
        exact = len(fault) > 3 and fault[3]
        if shader.count(old) != 1:
            print(f"FAIL {name}: anchor not unique ({shader.count(old)})")
            ok = False
            continue
        td, troot = temp_tree(shader.replace(old, new))
        with td:
            r, stderr_ok = run_checker(troot, name)
        fails = [ln[5:] for ln in r.stdout.splitlines()
                 if ln.startswith("FAIL ")]
        caught = r.returncode != 0 and expected in fails
        if exact:
            caught = r.returncode != 0 and fails == [expected]
        caught = caught and stderr_ok
        print(f"{'PASS' if caught else 'FAIL'} fault {name}: "
              f"checker exit={r.returncode} (want non-zero); "
              f"caught-by expected '{expected}': "
              f"{'yes' if expected in fails else 'NO'}"
              f"{' (exact match required)' if exact else ''}; "
              f"stderr verbatim {EXPECTED_CHECKER_STDERR[name]!r}: "
              f"{stderr_ok}; "
              f"all fails: {'; '.join(fails) or 'none'}")
        ok &= caught
    # Total reconciliation: exactly 12 run_checker runs (pristine +
    # 11 faults), in order, each with a hardcoded stderr entry.
    expected_runs = ["pristine"] + list(FAULTS)
    total_ok = (len(CHECKER_RUNS) == 12
                and CHECKER_RUNS == expected_runs
                and len(EXPECTED_CHECKER_STDERR) == 12
                and set(EXPECTED_CHECKER_STDERR) == set(expected_runs))
    print(f"{'PASS' if total_ok else 'FAIL'} checker runs total "
          f"reconciliation: {len(CHECKER_RUNS)} runs (want exactly "
          f"12 = pristine + 11 faults); run order exact: "
          f"{CHECKER_RUNS == expected_runs}; stderr table entries: "
          f"{len(EXPECTED_CHECKER_STDERR)}")
    ok &= total_ok
    # Audit gate proofs (id3130): no-argument run inside the fixture
    # directory defaults to the canonical five-stem gate and must
    # FAIL (fixtures are not the canonical materials); the fixture
    # exemption requires explicit --non-gate, is marked NOT-A-GATE
    # and must not print PASS.
    # id3161: canonical list hardcoded here, not imported from the
    # audit program, so a canonical-list change in audit cannot
    # silently move the test expectation with it.
    CANONICAL_HARDCODED = ["plaster", "brick", "roofTile",
                           "wood", "concrete"]
    REVERSED_ARGV = "concrete,wood,roofTile,brick,plaster"
    EXPECTED_STDERR = ""
    audit = root / "tools/audit_building_materials_v23.py"
    fixtures = root / "tools/fixtures/building-shader-v23"
    gate_mode = ("MODE gate canonical-expect="
                 "plaster,brick,roofTile,wood,concrete require=1 "
                 "source=default")
    gate_mode_explicit = ("MODE gate canonical-expect="
                          "plaster,brick,roofTile,wood,concrete "
                          "require=1 source=explicit")
    gate_mismatch_mode = "MODE gate-mismatch require=1 source=explicit"
    non_gate_mode = ("MODE non-gate NOT-A-GATE canonical-gate=off "
                     "source=explicit")
    non_gate_mode_default = ("MODE non-gate NOT-A-GATE "
                             "canonical-gate=off source=default")

    def first_line(out):
        lines = out.splitlines()
        return lines[0] if lines else ""

    def run_audit(argv, cwd=None):
        # stderr expectation (id3161): hardcoded empty stderr,
        # asserted verbatim on every audit run below.
        r = subprocess.run([sys.executable, str(audit)] + argv,
                           cwd=cwd, capture_output=True, text=True)
        stderr_ok = r.stderr == EXPECTED_STDERR
        if not stderr_ok:
            print(f"FAIL audit stderr expectation: argv={argv} "
                  f"stderr={r.stderr!r} (want {EXPECTED_STDERR!r})")
        return r, stderr_ok

    r, stderr_ok = run_audit([], cwd=fixtures)
    gate_default_run = r
    proof = (stderr_ok and r.returncode != 0
             and "FAIL expected material missing"
             in r.stdout and "PASS" not in r.stdout
             and first_line(r.stdout) == gate_mode)
    print(f"{'PASS' if proof else 'FAIL'} audit no-args in fixture "
          f"dir: exit={r.returncode} (want non-zero, canonical gate); "
          f"MODE first line exact: {first_line(r.stdout) == gate_mode}")
    ok &= proof
    r, stderr_ok = run_audit([str(fixtures / "good.mat"),
                              "--root", str(fixtures), "--non-gate",
                              "--expect", "good"])
    proof = (stderr_ok and r.returncode == 0
             and "NOT-A-GATE" in r.stdout
             and "PASS" not in r.stdout
             and first_line(r.stdout) == non_gate_mode)
    print(f"{'PASS' if proof else 'FAIL'} audit fixture --non-gate: "
          f"exit={r.returncode} (want 0, NOT-A-GATE marked, no PASS); "
          f"MODE first line exact: {first_line(r.stdout) == non_gate_mode}")
    ok &= proof
    # Non-gate source=default real run (id3161): --non-gate with
    # --expect omitted defaults to the canonical list, so the
    # good fixture alone misses the five canonical stems.
    r, stderr_ok = run_audit([str(fixtures / "good.mat"),
                              "--root", str(fixtures), "--non-gate"])
    non_gate_default_run = r
    proof = (stderr_ok and r.returncode != 0
             and "NOT-A-GATE" in r.stdout
             and "PASS" not in r.stdout
             and first_line(r.stdout) == non_gate_mode_default)
    print(f"{'PASS' if proof else 'FAIL'} audit fixture --non-gate "
          f"source=default: exit={r.returncode} (want non-zero, "
          f"canonical stems missing); MODE first line exact: "
          f"{first_line(r.stdout) == non_gate_mode_default}")
    ok &= proof
    # Paired default/explicit assertions (id3161), gate pair and
    # non-gate pair: per-stream source= counts, stdout verbatim
    # equal after replace on the explicit run, stderr verbatim
    # equal with no replace, exit codes equal.
    def paired(name, default_run, explicit_run):
        counts_ok = (
            default_run.stdout.count("source=default") == 1
            and default_run.stdout.count("source=explicit") == 0
            and explicit_run.stdout.count("source=explicit") == 1
            and explicit_run.stdout.count("source=default") == 0
            and default_run.stderr.count("source=") == 0
            and explicit_run.stderr.count("source=") == 0)
        stdout_ok = (explicit_run.stdout.replace(
            "source=explicit", "source=default")
            == default_run.stdout)
        stderr_pair_ok = explicit_run.stderr == default_run.stderr
        exit_ok = explicit_run.returncode == default_run.returncode
        proof = counts_ok and stdout_ok and stderr_pair_ok and exit_ok
        print(f"{'PASS' if proof else 'FAIL'} audit paired "
              f"default/explicit ({name}): per-stream counts "
              f"{counts_ok}, stdout replace-equal {stdout_ok}, "
              f"stderr verbatim equal {stderr_pair_ok}, "
              f"exit equal {exit_ok} "
              f"({default_run.returncode} vs "
              f"{explicit_run.returncode})")
        return proof

    r, stderr_ok = run_audit(
        ["--expect", ",".join(CANONICAL_HARDCODED)], cwd=fixtures)
    proof = stderr_ok and paired("gate", gate_default_run, r)
    ok &= proof
    r, stderr_ok = run_audit(
        [str(fixtures / "good.mat"), "--root", str(fixtures),
         "--non-gate",
         "--expect", ",".join(CANONICAL_HARDCODED)])
    proof = stderr_ok and paired("non-gate", non_gate_default_run, r)
    ok &= proof
    # Bad fixture: the 9 FAIL check names are hardcoded and asserted
    # as an exact set (any added/removed/renamed FAIL breaks this).
    expected_bad_fails = {
        "_VertexColor", "_SmoothScale", "_UseMask", "_WetBandHeight",
        "_NorthDirXZ", "_WetStrength", "_MossStrength",
        "_MacroStrength", "_NoiseTex",
    }
    r, stderr_ok = run_audit([str(fixtures / "bad.mat"),
                              "--root", str(fixtures), "--non-gate",
                              "--expect", "bad"])
    # Double assertion: (a) identity multiset of the 9 check names
    # equals the hardcoded multiset exactly (duplicates count);
    # (b) FAIL total lines exactly 9, counting every line carrying
    # FAIL -- including any that do not match the check-name regex,
    # so a malformed extra FAIL line cannot hide from (a).
    bad_names = []
    fail_total_lines = 0
    for ln in r.stdout.splitlines():
        if "FAIL" in ln:
            fail_total_lines += 1
        m = re.match(r"NOT-A-GATE FAIL .*?: (_\w+)(?:=| )", ln)
        if m:
            bad_names.append(m.group(1))
    multiset_ok = (collections.Counter(bad_names)
                   == collections.Counter(expected_bad_fails))
    proof = (stderr_ok and r.returncode != 0 and fail_total_lines == 9
             and multiset_ok
             and "PASS" not in r.stdout
             and first_line(r.stdout) == non_gate_mode)
    print(f"{'PASS' if proof else 'FAIL'} audit bad fixture 9 FAIL "
          f"multiset exact + FAIL total lines exactly 9: "
          f"exit={r.returncode} fail-total-lines={fail_total_lines} "
          f"multiset-ok={multiset_ok} names={sorted(bad_names)} "
          f"(want exactly {sorted(expected_bad_fails)})")
    ok &= proof
    # Expect missing one: caught-by check name asserted exactly.
    r, stderr_ok = run_audit([str(fixtures / "good.mat"),
                              "--root", str(fixtures), "--non-gate",
                              "--expect", "good,plaster"])
    missing = re.findall(
        r"NOT-A-GATE FAIL (expected material missing): (\w+)",
        r.stdout)
    proof = (stderr_ok and r.returncode != 0
             and missing == [("expected material missing", "plaster")]
             and "PASS" not in r.stdout
             and first_line(r.stdout) == non_gate_mode)
    print(f"{'PASS' if proof else 'FAIL'} audit expect missing one: "
          f"exit={r.returncode} caught-by={missing} "
          f"(want exactly [('expected material missing', 'plaster')])")
    ok &= proof
    # Explicit --expect not equal to canonical: gate mismatch,
    # exit exactly 2, mismatch MODE first line exact, no PASS.
    r, stderr_ok = run_audit([str(fixtures / "good.mat"),
                              "--root", str(fixtures),
                              "--expect", "plaster"])
    proof = (stderr_ok and r.returncode == 2
             and first_line(r.stdout) == gate_mismatch_mode
             and "PASS" not in r.stdout)
    print(f"{'PASS' if proof else 'FAIL'} audit explicit expect "
          f"mismatch: exit={r.returncode} (want exactly 2); "
          f"MODE first line exact: "
          f"{first_line(r.stdout) == gate_mismatch_mode}; "
          f"no PASS: {'PASS' not in r.stdout}")
    ok &= proof
    # Explicit reordered canonical --expect: source=explicit on the
    # MODE line and the gate passes on a synthetic five-material set
    # (good fixture copied under the five canonical stems).
    # Two-layer assertion, layer 1 (literal): reversed argv is
    # exactly the reversed hardcoded canonical list, same stem
    # set, different order. Layer 2 is the real run below.
    layer1 = (REVERSED_ARGV.split(",")
              == list(reversed(CANONICAL_HARDCODED))
              and set(REVERSED_ARGV.split(","))
              == set(CANONICAL_HARDCODED)
              and REVERSED_ARGV.split(",") != CANONICAL_HARDCODED)
    print(f"{'PASS' if layer1 else 'FAIL'} reversed argv literal "
          f"two-layer assertion layer 1: {REVERSED_ARGV!r} vs "
          f"hardcoded canonical {CANONICAL_HARDCODED}")
    ok &= layer1
    with tempfile.TemporaryDirectory() as td:
        troot = pathlib.Path(td)
        for stem in CANONICAL_HARDCODED:
            shutil.copyfile(fixtures / "good.mat",
                            troot / f"{stem}.mat")
        for meta in ("mask.png.meta", "noise.png.meta"):
            shutil.copyfile(fixtures / meta, troot / meta)
        r, stderr_ok = run_audit(
            ["--root", str(troot), "--require",
             "--expect", REVERSED_ARGV])
    proof = (stderr_ok and r.returncode == 0
             and first_line(r.stdout) == gate_mode_explicit
             and "PASS gate: 5/5" in r.stdout)
    print(f"{'PASS' if proof else 'FAIL'} audit explicit reordered "
          f"canonical expect: exit={r.returncode} (want 0); "
          f"MODE first line exact (source=explicit): "
          f"{first_line(r.stdout) == gate_mode_explicit}; "
          f"PASS gate 5/5: {'PASS gate: 5/5' in r.stdout}")
    ok &= proof
    print("seeded-fault tests:", "PASS" if ok else "FAIL")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
