#!/usr/bin/env python3
"""Evidence-pack checker for 《除雪山村》 sample / gate deliveries.

Implements the machine-checkable parts of spec §11.8
(docs/SNOW-VILLAGE-SPEC-v1.md) so a delivery is judged on evidence,
not on claims:

1. Same-build-hash rule: every file in the pack shares one
   ``<hash>_`` prefix; the build-hash file must contain that hash.
2. G7 log completeness: ``<hash>_g7_perf.log`` must carry every
   checklist field from §11.8 (missing one field = incomplete).
3. Frame metrics recomputed from the raw per-frame CSV with the
   §11.8 definitions (rAF delta, nearest-rank p95, 1% low from the
   slowest ceil(0.01n) frames, average FPS = n / total seconds,
   hitch counts >50ms / >100ms). Numbers claimed in the log are
   cross-checked when present in ``key=value`` form.
4. Asset manifest completeness: required columns present, source +
   license URLs present, and (with --assets-dir, required whenever a
   manifest is given) two-way coverage: every manifest row's file
   exists under the assets dir with actual size == stated bytes, no
   duplicate rows, and no orphan asset files missing from the manifest.
   Unity ``*.meta`` sidecar files are excluded from coverage: they are
   editor metadata with no source/license meaning, so they must not be
   listed in the manifest and are not counted as orphans. This lets
   --assets-dir point straight at a Unity Assets folder.

What this tool deliberately does NOT judge: realism / art quality.
That stays a human-side comparison of sample screenshots against
the art bible reference (G3). A green run here is necessary, not
sufficient.

Usage:
    python3 tools/check_evidence_pack.py --evidence-dir SnowVillage/evidence --hash <hash>
    python3 tools/check_evidence_pack.py --selftest

Exit code 0 = all checks pass, 1 = at least one failure.
"""

import argparse
import csv
import io
import json
import math
import os
import re
import sys
import tempfile

# §11.8 G7 log checklist. Each entry: (field label, accepted key aliases).
# Log lines are expected as ``key: value`` or ``key=value``; matching is
# case-insensitive and ignores spaces/underscores/hyphens in the key.
G7_REQUIRED_FIELDS = [
    ("build commit hash", ["build_commit", "commit", "build_hash", "hash"]),
    ("Unity version", ["unity_version", "unity"]),
    ("target device", ["target_device", "device", "machine"]),
    ("OS + browser version", ["os_browser", "os", "browser"]),
    ("graphics backend", ["graphics_backend", "backend", "webgl", "webgpu"]),
    ("GPU model (if obtainable)", ["gpu"]),
    ("power source (plugged/battery)", ["power", "plugged", "battery"]),
    ("device hot before measuring", ["device_hot", "thermal_state", "hot_before"]),
    ("resolution CSS + backing store / DPR", ["resolution", "dpr", "backing_store"]),
    ("fullscreen + pointer lock state", ["fullscreen", "pointer_lock"]),
    ("display refresh rate", ["refresh_rate", "hz"]),
    ("vsync state", ["vsync"]),
    ("quality preset", ["quality_preset", "quality", "preset"]),
    ("shadow / AA settings", ["shadows_aa", "shadows", "aa", "antialiasing"]),
    ("particles + post-processing enabled", ["particles_post", "particles", "post_processing", "postprocessing"]),
    ("scene (sample street / expanded map)", ["scene"]),
    ("snow cell count", ["snow_cells", "snow_cell_count", "cells"]),
    ("cleared ratio", ["cleared_ratio", "cleared", "clear_ratio"]),
    ("NPC / automation state", ["npc_state", "npc", "automation"]),
    ("NPC seed", ["npc_seed", "seed"]),
    ("state freeze method (or start/end + delta)", ["state_freeze", "freeze", "freeze_method"]),
    ("fixed route / static viewpoint coords or script version",
     ["route", "viewpoint", "route_script", "camera"]),
    ("cold-cache transfer bytes (compressed)", ["cold_cache_bytes", "transfer_bytes", "compressed_bytes"]),
    ("decompressed size bytes", ["decompressed_bytes", "uncompressed_bytes"]),
    ("cold-cache to first interactive seconds", ["first_interactive_s", "first_interactive", "tti_s"]),
    ("cold-cache clearing method", ["cold_cache_method", "cache_clear", "cache_method"]),
    ("texture memory (snapshot + peak, source field named)",
     ["texture_memory", "texture_mem"]),
    ("draw calls (snapshot + peak, source field named)", ["draw_calls", "drawcalls"]),
    ("fullscreen / pointer-lock re-entry check", ["fullscreen_check", "pointer_lock_reentry"]),
]

# §11.8 manifest columns.
MANIFEST_REQUIRED_COLUMNS = [
    "asset", "file", "source_url", "download_date",
    "license_url", "bytes", "resolution",
]
MANIFEST_COLUMN_ALIASES = {
    "asset": ["asset", "asset_name", "name"],
    "file": ["file", "filename", "file_name", "path"],
    "source_url": ["source_url", "source", "url"],
    "download_date": ["download_date", "date", "downloaded"],
    "license_url": ["license_url", "license", "licence_url", "licence"],
    "bytes": ["bytes", "actual_bytes", "size_bytes", "size"],
    "resolution": ["resolution", "res"],
}


def norm_key(k):
    return re.sub(r"[\s\-]+", "_", k.strip().lower())


def parse_key_values(text):
    """Parse ``key: value`` / ``key=value`` lines into a normalized dict."""
    out = {}
    for line in text.splitlines():
        m = re.match(r"\s*([A-Za-z][A-Za-z0-9 _\-/]*?)\s*[:=]\s*(.+?)\s*$", line)
        if m:
            out[norm_key(m.group(1))] = m.group(2)
    return out


def frame_metrics(frame_ms):
    """§11.8 metric definitions. frame_ms = rAF deltas in milliseconds."""
    n = len(frame_ms)
    if n == 0:
        raise ValueError("no frames")
    ordered = sorted(frame_ms)
    p95 = ordered[math.ceil(0.95 * n) - 1]
    k = math.ceil(0.01 * n)
    slowest = ordered[n - k:]
    one_pct_low = 1000.0 / (sum(slowest) / k)
    total_s = sum(frame_ms) / 1000.0
    avg_fps = n / total_s
    return {
        "frames": n,
        "avg_fps": avg_fps,
        "p95_frame_ms": p95,
        "one_pct_low_fps": one_pct_low,
        "hitch_gt50ms": sum(1 for f in frame_ms if f > 50),
        "hitch_gt100ms": sum(1 for f in frame_ms if f > 100),
    }


def read_frame_csv(path):
    """Read a per-frame CSV. Accepts a header naming the ms column
    (frame_ms / delta_ms / ms) or a bare single column of numbers."""
    with open(path, newline="", encoding="utf-8") as fh:
        rows = [r for r in csv.reader(fh) if r and any(c.strip() for c in r)]
    if not rows:
        raise ValueError("empty CSV")
    col = 0
    first = [c.strip().lower() for c in rows[0]]
    for name in ("frame_ms", "delta_ms", "raf_delta_ms", "ms", "frame_time_ms"):
        if name in first:
            col = first.index(name)
            rows = rows[1:]
            break
    else:
        # No recognized header: if first row is non-numeric, it is a header
        # we cannot interpret -> fail loudly instead of guessing a column.
        try:
            float(rows[0][0])
        except ValueError:
            raise ValueError(f"unrecognized CSV header: {rows[0]}")
    values = []
    for r in rows:
        values.append(float(r[col]))
    if any(v <= 0 for v in values):
        raise ValueError("frame times must be > 0 ms")
    return values


def check_manifest(path, failures, notes, assets_dir=None):
    with open(path, encoding="utf-8") as fh:
        text = fh.read()
    rows = None
    if path.endswith(".json"):
        data = json.loads(text)
        rows = data if isinstance(data, list) else data.get("assets", [])
        rows = [{norm_key(str(k)): v for k, v in r.items()} for r in rows]
    else:
        reader = csv.DictReader(io.StringIO(text))
        if reader.fieldnames is None:
            failures.append(f"manifest {path}: no header row")
            return
        rows = [{norm_key(k): v for k, v in r.items() if k} for r in reader]
    if not rows:
        failures.append(f"manifest {path}: zero asset rows (coverage cannot be 100%)")
        return
    for i, row in enumerate(rows, 1):
        for col in MANIFEST_REQUIRED_COLUMNS:
            value = None
            for alias in MANIFEST_COLUMN_ALIASES[col]:
                if alias in row and str(row[alias]).strip() != "":
                    value = row[alias]
                    break
            if value is None:
                failures.append(f"manifest row {i}: missing/empty '{col}'")
                continue
            if col == "bytes":
                try:
                    b = int(str(value).replace(",", ""))
                except ValueError:
                    failures.append(f"manifest row {i}: bytes not an integer: {value!r} "
                                    "(estimates do not close a gate)")
                    continue
                if b <= 0:
                    failures.append(f"manifest row {i}: bytes must be > 0, got {b}")
            if col in ("source_url", "license_url"):
                if not str(value).strip().startswith(("http://", "https://")):
                    failures.append(f"manifest row {i}: {col} is not a URL: {value!r}")
    # Two-way coverage against the delivered asset files. Without an
    # assets dir this is NOT checked, and that must fail, not pass
    # quietly: a green run must not be misread as 100% coverage.
    if not assets_dir:
        failures.append("manifest given but no --assets-dir: file existence, "
                        "actual bytes and orphan coverage NOT checked")
    elif not os.path.isdir(assets_dir):
        failures.append(f"assets dir not found: {assets_dir}")
    else:
        delivered = {}
        meta_excluded = 0
        for root, _dirs, names in os.walk(assets_dir):
            for name in names:
                # Unity .meta sidecars: editor metadata, not assets.
                # Excluded from coverage (see module docstring); a
                # manifest row naming one fails as file-not-found.
                if name.lower().endswith(".meta"):
                    meta_excluded += 1
                    continue
                full = os.path.join(root, name)
                if os.path.abspath(full) == os.path.abspath(path):
                    continue
                rel = os.path.relpath(full, assets_dir)
                delivered[rel] = full
        listed = {}
        for i, row in enumerate(rows, 1):
            fname = None
            for alias in MANIFEST_COLUMN_ALIASES["file"]:
                if alias in row and str(row[alias]).strip():
                    fname = str(row[alias]).strip()
                    break
            if not fname:
                continue
            # Match by relative path, else by unique basename.
            rel = fname if fname in delivered else None
            if rel is None:
                by_base = [r for r in delivered if os.path.basename(r) == os.path.basename(fname)]
                rel = by_base[0] if len(by_base) == 1 else None
            if rel is None:
                failures.append(f"manifest row {i}: file not found under {assets_dir}: {fname}")
                continue
            if rel in listed:
                failures.append(f"manifest row {i}: duplicate listing of {rel} "
                                f"(first at row {listed[rel]})")
                continue
            listed[rel] = i
            actual = os.path.getsize(delivered[rel])
            stated = None
            for alias in MANIFEST_COLUMN_ALIASES["bytes"]:
                if alias in row and str(row[alias]).strip():
                    try:
                        stated = int(str(row[alias]).replace(",", ""))
                    except ValueError:
                        stated = None
                    break
            if stated is not None and stated != actual:
                failures.append(f"manifest row {i}: bytes={stated} but {rel} is "
                                f"{actual} bytes on disk")
        for rel in sorted(set(delivered) - set(listed)):
            failures.append(f"orphan asset file not in manifest: {rel}")
        notes.append(f"manifest coverage: {len(listed)}/{len(delivered)} delivered "
                     f"file(s) listed, sizes verified"
                     + (f"; {meta_excluded} Unity .meta sidecar(s) excluded"
                        if meta_excluded else ""))
    notes.append(f"manifest {os.path.basename(path)}: {len(rows)} asset row(s) checked")


def check_pack(evidence_dir, build_hash, manifest_path=None, assets_dir=None):
    failures, notes = [], []
    prefix = build_hash + "_"
    if not os.path.isdir(evidence_dir):
        return [f"evidence dir not found: {evidence_dir}"], notes
    files = sorted(os.listdir(evidence_dir))
    pack = [f for f in files if f.startswith(prefix)]
    if not pack:
        failures.append(f"no files with prefix '{prefix}' in {evidence_dir}")
        return failures, notes
    notes.append(f"pack files ({len(pack)}): {', '.join(pack)}")

    # 1. build-hash file present and actually contains the hash.
    hash_file = prefix + "build-hash.txt"
    if hash_file not in pack:
        failures.append(f"missing {hash_file}")
    else:
        with open(os.path.join(evidence_dir, hash_file), encoding="utf-8") as fh:
            if build_hash not in fh.read():
                failures.append(f"{hash_file} does not contain hash {build_hash}")

    # 2. G7 log completeness.
    g7_file = prefix + "g7_perf.log"
    claimed = {}
    if g7_file not in pack:
        failures.append(f"missing {g7_file} (G7 evidence incomplete)")
    else:
        with open(os.path.join(evidence_dir, g7_file), encoding="utf-8") as fh:
            claimed = parse_key_values(fh.read())
        placeholders = {"x", "tbd", "unknown", "n/a", "na", "-", "?", "todo", "none", "null"}
        for label, aliases in G7_REQUIRED_FIELDS:
            vals = [claimed[a].strip() for a in aliases if a in claimed and claimed[a].strip()]
            if not vals:
                failures.append(f"G7 log missing field: {label} "
                                f"(accepted keys: {', '.join(aliases)})")
            elif all(v.lower() in placeholders for v in vals):
                failures.append(f"G7 log field is placeholder, not data: {label} = {vals[0]!r}")

    # 3. Raw frame CSV: recompute metrics, cross-check claimed numbers.
    csv_files = [f for f in pack if f.endswith(".csv")]
    if not csv_files:
        failures.append("missing raw per-frame CSV (<hash>_*.csv) — "
                        "§11.8 requires raw frame data beside the log")
    for name in csv_files:
        try:
            frames = read_frame_csv(os.path.join(evidence_dir, name))
        except (ValueError, IndexError) as e:
            failures.append(f"{name}: {e}")
            continue
        m = frame_metrics(frames)
        notes.append(
            f"{name}: frames={m['frames']} avg_fps={m['avg_fps']:.2f} "
            f"p95={m['p95_frame_ms']:.2f}ms 1%low={m['one_pct_low_fps']:.2f}fps "
            f"hitch>50ms={m['hitch_gt50ms']} hitch>100ms={m['hitch_gt100ms']}")
        for key in ("avg_fps", "p95_frame_ms", "one_pct_low_fps",
                    "hitch_gt50ms", "hitch_gt100ms"):
            if key not in claimed:
                failures.append(f"G7 log missing claimed {key}= (required for "
                                "cross-check against the raw CSV)")
        for key, recomputed, tol in [
            ("avg_fps", m["avg_fps"], 0.5),
            ("p95_frame_ms", m["p95_frame_ms"], 0.5),
            ("one_pct_low_fps", m["one_pct_low_fps"], 0.5),
        ]:
            if key in claimed:
                try:
                    stated = float(re.search(r"[\d.]+", claimed[key]).group())
                except (ValueError, AttributeError):
                    failures.append(f"G7 log {key} not numeric: {claimed[key]!r}")
                    continue
                if abs(stated - recomputed) > tol:
                    failures.append(
                        f"G7 log {key}={stated} but CSV recomputes {recomputed:.2f} "
                        f"(tolerance {tol}) — log and raw data disagree")

        for key, recomputed in [("hitch_gt50ms", m["hitch_gt50ms"]),
                                ("hitch_gt100ms", m["hitch_gt100ms"])]:
            if key in claimed:
                try:
                    stated = int(float(re.search(r"[\d.]+", claimed[key]).group()))
                except (ValueError, AttributeError):
                    failures.append(f"G7 log {key} not numeric: {claimed[key]!r}")
                    continue
                if stated != recomputed:
                    failures.append(f"G7 log {key}={stated} but CSV recomputes "
                                    f"{recomputed} — log and raw data disagree")

    # 4. Manifest.
    if manifest_path:
        if not os.path.isfile(manifest_path):
            failures.append(f"manifest not found: {manifest_path}")
        else:
            check_manifest(manifest_path, failures, notes, assets_dir)
    else:
        failures.append("INCOMPLETE: no --manifest given, G3 coverage NOT "
                        "checked — a pack without a manifest cannot PASS")

    return failures, notes


def selftest():
    """Synthetic pack: one complete (must pass, including Unity .meta
    sidecars beside the asset), then break it nine ways (must fail
    each). Proves the checker catches gaps."""
    ok = True
    with tempfile.TemporaryDirectory() as d:
        h = "deadbeef1234"
        with open(os.path.join(d, h + "_build-hash.txt"), "w") as fh:
            fh.write(f"wasm sha256: {h}aaaa\n")
        frames = [16.7] * 990 + [33.3] * 9 + [120.0]
        m = frame_metrics(frames)
        lines = []
        for _label, aliases in G7_REQUIRED_FIELDS:
            lines.append(f"{aliases[0]}: filled")
        lines += [f"avg_fps={m['avg_fps']:.2f}",
                  f"p95_frame_ms={m['p95_frame_ms']:.2f}",
                  f"one_pct_low_fps={m['one_pct_low_fps']:.2f}",
                  f"hitch_gt50ms={m['hitch_gt50ms']}",
                  f"hitch_gt100ms={m['hitch_gt100ms']}"]
        with open(os.path.join(d, h + "_g7_perf.log"), "w") as fh:
            fh.write("\n".join(lines) + "\n")
        with open(os.path.join(d, h + "_frames.csv"), "w") as fh:
            fh.write("frame_ms\n" + "\n".join(str(f) for f in frames) + "\n")
        assets = os.path.join(d, "assets")
        os.makedirs(assets)
        with open(os.path.join(assets, "snow_diffuse.jpg"), "wb") as fh:
            fh.write(b"x" * 325497)
        # Unity sidecars (asset .meta + folder .meta) must be excluded
        # from coverage, not reported as orphans.
        for meta in ("snow_diffuse.jpg.meta", "Textures.meta"):
            with open(os.path.join(assets, meta), "w") as fh:
                fh.write("fileFormatVersion: 2\nguid: 0123456789abcdef\n")
        manifest = os.path.join(d, "manifest.csv")
        good_manifest = ("asset,file,source_url,download_date,license_url,bytes,resolution\n"
                         "snow_02,snow_diffuse.jpg,https://polyhaven.com/a/snow_02,"
                         "2026-12-24,https://polyhaven.com/license,325497,1K\n")
        with open(manifest, "w") as fh:
            fh.write(good_manifest)

        failures, _ = check_pack(d, h, manifest, assets)
        print("selftest complete pack:", "PASS" if not failures else f"FAIL {failures}")
        ok &= not failures

        # Break 1: drop a G7 field.
        with open(os.path.join(d, h + "_g7_perf.log"), "w") as fh:
            fh.write("\n".join(l for l in lines if not l.startswith("vsync")) + "\n")
        failures, _ = check_pack(d, h, manifest, assets)
        hit = any("vsync" in f for f in failures)
        print("selftest missing vsync caught:", "PASS" if hit else "FAIL")
        ok &= hit

        # Break 2: log claims fps the CSV does not support.
        with open(os.path.join(d, h + "_g7_perf.log"), "w") as fh:
            fh.write("\n".join(lines).replace(
                f"avg_fps={m['avg_fps']:.2f}", "avg_fps=999") + "\n")
        failures, _ = check_pack(d, h, manifest, assets)
        hit = any("disagree" in f for f in failures)
        print("selftest inflated avg_fps caught:", "PASS" if hit else "FAIL")
        ok &= hit

        # Break 3: manifest with estimated (non-integer) bytes + missing license.
        with open(manifest, "w") as fh:
            fh.write("asset,file,source_url,download_date,license_url,bytes,resolution\n")
            fh.write("snow_02,snow.jpg,https://polyhaven.com/a/snow_02,2026-12-24,,~1.5MB,1K\n")
        failures, _ = check_pack(d, h, manifest, assets)
        hit = any("license_url" in f for f in failures) and \
            any("bytes" in f for f in failures)
        print("selftest manifest gaps caught:", "PASS" if hit else f"FAIL {failures}")
        ok &= hit
        # Break 4: manifest bytes disagree with the file on disk.
        with open(os.path.join(d, h + "_g7_perf.log"), "w") as fh:
            fh.write("\n".join(lines) + "\n")
        with open(manifest, "w") as fh:
            fh.write(good_manifest.replace(",325497,", ",999,"))
        failures, _ = check_pack(d, h, manifest, assets)
        hit = any("on disk" in f for f in failures)
        print("selftest bytes-vs-disk caught:", "PASS" if hit else "FAIL")
        ok &= hit

        # Break 5: orphan asset file not listed in the manifest.
        with open(manifest, "w") as fh:
            fh.write(good_manifest)
        with open(os.path.join(assets, "orphan.png"), "wb") as fh:
            fh.write(b"y" * 10)
        failures, _ = check_pack(d, h, manifest, assets)
        hit = any("orphan" in f for f in failures)
        print("selftest orphan file caught:", "PASS" if hit else "FAIL")
        ok &= hit
        os.remove(os.path.join(assets, "orphan.png"))

        # Break 6: inflated p95 / 1% low / hitch claims vs the CSV.
        bad = "\n".join(lines).replace(
            f"p95_frame_ms={m['p95_frame_ms']:.2f}", "p95_frame_ms=1.0").replace(
            f"one_pct_low_fps={m['one_pct_low_fps']:.2f}", "one_pct_low_fps=999").replace(
            f"hitch_gt50ms={m['hitch_gt50ms']}", "hitch_gt50ms=0")
        with open(os.path.join(d, h + "_g7_perf.log"), "w") as fh:
            fh.write(bad + "\n")
        failures, _ = check_pack(d, h, manifest, assets)
        hit = all(any(k in f for f in failures)
                  for k in ("p95_frame_ms", "one_pct_low_fps", "hitch_gt50ms"))
        print("selftest inflated p95/1%low/hitch caught:", "PASS" if hit else "FAIL")
        ok &= hit

        # Break 7: no manifest at all must not PASS.
        failures, _ = check_pack(d, h)
        hit = any("INCOMPLETE" in f for f in failures)
        print("selftest no-manifest incomplete:", "PASS" if hit else "FAIL")
        ok &= hit

        # Break 8: claimed metrics omitted from the log.
        with open(os.path.join(d, h + "_g7_perf.log"), "w") as fh:
            fh.write("\n".join(l for l in lines if "=" not in l) + "\n")
        failures, _ = check_pack(d, h, manifest, assets)
        hit = any("missing claimed avg_fps" in f for f in failures)
        print("selftest missing claimed metrics caught:", "PASS" if hit else "FAIL")
        ok &= hit

        # Break 9: placeholder field values.
        with open(os.path.join(d, h + "_g7_perf.log"), "w") as fh:
            fh.write("\n".join(lines).replace("vsync: filled", "vsync: TBD") + "\n")
        failures, _ = check_pack(d, h, manifest, assets)
        hit = any("placeholder" in f for f in failures)
        print("selftest placeholder caught:", "PASS" if hit else "FAIL")
        ok &= hit

    print("selftest:", "ALL PASS" if ok else "FAILURES PRESENT")
    return 0 if ok else 1


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--evidence-dir", default="SnowVillage/evidence")
    ap.add_argument("--hash", dest="build_hash", help="build hash prefix, e.g. a073065c6d89")
    ap.add_argument("--manifest", help="asset manifest CSV/JSON to verify (G3 coverage)")
    ap.add_argument("--assets-dir", help="delivered asset files dir (may be a Unity "
                    "Assets folder; *.meta sidecars are excluded); required with "
                    "--manifest for existence/bytes/orphan coverage")
    ap.add_argument("--selftest", action="store_true")
    args = ap.parse_args()
    if args.selftest:
        return selftest()
    if not args.build_hash:
        ap.error("--hash is required unless --selftest")
    failures, notes = check_pack(args.evidence_dir, args.build_hash, args.manifest, args.assets_dir)
    for n in notes:
        print("note:", n)
    for f in failures:
        print("FAIL:", f)
    print("RESULT:", "PASS" if not failures else f"FAIL ({len(failures)} problem(s))")
    return 0 if not failures else 1


if __name__ == "__main__":
    sys.exit(main())
