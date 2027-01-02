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

Fat-dog id3666 closure (v1.2): bool/int exact-type probes; container
element types for every consumed structure (artifact_file_hashes pairs,
input_assets triples, geometry_slots, geometry_vectors numerics,
migration rows, restore_drill shape); census volatile fields typed as
scalars (the frozen checker only excludes them from the stable hash --
grep VOLATILE_CENSUS_FIELDS -- no freeze-order consumption found, and
containers/bools there now reject); nulls that the frozen checker does
NOT judge (mechanically enumerated: 21 leaves, see _NULL_REJECT) reject
at the adapter instead of passing silently, while judged nulls keep the
checker's own codes; parse layer rejects Infinity, duplicate keys,
lone-surrogate keys and integers outside int64; raw+canonical binding
is machine-verifiable via verify_binding() (missing/mismatched raw hash
= inconclusive, never a header comment). leaf_coverage() mechanically
diffs allowlisted leaves against the type table: every leaf is typed
or listed in _PASSTHROUGH with a reason.

Fat-dog id3674 / fat monkey id3675 revisions (v1.3):
(a) Leaf-diff source cycle broken: schema_leaf_diff() enumerates
leaves independently from the FROZEN checker (identity-gated by
sha256), never from the adapter allowlist/type table (those are the
things being checked). Two sources, tagged separately in the diff so
they cannot flood each other: (1) synthetic_package() runtime
structure walk = dict-key leaf paths actually present in the frozen
synthetic package; (2) AST scan of the frozen checker source for
string constants in field-access positions only -- .get("x") /
.pop("x") first argument, ["x"] subscript slice, and "x" in / not in
left operand. Mechanical false-positive rule: a candidate must also
be identifier-shaped (^[A-Za-z_][A-Za-z0-9_]*$); every other string
constant in the checker (messages, codes in prose, substrings like
":" or "--selftest") is excluded by construction, and identifier-
shaped non-fields that still slip through (cap/issue/verdict strings
in `in` checks) must each be classified in _CHECKER_ONLY_CLASSIFIED
or the diff reports them unclassified. Synthetic leaves must all be
typed or passthrough-with-reason (else listed uncovered, never
hidden); the reverse direction (type-table/allowlist entries the
enumeration does not see) is listed too. The full per-path diff is
scene-entry-leaf-diff-v1.txt (one path per line, source-tagged),
rendered deterministically by leaf_diff_text(); the selftest probe
leaf-diff-txt-reconcile recomputes it, locks uncovered=[] and
unclassified=[], and requires the shipped .txt beside this file to
match LEAF_DIFF_SHA256 byte for byte. Known limits: synthetic walk
sees only paths present in the synthetic example (absent optional
fields surface only via AST names / reverse list), AST names are
bare names not paths, and dynamic access (variable keys, .items()
loops) is not enumerated -- see the diff header.
(b) verify_binding() recomputes BOTH sides: raw hash from the input
bytes AND canonical hash by strict-reparsing the raw bytes and
re-serializing canonical JSON (supplied canonical bytes, when given,
must also equal the recomputation). Tampered canonical content with
an untouched binding rejects, a tampered canonical hash in the
binding rejects, and only both-sides-agree passes; dedicated probes
lock each case. Signature verify_binding(binding, raw,
canonical=None) is unchanged (backward compatible).

Fat monkey id3681 revisions (v1.4):
(a) AST form census covers .get/[]/.pop/.items/setdefault plus
getattr/dict-unpack/call-unpack (census 0 each in frozen checker,
excluded by construction); every .items/setdefault site and every
dynamic-key .get/.pop site is listed in the leaf diff with a
classification (internal dict / locator-keyed / field-name tuple loop
/ whole-row hash / package-map keys). Package-map-key sites
(frozen_hashes keys -> meta.get(k)) and adapter-only typed leaves
without an independent source stay inconclusive: type-table closure
is NOT signed. Optional top-level branches are listed against
synthetic presence; absent optional branches are not enumerated by
the synthetic walk.
(b) Combined tamper probe: canonical bytes tampered AND binding
canonical hash replaced with the tampered hash (raw untouched) must
reject because canonical is recomputed from raw. Strict reparse
rejects duplicate keys (same _no_dup_object as input parse).
(c) g17_float32_roundtrip(): G17 string -> float64 -> float32 ->
widened float64 -> G17 must equal the original string byte for byte
(anchors 0.1f / 1/3f, id3677). Complementary machine check only; it
does not replace the exporter float32 provenance guarantee (spec S1).
(d) Quantization spec S3 normative path: exporter reads Unity
loaded hierarchy only; hand-written YAML reconstruction is forbidden
as evidence; insertIndex is a non-normative appendix note.

Fat monkey id3688 revisions (v1.5):
(i) G17 roundtrip + provenance are wired into the REAL path:
parse_package_bytes() calls verify_quantization_inputs() after
_precheck_types(), before the frozen checker ever sees the package
(run() goes through parse_package_bytes). Trigger: non-empty
geometry_samples or geometry_vectors. Failure disposition is
AdapterReject = inconclusive (exit 3), never a silent pass:
forged/non-G17 sample strings and non-float32-widened vector floats
reject as QUANT_G17; missing/non-enum meta.quant_float32_provenance
or an exporter_version with no registered behavior probe rejects as
QUANT_PROVENANCE. The behavior-probe registry is EMPTY until an
exporter version's probe evidence is dual-reviewed and registered
here; a version string alone proves nothing, so today every real
quantization-bearing package stops inconclusive at this gate.
(ii) Leaf diff: adapter-only 46->45 was a declaration miscount in
id3676 (v1.3 leaf-diff body itself counts 45; set identical to
v1.4, no column disappeared/merged -- see leaf diff appendix).
checker-ast-name is relabelled name-only corroboration with the
adapter kind shown per column; kind has no independent source.
Allowlist-only columns, package-map-keys and the three
ABSENT-from-synthetic branches stay inconclusive, explicitly.

Fat monkey id3693 revisions (v1.6):
1. Gate self-protection: verify_quantization_inputs() itself checks
   provenance/exporter_version are str before set/dict membership and
   explicitly rejects bool leaves in geometry inputs; every failure is
   AdapterReject = inconclusive (exit 3), including direct import
   calls that bypass _precheck_types(). Probes call it directly.
2. _adapter_kind(): strip [] from the head segment too
   (census[]/geometry_vectors[]/migration.old_assignment[]), so all
   46 adapter-only columns render a kind, none "?". Kind still has
   no independent source; that label is kept.
3. Trigger semantics (fat dog id3691-1): empty/absent geometry means
   quantization NOT JUDGED -- parse success is not a quantization
   pass. G17 strings or provenance claims in other fields are outside
   this gate and stay inconclusive; trigger is not widened.
4. Registry stays EMPTY/fail-closed; positive + registry-tamper
   probes are bound to the first registration, not done now.

Fat dog id4022 revision (v1.9, probe-only): -0.0 probe moved off
volatile census export_timestamp (stripped from canonical, probe was
vacuous) to migration.new_census row scalar, which canonical retains;
no production behavior change.
Fat dog id3965 revision (v1.8): volatile census scalars
(export_timestamp/file_mtime) excluded from canonical hash only
(raw binds spelling, package values untouched), matching checker
stable-hash exclusion; probe canonical-volatile-excluded.
Fat dog id3946 revision (v1.7): canonical layer only -- negative zero
is normalized to positive zero (-0.0 -> 0.0, recursively) before
canonical serialization, so same-value different-spelling inputs
(-0.0 / 0.0 / -0.00 / -0e0) share one canonical hash. Raw hash still
binds the exact input spelling, and package values handed to the
checker are NOT rewritten (sign of zero preserved there). No other
normalization is added: NFC/NFD remain distinct, adapter not upgraded.

Exit codes mirror the checker: 0 pass, 2 fail, 3 inconclusive/reject.
"""
import ast
import hashlib
import importlib.util
import json
import os
import re
import struct
import sys
from decimal import Decimal

ADAPTER_VERSION = "scene-entry-adapter-v1.9"
FROZEN_CHECKER_SHA256 = "5bf6eb19ae51c850f5374cb74b98796b795a70fea2d873479791ff51c03f5395"
FROZEN_CHECKER_BYTES = 121373
# Per-path leaf diff (id3674-1/id3675): rendered by leaf_diff_text(),
# shipped beside this file; probe locks its sha256 (see header).
LEAF_DIFF_FILENAME = "../docs/scene-entry-leaf-diff-v1.md"
LEAF_DIFF_SHA256 = "d69c31610eef7ff7fa37db53c583002dc438119b02b635af8290fe75e6720f66"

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
        "package_versions","project_version","quant_float32_provenance",
        "quant_nearest_neighbor_verified_ref",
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
    "census": dict(_ROW_COMMON_TYPES, export_timestamp="scalar",
                   file_mtime="scalar"),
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
    "geometry_vectors": {"quat": "num_list", "pos": "num_list",
                         "scale": "num_list", "normals": "num_list_list",
                         "uvs": "num_list_list", "tangents": "num_list_list",
                         "slots": "str_list"},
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
# Leaves with no type-table row, each with its reason (id3666-1b/e).
# Everything else allowlisted must be typed; leaf_coverage() enforces it.
_PASSTHROUGH = {
    "meta.assignment_anchor": "nested object, fields typed in _precheck_types",
    "evidence.restore_drill": "shape-checked in _precheck_types (dict/bool)",
    "bake.artifact_file_hashes": "pair-list checked in _precheck_types",
    "migration.old_assignment": "rows checked as assignment rows",
    "migration.new_census": "rows checked as census rows",
}
# Null leaves the frozen checker does not judge (id3666-1c): mechanically
# enumerated by setting each allowlisted leaf to null in the synthetic
# package and collecting non-SYNTHETIC codes (136 judged, these 21 not).
# Judged nulls keep checker codes (incl. census_complete/baked, id3637);
# these reject at the adapter. run_ids.* = all seven run-id fields.
_NULL_REJECT = {
    ("census", "export_timestamp"), ("census", "file_mtime"),
    ("manifest", "category"), ("manifest", "density_reason"),
    ("manifest", "exempt_evidence_ref"), ("manifest", "exempt_reason"),
    ("manifest", "material_guid"), ("manifest", "uv_present"),
    ("manifest", "uv_reason"), ("registry", "asset_path"),
    ("exempt_list", "instance_id"), ("snapshot_rows", "instance_id"),
    ("meta", "category_counts"), ("meta", "geometry_samples_bound_ref"),
} | {("run_ids", f) for f in OBJECT_FIELDS["run_ids"]}


def _is_num(x):
    return type(x) in (int, float)  # bool excluded: type(True) is bool


def _type_ok(kind, v):
    # Exact types only (id3666-1a): bool is an int subclass, so
    # isinstance checks would let seed=true through the int cell.
    if kind == "str":
        return type(v) is str
    if kind == "int":
        return type(v) is int
    if kind == "bool":
        return type(v) is bool
    if kind == "scalar":
        return type(v) in (str, int, float)
    if kind == "int_list":
        return type(v) is list and all(type(x) is int for x in v)
    if kind == "str_list":
        return type(v) is list and all(type(x) is str for x in v)
    if kind == "num_list":
        return type(v) is list and all(_is_num(x) for x in v)
    if kind == "num_list_list":
        return type(v) is list and all(
            type(x) is list and all(_is_num(y) for y in x) for x in v)
    if kind == "int_map":
        return type(v) is dict and all(type(x) is int for x in v.values())
    if kind == "str_map":
        return type(v) is dict and all(type(x) is str for x in v.values())
    if kind == "pair_list":
        return type(v) is list and all(
            type(x) is list and len(x) == 2
            and all(type(y) is str for y in x) for x in v)
    if kind == "triple_list":
        return type(v) is list and all(
            type(x) is list and len(x) == 3
            and all(type(y) is str for y in x) for x in v)
    raise AssertionError(kind)


def _precheck_types(data):
    """Reject wrong-typed present non-null fields (TYPE_PRECHECK)."""
    def check(where, field, kind, v, container=None):
        if v is None:
            if (container, field) in _NULL_REJECT:
                raise AdapterReject(
                    f"TYPE_PRECHECK: {where}.{field} is null and the "
                    f"frozen checker does not judge this leaf "
                    f"(id3666-1c); absent means unclaimed, null is a "
                    f"bad shape")
            return
        if not _type_ok(kind, v):
            raise AdapterReject(
                f"TYPE_PRECHECK: {where}.{field} must be {kind}, "
                f"got {type(v).__name__} (no coercion)")
    for k, types in ROW_TYPES.items():
        for i, row in enumerate(data.get(k) or []):
            if isinstance(row, dict):
                for f, kind in types.items():
                    if f in row:
                        check(f"{k}[{i}]", f, kind, row[f], container=k)
    for k, allowed in OBJECT_FIELDS.items():
        if k not in data or not isinstance(data[k], dict):
            continue
        types = OBJECT_TYPES.get(k, {})
        for f, v in data[k].items():
            if f in _UNTYPED_FIELDS:
                continue
            check(k, f, types.get(f, "str"), v, container=k)
    anchor = (data.get("meta") or {}).get("assignment_anchor")
    if isinstance(anchor, dict):
        for f, v in anchor.items():
            check("meta.assignment_anchor", f,
                  "int" if f == "frozen_at_roundtable_id" else "str", v)
    if "snapshot_sha256_actual" in data:
        check("package", "snapshot_sha256_actual", "str",
              data["snapshot_sha256_actual"])
    # Consumed structures outside the row/object tables (id3666-1b/e):
    # binding/ordering consumers may not stay pass-through. Null here is
    # a bad shape (these are adapter-checked structures), not unclaimed.
    def check_shape(where, kind, v):
        if not _type_ok(kind, v):
            raise AdapterReject(
                f"TYPE_PRECHECK: {where} must be {kind}, "
                f"got {type(v).__name__} (no coercion)")
    bake = data.get("bake") or {}
    if "artifact_file_hashes" in bake:
        check_shape("bake.artifact_file_hashes", "pair_list",
                    bake["artifact_file_hashes"])
    if "input_assets" in data:
        check_shape("input_assets", "triple_list", data["input_assets"])
    if "geometry_slots" in data:
        check_shape("geometry_slots", "str_list", data["geometry_slots"])
    if "geometry_samples" in data:
        v = data["geometry_samples"]
        if type(v) is not list or not all(
                type(x) in (str, int, float) for x in v):
            raise AdapterReject(
                "TYPE_PRECHECK: geometry_samples must be a list of "
                "scalars (no coercion)")
    drill = (data.get("evidence") or {}).get("restore_drill", _ABSENT)
    if drill is not _ABSENT and drill is not None:
        if type(drill) is dict:
            extra = set(drill) - {"baseline_hash", "synthetic"}
            if extra:
                raise AdapterReject(
                    f"unknown fields in evidence.restore_drill: {sorted(extra)}")
            if "baseline_hash" in drill:
                check_shape("evidence.restore_drill.baseline_hash", "str",
                            drill["baseline_hash"])
            if "synthetic" in drill:
                check_shape("evidence.restore_drill.synthetic", "bool",
                            drill["synthetic"])
        elif type(drill) is not bool:
            raise AdapterReject(
                "TYPE_PRECHECK: evidence.restore_drill must be an "
                "object or bool (checker judges unbound bool), got "
                f"{type(drill).__name__}")
    mig = data.get("migration") or {}
    for mig_key, row_kind in (("old_assignment", "assignment"),
                              ("new_census", "census")):
        rows = mig.get(mig_key)
        if rows is None:
            continue
        if type(rows) is not list:
            raise AdapterReject(
                f"TYPE_PRECHECK: migration.{mig_key} must be a list")
        for i, row in enumerate(rows):
            if type(row) is not dict:
                raise AdapterReject(
                    f"migration.{mig_key}[{i}] must be an object")
            allowed = ROW_FIELDS[row_kind] | (
                {"material_property_hash"} if mig_key == "new_census" else set())
            extra = set(row) - allowed
            if extra:
                raise AdapterReject(
                    f"unknown fields in migration.{mig_key}[{i}]: {sorted(extra)}")
            row_types = dict(ROW_TYPES[row_kind])
            if mig_key == "new_census":
                row_types["material_property_hash"] = "str"
            for f, kind in row_types.items():
                if f in row:
                    check(f"migration.{mig_key}[{i}]", f, kind, row[f],
                          container=row_kind)


class AdapterReject(Exception):
    pass


_ABSENT = object()


def leaf_coverage():
    """Mechanical leaf diff (id3666-1b): every allowlisted leaf must be
    typed or in _PASSTHROUGH with a reason. Returns (typed, passthrough,
    uncovered) as sorted path lists; uncovered must be empty."""
    typed, passthrough, uncovered = [], [], []
    for k, fields in ROW_FIELDS.items():
        for f in fields:
            path = f"{k}[].{f}"
            (typed if f in ROW_TYPES.get(k, {}) else uncovered).append(path)
    for k, fields in OBJECT_FIELDS.items():
        for f in fields:
            path = f"{k}.{f}"
            if path in _PASSTHROUGH:
                passthrough.append(path)
            elif f in _UNTYPED_FIELDS:
                uncovered.append(path)
            else:
                typed.append(path)  # OBJECT_TYPES row or default "str"
    # Nested + top-level leaves (id3666-1b): anchor/drill subfields,
    # migration row fields, and adapter-level scalar/list leaves.
    typed += [f"meta.assignment_anchor.{f}" for f in
              ("assignment_sha256", "frozen_by", "frozen_at_roundtable_id",
               "census_sha256")]
    typed += [f"evidence.restore_drill.{f}" for f in
              ("baseline_hash", "synthetic")]
    for mig_key, row_kind in (("old_assignment", "assignment"),
                              ("new_census", "census")):
        fields = set(ROW_FIELDS[row_kind])
        if mig_key == "new_census":
            fields.add("material_property_hash")
        for f in fields:
            path = f"migration.{mig_key}[].{f}"
            (typed if f in ROW_TYPES[row_kind]
             or f == "material_property_hash" else uncovered).append(path)
    typed += ["synthetic", "snapshot_sha256_actual", "known_revisions[]",
              "reachable_evidence[]", "geometry_samples[]",
              "geometry_slots[]", "input_assets[][]",
              "texel_rows[].mesh_guid", "texel_rows[].mesh_path",
              "texel_rows[].sibling_chain[]", "texel_rows[].slot_index",
              "texel_rows[].texel_density_target"]
    return sorted(typed), sorted(passthrough), sorted(uncovered)


def g17_float32_roundtrip(text):
    """id3681-4 machine check: True iff `text` is exactly the G17
    spelling of a float32 value widened to float64. Complementary to
    (never a substitute for) exporter provenance: an exporter that
    rounded float64->float32 first also passes this check."""
    if type(text) is not str:
        return False
    try:
        v = float(text)
        w = struct.unpack("f", struct.pack("f", v))[0]
    except (ValueError, OverflowError, struct.error):
        return False
    return format(w, ".17g") == text


# Quantization gate (id3688-3i): provenance closed enum + exporter
# behavior-probe registry. Registry maps exporter_version -> probe
# evidence ref; EMPTY until dual-reviewed probe evidence exists.
# Registering a version without that evidence would be a false claim.
_QUANT_PROVENANCE_ENUM = {"unity-float32-field-read-g17"}
_EXPORTER_BEHAVIOR_PROBES = {}


def verify_quantization_inputs(data):
    """Real-path G17 + provenance gate (id3688-3i, hardened id3693-1),
    called by parse_package_bytes() after _precheck_types() and safe
    to call directly via import: it does not rely on caller
    prechecks. No quantization inputs (geometry_samples/
    geometry_vectors absent or empty) -> no gate, and that means
    quantization NOT JUDGED (id3693-3): parse success is not a
    quantization pass, and G17 strings / provenance claims in other
    fields are outside this gate, inconclusive, not covered.
    Otherwise, in order: (1) every geometry_samples entry must be a
    G17 string passing g17_float32_roundtrip(), and every float leaf
    in geometry_vectors pos/quat/scale/normals/uvs/tangents must be
    an exact float32-widened value (its G17 spelling roundtrips;
    ints are exact); bool leaves anywhere in the geometry inputs
    reject explicitly (bool is an int subclass and must not slip
    through as 0/1) -- else QUANT_G17 reject; (2)
    meta.quant_float32_provenance must be a str equal to the
    closed-enum value and meta.exporter_version must be a str
    registered in _EXPORTER_BEHAVIOR_PROBES -- else
    QUANT_PROVENANCE reject. Non-str (incl. unhashable list/dict)
    provenance/exporter_version reject cleanly, never TypeError.
    All rejects are inconclusive (exit 3 via run())."""
    if not isinstance(data, dict):
        raise AdapterReject(
            "QUANT_G17: package is not a dict; verdict inconclusive")
    samples = data.get("geometry_samples") or []
    vectors = data.get("geometry_vectors") or []
    if type(samples) is not list or type(vectors) is not list:
        raise AdapterReject(
            "QUANT_G17: geometry_samples/geometry_vectors must be "
            "lists; verdict inconclusive")
    if not samples and not vectors:
        return True
    def _reject_bool(o, where):
        if type(o) is bool:
            raise AdapterReject(
                f"QUANT_G17: {where} is a bool leaf, not a numeric "
                f"geometry value; verdict inconclusive")
        if isinstance(o, list):
            for j, x in enumerate(o):
                _reject_bool(x, f"{where}[{j}]")
        elif isinstance(o, dict):
            for k, x in o.items():
                _reject_bool(x, f"{where}.{k}")
    _reject_bool(samples, "geometry_samples")
    _reject_bool(vectors, "geometry_vectors")
    for i, v in enumerate(samples):
        if not g17_float32_roundtrip(v):
            raise AdapterReject(
                f"QUANT_G17: geometry_samples[{i}] {v!r} is not the "
                f"G17 spelling of a float32-widened value; "
                f"verdict inconclusive")
    def _walk(o, where):
        if type(o) is float:
            if not g17_float32_roundtrip(format(o, ".17g")):
                raise AdapterReject(
                    f"QUANT_G17: {where} {o!r} is not an exact "
                    f"float32-widened value; verdict inconclusive")
        elif isinstance(o, list):
            for j, x in enumerate(o):
                _walk(x, f"{where}[{j}]")
    for i, row in enumerate(vectors):
        if isinstance(row, dict):
            for f in ("pos", "quat", "scale", "normals", "uvs",
                      "tangents"):
                if f in row:
                    _walk(row[f], f"geometry_vectors[{i}].{f}")
    meta = data.get("meta")
    if not isinstance(meta, dict):
        meta = {}
    provenance = meta.get("quant_float32_provenance")
    if type(provenance) is not str or provenance not in \
            _QUANT_PROVENANCE_ENUM:
        raise AdapterReject(
            "QUANT_PROVENANCE: meta.quant_float32_provenance missing, "
            "non-str, or not the closed-enum value "
            f"{sorted(_QUANT_PROVENANCE_ENUM)}; marker absent means "
            "provenance unclaimed, verdict inconclusive")
    exporter_version = meta.get("exporter_version")
    if type(exporter_version) is not str or exporter_version not in \
            _EXPORTER_BEHAVIOR_PROBES:
        raise AdapterReject(
            "QUANT_PROVENANCE: meta.exporter_version "
            f"{exporter_version!r} is not a str bound to a "
            "registered behavior probe (registry empty until "
            "dual-reviewed probe evidence); version string alone "
            "does not prove float32, verdict inconclusive")
    return True


def _normalize_neg_zero(obj):
    """Canonical-layer only (id3946): -0.0 -> 0.0 recursively.

    Exact float type only (bool/int untouched); every other value,
    including strings (no NFC/NFD merging), passes through unchanged.
    Returns a normalized copy for dict/list; the caller's package
    values are never rewritten.
    """
    if type(obj) is float:
        return 0.0 if obj == 0.0 else obj
    if isinstance(obj, dict):
        return {k: _normalize_neg_zero(v) for k, v in obj.items()}
    if isinstance(obj, list):
        return [_normalize_neg_zero(v) for v in obj]
    return obj


_VOLATILE_CENSUS_FIELDS = ("export_timestamp", "file_mtime")


def _strip_volatile(data):
    """Canonical-layer only (id3965): drop volatile census scalars so
    re-export timestamps do not change semantic hash. Copy, no mutation."""
    if not isinstance(data, dict) or not isinstance(data.get("census"), list):
        return data
    out = dict(data)
    out["census"] = [
        {k: v for k, v in row.items() if k not in _VOLATILE_CENSUS_FIELDS}
        if isinstance(row, dict) else row
        for row in data["census"]]
    return out


def _canonical_bytes(data):
    """The one canonical serialization (id3946/id3965): volatile census
    scalars excluded, neg-zero normalized, sort_keys, compact
    separators, ensure_ascii=False, allow_nan=False."""
    return json.dumps(_normalize_neg_zero(_strip_volatile(data)), sort_keys=True,
                      separators=(",", ":"), ensure_ascii=False,
                      allow_nan=False).encode("utf-8")


def verify_binding(binding, raw, canonical=None):
    """Machine check for raw+canonical pairing (id3666-2, id3674-2):
    BOTH sides are recomputed -- raw hash from the input bytes, and
    canonical hash by strict-reparsing those bytes and re-serializing
    canonical JSON. A binding with a swapped canonical hash (raw
    untouched), or canonical bytes that do not hash to the binding,
    rejects. Missing either side is inconclusive, not a comment."""
    if not isinstance(binding, dict) or not binding.get("input_raw_sha256"):
        raise AdapterReject(
            "BINDING: input_raw_sha256 missing; raw+canonical pair "
            "incomplete, verdict inconclusive")
    if not binding.get("input_canonical_sha256"):
        raise AdapterReject(
            "BINDING: input_canonical_sha256 missing; raw+canonical "
            "pair incomplete, verdict inconclusive")
    raw = bytes(raw)
    if hashlib.sha256(raw).hexdigest() != binding["input_raw_sha256"]:
        raise AdapterReject(
            "BINDING: input_raw_sha256 does not match input bytes; "
            "verdict inconclusive")
    if binding.get("input_raw_bytes") not in (None, len(raw)):
        raise AdapterReject(
            "BINDING: input_raw_bytes does not match input bytes; "
            "verdict inconclusive")
    # Recompute canonical from raw (strict parse: same rules as input).
    try:
        text = raw.decode("utf-8")
        data = json.loads(text, object_pairs_hook=_no_dup_object,
                          parse_constant=_no_constant,
                          parse_float=_strict_float,
                          parse_int=_strict_int)
        recomputed = _canonical_bytes(data)
    except (UnicodeDecodeError, ValueError, AdapterReject) as e:
        raise AdapterReject(
            f"BINDING: raw bytes do not strict-parse for canonical "
            f"recomputation: {e}; verdict inconclusive")
    if hashlib.sha256(recomputed).hexdigest() != \
            binding["input_canonical_sha256"]:
        raise AdapterReject(
            "BINDING: input_canonical_sha256 does not match canonical "
            "bytes recomputed from raw; verdict inconclusive")
    if binding.get("input_canonical_bytes") not in (None, len(recomputed)):
        raise AdapterReject(
            "BINDING: input_canonical_bytes does not match recomputed "
            "canonical bytes; verdict inconclusive")
    if canonical is not None:
        canonical = bytes(canonical)
        if hashlib.sha256(canonical).hexdigest() != \
                binding["input_canonical_sha256"] or canonical != recomputed:
            raise AdapterReject(
                "BINDING: supplied canonical bytes do not match the "
                "binding / recomputed canonical; verdict inconclusive")
    return True


# Checker-only AST field names that are NOT package leaves (id3674-1):
# each must be classified here or schema_leaf_diff() reports it.
_CHECKER_ONLY_CLASSIFIED = {
    "declared_cap_codes": "checker result key, not an input leaf",
    "entry_issues": "checker result key, not an input leaf",
    "entry_ready": "checker result key, not an input leaf",
    "entry_ready_bool": "checker result key, not an input leaf",
    "exit_entry": "checker result key, not an input leaf",
    "exit_overall": "checker result key, not an input leaf",
    "exit_schema": "checker result key, not an input leaf",
    "migration_issues": "checker result key, not an input leaf",
    "migration_verdict": "checker result key, not an input leaf",
    "overall_verdict": "checker result key, not an input leaf",
    "schema_consistent": "checker result key, not an input leaf",
    "schema_issues": "checker result key, not an input leaf",
    "GEOM_SAMPLES_DECLARED": "ast-in only: declared-cap code string, "
                             "not an input leaf",
    "MALFORMED_PACKAGE": "ast-in only: issue-code string searched in "
                         "checker source text, not an input leaf",
    "inconclusive": "ast-in only: verdict string searched in checker "
                    "source text, not an input leaf",
    "texel": "checker-internal dict; adapter encoding is texel_rows",
    "verts": "checker-internal geometry_preimage kw, not a package leaf",
}
# Free-form maps in the synthetic package: keys are data, the leaf is
# the map value type (typed int_map/str_map in the type table).
_FREE_FORM_MAPS = ("meta.category_counts", "meta.exclusion_counts",
                   "meta.frozen_category_counts", "meta.freeze_anchor_ids",
                   "meta.package_versions")


def _synthetic_leaf_paths(pkg):
    """Walk the frozen checker's synthetic package into leaf paths,
    normalized to adapter path spelling (id3674-1 independent source)."""
    out = set()

    def walk(o, p):
        if p in _FREE_FORM_MAPS:
            out.add(p + ".*")
        elif p == "texel":
            out.update("texel_rows[]." + f for f in
                       ("mesh_guid", "mesh_path", "sibling_chain[]",
                        "slot_index", "texel_density_target"))
        elif isinstance(o, dict):
            for k, v in o.items():
                walk(v, f"{p}.{k}" if p else k)
        elif isinstance(o, list):
            if o and isinstance(o[0], (dict, list)):
                for v in o[:1]:
                    walk(v, p + "[]")
            else:
                out.add(p + "[]")
        elif isinstance(o, (set, tuple)):
            out.add(p + "[]")
        else:
            out.add(p)

    walk(pkg, "")
    # List-of-scalar leaves are typed as the field itself in the table.
    norm = set()
    for p in out:
        if p.endswith("[].sibling_chain[]") and \
                not p.startswith("texel_rows"):
            p = p[:-2]
        if p in ("bake.condition_domain[]",):
            p = p[:-2]
        if p == "bake.artifact_file_hashes[][]":
            p = "bake.artifact_file_hashes"
        norm.add(p)
    return norm


def schema_leaf_diff(checker, checker_path):
    """Independent leaf diff (id3674-1): enumerate leaves from the
    FROZEN checker -- synthetic package structure + AST field names in
    its source -- and diff against the adapter type table. The
    allowlist is the thing being checked, never the source. Returns a
    dict of sorted lists; 'uncovered' and 'checker_only_unclassified'
    must both be empty."""
    with open(checker_path, "rb") as f:
        blob = f.read()
    if len(blob) != FROZEN_CHECKER_BYTES or \
            hashlib.sha256(blob).hexdigest() != FROZEN_CHECKER_SHA256:
        raise AdapterReject("checker identity mismatch; refusing diff")
    synthetic = _synthetic_leaf_paths(checker.synthetic_package())
    typed, passthrough, uncovered = leaf_coverage()
    typed_set, pass_set = set(typed), set(passthrough)
    # Synthetic map-value leaves are typed via their int_map/str_map row.
    covered = set()
    for p in synthetic:
        if p in typed_set or p in pass_set:
            covered.add(p)
        elif p.endswith(".*") and p[:-2] in typed_set:
            covered.add(p)
    tree = ast.parse(blob.decode("utf-8"))
    # Field-access positions only + identifier shape (header (a)):
    # this is the mechanical false-positive exclusion rule.
    ident = re.compile(r"^[A-Za-z_][A-Za-z0-9_]*$")
    sources = {}

    def note(name, src):
        if ident.match(name):
            sources.setdefault(name, set()).add(src)

    for n in ast.walk(tree):
        if isinstance(n, ast.Call) and isinstance(n.func, ast.Attribute) \
                and n.func.attr in ("get", "pop") and n.args \
                and isinstance(n.args[0], ast.Constant) \
                and isinstance(n.args[0].value, str):
            note(n.args[0].value, "ast-" + n.func.attr)
        if isinstance(n, ast.Subscript) \
                and isinstance(n.slice, ast.Constant) \
                and isinstance(n.slice.value, str):
            note(n.slice.value, "ast-subscript")
        if isinstance(n, ast.Compare) and isinstance(n.left, ast.Constant) \
                and isinstance(n.left.value, str) and any(
                    isinstance(op, (ast.In, ast.NotIn)) for op in n.ops):
            note(n.left.value, "ast-in")
    names = set(sources)
    allow_names = set()
    for d in list(ROW_FIELDS.values()) + list(OBJECT_FIELDS.values()):
        allow_names |= d
    allow_names |= REQUIRED_KEYS | OPTIONAL_KEYS
    allow_names |= {"baseline_hash", "material_property_hash",
                    "frozen_by", "frozen_at_roundtable_id"}
    checker_only = names - allow_names
    # id3681-2 AST form census + dynamic/helper audit. Every
    # .items/setdefault site and dynamic-key .get/.pop site is listed
    # with a mechanical classification; unclassified must be empty.
    census = {"get": 0, "pop": 0, "items": 0, "setdefault": 0,
              "subscript_str": 0, "in_str": 0, "getattr": 0,
              "dict_unpack": 0, "call_unpack": 0}
    audit = []
    _INTERNAL = {"asg_by", "cen_by", "reg_by", "exl_by", "new_by_key",
                 "snap", "expected_pairs", "recomputed", "_sites",
                 "_codes", "_vec", "_box", "texel"}
    def _classify(recv, arg_src):
        base = recv.split("[")[0].split(".")[0].strip()
        if base in _INTERNAL:
            return "internal-dict (checker-built, not a package leaf)"
        if recv in ('pkg["frozen_hashes"]', "fh"):
            return ("package-map-keys: frozen_hashes keys drive "
                    "meta.get(k); key set is package data, cell "
                    "inconclusive for type-table closure")
        if base in ("r", "c", "v", "row"):
            return ("whole-row hash/canon: unknown row fields are "
                    "adapter-allowlist rejected")
        if recv.startswith("{"):
            return "literal dict lookup by allowlisted field value"
        if base in ("p", "nc"):
            return ("selftest fixture list pop (checker test code, "
                    "not package field access)")
        if base in ("meta", "pkg", "ev", "anchors", "_gv"):
            return ("field-name loop/dynamic key over package object; "
                    "names are tuple constants in checker source or "
                    "allowlisted object fields")
        return "UNCLASSIFIED"
    for n in ast.walk(tree):
        if isinstance(n, ast.Dict) and any(k is None for k in n.keys):
            census["dict_unpack"] += 1
        if isinstance(n, ast.Subscript) and isinstance(n.slice, ast.Constant) \
                and isinstance(n.slice.value, str):
            census["subscript_str"] += 1
        if isinstance(n, ast.Compare) and isinstance(n.left, ast.Constant) \
                and isinstance(n.left.value, str) and any(
                    isinstance(op, (ast.In, ast.NotIn)) for op in n.ops):
            census["in_str"] += 1
        if isinstance(n, ast.Call):
            if isinstance(n.func, ast.Name) and n.func.id == "getattr":
                census["getattr"] += 1
            if any(k.arg is None for k in n.keywords):
                census["call_unpack"] += 1
            if isinstance(n.func, ast.Attribute) and \
                    n.func.attr in census:
                census[n.func.attr] += 1
                recv = ast.get_source_segment(blob.decode("utf-8"),
                                              n.func.value) or "?"
                recv = " ".join(recv.split())
                dynamic = not (n.args and isinstance(n.args[0], ast.Constant)
                               and isinstance(n.args[0].value, str))
                if n.func.attr in ("items", "setdefault") or dynamic:
                    arg = ast.get_source_segment(blob.decode("utf-8"),
                                                 n.args[0]) if n.args else ""
                    audit.append((n.lineno, n.func.attr, recv,
                                  " ".join((arg or "").split())[:80],
                                  _classify(recv, arg)))
    audit.sort()
    # adapter-only typed: independent source or inconclusive (id3681-2)
    adapter_only_sources = {}
    for pth in sorted(typed_set - synthetic):
        leaf = pth.rstrip("[]").split(".")[-1]
        if leaf in names:
            adapter_only_sources[pth] = (
                "name-only corroboration, kind unverified: checker "
                "AST touches the name, adapter kind (below) has no "
                "independent source, inconclusive for type closure")
        elif leaf in allow_names:
            adapter_only_sources[pth] = ("allowlist-only: no independent "
                                         "source, inconclusive")
        else:
            adapter_only_sources[pth] = ("adapter-only: no independent "
                                         "source, inconclusive")
    synthetic_top = {p.split(".")[0].rstrip("[]") for p in synthetic}
    optional_branches = {k: (k in synthetic_top)
                         for k in sorted(OPTIONAL_KEYS)}
    return {
        "synthetic_leaves": sorted(synthetic),
        "synthetic_covered": sorted(covered),
        "uncovered": sorted(synthetic - covered),
        "adapter_only_typed": sorted(typed_set - synthetic),
        "passthrough": passthrough,
        "checker_field_names": sorted(names),
        "checker_only_classified": {
            k: _CHECKER_ONLY_CLASSIFIED[k] for k in sorted(checker_only)
            if k in _CHECKER_ONLY_CLASSIFIED},
        "checker_only_unclassified": sorted(
            checker_only - set(_CHECKER_ONLY_CLASSIFIED)),
        "allowlist_only_names": sorted(allow_names - names),
        "checker_field_sources": {
            k: sorted(sources[k]) for k in sorted(sources)},
        "allowlisted_field_names": sorted(names & allow_names),
        "ast_form_census": census,
        "dynamic_audit": audit,
        "dynamic_unclassified": [a for a in audit
                                 if a[4] == "UNCLASSIFIED"],
        "adapter_only_sources": adapter_only_sources,
        "optional_branches": optional_branches,
    }


def _adapter_kind(path):
    """Adapter type-table kind for a leaf path (the checked side;
    shown in leaf diff so kind source is explicit, id3688-3ii)."""
    if path == "geometry_slots[]":
        return "str_list"
    if path.startswith("migration."):
        parts = path.split(".")
        row_kind = "assignment" if parts[1].replace("[]", "") == \
            "old_assignment" else "census"
        leaf = parts[2].replace("[]", "")
        if leaf == "material_property_hash":
            return "str"
        return ROW_TYPES[row_kind].get(leaf, "?")
    head, _, rest = path.partition(".")
    head = head.replace("[]", "")
    leaf = rest.replace("[]", "")
    if head in ROW_TYPES:
        return ROW_TYPES[head].get(leaf, "?")
    if head in OBJECT_FIELDS:
        return OBJECT_TYPES.get(head, {}).get(leaf, "str (default)")
    return "?"


def leaf_diff_text(checker, checker_path):
    """Render schema_leaf_diff() as the shipped per-path diff
    (id3674-1): one path/name per line, source-tagged, deterministic
    (sorted, no timestamps, no self-hash). The synthetic-path section
    and the AST-name section are kept apart: a synthetic path is a
    leaf location, an AST name is only a bare field name the checker
    touches somewhere -- conflating them would manufacture coverage.
    Reverse sections list what the type table/allowlist has that the
    independent enumeration does not see."""
    d = schema_leaf_diff(checker, checker_path)
    typed, passthrough, _ = leaf_coverage()
    typed_set, pass_set = set(typed), set(passthrough)
    lines = [
        "# scene-entry leaf diff v1 (id3674-1 / id3675, mechanical)",
        "# enumeration source: FROZEN checker only, never the adapter",
        "#   allowlist/type table (those are the checked side).",
        f"# checker: {FROZEN_CHECKER_BYTES}B sha256 "
        f"{FROZEN_CHECKER_SHA256}",
        "# sources: synthetic_package = runtime dict-key leaf paths in",
        "#   the frozen synthetic package; ast-get/ast-pop/ast-subscript/",
        "#   ast-in = string constants in field-access positions in the",
        "#   frozen checker source (AST). False-positive rule: candidate",
        "#   must be identifier-shaped ^[A-Za-z_][A-Za-z0-9_]*$; all",
        "#   other string constants are excluded by construction, and",
        "#   identifier-shaped non-fields must be classified per-name",
        "#   below or they count as unclassified.",
        "# limits: synthetic walk sees only paths present in the",
        "#   synthetic example; AST names are bare names, not paths;",
        "#   dynamic access (variable keys, .items() loops) and the",
        "#   schema prose are not enumerated. Absence here is not proof",
        "#   a field is unconsumed; presence is not proof it is judged.",
        f"# counts: synthetic={len(d['synthetic_leaves'])} "
        f"covered={len(d['synthetic_covered'])} "
        f"uncovered={len(d['uncovered'])} "
        f"ast_names={len(d['checker_field_names'])} "
        f"checker_only_classified={len(d['checker_only_classified'])} "
        f"checker_only_unclassified="
        f"{len(d['checker_only_unclassified'])} "
        f"adapter_only_typed={len(d['adapter_only_typed'])} "
        f"passthrough={len(d['passthrough'])} "
        f"allowlist_only_names={len(d['allowlist_only_names'])}",
        "## synthetic leaves: path <TAB> disposition <TAB> source",
    ]
    for pth in d["synthetic_leaves"]:
        if pth in pass_set:
            disp = "passthrough: " + _PASSTHROUGH[pth]
        elif pth in typed_set or (pth.endswith(".*")
                                  and pth[:-2] in typed_set):
            disp = "typed"
        else:
            disp = "UNCOVERED"
        lines.append(f"{pth}\t{disp}\tsynthetic_package")
    lines.append("## checker AST field names: name <TAB> disposition "
                 "<TAB> sources")
    for name in d["checker_field_names"]:
        src = ",".join(d["checker_field_sources"][name])
        if name in d["checker_only_classified"]:
            disp = "classified: " + d["checker_only_classified"][name]
        elif name in d["allowlisted_field_names"]:
            disp = "allowlisted"
        else:
            disp = "UNCLASSIFIED"
        lines.append(f"{name}\t{disp}\t{src}")
    lines.append("## reverse: type-table typed, not in synthetic "
                 "enumeration")
    for pth in d["adapter_only_typed"]:
        lines.append(f"{pth}\ttyped\ttype-table-only")
    lines.append("## reverse: passthrough leaves (reason; subfields "
                 "typed/checked)")
    for pth in d["passthrough"]:
        lines.append(f"{pth}\tpassthrough: {_PASSTHROUGH[pth]}"
                     "\ttype-table-only-or-synthetic")
    lines.append("## reverse: allowlist names checker AST never "
                 "touches by name")
    for name in d["allowlist_only_names"]:
        lines.append(f"{name}\tallowlisted\tallowlist-only")
    lines.append("## AST form census (id3681-2 completeness rule)")
    for k in sorted(d["ast_form_census"]):
        lines.append(f"{k}\t{d['ast_form_census'][k]}\tast-census")
    lines.append("# getattr/dict_unpack/call_unpack census 0 = excluded "
                 "by construction in frozen checker")
    lines.append("## dynamic/helper audit: line form receiver arg "
                 "classification")
    for ln, form, recv, arg, cls in d["dynamic_audit"]:
        lines.append(f"L{ln}\t{form}\t{recv}\t{arg}\t{cls}")
    lines.append("## optional top-level branches vs synthetic presence")
    for k, present in d["optional_branches"].items():
        lines.append(f"{k}\t{'in-synthetic' if present else 'ABSENT-from-synthetic: optional branch not enumerated by walk'}\toptional-branch")
    lines.append("## adapter-only typed: per-column kind + source "
                 "(id3688-3ii; kind is adapter-side, unverified)")
    for pth, src in d["adapter_only_sources"].items():
        lines.append(f"{pth}\tkind={_adapter_kind(pth)} "
                     f"(adapter ROW_TYPES/OBJECT_TYPES/default-str); "
                     f"{src}\tadapter-only-source")
    lines.append("## inconclusive cells (explicit; listing is not "
                 "coverage, id3688-3ii)")
    for pth, src in d["adapter_only_sources"].items():
        if src.startswith("allowlist-only") or \
                src.startswith("adapter-only"):
            lines.append(f"{pth}\tINCONCLUSIVE allowlist-only, no "
                         f"independent source\tinconclusive-cell")
    lines.append("package-map-keys (frozen_hashes keys -> "
                 "meta.get(k))\tINCONCLUSIVE key set is package "
                 "data\tinconclusive-cell")
    for k, present in d["optional_branches"].items():
        if not present:
            lines.append(f"{k}\tINCONCLUSIVE ABSENT-from-synthetic "
                         f"branch, not enumerated by walk; listing "
                         f"absence is not coverage\tinconclusive-cell")
    lines.append("quantization-gate-trigger\tINCONCLUSIVE empty/absent "
                 "geometry = quantization NOT JUDGED; parse success "
                 "is not a quantization pass; G17 strings/provenance "
                 "claims in other fields are outside the gate "
                 "(id3693-3)\tinconclusive-cell")
    lines.append("## appendix: adapter-only 46->45 reconciliation "
                 "(id3688-3ii)")
    lines.append("# id3676 declared adapter-only typed 46 for v1.3; "
                 "the v1.3 leaf-diff body itself (11614B sha256 "
                 "2a269173ec179531008173084bf7f039796b1b96dd38a2d98"
                 "1cfddbedb58eed4, blob "
                 "7f695b4dfaf4f3b59bd4f0cdd56a18bb241e6a24) counts "
                 "45 in its header and lists 45 paths in section 2. "
                 "Set compared against v1.4 (7424229b) adapter-only "
                 "section: identical, symmetric difference empty. "
                 "No column disappeared or merged; 46 was a "
                 "declaration miscount in the roundtable text, not "
                 "a leaf change. This version adds "
                 "meta.quant_float32_provenance (id3688 gate), so "
                 "adapter-only typed becomes 46 for a real, named "
                 "reason; that column is allowlist-only "
                 "inconclusive like the other eight.")
    lines.append("## uncovered synthetic leaves")
    if d["uncovered"]:
        for pth in d["uncovered"]:
            lines.append(f"{pth}\tUNCOVERED\tsynthetic_package")
    else:
        lines.append("(none)\t-\t-")
    lines.append("## unclassified checker-only AST names")
    if d["checker_only_unclassified"]:
        for name in d["checker_only_unclassified"]:
            src = ",".join(d["checker_field_sources"][name])
            lines.append(f"{name}\tUNCLASSIFIED\t{src}")
    else:
        lines.append("(none)\t-\t-")
    return "\n".join(lines) + "\n"


def _no_dup_object(pairs):
    obj = {}
    for k, v in pairs:
        if k in obj:
            raise AdapterReject(f"duplicate key {k!r}")
        obj[k] = v
    return obj


def _no_constant(name):
    raise AdapterReject(f"non-JSON constant {name}")


def _strict_int(text):
    """Reject integers outside int64 (id3666-1d): canonical output and
    downstream consumers never see absurd magnitudes; the digit-count
    guard also keeps Python's int-string limit from surfacing as a
    generic parse error."""
    digits = text.lstrip("-")
    if len(digits) > 19:
        raise AdapterReject(
            f"TYPE_PRECHECK: integer with {len(digits)} digits outside "
            f"int64 range")
    v = int(text)
    if not -(2 ** 63) <= v < 2 ** 63:
        raise AdapterReject(
            f"TYPE_PRECHECK: integer {text} outside int64 range")
    return v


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
                          parse_float=_strict_float,
                          parse_int=_strict_int)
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
    verify_quantization_inputs(data)  # id3688-3i real-path gate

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
        canonical = _canonical_bytes(data)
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

    # id3946: canonical layer normalizes -0.0 -> 0.0; same value,
    # different spellings (-0.0/0.0/-0.00/-0e0) share canonical hash,
    # raw hashes still differ, checker-facing value keeps its sign.
    def p_neg_zero_canonical():
        import copy, math
        # id4022: probe field must NOT be volatile-stripped (top census
        # export_timestamp is dropped from canonical, making the old
        # probe vacuous). migration.new_census rows keep the scalar in
        # canonical bytes, so hash equality proves normalization.
        def with_scalar(v):
            def fn(d):
                row = copy.deepcopy(d["census"][0])
                row["export_timestamp"] = v
                d["migration"] = {"new_census": [row]}
            return mutated(fn)
        neg = with_scalar(-0.0)
        pos = with_scalar(0.0)
        assert b"-0.0" in neg and b"-0.0" not in pos
        raws = [neg, pos, neg.replace(b"-0.0", b"-0.00", 1),
                neg.replace(b"-0.0", b"-0e0", 1)]
        bindings = []
        for raw in raws:
            pkg, b = parse_package_bytes(raw)
            bindings.append(b)
            assert verify_binding(b, raw) is True
        canon = {b["input_canonical_sha256"] for b in bindings}
        assert len(canon) == 1, canon
        assert len({b["input_canonical_bytes"] for b in bindings}) == 1
        assert len({b["input_raw_sha256"] for b in bindings}) == 4
        pkg_neg, _ = parse_package_bytes(neg)
        v = pkg_neg["migration"]["new_census"][0]["export_timestamp"]
        assert v == 0.0 and math.copysign(1.0, v) == -1.0
        # non-vacuous: canonical retains the field, normalized to 0.0
        assert b'"export_timestamp":0.0' in _canonical_bytes(
            json.loads(neg))
        assert _canonical_bytes({"a": [-0.0, {"b": -0.0}], "c": -1.5}) == \
            _canonical_bytes({"a": [0.0, {"b": 0.0}], "c": -1.5})
        assert b"-0.0" not in _canonical_bytes({"a": -0.0})
    probe("canonical-neg-zero-normalized", p_neg_zero_canonical)

    # id3965: volatile census scalars excluded from canonical hash.
    def p_volatile_canonical():
        a = mutated(lambda d: d["census"][0].update(
            export_timestamp=111, file_mtime=222))
        b = mutated(lambda d: d["census"][0].update(
            export_timestamp=999, file_mtime=888))
        _, ba = parse_package_bytes(a); _, bb = parse_package_bytes(b)
        assert ba["input_canonical_sha256"] == bb["input_canonical_sha256"]
        assert ba["input_raw_sha256"] != bb["input_raw_sha256"]
        assert verify_binding(ba, a) is True and verify_binding(bb, b) is True
        pkg, _ = parse_package_bytes(a)
        assert pkg["census"][0]["export_timestamp"] == 111
    probe("canonical-volatile-excluded", p_volatile_canonical)

    # id3666-1a bool/int exact types (bool is an int subclass).
    probe("type-seed-bool-precheck-reject", lambda: expect_reject(mutated(
        lambda d: d["bake"].update(seed=True)), "TYPE_PRECHECK"))
    probe("type-int-map-bool-value-precheck-reject",
          lambda: expect_reject(mutated(
              lambda d: d["meta"]["category_counts"].update(building=True)),
              "TYPE_PRECHECK"))
    probe("type-bool-field-int-precheck-reject", lambda: expect_reject(mutated(
        lambda d: d["meta"].update(census_complete=1)), "TYPE_PRECHECK"))
    probe("type-baked-int-precheck-reject", lambda: expect_reject(mutated(
        lambda d: d["bake"].update(baked=0)), "TYPE_PRECHECK"))
    # id3666-1b container element types.
    probe("type-frozen-hashes-int-value-reject", lambda: expect_reject(mutated(
        lambda d: d["frozen_hashes"].update(census_sha256=123)),
        "TYPE_PRECHECK"))
    probe("type-run-ids-dict-value-reject", lambda: expect_reject(mutated(
        lambda d: d["run_ids"].update(census={"x": 1})), "TYPE_PRECHECK"))
    probe("type-sibling-chain-bool-element-reject",
          lambda: expect_reject(mutated(
              lambda d: d["manifest"][0].update(sibling_chain=[0, True])),
              "TYPE_PRECHECK"))
    probe("type-condition-domain-int-element-reject",
          lambda: expect_reject(mutated(
              lambda d: d["bake"].update(condition_domain=[1])),
              "TYPE_PRECHECK"))
    probe("type-artifact-file-hashes-int-element-reject",
          lambda: expect_reject(mutated(
              lambda d: d["bake"].update(
                  artifact_file_hashes=[["a.unity", 123]])),
              "TYPE_PRECHECK"))
    probe("type-input-assets-int-element-reject",
          lambda: expect_reject(mutated(
              lambda d: d["input_assets"][0].__setitem__(1, 123)),
              "TYPE_PRECHECK"))
    probe("type-geometry-slots-int-element-reject",
          lambda: expect_reject(mutated(
              lambda d: d.update(geometry_slots=[123])), "TYPE_PRECHECK"))
    probe("type-geometry-vectors-bool-element-reject",
          lambda: expect_reject(mutated(
              lambda d: d.update(geometry_vectors=[{"quat": [0, 0, 0, True]}])),
              "TYPE_PRECHECK"))
    probe("type-restore-drill-string-reject", lambda: expect_reject(mutated(
        lambda d: d["evidence"].update(restore_drill="done")),
        "TYPE_PRECHECK"))
    probe("type-volatile-container-reject", lambda: expect_reject(mutated(
        lambda d: d["census"][0].update(export_timestamp={"x": 1})),
        "TYPE_PRECHECK"))
    probe("type-migration-row-wrong-type-reject",
          lambda: expect_reject(mutated(
              lambda d: d.update(migration={
                  "old_assignment": [dict(d["assignment"][0],
                                          slot_index="0")],
                  "new_census": []})), "TYPE_PRECHECK"))
    # id3666-1b mechanical leaf coverage: no uncovered allowlisted leaf.
    def p_leaf_coverage():
        typed, passthrough, uncovered = leaf_coverage()
        assert uncovered == [], uncovered
        assert len(typed) > 100 and len(passthrough) == 5, (
            len(typed), passthrough)
    probe("leaf-coverage-mechanical-diff", p_leaf_coverage)
    # id3666-1c null classes: judged nulls reach the checker with its
    # codes; unjudged null leaves reject at the adapter.
    def p_null_classes_judged():
        for fn, code in (
                (lambda d: d["meta"].update(census_complete=None),
                 "CENSUS_MATERIAL"),
                (lambda d: d["bake"].update(seed=None), "N56"),
                (lambda d: d["meta"].update(run_id=None), "N44")):
            pkg, _ = parse_package_bytes(mutated(fn))
            r = checker.validate(pkg)
            codes = {c for c, _, _ in r["schema_issues"] + r["entry_issues"]}
            assert code in codes, (code, codes)
    probe("null-judged-classes-to-checker", p_null_classes_judged)
    probe("null-unjudged-category-counts-reject",
          lambda: expect_reject(mutated(
              lambda d: d["meta"].update(category_counts=None)),
              "does not judge"))
    probe("null-unjudged-run-id-reject", lambda: expect_reject(mutated(
        lambda d: d["run_ids"].update(census=None)), "does not judge"))
    probe("null-unjudged-manifest-category-reject",
          lambda: expect_reject(mutated(
              lambda d: d["manifest"][0].update(category=None)),
              "does not judge"))
    probe("null-int-map-value-reject", lambda: expect_reject(mutated(
        lambda d: d["meta"]["category_counts"].update(building=None)),
        "TYPE_PRECHECK"))
    # id3666-1d parse layer.
    probe("parse-infinity-constant-reject", lambda: expect_reject(
        b'{"meta": Infinity}', "constant"))
    probe("parse-huge-int-reject", lambda: expect_reject(
        good_bytes.replace(b'"seed": 42', b'"seed": ' + b"1" + b"0" * 5000, 1),
        "int64"))
    probe("parse-int64-overflow-reject", lambda: expect_reject(mutated(
        lambda d: d["bake"].update(seed=2 ** 63)), "int64"))
    # surrogate in a free-form map KEY (allowlist cannot catch it;
    # the full-tree surrogate scan must).
    probe("parse-surrogate-key-reject", lambda: expect_reject(
        good_bytes.replace(b'"building":', b'"\\ud800":', 1),
        "lone surrogate"))
    # id3666-2 binding is a machine check, not a header comment.
    # id3674-2: BOTH sides recomputed -- swapped canonical hash in the
    # binding (raw untouched) and swapped canonical bytes must reject.
    def p_verify_binding():
        _, binding = parse_package_bytes(good_bytes)
        assert verify_binding(binding, good_bytes) is True
        canonical = json.dumps(good, sort_keys=True,
                               separators=(",", ":"),
                               ensure_ascii=False).encode("utf-8")
        assert verify_binding(binding, good_bytes, canonical) is True
        for bad in ({}, {"input_canonical_sha256": "x"},
                    dict(binding, input_raw_sha256="0" * 64),
                    dict(binding, input_canonical_sha256="0" * 64),
                    dict(binding, input_canonical_bytes=1)):
            try:
                verify_binding(bad, good_bytes)
            except AdapterReject as e:
                assert "BINDING" in str(e)
            else:
                raise AssertionError(f"verify_binding accepted {bad!r}")
        tampered = canonical.replace(b'"run1"', b'"run2"', 1)
        assert tampered != canonical
        try:
            verify_binding(binding, good_bytes, tampered)
        except AdapterReject as e:
            assert "BINDING" in str(e)
        else:
            raise AssertionError("verify_binding accepted tampered canonical")
    probe("binding-verify-machine-check", p_verify_binding)
    # id3674-1 leaf diff source is the frozen checker, not the allowlist.
    def p_schema_leaf_diff():
        diff = schema_leaf_diff(checker, checker_path)
        assert diff["uncovered"] == [], diff["uncovered"]
        assert diff["checker_only_unclassified"] == [], \
            diff["checker_only_unclassified"]
        assert len(diff["synthetic_leaves"]) > 100, diff["synthetic_leaves"]
        assert set(diff["checker_only_classified"]) == \
            set(_CHECKER_ONLY_CLASSIFIED), diff["checker_only_classified"]
    probe("schema-leaf-diff-independent", p_schema_leaf_diff)
    # id3674-1: shipped .txt reconciles with recomputation; hash and
    # uncovered/unclassified are locked, not just counted.
    def p_leaf_diff_txt():
        text = leaf_diff_text(checker, checker_path)
        digest = hashlib.sha256(text.encode("utf-8")).hexdigest()
        assert digest == LEAF_DIFF_SHA256, digest
        path = os.path.join(os.path.dirname(os.path.abspath(__file__)),
                            LEAF_DIFF_FILENAME)
        with open(path, "rb") as f:
            shipped = f.read()
        assert shipped == text.encode("utf-8"), \
            "shipped leaf diff != recomputed leaf diff"
        assert "\tUNCOVERED\t" not in text
        assert "\tUNCLASSIFIED\t" not in text
        diff = schema_leaf_diff(checker, checker_path)
        assert diff["uncovered"] == [] and \
            diff["checker_only_unclassified"] == []
        # ast-in source really enumerated (not silently dropped):
        assert "ast-in" in diff["checker_field_sources"]["material_guid"]
        assert "ast-in" in \
            diff["checker_field_sources"]["assignment_sha256"]
    probe("leaf-diff-txt-reconcile", p_leaf_diff_txt)
    # id3674-2 dedicated binding probes: each tamper side separately.
    def p_binding_both_agree():
        _, binding = parse_package_bytes(good_bytes)
        canonical = json.dumps(good, sort_keys=True,
                               separators=(",", ":"),
                               ensure_ascii=False).encode("utf-8")
        assert verify_binding(binding, good_bytes) is True
        assert verify_binding(binding, good_bytes, canonical) is True
    probe("binding-both-sides-agree-pass", p_binding_both_agree)
    def p_binding_tampered_canonical_bytes():
        _, binding = parse_package_bytes(good_bytes)
        canonical = json.dumps(good, sort_keys=True,
                               separators=(",", ":"),
                               ensure_ascii=False).encode("utf-8")
        tampered = canonical.replace(b'"run1"', b'"run2"', 1)
        assert tampered != canonical
        try:
            verify_binding(binding, good_bytes, tampered)
        except AdapterReject as e:
            assert "BINDING" in str(e)
        else:
            raise AssertionError("tampered canonical bytes accepted")
    probe("binding-tampered-canonical-bytes-reject",
          p_binding_tampered_canonical_bytes)
    def p_binding_tampered_canonical_hash():
        _, binding = parse_package_bytes(good_bytes)
        bad = dict(binding, input_canonical_sha256="0" * 64)
        try:
            verify_binding(bad, good_bytes)
        except AdapterReject as e:
            assert "BINDING" in str(e)
        else:
            raise AssertionError("tampered canonical hash accepted")
    probe("binding-tampered-canonical-hash-reject",
          p_binding_tampered_canonical_hash)

    # id3681-3 combined tamper: canonical tampered AND binding hash
    # replaced with tampered hash, raw untouched -> must reject.
    def p_binding_combined_tamper():
        _, binding = parse_package_bytes(good_bytes)
        canonical = json.dumps(good, sort_keys=True,
                               separators=(",", ":"),
                               ensure_ascii=False).encode("utf-8")
        tampered = canonical.replace(b'"run1"', b'"run2"', 1)
        bad = dict(binding,
                   input_canonical_sha256=hashlib.sha256(tampered).hexdigest(),
                   input_canonical_bytes=len(tampered))
        for args in ((bad, good_bytes), (bad, good_bytes, tampered)):
            try:
                verify_binding(*args)
            except AdapterReject as e:
                assert "BINDING" in str(e)
            else:
                raise AssertionError("combined tamper accepted")
        # strict reparse rejects duplicate keys in raw
        dup = b'{"a":1,"a":2}'
        bad2 = {"input_raw_sha256": hashlib.sha256(dup).hexdigest(),
                "input_canonical_sha256": "0" * 64}
        try:
            verify_binding(bad2, dup)
        except AdapterReject as e:
            assert "BINDING" in str(e)
        else:
            raise AssertionError("duplicate-key raw accepted")
    probe("binding-combined-tamper-reject", p_binding_combined_tamper)
    # id3681-4 G17 roundtrip anchors (red id3677) + forged value.
    def p_g17():
        assert g17_float32_roundtrip("0.10000000149011612")
        assert g17_float32_roundtrip("0.3333333432674408")
        assert not g17_float32_roundtrip("0.10000000000000001")
        assert not g17_float32_roundtrip("0.1")
        assert not g17_float32_roundtrip(0.1)
    probe("g17-float32-roundtrip", p_g17)
    # id3688-3i: forged G17 blocked on the REAL parse path, not only
    # by calling the helper; provenance grid likewise.
    probe("quant-forged-g17-real-path-reject", lambda: expect_reject(
        mutated(lambda d: (d.update(
            geometry_samples=["0.10000000000000001"]),
            d["meta"].update(
                quant_float32_provenance=
                "unity-float32-field-read-g17"))), "QUANT_G17"))
    probe("quant-forged-vector-float-real-path-reject",
          lambda: expect_reject(mutated(lambda d: (d.update(
              geometry_vectors=[{"quat": [0.1, 0, 0, 1]}]),
              d["meta"].update(
                  quant_float32_provenance=
                  "unity-float32-field-read-g17"))), "QUANT_G17"))
    probe("quant-valid-g17-missing-provenance-reject",
          lambda: expect_reject(mutated(lambda d: d.update(
              geometry_samples=["0.10000000149011612"])),
              "QUANT_PROVENANCE"))
    probe("quant-valid-g17-unbound-exporter-reject",
          lambda: expect_reject(mutated(lambda d: (d.update(
              geometry_samples=["0.10000000149011612"]),
              d["meta"].update(
                  quant_float32_provenance=
                  "unity-float32-field-read-g17"))),
              "QUANT_PROVENANCE"))
    # id3693-1 gate self-protection: direct import calls bypassing
    # _precheck_types must reject cleanly (AdapterReject), never
    # TypeError/unhashable, and bool leaves must not slip through.
    def p_quant_gate_direct():
        base = {"geometry_samples": ["0.10000000149011612"],
                "meta": {"quant_float32_provenance":
                         "unity-float32-field-read-g17",
                         "exporter_version": "x"}}
        import copy
        cases = []
        d = copy.deepcopy(base); d["meta"]["quant_float32_provenance"] = ["x"]
        cases.append((d, "QUANT_PROVENANCE"))
        d = copy.deepcopy(base); d["meta"]["quant_float32_provenance"] = {"x": 1}
        cases.append((d, "QUANT_PROVENANCE"))
        d = copy.deepcopy(base); d["meta"]["exporter_version"] = ["x"]
        cases.append((d, "QUANT_PROVENANCE"))
        d = copy.deepcopy(base); d["meta"]["exporter_version"] = {"x": 1}
        cases.append((d, "QUANT_PROVENANCE"))
        cases.append(({"geometry_vectors": [{"quat": [True, 0, 0, 1]}],
                       "meta": dict(base["meta"])}, "QUANT_G17"))
        cases.append(({"geometry_vectors": [{"normals": [[0, False, 0]]}],
                       "meta": dict(base["meta"])}, "QUANT_G17"))
        cases.append(({"geometry_samples": [True],
                       "meta": dict(base["meta"])}, "QUANT_G17"))
        for pkg, code in cases:
            try:
                verify_quantization_inputs(pkg)
            except AdapterReject as e:
                assert code in str(e), (code, e)
            except Exception as e:
                raise AssertionError(
                    f"gate leaked {type(e).__name__}: {e}")
            else:
                raise AssertionError(f"gate accepted {pkg!r}")
        # empty geometry: no gate, quantization not judged (id3693-3)
        assert verify_quantization_inputs({}) is True
        assert verify_quantization_inputs(
            {"geometry_samples": [], "geometry_vectors": []}) is True
    probe("quant-gate-direct-import-self-protection", p_quant_gate_direct)
    # id3693-2 kind completeness: no adapter-only column renders ?
    def p_adapter_kind_complete():
        diff = schema_leaf_diff(checker, checker_path)
        kinds = {pth: _adapter_kind(pth)
                 for pth in diff["adapter_only_typed"]}
        assert len(kinds) == 46, len(kinds)
        assert "?" not in kinds.values(), kinds
    probe("adapter-only-kind-complete", p_adapter_kind_complete)
    # id3681-2 AST census completeness.
    def p_ast_census():
        diff = schema_leaf_diff(checker, checker_path)
        c = diff["ast_form_census"]
        assert c["getattr"] == 0 and c["dict_unpack"] == 0 \
            and c["call_unpack"] == 0, c
        assert c["items"] == 13 and c["setdefault"] == 6, c
        assert diff["dynamic_unclassified"] == [], \
            diff["dynamic_unclassified"]
        assert len(diff["dynamic_audit"]) >= 19
    probe("ast-form-census-complete", p_ast_census)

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
    # missing per type class (id3666-1c): absent is never filled; the
    # frozen checker judges each class with its own code.
    def p_missing_classes():
        cases = [
            ("bool", lambda d: d["meta"].pop("entry_route_verified"),
             "ENTRY_ROUTE", lambda pkg: "entry_route_verified" not in pkg["meta"]),
            ("int_map", lambda d: d["meta"].pop("freeze_anchor_ids"),
             "N54", lambda pkg: "freeze_anchor_ids" not in pkg["meta"]),
            ("str", lambda d: d["meta"].pop("run_id"),
             "N64", lambda pkg: "run_id" not in pkg["meta"]),
            ("int", lambda d: d["bake"].pop("seed"),
             "N56", lambda pkg: "seed" not in pkg["bake"]),
            ("str_list", lambda d: d["bake"].pop("condition_domain"),
             "BAKE_COND", lambda pkg: "condition_domain" not in pkg["bake"]),
        ]
        for cls, fn, code, absent in cases:
            pkg, _ = parse_package_bytes(mutated(fn))
            assert absent(pkg), f"{cls} missing was filled"
            r = checker.validate(pkg)
            codes = {c for c, _, _ in r["schema_issues"] + r["entry_issues"]}
            assert code in codes, f"{cls} missing: {code} not in {codes}"
    probe("missing-classes-not-filled-checker-judges", p_missing_classes)
    # migration new_census material_property_hash is a consumed leaf:
    # typed, not unknown-field rejected (id3666-1b/e).
    probe("migration-new-census-material-property-typed",
          lambda: expect_reject(mutated(lambda d: d.update(migration={
              "old_assignment": d["assignment"],
              "new_census": [dict(r, material_property_hash=7)
                             for r in d["census"]]})), "TYPE_PRECHECK"))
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
