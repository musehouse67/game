# validator v2.3 (Piggy)

Evidence-vs-definition validator for spec v2.3 canonical
(id3014 point2 + id3031(b) + id3035-3036 + id3039-3040 + id3043 + id3046 + id3053; id3054 timing
ruling, id3051(c) void). Skeleton: id3058 items 1-6, id3061 items 7-10
+ field/reason pairing + version binding, id3062 item 11 negative
fixtures. Assigned id3063(c). A pass means only "evidence consistent
with the signed definition" — not overall pass (ledger 78/1/5).

## Bundle format (input directory)
- `evidence.json` — `canonical_version` (exact string), `decal.items[]`
  (`bytes_incl_mip`), `na_claims[]`, `jacobian_audit`,
  `north_south[]`, `monotonic[]` (10 bins), `h_audit[]`
- `texel.csv` — one row per rendered triangle: building, face_id,
  triangle_index, class (primary/secondary/vertex_color), material_id,
  target_density_px_m (512 primary / 256 secondary, empty for
  vertex_color), secondary_reason, world_area, uv_area_raw,
  uv_area_tiled, tiling_x/y, density_major_px_per_m,
  density_minor_px_per_m (each in the class band 384-640 / 192-320,
  id3014 point 2; minor=0 is the degenerate case), anisotropy,
  anisotropy_reason, adjacent_face_id, adjacent_triangle_index,
  adjacent_density_ratio (recomputed from the named neighbour:
  max(major ratio, minor ratio), id3031(b)), adjacent_same_class,
  adjacent_boundary_predeclared, adjacent_reason (empty, or
  no_adjacent_face / degenerate_density_minor with the ratio empty)
- `tie_break.csv` — rank, face_id, area, tie_group_id,
  rel_diff_to_group_head, rel_diff_reason, promoted,
  cutoff_inside_tie_group
- `bins.csv` — building, material, bin_index, bin_area, excluded_count,
  excluded_area, excluded_area_ratio, excluded_area_ratio_reason
- `manifest.json` — declared manifest `{"files":[{name,bytes,sha256}]}`
  covering every other bundle file exactly once; mismatch = V11
  inconclusive (v0.2.0, id3071/id3072)

Missing file/section = inconclusive for that rule, never skipped.
A header-only CSV (zero data rows) is an empty denominator and is
inconclusive, never pass. tie_group_id is the 1-based recomputed
group index; cutoff_inside_tie_group is true exactly for rows of a
group split by the promotion cutoff.
Empty numeric cells are legal only with the paired reason
(rel_diff↔degenerate_zero_area_head, ratio↔zero_bin_area,
anisotropy↔zero_density_minor/anisotropy_overflow).

## Run
```
python3 validator.py <bundle_dir>   # JSON report, exit 0 pass / 1 inconclusive
python3 -m unittest test_validator  # positive control + negative fixtures (53 tests)
```
Report carries canonical version, validator version, and input manifest
(per-file bytes + SHA-256, manifest SHA-256).

## Known limits (v0.3.0)
- V7/V8/V9 validate summary fields against thresholds (incl. id3072
  four omitted conditions at summary level: middle/bin exclusion
  ratios, raw-sample attachment attestation, bake-transform/H_eff/
  base-ring attestation); they do not yet recompute
  moss_norm/wet_norm/h_true from raw samples. Attestation fields are
  claims, not proof — raw recompute remains the closure condition.
- strength=0: N/A only with predeclared scoped claim (material +
  moss|wet), per id3046.4 as summarized in id3072.
- adjacent ratio ≤1.25 is in canonical (id3014 point 2 + id3031(b),
  incorporation ruled id3086) and is enforced by recomputation from
  the named neighbour row. One adjacent slot per triangle row cannot
  prove adjacency enumeration is complete (a triangle has up to three
  edges); completeness needs an edge list and remains unproven.
- V7-V9 raw recompute (above) remains open; a pass still only means
  "report numbers meet thresholds + fields complete" for those rules.
