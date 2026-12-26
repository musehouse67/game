#!/usr/bin/env python3
"""Negative-test harness for second-round isolated evidence.

Covers checklist cells 0.5, 1.6/8.4, 2.3, 3.6, 3.13, 3.14, 3.17/3.18,
3.19, 3.20, 3.21, 4.4/8.3, 5.2, 5.6, 9.6/9.8 (see checklist-b0639af.md).

Interfaces used are exactly those in INTERFACE.md:
  builder : python3 -B fetch_textures_v2.py --output-root DIR --checklist FILE
            [--baseline-manifest FILE | --init-no-baseline]
            [--run-date YYYY-MM-DD] [--update-baseline] [--grace-seconds N]
            env FETCH_TEX_PLATFORM / FETCH_TEX_DOWNLOAD_FIXTURE_DIR /
            FETCH_TEX_KILL_AFTER
  verifier: PYTHONHASHSEED=0 LC_ALL=C.UTF-8 python3 -I -B verify_generation.py
            --output-root DIR --builder-source FILE [--checklist FILE]
            [--race-retries N] [--race-interval S]
            stdout one JSON object, exit 0 pass / 1 fail / 2 inconclusive.

Isolation: every test root lives under negtests/ next to this file
(btrfs, FS-allowlisted), except the tmpfs cell which deliberately uses
/tmp.  The real Assets/tex tree, the zip and any real pointer are never
touched: fixture bytes are copied OUT of Assets/Resources/tex (read-only
source) and the baseline manifest is copied into negtests/ before use.

Downloads are served from a local fixture dir (FETCH_TEX_DOWNLOAD_FIXTURE_DIR)
built by prepare_fixture(): for each of the 46 baseline entries it writes
  * the output filename            (e.g. wood_diff.jpg)
  * the downloadUrl basename       (e.g. brown_planks_05_diff_2k.jpg)
    with the same bytes (downloaded maps are copied verbatim to outputs),
  * a Poly Haven files-API JSON per slug, named both "<slug>" and
    "<slug>.json", shaped {kind: {res: {ext: {"url": downloadUrl}}}}
    as the original builder consumed it, in case the fixture hook also
    intercepts API lookups by basename.
If the builder's fixture interface does not match INTERFACE.md, the
affected tests report "inconclusive" with the builder's stderr tail
instead of being forced.

Each test returns result dicts {cell, name, expected, observed, result,
detail} with result in {pass, fail, inconclusive}.  main() runs all,
writes negtests/results.json and prints a summary table.
Exit code: 0 = all pass, 1 = any fail, 2 = inconclusive present, no fail.
"""
import argparse
import fcntl
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import time
import traceback
import unicodedata
from pathlib import Path
from urllib.parse import urlparse

EVIDENCE_DIR = Path(__file__).resolve().parent
NEG = EVIDENCE_DIR / "negtests"
BUILDER = EVIDENCE_DIR / "fetch_textures_v2.py"
VERIFIER = EVIDENCE_DIR / "verify_generation.py"
CHECKLIST = EVIDENCE_DIR / "checklist-b0639af.md"
BASELINE_SRC = Path(
    "~/workspace/mycelium-realistic-sample/evidence-v3/"
    "asset-manifest-rerun-2026-12-27.json").expanduser()
TEX_SRC = Path(
    "~/workspace/mycelium-realistic-sample/Assets/Resources/tex").expanduser()
RUN_DATE = "2026-12-27"          # matches baseline provenance dates
BUILDER_TIMEOUT = 600
VERIFIER_TIMEOUT = 300
LOCK_NAME = ".fetch-textures.lock"
POINTER_NAME = "pointer.json"


class Inconclusive(Exception):
    """Raised when a precondition/interface assumption does not hold."""


# ---------------------------------------------------------------- results
def result(cell, name, expected, observed, verdict, detail=""):
    assert verdict in ("pass", "fail", "inconclusive"), verdict
    return {"cell": cell, "name": name, "expected": expected,
            "observed": observed, "result": verdict, "detail": detail}


def tail(text, limit=600):
    text = (text or "").strip()
    return text[-limit:] if len(text) > limit else text


# ---------------------------------------------------------------- running
def base_env(fixture_dir=None, extra=None):
    env = dict(os.environ)
    env.pop("FETCH_TEX_PLATFORM", None)
    env.pop("FETCH_TEX_KILL_AFTER", None)
    env["PYTHONDONTWRITEBYTECODE"] = "1"
    if fixture_dir is not None:
        env["FETCH_TEX_DOWNLOAD_FIXTURE_DIR"] = str(fixture_dir)
    if extra:
        env.update({k: str(v) for k, v in extra.items()})
    return env


def run(cmd, env, timeout, cwd=None):
    """Run to completion; return dict with rc/stdout/stderr/timing."""
    start = time.time()
    try:
        p = subprocess.run(cmd, env=env, cwd=str(cwd or NEG),
                           stdout=subprocess.PIPE, stderr=subprocess.PIPE,
                           text=True, timeout=timeout)
        return {"rc": p.returncode, "stdout": p.stdout, "stderr": p.stderr,
                "start": start, "end": time.time()}
    except subprocess.TimeoutExpired as e:
        return {"rc": None, "stdout": e.stdout or "",
                "stderr": (e.stderr or "") + f"\n[harness] timeout {timeout}s",
                "start": start, "end": time.time()}


def builder_cmd(root, baseline=None, init_no_baseline=False, checklist=None,
                extra=()):
    cmd = [sys.executable, "-B", str(BUILDER),
           "--output-root", str(root),
           "--checklist", str(checklist or CHECKLIST),
           "--run-date", RUN_DATE]
    if init_no_baseline:
        cmd.append("--init-no-baseline")
    elif baseline is not None:
        cmd += ["--baseline-manifest", str(baseline)]
    cmd += list(extra)
    return cmd


def run_builder(root, fixture_dir, baseline=None, init_no_baseline=False,
                checklist=None, extra=(), env_extra=None):
    return run(builder_cmd(root, baseline, init_no_baseline, checklist, extra),
               base_env(fixture_dir, env_extra), BUILDER_TIMEOUT)


def run_verifier(root, extra=()):
    env = base_env()
    env["PYTHONHASHSEED"] = "0"
    env["LC_ALL"] = "C.UTF-8"
    cmd = [sys.executable, "-I", "-B", str(VERIFIER),
           "--output-root", str(root),
           "--builder-source", str(BUILDER),
           "--checklist", str(CHECKLIST),
           "--race-retries", "2", "--race-interval", "0.1"]
    cmd += list(extra)
    r = run(cmd, env, VERIFIER_TIMEOUT)
    r["json"] = parse_verifier_json(r["stdout"])
    r["verdict"] = (r["json"] or {}).get("verdict")
    return r


def parse_verifier_json(stdout):
    """Verifier stdout is one JSON object; tolerate stray lines around it."""
    for line in reversed((stdout or "").strip().splitlines()):
        line = line.strip()
        if line.startswith("{"):
            try:
                return json.loads(line)
            except ValueError:
                continue
    return None


def verifier_summary(r):
    checks = (r.get("json") or {}).get("checks")
    return (f"rc={r['rc']} verdict={r.get('verdict')!r} "
            f"checks={tail(json.dumps(checks, ensure_ascii=False), 400) if checks else None} "
            f"stderr={tail(r['stderr'], 200)!r}")


# ---------------------------------------------------------------- fs utils
def snapshot(path):
    """Recursive {relpath: (kind, size, sha256|linktarget)}; no mtimes."""
    path = Path(path)
    if not os.path.lexists(path):
        return {"<absent>": ("absent", 0, "")}
    out = {}

    def record(p, rel):
        st = os.lstat(p)
        if os.path.islink(p):
            out[rel] = ("symlink", st.st_size, os.readlink(p))
        elif os.path.isdir(p):
            out[rel] = ("dir", 0, "")
            for child in sorted(os.listdir(p)):
                record(p / child, f"{rel}/{child}" if rel != "." else child)
        elif os.path.isfile(p):
            h = hashlib.sha256()
            with open(p, "rb") as f:
                for chunk in iter(lambda: f.read(1 << 20), b""):
                    h.update(chunk)
            out[rel] = ("file", st.st_size, h.hexdigest())
        else:
            out[rel] = ("other", st.st_size, oct(st.st_mode))

    record(path, ".")
    return out


def snap_diff(before, after):
    diffs = []
    for key in sorted(set(before) | set(after)):
        if before.get(key) != after.get(key):
            diffs.append(f"{key}: {before.get(key)} -> {after.get(key)}")
    return diffs


def fresh_dir(name):
    """Empty dir negtests/<name>, removing any previous harness run's."""
    p = NEG / name
    if os.path.lexists(p):
        shutil.rmtree(p)
    p.mkdir(parents=True)
    return p


def fresh_root(name):
    """Path negtests/<name>/root, parent prepared, root itself absent."""
    return fresh_dir(name) / "root"


def generations(root):
    root = Path(root)
    if not root.is_dir():
        return []
    return sorted(p.name for p in root.iterdir()
                  if p.name.startswith("gen-") and p.is_dir()
                  and not p.is_symlink())


def read_pointer(root):
    p = Path(root) / POINTER_NAME
    return json.loads(p.read_text(encoding="utf-8"))


def current_gen_dir(root):
    ptr = read_pointer(root)
    return Path(root) / ("gen-" + ptr["generation_id"]), ptr


def root_has_generation(root):
    return bool(generations(root)) or (Path(root) / POINTER_NAME).exists()


def mount_fstype(path):
    """fstype of the mount containing path, via /proc/mounts longest match."""
    target = os.path.realpath(path)
    best, fstype = -1, None
    try:
        lines = Path("/proc/mounts").read_text().splitlines()
    except OSError:
        return None
    for line in lines:
        parts = line.split()
        if len(parts) < 3:
            continue
        mount = parts[1].replace("\\040", " ")
        if target == mount or target.startswith(mount.rstrip("/") + "/"):
            if len(mount) > best:
                best, fstype = len(mount), parts[2]
    return fstype


# ---------------------------------------------------------------- fixtures
def load_baseline_entries():
    data = json.loads(BASELINE_SRC.read_text(encoding="utf-8"))
    entries = data["files"]
    if len(entries) != 46:
        raise Inconclusive(
            f"baseline {BASELINE_SRC} has {len(entries)} files, expected 46")
    return entries


def prepare_baseline():
    dest = NEG / "baseline-manifest.json"
    shutil.copyfile(BASELINE_SRC, dest)   # read-only source, copy used
    return dest


def prepare_fixture(name="fixture-downloads", tamper_output=None):
    """Local download fixture; see module docstring for the layout.

    tamper_output: output filename whose bytes are flipped (both the
    output-name copy and the download-basename copy) for cell 2.3.
    """
    entries = load_baseline_entries()
    dest = fresh_dir(name)
    api = {}
    for e in entries:
        out_name = Path(e["file"]).name
        src = TEX_SRC / out_name
        if not src.is_file():
            raise Inconclusive(f"fixture source missing: {src}")
        data = src.read_bytes()
        if out_name == tamper_output:
            data = data[:-1] + bytes([data[-1] ^ 0xFF])
        (dest / out_name).write_bytes(data)
        url = e.get("downloadUrl") or ""
        if url:
            dl_name = Path(urlparse(url).path).name
            if dl_name and dl_name != out_name:
                (dest / dl_name).write_bytes(data)
            slug, parts = e.get("slug") or "", (e.get("map") or "").split()
            if slug and len(parts) == 3:
                kind, res, ext = parts
                api.setdefault(slug, {}).setdefault(kind, {}) \
                   .setdefault(res, {})[ext] = {"url": url}
    for slug, payload in api.items():
        text = json.dumps(payload)
        (dest / slug).write_text(text, encoding="utf-8")
        (dest / f"{slug}.json").write_text(text, encoding="utf-8")
    return dest


class Context:
    """Shared preconditions: fixture dir, baseline copy, base generation."""

    def __init__(self):
        self.fixture = None
        self.baseline = None
        self.base_root = None
        self.base_error = None
        self.setup_results = []

    def prepare(self):
        NEG.mkdir(parents=True, exist_ok=True)
        if not BUILDER.is_file():
            self.base_error = f"builder not present yet: {BUILDER}"
        if not CHECKLIST.is_file():
            self.base_error = f"checklist missing: {CHECKLIST}"
        try:
            self.baseline = prepare_baseline()
            self.fixture = prepare_fixture()
        except (Inconclusive, OSError, ValueError) as e:
            self.base_error = f"fixture/baseline preparation failed: {e}"
            return
        if self.base_error:
            return
        root = fresh_root("base")
        r = run_builder(root, self.fixture, baseline=self.baseline)
        if r["rc"] != 0 or not root_has_generation(root):
            self.base_error = (
                "base generation build failed (fixture interface may not "
                f"match INTERFACE.md): rc={r['rc']} "
                f"stderr={tail(r['stderr'])!r} stdout={tail(r['stdout'])!r}")
            self.setup_results.append(result(
                "setup", "base generation via download fixture",
                "builder exits 0 and publishes a generation",
                f"rc={r['rc']}", "inconclusive", self.base_error))
            return
        self.base_root = root
        obs = f"rc=0 generations={generations(root)}"
        verdict = "pass"
        if VERIFIER.is_file():
            v = run_verifier(root)
            obs += f"; verifier {verifier_summary(v)}"
            if v["verdict"] != "pass":
                verdict = "inconclusive"
                self.base_error = ("base generation built but verifier does "
                                   f"not pass it: {verifier_summary(v)}")
        else:
            obs += "; verifier not present yet, base not verifier-checked"
        self.setup_results.append(result(
            "setup", "base generation via download fixture",
            "builder exits 0, publishes generation, verifier passes it",
            obs, verdict, self.base_error or ""))

    def require_builder(self):
        if not BUILDER.is_file():
            raise Inconclusive(f"builder not present yet: {BUILDER}")
        if self.fixture is None or self.baseline is None:
            raise Inconclusive(self.base_error or "fixture not prepared")

    def require_verifier(self):
        if not VERIFIER.is_file():
            raise Inconclusive(f"verifier not present yet: {VERIFIER}")

    def require_base(self):
        self.require_builder()
        if self.base_root is None:
            raise Inconclusive(self.base_error or "no base generation")

    def copy_base(self, name):
        """Writable copy of the base root at negtests/<name>/root."""
        self.require_base()
        dest = fresh_dir(name) / "root"
        shutil.copytree(self.base_root, dest, symlinks=True)
        return dest


# ------------------------------------------------------------------- tests
def test_preflight_empty_license(ctx):
    """1.6/8.4: preflight rejects empty/blank/unknown license, pre-download.

    No CLI/env hook exists for this, so import the builder in an isolated
    subprocess and call preflight() directly.  sys.argv and the fixture
    env are set so that even an unguarded module-level main() would write
    only into the probe root; any such import side effect (or a missing
    preflight) makes the cell inconclusive rather than forced.
    """
    cell, name = "8.4/1.6", "preflight empty/blank/unknown license raises"
    expected = ("preflight([('x.jpg', lic, '')]) raises for lic in "
                "'', ' ', 'MIT', None; valid CC0 entry does not raise; "
                "import itself writes nothing")
    ctx.require_builder()
    probe = fresh_dir("preflight-probe")
    probe_root = probe / "root"
    code = (
        "import importlib.util, sys\n"
        f"sys.argv = [{str(BUILDER)!r}, '--output-root', {str(probe_root)!r},"
        f" '--checklist', {str(CHECKLIST)!r}, '--init-no-baseline']\n"
        f"spec = importlib.util.spec_from_file_location('builder', {str(BUILDER)!r})\n"
        "mod = importlib.util.module_from_spec(spec)\n"
        "spec.loader.exec_module(mod)\n"
        "print('IMPORT_OK')\n"
        "pf = getattr(mod, 'preflight', None)\n"
        "print('PREFLIGHT', 'present' if callable(pf) else 'missing')\n"
        "if callable(pf):\n"
        "    for lic in ['', ' ', 'MIT', None]:\n"
        "        try:\n"
        "            pf([('x.jpg', lic, '')])\n"
        "            print('NO_RAISE', repr(lic))\n"
        "        except BaseException as e:\n"
        "            print('RAISED', repr(lic), type(e).__name__)\n"
        "    try:\n"
        "        pf([('x.jpg', 'CC0 1.0', 'https://polyhaven.com/license')])\n"
        "        print('VALID_OK')\n"
        "    except BaseException as e:\n"
        "        print('VALID_RAISED', type(e).__name__, e)\n"
    )
    before = snapshot(probe)
    r = run([sys.executable, "-B", "-c", code],
            base_env(ctx.fixture), 180, cwd=probe)
    side_effects = snap_diff(before, snapshot(probe))
    out = r["stdout"]
    observed = (f"rc={r['rc']} stdout={tail(out, 400)!r} "
                f"stderr={tail(r['stderr'], 300)!r} "
                f"probe-tree changes={side_effects}")
    if "IMPORT_OK" not in out or "PREFLIGHT present" not in out:
        return [result(cell, name, expected, observed, "inconclusive",
                       "builder import failed/timed out or preflight() not "
                       "exposed; cannot probe without a CLI hook")]
    if side_effects:
        return [result(cell, name, expected, observed, "inconclusive",
                       "importing the builder had filesystem side effects "
                       "(unguarded main?); preflight result not trusted "
                       "as an isolated probe")]
    bad = [lic for lic in ("''", "' '", "'MIT'", "None")
           if f"RAISED {lic}" not in out]
    if bad or "VALID_OK" not in out:
        return [result(cell, name, expected, observed, "fail",
                       f"licenses not rejected: {bad}; "
                       f"valid entry ok: {'VALID_OK' in out}")]
    return [result(cell, name, expected, observed, "pass")]


def test_concurrent_lock(ctx):
    """3.13: flock single-writer lock. (a) pre-held lock blocks builder with
    zero writes; (b) two builders launched simultaneously on one root."""
    ctx.require_builder()
    results = []

    # (a) harness holds the flock itself: deterministic contention.
    root = fresh_root("lock-preheld")
    root.mkdir(parents=True)
    lock_path = root / LOCK_NAME
    lock_path.touch()
    before = snapshot(root)
    with open(lock_path, "r+b") as lock_fd:
        fcntl.flock(lock_fd, fcntl.LOCK_EX | fcntl.LOCK_NB)
        r = run_builder(root, ctx.fixture, baseline=ctx.baseline)
    diffs = snap_diff(before, snapshot(root))
    ok = r["rc"] not in (0, None) and not diffs
    results.append(result(
        "3.13", "pre-held flock blocks builder, zero writes",
        "builder exits non-zero; root snapshot (name/type/hash) unchanged",
        f"rc={r['rc']} diffs={diffs} stderr={tail(r['stderr'], 300)!r}",
        "pass" if ok else "fail"))

    # (b) true concurrency: both processes launched before either is waited.
    root = fresh_root("lock-concurrent")
    cmd = builder_cmd(root, baseline=ctx.baseline)
    env = base_env(ctx.fixture)
    procs, starts = [], []
    for _ in range(2):
        starts.append(time.time())
        procs.append(subprocess.Popen(
            cmd, env=env, cwd=str(NEG), stdout=subprocess.PIPE,
            stderr=subprocess.PIPE, text=True))
    runs = []
    for p, t0 in zip(procs, starts):
        try:
            so, se = p.communicate(timeout=BUILDER_TIMEOUT)
            rc = p.returncode
        except subprocess.TimeoutExpired:
            p.kill()
            so, se = p.communicate()
            rc = None
        runs.append({"rc": rc, "stdout": so, "stderr": se,
                     "start": t0, "end": time.time()})
    rcs = [r["rc"] for r in runs]
    obs = (f"rcs={rcs} generations={generations(root)} "
           f"pointer={'yes' if (root / POINTER_NAME).exists() else 'no'} "
           f"stderr={[tail(r['stderr'], 200) for r in runs]}")
    if sorted(rcs, key=lambda x: (x is None, x))[0] == 0 and \
            sum(1 for rc in rcs if rc == 0) == 1:
        verdict, detail = "pass", "exactly one run succeeded, other blocked"
        if VERIFIER.is_file():
            v = run_verifier(root)
            obs += f"; verifier {verifier_summary(v)}"
            if v["verdict"] != "pass":
                verdict = "fail"
                detail += "; surviving root does not verify"
    elif all(rc == 0 for rc in rcs):
        # Both succeeded: either they never overlapped at lock acquisition
        # (first finished before second tried) or the lock is broken.
        # Wall-clock overlap of the processes does not prove lock overlap.
        verdict = "inconclusive"
        detail = ("both runs exited 0; cannot prove they contended for the "
                  "lock (fixture build may be faster than process startup); "
                  "pre-held-flock subtest is the deterministic evidence")
        if VERIFIER.is_file():
            v = run_verifier(root)
            obs += f"; verifier {verifier_summary(v)}"
            if v["verdict"] != "pass":
                verdict = "fail"
                detail += "; root left inconsistent by concurrent runs"
    else:
        verdict = "fail"
        detail = "neither run succeeded on an uncontended-by-harness root"
    results.append(result(
        "3.13", "two builders launched simultaneously, same root",
        "exactly one succeeds; the other exits non-zero with zero writes",
        obs, verdict, detail))
    return results


def test_windows_mock(ctx):
    """3.14: FETCH_TEX_PLATFORM=win32 raises before any write."""
    ctx.require_builder()
    parent = fresh_dir("win32")
    root = parent / "root"
    pycache_before = (EVIDENCE_DIR / "__pycache__").exists()
    before = snapshot(parent)
    r = run_builder(root, ctx.fixture, baseline=ctx.baseline,
                    env_extra={"FETCH_TEX_PLATFORM": "win32"})
    diffs = snap_diff(before, snapshot(parent))
    pycache_after = (EVIDENCE_DIR / "__pycache__").exists()
    ok = r["rc"] not in (0, None) and not diffs and not root.exists()
    return [result(
        "3.14", "Windows platform mock raises, directory tree unchanged",
        "exit non-zero; no output root/lock/any file created "
        "(recursive name+type+hash snapshot identical)",
        f"rc={r['rc']} root_exists={root.exists()} diffs={diffs} "
        f"__pycache__ before={pycache_before} after={pycache_after} "
        f"stderr={tail(r['stderr'], 300)!r}",
        "pass" if ok else "fail",
        "" if ok else "builder wrote before/at platform check, or did "
                      "not raise under FETCH_TEX_PLATFORM=win32")]


def test_tmpfs_root(ctx):
    """3.19: tmpfs output root raises (durability unverified), no generation."""
    ctx.require_builder()
    base = Path(f"/tmp/fetch-tex-negtest-{os.getpid()}")
    if base.exists():
        shutil.rmtree(base)
    root = base / "root"
    fstype = mount_fstype("/tmp")
    try:
        if fstype != "tmpfs":
            return [result(
                "3.19", "tmpfs output root raises, no generation",
                "builder raises on tmpfs (durability unverified)",
                f"/tmp fstype={fstype!r}", "inconclusive",
                "/tmp is not tmpfs here; cell not exercised")]
        r = run_builder(root, ctx.fixture, baseline=ctx.baseline)
        created = sorted(p.name for p in root.iterdir()) if root.is_dir() \
            else []
        ok = r["rc"] not in (0, None) and not root_has_generation(root)
        return [result(
            "3.19", "tmpfs output root raises, no generation",
            "exit non-zero; no gen-* dir and no pointer.json produced",
            f"rc={r['rc']} /tmp fstype=tmpfs root_entries={created} "
            f"stderr={tail(r['stderr'], 300)!r}",
            "pass" if ok else "fail")]
    finally:
        if base.exists():
            shutil.rmtree(base, ignore_errors=True)


def test_pointer_temp_symlink(ctx):
    """3.20: pre-planted pointer.json.tmp-* symlink must not be followed."""
    ctx.require_builder()
    parent = fresh_dir("pointer-temp-symlink")
    root = parent / "root"
    root.mkdir(parents=True)
    outside = parent / "outside-target.txt"
    sentinel = b"SENTINEL-DO-NOT-OVERWRITE\n"
    outside.write_bytes(sentinel)
    link = root / "pointer.json.tmp-xxx"
    link.symlink_to(outside)
    r = run_builder(root, ctx.fixture, baseline=ctx.baseline)
    outside_now = outside.read_bytes() if outside.exists() else None
    link_state = ("symlink->" + os.readlink(link)) if link.is_symlink() \
        else ("regular file" if link.exists() else "absent")
    ok = outside_now == sentinel
    return [result(
        "3.20", "pre-planted pointer temp symlink not followed",
        "file outside root byte-identical after builder run "
        "(builder may abort, or succeed via a fresh O_EXCL temp name)",
        f"rc={r['rc']} outside_unchanged={ok} temp_link_state={link_state} "
        f"generations={generations(root)} "
        f"stderr={tail(r['stderr'], 300)!r}",
        "pass" if ok else "fail",
        "" if ok else "builder wrote through / replaced the planted symlink "
                      "target outside the root")]


def test_lock_survives_cleanup(ctx):
    """3.17/3.18: lock file never unlinked/replaced; still blocks after a
    successful run (which performs orphan cleanup)."""
    ctx.require_base()
    root = ctx.copy_base("lock-survives-cleanup")
    lock_path = root / LOCK_NAME
    if not lock_path.is_file() or lock_path.is_symlink():
        return [result(
            "3.17/3.18", "lock file present after base run",
            "regular .fetch-textures.lock in root",
            f"exists={lock_path.exists()} is_symlink={lock_path.is_symlink()}",
            "fail")]
    inode_before = os.lstat(lock_path).st_ino

    # A second successful run exercises cleanup; inode must not change.
    r1 = run_builder(root, ctx.fixture, baseline=ctx.baseline)
    inode_after_run = os.lstat(lock_path).st_ino \
        if lock_path.exists() else None

    # Now hold the lock: next builder must be blocked, zero writes.
    before = snapshot(root)
    with open(lock_path, "r+b") as lock_fd:
        fcntl.flock(lock_fd, fcntl.LOCK_EX | fcntl.LOCK_NB)
        r2 = run_builder(root, ctx.fixture, baseline=ctx.baseline)
    diffs = snap_diff(before, snapshot(root))
    inode_final = os.lstat(lock_path).st_ino if lock_path.exists() else None
    ok = (r1["rc"] == 0 and r2["rc"] not in (0, None) and not diffs
          and inode_before == inode_after_run == inode_final)
    return [result(
        "3.17/3.18", "cleanup keeps lock inode; held lock still blocks",
        "second run succeeds, lock inode identical before/after; with "
        "flock held, next builder exits non-zero with zero writes",
        f"run2_rc={r1['rc']} blocked_rc={r2['rc']} "
        f"inodes=({inode_before},{inode_after_run},{inode_final}) "
        f"diffs={diffs} stderr={tail(r2['stderr'], 200)!r}",
        "pass" if ok else "fail")]



def test_exact_set_negatives(ctx):
    """4.4/8.3: orphan .meta / symlink / empty dir / casefold collision
    inside the pointed generation must make the verifier fail."""
    ctx.require_base()
    ctx.require_verifier()
    results = []

    def mutate_meta(gen):
        (gen / "wood_diff.jpg.meta").write_bytes(b"orphan meta\n")

    def mutate_symlink(gen):
        (gen / "orphan_link.jpg").symlink_to("wood_diff.jpg")

    def mutate_empty_dir(gen):
        (gen / "empty_subdir").mkdir()

    def mutate_casefold(gen):
        shutil.copyfile(gen / "wood_diff.jpg", gen / "WOOD_DIFF.JPG")

    cases = [
        ("orphan .meta file", mutate_meta),
        ("symlink to regular file", mutate_symlink),
        ("empty subdirectory", mutate_empty_dir),
        ("casefold-colliding file WOOD_DIFF.JPG", mutate_casefold),
    ]
    for label, mutate in cases:
        root = ctx.copy_base("exact-set-" + re.sub(r"[^a-z0-9]+", "-", label))
        gen, _ptr = current_gen_dir(root)
        mutate(gen)
        v = run_verifier(root)
        verdict = {"fail": "pass", "pass": "fail"}.get(v["verdict"],
                                                       "inconclusive")
        results.append(result(
            "4.4/8.3", f"exact-set negative: {label}",
            "verifier verdict=fail (exit 1)",
            verifier_summary(v), verdict,
            "" if verdict == "pass" else
            "verifier did not fail on a generation violating exact-set"))
    return results


def _manifest_variants(raw, gid):
    """Strict-JSON defect payloads derived from a valid manifest's bytes.

    Defects are injected into existing fields where possible so the
    failure is attributable to the strict-JSON layer, not schema shape.
    """
    variants = {}
    # Duplicate key, same value: semantics unchanged, only duplication.
    variants["duplicate key"] = (
        b'{"generation_id": ' + json.dumps(gid).encode() + b","
        + raw[1:] if raw.startswith(b"{") else None)
    # NFC vs NFD spelling of the same key: duplicate after NFC.
    nfc_key = unicodedata.normalize("NFC", "café")
    nfd_key = unicodedata.normalize("NFD", "café")
    variants["NFC/NFD colliding keys"] = (
        b"{" + json.dumps(nfc_key, ensure_ascii=False).encode("utf-8")
        + b": 1, "
        + json.dumps(nfd_key, ensure_ascii=False).encode("utf-8")
        + b": 2," + raw[1:] if raw.startswith(b"{") else None)
    variants["UTF-8 BOM"] = b"\xef\xbb\xbf" + raw
    variants["non-UTF-8 bytes"] = raw.replace(
        b'"generation_id"', b'"generation_id\xff"', 1)
    # Value-level defects in an existing string field when present.
    def replace_run_date(replacement):
        new, n = re.subn(rb'"run_date"\s*:\s*"[^"]*"',
                         lambda m: b'"run_date": ' + replacement, raw, count=1)
        if n:
            return new
        return b'{"x": ' + replacement + b"," + raw[1:] \
            if raw.startswith(b"{") else None

    variants["lone surrogate"] = replace_run_date(b'"\\ud800"')
    variants["NaN"] = replace_run_date(b"NaN")
    variants["Infinity"] = replace_run_date(b"Infinity")
    variants["overflow float 1e999"] = replace_run_date(b"1e999")
    return {k: v for k, v in variants.items() if v is not None and v != raw}


def test_json_strictness(ctx):
    """5.6: each strict-JSON defect in manifest.json must fail verification.

    The pointer's manifest_sha256 is re-pinned to the mutated bytes, so
    the hash layer passes and the strict-JSON layer is what is tested;
    a hash-mismatch failure would not prove this cell.
    """
    ctx.require_base()
    ctx.require_verifier()
    results = []
    probe_root = ctx.copy_base("json-probe")
    gen, ptr = current_gen_dir(probe_root)
    raw = (gen / "manifest.json").read_bytes()
    variants = _manifest_variants(raw, ptr["generation_id"])
    expected_names = ["duplicate key", "NFC/NFD colliding keys", "UTF-8 BOM",
                      "non-UTF-8 bytes", "lone surrogate", "NaN",
                      "Infinity", "overflow float 1e999"]
    for label in expected_names:
        payload = variants.get(label)
        if payload is None:
            results.append(result(
                "5.6", f"strict JSON: {label}",
                "verifier verdict=fail", "fixture could not be built from "
                "base manifest shape", "inconclusive"))
            continue
        root = ctx.copy_base(
            "json-" + re.sub(r"[^a-z0-9]+", "-", label.lower()))
        gen, ptr = current_gen_dir(root)
        (gen / "manifest.json").write_bytes(payload)
        ptr["manifest_sha256"] = hashlib.sha256(payload).hexdigest()
        (root / POINTER_NAME).write_text(
            json.dumps(ptr, ensure_ascii=False, sort_keys=True),
            encoding="utf-8")
        v = run_verifier(root)
        verdict = {"fail": "pass", "pass": "fail"}.get(v["verdict"],
                                                       "inconclusive")
        results.append(result(
            "5.6", f"strict JSON: {label} (pointer hash re-pinned)",
            "verifier verdict=fail from strict-JSON layer "
            "(hash layer satisfied by re-pin)",
            verifier_summary(v), verdict,
            "detail: pointer manifest_sha256 re-pinned to mutated bytes; "
            "extra-key variants may also trip schema checks"))
    return results


def test_baseline_fail_closed(ctx):
    """5.2: missing/bad/duplicate-path baseline raises; --init-no-baseline
    is the only no-baseline path and works."""
    ctx.require_builder()
    results = []

    cases = []
    missing = NEG / "baseline-does-not-exist.json"
    if missing.exists():
        missing.unlink()
    cases.append(("nonexistent baseline", missing))

    bad = fresh_dir("baseline-bad") / "bad.json"
    bad.write_bytes(b"{not json")
    cases.append(("malformed JSON baseline", bad))

    dup_dir = fresh_dir("baseline-duplicate")
    data = json.loads(ctx.baseline.read_text(encoding="utf-8"))
    data["files"] = data["files"] + [dict(data["files"][0])]
    dup = dup_dir / "dup.json"
    dup.write_text(json.dumps(data), encoding="utf-8")
    cases.append(("duplicate-path baseline", dup))

    for label, baseline in cases:
        root = fresh_root("baseline-" + re.sub(r"[^a-z0-9]+", "-", label))
        r = run_builder(root, ctx.fixture, baseline=baseline)
        ok = r["rc"] not in (0, None) and not root_has_generation(root)
        results.append(result(
            "5.2", f"baseline fail-closed: {label}",
            "builder exits non-zero, no generation/pointer produced",
            f"rc={r['rc']} generations={generations(root)} "
            f"stderr={tail(r['stderr'], 300)!r}",
            "pass" if ok else "fail"))

    root = fresh_root("baseline-init")
    r = run_builder(root, ctx.fixture, init_no_baseline=True)
    obs = f"rc={r['rc']} generations={generations(root)}"
    ok = r["rc"] == 0 and root_has_generation(root)
    if ok and VERIFIER.is_file():
        v = run_verifier(root)
        obs += f"; verifier {verifier_summary(v)}"
        ok = v["verdict"] == "pass"
    results.append(result(
        "5.2", "--init-no-baseline runs without baseline",
        "builder exits 0 and publishes a verifiable generation",
        obs, "pass" if ok else "fail",
        "" if ok else f"stderr={tail(r['stderr'], 300)!r}"))
    return results


def test_download_hash_mismatch(ctx):
    """2.3: tampered download bytes raise by default; --update-baseline
    allows them and marks the change in output/manifest."""
    ctx.require_builder()
    tampered = prepare_fixture("fixture-downloads-tampered",
                               tamper_output="wood_diff.jpg")

    root = fresh_root("download-hash-default")
    r = run_builder(root, tampered, baseline=ctx.baseline)
    ok = r["rc"] not in (0, None) and not root_has_generation(root)
    results = [result(
        "2.3", "download hash mismatch raises by default",
        "builder exits non-zero (expected-hash assertion), no generation",
        f"rc={r['rc']} generations={generations(root)} "
        f"stderr={tail(r['stderr'], 300)!r}",
        "pass" if ok else "fail")]

    root = fresh_root("download-hash-update")
    r = run_builder(root, tampered, baseline=ctx.baseline,
                    extra=["--update-baseline"])
    obs = f"rc={r['rc']} generations={generations(root)}"
    marking = ""
    if r["rc"] == 0 and root_has_generation(root):
        gen, _ptr = current_gen_dir(root)
        manifest_text = (gen / "manifest.json").read_text(
            encoding="utf-8", errors="replace")
        haystack = r["stdout"] + r["stderr"] + manifest_text
        m = re.search(r"(?i)(update[-_ ]?baseline|baseline.{0,40}"
                      r"(chang|updat)|hash.{0,40}(chang|mismatch|updat))",
                      haystack)
        marking = m.group(0) if m else ""
        tampered_sha = hashlib.sha256(
            (tampered / "wood_diff.jpg").read_bytes()).hexdigest()
        obs += (f" tampered_sha_in_manifest={tampered_sha in manifest_text}"
                f" marking={marking!r}")
        verdict = "pass" if marking else "inconclusive"
        detail = "" if marking else (
            "--update-baseline allowed the tampered download but no "
            "update/change marking found in stdout/stderr/manifest "
            "(7.4 marking not proven)")
    else:
        verdict = "fail"
        detail = ("--update-baseline did not allow the changed download: "
                  f"stderr={tail(r['stderr'], 300)!r}")
    results.append(result(
        "2.3", "--update-baseline allows + marks changed download",
        "builder exits 0; change marked in output and/or manifest",
        obs, verdict, detail))
    return results


def test_kill_mid_swap(ctx):
    """3.6: FETCH_TEX_KILL_AFTER=10 mid-generation; pointer must still
    point at the old generation and the verifier must pass it."""
    ctx.require_base()
    root = ctx.copy_base("kill-mid-swap")
    pointer_before = (root / POINTER_NAME).read_bytes()
    gen_before = read_pointer(root)["generation_id"]
    r = run_builder(root, ctx.fixture, baseline=ctx.baseline,
                    env_extra={"FETCH_TEX_KILL_AFTER": "10"})
    pointer_after = (root / POINTER_NAME).read_bytes() \
        if (root / POINTER_NAME).exists() else b""
    obs = (f"rc={r['rc']} pointer_unchanged={pointer_before == pointer_after}"
           f" generation_before={gen_before} generations={generations(root)}")
    ok = r["rc"] not in (0, None) and pointer_before == pointer_after
    detail = ""
    if VERIFIER.is_file():
        v = run_verifier(root)
        obs += f"; verifier {verifier_summary(v)}"
        if v["verdict"] != "pass":
            ok = False
            detail = ("verifier does not pass the surviving old generation "
                      "(partial orphan generation may be tripping root "
                      "checks; see checks detail)")
    else:
        detail = "verifier not present; old-generation pass not checked"
    return [result(
        "3.6", "kill mid-generation leaves old generation pointed + valid",
        "builder dies non-zero; pointer bytes unchanged; verifier passes "
        "the old generation",
        obs, "pass" if ok else "fail", detail)]


def test_pointer_tear(ctx):
    """9.6/9.8: torn pointer -> inconclusive (race retries exhausted),
    complete pointer with wrong manifest hash -> fail.  Never conflated."""
    ctx.require_base()
    ctx.require_verifier()
    results = []

    root = ctx.copy_base("pointer-torn")
    raw = (root / POINTER_NAME).read_bytes()
    (root / POINTER_NAME).write_bytes(raw[: len(raw) // 2])
    v = run_verifier(root)   # --race-retries 2 --race-interval 0.1
    results.append(result(
        "9.6/9.8", "torn (half-written) pointer.json",
        "verifier verdict=inconclusive (exit 2) after race retries, "
        "not fail",
        verifier_summary(v),
        "pass" if v["verdict"] == "inconclusive" else "fail"))

    root = ctx.copy_base("pointer-wrong-hash")
    ptr = read_pointer(root)
    h = ptr["manifest_sha256"]
    ptr["manifest_sha256"] = ("0" if h[0] != "0" else "1") + h[1:]
    (root / POINTER_NAME).write_text(
        json.dumps(ptr, ensure_ascii=False, sort_keys=True),
        encoding="utf-8")
    v = run_verifier(root)
    results.append(result(
        "9.6/9.8", "complete pointer, wrong manifest hash pin",
        "verifier verdict=fail (exit 1), not inconclusive",
        verifier_summary(v),
        "pass" if v["verdict"] == "fail" else "fail"))
    return results


def test_checklist_hash_mismatch(ctx):
    """0.5: one flipped byte in the checklist copy aborts the builder."""
    ctx.require_builder()
    parent = fresh_dir("checklist-tampered")
    tampered = parent / "checklist.md"
    data = bytearray(CHECKLIST.read_bytes())
    data[len(data) // 2] ^= 0x01
    tampered.write_bytes(bytes(data))
    root = parent / "root"
    r = run_builder(root, ctx.fixture, baseline=ctx.baseline,
                    checklist=tampered)
    ok = r["rc"] not in (0, None) and not root_has_generation(root)
    return [result(
        "0.5", "checklist hash mismatch aborts builder",
        "builder exits non-zero, no generation/pointer produced",
        f"rc={r['rc']} generations={generations(root)} "
        f"stderr={tail(r['stderr'], 300)!r}",
        "pass" if ok else "fail")]


def _manifest_grace(root):
    try:
        gen, _ptr = current_gen_dir(root)
        data = json.loads((gen / "manifest.json").read_text(encoding="utf-8"))
        return data.get("cleanup_grace_seconds")
    except (OSError, ValueError, KeyError):
        return None


def test_cleanup_grace(ctx):
    """3.21: retired generation survives within the grace period across
    two further successful runs; --grace-seconds 0 must be refused or
    clamped (grace may not be zero)."""
    ctx.require_base()
    results = []

    root = ctx.copy_base("grace-default")
    original = read_pointer(root)["generation_id"]
    rcs, gens_seen = [], []
    for _ in range(2):
        r = run_builder(root, ctx.fixture, baseline=ctx.baseline)
        rcs.append(r["rc"])
        gens_seen.append(generations(root))
    survived = (root / ("gen-" + original)).is_dir()
    ok = all(rc == 0 for rc in rcs) and survived
    results.append(result(
        "3.21", "retired generation kept within default grace (2 more runs)",
        "original generation dir still present after two further "
        "successful builder runs",
        f"rcs={rcs} original={original} survived={survived} "
        f"generations_after_each={gens_seen} "
        f"manifest_grace_seconds={_manifest_grace(root)}",
        "pass" if ok else "fail"))

    root = ctx.copy_base("grace-zero")
    original = read_pointer(root)["generation_id"]
    rcs = []
    for _ in range(2):
        r = run_builder(root, ctx.fixture, baseline=ctx.baseline,
                        extra=["--grace-seconds", "0"])
        rcs.append(r["rc"])
        if r["rc"] != 0:
            break
    survived = (root / ("gen-" + original)).is_dir()
    grace_recorded = _manifest_grace(root)
    obs = (f"rcs={rcs} original_survived={survived} "
           f"generations={generations(root)} "
           f"manifest_grace_seconds={grace_recorded}")
    if any(rc not in (0, None) for rc in rcs):
        verdict, detail = "pass", "builder refused --grace-seconds 0"
    elif not survived:
        verdict, detail = "fail", ("grace 0 accepted and retired generation "
                                   "deleted immediately; grace may not "
                                   "be zero (3.21)")
    elif isinstance(grace_recorded, (int, float)) and grace_recorded > 0:
        verdict, detail = "pass", "grace 0 clamped to a positive value"
    else:
        verdict, detail = "inconclusive", (
            "grace 0 accepted, old generation retained, but recorded "
            "grace is not positive; clamp vs. cleanup-never-ran cannot "
            "be distinguished")
    results.append(result(
        "3.21", "--grace-seconds 0 refused or clamped",
        "builder rejects zero grace or clamps it to a positive minimum; "
        "retired generation not deleted immediately",
        obs, verdict, detail))
    return results


TESTS = [
    test_preflight_empty_license,
    test_concurrent_lock,
    test_windows_mock,
    test_tmpfs_root,
    test_pointer_temp_symlink,
    test_lock_survives_cleanup,
    test_exact_set_negatives,
    test_json_strictness,
    test_baseline_fail_closed,
    test_download_hash_mismatch,
    test_kill_mid_swap,
    test_pointer_tear,
    test_checklist_hash_mismatch,
    test_cleanup_grace,
]


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--only", default=None,
                    help="run only tests whose function name contains this")
    args = ap.parse_args(argv)

    ctx = Context()
    ctx.prepare()
    results = list(ctx.setup_results)
    for test in TESTS:
        if args.only and args.only not in test.__name__:
            continue
        try:
            results.extend(test(ctx))
        except Inconclusive as e:
            results.append(result(
                "-", test.__name__, "preconditions/interface hold",
                str(e), "inconclusive"))
        except Exception:
            results.append(result(
                "-", test.__name__, "harness runs without internal error",
                tail(traceback.format_exc(), 800), "inconclusive",
                "harness internal error; cell not exercised"))

    NEG.mkdir(parents=True, exist_ok=True)
    summary = {v: sum(1 for r in results if r["result"] == v)
               for v in ("pass", "fail", "inconclusive")}
    payload = {
        "builder": str(BUILDER), "verifier": str(VERIFIER),
        "checklist": str(CHECKLIST), "baseline_source": str(BASELINE_SRC),
        "run_date": RUN_DATE, "summary": summary, "results": results,
    }
    out_path = NEG / "results.json"
    out_path.write_text(json.dumps(payload, ensure_ascii=False, indent=2,
                                   sort_keys=True), encoding="utf-8")

    width = max((len(r["name"]) for r in results), default=0)
    for r in results:
        print(f"{r['cell']:<10} {r['name']:<{width}}  {r['result'].upper()}")
        if r["result"] != "pass":
            print(f"           expected: {r['expected']}")
            print(f"           observed: {r['observed']}")
            if r["detail"]:
                print(f"           detail:   {r['detail']}")
    print(f"\nsummary: {summary}  -> {out_path}")
    if summary["fail"]:
        return 1
    return 2 if summary["inconclusive"] else 0


if __name__ == "__main__":
    sys.exit(main())
