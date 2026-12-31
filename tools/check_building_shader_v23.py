#!/usr/bin/env python3
"""Static self-check for building shader v2.3 (roundtable id3074-3086, id3100).

Self-check list only -- NOT evidence, NOT a compile check. Unity compile
remains unverified (license). Run from repo root:

    python3 tools/check_building_shader_v23.py [--root .]

Exits non-zero if any check fails.
"""
import argparse
import pathlib
import re
import sys

SHADER = "SnowVillage/Assets/_Snow/Resources/ArtSample/PBR.shader"
DOCS = "docs/building-shader-v23.md"
AUDIT = "tools/audit_building_materials_v23.py"
FAULTS = "tools/test_building_shader_v23_faults.py"

checks = []


def check(name, ok):
    checks.append((name, bool(ok)))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--root", default=".")
    args = ap.parse_args()
    root = pathlib.Path(args.root)
    shader_path, docs_path = root / SHADER, root / DOCS
    audit_path = root / AUDIT
    faults_path = root / FAULTS
    check("shader file exists", shader_path.is_file())
    check("docs file exists", docs_path.is_file())
    check("audit file exists", audit_path.is_file())
    check("faults file exists", faults_path.is_file())
    if not (shader_path.is_file() and docs_path.is_file()
            and audit_path.is_file() and faults_path.is_file()):
        return report()
    s = shader_path.read_text(encoding="utf-8")
    d = docs_path.read_text(encoding="utf-8")
    a = audit_path.read_text(encoding="utf-8")
    f = faults_path.read_text(encoding="utf-8")
    flat = re.sub(r"\s+", " ", s)

    # --- geometric normal (id3100) ---
    check("geomWorldNormal varying declared in Input",
          "float3 geomWorldNormal;" in s)
    check("vert sets geomWorldNormal from vertex normal",
          "o.geomWorldNormal = UnityObjectToWorldNormal(v.normal);" in s)
    check("geomN normalized in surf",
          "float3 geomN = normalize(IN.geomWorldNormal);" in s)
    check("no WorldNormalVector (normal-mapped) use",
          "WorldNormalVector" not in s)
    check("classification ny from geomN", "float ny = geomN.y;" in s)
    check("triplanar weights from geomN",
          "pow(abs(geomN), 4.0)" in s)
    check("northFactor xz from geomN", "float2 xz = geomN.xz;" in s)
    check("normal-mapped o.Normal still set for lighting",
          "o.Normal = normalize(" in s)
    # --- negative checks (id3114) ---
    code_nc = re.sub(r"//.*", "", s)
    check("no dead Input worldNormal declaration",
          not re.search(r"float3\s+worldNormal\s*;", code_nc))
    check("o.Normal write-only (never read)",
          len(re.findall(r"o\.Normal\s*=(?!=)", code_nc)) == 1
          and len(re.findall(r"o\.Normal\b(?!\s*=(?!=))", code_nc)) == 0)
    for var in ("geomN", "ny", "triW", "northFactor"):
        # Plain, component (.y), swizzle (.xyz) and compound (+= etc.)
        # assignments all count. Known limitation (docs): spaced
        # component form `geomN . y =` is not matched.
        assigns = re.findall(
            rf"\b{var}\b(?:\.[A-Za-z]{{1,4}})?\s*"
            rf"(?:\+\+|--|[-+*/]?=(?!=))", code_nc)
        check(f"{var} assigned exactly once", len(assigns) == 1)

    # --- mask branch / legacy branch ---
    check("_UseMask default 0", '_UseMask ("Use Mask (0 or 1)", Float) = 0' in s)
    check("mask branch metallic=R", "o.Metallic = mask.r;" in s)
    check("mask branch AO=G to o.Occlusion", "o.Occlusion = mask.g;" in s)
    check("mask branch smoothness=A", "baseSmoothness = mask.a;" in s)
    code = re.sub(r"//.*", "", s)
    check("mask.B never read as value", "mask.b" not in code)
    check("legacy AO=1", "o.Occlusion = 1.0;" in s)
    check("legacy smoothness formula saturate((1-rough)*_SmoothScale)",
          "baseSmoothness = saturate((1.0 - rough) * _SmoothScale);" in s)
    check("rough_macro modulation present",
          "rough = saturate(rough * (0.92 + macro * 0.16));" in s)

    # --- height / noise / formulas ---
    check("h = saturate(color.a) * 6.0",
          "float h = saturate(IN.color.a) * 6.0;" in s)
    check("exactly 3 noise samples", s.count("tex2D(_NoiseTex") == 3)
    for plane in ("yz", "xz", "xy"):
        check(f"triplanar uv worldPos.{plane}/2.0",
              f"IN.worldPos.{plane} / 2.0" in s)
    check("noiseMod = 0.65 + 0.35n", "float noiseMod = 0.65 + 0.35 * n;" in s)
    check("northFactor smoothstep(0,0.707)", "smoothstep(0.0, 0.707" in s)
    check("northFactor |xz|<1e-4 -> 0.5", "xzLen < 1e-4" in s and "? 0.5" in s)
    check("_NorthDirXZ default (0,-1)", "_NorthDirXZ (\"North Dir XZ\", Vector) = (0,-1,0,0)" in s)
    check("wet formula", "_WetStrength * (1.0 - smoothstep(0.0, _WetBandHeight, h)) * noiseMod" in flat)
    check("wall moss gate |ny|<=0.342", "abs(ny) <= 0.342" in s)
    check("wall moss formula", "(0.25 + 0.75 * northFactor)" in s)
    check("heightFactor formula", "1.0 - 0.6 * smoothstep(0.0, 2.4, h)" in s)
    check("roof moss gate ny>=0.5", "else if (ny >= 0.5)" in s)
    check("roof moss formula", "smoothstep(0.5, 0.85, ny)" in s
          and "(0.7 + 0.3 * northFactor)" in s)
    check("moss lerp to _MossColor saturate(moss)",
          "lerp(c.rgb, _MossColor.rgb, saturate(moss))" in s)
    check("_MossColor default linear(0.035,0.070,0.020)",
          "(0.035,0.070,0.020,1)" in s)
    check("wet darken 1-0.45saturate(wet)",
          "albedo *= 1.0 - 0.45 * saturate(wet);" in s)
    check("smoothness +0.35wet -0.25moss",
          "+ 0.35 * saturate(wet)" in s and "- 0.25 * saturate(moss)" in s)
    check("no sRGB conversion helpers",
          not re.search(r"\b(GammaToLinearSpace|LinearToGammaSpace|pow\([^)]*2\.2)", s))
    check("braces balanced", s.count("{") == s.count("}"))
    for preset in ("0.85", "0.60", "0.70", "0.75", "0.45", "0.90",
                   "0.35", "0.80", "0.50", "1.00"):
        check(f"preset value {preset} in shader comments", preset in s)

    # --- audit MODE first line, exact content (incl. source=) ---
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
    for const, line in (("GATE_MODE_LINE", gate_mode),
                        ("GATE_MODE_LINE_EXPLICIT", gate_mode_explicit),
                        ("GATE_MISMATCH_MODE_LINE", gate_mismatch_mode),
                        ("NON_GATE_MODE_LINE", non_gate_mode),
                        ("NON_GATE_MODE_LINE_DEFAULT",
                         non_gate_mode_default)):
        check(f"audit {const} exact", f'{const} = "{line}"' in a)
        check(f"docs {const} exact", line in d)
    check("audit echoes MODE as first line",
          "print(GATE_MISMATCH_MODE_LINE if gate_fails else" in a
          and "print(NON_GATE_MODE_LINE if source ==" in a)
    check("audit source tracks explicit --expect",
          'source = "explicit" if args.expect is not None else "default"'
          in a)
    check("audit mismatch MODE has no canonical-expect field",
          "gate-mismatch canonical-expect" not in a)
    # --- faults literals (id3161): five MODE lines hardcoded, ---
    # --- paired default/explicit, stderr expectation, reversed ---
    for name, line in (("gate default", gate_mode),
                       ("gate explicit", gate_mode_explicit),
                       ("gate mismatch", gate_mismatch_mode),
                       ("non-gate explicit", non_gate_mode),
                       ("non-gate default", non_gate_mode_default)):
        # Literal may be split across adjacent string parts in the
        # faults source; compare with quotes/whitespace removed.
        squashed = re.sub(r'["\'\s+()]', "", f)
        check(f"faults {name} MODE literal hardcoded",
              re.sub(r"\s", "", line) in squashed)
    check("faults canonical hardcoded not imported",
          'CANONICAL_HARDCODED = ["plaster", "brick", "roofTile",'
          in f and "import audit" not in f
          and "CANONICAL_EXPECT" not in f)
    check("faults reversed argv hardcoded literal",
          'REVERSED_ARGV = "concrete,wood,roofTile,brick,plaster"' in f)
    check("faults reversed two-layer assertion",
          "REVERSED_ARGV.split" in f and "reversed(CANONICAL_HARDCODED)" in f)
    check("faults stderr expectation hardcoded",
          'EXPECTED_STDERR = ""' in f and "stderr == EXPECTED_STDERR" in f)
    check("faults paired replace assertion",
          'replace(\n            "source=explicit", "source=default")'
          in f)

    # --- docs: audit lock + self-check naming (id3100) ---
    for frag in ("_VertexColor = 0", "_SmoothScale = 1",
                 "saturate((1 - rough_macro) * _SmoothScale)",
                 "simplified", "_MacroStrength",
                 "_UseMask` is exactly 0 or 1",
                 "_WetBandHeight` in [0.60, 1.20]",
                 "_NorthDirXZ` non-zero", "linear (non-sRGB)",
                 "Mesh has COLOR", "any mismatch is FAIL",
                 "visual-unchanged only, not performance-unchanged",
                 "self-check list", "not\nevidence",
                 "tools/check_building_shader_v23.py",
                 "tools/test_building_shader_v23_faults.py",
                 "tools/audit_building_materials_v23.py",
                 "_WetStrength`, `_MossStrength` and `_MacroStrength`",
                 "in [0, 1]", "missing value is FAIL",
                 "capture gate is fixed to `--require`",
                 "expected material list", "missing one is FAIL",
                 "mesh COLOR not checked: inconclusive",
                 "geomN . y =", "known limitation",
                 "Canonical gate by default",
                 "Omitting flags therefore",
                 "cannot PASS", "FAIL gate:", "--non-gate",
                 "NOT-A-GATE", "never\nprints PASS",
                 "Manifest naming lock", "file-name stem",
                 "case-sensitive, no prefix", "duplicated stem is FAIL",
                 "STEM-ACTUAL", "STEM-EXPECTED",
                 "I-component-compound", "exact match asserted",
                 "not claimed closed",
                 "bad fixture 9 FAIL check-name set",
                 "hardcoded exact-set equality",
                 "expected material missing",
                 "MODE line is the first line",
                 "source=default", "source=explicit",
                 "gate-mismatch", "multiset",
                 "FAIL total lines exactly 9",
                 "explicit reordered canonical",
                 "MODE gate-mismatch require=1 source=explicit",
                 "no canonical-expect field",
                 "non-gate source=default",
                 "Paired default/explicit",
                 "per-stream counts",
                 "stderr verbatim equal",
                 "exit codes equal",
                 "stderr expectation",
                 "concrete,wood,roofTile,brick,plaster",
                 "not imported",
                 "two-layer assertion",
                 "FAIL line classification",
                 "summary line contains no FAIL",
                 "negative scan withdrawn",
                 "Compile NOT verified"):
        check(f"docs contains: {frag[:48]}", frag in d)
    check("docs does not claim 25/25 PASS as evidence",
          "25/25 PASS, script-verified" not in d)
    return report()


def report():
    failed = 0
    for name, ok in checks:
        print(("PASS " if ok else "FAIL ") + name)
        failed += 0 if ok else 1
    print(f"\n{len(checks) - failed}/{len(checks)} self-checks passed"
          " (self-check list, not evidence; compile not verified)")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
