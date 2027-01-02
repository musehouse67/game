#!/usr/bin/env python3
"""Scene-entry package adapter v1 (roundtable id3647-3, Piggy).

Thin JSON -> dict adapter OUTSIDE the frozen checker. The frozen schema +
checker (branch feat/piggy-scene-entry-v35 head d3fd4e08) are not modified;
this file is a NEW trust boundary and must be dual-reviewed (red + fat dog)
before its output counts as a verification result. Until then: candidate only.

Strictness contract (id3645-3 / id3647-3) -- the adapter must never wash a
bad package into a good one:
  * No type coercion: JSON strings/bools/numbers pass through untouched
    ("true" stays a string and the checker judges it; 1 stays an int).
  * No default filling: missing fields stay missing; the checker judges.
    Missing required top-level components are an adapter reject, not filled.
  * No duplicate-key overwrite: duplicate keys at ANY depth reject.
  * No silent drops: unknown top-level keys reject.
  * NaN/Infinity constants reject; non-UTF8 / trailing data reject.
  * The only transformations are the three explicit, lossless encodings for
    Python-only structures in the checker package, each strictly typed:
      known_revisions / reachable_evidence: JSON list of unique strings -> set
      texel_rows: list of exact-key locator objects -> texel dict keyed by
        (mesh_guid, mesh_path, tuple(sibling_chain), slot_index);
        duplicate locators reject, slot_index must be int (bool rejected).
  * Input binding: output carries raw-bytes sha256 AND canonical-JSON sha256
    (sort_keys, compact separators, ensure_ascii=False, allow_nan=False),
    adapter version, and the checker file sha256. The checker is only run
    if its sha256 matches the frozen anchor below; mismatch = refuse.

Type pre-check (roundtable id3659-1): a type-table layer in front of the
frozen checker rejects wrong-typed scalar fields (present and non-null)
with code TYPE_PRECHECK before the checker runs, closing the four
pass-through holes locked in id3657 (manifest texel_density_target int,
all_one_flag int, bake.seed float, bake.renderer_count string). Null
values are NOT pre-checked: null is a bad shape the frozen checker judges
with its own codes (id3637). Fields absent from the type table (opaque
geometry_*/migration structures, export_timestamp/file_mtime) still pass
through untouched for the checker; the table is dual-review material and
a missing row means that cell stays inconclusive, not closed.

Canonical rules (id3658-1/id3659-2): raw sha256 binds file provenance,
canonical sha256 binds semantics; both must appear as a pair. Numbers
that overflow to infinity (1e999) or underflow to zero (1e-999) reject
instead of being washed into inf/0.0; lone surrogates reject with an
explicit code instead of crashing UTF-8 encoding. NO unicode
normalization is performed: NFC and NFD spellings are different strings
with different canonical hashes, never merged after the fact.

Exit codes mirror the checker: 0 pass, 2 fail, 3 inconclusive/reject.
"""
import hashlib
import importlib.util
import json
import sys
from decimal import Decimal

ADAPTER_VERSION = "scene-entry-adapter-v1.1"
FROZEN_CHECKER_SHA256 = "5bf6eb19ae51c850f5374cb74b98796b795a70fea2d873479791ff51c03f5395"
FROZEN_CHECKER_BYTES = 121373

REQUIRED_KEYS = {"meta", "manifest", "census", "registry", "assignment",
                 "exempt_list", "snapshot_rows", "frozen_hashes"}
OPTIONAL_KEYS = {"synthetic", "bake", "run_ids", "known_revisions",
                 "reachable_evidence", "snapshot_sha256_actual",
                 "input_assets", "exclusion_rows", "geometry_samples",
                 "geometry_vectors", "geometry_slots", "evidence",
                 "migration", "texel_rows"}
OBJECT_KEYS = {"meta", "bake", "frozen_hashes", "run_ids", "evidence", "migration"}
ROW_LIST_KEYS = {"manifest", "census", "registry", "assignment", "exempt_list",
                 "snapshot_rows", "exclusion_rows", "geometry_samples",
                 "geometry_vectors", "input_assets"}

# Unknown-field allowlists (red id3649-2): derived from the frozen checker's
# synthetic package field sets + checker-referenced optional fields
# (meta.census_complete). Unknown keys in these structures reject instead of
# being silently ignored by the checker. Free-form maps whose keys are data
# (category_counts, exclusion_counts, frozen_category_counts,
# package_versions) are exempt from key allowlisting.
ROW_FIELDS = {
    "census": {"all_one_flag","building","category","geometry_hash","instance_id",
        "material_guid","mesh_guid","mesh_path","old_material_guid","renderer_type",
        "sibling_chain","sibling_index","slot_count","slot_index","submesh_count",
        "uv_channel","uv_present","export_timestamp","file_mtime"},
    "manifest": {"all_one_flag","building","category","density_reason","disposition",
        "exempt_evidence_ref","exempt_reason","geometry_hash","instance_id",
        "material_class","material_guid","material_property_hash","mesh_guid",
        "mesh_path","new_material_guid","old_material_guid","renderer_type",
        "rollback_ref","sibling_chain","sibling_index","slot_count","slot_index",
        "source_ref","submesh_count","texel_density_target","uv_channel",
        "uv_present","uv_reason","uv_source"},
    "registry": {"asset_path","guid","material_class"},
    "assignment": {"expected_disposition","expected_geometry_hash",
        "expected_material_property_hash","expected_new_guid","instance_id",
        "mesh_guid","mesh_path","sibling_chain","slot_index"},
    "exempt_list": {"evidence_ref","exempt_reason","instance_id","mesh_guid",
        "mesh_path","sibling_chain","slot_index"},
    "snapshot_rows": {"instance_id","mesh_guid","mesh_path","old_material_guid",
        "sibling_chain","slot_index"},
    "exclusion_rows": {"category","mesh_guid","mesh_path","sibling_chain","slot_index"},
    "geometry_vectors": {"quat","normals","uvs","tangents","pos","scale","slots"},
}
OBJECT_FIELDS = {
    "meta": {"anchor_package_kind","anchor_run_id","assignment_anchor",
        "assignment_external_freeze_ref","assignment_sha256","baseline_scene_revision",
        "building_count","category_counts","census_complete","census_count_unit",
        "census_id","census_independence","census_independence_verified_ref",
        "census_producer","census_sha256","census_tool","census_tool_version",
        "census_total","declared_input_count","declared_manifest_sha256",
        "entry_route_verified","exclusion_counts","exclusion_keys_sha256",
        "exempt_list_sha256","exporter_version","freeze_anchor_ids",
        "frozen_category_counts","frozen_import_settings_hash",
        "geometry_samples_bound_ref","import_settings_hash",
        "input_closure_verified_ref","input_manifest_sha256",
        "manifest_declared_roundtable_id","manifest_sha256","package_kind",
        "package_versions","project_version","quant_nearest_neighbor_verified_ref",
        "registry_sha256","run_id","runtime_commit","scene_hash","scene_hash_kind",
        "slot_dimension_verified","snapshot_id","snapshot_revision","snapshot_sha256"},
    "bake": {"artifact_file_hashes","artifact_hash","artifact_list_reconciled_ref",
        "baked","condition_domain","condition_domain_verified_ref","denominator",
        "denominator_verified_ref","frozen_artifact_hash","generator_commit",
        "params_hash","renderer_count","reopen_id_stable","seed","unity_version"},
    "frozen_hashes": {"assignment_sha256","census_sha256","exempt_list_sha256",
        "registry_sha256"},
    "run_ids": {"assignment","census","evidence","exempt_list","manifest",
        "registry","snapshot"},
    "evidence": {"compile","fps","restore_drill","visual"},
    "migration": {"old_assignment","new_census"},
}

# Type pre-check table (id3659-1). Kinds: "str", "int" (bool excluded),
# "bool", "int_list", "str_list", "int_map", "str_map". A field present
# with a non-null value of the wrong kind rejects as TYPE_PRECHECK;
# absent fields are never filled and null passes to the frozen checker.
_LOCATOR_TYPES = {"instance_id": "str", "mesh_guid": "str",
                  "mesh_path": "str", "sibling_chain": "int_list",
                  "slot_index": "int"}
_ROW_COMMON_TYPES = dict(_LOCATOR_TYPES, slot_count="int", building="str",
                         submesh_count="int", sibling_index="int",
                         geometry_hash="str", renderer_type="str",
                         category="str", old_material_guid="str",
                         material_guid="str", all_one_flag="bool",
                         uv_present="bool", uv_channel="int")
ROW_TYPES = {
    "census": dict(_ROW_COMMON_TYPES),
    "manifest": dict(_ROW_COMMON_TYPES, uv_source="str", uv_reason="str",
                     rollback_ref="str", source_ref="str",
                     material_property_hash="str", disposition="str",
                     new_material_guid="str", exempt_reason="str",
                     exempt_evidence_ref="str", material_class="str",
                     texel_density_target="str", density_reason="str"),
    "registry": {"guid": "str", "material_class": "str", "asset_path": "str"},
    "assignment": dict(_LOCATOR_TYPES, expected_disposition="str",
                       expected_new_guid="str",
                       expected_material_property_hash="str",
                       expected_geometry_hash="str"),
    "exempt_list": dict(_LOCATOR_TYPES, exempt_reason="str",
                        evidence_ref="str"),
    "snapshot_rows": dict(_LOCATOR_TYPES, old_material_guid="str"),
    "exclusion_rows": dict(_LOCATOR_TYPES, category="str"),
}
OBJECT_TYPES = {
    "meta": {"census_complete": "bool", "entry_route_verified": "bool",
             "slot_dimension_verified": "bool", "census_total": "int",
             "building_count": "int", "declared_input_count": "int",
             "manifest_declared_roundtable_id": "int",
             "freeze_anchor_ids": "int_map", "category_counts": "int_map",
             "exclusion_counts": "int_map",
             "frozen_category_counts": "int_map",
             "package_versions": "str_map"},
    "bake": {"baked": "bool", "reopen_id_stable": "bool",
             "renderer_count": "int", "seed": "int",
             "condition_domain": "str_list"},
    "evidence": {"compile": "bool", "fps": "bool", "visual": "bool"},
}
# Remaining allowlisted object fields are strings in the frozen synthetic
# package; they are type-checked as "str" unless listed above or in
# _UNTYPED_FIELDS (nested structures judged by the checker itself).
_UNTYPED_FIELDS = {"assignment_anchor", "restore_drill",
                   "artifact_file_hashes", "old_assignment", "new_census"}


def _type_ok(kind, v):
    if kind == "str":
        return isinstance(v, str)
    if kind == "int":
        return isinstance(v, int) and not isinstance(v, bool)
    if kind == "bool":
        return isinstance(v, bool)
    if kind == "int_list":
        return isinstance(v, list) and all(
            isinstance(x, int) and not isinstance(x, bool) for x in v)
    if kind == "str_list":
        return isinstance(v, list) and all(isinstance(x, str) for x in v)
    if kind == "int_map":
        return isinstance(v, dict) and all(
            isinstance(x, int) and not isinstance(x, bool)
            for x in v.values())
    if kind == "str_map":
        return isinstance(v, dict) and all(
            isinstance(x, str) for x in v.values())
    raise AssertionError(kind)


def _precheck_types(data):
    """Reject wrong-typed present non-null fields (TYPE_PRECHECK)."""
    def check(where, field, kind, v):
        if v is not None and not _type_ok(kind, v):
            raise AdapterReject(
                f"TYPE_PRECHECK: {where}.{field} must be {kind}, "
                f"got {type(v).__name__} (no coercion)")
    for k, types in ROW_TYPES.items():
        for i, row in enumerate(data.get(k) or []):
            if isinstance(row, dict):
                for f, kind in types.items():
                    if f in row:
                        check(f"{k}[{i}]", f, kind, row[f])
    for k, allowed in OBJECT_FIELDS.items():
        if k not in data or not isinstance(data[k], dict):
            continue
        types = OBJECT_TYPES.get(k, {})
        for f, v in data[k].items():
            if f in _UNTYPED_FIELDS:
                continue
            check(k, f, types.get(f, "str"), v)
    anchor = (data.get("meta") or {}).get("assignment_anchor")
    if isinstance(anchor, dict):
        for f, v in anchor.items():
            check("meta.assignment_anchor", f,
                  "int" if f == "frozen_at_roundtable_id" else "str", v)
    if "snapshot_sha256_actual" in data:
        check("package", "snapshot_sha256_actual", "str",
              data["snapshot_sha256_actual"])


class AdapterReject(Exception):
    pass


def _no_dup_object(pairs):
    obj = {}
    for k, v in pairs:
        if k in obj:
            raise AdapterReject(f"duplicate key {k!r}")
        obj[k] = v
    return obj


def _no_constant(name):
    raise AdapterReject(f"non-JSON constant {name}")


def _strict_float(text):
    """Reject exponent overflow/underflow instead of washing to inf/0.0."""
    v = float(text)
    if v != v or v in (float("inf"), float("-inf")):
        raise AdapterReject(
            f"TYPE_PRECHECK: number {text} overflows to non-finite")
    if v == 0.0 and Decimal(text) != 0:
        raise AdapterReject(
            f"TYPE_PRECHECK: number {text} underflows to 0.0")
    return v


def _reject_surrogates(obj, where="package"):
    if isinstance(obj, str):
        if any(0xD800 <= ord(c) <= 0xDFFF for c in obj):
            raise AdapterReject(
                f"TYPE_PRECHECK: lone surrogate in string at {where}")
    elif isinstance(obj, dict):
        for k, v in obj.items():
            _reject_surrogates(k, where)
            _reject_surrogates(v, f"{where}.{k}")
    elif isinstance(obj, list):
        for i, v in enumerate(obj):
            _reject_surrogates(v, f"{where}[{i}]")


def parse_package_bytes(raw):
    """Strict JSON parse. Returns (pkg_dict_for_checker, binding_dict)."""
    if not isinstance(raw, (bytes, bytearray)):
        raise AdapterReject("input must be bytes")
    raw = bytes(raw)
    try:
        text = raw.decode("utf-8")  # strict: no BOM tolerance, no replacement
    except UnicodeDecodeError as e:
        raise AdapterReject(f"input not valid UTF-8: {e}")
    if text.startswith("\ufeff"):
        raise AdapterReject("BOM not allowed")
    try:
        data = json.loads(text, object_pairs_hook=_no_dup_object,
                          parse_constant=_no_constant,
                          parse_float=_strict_float)
    except AdapterReject:
        raise
    except (json.JSONDecodeError, ValueError) as e:
        raise AdapterReject(f"invalid JSON: {e}")
    if not isinstance(data, dict):
        raise AdapterReject("top level must be a JSON object")
    keys = set(data)
    missing = REQUIRED_KEYS - keys
    if missing:
        raise AdapterReject(f"missing required top-level keys: {sorted(missing)}")
    unknown = keys - REQUIRED_KEYS - OPTIONAL_KEYS
    if unknown:
        raise AdapterReject(f"unknown top-level keys (no silent drop): {sorted(unknown)}")
    if "texel" in data:
        raise AdapterReject("texel dict is not JSON-representable; use texel_rows")
    for k in OBJECT_KEYS & keys:
        if not isinstance(data[k], dict):
            raise AdapterReject(f"{k} must be an object")
    for k in ROW_LIST_KEYS & keys:
        if not isinstance(data[k], list):
            raise AdapterReject(f"{k} must be an array")
    for k in ("manifest", "census", "registry", "assignment", "exempt_list",
              "snapshot_rows", "exclusion_rows"):
        for i, row in enumerate(data.get(k) or []):
            if not isinstance(row, dict):
                raise AdapterReject(f"{k}[{i}] must be an object")

    for k, allowed in OBJECT_FIELDS.items():
        if k in data:
            extra = set(data[k]) - allowed
            if extra:
                raise AdapterReject(f"unknown fields in {k}: {sorted(extra)}")
    for k, allowed in ROW_FIELDS.items():
        for i, row in enumerate(data.get(k) or []):
            if isinstance(row, dict):
                extra = set(row) - allowed
                if extra:
                    raise AdapterReject(f"unknown fields in {k}[{i}]: {sorted(extra)}")
    if "synthetic" in data and not isinstance(data["synthetic"], bool):
        raise AdapterReject("synthetic must be a JSON bool (no coercion)")
    _reject_surrogates(data)
    _precheck_types(data)

    pkg = dict(data)  # shallow: values pass through untouched
    for k in ("known_revisions", "reachable_evidence"):
        if k in pkg:
            v = pkg[k]
            if not isinstance(v, list) or not all(isinstance(x, str) for x in v):
                raise AdapterReject(f"{k} must be an array of strings")
            if len(set(v)) != len(v):
                raise AdapterReject(f"{k} contains duplicates")
            pkg[k] = set(v)
    if "texel_rows" in pkg:
        rows = pkg.pop("texel_rows")
        if not isinstance(rows, list):
            raise AdapterReject("texel_rows must be an array")
        texel = {}
        for i, r in enumerate(rows):
            if not isinstance(r, dict) or set(r) != {"mesh_guid", "mesh_path",
                    "sibling_chain", "slot_index", "texel_density_target"}:
                raise AdapterReject(f"texel_rows[{i}] must have exactly the 5 locator+target keys")
            if not isinstance(r["mesh_guid"], str) or not isinstance(r["mesh_path"], str):
                raise AdapterReject(f"texel_rows[{i}] mesh_guid/mesh_path must be strings")
            if not isinstance(r["sibling_chain"], list) or not all(
                    isinstance(x, int) and not isinstance(x, bool)
                    for x in r["sibling_chain"]):
                raise AdapterReject(f"texel_rows[{i}] sibling_chain must be an array of ints")
            if not isinstance(r["slot_index"], int) or isinstance(r["slot_index"], bool):
                raise AdapterReject(f"texel_rows[{i}] slot_index must be an int (no coercion)")
            if not isinstance(r["texel_density_target"], str):
                raise AdapterReject(f"texel_rows[{i}] texel_density_target must be a string")
            loc = (r["mesh_guid"], r["mesh_path"], tuple(r["sibling_chain"]), r["slot_index"])
            if loc in texel:
                raise AdapterReject(f"texel_rows duplicate locator at [{i}]")
            texel[loc] = r["texel_density_target"]
        pkg["texel"] = texel

    try:
        canonical = json.dumps(data, sort_keys=True, separators=(",", ":"),
                               ensure_ascii=False,
                               allow_nan=False).encode("utf-8")
    except (ValueError, UnicodeEncodeError) as e:
        raise AdapterReject(f"TYPE_PRECHECK: canonical encoding failed: {e}")
    binding = {
        "adapter_version": ADAPTER_VERSION,
        "input_raw_sha256": hashlib.sha256(raw).hexdigest(),
        "input_raw_bytes": len(raw),
        "input_canonical_sha256": hashlib.sha256(canonical).hexdigest(),
        "input_canonical_bytes": len(canonical),
        # run_id echoed from meta for binding (red id3649-3); absent stays
        # null in the binding only -- the package itself is not filled.
        "run_id": data["meta"].get("run_id"),
    }
    return pkg, binding


def load_frozen_checker(path):
    with open(path, "rb") as f:
        blob = f.read()
    digest = hashlib.sha256(blob).hexdigest()
    if len(blob) != FROZEN_CHECKER_BYTES or digest != FROZEN_CHECKER_SHA256:
        raise AdapterReject(
            f"checker identity mismatch: {len(blob)}B sha256 {digest} "
            f"!= frozen {FROZEN_CHECKER_BYTES}B {FROZEN_CHECKER_SHA256}; refusing to run")
    spec = importlib.util.spec_from_file_location("frozen_scene_entry_checker", path)
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def run(package_path, checker_path):
    with open(package_path, "rb") as f:
        raw = f.read()
    try:
        pkg, binding = parse_package_bytes(raw)
        checker = load_frozen_checker(checker_path)
    except AdapterReject as e:
        return {"adapter_verdict": "reject", "overall_verdict": "inconclusive",
                "exit_overall": 3, "reason": str(e),
                "adapter_version": ADAPTER_VERSION,
                "input_raw_sha256": hashlib.sha256(raw).hexdigest()}
    result = checker.validate(pkg)
    result = dict(result)
    result["adapter_binding"] = binding
    result["checker_sha256"] = FROZEN_CHECKER_SHA256
    result["adapter_status"] = "candidate-only-until-dual-review (id3647-3)"
    return result


# ---------------------------------------------------------------- selftest
def _synthetic_json_bytes(checker):
    """Encode checker.synthetic_package() into adapter JSON form (probe only)."""
    pkg = checker.synthetic_package()
    texel_rows = [dict(mesh_guid=k[0], mesh_path=k[1], sibling_chain=list(k[2]),
                       slot_index=k[3], texel_density_target=v)
                  for k, v in pkg.pop("texel").items()]
    pkg["texel_rows"] = texel_rows
    pkg["known_revisions"] = sorted(pkg["known_revisions"])
    pkg["reachable_evidence"] = sorted(pkg["reachable_evidence"])
    return json.dumps(pkg, ensure_ascii=False).encode("utf-8"), pkg


def selftest(checker_path):
    checker = load_frozen_checker(checker_path)
    good_bytes, good = _synthetic_json_bytes(checker)
    probes = []

    def probe(name, fn):
        try:
            fn()
            probes.append((name, "pass"))
        except AssertionError as e:
            probes.append((name, f"FAIL: {e}"))

    def expect_reject(raw, needle):
        try:
            parse_package_bytes(raw)
        except AdapterReject as e:
            assert needle in str(e), f"reject reason {e!r} lacks {needle!r}"
            return
        raise AssertionError("expected AdapterReject, parsed cleanly")

    def mutated(fn):
        import copy
        d = copy.deepcopy(good)
        fn(d)
        return json.dumps(d, ensure_ascii=False).encode("utf-8")

    # positive: synthetic round-trip keeps checker verdict (schema pass,
    # entry inconclusive SYNTHETIC-forced) -- adapter adds nothing.
    def p_positive():
        pkg, binding = parse_package_bytes(good_bytes)
        r = checker.validate(pkg)
        assert r["schema_consistent"] == "pass", r["schema_issues"][:3]
        assert r["entry_ready"] == "inconclusive" and r["synthetic"], r
        assert binding["input_raw_sha256"] == hashlib.sha256(good_bytes).hexdigest()
    probe("positive-synthetic-roundtrip", p_positive)

    # seeded fault 1: duplicate key (overwrite wash) at top level and nested.
    probe("dup-key-top", lambda: expect_reject(
        b'{"meta":{},"meta":{}}', "duplicate key"))
    probe("dup-key-nested", lambda: expect_reject(
        mutated(lambda d: None).replace(b'"run_id": "run1"',
                                        b'"run_id": "x", "run_id": "run1"', 1),
        "duplicate key"))

    # seeded fault 2: type coercion attempts must NOT be coerced.
    # id3659-1: wrong-typed claim now rejects at the type pre-check
    # (still inconclusive/reject, never coerced to bool).
    probe("no-coerce-census-complete-string", lambda: expect_reject(mutated(
        lambda d: d["meta"].update(census_complete="true")), "TYPE_PRECHECK"))
    probe("no-coerce-slot-index-string", lambda: expect_reject(mutated(
        lambda d: d["texel_rows"][0].update(slot_index="0")), "slot_index"))
    probe("no-coerce-slot-index-bool", lambda: expect_reject(mutated(
        lambda d: d["texel_rows"][0].update(slot_index=True)), "slot_index"))
    probe("no-coerce-synthetic-int", lambda: expect_reject(mutated(
        lambda d: d.update(synthetic=1)), "synthetic"))

    # seeded fault 3: missing fields are not filled with defaults.
    probe("missing-top-key-reject", lambda: expect_reject(mutated(
        lambda d: d.pop("census")), "missing required"))
    def p_missing_not_filled():
        pkg, _ = parse_package_bytes(mutated(
            lambda d: (d["meta"].update(census_complete=True),
                       d["census"][0].pop("material_guid"))))
        assert "material_guid" not in pkg["census"][0]
        r = checker.validate(pkg)
        codes = {c for c, _, _ in r["schema_issues"]}
        assert "CENSUS_MATERIAL" in codes, codes
    probe("missing-field-not-filled", p_missing_not_filled)

    # seeded fault 4: duplicate locators / set duplicates / unknown keys.
    probe("dup-texel-locator", lambda: expect_reject(mutated(
        lambda d: d["texel_rows"].append(dict(d["texel_rows"][0]))),
        "duplicate locator"))
    probe("dup-known-revisions", lambda: expect_reject(mutated(
        lambda d: d.update(known_revisions=["rev-base", "rev-base"])),
        "duplicates"))
    probe("unknown-top-key", lambda: expect_reject(mutated(
        lambda d: d.update(surprise=[])), "unknown top-level"))

    # seeded fault 5: NaN constant / trailing data / BOM.
    probe("nan-constant", lambda: expect_reject(
        b'{"meta": NaN}', "constant"))
    probe("trailing-data", lambda: expect_reject(good_bytes + b" {}", "invalid JSON"))
    probe("bom", lambda: expect_reject(b"\xef\xbb\xbf" + good_bytes, "BOM"))


    probe("unknown-nested-field", lambda: expect_reject(mutated(
        lambda d: d["census"][0].update(surprise=1)), "unknown fields"))
    probe("unknown-meta-field", lambda: expect_reject(mutated(
        lambda d: d["meta"].update(surprise=1)), "unknown fields"))
    def p_null_not_missing():
        pkg, binding = parse_package_bytes(mutated(
            lambda d: d["meta"].update(census_complete=None)))
        assert "census_complete" in pkg["meta"] and pkg["meta"]["census_complete"] is None
        r = checker.validate(pkg)
        codes = {c for c, _, _ in r["schema_issues"]}
        assert "CENSUS_MATERIAL" in codes, codes
        assert binding["run_id"] == "run1"
    probe("null-not-treated-as-missing", p_null_not_missing)
    probe("null-top-object-reject", lambda: expect_reject(mutated(
        lambda d: d.update(meta=None)), "must be an object"))

    # seeded fault 6 (id3655/3656, superseded by id3659-1): seven type
    # cells. The type pre-check table now rejects every wrong-typed
    # present non-null field in the table -- including the four
    # pass-through holes documented in id3657 -- before the frozen
    # checker runs. Null still passes to the checker (its own codes).
    probe("type-density-int-texel-rows-reject", lambda: expect_reject(mutated(
        lambda d: d["texel_rows"][0].update(texel_density_target=512)),
        "texel_density_target"))
    probe("type-density-int-manifest-precheck-reject", lambda: expect_reject(mutated(
        lambda d: d["manifest"][0].update(texel_density_target=512)), "TYPE_PRECHECK"))
    probe("type-all-one-flag-int-precheck-reject", lambda: expect_reject(mutated(
        lambda d: d["manifest"][0].update(all_one_flag=1)), "TYPE_PRECHECK"))
    probe("type-uv-channel-bool-precheck-reject", lambda: expect_reject(mutated(
        lambda d: d["manifest"][0].update(uv_channel=True)), "TYPE_PRECHECK"))
    probe("type-freeze-anchor-string-precheck-reject", lambda: expect_reject(mutated(
        lambda d: d["meta"]["freeze_anchor_ids"].update(census="10")), "TYPE_PRECHECK"))
    probe("type-sibling-chain-string-precheck-reject", lambda: expect_reject(mutated(
        lambda d: d["manifest"][0].update(sibling_chain="0,0")), "TYPE_PRECHECK"))
    probe("type-seed-float-precheck-reject", lambda: expect_reject(mutated(
        lambda d: d["bake"].update(seed=42.0)), "TYPE_PRECHECK"))
    probe("type-renderer-count-string-precheck-reject", lambda: expect_reject(mutated(
        lambda d: d["bake"].update(renderer_count="22")), "TYPE_PRECHECK"))

    probe("type-all-one-flag-int-census-precheck-reject",
          lambda: expect_reject(mutated(
              lambda d: d["census"][0].update(all_one_flag=0)),
              "TYPE_PRECHECK"))
    # null is not pre-checked: it reaches the frozen checker, which
    # judges the bad shape with its own codes (id3637).
    def p_null_seed_to_checker():
        pkg, _ = parse_package_bytes(mutated(
            lambda d: d["bake"].update(seed=None)))
        assert pkg["bake"]["seed"] is None
        r = checker.validate(pkg)
        assert r["overall_verdict"] != "pass", r["overall_verdict"]
    probe("null-seed-passes-precheck-to-checker", p_null_seed_to_checker)

    # canonical three cells (id3658-1/id3659-2):
    # (a) exponent overflow/underflow reject, never wash to inf/0.0.
    probe("canonical-overflow-1e999-reject", lambda: expect_reject(
        good_bytes.replace(b'"seed": 42', b'"seed": 1e999', 1),
        "overflows"))
    probe("canonical-underflow-1e-999-reject", lambda: expect_reject(
        good_bytes.replace(b'"seed": 42', b'"seed": 1e-999', 1),
        "underflows"))
    # (b) lone surrogate rejects with explicit code, no UTF-8 crash.
    probe("canonical-lone-surrogate-reject", lambda: expect_reject(
        good_bytes.replace(b'"run1"', b'"\\ud800"', 1), "lone surrogate"))
    # (c) NFC/NFD are NOT normalized: both parse, canonical hashes differ.
    def p_nfc_nfd():
        import unicodedata
        nfc = unicodedata.normalize("NFC", "caf\u00e9")
        nfd = unicodedata.normalize("NFD", "caf\u00e9")
        assert nfc != nfd
        _, b1 = parse_package_bytes(mutated(
            lambda d: d["meta"].update(run_id=nfc)))
        _, b2 = parse_package_bytes(mutated(
            lambda d: d["meta"].update(run_id=nfd)))
        assert b1["input_canonical_sha256"] != b2["input_canonical_sha256"]
        assert b1["input_raw_sha256"] != b2["input_raw_sha256"]
    probe("canonical-nfc-nfd-not-normalized", p_nfc_nfd)

    # canonical hash: key order permutation -> same canonical, different raw.
    def p_canonical():
        import copy
        d = copy.deepcopy(good)
        reordered = dict(reversed(list(d.items())))
        raw2 = json.dumps(reordered, ensure_ascii=False).encode("utf-8")
        _, b1 = parse_package_bytes(good_bytes)
        _, b2 = parse_package_bytes(raw2)
        assert b1["input_canonical_sha256"] == b2["input_canonical_sha256"]
        assert b1["input_raw_sha256"] != b2["input_raw_sha256"]
    probe("canonical-hash-key-order", p_canonical)

    # checker identity gate: wrong checker file refuses.
    def p_checker_gate():
        try:
            load_frozen_checker(__file__)
        except AdapterReject as e:
            assert "identity mismatch" in str(e)
            return
        raise AssertionError("adapter accepted itself as frozen checker")
    probe("checker-identity-gate", p_checker_gate)

    failed = [p for p in probes if p[1] != "pass"]
    for name, status in probes:
        print(f"probe {name}: {status}")
    print(f"adapter selftest: {len(probes) - len(failed)}/{len(probes)} probes pass; "
          f"checker frozen {FROZEN_CHECKER_BYTES}B sha256 {FROZEN_CHECKER_SHA256}")
    return 0 if not failed else 1


if __name__ == "__main__":
    args = sys.argv[1:]
    checker_path = "tools/scene_entry_manifest_check_v3_8.py"
    if "--checker" in args:
        i = args.index("--checker")
        checker_path = args[i + 1]
        args = args[:i] + args[i + 2:]
    if args == ["--selftest"]:
        sys.exit(selftest(checker_path))
    if len(args) == 1:
        out = run(args[0], checker_path)
        print(json.dumps(out, ensure_ascii=False, indent=2, default=str))
        sys.exit(out["exit_overall"])
    print("usage: scene_entry_package_adapter.py [--checker PATH] "
          "(--selftest | package.json)", file=sys.stderr)
    sys.exit(3)
