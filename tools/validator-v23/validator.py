#!/usr/bin/env python3
"""Evidence-vs-definition validator for spec v2.3 canonical.

Canonical definition: roundtable id3035-3036 + id3039-3040 + id3043 +
id3046 + id3053 (id3054 timing ruling; id3051(c) void).
Skeleton: id3058 items 1-6, id3061 items 7-10 + field/reason pairing +
version binding, id3062 item 11 (negative fixtures, in test_validator.py).

A "pass" from this tool means only: the submitted evidence bundle is
consistent with the signed definition. It is NOT an overall pass and does
not unlock shader work or material entry. Any violation -> inconclusive.

Bundle layout (directory):
  evidence.json   header + summary sections (decal, north_south,
                  monotonic, h_audit, na_claims, jacobian_audit)
  texel.csv       one row per rendered triangle
  tie_break.csv   secondary->primary promotion order table
  bins.csv       per-bin exclusion accounting
Missing file/section = that rule is inconclusive, never skipped.
"""
import csv
import hashlib
import json
import math
import os
import sys

VALIDATOR_VERSION = "0.2.0"
CANONICAL_VERSION = "v2.3:id3014p2+id3031b+id3035-3036+id3039-3040+id3043+id3046+id3053"
DECAL_LIMIT_BYTES = 5_591_752          # 115,343,360 - 109,751,608
DECAL_ANCHOR = (115_343_360, 109_751_608, 50_331_888)  # total, worst, 3x2K
OLD_DENSITY_NAMES = {"density_u", "density_v"}
BAD_NUMBER_TOKENS = {"nan", "inf", "-inf", "+inf", "infinity", "-infinity"}


class Report:
    def __init__(self):
        self.violations = []  # list of (rule, detail)

    def fail(self, rule, detail):
        self.violations.append((rule, detail))

    @property
    def verdict(self):
        return "pass" if not self.violations else "inconclusive"


def _is_empty(v):
    return v is None or (isinstance(v, str) and v.strip() == "")


def _num(rep, rule, where, v):
    """Parse a required numeric CSV cell; empty/bad token -> violation."""
    if _is_empty(v):
        rep.fail(rule, f"{where}: empty numeric cell without legal reason")
        return None
    if isinstance(v, str) and v.strip().lower() in BAD_NUMBER_TOKENS:
        rep.fail(rule, f"{where}: NaN/Inf token not allowed: {v!r}")
        return None
    try:
        x = float(v)
    except (TypeError, ValueError):
        rep.fail(rule, f"{where}: not a number: {v!r}")
        return None
    if not math.isfinite(x):
        rep.fail(rule, f"{where}: non-finite value {v!r}")
        return None
    return x


def _read_csv(rep, rule, path, required_cols):
    if not os.path.isfile(path):
        rep.fail(rule, f"missing file {os.path.basename(path)}")
        return None
    with open(path, newline="", encoding="utf-8") as f:
        reader = csv.DictReader(f)
        cols = reader.fieldnames or []
        for c in cols:
            if c in OLD_DENSITY_NAMES:
                rep.fail("V1", f"{os.path.basename(path)}: old column name {c} rejected")
        for c in required_cols:
            if c not in cols:
                rep.fail(rule, f"{os.path.basename(path)}: missing column {c}")
        return list(reader)


def check_texel(rep, rows):
    """V1/V2/V4/V10 over texel.csv rows. Returns per-building area sums."""
    buildings = {}
    for i, r in enumerate(rows):
        where = f"texel.csv row {i + 2} face {r.get('face_id')}"
        b = buildings.setdefault(r.get("building", ""), {
            "total": 0.0, "primary": 0.0, "secondary": 0.0,
            "vertex_color": 0.0, "small_degenerate_other": 0.0})
        cls = (r.get("class") or "").strip()
        world = _num(rep, "V10", where + " world_area", r.get("world_area"))
        if world is None:
            continue
        if world < 0:
            rep.fail("V2", f"{where}: negative world_area")
            continue
        b["total"] += world
        if cls in ("primary", "secondary", "vertex_color"):
            b[cls] += world
        else:
            rep.fail("V10", f"{where}: unknown class {cls!r}")
        if cls == "secondary" and (r.get("secondary_reason") or "").strip() \
                not in ("soffit", "occluded", "trim"):
            rep.fail("V10", f"{where}: secondary without legal reason enum")
        # per-triangle identity (V10)
        if _is_empty(r.get("triangle_index")):
            rep.fail("V10", f"{where}: missing triangle_index (not per-triangle)")
        raw = _num(rep, "V10", where + " uv_area_raw", r.get("uv_area_raw"))
        tiled = _num(rep, "V10", where + " uv_area_tiled", r.get("uv_area_tiled"))
        tx = _num(rep, "V10", where + " tiling_x", r.get("tiling_x"))
        ty = _num(rep, "V10", where + " tiling_y", r.get("tiling_y"))
        if None not in (raw, tiled, tx, ty):
            if raw < 0 or tiled < 0:
                rep.fail("V2", f"{where}: negative uv area")
            expect = abs(raw) * abs(tx * ty)
            if expect == 0:
                if tiled != 0:
                    rep.fail("V10", f"{where}: uv_area_tiled nonzero, raw/tiling zero")
            elif abs(tiled - expect) / expect > 1e-4:
                rep.fail("V10", f"{where}: uv_area_tiled identity rel diff > 1e-4")
        major = _num(rep, "V10", where + " density_major", r.get("density_major_px_per_m"))
        minor = _num(rep, "V10", where + " density_minor", r.get("density_minor_px_per_m"))
        if major is not None and minor is not None:
            if major < 0 or minor < 0:
                rep.fail("V2", f"{where}: negative density")
            if major < minor:
                rep.fail("V10", f"{where}: density_major < density_minor (not sorted)")
            # anisotropy empty<->reason pairing (V2)
            aniso_raw, reason = r.get("anisotropy"), (r.get("anisotropy_reason") or "").strip()
            if _is_empty(aniso_raw):
                if reason == "zero_density_minor" and minor == 0:
                    pass
                elif reason == "anisotropy_overflow" and minor > 0 \
                        and not math.isfinite(major / minor):
                    pass
                else:
                    rep.fail("V2", f"{where}: anisotropy empty with illegal/mismatched "
                                   f"reason {reason!r} (minor={minor})")
            else:
                aniso = _num(rep, "V2", where + " anisotropy", aniso_raw)
                if reason:
                    rep.fail("V2", f"{where}: anisotropy present but reason set")
                if aniso is not None:
                    if minor == 0:
                        rep.fail("V2", f"{where}: anisotropy filled while minor=0")
                    elif abs(aniso - major / minor) / max(aniso, 1e-30) > 1e-4:
                        rep.fail("V10", f"{where}: anisotropy != major/minor")
                    if aniso > 1.5:
                        rep.fail("V4", f"{where}: anisotropy {aniso} > 1.5")
            # degenerate handling (V4)
            if minor == 0 and cls == "primary" and world > 1e-4:
                rep.fail("V4", f"{where}: primary visible degenerate UV "
                               f"(world_area>1e-4); building texel cannot pass, "
                               f"area must not be absorbed by exclusion quota")
            if minor == 0 and world <= 1e-4 and cls == "primary":
                b["small_degenerate_other"] += world
        # adjacent ratio (V10)
        adj_raw = r.get("adjacent_density_ratio")
        if not _is_empty(adj_raw):
            adj = _num(rep, "V10", where + " adjacent_density_ratio", adj_raw)
            same = (r.get("adjacent_same_class") or "").strip().lower()
            if adj is not None:
                if same == "true" and adj > 1.25:
                    rep.fail("V10", f"{where}: adjacent ratio {adj} > 1.25 same class")
                if same == "false" and (r.get("adjacent_boundary_predeclared") or "") \
                        .strip().lower() != "true":
                    rep.fail("V10", f"{where}: cross-class boundary not predeclared")
    # per-building quotas (V4)
    for name, b in buildings.items():
        if b["total"] <= 0:
            rep.fail("V4", f"building {name}: zero total exterior area")
            continue
        sec, vc = b["secondary"] / b["total"], b["vertex_color"] / b["total"]
        combined = (b["secondary"] + b["vertex_color"]
                    + b["small_degenerate_other"]) / b["total"]
        if sec > 0.15:
            rep.fail("V4", f"building {name}: secondary {sec:.4f} > 15%")
        if vc > 0.15:
            rep.fail("V4", f"building {name}: vertex_color {vc:.4f} > 15%")
        if combined > 0.20:
            rep.fail("V4", f"building {name}: combined exclusion {combined:.4f} > 20%")
        if b["primary"] / b["total"] < 0.80:
            rep.fail("V10", f"building {name}: primary ratio < 80%")
    return buildings


def check_tie_break(rep, rows):
    """V2 pairing + V6 deterministic order recomputation."""
    parsed = []
    for i, r in enumerate(rows):
        where = f"tie_break.csv row {i + 2} face {r.get('face_id')}"
        area = _num(rep, "V6", where + " area", r.get("area"))
        rank = _num(rep, "V6", where + " rank", r.get("rank"))
        if area is not None and area < 0:
            rep.fail("V2", f"{where}: negative area")
        rel_raw, reason = r.get("rel_diff_to_group_head"), \
            (r.get("rel_diff_reason") or "").strip()
        parsed.append({"face_id": r.get("face_id") or "", "area": area,
                       "rank": rank, "rel_raw": rel_raw, "reason": reason,
                       "promoted": (r.get("promoted") or "").strip().lower() == "true",
                       "where": where})
    if any(p["area"] is None or p["rank"] is None for p in parsed):
        return
    # canonical order: exact area desc (ties face_id asc), group by head
    # rel diff <=1e-9, within group face_id asc; zero-area last group.
    order = sorted(parsed, key=lambda p: (-p["area"], p["face_id"]))
    groups, cur, head = [], [], None
    for p in order:
        if head is None or head == 0 or p["area"] == 0 \
                or (head - p["area"]) / head > 1e-9:
            if cur:
                groups.append(cur)
            cur, head = [p], p["area"]
            if p["area"] == 0:
                head = 0
        else:
            cur.append(p)
    if cur:
        groups.append(cur)
    # merge consecutive zero-area groups into one degenerate tail group
    flat = []
    for g in groups:
        flat.extend(sorted(g, key=lambda p: p["face_id"]))
    for expect_rank, p in enumerate(flat, start=1):
        if int(p["rank"]) != expect_rank:
            rep.fail("V6", f"{p['where']}: rank {p['rank']} != recomputed "
                           f"{expect_rank} (tie-break not deterministic/canonical)")
    # rel_diff pairing needs group heads; recompute per group
    for g in groups:
        head_area = max(p["area"] for p in g) if g else 0
        for p in g:
            if head_area == 0:
                if not _is_empty(p["rel_raw"]) or p["reason"] != "degenerate_zero_area_head":
                    rep.fail("V2", f"{p['where']}: degenerate group rel_diff must be "
                                   f"empty + reason=degenerate_zero_area_head")
            else:
                rel = _num(rep, "V2", p["where"] + " rel_diff", p["rel_raw"])
                if p["reason"]:
                    rep.fail("V2", f"{p['where']}: rel_diff present but reason set")
                if rel is not None and abs(rel - (head_area - p["area"]) / head_area) > 1e-9:
                    rep.fail("V6", f"{p['where']}: rel_diff value mismatch")
            if p["promoted"] and p["area"] == 0:
                rep.fail("V6", f"{p['where']}: zero-area face promoted")


def check_bins(rep, rows):
    """V2 pairing + V3 identity + V4 10% threshold."""
    for i, r in enumerate(rows):
        where = f"bins.csv row {i + 2}"
        bin_area = _num(rep, "V3", where + " bin_area", r.get("bin_area"))
        excl_area = _num(rep, "V3", where + " excluded_area", r.get("excluded_area"))
        if bin_area is None or excl_area is None:
            continue
        if bin_area < 0 or excl_area < 0:
            rep.fail("V2", f"{where}: negative bin/excluded area")
        if excl_area > bin_area:
            rep.fail("V3", f"{where}: excluded_area > bin_area (identity broken)")
        ratio_raw, reason = r.get("excluded_area_ratio"), \
            (r.get("excluded_area_ratio_reason") or "").strip()
        if bin_area == 0:
            if excl_area != 0:
                rep.fail("V3", f"{where}: bin_area=0 but excluded_area>0")
            if not _is_empty(ratio_raw) or reason != "zero_bin_area":
                rep.fail("V2", f"{where}: zero bin ratio must be empty + "
                               f"reason=zero_bin_area")
        else:
            ratio = _num(rep, "V2", where + " excluded_area_ratio", ratio_raw)
            if reason:
                rep.fail("V2", f"{where}: ratio present but reason set")
            if ratio is not None:
                if abs(ratio - excl_area / bin_area) > 1e-9:
                    rep.fail("V3", f"{where}: excluded_area_ratio value mismatch")
                if ratio > 0.10:
                    rep.fail("V4", f"{where}: excluded_area_ratio {ratio:.4f} > 10%")


def _strength_zero_na(ev, material, parameter):
    """True only if a predeclared, scoped strength_zero claim exists.

    Canonical id3046 point 4 (per red Onkey id3072): strength=0 is N/A
    only when disablement was declared beforehand; undeclared = the
    norm division is undefined and the cell is inconclusive. The
    validator must not invent a reason for moss_norm/wet_norm empties.
    """
    return any(c.get("kind") == "strength_zero" and c.get("predeclared")
               and c.get("material") == material
               and c.get("parameter") == parameter
               for c in ev.get("na_claims", []))


def check_evidence(rep, ev):
    """V3 decal, V5 N/A, V6 jacobian audit, V7/V8/V9 summaries, V11 version."""
    if ev.get("canonical_version") != CANONICAL_VERSION:
        rep.fail("V11", f"canonical_version missing/mismatched: "
                        f"{ev.get('canonical_version')!r} != {CANONICAL_VERSION!r}")
    decal = ev.get("decal")
    if not isinstance(decal, dict) or not isinstance(decal.get("items"), list):
        rep.fail("V3", "evidence.json: decal.items missing")
    else:
        total = 0
        for it in decal["items"]:
            v = it.get("bytes_incl_mip")
            if not isinstance(v, int) or v < 0:
                rep.fail("V3", f"decal item {it.get('name')}: bytes_incl_mip "
                               f"must be non-negative int")
            else:
                total += v
        if total > DECAL_LIMIT_BYTES:
            rep.fail("V3", f"decal total {total} B > limit {DECAL_LIMIT_BYTES} B "
                           f"(anchor {DECAL_ANCHOR[0]}-{DECAL_ANCHOR[1]})")
    for claim in ev.get("na_claims", []):
        kind = claim.get("kind")
        if kind == "strength_zero":
            if not claim.get("predeclared"):
                rep.fail("V5", "N/A strength_zero without pre-declaration")
            if claim.get("parameter") not in ("moss", "wet") \
                    or not claim.get("material"):
                rep.fail("V5", "N/A strength_zero must name material and "
                               "parameter (moss|wet); unscoped claim rejected")
        elif kind in ("height_factor_zero_bin", "bin_no_population"):
            if not claim.get("proof") or claim.get("mandatory"):
                rep.fail("V5", f"N/A {kind} requires proof and non-mandatory bin")
        else:
            rep.fail("V5", f"unknown N/A claim kind {kind!r}")
    audit = ev.get("jacobian_audit")
    if not isinstance(audit, dict):
        rep.fail("V6", "evidence.json: jacobian_audit missing")
    else:
        for key, expect in (("density_major_px_per_m", 1024.0),
                            ("density_minor_px_per_m", 512.0),
                            ("anisotropy", 2.0)):
            v = audit.get(key)
            if not isinstance(v, (int, float)) or not math.isfinite(v) \
                    or abs(v - expect) / expect > 1e-4:
                rep.fail("V6", f"jacobian audit {key}={v!r}, expect {expect} (rel 1e-4)")
    ns = ev.get("north_south")
    if not isinstance(ns, list) or not ns:
        rep.fail("V7", "evidence.json: north_south section missing/empty")
    else:
        for e in ns:
            m = e.get("material")
            if e.get("moss_strength") == 0:
                if not _strength_zero_na(ev, m, "moss"):
                    rep.fail("V5", f"{m}: _MossStrength=0 without predeclared "
                                   f"disablement; moss_norm undefined, "
                                   f"inconclusive (id3046.4)")
                continue
            if e.get("north_area", 0) < 1.0 or e.get("south_area", 0) < 1.0:
                rep.fail("V7", f"{m}: north/south area each must be >=1m2")
            if e.get("effective_bins", 0) < 2:
                rep.fail("V7", f"{m}: effective_bins < 2")
            if "middle_excluded_area" not in e:
                rep.fail("V7", f"{m}: middle_excluded_area not reported")
            # id3035: middle-facing excluded share of wall area reported;
            # id3046.3: per-bin excluded ratio, >10% bin inconclusive.
            wall, mid = e.get("wall_area"), e.get("middle_excluded_area")
            mid_ratio = e.get("middle_excluded_ratio")
            if not isinstance(wall, (int, float)) or wall <= 0 \
                    or not isinstance(mid_ratio, (int, float)):
                rep.fail("V7", f"{m}: wall_area/middle_excluded_ratio missing")
            elif isinstance(mid, (int, float)) \
                    and abs(mid_ratio - mid / wall) > 1e-4:
                rep.fail("V7", f"{m}: middle_excluded_ratio != "
                               f"middle_excluded_area/wall_area")
            bin_ratios = e.get("bin_excluded_area_ratios")
            if not isinstance(bin_ratios, list) or not bin_ratios:
                rep.fail("V7", f"{m}: bin_excluded_area_ratios not reported")
            elif any(not isinstance(x, (int, float)) or x > 0.10
                     for x in bin_ratios):
                rep.fail("V7", f"{m}: a bin excluded_area_ratio >10% "
                               f"(that bin inconclusive, id3046.3)")
            ratio = e.get("moss_norm_ratio")
            if not isinstance(ratio, (int, float)) or ratio < 1.5:
                rep.fail("V7", f"{m}: moss_norm_ratio {ratio!r} < 1.5x")
    mono = ev.get("monotonic")
    if not isinstance(mono, list) or not mono:
        rep.fail("V8", "evidence.json: monotonic section missing/empty")
    else:
        for e in mono:
            m, band = e.get("material"), e.get("wet_band_height")
            if e.get("wet_strength") == 0:
                if not _strength_zero_na(ev, m, "wet"):
                    rep.fail("V5", f"{m}: _WetStrength=0 without predeclared "
                                   f"disablement; wet_norm undefined, "
                                   f"inconclusive (id3046.4)")
                continue
            # id3035: raw samples (h_dec, wet, noiseMod, area weight)
            # must be attached; summary-only is not evidence of shape.
            raw_fields = set(e.get("raw_sample_fields") or [])
            if not e.get("raw_samples_attached") or not {
                    "h_dec", "wet", "noiseMod", "area_weight"} <= raw_fields:
                rep.fail("V8", f"{m}: raw samples not attached with fields "
                               f"h_dec/wet/noiseMod/area_weight")
            bins = e.get("bins")
            if not isinstance(band, (int, float)) or not isinstance(bins, list) \
                    or len(bins) != 10:
                rep.fail("V8", f"{m}: need wet_band_height and exactly 10 bins")
                continue
            prev = None
            for idx, b in enumerate(bins):
                lower = idx * 0.15
                must = lower < band + 0.15
                sufficient = b.get("area", 0) >= 0.50 and b.get("points", 0) >= 200
                if b.get("na"):
                    if must or not isinstance(b.get("max_h_dec"), (int, float)) \
                            or b["max_h_dec"] >= lower:
                        rep.fail("V8", f"{m} bin {idx}: illegal N/A")
                    continue
                if must and not sufficient:
                    rep.fail("V8", f"{m} bin {idx}: insufficient samples in "
                                   f"mandatory coverage")
                excl = b.get("excluded_area_ratio")
                if not isinstance(excl, (int, float)) or excl > 0.10:
                    rep.fail("V8", f"{m} bin {idx}: excluded_area_ratio "
                                   f"{excl!r} missing or >10% (id3046.3)")
                mean = b.get("wet_norm_mean")
                if isinstance(mean, (int, float)):
                    if prev is not None and mean > prev + 0.02:
                        rep.fail("V8", f"{m} bin {idx}: wet_norm_mean rises "
                                       f"{prev} -> {mean} (>+0.02)")
                    prev = mean
    ha = ev.get("h_audit")
    if not isinstance(ha, list) or not ha:
        rep.fail("V9", "evidence.json: h_audit section missing/empty")
    else:
        for e in ha:
            name = e.get("instance")
            if not e.get("terrain_hash") or not e.get("bake_transform"):
                rep.fail("V9", f"{name}: terrain_hash/bake_transform missing")
            r = e.get("scale_y_ratio")
            if not isinstance(r, (int, float)) or not (0.9 <= r <= 1.1):
                rep.fail("V9", f"{name}: scale_y_ratio {r!r} outside [0.9,1.1]")
            if e.get("area", 0) < 2.0 or e.get("points", 0) < 200:
                rep.fail("V9", f"{name}: audit area/points below minimum")
            if e.get("mae", 1e9) > 0.03:
                rep.fail("V9", f"{name}: MAE {e.get('mae')} > 0.03m")
            if abs(e.get("bias", 1e9)) > 0.02:
                rep.fail("V9", f"{name}: |bias| {e.get('bias')} > 0.02m")
            # id3036: bake/current transform mismatch without re-bake is
            # inconclusive; flat-ground exemption only when footprint
            # groundY variation <=0.02m. H_eff = _WetBandHeight * r.
            if not e.get("current_transform_matches_bake") \
                    and not e.get("rebaked"):
                var = e.get("footprint_ground_y_variation")
                if not e.get("flat_declaration") \
                        or not isinstance(var, (int, float)) or var > 0.02:
                    rep.fail("V9", f"{name}: transform != bake, not rebaked, "
                                   f"and no valid flat declaration "
                                   f"(groundY variation <=0.02m)")
            band_h, h_eff = e.get("wet_band_height"), e.get("h_eff")
            if not isinstance(band_h, (int, float)) \
                    or not isinstance(h_eff, (int, float)) \
                    or not isinstance(r, (int, float)) \
                    or abs(h_eff - band_h * r) > 1e-6:
                rep.fail("V9", f"{name}: h_eff must equal "
                               f"wet_band_height*scale_y_ratio")
            if e.get("base_ring_compliant") is not True:
                rep.fail("V9", f"{name}: triangles intersecting "
                               f"h_true in [0,1.2] base-ring condition "
                               f"not attested (id3036)")
            seg = e.get("terrain_intersection_max_segment_m")
            if isinstance(seg, (int, float)) and seg > 1.0 \
                    and not e.get("intersection_subdivided"):
                rep.fail("V9", f"{name}: terrain intersection segment "
                               f"{seg}m >1.0m without subdivision")


def manifest_of(bundle):
    files = []
    for name in sorted(os.listdir(bundle)):
        path = os.path.join(bundle, name)
        if os.path.isfile(path):
            with open(path, "rb") as fh:
                data = fh.read()
            files.append({"name": name, "bytes": len(data),
                          "sha256": hashlib.sha256(data).hexdigest()})
    blob = json.dumps(files, sort_keys=True).encode()
    return files, hashlib.sha256(blob).hexdigest()


def validate(bundle):
    rep = Report()
    ev_path = os.path.join(bundle, "evidence.json")
    if not os.path.isfile(ev_path):
        rep.fail("V11", "evidence.json missing")
        ev = {}
    else:
        try:
            with open(ev_path, encoding="utf-8") as fh:
                ev = json.load(fh)
        except (ValueError, OSError) as exc:
            rep.fail("V11", f"evidence.json unreadable: {exc}")
            ev = {}
    check_evidence(rep, ev)
    texel = _read_csv(rep, "V10", os.path.join(bundle, "texel.csv"),
                      ["building", "face_id", "triangle_index", "class",
                       "world_area", "uv_area_raw", "uv_area_tiled",
                       "tiling_x", "tiling_y", "density_major_px_per_m",
                       "density_minor_px_per_m", "anisotropy"])
    if texel is not None:
        check_texel(rep, texel)
    tie = _read_csv(rep, "V6", os.path.join(bundle, "tie_break.csv"),
                    ["rank", "face_id", "area", "tie_group_id",
                     "rel_diff_to_group_head", "promoted",
                     "cutoff_inside_tie_group"])
    if tie is not None:
        check_tie_break(rep, tie)
    bins = _read_csv(rep, "V3", os.path.join(bundle, "bins.csv"),
                     ["building", "material", "bin_index", "bin_area",
                      "excluded_count", "excluded_area", "excluded_area_ratio"])
    if bins is not None:
        check_bins(rep, bins)
    files, manifest_hash = manifest_of(bundle)
    # Declared manifest (manifest.json) must match the actual bundle:
    # every other file listed once with exact bytes+SHA-256, no extras.
    # A manifest whose entries/hash disagree with content is V11
    # inconclusive (fat dog id3071 / red Onkey id3072 fixture demand).
    declared_path = os.path.join(bundle, "manifest.json")
    if not os.path.isfile(declared_path):
        rep.fail("V11", "manifest.json missing (declared input manifest "
                        "required for version binding)")
    else:
        try:
            with open(declared_path, encoding="utf-8") as fh:
                declared = json.load(fh)
            entries = declared["files"]
            declared_map = {x["name"]: (x["bytes"], x["sha256"])
                            for x in entries}
            if len(declared_map) != len(entries):
                rep.fail("V11", "manifest.json: duplicate file entries")
        except (ValueError, OSError, KeyError, TypeError) as exc:
            rep.fail("V11", f"manifest.json unreadable: {exc}")
            declared_map = {}
        actual_map = {f["name"]: (f["bytes"], f["sha256"]) for f in files
                      if f["name"] != "manifest.json"}
        if declared_map != actual_map:
            rep.fail("V11", "manifest.json entries do not match bundle "
                            "content (bytes/SHA-256 mismatch or "
                            "missing/extra files)")
    return {
        "verdict": rep.verdict,
        "scope": "evidence-vs-definition check only; not overall pass",
        "canonical_version": CANONICAL_VERSION,
        "validator_version": VALIDATOR_VERSION,
        "input_manifest": files,
        "input_manifest_sha256": manifest_hash,
        "violations": [{"rule": r, "detail": d} for r, d in rep.violations],
    }


def main(argv):
    if len(argv) != 2:
        print("usage: validator.py <bundle_dir>", file=sys.stderr)
        return 2
    result = validate(argv[1])
    print(json.dumps(result, indent=2, ensure_ascii=False))
    return 0 if result["verdict"] == "pass" else 1


if __name__ == "__main__":
    sys.exit(main(sys.argv))
