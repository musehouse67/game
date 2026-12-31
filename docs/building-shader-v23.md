# Building shader v2.3 — PBR.shader extension (fat dog)

Base: `f9830228ac2d163d154ba45b6be390de93c08259` (evidence-v6ab-20261230 head).
Branch: `feat/fatdog-building-shader-v23`. Spec: roundtable id3074–3086.
File changed in place: `SnowVillage/Assets/_Snow/Resources/ArtSample/PBR.shader`
(spec path `Assets/_Snow/...` resolved with the `SnowVillage/` repo prefix;
verified against base tree). No scene changes, `MyceliumProto.cs` untouched.
**Compile NOT verified** (Unity license not restored) — static checks only,
no compile pass claimed.

## What was added

- `_MaskTex` (R=metallic, G=AO, B=height sampled-but-unused, A=smoothness)
  and `_UseMask` (0 or 1 only, default 0).
  - `_UseMask=1`: metallic/smoothness/AO from mask only; AO written to
    `o.Occlusion`, never multiplied into albedo. No source multiplying.
  - `_UseMask=0`: legacy path (`_RoughTex`/`_Metallic`), AO = 1.
    Legacy is **visual-unchanged only, not performance-unchanged**: the
    wet/moss block (incl. 3 triplanar noise samples) runs unconditionally,
    so instruction/texture cost rises even at `_WetStrength =
    _MossStrength = 0`.
- Height `h = saturate(input.color.a) * 6.0` (vertex COLOR; mask.A is
  smoothness and is never read as height).
- Shared noise `_NoiseTex` (1K BC4, R channel, linear/non-sRGB import),
  triplanar `uv = worldPos.yz/xz/xy / 2.0`, weights
  `pow(abs(geomN),4)` normalized, `noiseMod = 0.65 + 0.35n`.
- `northFactor = smoothstep(0, 0.707, dot(normalize(geomN.xz),
  _NorthDirXZ=(0,-1)))`, `|xz| < 1e-4` → 0.5.
- `wet = _WetStrength * (1 - smoothstep(0, _WetBandHeight, h)) * noiseMod`.
- Wall moss `|ny| <= 0.342`:
  `_MossStrength * (0.25 + 0.75*northFactor) * heightFactor * noiseMod`,
  `heightFactor = 1 - 0.6*smoothstep(0, 2.4, h)`.
- Roof moss `ny >= 0.5`:
  `_MossStrength * smoothstep(0.5, 0.85, ny) * (0.7 + 0.3*northFactor) * noiseMod`.
- Transition faces `0.342 < |ny| < 0.5`: no moss.
- Output mapping (id3085/3086): albedo → moss
  `lerp(albedo, _MossColor=linear(0.035,0.070,0.020), saturate(moss))` →
  wet `albedo *= 1 - 0.45*saturate(wet)` →
  `smoothness = saturate(base + 0.35*saturate(wet) - 0.25*saturate(moss))`.
- Geometric normal (id3100): classification (wall/roof/transition),
  `northFactor` and triplanar weights all use `geomN =
  normalize(IN.geomWorldNormal)`, an interpolated vertex-normal varying
  set in `vert` via `UnityObjectToWorldNormal(v.normal)` — never the
  normal-mapped normal. The normal-mapped `o.Normal` feeds lighting only;
  `WorldNormalVector` is not used.
- New uniforms: `_WetStrength`, `_MossStrength` (both default 0 so existing
  materials are unchanged), `_WetBandHeight` (default 0.8), `_MossColor`,
  `_NorthDirXZ`, `_NoiseTex`.

## Per-material presets (set on materials, not shader defaults)

| material | _WetStrength | _MossStrength | _WetBandHeight |
|---|---:|---:|---:|
| plaster  | 0.85 | 0.60 | 0.80 |
| brick    | 0.70 | 0.75 | 0.90 |
| roofTile | 0.45 | 0.90 | 0.60 |
| wood     | 0.90 | 0.35 | 0.70 |
| concrete | 0.80 | 0.50 | 1.00 |

## Legacy slot lock + material audit (id3100)

Building materials must satisfy all of the following before capture;
any mismatch is FAIL:

- `_VertexColor = 0` and `_SmoothScale = 1` on building materials.
- Legacy `baseSmoothness = saturate((1 - rough_macro) * _SmoothScale)`
  (`rough_macro` = `_RoughTex.r` with macro modulation). The simplified
  `1 - _RoughTex` form is void and must not be used or cited.
- `_MacroStrength` is declared per material in the pre-capture audit
  table (no silent reliance on the shader default).
- `_UseMask` is exactly 0 or 1.
- `_WetBandHeight` in [0.60, 1.20].
- `_NorthDirXZ` non-zero.
- `_MaskTex` assigned when `_UseMask = 1`; `_NoiseTex` assigned when
  wet/moss is enabled; both imported linear (non-sRGB).
- Mesh has COLOR (vertex color, A = height01) authored.

## Self-check list (not evidence)

The earlier "25/25 PASS" is renamed a **self-check list**; it is not
evidence and must not be cited as such. The rerunnable checker is
`tools/check_building_shader_v23.py`:

```text
python3 tools/check_building_shader_v23.py            # from repo root
python3 tools/check_building_shader_v23.py --root .   # explicit root
```

It statically checks the shader formulas/branches/uniforms, the
geometric-normal varying, and the audit/doc statements above, prints
each check, and exits non-zero on any failure. Negative checks (id3114):
no dead `worldNormal` declaration in `Input`; `o.Normal` is write-only
(never read); `geomN`, `ny`, `triW` and `northFactor` are each assigned
exactly once.

Seeded-fault tests (faults injected into temp copies only, originals
untouched; each must make the checker exit non-zero):

```text
python3 tools/test_building_shader_v23_faults.py
# A: remove normalize(geomWorldNormal)
# B: ny taken from normal-mapped o.Normal.y
# C: ny overwritten with o.Normal.y after declaration
```

Material audit (`.mat` files; any mismatch is FAIL; with no arguments
it defaults to the canonical gate — `--require` plus the five-material
`--expect` list — so omitting flags can never PASS; the only exemption
is explicit `--non-gate`, whose output is marked `NOT-A-GATE` and never
prints PASS):

```text
python3 tools/audit_building_materials_v23.py   # canonical gate (default)
python3 tools/audit_building_materials_v23.py <fixture.mat> --non-gate \
    --expect good   # fixture exemption only, NOT-A-GATE output
```

- `_UseMask=1` with `_MaskTex` unassigned = FAIL (material-side check;
  shader default slot is `"white"`, assignment must be verified per material).
- `_NoiseTex` unassigned = FAIL when wet/moss enabled; import must be
  linear (non-sRGB), BC4, R channel.
- Both branches source-checked (self-check): mask branch reads R/G/A only, B unused;
  legacy branch AO=1; no multiplying of sources.
- Every formula matched term-by-term against id3074–3086 (see list above).
- No sRGB conversion functions in the added code; `_MossColor` authored linear.
- Noise sampling = exactly 3 triplanar samples.
- Braces balanced; presets present in shader comments and this doc.

## Not verified

- Unity compile (license), visual result, performance, material assignment
  of `_MaskTex`/`_NoiseTex`, vertex-color-A height authoring on meshes.

## Checker/audit completion (id3126)

- Assignment counting covers plain, component (`.y`), swizzle
  (`.xyz`) and compound (`+=`/`-=`/`*=`/`/=`/`++`/`--`) writes to
  `geomN`, `ny`, `triW`, `northFactor`. Known limitation: the spaced
  component form `geomN . y =` is not matched by the regex and would
  not be caught (known limitation); do not write it that way.
- Seeded faults A–H (D = `ny` same-source overwrite; E-component /
  E-swizzle / E-compound named separately; F/G/H = isolated
  `geomN`/`triW`/`northFactor` overwrites). Pristine runs from a temp
  copy; every fault must exit non-zero and be caught-by its expected
  named check (asserted in the test, not just any failure).
- Audit value ranges: `_WetStrength`, `_MossStrength` and `_MacroStrength`
  each in [0, 1]; a missing value is FAIL for every
  required property (no silent shader-default reliance).
- The capture gate is fixed to `--require` plus the expected material list;
  each expected material is reconciled by name, missing one is FAIL:

```text
python3 tools/audit_building_materials_v23.py --root . --require \
    --expect plaster,brick,roofTile,wood,concrete
```

- Good/bad fixtures live in `tools/fixtures/building-shader-v23/`
  (excluded from a bare root scan; pass explicitly to audit them):

```text
python3 tools/audit_building_materials_v23.py \
    tools/fixtures/building-shader-v23/good.mat \
    --root tools/fixtures/building-shader-v23 --non-gate --expect good
python3 tools/audit_building_materials_v23.py \
    tools/fixtures/building-shader-v23/bad.mat \
    --root tools/fixtures/building-shader-v23 --non-gate --expect bad
# good: exit 0, NOT-A-GATE marked, no PASS printed; bad: FAIL, exit non-zero
```

- mesh COLOR not checked: inconclusive (not verifiable from `.mat`),
  unchanged. Compile NOT verified.

## Gate enforcement + manifest naming lock (id3130)

- Canonical gate by default: `audit_building_materials_v23.py` with no
  arguments runs `--require` plus `--expect
  plaster,brick,roofTile,wood,concrete`. Omitting flags therefore
  cannot PASS — all five canonical stems must be present and clean.
  In gate mode an explicit `--expect` must equal the canonical
  five-stem list exactly (order aside); empty, malformed, duplicated
  or non-canonical lists print `FAIL gate: ...` and exit non-zero (2)
  before auditing. Enforcement is in the audit program itself, not
  docs convention.
- Fixture exemption is explicit `--non-gate` only: every result line
  is marked `NOT-A-GATE`, the word PASS is never printed, and the
  output must not be cited as capture-gate evidence. Proof (in the
  seeded-fault test): a no-argument audit run inside the fixture
  directory FAILs under the canonical gate, and the good fixture
  under `--non-gate` exits 0 with `NOT-A-GATE` marking and no PASS.
- Manifest naming lock: expected materials are reconciled by `.mat`
  file-name stem only, and the audit lists the actual stems and the
  expected stems one by one (`STEM-ACTUAL` / `STEM-EXPECTED` lines).
  The five building materials must be named exactly `plaster.mat`,
  `brick.mat`, `roofTile.mat`, `wood.mat`, `concrete.mat` (stem
  case-sensitive, no prefix/suffix/version tag); `--expect` entries
  are bare stems (`plaster`, not `plaster.mat` and not a path) and a
  malformed entry is FAIL. The `m_Name` inside the `.mat` is not
  consulted. Exactly one `.mat` per stem may exist in the audited
  set — a duplicated stem is FAIL. Renaming a material file is a
  manifest change: update the canonical list in the same commit, or
  the gate fails on the missing stem.
- Seeded fault I-component-compound (`geomN.y += 0.0;`): checker must
  exit non-zero and caught-by must equal exactly the one expected
  check `geomN assigned exactly once` (exact match asserted, not
  merely included). The spaced form `geomN . y =` remains a known
  limitation, not claimed closed.

## MODE first line + bad-fixture FAIL set (delta)

- The audit MODE line is the first line of every audit run, exact
  content, no other text before it:

```text
MODE gate canonical-expect=plaster,brick,roofTile,wood,concrete require=1 source=default
MODE gate canonical-expect=plaster,brick,roofTile,wood,concrete require=1 source=explicit
MODE gate-mismatch require=1 source=explicit
MODE non-gate NOT-A-GATE canonical-gate=off source=explicit
MODE non-gate NOT-A-GATE canonical-gate=off source=default
```

  `source=default` means `--expect` was omitted and the canonical
  list came from the program default; `source=explicit` means
  `--expect` was given on the command line. An explicit gate
  `--expect` that does not equal the canonical five-stem list
  (empty, malformed, duplicated or non-canonical) prints the
  `gate-mismatch` MODE line as the first line, then `FAIL gate:`
  lines, and exits exactly 2, with no PASS. An explicit reordered canonical
  list (same five stems, any order) prints the gate line
  with `source=explicit` and passes when all five materials are
  present and clean (asserted in the seeded-fault test on a
  synthetic five-material set). The checker asserts all five exact
  strings in the audit source and in this doc; the seeded-fault
  test asserts the first stdout line of default, explicit,
  mismatch and non-gate audit runs equals them exactly.
- The bad fixture 9 FAIL check-name set: auditing
  `tools/fixtures/building-shader-v23/bad.mat` must produce exactly
  9 FAIL lines whose check names are exactly `_VertexColor`,
  `_SmoothScale`, `_UseMask`, `_WetBandHeight`, `_NorthDirXZ`,
  `_WetStrength`, `_MossStrength`, `_MacroStrength`, `_NoiseTex`.
  The set is hardcoded in `tools/test_building_shader_v23_faults.py`
  and asserted by hardcoded exact-set equality — any added, removed
  or renamed FAIL breaks the test. Double assertion: the identity
  multiset of the 9 check names must equal the hardcoded multiset
  exactly (duplicates count, Counter equality), and the FAIL total lines exactly 9
  counting every line carrying FAIL, including any
  line that does not match the check-name regex, so a malformed
  extra FAIL line cannot hide from the multiset assertion.
- Expect missing one: `--expect good,plaster` against the good
  fixture must FAIL caught-by check name `expected material missing`
  for stem `plaster`, exactly once (asserted in the seeded-fault
  test), exit non-zero, no PASS.

## MODE source pairing + FAIL classification (id3161)

- The mismatch MODE line is exactly
  `MODE gate-mismatch require=1 source=explicit` — it carries
  no canonical-expect field, so a rejected explicit `--expect`
  list is never echoed in a form that looks canonical. Checker,
  seeded-fault test and this doc assert the exact string.
- All five MODE lines are hardcoded literals in the seeded-fault
  test and each is asserted against a real audit run, including
  non-gate source=default (`--non-gate` with `--expect` omitted):
  first stdout line exact, exit non-zero (canonical stems
  missing), `NOT-A-GATE` marked, no PASS.
- Paired default/explicit assertion: the same audit invocation
  run once with `--expect` omitted (source=default) and once
  with the canonical list given explicitly (source=explicit)
  must agree exactly apart from the source marker — per-stream counts
  of `source=default`/`source=explicit` in stdout and stderr
  separately, stdout verbatim equal after
  `replace("source=explicit", "source=default")` on the explicit
  run, stderr verbatim equal with no replace, and exit codes equal.
  Asserted for both the gate pair and the non-gate pair.
- Stderr expectation: every audit run in the seeded-fault test
  has a hardcoded stderr expectation (`EXPECTED_STDERR = ""`,
  i.e. empty stderr) and asserts `stderr == EXPECTED_STDERR`
  verbatim; audit diagnostics belong on stdout only.
- Reversed canonical argv: the explicit-reorder run passes the
  hardcoded literal `concrete,wood,roofTile,brick,plaster`.
  The canonical list is hardcoded in the test, not imported
  from the audit program, and asserted in two layers
  (two-layer assertion): layer 1, the reversed argv literal
  equals the reversed hardcoded canonical list and its stem set
  equals the canonical set while its order differs; layer 2,
  the real audit run with that argv prints the
  `source=explicit` gate MODE line and passes `PASS gate: 5/5`.
- FAIL line classification (bad fixture, 9 lines; counting rule
  unchanged — any line containing FAIL counts, anchoring not
  changed): locked-value mismatch `_VertexColor`, `_SmoothScale`;
  exact-value mismatch `_UseMask`; range mismatch
  `_WetBandHeight`, `_WetStrength`, `_MossStrength`,
  `_MacroStrength`; zero-vector mismatch `_NorthDirXZ`;
  required-assignment mismatch `_NoiseTex`. The non-gate
  summary line contains no FAIL, so the FAIL total of exactly 9
  is the nine classified lines only. A negative scan of the
  summary (asserting absence patterns beyond the exact total)
  is withdrawn — negative scan withdrawn, not claimed; the
  exact-total plus multiset double assertion is the whole claim.
