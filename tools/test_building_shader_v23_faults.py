#!/usr/bin/env python3
"""Seeded-fault tests for check_building_shader_v23.py (id3114).

Injects each fault into a temp copy of the shader/docs tree (originals
untouched) and requires the checker to exit non-zero. Also requires the
pristine tree to pass. Run from repo root:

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

FAULTS = {
    "A remove normalize(geomWorldNormal)": (
        "float3 geomN = normalize(IN.geomWorldNormal);",
        "float3 geomN = IN.geomWorldNormal;"),
    "B ny from normal-mapped o.Normal.y": (
        "float ny = geomN.y;",
        "float ny = o.Normal.y;"),
    "C ny overwritten with o.Normal.y": (
        "float ny = geomN.y;",
        "float ny = geomN.y;\n            ny = o.Normal.y;"),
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
    pristine = run_checker(root)
    print(f"{'PASS' if pristine.returncode == 0 else 'FAIL'} "
          f"pristine checker exit={pristine.returncode} (want 0)")
    ok &= pristine.returncode == 0
    for name, (old, new) in FAULTS.items():
        if shader.count(old) != 1:
            print(f"FAIL {name}: anchor not unique ({shader.count(old)})")
            ok = False
            continue
        with tempfile.TemporaryDirectory() as td:
            troot = pathlib.Path(td)
            for rel in (SHADER, DOCS, CHECKER):
                dst = troot / rel
                dst.parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(root / rel, dst)
            (troot / SHADER).write_text(shader.replace(old, new),
                                        encoding="utf-8")
            r = run_checker(troot)
            caught = r.returncode != 0
            fails = [ln for ln in r.stdout.splitlines()
                     if ln.startswith("FAIL")]
            print(f"{'PASS' if caught else 'FAIL'} fault {name}: "
                  f"checker exit={r.returncode} (want non-zero); "
                  f"caught by: {'; '.join(fails) or 'none'}")
            ok &= caught
    print("seeded-fault tests:", "PASS" if ok else "FAIL")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())
