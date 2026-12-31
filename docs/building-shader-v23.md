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
  - `_UseMask=0`: legacy path unchanged (`_RoughTex`/`_Metallic`), AO = 1.
- Height `h = saturate(input.color.a) * 6.0` (vertex COLOR; mask.A is
  smoothness and is never read as height).
- Shared noise `_NoiseTex` (1K BC4, R channel, linear/non-sRGB import),
  triplanar `uv = worldPos.yz/xz/xy / 2.0`, weights
  `pow(abs(worldNormal),4)` normalized, `noiseMod = 0.65 + 0.35n`.
- `northFactor = smoothstep(0, 0.707, dot(normalize(worldNormal.xz),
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

## Static checks (25/25 PASS, script-verified against the pushed text)

- `_UseMask=1` with `_MaskTex` unassigned = FAIL (material-side check;
  shader default slot is `"white"`, assignment must be verified per material).
- `_NoiseTex` unassigned = FAIL when wet/moss enabled; import must be
  linear (non-sRGB), BC4, R channel.
- Both branches source-checked: mask branch reads R/G/A only, B unused;
  legacy branch AO=1; no multiplying of sources.
- Every formula matched term-by-term against id3074–3086 (see list above).
- No sRGB conversion functions in the added code; `_MossColor` authored linear.
- Noise sampling = exactly 3 triplanar samples.
- Braces balanced; presets present in shader comments and this doc.

## Not verified

- Unity compile (license), visual result, performance, material assignment
  of `_MaskTex`/`_NoiseTex`, vertex-color-A height authoring on meshes.
