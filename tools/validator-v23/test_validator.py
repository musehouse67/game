#!/usr/bin/env python3
"""Positive control + negative fixtures (skeleton item 11, id3062).

Each negative case mutates exactly one variable from the known-good
bundle and must yield inconclusive *with the expected rule id*.
"""
import copy
import csv
import hashlib
import json
import os
import tempfile
import unittest

import validator


def good_bundle():
    ev = {
        "canonical_version": validator.CANONICAL_VERSION,
        "decal": {"items": [{"name": "decal_a", "bytes_incl_mip": 1_000_000}]},
        "na_claims": [],
        "jacobian_audit": {"density_major_px_per_m": 1024,
                           "density_minor_px_per_m": 512, "anisotropy": 2.0},
        "north_south": [{"material": "plaster", "moss_strength": 0.6,
                         "north_area": 2.0,
                         "south_area": 2.0, "effective_bins": 3,
                         "wall_area": 10.0, "middle_excluded_area": 0.5,
                         "middle_excluded_ratio": 0.05,
                         "bin_excluded_area_ratios": [0.05, 0.02, 0.0],
                         "moss_norm_ratio": 3.8}],
        "monotonic": [{"material": "plaster", "wet_strength": 0.85,
                       "wet_band_height": 0.8,
                       "raw_samples_attached": True,
                       "raw_sample_fields": ["h_dec", "wet", "noiseMod",
                                             "area_weight"],
                       "bins": [{"area": 1.0, "points": 300,
                                 "excluded_area_ratio": 0.05,
                                 "wet_norm_mean": max(0.0, 1.0 - 0.15 * i)}
                                for i in range(10)]}],
        "h_audit": [{"instance": "house1", "terrain_hash": "abc",
                     "bake_transform": "pos/rot/scale recorded",
                     "current_transform_matches_bake": True,
                     "wet_band_height": 0.8, "h_eff": 0.8,
                     "base_ring_compliant": True,
                     "terrain_intersection_max_segment_m": 0.5,
                     "scale_y_ratio": 1.0, "area": 3.0, "points": 250,
                     "mae": 0.01, "bias": 0.005}],
    }
    texel = [
        {"building": "house1", "face_id": "f1", "triangle_index": 0,
         "class": "primary", "material_id": "plaster",
         "target_density_px_m": 512, "secondary_reason": "",
         "world_area": 9.0,
         "uv_area_raw": 0.5, "uv_area_tiled": 0.5, "tiling_x": 1, "tiling_y": 1,
         "density_major_px_per_m": 512, "density_minor_px_per_m": 512,
         "anisotropy": 1.0, "anisotropy_reason": "",
         "adjacent_face_id": "f2", "adjacent_triangle_index": 0,
         "adjacent_density_ratio": 2.0, "adjacent_same_class": "false",
         "adjacent_boundary_predeclared": "true", "adjacent_reason": ""},
        {"building": "house1", "face_id": "f2", "triangle_index": 0,
         "class": "secondary", "material_id": "plaster",
         "target_density_px_m": 256, "secondary_reason": "soffit",
         "world_area": 1.0,
         "uv_area_raw": 0.1, "uv_area_tiled": 0.1, "tiling_x": 1, "tiling_y": 1,
         "density_major_px_per_m": 256, "density_minor_px_per_m": 256,
         "anisotropy": 1.0, "anisotropy_reason": "",
         "adjacent_face_id": "f1", "adjacent_triangle_index": 0,
         "adjacent_density_ratio": 2.0, "adjacent_same_class": "false",
         "adjacent_boundary_predeclared": "true", "adjacent_reason": ""},
    ]
    tie = [
        {"rank": 1, "face_id": "f2", "area": 1.0, "tie_group_id": 1,
         "rel_diff_to_group_head": 0, "rel_diff_reason": "",
         "promoted": "false", "cutoff_inside_tie_group": "false"},
        {"rank": 2, "face_id": "f9", "area": 0, "tie_group_id": 2,
         "rel_diff_to_group_head": "", "rel_diff_reason": "degenerate_zero_area_head",
         "promoted": "false", "cutoff_inside_tie_group": "false"},
    ]
    bins = [
        {"building": "house1", "material": "plaster", "bin_index": 0,
         "bin_area": 1.0, "excluded_count": 0, "excluded_area": 0.05,
         "excluded_area_ratio": 0.05, "excluded_area_ratio_reason": ""},
        {"building": "house1", "material": "plaster", "bin_index": 1,
         "bin_area": 0, "excluded_count": 0, "excluded_area": 0,
         "excluded_area_ratio": "", "excluded_area_ratio_reason": "zero_bin_area"},
    ]
    return ev, texel, tie, bins


def write_bundle(dirpath, ev, texel, tie, bins, extra_texel_col=None,
                 corrupt_manifest=False):
    with open(os.path.join(dirpath, "evidence.json"), "w") as f:
        json.dump(ev, f)
    _ev0, _tex0, _tie0, _bin0 = good_bundle()
    default_cols = {"texel.csv": list(_tex0[0].keys()),
                    "tie_break.csv": list(_tie0[0].keys()),
                    "bins.csv": list(_bin0[0].keys())}
    for name, rows in (("texel.csv", texel), ("tie_break.csv", tie),
                       ("bins.csv", bins)):
        cols = list(rows[0].keys()) if rows else default_cols[name]
        if name == "texel.csv" and extra_texel_col:
            cols.append(extra_texel_col)
            rows = [dict(r, **{extra_texel_col: 1}) for r in rows]
        with open(os.path.join(dirpath, name), "w", newline="") as f:
            w = csv.DictWriter(f, fieldnames=cols)
            w.writeheader()
            w.writerows(rows)
    entries = []
    for name in sorted(os.listdir(dirpath)):
        with open(os.path.join(dirpath, name), "rb") as fh:
            data = fh.read()
        entries.append({"name": name, "bytes": len(data),
                        "sha256": hashlib.sha256(data).hexdigest()})
    if corrupt_manifest:
        entries[0]["sha256"] = "0" * 64
    with open(os.path.join(dirpath, "manifest.json"), "w") as f:
        json.dump({"files": entries}, f)


class ValidatorFixtures(unittest.TestCase):
    def run_bundle(self, mutate=None, extra_texel_col=None,
                   corrupt_manifest=False):
        ev, texel, tie, bins = good_bundle()
        ev, texel, tie, bins = copy.deepcopy((ev, texel, tie, bins))
        if mutate:
            mutate(ev, texel, tie, bins)
        with tempfile.TemporaryDirectory() as d:
            write_bundle(d, ev, texel, tie, bins, extra_texel_col,
                         corrupt_manifest)
            return validator.validate(d)

    def assert_rule(self, result, rule):
        self.assertEqual(result["verdict"], "inconclusive", result)
        self.assertIn(rule, [v["rule"] for v in result["violations"]], result)

    def test_positive_control_passes(self):
        r = self.run_bundle()
        self.assertEqual(r["verdict"], "pass", r)
        self.assertTrue(r["input_manifest_sha256"])

    # V1 old column name
    def test_old_density_name_rejected(self):
        self.assert_rule(self.run_bundle(extra_texel_col="density_u"), "V1")

    # V2 empty/reason pairing
    def test_anisotropy_empty_wrong_reason(self):
        def m(ev, texel, tie, bins):
            texel[0]["anisotropy"] = ""
            texel[0]["anisotropy_reason"] = "zero_bin_area"
        self.assert_rule(self.run_bundle(m), "V2")

    def test_rel_diff_filled_zero_in_degenerate_group(self):
        def m(ev, texel, tie, bins):
            tie[1]["rel_diff_to_group_head"] = 0
        self.assert_rule(self.run_bundle(m), "V2")

    def test_nan_token_rejected(self):
        def m(ev, texel, tie, bins):
            texel[0]["anisotropy"] = "NaN"
        self.assert_rule(self.run_bundle(m), "V2")

    # V3 identities / decal anchor
    def test_excluded_gt_bin(self):
        def m(ev, texel, tie, bins):
            bins[0]["excluded_area"] = 2.0
            bins[0]["excluded_area_ratio"] = 2.0
        self.assert_rule(self.run_bundle(m), "V3")

    def test_decal_over_limit(self):
        def m(ev, texel, tie, bins):
            ev["decal"]["items"][0]["bytes_incl_mip"] = validator.DECAL_LIMIT_BYTES + 1
        self.assert_rule(self.run_bundle(m), "V3")

    # V4 thresholds / degenerate primary
    def test_bin_exclusion_over_10pct(self):
        def m(ev, texel, tie, bins):
            bins[0]["excluded_area"] = 0.2
            bins[0]["excluded_area_ratio"] = 0.2
        self.assert_rule(self.run_bundle(m), "V4")

    def test_primary_degenerate_not_absorbed(self):
        def m(ev, texel, tie, bins):
            texel[0]["density_minor_px_per_m"] = 0
            texel[0]["anisotropy"] = ""
            texel[0]["anisotropy_reason"] = "zero_density_minor"
        self.assert_rule(self.run_bundle(m), "V4")

    def test_secondary_over_15pct(self):
        def m(ev, texel, tie, bins):
            texel[1]["world_area"] = 2.0  # 2/11 = 18%
        self.assert_rule(self.run_bundle(m), "V4")

    # V5 post-hoc N/A
    def test_strength_zero_not_predeclared(self):
        def m(ev, texel, tie, bins):
            ev["north_south"][0]["moss_strength"] = 0
            ev["na_claims"] = [{"kind": "strength_zero", "predeclared": False,
                                "material": "plaster", "parameter": "moss"}]
        self.assert_rule(self.run_bundle(m), "V5")

    def test_strength_zero_undeclared_no_claim(self):
        def m(ev, texel, tie, bins):
            ev["monotonic"][0]["wet_strength"] = 0
        self.assert_rule(self.run_bundle(m), "V5")

    def test_strength_zero_predeclared_na_passes(self):
        def m(ev, texel, tie, bins):
            ev["north_south"][0]["moss_strength"] = 0
            ev["north_south"][0]["moss_norm_ratio"] = None
            ev["na_claims"] = [{"kind": "strength_zero", "predeclared": True,
                                "material": "plaster", "parameter": "moss"}]
        r = self.run_bundle(m)
        self.assertEqual(r["verdict"], "pass", r)

    # V6 determinism / jacobian audit
    def test_tie_break_rank_wrong(self):
        def m(ev, texel, tie, bins):
            tie[0]["rank"], tie[1]["rank"] = 2, 1
        self.assert_rule(self.run_bundle(m), "V6")

    def test_jacobian_audit_swapped(self):
        def m(ev, texel, tie, bins):
            ev["jacobian_audit"]["density_major_px_per_m"] = 512
            ev["jacobian_audit"]["density_minor_px_per_m"] = 1024
        self.assert_rule(self.run_bundle(m), "V6")

    # V7 north/south
    def test_north_south_ratio_low(self):
        def m(ev, texel, tie, bins):
            ev["north_south"][0]["moss_norm_ratio"] = 1.2
        self.assert_rule(self.run_bundle(m), "V7")

    # V8 monotonic
    def test_monotonic_bin_insufficient(self):
        def m(ev, texel, tie, bins):
            ev["monotonic"][0]["bins"][0]["points"] = 50
        self.assert_rule(self.run_bundle(m), "V8")

    def test_monotonic_rise(self):
        def m(ev, texel, tie, bins):
            ev["monotonic"][0]["bins"][3]["wet_norm_mean"] = 0.99
        self.assert_rule(self.run_bundle(m), "V8")

    # V9 h_true audit
    def test_h_audit_mae_over(self):
        def m(ev, texel, tie, bins):
            ev["h_audit"][0]["mae"] = 0.05
        self.assert_rule(self.run_bundle(m), "V9")

    # V10 texel per-triangle / identity / adjacent
    def test_missing_triangle_index(self):
        def m(ev, texel, tie, bins):
            texel[0]["triangle_index"] = ""
        self.assert_rule(self.run_bundle(m), "V10")

    def test_uv_identity_broken(self):
        def m(ev, texel, tie, bins):
            texel[0]["uv_area_tiled"] = 0.9
        self.assert_rule(self.run_bundle(m), "V10")

    def test_adjacent_ratio_over(self):
        def m(ev, texel, tie, bins):
            texel[0]["adjacent_density_ratio"] = 1.4
        self.assert_rule(self.run_bundle(m), "V10")

    # V11 version binding
    def test_canonical_version_missing(self):
        def m(ev, texel, tie, bins):
            del ev["canonical_version"]
        self.assert_rule(self.run_bundle(m), "V11")

    def test_fake_overflow_rejected(self):
        def m(ev, texel, tie, bins):
            texel[0]["anisotropy"] = ""
            texel[0]["anisotropy_reason"] = "anisotropy_overflow"
        self.assert_rule(self.run_bundle(m), "V2")

    # id3071/id3072 additions
    def test_manifest_hash_mismatch(self):
        self.assert_rule(self.run_bundle(corrupt_manifest=True), "V11")

    def test_middle_excluded_ratio_missing(self):
        def m(ev, texel, tie, bins):
            del ev["north_south"][0]["middle_excluded_ratio"]
        self.assert_rule(self.run_bundle(m), "V7")

    def test_north_bin_exclusion_over_10pct(self):
        def m(ev, texel, tie, bins):
            ev["north_south"][0]["bin_excluded_area_ratios"][0] = 0.2
        self.assert_rule(self.run_bundle(m), "V7")

    def test_monotonic_raw_samples_missing(self):
        def m(ev, texel, tie, bins):
            ev["monotonic"][0]["raw_samples_attached"] = False
        self.assert_rule(self.run_bundle(m), "V8")

    def test_monotonic_bin_exclusion_over_10pct(self):
        def m(ev, texel, tie, bins):
            ev["monotonic"][0]["bins"][0]["excluded_area_ratio"] = 0.2
        self.assert_rule(self.run_bundle(m), "V8")

    def test_h_transform_mismatch_no_rebake(self):
        def m(ev, texel, tie, bins):
            ev["h_audit"][0]["current_transform_matches_bake"] = False
        self.assert_rule(self.run_bundle(m), "V9")

    def test_h_eff_mismatch(self):
        def m(ev, texel, tie, bins):
            ev["h_audit"][0]["h_eff"] = 0.9
        self.assert_rule(self.run_bundle(m), "V9")

    def test_zero_minor_empty_anisotropy_legal(self):
        # secondary face: minor=0 + legal reason must not raise V2/V4
        def m(ev, texel, tie, bins):
            texel[1]["density_minor_px_per_m"] = 0
            texel[1]["anisotropy"] = ""
            texel[1]["anisotropy_reason"] = "zero_density_minor"
            for row in texel:
                row["adjacent_density_ratio"] = ""
                row["adjacent_reason"] = "degenerate_density_minor"
        r = self.run_bundle(m)
        self.assertEqual(r["verdict"], "pass", r)


    # id3090 red Onkey probes 1-4
    def test_empty_texel_csv_inconclusive(self):
        def m(ev, texel, tie, bins):
            texel.clear()
        self.assert_rule(self.run_bundle(m), "V10")

    def test_empty_tie_break_csv_inconclusive(self):
        def m(ev, texel, tie, bins):
            tie.clear()
        self.assert_rule(self.run_bundle(m), "V6")

    def test_empty_bins_csv_inconclusive(self):
        def m(ev, texel, tie, bins):
            bins.clear()
        self.assert_rule(self.run_bundle(m), "V3")

    def test_adjacent_empty_without_reason(self):
        def m(ev, texel, tie, bins):
            texel[0]["adjacent_face_id"] = ""
            texel[0]["adjacent_triangle_index"] = ""
            texel[0]["adjacent_density_ratio"] = ""
            texel[0]["adjacent_same_class"] = ""
            texel[0]["adjacent_boundary_predeclared"] = ""
        self.assert_rule(self.run_bundle(m), "V10")

    def test_adjacent_same_class_garbage(self):
        def m(ev, texel, tie, bins):
            texel[0]["adjacent_same_class"] = "maybe"
            texel[0]["adjacent_density_ratio"] = 9
        self.assert_rule(self.run_bundle(m), "V10")

    def test_adjacent_ratio_below_one(self):
        def m(ev, texel, tie, bins):
            texel[0]["adjacent_density_ratio"] = 0.5
        self.assert_rule(self.run_bundle(m), "V10")

    def test_adjacent_ratio_not_recomputed_value(self):
        def m(ev, texel, tie, bins):
            texel[0]["adjacent_density_ratio"] = 1.0  # true value 2.0
        self.assert_rule(self.run_bundle(m), "V10")

    def test_adjacent_target_missing(self):
        def m(ev, texel, tie, bins):
            texel[0]["adjacent_face_id"] = "nope"
        self.assert_rule(self.run_bundle(m), "V10")

    def test_adjacent_same_class_lies(self):
        def m(ev, texel, tie, bins):
            texel[0]["adjacent_same_class"] = "true"  # primary vs secondary
        self.assert_rule(self.run_bundle(m), "V10")

    def test_density_band_primary_low(self):
        def m(ev, texel, tie, bins):
            texel[0]["density_major_px_per_m"] = 10
            texel[0]["density_minor_px_per_m"] = 10
        self.assert_rule(self.run_bundle(m), "V10")

    def test_density_band_secondary_high(self):
        def m(ev, texel, tie, bins):
            texel[1]["density_major_px_per_m"] = 5000
            texel[1]["density_minor_px_per_m"] = 5000
        self.assert_rule(self.run_bundle(m), "V10")

    def test_material_id_empty(self):
        def m(ev, texel, tie, bins):
            texel[0]["material_id"] = ""
        self.assert_rule(self.run_bundle(m), "V10")

    def test_target_density_wrong(self):
        def m(ev, texel, tie, bins):
            texel[0]["target_density_px_m"] = 256
        self.assert_rule(self.run_bundle(m), "V10")

    def test_tie_group_id_wrong(self):
        def m(ev, texel, tie, bins):
            tie[0]["tie_group_id"] = 99
        self.assert_rule(self.run_bundle(m), "V6")

    def test_cutoff_garbage(self):
        def m(ev, texel, tie, bins):
            tie[0]["cutoff_inside_tie_group"] = "maybe"
        self.assert_rule(self.run_bundle(m), "V6")

    def test_cutoff_true_without_split(self):
        def m(ev, texel, tie, bins):
            tie[0]["cutoff_inside_tie_group"] = "true"
        self.assert_rule(self.run_bundle(m), "V6")

    def test_promoted_garbage(self):
        def m(ev, texel, tie, bins):
            tie[0]["promoted"] = "yes"
        self.assert_rule(self.run_bundle(m), "V6")

    def test_monotonic_wet_norm_mean_missing_all(self):
        def m(ev, texel, tie, bins):
            for b in ev["monotonic"][0]["bins"]:
                del b["wet_norm_mean"]
        self.assert_rule(self.run_bundle(m), "V8")

    def test_north_bin_ratio_negative(self):
        def m(ev, texel, tie, bins):
            ev["north_south"][0]["bin_excluded_area_ratios"][0] = -0.5
        self.assert_rule(self.run_bundle(m), "V7")

    def test_h_segment_missing(self):
        def m(ev, texel, tie, bins):
            del ev["h_audit"][0]["terrain_intersection_max_segment_m"]
        self.assert_rule(self.run_bundle(m), "V9")

    def test_decal_bytes_bool(self):
        def m(ev, texel, tie, bins):
            ev["decal"]["items"][0]["bytes_incl_mip"] = True
        self.assert_rule(self.run_bundle(m), "V3")



if __name__ == "__main__":
    unittest.main(verbosity=2)
