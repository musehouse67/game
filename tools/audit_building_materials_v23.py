#!/usr/bin/env python3
"""Material audit for building shader v2.3 (id3100/id3114). Rerunnable.

Audits Unity .mat files that carry building-shader properties
(_UseMask/_WetStrength/_MossStrength). Any mismatch is FAIL:

  _VertexColor == 0, _SmoothScale == 1, _UseMask exactly 0 or 1,
  _WetBandHeight in [0.60, 1.20], _NorthDirXZ non-zero (xy),
  _MaskTex assigned when _UseMask=1, _NoiseTex assigned when
  wet/moss enabled, assigned mask/noise textures linear (non-sRGB,
  verified via the texture .meta sRGBTexture flag when resolvable
  in-repo; unresolvable GUID is FAIL), _WetStrength/_MossStrength/
  _MacroStrength each in [0, 1]. A missing value for any required
  property is FAIL (no silent shader-default reliance).

Capture gate is fixed to --require plus --expect with the expected
material list (plaster,brick,roofTile,wood,concrete); every expected
material is reconciled by name and a missing one is FAIL. Fixtures
under tools/fixtures/ are excluded from a bare root scan (they are
test inputs, incl. a deliberately bad one); pass them explicitly to
audit them. Mesh COLOR is not checked from .mat: inconclusive.

Mesh COLOR authoring cannot be verified from .mat alone and is NOT
checked here. Run from repo root:

    python3 tools/audit_building_materials_v23.py [paths...] [--root .]
        [--require]

With no paths, scans --root recursively for *.mat. If no building
.mat is found, prints an explicit notice and exits 0 (use --require
to make that a failure). Exits non-zero on any FAIL.
"""
import argparse
import pathlib
import re
import sys

MARKERS = ("_UseMask", "_WetStrength", "_MossStrength")


def parse_mat(text):
    floats, texenvs, colors = {}, {}, {}
    section = None
    current = None
    for line in text.splitlines():
        m = re.match(r"\s*m_(TexEnvs|Floats|Colors):\s*$", line)
        if m:
            section, current = m.group(1), None
            continue
        if re.match(r" {0,4}m_\w+:", line) and section:
            section, current = None, None
        m = re.match(r"\s*- (_\w+):\s*(.*)$", line)
        if m and section:
            current, rest = m.group(1), m.group(2).strip()
            if section == "Floats" and rest:
                try:
                    floats[current] = float(rest)
                except ValueError:
                    pass
            elif section == "Colors" and rest:
                vals = re.findall(r"[-+0-9.eE]+", rest)
                if len(vals) >= 2:
                    colors[current] = [float(v) for v in vals]
            continue
        if section == "TexEnvs" and current:
            m = re.search(r"m_Texture:\s*\{fileID:\s*(-?\d+)"
                          r"(?:,\s*guid:\s*([0-9a-fA-F]+))?", line)
            if m:
                texenvs[current] = (int(m.group(1)), m.group(2))
    return floats, texenvs, colors


def meta_srgb(root, guid):
    """Return True/False for sRGBTexture flag, None if unresolved."""
    if not guid:
        return None
    for meta in root.rglob("*.meta"):
        try:
            text = meta.read_text(encoding="utf-8", errors="ignore")
        except OSError:
            continue
        if re.search(rf"^guid:\s*{guid}\s*$", text, re.M):
            m = re.search(r"sRGBTexture:\s*(\d+)", text)
            return bool(int(m.group(1))) if m else None
    return None


def audit(path, root):
    text = path.read_text(encoding="utf-8", errors="ignore")
    floats, texenvs, colors = parse_mat(text)
    fails = []

    def eq(name, want):
        got = floats.get(name)
        if got is None or abs(got - want) > 1e-6:
            fails.append(f"{name}={got} (want {want})")

    eq("_VertexColor", 0.0)
    eq("_SmoothScale", 1.0)
    use_mask = floats.get("_UseMask")
    if use_mask not in (0.0, 1.0):
        fails.append(f"_UseMask={use_mask} (want exactly 0 or 1)")
    band = floats.get("_WetBandHeight")
    if band is None or not (0.60 <= band <= 1.20):
        fails.append(f"_WetBandHeight={band} (want [0.60, 1.20])")
    north = colors.get("_NorthDirXZ")
    if not north or (abs(north[0]) < 1e-8 and abs(north[1]) < 1e-8):
        fails.append(f"_NorthDirXZ={north} (want non-zero xy)")
    for name in ("_WetStrength", "_MossStrength", "_MacroStrength"):
        v = floats.get(name)
        if v is None:
            fails.append(f"{name} missing (missing value is FAIL)")
        elif not (0.0 <= v <= 1.0):
            fails.append(f"{name}={v} (want [0, 1])")
    wet_moss = (floats.get("_WetStrength", 0) > 0
                or floats.get("_MossStrength", 0) > 0)
    for name, needed in (("_MaskTex", use_mask == 1.0),
                         ("_NoiseTex", wet_moss)):
        if not needed:
            continue
        file_id, guid = texenvs.get(name, (0, None))
        if file_id == 0:
            fails.append(f"{name} unassigned but required")
            continue
        srgb = meta_srgb(root, guid)
        if srgb is None:
            fails.append(f"{name} linear import unverifiable "
                         f"(guid {guid} meta not found in repo)")
        elif srgb:
            fails.append(f"{name} imported sRGB (want linear/non-sRGB)")
    return fails


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("paths", nargs="*")
    ap.add_argument("--root", default=".")
    ap.add_argument("--require", action="store_true",
                    help="fail if no building .mat is found "
                         "(capture gate: always pass this)")
    ap.add_argument("--expect", default="",
                    help="comma-separated expected material names; "
                         "each must be present among audited .mat "
                         "file stems, a missing one is FAIL")
    args = ap.parse_args()
    root = pathlib.Path(args.root).resolve()
    candidates = []
    for p in args.paths:
        p = pathlib.Path(p)
        candidates += sorted(p.rglob("*.mat")) if p.is_dir() else [p]
    if not args.paths:
        fixtures = root / "tools" / "fixtures"
        candidates = [p for p in sorted(root.rglob("*.mat"))
                      if fixtures not in p.parents]
    mats = [p for p in candidates if p.is_file() and any(
        m in p.read_text(encoding="utf-8", errors="ignore")
        for m in MARKERS)]
    expected = [e.strip() for e in args.expect.split(",") if e.strip()]
    if not mats:
        print(f"NOTICE: no building .mat found "
              f"({len(candidates)} .mat scanned under {root}); "
              f"material audit not run on any material.")
        if expected:
            for e in expected:
                print(f"FAIL expected material missing: {e}")
            return 1
        return 1 if args.require else 0
    failed = 0
    for mat in mats:
        fails = audit(mat, root)
        if fails:
            failed += 1
            for f in fails:
                print(f"FAIL {mat}: {f}")
        else:
            print(f"PASS {mat}")
    present = {p.stem for p in mats}
    for e in expected:
        if e not in present:
            failed += 1
            print(f"FAIL expected material missing: {e} "
                  f"(present: {sorted(present)})")
    print(f"\n{len(mats) - failed if failed <= len(mats) else 0}"
          f"/{len(mats)} building materials passed "
          f"audit (mesh COLOR not checked from .mat: inconclusive)")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
