#!/usr/bin/env python3
"""Seeded-fault tests for check_building_shader_v23.py (id3114).

Injects each fault into a temp copy of the shader/docs tree (originals
untouched) and requires the checker to exit non-zero AND to be caught
by the expected named check. The pristine tree also runs from a temp
copy and must pass. Run from repo root:

    python3 tools/test_building_shader_v23_faults.py [--root .]
"""
import argparse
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
        for rel in (SHADER, DOCS, CHECKER):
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
    r = subprocess.run([sys.executable, str(audit)], cwd=fixtures,
                       capture_output=True, text=True)
    proof = (r.returncode != 0 and "FAIL expected material missing"
             in r.stdout and "PASS" not in r.stdout)
    print(f"{'PASS' if proof else 'FAIL'} audit no-args in fixture "
          f"dir: exit={r.returncode} (want non-zero, canonical gate)")
    ok &= proof
    r = subprocess.run([sys.executable, str(audit), str(fixtures / "good.mat"),
                        "--root", str(fixtures), "--non-gate",
                        "--expect", "good"],
                       capture_output=True, text=True)
    proof = (r.returncode == 0 and "NOT-A-GATE" in r.stdout
             and "PASS" not in r.stdout)
    print(f"{'PASS' if proof else 'FAIL'} audit fixture --non-gate: "
          f"exit={r.returncode} (want 0, NOT-A-GATE marked, no PASS)")
    ok &= proof
    print("seeded-fault tests:", "PASS" if ok else "FAIL")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
