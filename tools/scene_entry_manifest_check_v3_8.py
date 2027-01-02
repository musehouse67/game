#!/usr/bin/env python3
"""Scene-entry manifest schema v3.8 checker (fat monkey id3572 fold: id3565/id3546 three fixes + declared + fat dog id3570 four-grid holes + per-fixture pair account, schema sec.16-17) (Piggy draft, synthetic selftest).

Verdicts: pass / fail / inconclusive per tier (schema_consistent, entry_ready).
Exit codes: 0 pass, 2 fail, 3 inconclusive. Synthetic pass proves declaration
consistency vs frozen package only; does not release gate or upgrade V7-V9.
"""
import copy, hashlib, json, math, re, sys
from decimal import Decimal, ROUND_HALF_EVEN

EXEMPT_REASONS = {"vertex_color_keep", "non_building", "proxy_only", "all_one_deferred"}
UV_REASONS = {"vertex_color_no_uv", "triplanar_no_uv", "exempt_no_change"}
DENSITY_REASONS = {"vertex_color_na", "secondary_downgrade_declared"}
CLASSES = {"primary", "secondary", "vertex_color"}
GUID_RE = re.compile(r"^[0-9a-f]{32}$")
EXPORTER_RE = re.compile(r"^[a-z0-9_-]+@\d+\.\d+\.\d+$")
EXPECTED_ALL_ONE = 19
EXIT = {"pass": 0, "fail": 2, "inconclusive": 3}


def key(r):
    # v3.5 sec13.4 (fat dog id3525-4): primary key first segment = mesh GUID;
    # mesh_path is the scene hierarchy path (NOT an asset path), kept in the key
    # as a human-readable attribute segment so a rename/reparent is never
    # auto-matched back by GUID alone (red id3526-6: KEYSET_MISMATCH fail in
    # one package; cross-bake path change = migration inconclusive, sec13.1).
    # instance_id remains an attribute within one frozen bake only.
    return (r["mesh_guid"], r["mesh_path"], tuple(r["sibling_chain"]), r["slot_index"])


def locator_preimage(r):
    return json.dumps([r["mesh_guid"], r["mesh_path"], list(r["sibling_chain"]), r["slot_index"]],
                      separators=(",", ":"), ensure_ascii=False)


def locator_hash(r):
    return hashlib.sha256(locator_preimage(r).encode("utf-8")).hexdigest()


def _safe_key(r):
    """Locator key or None for a malformed row (missing fields, non-iterable
    sibling_chain, unhashable segments). Malformed rows get a verdict from the
    caller, never a KeyError/TypeError crash (id3570 global rule)."""
    try:
        k = key(r)
        hash(k)
        return k
    except Exception:
        return None


def _is_int(v):
    return isinstance(v, int) and not isinstance(v, bool)


def assignment_row_hash(manifest_row, assignment_row):
    # v3.5 sec13.5: rollback_ref binds locator + old/new material GUID + property hash.
    canon = json.dumps([locator_hash(manifest_row), manifest_row.get("old_material_guid"),
                        assignment_row.get("expected_new_guid"),
                        assignment_row.get("expected_material_property_hash")],
                       separators=(",", ":"), ensure_ascii=False)
    return hashlib.sha256(canon.encode("utf-8")).hexdigest()


def assignment_package_hash(assignment_rows):
    # v3.5 sec13.7 (red id3526-2): whole-assignment hash entering the identity anchor.
    rows = sorted((json.dumps(r, sort_keys=True, separators=(",", ":"), ensure_ascii=False, default=str)
                   for r in assignment_rows))
    return hashlib.sha256(json.dumps(rows, separators=(",", ":")).encode()).hexdigest()


VOLATILE_CENSUS_FIELDS = {"instance_id", "export_timestamp", "file_mtime"}


def _stable_canon(v):
    # v3.8 sec17 (fat dog id3570 grid1d): census rows are FLAT with a closed
    # field-type set; type-tagged encoding so 1 / "1" / True never collide
    # (default=str ambiguity removed). Nested dict / float / other = invalid.
    if v is None: return ["null"]
    if isinstance(v, bool): return ["bool", v]
    if isinstance(v, int): return ["int", v]
    if isinstance(v, str): return ["str", v]
    if isinstance(v, list) and all(isinstance(x, (str, int)) and not isinstance(x, bool) for x in v):
        return ["list", [_stable_canon(x) for x in v]]
    raise ValueError(f"stable-hash field type not in closed set: {type(v).__name__}")


def census_stable_hash(census_rows):
    # v3.5 sec13.1 + v3.8 sec17: canonical census hash excluding volatile
    # TOP-LEVEL fields only (rows are flat, see _stable_canon); distinct from
    # the census file hash, which covers raw bytes incl. volatile fields.
    rows = []
    for r in census_rows:
        if not isinstance(r, dict):
            raise ValueError("census row not a flat dict")
        rows.append({k: _stable_canon(v) for k, v in r.items()
                     if k not in VOLATILE_CENSUS_FIELDS})
    rows.sort(key=lambda r: json.dumps(r, sort_keys=True, ensure_ascii=False))
    return hashlib.sha256(json.dumps(rows, sort_keys=True, separators=(",", ":"),
                                     ensure_ascii=False).encode()).hexdigest()


def census_file_hash(raw_bytes):
    return hashlib.sha256(raw_bytes).hexdigest()


def input_manifest_hash(input_assets, project_version, package_versions):
    # v3.5 sec13.3 + v3.8 sec17 (fat dog id3570 grid3b): each asset MUST be a
    # [path, GUID(32hex), content_sha256(64hex)] list; a dict asset used to
    # degrade to list(dict)=keys and drop all values (false closure).
    assets = []
    for a in input_assets:
        if not isinstance(a, (list, tuple)) or len(a) != 3 or \
                not all(isinstance(x, str) and x for x in a) or \
                not GUID_RE.match(a[1]) or not re.fullmatch(r"[0-9a-f]{64}", a[2]):
            raise ValueError(f"input asset shape invalid (want [path,GUID,sha256]): {a!r}")
        assets.append(list(a))
    canon = {"assets": sorted(assets),
             "project_version": project_version,
             "package_versions": package_versions}
    return hashlib.sha256(json.dumps(canon, sort_keys=True, separators=(",", ":"),
                                     ensure_ascii=False).encode()).hexdigest()


def migration_check(old_assignment, new_census):
    """v3.5 sec13.1: old frozen assignment vs new census, per locator.
    Returns (verdict, issues) SEPARATE from the single-package verdict.
    Any mismatch = inconclusive (refreeze), never auto-matched by GUID/path alone."""
    issues = []
    new_by_key = {}
    for r in new_census or []:
        k = _safe_key(r)
        if k is None:  # malformed locator row: verdict, never crash (grid1/global)
            issues.append(("MIGRATION_KEYSET", "inconclusive",
                           "malformed locator row in new census (missing/unhashable key fields)"))
        elif k in new_by_key:  # v3.8 sec17 grid1a: duplicate locator must not be overwritten away
            issues.append(("MIGRATION_KEYSET", "inconclusive",
                           f"duplicate locator in new census {k}: earlier row would be unchecked"))
        else:
            new_by_key[k] = r
    old_keys = set()
    for a in old_assignment or []:
        k = _safe_key(a)
        if k is None:
            issues.append(("MIGRATION_KEYSET", "inconclusive",
                           "malformed locator row in old assignment (missing/unhashable key fields)"))
            continue
        if k in old_keys:
            issues.append(("MIGRATION_KEYSET", "inconclusive",
                           f"duplicate locator in old assignment {k}"))
        old_keys.add(k)
        c = new_by_key.get(k)
        if c is None:
            # same mesh GUID under a different hierarchy path = path change:
            # whole-package inconclusive refreeze, GUID equality does NOT auto-match.
            if any(isinstance(r, dict) and r.get("mesh_guid") == a.get("mesh_guid")
                   and r.get("slot_index") == a.get("slot_index")
                   for r in new_census or []):
                issues.append(("MIGRATION_PATH", "inconclusive",
                               f"mesh_path changed for mesh_guid {a['mesh_guid']}: refreeze, no GUID auto-match"))
            else:
                issues.append(("MIGRATION_KEYSET", "inconclusive", f"locator missing in new census {k}"))
            continue
        # v3.8 sec17 grid1b: missing fields are inconclusive, never "equal"
        # (None==None / absent material used to pass).
        if not a.get("expected_geometry_hash") or not c.get("geometry_hash"):
            issues.append(("MIGRATION_GEOMETRY", "inconclusive",
                           f"geometry_hash missing on assignment or new census at {k}"))
        elif a["expected_geometry_hash"] != c["geometry_hash"]:
            issues.append(("MIGRATION_GEOMETRY", "inconclusive",
                           f"geometry_hash changed across bake at {k}: refreeze"))
        # material_guid empty = missing (never legitimate). Property hash ""
        # is legitimate only on exempt rows (retained material, no assignment
        # target); on replace rows an empty new property hash, or a missing/
        # empty expected_new_guid / expected_material_property_hash, is
        # missing expectation = inconclusive, never a skipped comparison
        # (fat dog id3605-2c, fat monkey id3607-3c: same rule as geometry).
        _disp = a.get("expected_disposition")
        if not c.get("material_guid") or c.get("material_property_hash") is None \
                or _disp not in ("replace", "exempt") \
                or (_disp == "replace" and (not c.get("material_property_hash")
                        or not a.get("expected_new_guid")
                        or not a.get("expected_material_property_hash"))):
            issues.append(("MIGRATION_MATERIAL", "inconclusive",
                           f"material_guid/material_property_hash or replace expectation missing in new census/assignment at {k}"))
        else:
            if a.get("expected_new_guid") and c["material_guid"] != a["expected_new_guid"]:
                issues.append(("MIGRATION_MATERIAL", "inconclusive",
                               f"material GUID differs from frozen assignment at {k}"))
            if a.get("expected_material_property_hash") and \
                    c["material_property_hash"] != a["expected_material_property_hash"]:
                issues.append(("MIGRATION_MATERIAL", "inconclusive",
                               f"material property hash differs from frozen assignment at {k}"))
    # v3.8 sec17 grid1c: new-locator KEYSET issues are never batch-suppressed
    # by an unrelated MIGRATION_PATH; the issue list must be complete.
    for k in sorted(set(new_by_key) - old_keys, key=str):
        issues.append(("MIGRATION_KEYSET", "inconclusive", f"new locator not in frozen assignment {k}"))
    return ("inconclusive" if issues else "pass"), issues


def _canon_num(v):
    # numeric equivalence: 1 / 1.0 / 1e0 / "1.00" -> "1"; -0 -> "0"
    try:
        f = float(v)
    except (TypeError, ValueError):
        return v
    if f == 0:
        return "0"
    return str(int(f)) if f == int(f) else repr(f)


def _canon(v):
    if isinstance(v, dict):
        return {k: _canon(x) for k, x in v.items()}
    if isinstance(v, list):
        return [_canon(x) for x in v]
    if isinstance(v, bool):
        return v
    if isinstance(v, (int, float)) or (isinstance(v, str) and re.fullmatch(r"-?\d+(\.\d+)?([eE][+-]?\d+)?", v or "")):
        return _canon_num(v)
    return v


def guid_norm(g):
    # for equivalence vectors only; checker still rejects non-canonical GUIDs
    return (g or "").strip().strip("{}").replace("-", "").lower()


QUANT_STEP = Decimal("0.0001")  # 1e-4 m (red id3522 suggestion; fat monkey ruling pending = that cell inconclusive)


def quantize_1e4(v):
    """v3.5 sec13.6: round-half-even at 1e-4, exact Decimal on the decimal string
    form; -0 -> 0. Boundary belongs to the even neighbour (0.5->0, 1.5->2, 2.5->2).
    NaN/Inf raise ValueError (hard fail, red id3526-6)."""
    f = float(v)
    if math.isnan(f) or math.isinf(f):
        raise ValueError("NaN/Inf in geometry: fail")
    n = int((Decimal(str(v)) / QUANT_STEP).quantize(Decimal("1"), rounding=ROUND_HALF_EVEN))
    return str(n)  # int -0 is 0


def near_quant_boundary(v, eps=Decimal("0.000000001")):
    """True when v sits within eps of a half-step boundary: a +-eps flip changes
    the quantized cell, so the verdict is inconclusive, not fail (sec13.6)."""
    scaled = Decimal(str(v)) / QUANT_STEP
    frac = abs(scaled - int(scaled.to_integral_value(rounding="ROUND_FLOOR")))
    return abs(frac - Decimal("0.5")) <= eps / QUANT_STEP


def quat_canonical(rotation_quat):
    """v3.8 sec17 grid2b: normalize to unit quat (q and 2q same), sign
    canonical by w (tie x,y,z first non-near-zero positive, so a first
    component crossing zero cannot flip the whole sign). Zero/non-finite
    norm raises ValueError (caller maps to inconclusive/fail, never crash)."""
    quat = [float(x) for x in rotation_quat]
    if len(quat) != 4 or any(math.isnan(x) or math.isinf(x) for x in quat):
        raise ValueError("quat must be 4 finite numbers")
    norm = math.sqrt(sum(x * x for x in quat))
    if norm < 1e-9:
        raise ValueError("quat norm ~0")
    quat = [x / norm for x in quat]
    for x in (quat[3], quat[0], quat[1], quat[2]):
        if abs(x) > 1e-9:
            if x < 0: quat = [-y for y in quat]
            break
    return quat


def near_round_boundary(v, digits=6, eps=1e-9):
    """True when v is within eps of a round(digits) half-step boundary:
    normals/uvs/tangents/quat rounding can flip there (grid2b), so the
    verdict is inconclusive, mirroring near_quant_boundary for pos."""
    scaled = abs(float(v)) * (10 ** digits)
    return abs((scaled - math.floor(scaled)) - 0.5) <= eps * (10 ** digits)


def geometry_preimage(world_pos, rotation_quat, scale, vertices, normals, uvs, material_slots,
                      tangents=None, indices=None, submesh_indices=None):
    # red id3520-3 canonical + v3.5 sec13.2: index topology enters the hash
    # SEGMENTED BY SUBMESH (submesh_indices is a list per submesh; a flat
    # indices list is one segment). [[0,1,2],[3,4,5]] != [[0,1,2,3,4,5]].
    def q(v):
        return quantize_1e4(v)
    quat = quat_canonical(rotation_quat)
    canon = {"pos_1e4": [q(v) for v in world_pos],
             "quat": [_canon_num(round(x, 6)) for x in quat],
             "scale": [_canon_num(x) for x in scale],
             "vertices": [[q(c) for c in v] for v in vertices],
             "normals": [[_canon_num(round(float(c), 6)) for c in n] for n in normals],
             "uvs": [[_canon_num(round(float(c), 6)) for c in u] for u in uvs],
             "tangents": [[_canon_num(round(float(c), 6)) for c in tg] for tg in (tangents or [])],
             # v3.8 sec17 grid2a: absent vs flat-empty vs segmented-empty are
             # three different preimages (empty topology != missing topology).
             "submesh_indices": ({"kind": "segmented",
                                  "segments": [list(s) for s in submesh_indices]}
                                 if submesh_indices is not None else
                                 {"kind": "flat", "indices": list(indices)}
                                 if indices is not None else {"kind": "absent"}),
             "slots": list(material_slots)}
    return json.dumps(canon, sort_keys=True, separators=(",", ":"))


def geometry_hash(world_pos, rotation_quat, scale, vertices, normals, uvs, material_slots,
                  tangents=None, indices=None, submesh_indices=None):
    return hashlib.sha256(geometry_preimage(world_pos, rotation_quat, scale, vertices, normals,
                                            uvs, material_slots, tangents, indices,
                                            submesh_indices).encode()).hexdigest()


def manifest_hash(manifest_rows):
    # red id3520-b: hash object excludes declared_manifest_sha256 (no self-reference)
    rows = [{k: v for k, v in r.items() if k != "declared_manifest_sha256"} for r in manifest_rows]
    return hashlib.sha256(json.dumps(rows, sort_keys=True, separators=(",", ":"),
                                     ensure_ascii=False, default=str).encode()).hexdigest()


def mat_hash(props):
    canon = json.dumps(_canon(props), sort_keys=True, separators=(",", ":"), ensure_ascii=False)
    return hashlib.sha256(canon.encode("utf-8")).hexdigest()


def verdict_of(issues):
    if any(v == "fail" for _, v, _ in issues):
        return "fail"
    if issues:
        return "inconclusive"
    return "pass"


def _validate_impl(pkg):
    """Issues: list of (caught_by, verdict, msg). Returns dict with tiers."""
    S, E = [], []  # schema issues, entry-only issues
    def s(code, verdict, msg): S.append((code, verdict, msg))
    def e(code, msg): E.append((code, "inconclusive", msg))
    meta, man, cen = pkg["meta"], pkg["manifest"], pkg["census"]
    reg_rows, asg_rows, exl_rows = pkg["registry"], pkg["assignment"], pkg["exempt_list"]
    snap = {key(r): r["old_material_guid"] for r in pkg["snapshot_rows"]}

    # --- bake prerequisite (entry cap + schema inconclusive) ---
    bake = pkg.get("bake") or {}
    if not bake.get("baked") or not bake.get("renderer_count"):
        s("N55", "inconclusive", "not baked / 0 renderer / non-serialized baseline")
    else:
        if bake.get("generator_commit") != meta.get("runtime_commit") or \
           not bake.get("params_hash") or bake.get("seed") is None or not bake.get("unity_version"):
            s("N56", "inconclusive", "bake version binding mismatch/incomplete")
        if bake.get("artifact_hash") != bake.get("frozen_artifact_hash"):
            s("N61", "inconclusive", "bake artifact hash != frozen (edited or re-baked)")
        if not bake.get("condition_domain"):
            e("BAKE_COND", "generation condition domain not declared")
        if bake.get("denominator") != "verified_independent":
            e("N57", "bake denominator declared_unverified")
        if not bake.get("reopen_id_stable"):
            e("BAKE_REOPEN", "bake reopen instance_id stability unverified")

    # --- run_id binding across package ---
    for name in ("census", "registry", "assignment", "exempt_list", "manifest", "snapshot", "evidence"):
        rid = pkg.get("run_ids", {}).get(name)
        if rid is not None and rid != meta.get("run_id"):
            s("N44", "fail", f"run_id mismatch in {name}")

    # --- freeze anchors ---
    anchors = meta.get("freeze_anchor_ids") or {}
    declared = meta.get("manifest_declared_roundtable_id")
    if declared is None or any(anchors.get(k) is None or anchors[k] >= declared
                                for k in ("census", "registry", "assignment", "exempt_list")):
        s("N54", "inconclusive", "freeze anchor missing or order inverted")

    # --- frozen hashes ---
    for k, v in pkg["frozen_hashes"].items():
        if meta.get(k) != v:
            s("N29", "inconclusive", f"meta {k} != frozen value")
    if meta.get("snapshot_revision") != meta.get("baseline_scene_revision"):
        s("N29", "inconclusive", "snapshot revision != baseline")
    if meta.get("scene_hash_kind") not in ("file_bytes", "canonical"):
        s("META", "fail", "scene_hash_kind not declared/invalid")
    if not EXPORTER_RE.match(meta.get("exporter_version") or ""):
        s("META", "fail", "exporter_version format invalid")

    # --- census independence ---
    if meta.get("census_independence") != "verified_independent":
        e("N59", "census independence declared_unverified")
    for f in ("census_producer", "census_tool", "census_tool_version",
              "census_count_unit", "baseline_scene_revision", "scene_hash"):
        if not meta.get(f):
            e("CENSUS_META", f"census meta missing {f}")

    # --- reference tables: duplicate keys first ---
    def index(rows, code, kfn=key):
        out = {}
        for r in rows:
            k = kfn(r)
            if k in out:
                s(code, "fail", f"duplicate key {k}")
            out[k] = r
        return out
    cen_by = index(cen, "N39")
    asg_by = index(asg_rows, "N51")
    exl_by = index(exl_rows, "N53")
    reg_by = index(reg_rows, "N52", kfn=lambda r: r["guid"])

    if not man:
        if cen:
            s("N1", "fail", "empty manifest, census non-empty")
        else:
            s("N1", "inconclusive", "empty manifest and census: no denominator")
    if sum(1 for r in cen if r["all_one_flag"] is True) != EXPECTED_ALL_ONE:
        s("N30", "inconclusive", "census all_one count != 19 (total only, not completeness)")

    man_keys = []
    for r in man:
        if not isinstance(r.get("slot_index"), int) or isinstance(r.get("slot_index"), bool):
            s("N37", "fail", "slot_index non-integer")
            continue
        man_keys.append(key(r))
    if len(set(man_keys)) != len(man_keys):
        s("N2", "fail", "duplicate primary key")
    if set(man_keys) != set(cen_by):
        # fat dog id3513-b: real package reports only KEYSET_MISMATCH + diff;
        # N17/N19/N20/N35 are fixture labels only, never caught_by.
        missing=sorted(set(cen_by)-set(man_keys)); extra=sorted(set(man_keys)-set(cen_by))
        if {(k[0], k[1], k[3]) for k in missing} & {(k[0], k[1], k[3]) for k in extra if all(isinstance(x, int) for x in k[2])}:
            s("KEYSET_SHIFT", "inconclusive", f"sibling_chain shift suspected, refreeze whole package, no fuzzy match missing={missing} extra={extra}")
        else:
            s("KEYSET_MISMATCH", "fail", f"keyset missing={missing} extra={extra}")

    # --- assignment self-consistency (freeze-side) ---
    for k, a in asg_by.items():
        c = cen_by.get(k)
        if a["expected_disposition"] == "replace" and c and \
                a.get("expected_new_guid") == c["old_material_guid"]:
            s("N60", "fail", f"assignment replace expected == census old at {k}")
        if a["expected_disposition"] == "exempt" and a.get("expected_new_guid"):
            s("N60", "fail", f"assignment exempt carries expected_new at {k}")

    exempt_keys = set()
    _snapshot_id_reported = False
    for r in man:
        k = key(r) if isinstance(r.get("slot_index"), int) and r.get("mesh_path") and r.get("sibling_chain") is not None else None
        c = cen_by.get(k) if k else None
        if not str(r.get("instance_id") or "").strip():
            s("N38", "fail", "instance_id blank")
        chain = r.get("sibling_chain")
        if not isinstance(chain, list) or not chain or any(not isinstance(x, int) or isinstance(x, bool) or x < 0 for x in chain):
            s("N70", "fail", "sibling_chain must be non-empty list of non-negative ints (index, not name)")
        mp = r.get("mesh_path") or ""
        if not mp or ":" in mp or "//" in mp or mp != mp.strip() or any(not seg for seg in mp.split("/")):
            s("N70", "fail", "mesh_path encoding illegal (empty segment/colon/whitespace)")
        if isinstance(r.get("slot_index"), int):
            if r["slot_index"] < 0:
                s("N36", "fail", "slot_index negative")
            if not isinstance(r.get("slot_count"), int) or r["slot_count"] < 1:
                s("N32", "fail", "slot_count not positive int")
            elif r["slot_index"] >= r["slot_count"]:
                s("N32", "fail", "slot_index >= slot_count")
        if r.get("all_one_flag") not in (True, False):
            s("N48", "fail", "all_one_flag non-boolean")
        if isinstance(r.get("sibling_index"), int) and r["sibling_index"] < 0:
            s("N3", "fail", "sibling_index negative")
        if c is not None:
            for f in ("building", "mesh_path", "sibling_index", "renderer_type", "slot_count"):
                if r.get(f) != c.get(f):
                    s("N21", "fail", f"locator {f} != census at {k}")
            if r.get("all_one_flag") != c.get("all_one_flag"):
                s("N13", "fail", f"all_one per-key mismatch at {k}")
            if r.get("old_material_guid") != c.get("old_material_guid"):
                s("N33", "fail", f"old GUID != census at {k}")
            if r.get("instance_id") != c.get("instance_id"):
                s("N67", "fail", f"instance_id attribute != census (same frozen bake) at {k}")
            if not r.get("geometry_hash") or not c.get("geometry_hash"):
                s("N68", "inconclusive", f"geometry_hash missing at {k}")
            elif r["geometry_hash"] != c["geometry_hash"]:
                s("N68", "fail", f"geometry_hash != census at {k}")
            arow = asg_by.get(k)
            if arow is not None:
                if not arow.get("expected_geometry_hash"):
                    s("N68", "inconclusive", f"assignment expected_geometry_hash missing (three-way) at {k}")
                elif r.get("geometry_hash") != arow["expected_geometry_hash"]:
                    s("N68", "fail", f"geometry_hash != assignment frozen expectation at {k}")
        elif k is not None and man:
            pass  # key-set issue already recorded with direction code
        if not GUID_RE.match(r.get("old_material_guid") or ""):
            s("N15", "fail", "old GUID not canonical 32 hex")
        disp = r.get("disposition")
        if disp not in ("replace", "exempt"):
            s("N47", "fail", f"illegal disposition at {k}")
        if r.get("material_class") not in CLASSES:
            s("N47", "fail", f"illegal material_class at {k}")
        a = asg_by.get(k) if k else None
        if a is None:
            s("N40", "fail", f"assignment missing row at {k}")
        elif a["expected_disposition"] != disp:
            s("N34", "fail", f"disposition != assignment at {k}")
        if disp == "replace":
            if not r.get("new_material_guid"):
                s("N4", "fail", "replace with empty new GUID")
            if r.get("exempt_reason") or r.get("exempt_evidence_ref"):
                s("N7", "fail", "replace with exempt fields")
            if r.get("new_material_guid") and r["new_material_guid"] == r.get("old_material_guid"):
                s("N34" if a and a.get("expected_new_guid") != r["new_material_guid"] else "N60",
                  "fail", "new == old GUID")
            if a and r.get("new_material_guid") != a.get("expected_new_guid"):
                # same-class swap vs plain mismatch share assignment code
                s("N22", "fail", f"new GUID != assignment expected at {k}")
            reg = reg_by.get(r.get("new_material_guid"))
            if r.get("new_material_guid") and reg is None:
                s("N23", "fail", f"new GUID not in registry at {k}")
            elif reg is not None and reg["material_class"] != r.get("material_class"):
                s("N23", "fail", f"registry class mismatch at {k}")
            if a and r.get("material_property_hash") != a.get("expected_material_property_hash"):
                s("N45", "fail", f"material_property_hash mismatch at {k}")
        if disp == "exempt":
            if k: exempt_keys.add(k)
            if r.get("new_material_guid"):
                s("N5", "fail", "exempt with new GUID")
            if not r.get("exempt_reason"):
                s("N6", "fail", "exempt without reason")
            elif r["exempt_reason"] not in EXEMPT_REASONS:
                s("N18", "fail", "invented exempt_reason")
            if not r.get("exempt_evidence_ref"):
                s("N28", "fail", "exempt without evidence_ref")
            elif r["exempt_evidence_ref"] not in pkg.get("reachable_evidence", set()):
                s("N46", "inconclusive", "exempt evidence dangling/unverifiable")
            if r.get("all_one_flag") is True and r.get("exempt_reason") != "all_one_deferred":
                s("N27", "fail", f"all-one exempt without dedicated code at {k}")
        # uv
        if r.get("uv_source") not in ("existing", "new", "none"):
            s("N47", "fail", f"illegal uv_source at {k}")
        if r.get("uv_source") == "none":
            if not r.get("uv_reason"):
                s("N10", "fail", "uv none without reason")
            elif r["uv_reason"] not in UV_REASONS:
                s("N18", "fail", "invented uv_reason")
        else:
            if r.get("uv_reason"):
                s("N10", "fail", "uv_reason filled but source != none")
            if not isinstance(r.get("uv_channel"), int) or isinstance(r.get("uv_channel"), bool) \
                    or r["uv_channel"] < 0:
                s("N49", "fail", f"uv_channel illegal at {k}")
            elif c is not None and (c.get("uv_present") is not True
                                    or r["uv_channel"] != c.get("uv_channel")):
                e("N31", f"uv declared_unverified at {k}")
        # density
        default = {"primary": "512", "secondary": "256", "vertex_color": ""}.get(r.get("material_class"))
        if default is not None and str(r.get("texel_density_target")) != default:
            if not r.get("density_reason"):
                s("N11", "fail", "density off-default without reason")
            elif r["density_reason"] not in DENSITY_REASONS:
                s("N18", "fail", "invented density_reason")
        elif r.get("density_reason"):
            s("N11", "fail", "density_reason filled but target default")
        # rollback (v3.8 sec17 grid4b: missing snapshot_id = verdict, not KeyError;
        # reported once per package, per-row rollback comparison skipped so a
        # missing snapshot_id is not also upgraded to per-row N24 fails)
        if not meta.get("snapshot_id") and not _snapshot_id_reported:
            _snapshot_id_reported = True
            s("SNAPSHOT_ID", "inconclusive", "meta.snapshot_id missing: rollback_ref unverifiable")
        want_rb = f"{meta.get('snapshot_id')}:{locator_hash(r)}"
        if a is not None:
            want_rb = want_rb + ":" + assignment_row_hash(r, a)  # sec13.5 binds assignment
        if not r.get("rollback_ref"):
            s("N14", "fail", "rollback_ref empty")
        elif not meta.get("snapshot_id"):
            pass  # SNAPSHOT_ID inconclusive above; comparison undefined
        elif a is not None and r["rollback_ref"].startswith(f"{meta.get('snapshot_id')}:{locator_hash(r)}:") \
                and r["rollback_ref"] != want_rb:
            s("ROLLBACK_ASSIGN", "fail", f"rollback_ref assignment hash stale at {k}")
        elif a is not None and r["rollback_ref"] != want_rb:
            s("N24", "fail", f"rollback_ref locator mismatch at {k}")
        elif a is None and r["rollback_ref"] != want_rb:
            # grid4b: exact match required; arbitrary suffix after the
            # snapshot:locator prefix used to pass when assignment row absent.
            s("N24", "fail", f"rollback_ref locator mismatch at {k}")
        elif snap.get(k) != r.get("old_material_guid"):
            s("N33", "fail", f"snapshot old GUID mismatch at {k}")
        # source_ref three-state revision
        src = r.get("source_ref") or ""
        if not src:
            s("N16", "fail", "source_ref empty")
        else:
            parts = src.split(":")
            if len(parts) != 5:
                s("N41", "fail", "source_ref segment count != 5")
            else:
                cid, rev, shash, expv, lhash = parts
                if lhash != locator_hash(r):
                    s("N50", "fail", "source_ref key segment points elsewhere")
                if cid != meta["census_id"]:
                    s("N41", "fail", "source_ref census_id mismatch")
                if rev not in pkg.get("known_revisions", {meta["baseline_scene_revision"]}):
                    s("N62", "fail", "source_ref revision unknown/illegal")
                elif rev != meta["baseline_scene_revision"]:
                    s("N26", "inconclusive", "source_ref old revision (stale)")
                elif shash != meta["scene_hash"]:
                    s("N42", "fail", "same revision, scene_hash mismatch")
                if expv != meta["exporter_version"]:
                    s("N43", "fail", "exporter_version mismatch")

    if exempt_keys != set(exl_by):
        s("N27", "fail", "exempt key set != frozen exempt list")
    for k in exempt_keys & set(exl_by):
        row = next(r for r in man if key(r) == k)
        if (row["exempt_reason"], row["exempt_evidence_ref"]) != \
                (exl_by[k]["exempt_reason"], exl_by[k]["evidence_ref"]):
            s("N27", "fail", f"exempt reason/evidence != frozen list at {k}")
    # snapshot hash: frozen identity mismatch = fail, missing = inconclusive
    if pkg.get("snapshot_sha256_actual") is None:
        s("N25", "inconclusive", "snapshot missing")
    elif pkg["snapshot_sha256_actual"] != meta.get("snapshot_sha256"):
        s("N25", "fail", "snapshot hash != meta (frozen identity)")
    # --- hash chain (fat dog id3513-2): freeze post hashes -> meta refs -> declaration manifest hash
    fh=pkg.get("frozen_hashes") or {}
    # v3.8 (red id3546-2): frozen_hashes must CONTAIN assignment_sha256 equal to
    # meta.assignment_sha256; a missing key is a broken chain, not a skipped check.
    if not fh or "assignment_sha256" not in fh or fh.get("assignment_sha256")!=meta.get("assignment_sha256") or not meta.get("manifest_sha256") or meta.get("declared_manifest_sha256")!=meta.get("manifest_sha256") or any(meta.get(k)!=v for k,v in fh.items()):
        s("N63","inconclusive","hash chain broken: freeze hashes/meta refs/declaration manifest hash missing or mismatch")
    # run_id must appear in freeze/declaration anchor, else only self-consistent (declared layer)
    if meta.get("anchor_run_id")!=meta.get("run_id"):
        e("N64","run_id not bound in freeze/declaration anchor (declared only)")
    # declared-layer caps: self-reported fields cannot verify themselves
    for field,ref in (("census_independence","census_independence_verified_ref"),):
        if meta.get(field)=="verified_independent" and not meta.get(ref):
            e("N59","census_independence claimed verified without external verified_ref (declared layer)")
    if bake.get("denominator")=="verified_independent" and not bake.get("denominator_verified_ref"):
        e("N57","bake denominator claimed verified without verified_ref (declared layer)")
    if bake.get("condition_domain") and not bake.get("condition_domain_verified_ref"):
        e("BAKE_COND","generation condition domain declared-only, completeness unverified")
    # bake artifact hash object/normalization (fat dog id3513-4)
    afh=bake.get("artifact_file_hashes")
    if bake.get("baked"):
        if not afh:
            s("N61","inconclusive","bake artifact_file_hashes missing: hash object undefined")
        else:
            canon=json.dumps(sorted(afh),separators=(",",":"),ensure_ascii=False)
            if hashlib.sha256(canon.encode()).hexdigest()!=bake.get("artifact_hash"):
                s("N61","inconclusive","bake artifact_hash != canonical hash of sorted (path,file_sha256) list")
    exc = meta.get("exclusion_counts") or {}
    if meta.get("census_total") is not None:
        if sum(exc.values()) + meta.get("building_count", 0) != meta["census_total"]:
            s("N71", "fail", "exclusion counts + building_count != census_total (denominator)")
    else:
        e("N71", "exclusion counts/census_total not frozen (denominator declared)")
    if not meta.get("entry_route_verified"):
        e("ENTRY_ROUTE", "bake census population != runtime population, entry route unverified")
    if not meta.get("slot_dimension_verified"):
        e("SLOT_DIM", "slot dimension unverified in real scene (all slot_count=1 declared)")
    if meta.get("anchor_package_kind") != meta.get("package_kind"):
        s("N72", "inconclusive", "package_kind not bound in freeze anchor (mode flag)")
    if bake.get("artifact_file_hashes") and not bake.get("artifact_list_reconciled_ref"):
        e("N61", "bake artifact file list completeness declared (not reconciled)")
    # --- v3.5 sec13 additions ---
    # hard fail scan first in reporting: NaN/Inf never swallowed by identity layer
    for v in pkg.get("geometry_samples") or []:
        try:
            f = float(v)
        except (TypeError, ValueError):
            continue
        if math.isnan(f) or math.isinf(f):
            s("GEOM_NAN", "fail", "NaN/Inf in geometry sample (hard fail, identity layer does not swallow)")
        elif near_quant_boundary(v):
            s("GEOM_BOUNDARY", "inconclusive",
              "geometry value within epsilon of 1e-4 quantization boundary: boundary flip = inconclusive, not fail")
    # assignment provenance anchor (red id3526-2): hash + who/when/which census
    anchor = meta.get("assignment_anchor") or {}
    if anchor.get("assignment_sha256") != assignment_package_hash(asg_rows) or \
            anchor.get("assignment_sha256") != meta.get("assignment_sha256"):
        s("ASSIGN_ANCHOR", "inconclusive",
          "assignment hash != anchor or != meta.assignment_sha256 in frozen hash chain (v3.6)")
    _fat = anchor.get("frozen_at_roundtable_id")
    if not (isinstance(anchor.get("frozen_by"), str) and anchor["frozen_by"].strip()) \
            or not (isinstance(_fat, int) and not isinstance(_fat, bool) and _fat > 0) \
            or not anchor.get("census_sha256") or not meta.get("census_sha256") \
            or anchor.get("census_sha256") != meta.get("census_sha256"):
        s("ASSIGN_PROVENANCE", "inconclusive",
          "assignment provenance incomplete (frozen_by/frozen_at/census version)")
    # denominator anchor v3.6 (red id3537-1): counts and exclusion key set are
    # RECOMPUTED FROM ROWS (census category + exclusion_rows), never trusted
    # from meta; missing rows/anchor = inconclusive, not silently skipped.
    excl_rows = pkg.get("exclusion_rows")
    if excl_rows is None or not meta.get("exclusion_keys_sha256"):
        s("DENOM_EXCL_SET", "inconclusive", "exclusion_rows or exclusion_keys_sha256 anchor missing")
        if meta.get("frozen_category_counts") is None:
            s("DENOM_CATEGORY", "inconclusive",
              "frozen_category_counts anchor missing: category denominator unverifiable")
    else:
        excl_keys = sorted(locator_preimage(r) for r in excl_rows)
        excl_hash = hashlib.sha256(json.dumps(excl_keys, separators=(",", ":"),
                                              ensure_ascii=False).encode()).hexdigest()
        if excl_hash != meta["exclusion_keys_sha256"]:
            s("DENOM_EXCL_SET", "fail", "exclusion locator key set (from rows) != frozen anchor hash")
        if meta.get("frozen_category_counts") is None:
            # v3.8 (red id3546-1): missing frozen counts = missing anchor,
            # inconclusive (identity layer, like DENOM_EXCL_SET), never skipped.
            s("DENOM_CATEGORY", "inconclusive",
              "frozen_category_counts anchor missing: category denominator unverifiable")
        else:
            recomputed = {}
            for r in cen:
                recomputed[r.get("category")] = recomputed.get(r.get("category"), 0) + 1
            for r in excl_rows:
                recomputed[r.get("category")] = recomputed.get(r.get("category"), 0) + 1
            if recomputed != meta["frozen_category_counts"]:
                s("DENOM_CATEGORY", "fail",
                  f"category counts recomputed from rows {recomputed} != frozen (equal-total swap caught)")
    # input closure (fat dog id3525-3)
    assets = pkg.get("input_assets")
    if not assets:
        e("INPUT_CLOSURE", "input asset manifest missing: declared cap, entry inconclusive")
    else:
        if meta.get("declared_input_count") is None or len(assets) < meta["declared_input_count"]:
            e("INPUT_CLOSURE", "input asset manifest entries missing vs declared count (or count undeclared): declared cap")
        # grid3c: hash/count self-consistency cannot prove completeness
        # (.meta batch omission + count/hash omission is invisible in-package);
        # without an external reconciliation ref this cell caps entry.
        if not meta.get("input_closure_verified_ref"):
            e("INPUT_CLOSURE", "input closure completeness declared-only (no external reconciliation ref): entry cap, sec13.3")
        try:
            _imh = input_manifest_hash(assets, meta.get("project_version"), meta.get("package_versions"))
        except (ValueError, TypeError):
            _imh = None
            s("INPUT_HASH", "inconclusive", "input asset shape invalid (want [path,GUID,sha256] lists, grid3b)")
        if _imh is not None and _imh != meta.get("input_manifest_sha256"):
            s("INPUT_HASH", "inconclusive", "input asset manifest hash != frozen (path/GUID/content/.meta/versions)")
    if not meta.get("import_settings_hash") or not meta.get("frozen_import_settings_hash") \
            or meta.get("import_settings_hash") != meta.get("frozen_import_settings_hash"):
        s("INPUT_IMPORT", "inconclusive",
          ".meta import settings changed: geometry_hash may change, whole package inconclusive refreeze")
    # submesh dimension (fat dog id3525-2): every submesh needs its own slot
    for r in man:
        _k = _safe_key(r)  # malformed locator: verdict elsewhere, never crash here (id3605-2a)
        c = cen_by.get(_k) if _k is not None and isinstance(r.get("slot_index"), int) else None
        # grid2c: non-int submesh_count (str/bool/float) = inconclusive, never TypeError
        for _src in (r, c or {}):
            _sc = _src.get("submesh_count")
            if _sc is not None and (not isinstance(_sc, int) or isinstance(_sc, bool) or _sc < 0):
                s("SUBMESH_SLOT", "inconclusive", f"submesh_count non-integer at {_k}")
        # census submesh_count absent/None is missing, not borrowed from the
        # manifest row (fat dog id3605-2b); manifest absence is checked below.
        if c is not None and c.get("submesh_count") is None:
            s("SUBMESH_SLOT", "inconclusive", f"census submesh_count missing at {_k}")
        sc = c.get("submesh_count") if c is not None else r.get("submesh_count")
        if isinstance(sc, int) and not isinstance(sc, bool) and isinstance(r.get("slot_count"), int) and sc > r["slot_count"]:
            s("SUBMESH_SLOT", "fail", f"submesh_count {sc} > slot_count {r['slot_count']} at {_k}")
        # mismatch fail only when both sides are valid ints; a non-int on
        # either side already emitted inconclusive above and must not be
        # upgraded to fail by the != comparison (grid2c, sec17-2).
        if c is not None and _is_int(r.get("submesh_count")) and _is_int(c.get("submesh_count")) \
                and r["submesh_count"] != c["submesh_count"]:
            s("SUBMESH_SLOT", "fail", f"submesh_count != census at {_safe_key(r)}")
    # material variant swap between locators (fat dog id3525-5)
    expected_pairs = {}  # grid4c: pair -> SET of owners (shared pair is legal,
    for k2, a2 in asg_by.items():  # overwriting used to false-flag co-owners)
        if a2.get("expected_new_guid"):
            expected_pairs.setdefault(
                (a2["expected_new_guid"], a2.get("expected_material_property_hash")), set()).add(k2)
    for r in man:
        # grid4c: non-replace rows carrying another locator's pair also checked
        if r.get("disposition") == "replace" or r.get("new_material_guid"):
            pair = (r.get("new_material_guid"), r.get("material_property_hash"))
            owners = expected_pairs.get(pair)
            _rk = _safe_key(r)  # unhashable/malformed locator must not crash (id3605-2a)
            if owners and _rk is not None and _rk not in owners:
                s("ASSIGN_SWAP", "fail", f"material GUID+property pair belongs to locator(s) {sorted(owners, key=str)}, found at {_rk}")
    # entry evidence
    ev = pkg.get("evidence") or {}
    drill=ev.get("restore_drill")
    if not drill:
        e("N58", "restore drill evidence missing")
    elif isinstance(drill,dict):
        if drill.get("synthetic") or drill.get("baseline_hash") not in (meta.get("scene_hash"),meta.get("snapshot_sha256")):
            e("N65","restore drill not bound to baseline hash or synthetic drill")
    else:
        e("N65","restore drill evidence unbound (bool only, no baseline hash)")
    for name in ("compile", "fps", "visual"):
        if not ev.get(name):
            e("EVIDENCE", f"package evidence missing: {name}")
    texel = pkg.get("texel")
    if texel is None:
        e("TEXEL", "texel cross-check not provided")
    else:
        for r in man:
            _tk = _safe_key(r)
            if _tk is None or str(texel.get(_tk, "")) != str(r.get("texel_density_target")):
                e("TEXEL", f"texel mismatch at {_tk}")

    # v3.8 sec17 grid1d/2b: stable-hash closed types + geometry vector checks
    try:
        census_stable_hash(cen)
    except (ValueError, TypeError, AttributeError):
        s("STABLE_HASH", "inconclusive", "census row field type outside closed flat set (stable hash undefined)")
    for _gv in pkg.get("geometry_vectors") or []:
        try:
            quat_canonical(_gv.get("quat"))
        except (ValueError, TypeError, AttributeError):
            s("GEOM_QUAT", "inconclusive", "geometry vector quat norm invalid/zero/non-finite")
            continue
        _vals = list(_gv.get("quat") or [])
        for _f in ("normals", "uvs", "tangents"):
            for _vec in _gv.get(_f) or []:
                _vals += list(_vec)
        if any(isinstance(_x, (int, float)) and near_round_boundary(_x) for _x in _vals):
            s("GEOM_BOUNDARY", "inconclusive",
              "geometry vector component within eps of round(6) boundary: flip = inconclusive")
    # v3.7 declared propagation (fat monkey id3545-6) + v3.8 absence semantics
    # (fat monkey id3565-2, schema sec.16): an absent/unused optional input does
    # NOT cap the package; a present-but-unclosed claim does. Assignment is a
    # mandatory package component, so assignment present + freeze ref absent is
    # present-but-unclosed and still caps. geometry_samples absent/empty is
    # unused and does not cap; samples present + no bound ref caps.
    # Overall precedence is fail > inconclusive > pass (sec.16).
    if asg_rows and not meta.get("assignment_external_freeze_ref"):
        e("ASSIGN_FREEZE_DECLARED", "assignment present but external freeze timing declared-only (checker verifies in-package consistency only)")
    if pkg.get("geometry_samples") and not meta.get("geometry_samples_bound_ref"):
        e("GEOM_SAMPLES_DECLARED", "geometry_samples present but not bound to census rows (sec13.12 declared cap)")
    synthetic = bool(pkg.get("synthetic") or meta.get("package_kind")=="synthetic")
    if synthetic:
        E.append(("SYNTHETIC","inconclusive","synthetic package: entry_ready forced inconclusive/false"))
    # v3.8.1 census completeness threshold (fat dog id3619-2, fat monkey
    # id3620-2): present-only GUID scanning is only for a pre-bake census
    # that has not claimed completeness. Once the package claims
    # census_complete or baked, every census row must carry material_guid;
    # absence is inconclusive (missing evidence), never a silent pass.
    # Present-but-empty/non-string stays GUID_FORMAT fail in the scan below.
    # Non-bool claim values (1, "true", null, ...) are a broken claim
    # shape, not an unclaimed pre-bake census: fail closed inconclusive
    # instead of silently downgrading to present-only via the `is True`
    # guard (fat dog id3630-3, id3636-3). Unclaimed means the field is
    # absent; a present null is a bad shape, not a second unclaimed form.
    for _claim, _box, _key in (("meta.census_complete", meta, "census_complete"),
                               ("bake.baked", bake, "baked")):
        _val = _box.get(_key)
        if _key in _box and not isinstance(_val, bool):
            s("CENSUS_MATERIAL", "inconclusive",
              f"{_claim} non-bool claim value {_val!r}: completeness claim shape invalid, not downgraded to present-only")
    if meta.get("census_complete") is True or bake.get("baked") is True:
        for r in cen:
            if isinstance(r, dict) and "material_guid" not in r:
                s("CENSUS_MATERIAL", "inconclusive",
                  f"census_complete/baked claimed but census material_guid absent at {r.get('mesh_path')}")
    # hard fail: non-canonical GUIDs (mesh/material) never swallowed by identity layer.
    # v3.8 (red id3546-4): scan also covers registry[].guid,
    # snapshot_rows[].mesh_guid/old_material_guid and exclusion_rows[].mesh_guid
    # (v3.7 scanned exempt_list only; exclusion_rows was NOT scanned despite the
    # similar variable name). Geometry slots ARE material GUIDs (schema sec.12
    # "material slot GUIDs in slot order", sec.16 ruling): when the package
    # supplies them as geometry_slots (flat list of material GUID strings in
    # exporter slot order) they are scanned here; absent = unused, no cap
    # (id3565-2). geometry_preimage() itself stays a pure canonical hash
    # function (its unit vectors use placeholder slot strings, not package GUIDs).
    for rows_, fields in ((man, ("mesh_guid", "old_material_guid", "new_material_guid")),
                          (cen, ("mesh_guid", "old_material_guid", "material_guid")),
                          (asg_rows, ("mesh_guid", "expected_new_guid")),
                          (exl_rows, ("mesh_guid",)),
                          (reg_rows, ("guid",)),
                          (pkg.get("snapshot_rows") or [], ("mesh_guid", "old_material_guid")),
                          (pkg.get("exclusion_rows") or [], ("mesh_guid",))):
        for r in rows_:
            for f in fields:
                if f not in r:
                    continue  # absent optional field (e.g. census material_guid pre-bake)
                _v = r[f]
                if _v == "" and f in ("new_material_guid", "expected_new_guid"):
                    continue  # exempt rows legitimately carry no target GUID
                # non-string truthy values used to TypeError here (id3605-2a);
                # present-but-empty required GUIDs are non-canonical, not skipped.
                if not isinstance(_v, str) or not GUID_RE.match(_v):
                    s("GUID_FORMAT", "fail", f"{f} non-canonical (32 hex lowercase) at {r.get('mesh_path') if isinstance(r, dict) else r}")
    for g in pkg.get("geometry_slots") or []:
        if not isinstance(g, str) or not GUID_RE.match(g):
            s("GUID_FORMAT", "fail", "geometry_slots entry non-canonical material GUID (32 hex lowercase)")
    for r in man:
        if r.get("submesh_count") is None:
            s("SUBMESH_SLOT", "inconclusive", "submesh_count missing per row (sec13.2)")
    if not meta.get("quant_nearest_neighbor_verified_ref"):
        e("QUANT_NN", "1e-4 quantization provisional: true census nearest-neighbor distance unverified, quantization cell inconclusive (entry cap)")
    # priority hierarchy (red id3526-6, sec13.8): hard fail (NaN/Inf) >
    # identity-layer inconclusive > per-row fail > per-row inconclusive.
    hard_fail = any(c in ("GEOM_NAN", "GUID_FORMAT") and v == "fail" for c, v, _ in S)
    identity_bad = any(c in ("N29", "N54", "N55", "N56", "N61", "N63", "N72",
                             "KEYSET_SHIFT", "ASSIGN_ANCHOR", "ASSIGN_PROVENANCE",
                             "DENOM_EXCL_SET", "DENOM_CATEGORY", "INPUT_IMPORT", "INPUT_HASH",
                             "SNAPSHOT_ID", "STABLE_HASH", "GEOM_QUAT")
                       and v == "inconclusive" for c, v, _ in S)
    schema_v = "fail" if hard_fail else ("inconclusive" if identity_bad else verdict_of(S))
    entry_v = schema_v if schema_v != "pass" else verdict_of(E)
    # entry issues that are schema-tier inconclusive already in S; N31 etc in E
    mig = pkg.get("migration") or {}
    if mig:
        mig_v, mig_issues = migration_check(mig["old_assignment"], mig["new_census"])
    else:
        mig_v, mig_issues = None, []
    declared_caps = sorted({c for c, _, _ in E})
    overall_v = entry_v  # schema fail/inconclusive already folded into entry_v
    return {"overall_verdict": overall_v, "exit_overall": EXIT[overall_v],
            "declared_cap_codes": declared_caps,
            "migration_verdict": mig_v, "migration_issues": mig_issues,
            "synthetic": synthetic, "entry_ready_bool": (entry_v=="pass" and not synthetic),
            "check_order": ["reference_key_uniqueness","keyset","per_row","package_evidence"],
            "schema_consistent": schema_v, "entry_ready": entry_v,
            "schema_issues": S, "entry_issues": E,
            "exit_schema": EXIT[schema_v], "exit_entry": EXIT[entry_v]}


def validate(pkg):
    """v3.8 sec17 (fat monkey id3572): crash-class inputs (KeyError/TypeError/
    ValueError from malformed package shapes) map to inconclusive verdict,
    never an uncaught exception."""
    try:
        return _validate_impl(pkg)
    except (KeyError, TypeError, ValueError, AttributeError) as _exc:
        _issue = [("MALFORMED_PACKAGE", "inconclusive",
                   f"malformed package shape: {type(_exc).__name__}: {_exc}")]
        return {"overall_verdict": "inconclusive", "exit_overall": 3,
                "declared_cap_codes": ["MALFORMED_PACKAGE"],
                "migration_verdict": None, "migration_issues": [],
                "synthetic": bool(isinstance(pkg, dict) and pkg.get("synthetic")),
                "entry_ready_bool": False,
                "check_order": ["reference_key_uniqueness", "keyset", "per_row", "package_evidence"],
                "schema_consistent": "inconclusive", "entry_ready": "inconclusive",
                "schema_issues": _issue, "entry_issues": [],
                "exit_schema": 3, "exit_entry": 3}


def synthetic_package():
    census, manifest, assignment, exempt = [], [], [], []
    props = {"_Color": ["1", "1", "1", "1"], "_Exposure": "0.705"}
    registry = [{"guid": "a" * 32, "material_class": "primary", "asset_path": "m/a"},
                {"guid": "b" * 32, "material_class": "secondary", "asset_path": "m/b"}]
    rows = [(f"inst-allone-{i}", 0, 1, True) for i in range(19)]
    rows += [("inst-multi", 0, 2, False), ("inst-multi", 1, 2, False),
             ("inst-sec", 0, 1, False), ("inst-vc", 0, 1, False)]
    for idx, (inst, slot, slots, allone) in enumerate(rows):
        old = f"{idx:032x}"
        mh = mat_hash(dict(props, _LocatorVariant=str(idx)))  # per-locator property hash (sec13.5)
        base = dict(instance_id=inst, slot_index=slot, slot_count=slots, building="b1",
                    mesh_guid=f"{idx + 1000:032x}", submesh_count=slots,
                    mesh_path=f"b1/m{idx}", sibling_index=idx, sibling_chain=[0, idx],
                    geometry_hash=hashlib.sha256(f"geom{idx}".encode()).hexdigest(),
                    renderer_type="MeshRenderer", category="building",
                    old_material_guid=old, material_guid=old,
                    all_one_flag=allone, uv_present=True, uv_channel=0)
        census.append(dict(base))
        m = dict(base, uv_source="existing", uv_reason="", uv_channel=0,
                 rollback_ref=f"snap1:{locator_hash(base)}",
                 source_ref=f"census1:rev-base:scenehash1:scene-exporter@1.0.0:{locator_hash(base)}",
                 material_property_hash=mh)
        if inst == "inst-allone-18":
            m.update(disposition="exempt", new_material_guid="", exempt_reason="all_one_deferred",
                     exempt_evidence_ref="roundtable:id3498", material_class="primary",
                     texel_density_target="512", density_reason="")
            assignment.append(dict(instance_id=inst, mesh_guid=base["mesh_guid"], mesh_path=base["mesh_path"], sibling_chain=base["sibling_chain"], slot_index=slot,
                                   expected_disposition="exempt", expected_new_guid="",
                                   expected_material_property_hash=""))
            exempt.append(dict(instance_id=inst, mesh_guid=base["mesh_guid"], mesh_path=base["mesh_path"], sibling_chain=base["sibling_chain"], slot_index=slot,
                               exempt_reason="all_one_deferred", evidence_ref="roundtable:id3498"))
        elif inst == "inst-vc":
            m.update(disposition="exempt", new_material_guid="", exempt_reason="vertex_color_keep",
                     exempt_evidence_ref="spec:v2.3", material_class="vertex_color",
                     texel_density_target="", density_reason="", uv_source="none",
                     uv_reason="vertex_color_no_uv", uv_channel=None)
            assignment.append(dict(instance_id=inst, mesh_guid=base["mesh_guid"], mesh_path=base["mesh_path"], sibling_chain=base["sibling_chain"], slot_index=slot,
                                   expected_disposition="exempt", expected_new_guid="",
                                   expected_material_property_hash=""))
            exempt.append(dict(instance_id=inst, mesh_guid=base["mesh_guid"], mesh_path=base["mesh_path"], sibling_chain=base["sibling_chain"], slot_index=slot,
                               exempt_reason="vertex_color_keep", evidence_ref="spec:v2.3"))
        elif inst == "inst-sec":
            m.update(disposition="replace", new_material_guid="b" * 32, exempt_reason="",
                     exempt_evidence_ref="", material_class="secondary",
                     texel_density_target="256", density_reason="")
            assignment.append(dict(instance_id=inst, mesh_guid=base["mesh_guid"], mesh_path=base["mesh_path"], sibling_chain=base["sibling_chain"], slot_index=slot,
                                   expected_disposition="replace", expected_new_guid="b" * 32,
                                   expected_material_property_hash=mh))
        else:
            m.update(disposition="replace", new_material_guid="a" * 32, exempt_reason="",
                     exempt_evidence_ref="", material_class="primary",
                     texel_density_target="512", density_reason="")
            assignment.append(dict(instance_id=inst, mesh_guid=base["mesh_guid"], mesh_path=base["mesh_path"], sibling_chain=base["sibling_chain"], slot_index=slot,
                                   expected_disposition="replace", expected_new_guid="a" * 32,
                                   expected_material_property_hash=mh))
        manifest.append(m)
    meta = dict(run_id="run1", baseline_scene_revision="rev-base", snapshot_revision="rev-base",
                snapshot_id="snap1", census_id="census1", scene_hash="scenehash1",
                scene_hash_kind="canonical", exporter_version="scene-exporter@1.0.0",
                runtime_commit="commit1", census_independence="verified_independent",
                census_producer="synthetic", census_tool="scene-exporter",
                census_tool_version="1.0.0", census_count_unit="slot-expanded",
                freeze_anchor_ids={"census": 10, "registry": 11, "assignment": 12, "exempt_list": 13},
                manifest_declared_roundtable_id=20, package_kind="synthetic",
                manifest_sha256="a"*64, declared_manifest_sha256="a"*64, anchor_run_id="run1",
                census_independence_verified_ref="synthetic-ref", anchor_package_kind="synthetic",
                census_total=25, building_count=23, exclusion_counts={"deco": 1, "gameplay": 1},
                category_counts={"building": 23, "deco": 1, "gameplay": 1},
                frozen_category_counts={"building": 23, "deco": 1, "gameplay": 1},
                project_version="6000.7.1f1", package_versions={"com.unity.render-pipelines.universal": "17.0.0"},
                declared_input_count=3, import_settings_hash="imp1", frozen_import_settings_hash="imp1",
                entry_route_verified=True, slot_dimension_verified=True,
                quant_nearest_neighbor_verified_ref="synthetic-ref",
                assignment_external_freeze_ref="synthetic-ref", geometry_samples_bound_ref="synthetic-ref",
                input_closure_verified_ref="synthetic-ref",
                census_sha256="c" * 64, registry_sha256="d" * 64,
                assignment_sha256="e" * 64, exempt_list_sha256="f" * 64,
                snapshot_sha256="0" * 64)
    _pkg = dict(synthetic=True, meta=meta, census=census, registry=registry, assignment=assignment,
                exempt_list=exempt, manifest=manifest,
                snapshot_rows=[dict(instance_id=r["instance_id"], mesh_guid=r["mesh_guid"], mesh_path=r["mesh_path"], sibling_chain=r["sibling_chain"], slot_index=r["slot_index"],
                                    old_material_guid=r["old_material_guid"]) for r in census],
                frozen_hashes={k: meta[k] for k in ("census_sha256", "registry_sha256",
                                                    "assignment_sha256", "exempt_list_sha256")},
                snapshot_sha256_actual="0" * 64,
                run_ids={n: "run1" for n in ("census", "registry", "assignment",
                                              "exempt_list", "manifest", "snapshot", "evidence")},
                known_revisions={"rev-base", "rev-old"},
                reachable_evidence={"roundtable:id3498", "spec:v2.3"},
                bake=dict(baked=True, renderer_count=22, generator_commit="commit1",
                          params_hash="p" * 64, seed=42, unity_version="6000.7.1f1",
                          artifact_hash="PLACEHOLDER", frozen_artifact_hash="PLACEHOLDER",
                          artifact_file_hashes=[["Assets/Baked/Town.unity","1"*64],["Assets/Baked/Town.mat","2"*64]],
                          denominator="verified_independent", denominator_verified_ref="synthetic-ref",
                          reopen_id_stable=True,
                          condition_domain=["platform=webgl", "quality=default"],
                          condition_domain_verified_ref="synthetic-ref",
                          artifact_list_reconciled_ref="synthetic-ref"),
                evidence=dict(restore_drill=dict(baseline_hash="scenehash1", synthetic=False), compile=True, fps=True, visual=True),
                texel={key(r): r["texel_density_target"] for r in manifest})
    _canon=json.dumps(sorted(_pkg["bake"]["artifact_file_hashes"]),separators=(",",":"),ensure_ascii=False)
    _h=hashlib.sha256(_canon.encode()).hexdigest()
    _pkg["bake"].update(artifact_hash=_h, frozen_artifact_hash=_h)
    _gh = {key(r): r["geometry_hash"] for r in _pkg["census"]}
    for _a in _pkg["assignment"]:
        _a["expected_geometry_hash"] = _gh[key(_a)]
    _asg = {key(a): a for a in _pkg["assignment"]}
    for _m in _pkg["manifest"]:  # rollback_ref binds assignment hash (sec13.5)
        _m["rollback_ref"] = f"snap1:{locator_hash(_m)}:{assignment_row_hash(_m, _asg[key(_m)])}"
    meta["assignment_anchor"] = {"assignment_sha256": assignment_package_hash(_pkg["assignment"]),
                                 "frozen_by": "fat monkey (synthetic)",
                                 "frozen_at_roundtable_id": 12, "census_sha256": meta["census_sha256"]}
    _pkg["input_assets"] = [["Assets/Baked/Town.unity", "1" * 32, "a" * 64],
                            ["Assets/Baked/Town.unity.meta", "1" * 32, "b" * 64],
                            ["Assets/Meshes/Wall.fbx.meta", "2" * 32, "c" * 64]]
    meta["input_manifest_sha256"] = input_manifest_hash(
        _pkg["input_assets"], meta["project_version"], meta["package_versions"])
    _pkg["exclusion_rows"] = [
        dict(mesh_guid=f"{9001:032x}", mesh_path="b1/deco1", sibling_chain=[0, 900], slot_index=0, category="deco"),
        dict(mesh_guid=f"{9002:032x}", mesh_path="b1/gameplay1", sibling_chain=[0, 901], slot_index=0, category="gameplay")]
    meta["exclusion_keys_sha256"] = hashlib.sha256(json.dumps(
        sorted(locator_preimage(r) for r in _pkg["exclusion_rows"]),
        separators=(",", ":"), ensure_ascii=False).encode()).hexdigest()
    meta["assignment_sha256"] = meta["assignment_anchor"]["assignment_sha256"]
    _pkg["frozen_hashes"]["assignment_sha256"] = meta["assignment_sha256"]
    _pkg["geometry_samples"] = []
    return _pkg


def selftest():
    base = synthetic_package()
    r = validate(copy.deepcopy(base))
    assert r["schema_consistent"] == "pass" and r["entry_ready"] == "inconclusive" and r["synthetic"] and not r["entry_ready_bool"], r
    print("positive synthetic: schema=pass entry=inconclusive(SYNTHETIC forced) exit_entry=3 synthetic=true")
    cases = []  # (name, expected_verdict, caught_by, tier, fn, diff_fields)
    def mut(name, verdict, code, fn, diff, tier="schema"):
        cases.append((name, verdict, code, tier, fn, diff))
    M = lambda p, i=0: p["manifest"][i]
    mut("N1", "fail", "N1", lambda p: p.update(manifest=[]), ["manifest"])
    mut("N2", "fail", "N2", lambda p: p["manifest"].append(dict(M(p))), ["manifest+row"])
    mut("N3", "fail", "N3", lambda p: M(p).update(sibling_index=-1), ["sibling_index"])
    mut("N4", "fail", "N4", lambda p: M(p).update(new_material_guid=""), ["new_material_guid"])
    mut("N5", "fail", "N5", lambda p: M(p, -1).update(new_material_guid="a" * 32), ["new_material_guid"])
    mut("N6", "fail", "N6", lambda p: M(p, -1).update(exempt_reason=""), ["exempt_reason"])
    mut("N7", "fail", "N7", lambda p: M(p).update(exempt_reason="proxy_only"), ["exempt_reason"])
    def n8(p):  # assignment expects old too -> ASSIGN_SELF fail (fat dog tightening)
        old = M(p)["old_material_guid"]
        M(p).update(new_material_guid=old)
        p["assignment"][0].update(expected_new_guid=old)
        p["registry"].append({"guid": old, "material_class": "primary", "asset_path": "m/x"})
    mut("N8/N60", "fail", "N60", n8, ["new_material_guid", "expected_new_guid"])
    mut("N10", "fail", "N10", lambda p: M(p, -1).update(uv_reason=""), ["uv_reason"])
    mut("N11", "fail", "N11", lambda p: M(p).update(texel_density_target="256"), ["texel_density_target"])
    mut("N12", "fail", "N11", lambda p: M(p, -1).update(texel_density_target="512"), ["texel_density_target"])
    mut("N13", "fail", "N13", lambda p: M(p).update(all_one_flag=False), ["all_one_flag"])
    mut("N14", "fail", "N14", lambda p: M(p).update(rollback_ref=""), ["rollback_ref"])
    mut("N15", "fail", "N15", lambda p: M(p).update(old_material_guid="XYZ"), ["old_material_guid"])
    mut("N16", "fail", "N16", lambda p: M(p).update(source_ref=""), ["source_ref"])
    def n17(p): p["manifest"].pop(0)
    mut("N17", "fail", "KEYSET_MISMATCH", n17, ["manifest-row"])
    mut("N18", "fail", "N18", lambda p: M(p, -1).update(exempt_reason="whatever"), ["exempt_reason"])
    def n19(p):
        p["manifest"].pop(next(i for i, r in enumerate(p["manifest"])
                               if r["instance_id"] == "inst-multi" and r["slot_index"] == 1))
    mut("N19", "fail", "KEYSET_MISMATCH", n19, ["manifest-row(slot1)"])
    def n20(p): M(p).update(mesh_path="b1/handmade")
    mut("N20", "fail", "KEYSET_MISMATCH", n20, ["mesh_path"])
    mut("N21", "fail", "N21", lambda p: M(p).update(building="b2"), ["building"])
    def n22(p):
        p["registry"].append({"guid": "c" * 32, "material_class": "primary", "asset_path": "m/c"})
        p["manifest"][1]["new_material_guid"] = "c" * 32
        p["assignment"][1]["expected_new_guid"] = "c" * 32
        p["manifest"][0]["new_material_guid"], p["manifest"][1]["new_material_guid"] = \
            p["manifest"][1]["new_material_guid"], p["manifest"][0]["new_material_guid"]
    mut("N22", "fail", "N22", n22, ["new_material_guid(row0,row1)"])
    def n23(p):
        M(p).update(new_material_guid="9" * 32); p["assignment"][0].update(expected_new_guid="9" * 32)
    mut("N23", "fail", "N23", n23, ["new_material_guid", "expected_new_guid"])
    mut("N24", "fail", "N24", lambda p: M(p).update(rollback_ref="snap1:" + "0" * 64), ["rollback_ref"])
    mut("N25", "fail", "N25", lambda p: p.update(snapshot_sha256_actual="1" * 64), ["snapshot_sha256_actual"])
    mut("N26", "inconclusive", "N26",
        lambda p: M(p).update(source_ref=M(p)["source_ref"].replace("rev-base", "rev-old")), ["source_ref.revision"])
    mut("N27", "fail", "N27", lambda p: p["exempt_list"].pop(), ["exempt_list-row"])
    mut("N28", "fail", "N28", lambda p: M(p, -1).update(exempt_evidence_ref=""), ["exempt_evidence_ref"])
    mut("N29", "inconclusive", "N29", lambda p: p["meta"].update(census_sha256="2" * 64), ["census_sha256"])
    def n30(p):  # census+manifest agree per-key, total 18 != 19 baseline
        p["census"][0].update(all_one_flag=False); p["manifest"][0].update(all_one_flag=False)
    mut("N30", "inconclusive", "N30", n30, ["census.all_one_flag", "manifest.all_one_flag"])
    mut("N31", "inconclusive", "N31", lambda p: p["census"][0].update(uv_present=False),
        ["census.uv_present"], tier="entry")
    mut("N32", "fail", "N32", lambda p: M(p).update(slot_index=5), ["slot_index"])
    mut("N33", "fail", "N33", lambda p: M(p).update(old_material_guid="3" * 32), ["old_material_guid"])
    mut("N34", "fail", "N34", lambda p: p["assignment"][0].update(expected_disposition="exempt"),
        ["expected_disposition"])
    def n35(p):
        p["census"].append(dict(p["census"][0], instance_id="inst-extra", mesh_path="b1/extra", sibling_chain=[0, 999]))
    mut("N35", "fail", "KEYSET_MISMATCH", n35, ["census+row"])
    mut("N36", "fail", "N36", lambda p: M(p).update(slot_index=-1), ["slot_index"])
    mut("N37", "fail", "N37", lambda p: M(p).update(slot_index="0"), ["slot_index(type)"])
    mut("N38", "fail", "N38", lambda p: M(p).update(instance_id="  "), ["instance_id"])
    mut("N39", "fail", "N39", lambda p: p["census"].append(dict(p["census"][0])), ["census+dup-row"])
    mut("N40", "fail", "N40", lambda p: p["assignment"].pop(0), ["assignment-row"])
    mut("N41", "fail", "N41", lambda p: M(p).update(source_ref="census1:rev-base"), ["source_ref.segments"])
    mut("N42", "fail", "N42",
        lambda p: M(p).update(source_ref=M(p)["source_ref"].replace("scenehash1", "otherhash")),
        ["source_ref.scene_hash"])
    mut("N43", "fail", "N43",
        lambda p: M(p).update(source_ref=M(p)["source_ref"].replace("scene-exporter@1.0.0", "scene-exporter@9.9.9")),
        ["source_ref.exporter_version"])
    mut("N44", "fail", "N44", lambda p: p["run_ids"].update(census="run2"), ["run_ids.census"])
    mut("N45", "fail", "N45", lambda p: M(p).update(material_property_hash="0" * 64), ["material_property_hash"])
    def n46(p):
        M(p, -1).update(exempt_evidence_ref="roundtable:id999999")
        p["exempt_list"][-1].update(evidence_ref="roundtable:id999999")
    mut("N46", "inconclusive", "N46", n46, ["exempt_evidence_ref"])
    mut("N47", "fail", "N47", lambda p: M(p).update(disposition="keep"), ["disposition"])
    mut("N48", "fail", "N48", lambda p: M(p).update(all_one_flag="yes"), ["all_one_flag(type)"])
    mut("N49", "fail", "N49", lambda p: M(p).update(uv_channel=-1), ["uv_channel"])
    mut("N50", "fail", "N50",
        lambda p: M(p).update(source_ref=M(p)["source_ref"].rsplit(":", 1)[0] + ":" + "0" * 64),
        ["source_ref.key"])
    mut("N51", "fail", "N51", lambda p: p["assignment"].append(dict(p["assignment"][0])), ["assignment+dup-row"])
    mut("N52", "fail", "N52", lambda p: p["registry"].append(dict(p["registry"][0])), ["registry+dup-row"])
    mut("N53", "fail", "N53", lambda p: p["exempt_list"].append(dict(p["exempt_list"][0])), ["exempt_list+dup-row"])
    mut("N54", "inconclusive", "N54",
        lambda p: p["meta"]["freeze_anchor_ids"].update(assignment=99), ["freeze_anchor_ids.assignment"])
    mut("N55", "inconclusive", "N55", lambda p: p["bake"].update(baked=False, renderer_count=0),
        ["bake.baked", "bake.renderer_count"])
    mut("N56", "inconclusive", "N56", lambda p: p["bake"].update(generator_commit="oldcommit"),
        ["bake.generator_commit"])
    mut("N57", "inconclusive", "N57", lambda p: p["bake"].update(denominator="declared_unverified"),
        ["bake.denominator"], tier="entry")
    mut("N58", "inconclusive", "N58", lambda p: p["evidence"].update(restore_drill=False),
        ["evidence.restore_drill"], tier="entry")
    mut("N59", "inconclusive", "N59",
        lambda p: p["meta"].update(census_independence="declared_unverified"),
        ["census_independence"], tier="entry")
    mut("N61", "inconclusive", "N61", lambda p: p["bake"].update(artifact_hash="x" * 64),
        ["bake.artifact_hash"])
    mut("N62", "fail", "N62",
        lambda p: M(p).update(source_ref=M(p)["source_ref"].replace("rev-base", "rev-???")),
        ["source_ref.revision"])

    mut("N9-deprecated/N23", "fail", "N23",
        lambda p: (p["manifest"][0].update(material_class="secondary"),
                   p["assignment"][0].update(expected_disposition="replace")),
        ["material_class(cross-class same GUID)"])
    mut("N63", "inconclusive", "N63", lambda p: p["meta"].update(declared_manifest_sha256="b"*64),
        ["declared_manifest_sha256"])
    mut("N64", "inconclusive", "N64", lambda p: p["meta"].update(anchor_run_id=None),
        ["anchor_run_id"], tier="entry")
    mut("N65", "inconclusive", "N65",
        lambda p: p["evidence"].update(restore_drill=dict(baseline_hash="scenehash1", synthetic=True)),
        ["evidence.restore_drill.synthetic"], tier="entry")
    mut("N66-declared", "inconclusive", "N59",
        lambda p: p["meta"].update(census_independence_verified_ref=None),
        ["census_independence_verified_ref"], tier="entry")
    # equivalence vectors (red id3514-3): same value same hash, diff value diff hash
    assert mat_hash({"x": "1.0"}) == mat_hash({"x": 1}) == mat_hash({"x": "1e0"}) == mat_hash({"x": "1.00"})
    assert mat_hash({"x": "-0"}) == mat_hash({"x": 0})
    assert mat_hash({"x": "1"}) != mat_hash({"x": "1.0001"})
    assert guid_norm("{" + "A" * 32 + "}") == guid_norm("a" * 32)
    assert not GUID_RE.match("A" * 32) and not GUID_RE.match("{" + "a" * 32 + "}")  # non-canonical rejected, not auto-passed
    print("equivalence vectors: numeric 1/1.0/1e0/1.00 same hash, -0==0, 1!=1.0001; GUID case/braces normalize equal but checker rejects non-canonical")
    mut("N67", "fail", "N67", lambda p: M(p).update(instance_id="inst-rebaked"), ["instance_id"])
    mut("N68", "fail", "N68", lambda p: M(p).update(geometry_hash="0" * 64), ["geometry_hash"])
    def mixed(p):  # red id3514-2: fail dominates inconclusive, exit fixed
        M(p).update(new_material_guid="")
        M(p, 1).update(source_ref=M(p, 1)["source_ref"].replace("rev-base", "rev-old"))
    mut("N69-mixed-priority", "fail", "N4", mixed, ["new_material_guid", "source_ref.revision(row1)"])
    # geometry equivalence vectors (red id3520-3)
    g = lambda **kw: geometry_hash(kw.get("pos", [0, 0, 0]), kw.get("quat", [0, 0, 0, 1]),
                                   kw.get("scale", [1, 1, 1]), kw.get("verts", [[0, 0, 0]]),
                                   kw.get("normals", [[0, 1, 0]]), kw.get("uvs", [[0, 0]]),
                                   kw.get("slots", ["a"]))
    assert g(pos=[0.00004, 0, 0]) == g()         # within 1e-4 quantization
    assert g(pos=[0.0002, 0, 0]) != g()          # beyond quantization
    assert g(quat=[0, 0, 0, -1]) == g()          # quat sign canonical
    assert g(scale=[-1, 1, 1]) != g()            # mirror preserved
    assert g(uvs=[[0.5, 0]]) != g()              # UV in hash
    assert g(slots=["a", "b"]) != g(slots=["b", "a"])  # slot order in hash
    try:
        geometry_hash([float("nan"),0,0],[0,0,0,1],[1,1,1],[[0,0,0]],[[0,1,0]],[[0,0]],["a"]); assert False
    except ValueError: pass
    print("geometry vectors: <1e-4 same, 2e-4 diff, quat sign same, mirror/UV/slot-order diff, NaN rejected")
    # --- worked example (fat dog id3525-6 / red id3526-4): preimage strings are
    # HARDCODED constants copied verbatim from schema sec13.9, not generated
    # expected values; an independent implementation must reproduce them.
    _ex = {"mesh_guid": "0123456789abcdef0123456789abcdef", "mesh_path": "HouseA/Wall",
           "sibling_chain": [0, 3], "slot_index": 0}
    LOCATOR_PREIMAGE = '["0123456789abcdef0123456789abcdef","HouseA/Wall",[0,3],0]'
    LOCATOR_HASH = "e4dce910f0d93f2aaed552b9ee90dd6d5ae3465e1cedfca802e7d08046edc92f"
    assert locator_preimage(_ex) == LOCATOR_PREIMAGE
    assert hashlib.sha256(LOCATOR_PREIMAGE.encode()).hexdigest() == LOCATOR_HASH == locator_hash(_ex)
    _gargs = ([0, 0, 0], [0, 0, 0, 1], [1, 1, 1], [[0, 0, 0]], [[0, 1, 0]], [[0, 0]], ["a" * 32])
    GEOMETRY_PREIMAGE = ('{"normals":[["0","1","0"]],"pos_1e4":["0","0","0"],'
                         '"quat":["0","0","0","1"],"scale":["1","1","1"],'
                         '"slots":["aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"],'
                         '"submesh_indices":{"kind":"segmented","segments":[[0,1,2]]},'
                         '"tangents":[],"uvs":[["0","0"]],"vertices":[["0","0","0"]]}')
    GEOMETRY_HASH = "73606d21d51978156e4fa8d5ad956b3f0c443fe3ddcbe744af5d6425f718bc03"
    assert geometry_preimage(*_gargs, submesh_indices=[[0, 1, 2]]) == GEOMETRY_PREIMAGE
    assert hashlib.sha256(GEOMETRY_PREIMAGE.encode()).hexdigest() == GEOMETRY_HASH
    assert geometry_hash(*_gargs, submesh_indices=[[0, 1, 2]]) == GEOMETRY_HASH
    print(f"worked example locator_preimage={LOCATOR_PREIMAGE}")
    print(f"worked example locator_hash={LOCATOR_HASH}")
    print(f"worked example geometry_preimage={GEOMETRY_PREIMAGE}")
    print(f"worked example geometry_hash={GEOMETRY_HASH}")
    # quantization boundary vectors (sec13.6): round-half-even, boundary -> even
    assert [quantize_1e4(v) for v in ("0.00005", "0.00015", "0.00025", "0.00035", "-0.00005")] == ["0", "2", "2", "4", "0"]
    assert quantize_1e4("0.000049999") == "0" and quantize_1e4("0.000050001") == "1"
    _below = geometry_hash([0.000049999, 0, 0], [0, 0, 0, 1], [1, 1, 1], [[0, 0, 0]], [[0, 1, 0]], [[0, 0]], ["a"])
    _above = geometry_hash([0.000050001, 0, 0], [0, 0, 0, 1], [1, 1, 1], [[0, 0, 0]], [[0, 1, 0]], [[0, 0]], ["a"])
    assert _below != _above  # boundary two sides differ: known tradeoff, verdict inconclusive not fail
    assert geometry_hash([0,0,0],[0,0,0,1],[1,1,1],[[0,0,0]],[[0,1,0]],[[0,0]],["a","b"],submesh_indices=[[0,1,2],[3,4,5]]) \
        != geometry_hash([0,0,0],[0,0,0,1],[1,1,1],[[0,0,0]],[[0,1,0]],[[0,0]],["a","b"],submesh_indices=[[0,1,2,3,4,5]])
    # v3.8 sec17 grid2 unit vectors: quat normalize/sign, submesh presence
    assert g(quat=[0, 0, 0, 2]) == g() and g(quat=[0, 0, 0, -2]) == g()
    assert g(quat=[1e-9, 0, 0, 1]) == g(quat=[-1e-9, 0, 0, 1])  # no sign flip at x~0
    try:
        quat_canonical([0, 0, 0, 0]); assert False
    except ValueError: pass
    _ga = ([0,0,0],[0,0,0,1],[1,1,1],[[0,0,0]],[[0,1,0]],[[0,0]],["a"])
    assert len({geometry_hash(*_ga), geometry_hash(*_ga, indices=[]),
                geometry_hash(*_ga, submesh_indices=[]),
                geometry_hash(*_ga, indices=[0,1,2]),
                geometry_hash(*_ga, submesh_indices=[[0,1,2]])}) == 5
    assert near_round_boundary(0.0000005) and not near_round_boundary(0.0000004)
    assert census_stable_hash([{"a": 1}]) != census_stable_hash([{"a": "1"}]) != census_stable_hash([{"a": True}])
    try:
        census_stable_hash([{"a": {"nested": 1}}]); assert False
    except ValueError: pass
    print("v3.8 grid2 vectors: quat 2q/-2q same, x~0 no sign flip, norm0 rejected, "
          "submesh absent/flat/segmented distinct, round6 boundary, stable type-tagged")
    print("quantization vectors: half-even 0.5->0 1.5->2 2.5->2 3.5->4 (x1e-4), "
          "boundary-eps vs boundary+eps hash differ (known tradeoff), submesh segmentation in hash")
    print(f"boundary pair hashes: below={_below} above={_above}")
    # v3.4 geometry vector group re-run at 1e-4 (red id3526-5), new expectations
    _vec = {"base": g(), "pos+4e-5": g(pos=[0.00004, 0, 0]), "pos+2e-4": g(pos=[0.0002, 0, 0]),
            "quat-neg": g(quat=[0, 0, 0, -1]), "mirror": g(scale=[-1, 1, 1]),
            "uv-shift": g(uvs=[[0.5, 0]]), "slot-swap": g(slots=["b", "a"])}
    for _vn, _vh in _vec.items():
        print(f"v3.4-vector-at-1e-4 {_vn}={_vh}")
    # re-bake positive: instance_ids all change consistently, locator+geometry same -> pass (red id3520-5)
    _rb = copy.deepcopy(base)
    for _rows in (_rb["census"], _rb["manifest"], _rb["snapshot_rows"]):
        for _r in _rows: _r["instance_id"] += "-rebaked"
    assert validate(_rb)["schema_consistent"] == "pass", validate(_rb)
    print("re-bake positive: instance_id all changed, locator+geometry same -> schema pass "
          "[coverage account: re-bake rollback-sealed, counted separately from migration]")
    # migration positive (sec13.1): volatile-only change; stable hash same, file hash differs
    _new_census = [dict(r, instance_id=r["instance_id"] + "-newbake",
                        material_guid=(next(a["expected_new_guid"] for a in base["assignment"]
                                            if key(a) == key(r)) or r["old_material_guid"]),
                        material_property_hash=next(a["expected_material_property_hash"]
                                                    for a in base["assignment"] if key(a) == key(r)))
                   for r in base["census"]]
    _mv, _mi = migration_check(base["assignment"], _new_census)
    assert _mv == "pass" and not _mi, _mi
    _stable_new = [{k: v for k, v in r.items()
                    if k not in ("material_guid", "material_property_hash")} for r in _new_census]
    _stable_base = [{k: v for k, v in r.items()
                     if k not in ("material_guid", "material_property_hash")} for r in base["census"]]
    assert census_stable_hash(_stable_base) == census_stable_hash(_stable_new)
    assert census_file_hash(json.dumps(base["census"], default=str).encode()) != \
        census_file_hash(json.dumps(_new_census, default=str).encode())
    print("migration positive: old frozen assignment vs new census per-locator pass, "
          "census stable hash same / file hash differs "
          "[coverage account: cross-bake migration, separate from re-bake positive]")
    mut("N70", "fail", "N70", lambda p: M(p).update(sibling_chain=[0, "deco/1"]), ["sibling_chain(type)"])
    mut("N71", "fail", "N71", lambda p: p["meta"].update(building_count=22), ["building_count"])
    mut("N72", "inconclusive", "N72", lambda p: p["meta"].update(anchor_package_kind="real_baseline"),
        ["anchor_package_kind"])
    def shift(p):
        for r in p["manifest"]:
            if r["mesh_path"] == "b1/m0": r["sibling_chain"] = [0, 99]
    mut("KEYSET_SHIFT", "inconclusive", "KEYSET_SHIFT", shift, ["sibling_chain(shift)"])
    def slotswap(p):
        rows = [r for r in p["manifest"] if r["mesh_path"].endswith(("m19", "m20"))]
        rows[0]["new_material_guid"], rows[1]["new_material_guid"] = "b" * 32, "a" * 32
    mut("slot-swap", "fail", "N22", slotswap, ["new_material_guid(slot0,slot1)"])
    def identity_mixed(p):  # package identity inconclusive dominates row fail
        p["bake"].update(generator_commit="oldcommit"); M(p).update(new_material_guid="")
    mut("identity-priority", "inconclusive", "N56", identity_mixed, ["bake.generator_commit", "new_material_guid"])
    mut("chain-insert", "inconclusive", "KEYSET_SHIFT",
        lambda p: [r.update(sibling_chain=[0, r["sibling_chain"][1] + 1]) for r in p["manifest"] if r["sibling_chain"][1] >= 5],
        ["sibling_chain(insert-shift)"])
    mut("rename", "fail", "KEYSET_MISMATCH", lambda p: M(p).update(mesh_path="b1/renamed"), ["mesh_path(rename)"])
    mut("reparent", "fail", "KEYSET_MISMATCH", lambda p: M(p).update(mesh_path="b2/m0"), ["mesh_path(reparent)"])
    mut("reclassify", "fail", "N71",
        lambda p: p["meta"].update(building_count=22, exclusion_counts={"deco": 2, "gameplay": 1, "building_as_deco": 0}) or p["meta"].update(census_total=26),
        ["building_count/exclusion_counts(reclassify)"])
    # --- v3.5 fixtures (fat dog id3525 + red id3526, schema sec13) ---
    def _mig(p, mutate):
        new_census = [dict(r, instance_id=r["instance_id"] + "-newbake",
                           material_guid=(next(a["expected_new_guid"] for a in p["assignment"]
                                               if key(a) == key(r)) or r["old_material_guid"]),
                           material_property_hash=next(a["expected_material_property_hash"]
                                                       for a in p["assignment"] if key(a) == key(r)))
                      for r in p["census"]]
        mutate(new_census)
        p["migration"] = {"old_assignment": copy.deepcopy(p["assignment"]), "new_census": new_census}
    mut("migration-geometry", "inconclusive", "MIGRATION_GEOMETRY",
        lambda p: _mig(p, lambda nc: nc[0].update(geometry_hash="0" * 64)),
        ["new_census.geometry_hash"], tier="migration")
    mut("migration-path-change", "inconclusive", "MIGRATION_PATH",
        lambda p: _mig(p, lambda nc: nc[0].update(mesh_path="b1/renamed-in-new-bake")),
        ["new_census.mesh_path(same mesh_guid)"], tier="migration")
    mut("migration-material", "inconclusive", "MIGRATION_MATERIAL",
        lambda p: _mig(p, lambda nc: nc[0].update(material_property_hash="0" * 64)),
        ["new_census.material_property_hash"], tier="migration")
    mut("migration-keyset", "inconclusive", "MIGRATION_KEYSET",
        lambda p: _mig(p, lambda nc: nc.pop(0)), ["new_census-row"], tier="migration")
    mut("migration-material-guid", "inconclusive", "MIGRATION_MATERIAL",
        lambda p: _mig(p, lambda nc: nc[0].update(material_guid="c" * 32)),
        ["new_census.material_guid"], tier="migration")
    mut("migration-new-locator", "inconclusive", "MIGRATION_KEYSET",
        lambda p: _mig(p, lambda nc: nc.append(dict(nc[0], mesh_guid="d" * 32,
                                                    mesh_path="b1/new-in-new-bake",
                                                    sibling_chain=[0, 999]))),
        ["new_census+row(not in frozen assignment)"], tier="migration")
    def _submesh(p):
        p["census"][0].update(submesh_count=2); p["manifest"][0].update(submesh_count=2)
    mut("submesh-single-slot", "fail", "SUBMESH_SLOT", _submesh,
        ["submesh_count=2,slot_count=1"])
    mut("input-closure-missing-entry", "inconclusive", "INPUT_CLOSURE",
        lambda p: p["meta"].update(declared_input_count=4), ["declared_input_count"],
        tier="entry")
    mut("input-import-changed", "inconclusive", "INPUT_IMPORT",
        lambda p: p["meta"].update(import_settings_hash="imp2"), ["import_settings_hash"])
    mut("input-asset-hash", "inconclusive", "INPUT_HASH",
        lambda p: p["input_assets"][0].__setitem__(2, "9" * 64), ["input_assets[0].content_hash"])
    mut("mesh-guid-mismatch", "fail", "KEYSET_MISMATCH",
        lambda p: M(p).update(mesh_guid="f" * 32), ["mesh_guid(same mesh_path)"])
    def _variant_swap(p):  # same locator pair swaps material GUID+property together
        a, b = p["manifest"][0], p["manifest"][1]
        a["new_material_guid"], b["new_material_guid"] = b["new_material_guid"], a["new_material_guid"]
        a["material_property_hash"], b["material_property_hash"] = \
            b["material_property_hash"], a["material_property_hash"]
    mut("material-variant-swap", "fail", "ASSIGN_SWAP", _variant_swap,
        ["new_material_guid+material_property_hash(row0,row1)"])
    mut("rollback-assignment-stale", "fail", "ROLLBACK_ASSIGN",
        lambda p: p["assignment"][0].update(expected_material_property_hash="0" * 64),
        ["assignment.expected_material_property_hash"])
    mut("assignment-anchor-mismatch", "inconclusive", "ASSIGN_ANCHOR",
        lambda p: p["meta"]["assignment_anchor"].update(assignment_sha256="0" * 64),
        ["assignment_anchor.assignment_sha256"])
    mut("assignment-provenance-missing", "inconclusive", "ASSIGN_PROVENANCE",
        lambda p: p["meta"]["assignment_anchor"].update(frozen_by=None),
        ["assignment_anchor.frozen_by"])
    mut("denominator-equal-swap", "fail", "DENOM_CATEGORY",
        lambda p: p["census"][0].update(category="deco"),
        ["census[0].category(building->deco,meta untouched,total same)"])
    mut("denominator-exclusion-swap", "fail", "DENOM_EXCL_SET",
        lambda p: p["exclusion_rows"][0].update(mesh_path="b1/building1"),
        ["exclusion_rows[0].mesh_path(count same,meta untouched)"])
    mut("denominator-anchor-missing", "inconclusive", "DENOM_EXCL_SET",
        lambda p: p.pop("exclusion_rows"), ["exclusion_rows(missing)"])
    def _identity_n54(p):
        p["meta"]["freeze_anchor_ids"].update(assignment=99); M(p).update(new_material_guid="")
    mut("identity-n54-plus-rowfail", "inconclusive", "N54", _identity_n54,
        ["freeze_anchor_ids.assignment", "new_material_guid(empty)"])
    mut("guid-format-census", "fail", "GUID_FORMAT",
        lambda p: p["census"][0].update(mesh_guid="XYZ"), ["census[0].mesh_guid(non-canonical)"])
    mut("geometry-boundary", "inconclusive", "GEOM_BOUNDARY",
        lambda p: p.update(geometry_samples=["0.00005"]), ["geometry_samples[boundary]"])
    mut("geometry-nan", "fail", "GEOM_NAN",
        lambda p: p.update(geometry_samples=[float("nan")]), ["geometry_samples[NaN]"])
    def _identity_nan(p):  # red id3526-6: NaN hard fail not swallowed by identity layer
        p["bake"].update(generator_commit="oldcommit")
        p.update(geometry_samples=[float("inf")])
    mut("identity-plus-nan", "fail", "GEOM_NAN", _identity_nan,
        ["bake.generator_commit", "geometry_samples[Inf]"])
    def _identity_guid(p):
        p["bake"].update(generator_commit="oldcommit"); M(p).update(mesh_guid="XYZ")
    mut("identity-plus-guid-format", "fail", "GUID_FORMAT", _identity_guid,
        ["bake.generator_commit", "mesh_guid(non-canonical)"])
    mut("quant-nearest-neighbor-unverified", "inconclusive", "QUANT_NN",
        lambda p: p["meta"].update(quant_nearest_neighbor_verified_ref=None),
        ["quant_nearest_neighbor_verified_ref"], tier="entry")
    mut("submesh-count-missing", "inconclusive", "SUBMESH_SLOT",
        lambda p: M(p).update(submesh_count=None), ["submesh_count(missing)"])
    # v3.7 (id3545-7): dedicated fixtures for the 8 codes with none (red id3543
    # corrected count: 7 untouched + TEXEL co-fired only). No batch declared.
    mut("bake-cond-declared", "inconclusive", "BAKE_COND",
        lambda p: p["bake"].update(condition_domain_verified_ref=None),
        ["bake.condition_domain_verified_ref"], tier="entry")
    mut("bake-reopen-unverified", "inconclusive", "BAKE_REOPEN",
        lambda p: p["bake"].update(reopen_id_stable=False), ["bake.reopen_id_stable"], tier="entry")
    mut("census-meta-missing", "inconclusive", "CENSUS_META",
        lambda p: p["meta"].update(census_producer=None), ["census_producer"], tier="entry")
    mut("entry-route-unverified", "inconclusive", "ENTRY_ROUTE",
        lambda p: p["meta"].update(entry_route_verified=False), ["entry_route_verified"], tier="entry")
    mut("evidence-missing-compile", "inconclusive", "EVIDENCE",
        lambda p: p["evidence"].update(compile=False), ["evidence.compile"], tier="entry")
    mut("meta-scene-hash-kind", "fail", "META",
        lambda p: p["meta"].update(scene_hash_kind="bogus"), ["scene_hash_kind"])
    mut("slot-dim-unverified", "inconclusive", "SLOT_DIM",
        lambda p: p["meta"].update(slot_dimension_verified=False), ["slot_dimension_verified"], tier="entry")
    mut("texel-missing", "inconclusive", "TEXEL",
        lambda p: p.update(texel=None), ["texel(missing)"], tier="entry")
    # v3.7 declared propagation fixtures (id3545-6): schema tier may pass,
    # whole package must not.
    mut("declared-assign-freeze-propagates", "inconclusive", "ASSIGN_FREEZE_DECLARED",
        lambda p: p["meta"].update(assignment_external_freeze_ref=None),
        ["assignment_external_freeze_ref"], tier="entry")
    mut("declared-geom-samples-propagates", "inconclusive", "GEOM_SAMPLES_DECLARED",
        lambda p: (p.update(geometry_samples=["0.1234"]),
                   p["meta"].update(geometry_samples_bound_ref=None)),
        ["geometry_samples(present)", "geometry_samples_bound_ref"], tier="entry")
    # --- v3.8 fixtures (fat monkey id3565 + red id3546, schema sec.16) ---
    mut("frozen-category-counts-missing", "inconclusive", "DENOM_CATEGORY",
        lambda p: p["meta"].pop("frozen_category_counts"),
        ["frozen_category_counts(missing)"])
    mut("frozen-hashes-assignment-missing", "inconclusive", "N63",
        lambda p: p["frozen_hashes"].pop("assignment_sha256"),
        ["frozen_hashes.assignment_sha256(missing)"])
    # GUID fixtures append an unused bad row so GUID_FORMAT is the sole code
    # (mutating a used registry/snapshot GUID would co-fire N23/N33 and mask
    # attribution; per-fixture emission lines would still separate them, but
    # sole-code is the cleaner proof). Exclusion re-anchors exclusion_keys
    # hash (id3597-2 sole-fail) so DENOM_EXCL_SET does not co-fire.
    mut("guid-format-registry", "fail", "GUID_FORMAT",
        lambda p: p["registry"].append({"guid": "XYZ", "material_class": "primary",
                                         "asset_path": "m/bad"}),
        ["registry+row.guid(non-canonical,unused)"])
    mut("guid-format-snapshot-mesh", "fail", "GUID_FORMAT",
        lambda p: p["snapshot_rows"].append(
            dict(instance_id="inst-bad", mesh_guid="XYZ", mesh_path="b1/bad",
                 sibling_chain=[0, 990], slot_index=0, old_material_guid="c" * 32)),
        ["snapshot_rows+row.mesh_guid(non-canonical,unused)"])
    mut("guid-format-snapshot-old", "fail", "GUID_FORMAT",
        lambda p: p["snapshot_rows"].append(
            dict(instance_id="inst-bad2", mesh_guid=f"{9101:032x}", mesh_path="b1/bad2",
                 sibling_chain=[0, 991], slot_index=0, old_material_guid="XYZ")),
        ["snapshot_rows+row.old_material_guid(non-canonical,unused)"])
    def _guid_exclusion_sole(p):  # sole-fail (id3597-2): re-anchor exclusion
        # key hash so DENOM_EXCL_SET does not co-fire; GUID_FORMAT is the only fail.
        p["exclusion_rows"][0].update(mesh_guid="XYZ")
        p["meta"]["exclusion_keys_sha256"] = hashlib.sha256(json.dumps(
            sorted(locator_preimage(r) for r in p["exclusion_rows"]),
            separators=(",", ":"), ensure_ascii=False).encode()).hexdigest()
    mut("guid-format-exclusion", "fail", "GUID_FORMAT", _guid_exclusion_sole,
        ["exclusion_rows[0].mesh_guid(non-canonical)+exclusion_keys_sha256(re-anchored)"])
    mut("guid-format-geometry-slots", "fail", "GUID_FORMAT",
        lambda p: p.update(geometry_slots=["a" * 32, "XYZ"]),
        ["geometry_slots[1](non-canonical material GUID)"])
    def _declared_present_unbound(p):
        p.update(geometry_samples=["0.5678"])
        del p["meta"]["geometry_samples_bound_ref"]
    mut("declared-geom-samples-present-unbound", "inconclusive", "GEOM_SAMPLES_DECLARED",
        _declared_present_unbound,
        ["geometry_samples(present)", "geometry_samples_bound_ref(key absent)"], tier="entry")
    def _declared_precedence(p):  # fail + declared inconclusive -> fail (id3565-2)
        # sole-fail (id3597-2): assignment also expects empty + rollback re-bound,
        # so N22/ROLLBACK_ASSIGN do not co-fire; N4 is the only fail code,
        # GEOM_SAMPLES_DECLARED the only inconclusive cap.
        M(p).update(new_material_guid="")
        p["assignment"][0].update(expected_new_guid="")
        M(p).update(rollback_ref=f"snap1:{locator_hash(M(p))}:"
                     f"{assignment_row_hash(M(p), p['assignment'][0])}")
        p.update(geometry_samples=["0.1234"])
        p["meta"].update(geometry_samples_bound_ref=None)
    mut("precedence-declared-fail-over-inconclusive", "fail", "N4",
        _declared_precedence,
        ["new_material_guid+expected_new_guid(empty=fail,sole)", "geometry_samples+bound_ref(cap=inconclusive)"],
        tier="entry")
    # --- v3.8 four-grid fixtures (fat dog id3570, fat monkey id3572-2c) ---
    mut("migration-duplicate-locator", "inconclusive", "MIGRATION_KEYSET",
        lambda p: _mig(p, lambda nc: nc.append(dict(nc[0]))),
        ["new_census+dup-row"], tier="migration")
    mut("migration-material-missing", "inconclusive", "MIGRATION_MATERIAL",
        lambda p: _mig(p, lambda nc: nc[0].update(material_guid=None, material_property_hash=None)),
        ["new_census.material_guid/property=None"], tier="migration")
    def _mig_geom_missing(p):
        _mig(p, lambda nc: nc[0].update(geometry_hash=None))
        p["migration"]["old_assignment"][0].update(expected_geometry_hash=None)
    mut("migration-geometry-both-missing", "inconclusive", "MIGRATION_GEOMETRY",
        _mig_geom_missing, ["expected_geometry_hash+new geometry_hash=None"], tier="migration")
    def _mig_path_plus_new(p):
        def _m(nc):
            nc[0].update(mesh_path="b1/renamed-in-new-bake")
            nc.append(dict(nc[1], mesh_guid="d" * 32, mesh_path="b1/brand-new", sibling_chain=[0, 998]))
        _mig(p, _m)
    mut("migration-path-plus-new-locator", "inconclusive", "MIGRATION_KEYSET",
        _mig_path_plus_new, ["path-change+new-locator(not suppressed)"], tier="migration")
    mut("stable-hash-nested-field", "inconclusive", "STABLE_HASH",
        lambda p: p["census"][0].update(extra_nested={"x": 1}), ["census[0].extra_nested(dict)"])
    mut("submesh-count-string", "inconclusive", "SUBMESH_SLOT",
        lambda p: (p["manifest"][0].update(submesh_count="2"), p["census"][0].update(submesh_count="2")),
        ["submesh_count(str)"])
    mut("geom-quat-zero-norm", "inconclusive", "GEOM_QUAT",
        lambda p: p.update(geometry_vectors=[{"quat": [0, 0, 0, 0]}]), ["geometry_vectors.quat=0"])
    mut("geom-vector-round-boundary", "inconclusive", "GEOM_BOUNDARY",
        lambda p: p.update(geometry_vectors=[{"quat": [0, 0, 0, 1],
                                               "normals": [[0.0000005, 1, 0]]}]),
        ["geometry_vectors.normals round6-boundary"])
    mut("input-import-both-missing", "inconclusive", "INPUT_IMPORT",
        lambda p: p["meta"].update(import_settings_hash=None, frozen_import_settings_hash=None),
        ["import_settings_hash+frozen=None"])
    def _asset_dict(p):
        p["input_assets"][0] = {"path": "Assets/Baked/Town.unity", "guid": "1" * 32,
                                "sha256": "a" * 64}
    mut("input-asset-dict-shape", "inconclusive", "INPUT_HASH", _asset_dict,
        ["input_assets[0]=dict"])
    mut("input-closure-unreconciled", "inconclusive", "INPUT_CLOSURE",
        lambda p: p["meta"].update(input_closure_verified_ref=None, declared_input_count=None),
        ["input_closure_verified_ref+declared_count=None"], tier="entry")
    def _prov_both_missing(p):
        p["meta"]["assignment_anchor"].update(census_sha256=None)
        p["meta"].update(census_sha256=None)
        p["frozen_hashes"].pop("census_sha256", None)
    mut("assign-provenance-census-both-missing", "inconclusive", "ASSIGN_PROVENANCE",
        _prov_both_missing, ["anchor.census_sha256+meta.census_sha256=None"])
    mut("assign-provenance-frozen-at-zero", "inconclusive", "ASSIGN_PROVENANCE",
        lambda p: p["meta"]["assignment_anchor"].update(frozen_at_roundtable_id=0),
        ["frozen_at_roundtable_id=0"])
    def _rb_suffix(p):
        # sole-fail impossible for this branch (id3597-2 structural): station
        # N24@565 requires assignment row absent (a is None), which
        # unconditionally emits N40@483 for that manifest row. N24 code itself
        # is sole-fail via fixture N24 (station 561, cofire=[]).
        p["assignment"].pop(0)
        p["manifest"][0].update(rollback_ref=p["manifest"][0]["rollback_ref"] + ":arbitrary")
    mut("rollback-arbitrary-suffix-no-assignment", "fail", "N24", _rb_suffix,
        ["assignment-row+rollback_ref suffix"])
    mut("meta-snapshot-id-missing", "inconclusive", "SNAPSHOT_ID",
        lambda p: p["meta"].pop("snapshot_id"), ["meta.snapshot_id(missing)"])
    def _swap_nonreplace(p):
        # sole-fail impossible for ASSIGN_SWAP (id3597-2 structural): swap means
        # pair owners exclude self; self assignment then either expects a
        # different guid/property (N22/N45), is absent (N40), or row is exempt
        # carrying a new guid (N5, this fixture). If self expected the same
        # pair it would be a co-owner and no swap fires (shared-pair assert).
        ex = next(r for r in p["manifest"] if r["disposition"] == "exempt")
        ex.update(new_material_guid=p["manifest"][0]["new_material_guid"],
                  material_property_hash=p["manifest"][0]["material_property_hash"])
    mut("assign-swap-nonreplace-row", "fail", "ASSIGN_SWAP", _swap_nonreplace,
        ["exempt row carries row0 pair"])
    mut("malformed-package-shape", "inconclusive", "MALFORMED_PACKAGE",
        lambda p: p["manifest"][0].pop("mesh_guid"), ["manifest[0].mesh_guid(missing)"])
    # --- v3.8.1 discriminating fixtures (fat dog id3586 + red id3588): the
    # both-sides submesh fixture above cannot discriminate the single-sided
    # string upgrade; malformed migration rows and empty material_guid had
    # guards with no fixture touching them. ---
    mut("submesh-count-string-single-sided", "inconclusive", "SUBMESH_SLOT",
        lambda p: p["manifest"][0].update(submesh_count="2"),
        ["manifest[0].submesh_count(str, census int)"])
    mut("submesh-count-string-census-single-sided", "inconclusive", "SUBMESH_SLOT",
        lambda p: p["census"][0].update(submesh_count="2"),
        ["census[0].submesh_count(str, manifest int)"])
    mut("migration-malformed-new-row", "inconclusive", "MIGRATION_KEYSET",
        lambda p: _mig(p, lambda nc: nc.append({"mesh_path": "b1/malformed"})),
        ["new_census+malformed-row"], tier="migration")
    def _mig_malformed_old(p):
        _mig(p, lambda nc: None)
        p["migration"]["old_assignment"].append({"mesh_path": "b1/malformed-old"})
    mut("migration-malformed-old-row", "inconclusive", "MIGRATION_KEYSET",
        _mig_malformed_old, ["old_assignment+malformed-row"], tier="migration")
    mut("migration-material-empty-guid", "inconclusive", "MIGRATION_MATERIAL",
        lambda p: _mig(p, lambda nc: nc[0].update(material_guid="")),
        ["new_census.material_guid(empty)"], tier="migration")
    # --- id3607 four-hole fixtures (fat dog id3605-2a-d) ---
    mut("guid-format-nonstring", "fail", "GUID_FORMAT",
        lambda p: p["registry"].append({"guid": 12345, "material_class": "primary",
                                         "asset_path": "m/bad-int"}),
        ["registry+row.guid(int,unused)"])
    mut("guid-format-geometry-slots-nonstring", "fail", "GUID_FORMAT",
        lambda p: p.update(geometry_slots=["a" * 32, 12345]),
        ["geometry_slots[1](int)"])
    mut("assign-swap-malformed-locator-no-crash", "fail", "N37",
        lambda p: p["manifest"][0].update(slot_index=[0]),
        ["manifest[0].slot_index(list,unhashable locator)"])
    mut("submesh-count-census-missing", "inconclusive", "SUBMESH_SLOT",
        lambda p: p["census"][0].pop("submesh_count"),
        ["census[0].submesh_count(absent)"])
    mut("submesh-count-census-none", "inconclusive", "SUBMESH_SLOT",
        lambda p: p["census"][0].update(submesh_count=None),
        ["census[0].submesh_count(None)"])
    mut("migration-material-empty-property", "inconclusive", "MIGRATION_MATERIAL",
        lambda p: _mig(p, lambda nc: nc[0].update(material_property_hash="")),
        ["new_census.material_property_hash(empty,replace row)"], tier="migration")
    def _mig_expected_guid_missing(p):
        _mig(p, lambda nc: None)
        p["migration"]["old_assignment"][0].pop("expected_new_guid")
    mut("migration-expected-new-guid-missing", "inconclusive", "MIGRATION_MATERIAL",
        _mig_expected_guid_missing,
        ["old_assignment.expected_new_guid(absent,replace row)"], tier="migration")
    def _mig_expected_property_missing(p):
        _mig(p, lambda nc: None)
        p["migration"]["old_assignment"][0].pop("expected_material_property_hash")
    mut("migration-expected-property-missing", "inconclusive", "MIGRATION_MATERIAL",
        _mig_expected_property_missing,
        ["old_assignment.expected_material_property_hash(absent,replace row)"], tier="migration")
    mut("guid-format-census-material", "fail", "GUID_FORMAT",
        lambda p: p["census"][0].update(material_guid="XYZ"),
        ["census[0].material_guid(non-canonical)"])
    mut("guid-format-census-material-empty", "fail", "GUID_FORMAT",
        lambda p: p["census"][0].update(material_guid=""),
        ["census[0].material_guid(empty,present)"])
    # --- id3616 exact-set / per-cell fixtures (fat monkey id3616-2) ---
    def _mig_expected_guid_empty(p):
        _mig(p, lambda nc: None)
        p["migration"]["old_assignment"][0].update(expected_new_guid="")
    mut("migration-expected-new-guid-empty", "inconclusive", "MIGRATION_MATERIAL",
        _mig_expected_guid_empty,
        ["old_assignment.expected_new_guid(empty,replace row)"], tier="migration")
    def _mig_expected_property_empty(p):
        _mig(p, lambda nc: None)
        p["migration"]["old_assignment"][0].update(expected_material_property_hash="")
    mut("migration-expected-property-empty", "inconclusive", "MIGRATION_MATERIAL",
        _mig_expected_property_empty,
        ["old_assignment.expected_material_property_hash(empty,replace row)"], tier="migration")
    mut("migration-actual-material-guid-absent", "inconclusive", "MIGRATION_MATERIAL",
        lambda p: _mig(p, lambda nc: nc[0].pop("material_guid")),
        ["new_census.material_guid(absent,replace row)"], tier="migration")
    mut("migration-actual-property-absent", "inconclusive", "MIGRATION_MATERIAL",
        lambda p: _mig(p, lambda nc: nc[0].pop("material_property_hash")),
        ["new_census.material_property_hash(absent,replace row)"], tier="migration")
    mut("migration-actual-property-none", "inconclusive", "MIGRATION_MATERIAL",
        lambda p: _mig(p, lambda nc: nc[0].update(material_property_hash=None)),
        ["new_census.material_property_hash(None,replace row)"], tier="migration")
    def _mig_both_empty(p):
        # double-empty must not pass by equality: missing-expectation guard
        # fires before any comparison (fat dog id3610-3).
        _mig(p, lambda nc: nc[0].update(material_guid="", material_property_hash=""))
        p["migration"]["old_assignment"][0].update(
            expected_new_guid="", expected_material_property_hash="")
    mut("migration-material-both-empty", "inconclusive", "MIGRATION_MATERIAL",
        _mig_both_empty,
        ["expected_new_guid+expected_property+actual guid+actual property(all empty)"],
        tier="migration")
    mut("guid-format-census-material-nonstring", "fail", "GUID_FORMAT",
        lambda p: p["census"][0].update(material_guid=12345),
        ["census[0].material_guid(int,present)"])
    # id3620-2: base package claims baked=True, so census material_guid
    # absence must cap inconclusive, not silently pass present-only scan.
    mut("census-complete-material-guid-absent", "inconclusive", "CENSUS_MATERIAL",
        lambda p: p["census"][0].pop("material_guid"),
        ["census[0].material_guid(absent,bake.baked=True)"])
    # fat dog id3630-3: non-bool completeness claims must not silently
    # downgrade to present-only via the `is True` guard. Base census rows
    # carry material_guid, so only the claim-shape guard can fire here.
    mut("census-complete-nonbool-claim", "inconclusive", "CENSUS_MATERIAL",
        lambda p: p["meta"].update(census_complete=1),
        ["meta.census_complete=1(non-bool)"])
    mut("bake-baked-nonbool-claim", "inconclusive", "CENSUS_MATERIAL",
        lambda p: p["bake"].update(baked="true"),
        ["bake.baked='true'(non-bool)"])
    # fat dog id3636-3 / fat monkey id3637-2: present null is a bad
    # claim shape, not unclaimed (unclaimed = field absent).
    mut("census-complete-null-claim", "inconclusive", "CENSUS_MATERIAL",
        lambda p: p["meta"].update(census_complete=None),
        ["meta.census_complete=None(null)"])
    mut("bake-baked-null-claim", "inconclusive", "CENSUS_MATERIAL",
        lambda p: p["bake"].update(baked=None),
        ["bake.baked=None(null)"])
    _all_touched_pairs, _all_sites = set(), set()
    for name, verdict, code, tier, fn, diff in cases:
        p = copy.deepcopy(base)
        fn(p)
        if name not in ("assignment-anchor-mismatch", "assignment-provenance-missing",
                        "frozen-hashes-assignment-missing"):
            # fixture mutations of assignment simulate that assignment being the
            # frozen one; re-anchor so only the targeted rule fires.
            p["meta"]["assignment_anchor"]["assignment_sha256"] = assignment_package_hash(p["assignment"]); p["meta"]["assignment_sha256"] = p["meta"]["assignment_anchor"]["assignment_sha256"]; p["frozen_hashes"]["assignment_sha256"] = p["meta"]["assignment_sha256"]
        if tier == "entry":  # avoid SYNTHETIC forcing masking entry verdict
            p["synthetic"] = False; p["meta"]["package_kind"] = "real_baseline"; p["meta"]["anchor_package_kind"] = "real_baseline"
        # v3.7 per-fixture emission-line attribution (id3545-5): touched
        # emission lines vs expected lines for caught_by; co-firing = diff.
        import inspect as _inspect
        _src_lines = _inspect.getsource(_validate_impl).splitlines()
        _validate_start = _inspect.getsourcelines(_validate_impl)[1]
        _mig_start = _inspect.getsourcelines(migration_check)[1]
        _mig_lines = _inspect.getsource(migration_check).splitlines()
        _sites = {}  # line -> set(codes)
        for _off, _ln in enumerate(_src_lines):
            for _m in re.finditer(r'\b[se]\("([A-Z0-9_]+)"', _ln):
                _sites.setdefault(_validate_start + _off, set()).add(_m.group(1))
            if 's(code, "fail"' in _ln:  # index() dynamic duplicate-key branch
                _sites.setdefault(_validate_start + _off, set()).update({"N39", "N51", "N52", "N53"})
            if '"N34" if' in _ln:
                _sites.setdefault(_validate_start + _off, set()).update({"N34", "N60"})
        _wrap_start = _inspect.getsourcelines(validate)[1]
        for _off, _ln in enumerate(_inspect.getsource(validate).splitlines()):
            if "MALFORMED_PACKAGE" in _ln and "inconclusive" in _ln:
                _sites.setdefault(_wrap_start + _off, {"MALFORMED_PACKAGE"})
        for _off, _ln in enumerate(_mig_lines):
            for _m in re.finditer(r'issues\.append\(\("([A-Z0-9_]+)"', _ln):
                _sites.setdefault(_mig_start + _off, set()).add(_m.group(1))
        _touched = set()
        def _tracer(frame, event, arg):
            if event == "line" and frame.f_code.co_filename == __file__ and frame.f_lineno in _sites:
                _touched.add(frame.f_lineno)
            return _tracer
        sys.settrace(_tracer)
        try:
            r = validate(p)
        finally:
            sys.settrace(None)
        got = (r["migration_verdict"] if tier == "migration"
               else r["entry_ready"] if tier == "entry" else r["schema_consistent"])
        issues = r["migration_issues"] + r["entry_issues"] + r["schema_issues"]
        codes = [c for c, _, _ in issues]
        assert got == verdict, f"{name}: verdict {got} != {verdict} issues={issues}"
        assert code in codes, f"{name}: caught_by {code} not in {codes}"
        if name in ("precedence-declared-fail-over-inconclusive",
                    "guid-format-exclusion", "N24"):
            # sole-fail account (fat monkey id3597-2): target is the ONLY fail
            # code; inconclusive caps (GEOM_SAMPLES_DECLARED/SYNTHETIC) allowed.
            _fail_codes = {c for c, v, _ in issues if v == "fail"}
            assert _fail_codes == {code}, f"{name}: not sole-fail {_fail_codes} issues={issues}"
        _exact_cofire = {
            # documented cofire exceptions (id3607-2): exact-set, not
            # contains -- a third co-firing code must turn the fixture red
            # (fat dog id3610-1, fat monkey id3616-2). SYNTHETIC (id3619-3/
            # id3620-3) is exactly the entry-tier cap appended once at the
            # synthetic check when pkg.synthetic or package_kind=synthetic:
            # it is not a rule code and cannot mask a rule code because the
            # exact set is computed over all other codes and, for these
            # four exact-set fixtures only, SYNTHETIC's own count is
            # asserted exactly (1 for synthetic fixtures, 0 else), so it
            # can neither multiply nor substitute for a missing code.
            # Other fixtures make no such exact-count assertion
            # (fat dog id3630-1).
            "rollback-arbitrary-suffix-no-assignment": {"N24", "N40"},
            "assign-swap-nonreplace-row": {"ASSIGN_SWAP", "N5"},
            "material-variant-swap": {"ASSIGN_SWAP", "N45"},
            "assign-swap-malformed-locator-no-crash": {
                "KEYSET_MISMATCH", "N24", "N37", "N40", "N50", "TEXEL"},
        }
        if name in _exact_cofire:
            _synthetic_count = sum(1 for c, _, _ in issues if c == "SYNTHETIC")
            assert _synthetic_count == (0 if tier == "entry" else 1), \
                f"{name}: SYNTHETIC count {_synthetic_count} != expected issues={issues}"
            _codes_exact = {c for c, _, _ in issues if c != "SYNTHETIC"}
            assert _codes_exact == _exact_cofire[name], \
                f"{name}: exact cofire set {_codes_exact} != {_exact_cofire[name]} issues={issues}"
        assert EXIT[got] == (EXIT[r["migration_verdict"]] if tier == "migration"
                             else r["exit_entry"] if tier == "entry" else r["exit_schema"])
        _expected_lines = {ln for ln, cs in _sites.items() if code in cs}
        _cofire = sorted(_touched - _expected_lines)
        _missing = sorted(_expected_lines - _touched)
        assert _expected_lines & _touched, f"{name}: caught_by {code} emission line not touched expected={sorted(_expected_lines)} touched={sorted(_touched)}"
        # v3.8 sec17 per-fixture account unit = (code,line) PAIR (fat dog
        # id3573-2): a line touched for code A does not cover code B's site
        # on the same line. Expected pairs are derived from caught_by (NOT a
        # pre-declared allow-set), so cofire/untouched are reported, not
        # asserted away -- coverage cell stays inconclusive (sec17, id3572-3
        # second option, stated explicitly; backfilling allow-sets from the
        # run would be tautological, id3573-2).
        _touched_pairs = {(c, ln) for ln in _touched for c in _sites.get(ln, ())}
        _expected_pairs = {(code, ln) for ln in _expected_lines}
        assert _expected_pairs & _touched_pairs
        _all_touched_pairs.update(_touched_pairs)
        _all_sites.update({(c, ln) for ln, cs in _sites.items() for c in cs})
        if tier == "entry" and name.startswith("declared-"):
            assert r["schema_consistent"] == "pass" and r["overall_verdict"] == "inconclusive" and not r["entry_ready_bool"], r
        print(f"{name}: verdict={got} caught_by={code} exit={EXIT[got]} mutation_diff={','.join(diff)} "
              f"emission_touched={sorted(_touched)} expected_lines={sorted(_expected_lines)} "
              f"cofire_lines={_cofire} expected_untouched={_missing} "
              f"touched_pairs={sorted(_touched_pairs)} cofire_pairs={sorted(_touched_pairs - _expected_pairs)}")
    # v3.8 declared absence semantics (id3565-2): three properties asserted
    # directly (positive/absence claims the negative-fixture harness cannot
    # express). Real-baseline mode so SYNTHETIC forcing does not mask overall.
    def _real(pkg):
        pkg["synthetic"] = False
        pkg["meta"]["package_kind"] = "real_baseline"
        pkg["meta"]["anchor_package_kind"] = "real_baseline"
        return pkg
    _shared_pair = _real(copy.deepcopy(base))  # grid4c: co-owners of one pair pass
    _shared_pair["assignment"][1].update(
        expected_new_guid=_shared_pair["assignment"][0]["expected_new_guid"],
        expected_material_property_hash=_shared_pair["assignment"][0]["expected_material_property_hash"])
    _shared_pair["manifest"][1].update(
        new_material_guid=_shared_pair["manifest"][0]["new_material_guid"],
        material_property_hash=_shared_pair["manifest"][0]["material_property_hash"])
    _shared_pair["manifest"][1]["rollback_ref"] = (
        f"snap1:{locator_hash(_shared_pair['manifest'][1])}:"
        f"{assignment_row_hash(_shared_pair['manifest'][1], _shared_pair['assignment'][1])}")
    _shared_pair["meta"]["assignment_anchor"]["assignment_sha256"] = assignment_package_hash(_shared_pair["assignment"])
    _shared_pair["meta"]["assignment_sha256"] = _shared_pair["meta"]["assignment_anchor"]["assignment_sha256"]
    _shared_pair["frozen_hashes"]["assignment_sha256"] = _shared_pair["meta"]["assignment_sha256"]
    _r = validate(_shared_pair)
    assert not any(c == "ASSIGN_SWAP" for c, _, _ in _r["schema_issues"]), _r
    print("assign-swap-shared-pair-coowners: two locators legitimately expect same "
          "(GUID,property) pair -> no ASSIGN_SWAP [special assert]")
    _abs = _real(copy.deepcopy(base))
    _abs.update(geometry_samples=[])
    _abs["meta"].update(geometry_samples_bound_ref=None)
    _r = validate(_abs)
    assert "GEOM_SAMPLES_DECLARED" not in _r["declared_cap_codes"], _r
    assert _r["overall_verdict"] == "pass" and _r["entry_ready_bool"], _r
    print("declared-absence-no-cap: geometry_samples empty + bound_ref absent -> "
          "GEOM_SAMPLES_DECLARED absent, overall=pass [special assert, not a negative fixture]")
    _pres = _real(copy.deepcopy(base))
    _pres.update(geometry_samples=["0.1234"])
    _pres["meta"].update(geometry_samples_bound_ref=None)
    _r = validate(_pres)
    assert "GEOM_SAMPLES_DECLARED" in _r["declared_cap_codes"], _r
    assert _r["schema_consistent"] == "pass" and _r["overall_verdict"] == "inconclusive" \
        and not _r["entry_ready_bool"], _r
    print("declared-present-unclosed-caps: geometry_samples present + bound_ref absent -> "
          "GEOM_SAMPLES_DECLARED caps overall=inconclusive [special assert]")
    _prec = _real(copy.deepcopy(base))
    _prec["manifest"][0].update(new_material_guid="")
    _prec.update(geometry_samples=["0.1234"])
    _prec["meta"].update(geometry_samples_bound_ref=None)
    _r = validate(_prec)
    assert "GEOM_SAMPLES_DECLARED" in _r["declared_cap_codes"], _r
    assert _r["overall_verdict"] == "fail" and _r["exit_overall"] == 2, _r
    print("declared-precedence: row fail + declared cap inconclusive -> overall=fail exit=2 "
          "(fail > inconclusive > pass) [special assert]")
    print("cofire sole-fail account (id3597-2): precedence=N4 sole-fail "
          "(+GEOM_SAMPLES_DECLARED inconclusive cap only); guid-format-exclusion="
          "GUID_FORMAT sole-fail; rollback N24 sole-fail via fixture N24@561, "
          "suffix branch@565 structural cofire N40 (assignment absent); "
          "ASSIGN_SWAP structural cofire N5/N22/N45/N40 (see fixture comment), "
          "no sole-fail fixture possible without changing checker semantics; "
          "documented cofire exceptions exact-set asserted (id3616-2): "
          "rollback {N24,N40}, assign-swap-nonreplace {ASSIGN_SWAP,N5}, "
          "material-variant-swap {ASSIGN_SWAP,N45}, malformed-locator "
          "{KEYSET_MISMATCH,N24,N37,N40,N50,TEXEL}")
    _untouched_pairs = sorted(_all_sites - _all_touched_pairs)
    _eight = ("BAKE_COND", "BAKE_REOPEN", "CENSUS_META", "ENTRY_ROUTE",
              "EVIDENCE", "META", "SLOT_DIM", "TEXEL")
    print(f"per-fixture pair account (A unit=code x line): static_sites={len(_all_sites)} "
          f"touched_pairs={len(_all_touched_pairs & _all_sites)} untouched_pairs={len(_untouched_pairs)}")
    print(f"untouched (code,line) pairs: {_untouched_pairs}")
    print("8-code station account: " + "; ".join(
        f"{c} untouched_sites={[ln for cc, ln in _untouched_pairs if cc == c]}" for c in _eight))
    print("coverage verdict: INCONCLUSIVE (explicit, id3572-3 second option): expected "
          "pairs derive from caught_by, no pre-declared per-fixture allow-set is asserted; "
          "pair account is a distinguishable ledger, not a coverage proof")
    print("missing-number accounting: N9 deprecated (no fixture, cross-class -> N23, see N9-deprecated/N23); "
          "N8+N60 share one fixture (not two independent); N12 caught_by=N11 (shared code); "
          "coverage = actual fixture count below, NOT N1-N62 full coverage")
    from collections import Counter
    _codes = Counter(code for _, _, code, _, _, _ in cases)
    _shared = {c: n for c, n in sorted(_codes.items()) if n > 1}
    _effective = len(_codes)  # one cell per unique caught_by; deprecated/shared deducted
    print(f"effective independent cells: fixtures={len(cases)} unique_caught_by={len(_codes)} "
          f"shared_code_extra={len(cases) - len(_codes)} shared={_shared} "
          f"effective_independent_cells={_effective}")
    print("fixture count != coverage cells; N9 deprecated (no fixture), N8/N60 one shared "
          "fixture; the v3.4 fixture count 78 colliding with the overall ledger 78/1/5 "
          "was a naming coincidence, not the same account")
    print(f"selftest PASS: positive synthetic + {len(cases)} negative fixtures "
          f"(verdict+caught_by+exit triple-checked), effective independent cells={_effective}")
    return 0


if __name__ == "__main__":
    if "--selftest" in sys.argv:
        sys.exit(selftest())
    print("usage: --selftest (CSV package loader lands after red/fat dog v3 review)")
