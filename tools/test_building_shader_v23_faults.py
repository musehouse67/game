#!/usr/bin/env python3
"""Seeded-fault tests for check_building_shader_v23.py (id3114).

Injects each fault into a temp copy of the shader/docs tree (originals
untouched) and requires the checker to exit non-zero AND to be caught
by the expected named check. The pristine tree also runs from a temp
copy and must pass. Run from repo root:

    python3 tools/test_building_shader_v23_faults.py [--root .]
"""
import argparse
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


def run_checker(root):
    return subprocess.run(
        [sys.executable, str(root / CHECKER), "--root", str(root)],
        capture_output=True, text=True)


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
                    "tools/audit_building_materials_v23.py"):
            dst = troot / rel
            dst.parent.mkdir(parents=True, exist_ok=True)
            shutil.copyfile(root / rel, dst)
        (troot / SHADER).write_text(shader_text, encoding="utf-8")
        return td, troot

    td, troot = temp_tree(shader)
    with td:
        pristine = run_checker(troot)
    print(f"{'PASS' if pristine.returncode == 0 else 'FAIL'} "
          f"pristine (temp copy) checker exit={pristine.returncode} (want 0)")
    ok &= pristine.returncode == 0
    for name, fault in FAULTS.items():
        old, new, expected = fault[:3]
        exact = len(fault) > 3 and fault[3]
        if shader.count(old) != 1:
            print(f"FAIL {name}: anchor not unique ({shader.count(old)})")
            ok = False
            continue
        td, troot = temp_tree(shader.replace(old, new))
        with td:
            r = run_checker(troot)
        fails = [ln[5:] for ln in r.stdout.splitlines()
                 if ln.startswith("FAIL ")]
        caught = r.returncode != 0 and expected in fails
        if exact:
            caught = r.returncode != 0 and fails == [expected]
        print(f"{'PASS' if caught else 'FAIL'} fault {name}: "
              f"checker exit={r.returncode} (want non-zero); "
              f"caught-by expected '{expected}': "
              f"{'yes' if expected in fails else 'NO'}"
              f"{' (exact match required)' if exact else ''}; "
              f"all fails: {'; '.join(fails) or 'none'}")
        ok &= caught
    # Audit gate proofs (id3130): no-argument run inside the fixture
    # directory defaults to the canonical five-stem gate and must
    # FAIL (fixtures are not the canonical materials); the fixture
    # exemption requires explicit --non-gate, is marked NOT-A-GATE
    # and must not print PASS.
    audit = root / "tools/audit_building_materials_v23.py"
    fixtures = root / "tools/fixtures/building-shader-v23"
    gate_mode = ("MODE gate canonical-expect="
                 "plaster,brick,roofTile,wood,concrete require=1")
    non_gate_mode = "MODE non-gate NOT-A-GATE canonical-gate=off"

    def first_line(out):
        lines = out.splitlines()
        return lines[0] if lines else ""

    r = subprocess.run([sys.executable, str(audit)], cwd=fixtures,
                       capture_output=True, text=True)
    proof = (r.returncode != 0 and "FAIL expected material missing"
             in r.stdout and "PASS" not in r.stdout
             and first_line(r.stdout) == gate_mode)
    print(f"{'PASS' if proof else 'FAIL'} audit no-args in fixture "
          f"dir: exit={r.returncode} (want non-zero, canonical gate); "
          f"MODE first line exact: {first_line(r.stdout) == gate_mode}")
    ok &= proof
    r = subprocess.run([sys.executable, str(audit), str(fixtures / "good.mat"),
                        "--root", str(fixtures), "--non-gate",
                        "--expect", "good"],
                       capture_output=True, text=True)
    proof = (r.returncode == 0 and "NOT-A-GATE" in r.stdout
             and "PASS" not in r.stdout
             and first_line(r.stdout) == non_gate_mode)
    print(f"{'PASS' if proof else 'FAIL'} audit fixture --non-gate: "
          f"exit={r.returncode} (want 0, NOT-A-GATE marked, no PASS); "
          f"MODE first line exact: {first_line(r.stdout) == non_gate_mode}")
    ok &= proof
    # Bad fixture: the 9 FAIL check names are hardcoded and asserted
    # as an exact set (any added/removed/renamed FAIL breaks this).
    expected_bad_fails = {
        "_VertexColor", "_SmoothScale", "_UseMask", "_WetBandHeight",
        "_NorthDirXZ", "_WetStrength", "_MossStrength",
        "_MacroStrength", "_NoiseTex",
    }
    r = subprocess.run([sys.executable, str(audit),
                        str(fixtures / "bad.mat"),
                        "--root", str(fixtures), "--non-gate",
                        "--expect", "bad"],
                       capture_output=True, text=True)
    bad_names = set()
    bad_lines = 0
    for ln in r.stdout.splitlines():
        m = re.match(r"NOT-A-GATE FAIL .*?: (_\w+)(?:=| )", ln)
        if m:
            bad_names.add(m.group(1))
            bad_lines += 1
    proof = (r.returncode != 0 and bad_lines == 9
             and bad_names == expected_bad_fails
             and "PASS" not in r.stdout
             and first_line(r.stdout) == non_gate_mode)
    print(f"{'PASS' if proof else 'FAIL'} audit bad fixture 9 FAIL "
          f"check-name set exact: exit={r.returncode} "
          f"fail-lines={bad_lines} names={sorted(bad_names)} "
          f"(want exactly {sorted(expected_bad_fails)})")
    ok &= proof
    # Expect missing one: caught-by check name asserted exactly.
    r = subprocess.run([sys.executable, str(audit),
                        str(fixtures / "good.mat"),
                        "--root", str(fixtures), "--non-gate",
                        "--expect", "good,plaster"],
                       capture_output=True, text=True)
    missing = re.findall(
        r"NOT-A-GATE FAIL (expected material missing): (\w+)",
        r.stdout)
    proof = (r.returncode != 0
             and missing == [("expected material missing", "plaster")]
             and "PASS" not in r.stdout
             and first_line(r.stdout) == non_gate_mode)
    print(f"{'PASS' if proof else 'FAIL'} audit expect missing one: "
          f"exit={r.returncode} caught-by={missing} "
          f"(want exactly [('expected material missing', 'plaster')])")
    ok &= proof
    print("seeded-fault tests:", "PASS" if ok else "FAIL")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
