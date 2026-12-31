# validator v2.3 (Piggy)

Evidence-vs-definition validator for spec v2.3 canonical
(id3035-3036 + id3039-3040 + id3043 + id3046 + id3053; id3054 timing
ruling, id3051(c) void). Skeleton: id3058 items 1-6, id3061 items 7-10
+ field/reason pairing + version binding, id3062 item 11 negative
fixtures. Assigned id3063(c). A pass means only "evidence consistent
with the signed definition" — not overall pass (ledger 78/1/5).

## Bundle format (input directory)
- `evidence.json` — `canonical_version` (exact string), `decal.items[]`
  (`bytes_incl_mip`), `na_claims[]`, `jacobian_audit`,
  `north_south[]`, `monotonic[]` (10 bins), `h_audit[]`
- `texel.csv` — one row per rendered triangle: building, face_id,
  triangle_index, class (primary/secondary/vertex_color),
  secondary_reason, world_area, uv_area_raw, uv_area_tiled, tiling_x/y,
  density_major_px_per_m, density_minor_px_per_m, anisotropy,
  anisotropy_reason, adjacent_density_ratio, adjacent_same_class,
  adjacent_boundary_predeclared
- `tie_break.csv` — rank, face_id, area, tie_group_id,
  rel_diff_to_group_head, rel_diff_reason, promoted,
  cutoff_inside_tie_group
- `bins.csv` — building, material, bin_index, bin_area, excluded_count,
  excluded_area, excluded_area_ratio, excluded_area_ratio_reason

Missing file/section = inconclusive for that rule, never skipped.
Empty numeric cells are legal only with the paired reason
(rel_diff↔degenerate_zero_area_head, ratio↔zero_bin_area,
anisotropy↔zero_density_minor/anisotropy_overflow).

## Run
```
python3 validator.py <bundle_dir>   # JSON report, exit 0 pass / 1 inconclusive
python3 -m unittest test_validator  # positive control + 20 negative fixtures
```
Report carries canonical version, validator version, and input manifest
(per-file bytes + SHA-256, manifest SHA-256).

## Known limits (v0.1.0)
- V7/V8/V9 validate summary fields against thresholds; they do not yet
  recompute moss_norm/wet_norm/h_true from raw samples.
- anisotropy_overflow implemented per id3061 reading (float64 ratio
  non-finite); pending red/fat dog confirmation (id3062).
