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

Capture gate is enforced in code (id3130), not by docs convention:
with no arguments the audit defaults to the canonical gate --
--require plus --expect plaster,brick,roofTile,wood,concrete -- so
omitting flags can never produce a PASS: the five canonical stems
must all be present and clean, anything else is FAIL. In gate mode
--expect, if given, must equal the canonical five-stem list exactly
(order aside); an empty, malformed, duplicated or non-canonical
list is FAIL (exit 2) before any material is audited. The only
exemption is an explicit --non-gate flag (e.g. for fixtures): its
output is marked NOT-A-GATE on every result line and never prints
PASS, so it cannot be mistaken for gate evidence. Expected
materials are reconciled by .mat file-name stem (manifest naming
lock, see docs): bare stems, case-sensitive, no path and no .mat
suffix; the audit lists every actual stem and every expected stem
one by one, and a missing or duplicated stem is FAIL. Fixtures
under tools/fixtures/ are excluded from a bare root scan (they are
test inputs, incl. a deliberately bad one); audit them only via
--non-gate. Mesh COLOR is not checked from .mat: inconclusive.

Mesh COLOR authoring cannot be verified from .mat alone and is NOT
checked here. Run from repo root:

    python3 tools/audit_building_materials_v23.py
        # canonical gate: --require + five canonical stems (default)
    python3 tools/audit_building_materials_v23.py         tools/fixtures/building-shader-v23/good.mat         --root tools/fixtures/building-shader-v23 --non-gate --expect good
        # fixture exemption only; output marked NOT-A-GATE, no PASS

With no paths, scans --root recursively for *.mat. Under the gate
finding no building .mat, or any canonical stem missing, is FAIL.
Exits non-zero on any FAIL.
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


CANONICAL_EXPECT = ["plaster", "brick", "roofTile", "wood", "concrete"]

# MODE line: echoed as the very first stdout line of every run, exact
# content (checker asserts every string verbatim; faults test asserts
# the first line of default/explicit/mismatch/non-gate runs equals
# them exactly). source= records whether --expect came from the
# canonical default or was given explicitly; an explicit gate
# --expect that does not equal the canonical list gets the mismatch
# marker on the first line (and FAIL gate / exit 2 below). The
# mismatch line carries no canonical-expect field (id3161): the
# rejected explicit list is not echoed as if it were canonical.
GATE_MODE_LINE = "MODE gate canonical-expect=plaster,brick,roofTile,wood,concrete require=1 source=default"
GATE_MODE_LINE_EXPLICIT = "MODE gate canonical-expect=plaster,brick,roofTile,wood,concrete require=1 source=explicit"
GATE_MISMATCH_MODE_LINE = "MODE gate-mismatch require=1 source=explicit"
NON_GATE_MODE_LINE = "MODE non-gate NOT-A-GATE canonical-gate=off source=explicit"
NON_GATE_MODE_LINE_DEFAULT = "MODE non-gate NOT-A-GATE canonical-gate=off source=default"


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("paths", nargs="*")
    ap.add_argument("--root", default=".")
    ap.add_argument("--require", action="store_true", default=True,
                    help="fail if no building .mat is found "
                         "(canonical gate default; kept for explicit "
                         "gate invocations)")
    ap.add_argument("--expect", default=None,
                    help="comma-separated expected material file-name "
                         "stems (bare stem, case-sensitive, no path, "
                         "no .mat suffix). Gate mode: must equal the "
                         "canonical five stems exactly. Default is "
                         "the canonical list, so omitting --expect "
                         "cannot PASS without all five present.")
    ap.add_argument("--non-gate", action="store_true",
                    help="explicit non-gate exemption (fixtures/dev): "
                         "waives canonical gate enforcement; output "
                         "is marked NOT-A-GATE and never prints PASS. "
                         "Never cite as capture-gate evidence.")
    args = ap.parse_args()
    gate = not args.non_gate
    source = "explicit" if args.expect is not None else "default"
    expect_arg = args.expect if args.expect is not None else ",".join(CANONICAL_EXPECT)
    expected = [e.strip() for e in expect_arg.split(",") if e.strip()]
    tag = "" if gate else "NOT-A-GATE "
    if gate:
        gate_fails = []
        if not expected:
            gate_fails.append("--expect empty (canonical gate list is "
                              "plaster,brick,roofTile,wood,concrete; "
                              "use --non-gate for fixture exemption)")
        for e in expected:
            if (e != pathlib.PurePath(e).name or e.endswith(".mat")
                    or any(c.isspace() for c in e)):
                gate_fails.append(
                    f"--expect entry {e!r} is not a bare file-name "
                    f"stem (manifest naming lock: stem only, "
                    f"case-sensitive, no path, no .mat suffix)")
        if len(set(expected)) != len(expected):
            gate_fails.append("--expect contains duplicate stems")
        if expected and sorted(expected) != sorted(CANONICAL_EXPECT):
            gate_fails.append(
                f"--expect {expected} is not the canonical gate list "
                f"{CANONICAL_EXPECT} (fixture/custom lists require "
                f"explicit --non-gate)")
        print(GATE_MISMATCH_MODE_LINE if gate_fails else
              (GATE_MODE_LINE_EXPLICIT if source == "explicit"
               else GATE_MODE_LINE))
        if gate_fails:
            for f in gate_fails:
                print(f"FAIL gate: {f}")
            return 2
    else:
        print(NON_GATE_MODE_LINE if source == "explicit"
              else NON_GATE_MODE_LINE_DEFAULT)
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
    # Stem reconciliation, listed one by one (manifest naming lock).
    for mat in mats:
        print(f"{tag}STEM-ACTUAL {mat.stem}: {mat}")
    if not mats:
        print(f"{tag}NOTICE: no building .mat found "
              f"({len(candidates)} .mat scanned under {root}); "
              f"material audit not run on any material.")
    failed = 0
    for mat in mats:
        fails = audit(mat, root)
        if fails:
            failed += 1
            for f in fails:
                print(f"{tag}FAIL {mat}: {f}")
        elif gate:
            # No PASS until the whole gate succeeds (summary below),
            # so a failing gate run never prints a confusing PASS.
            print(f"OK {mat}")
        else:
            print(f"{tag}OK {mat} (not gate evidence)")
    present = {p.stem for p in mats}
    for stem in sorted(present):
        dup = [str(p) for p in mats if p.stem == stem]
        if len(dup) > 1:
            failed += 1
            print(f"{tag}FAIL duplicate material file-name stem: {stem} "
                  f"({', '.join(dup)}); manifest naming lock allows "
                  f"exactly one .mat per stem in the audited set")
    for e in expected:
        if e in present:
            print(f"{tag}STEM-EXPECTED {e}: present")
        else:
            failed += 1
            print(f"{tag}FAIL expected material missing: {e} "
                  f"(stem {e} absent; actual stems: {sorted(present)})")
    ok_count = len(mats) - min(failed, len(mats))
    if gate and not failed:
        print(f"\nPASS gate: {ok_count}/{len(mats)} building materials "
              f"passed audit (mesh COLOR not checked from .mat: "
              f"inconclusive)")
    elif gate:
        print(f"\nFAIL gate summary: {ok_count}/{len(mats)} building "
              f"materials ok, {failed} failure(s) (mesh COLOR not "
              f"checked from .mat: inconclusive)")
    else:
        print(f"\nNOT-A-GATE: {ok_count}/{len(mats)} building materials "
              f"ok in non-gate scan (not gate evidence; mesh COLOR "
              f"not checked from .mat: inconclusive)")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
