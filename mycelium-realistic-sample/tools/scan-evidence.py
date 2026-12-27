#!/usr/bin/env python3
"""Full-file residual scan for evidence packages (roundtable id2035,
id2040, id2047-3, id2050 section 3).

Redact tools only mask some path prefixes; opt-dir prefixes and a
bare username survive. This scanner is the rerunnable check that
must run after packaging/redaction -- a clean claim needs this
scan, not the redact tool's word.

Scope: loose files, every zip entry (nested archives recursed:
zip/tar/gz/bz2/xz), image/mp4 metadata (covered by scanning raw
bytes of every entry, which includes EXIF/XMP/comment/udta), and
entry filenames themselves.

Pattern definitions live OUTSIDE the repo: pass --patterns with a
JSON file {"categories": {"<category>": "<regex>", ...}} kept
outside the package (it contains the bare username). The index
only records pattern categories, per-entry hit counts and the
pattern-set hash -- never pattern text.

Usage:
    python3 tools/scan-evidence.py --patterns /path/outside/patterns.json \
        --index-out scan-index.json <file-or-dir> [...]
    python3 tools/scan-evidence.py --check-template docs/predeclaration-template.txt

Exit code: 0 = everything scanned and zero hits (or template
counts all zero); 1 = hits found or unscanned entries; 2 = usage
or pattern-file error. The index is written either way.
"""
import argparse
import bz2
import gzip
import hashlib
import io
import json
import lzma
import os
import re
import sys
import tarfile
import zipfile

TOOL = "scan-evidence.py"
VERSION = "1.0.0"
MAX_DEPTH = 6
MAX_ENTRY_BYTES = 512 * 1024 * 1024
MEDIA_EXTS = (".png", ".jpg", ".jpeg", ".gif", ".webp", ".mp4",
              ".mov", ".m4v", ".mp3", ".wav")
TEMPLATE_TOKENS = ["TODO", "TBD", "PENDING", "XXX", "佔位符"]
ANGLE_PLACEHOLDER = re.compile(r"<[A-Za-z][^<>\n]{0,60}>")


def sha256_hex(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def load_patterns(path):
    with open(path, encoding="utf-8") as f:
        spec = json.load(f)
    cats = spec["categories"]
    compiled = {name: re.compile(rx) for name, rx in cats.items()}
    canonical = json.dumps(cats, sort_keys=True,
                           ensure_ascii=False).encode("utf-8")
    return compiled, sha256_hex(canonical)


def count_hits(compiled, text):
    hits = {}
    for name, rx in compiled.items():
        n = len(rx.findall(text))
        if n:
            hits[name] = n
    return hits


class Scanner:
    def __init__(self, compiled):
        self.compiled = compiled
        self.entries = []      # {id, hits, media, disposition}
        self.unscanned = []    # {id, reason-category}
        self.entry_ids = []

    def safe_id(self, entry_id, name_hits):
        # A filename that itself hits must not be copied into the
        # index verbatim.
        if name_hits:
            return "redacted-name-" + sha256_hex(
                entry_id.encode("utf-8"))[:12]
        return entry_id

    def scan_bytes(self, entry_id, data, depth):
        name_hits = count_hits(self.compiled, entry_id)
        sid = self.safe_id(entry_id, name_hits)
        self.entry_ids.append(sid)
        if len(data) > MAX_ENTRY_BYTES:
            self.unscanned.append({"id": sid, "reason": "entry-too-large"})
            return
        text = data.decode("utf-8", errors="replace")
        hits = count_hits(self.compiled, text)
        for k, v in name_hits.items():
            hits[k] = hits.get(k, 0) + v
        self.entries.append({
            "id": sid,
            "bytes": len(data),
            "media": entry_id.lower().endswith(MEDIA_EXTS),
            "hits": hits,
            "disposition": "unreviewed" if hits else "none-needed",
        })
        if depth < MAX_DEPTH:
            self.scan_archive(entry_id, data, depth)

    def scan_archive(self, entry_id, data, depth):
        bio = io.BytesIO(data)
        if zipfile.is_zipfile(bio):
            try:
                with zipfile.ZipFile(io.BytesIO(data)) as zf:
                    for info in zf.infolist():
                        if info.is_dir():
                            continue
                        try:
                            inner = zf.read(info.filename)
                        except Exception:
                            self.unscanned.append({
                                "id": self.safe_id(
                                    entry_id + "!" + info.filename,
                                    count_hits(self.compiled,
                                               info.filename)),
                                "reason": "zip-entry-unreadable"})
                            continue
                        self.scan_bytes(entry_id + "!" + info.filename,
                                        inner, depth + 1)
            except Exception:
                self.unscanned.append({"id": entry_id,
                                       "reason": "zip-unreadable"})
            return
        for opener, label in ((gzip.decompress, "gz"),
                              (bz2.decompress, "bz2"),
                              (lzma.decompress, "xz")):
            try:
                inner = opener(data)
            except Exception:
                continue
            self.scan_bytes(entry_id + "!" + label, inner, depth + 1)
            return
        try:
            with tarfile.open(fileobj=io.BytesIO(data)) as tf:
                for member in tf.getmembers():
                    if not member.isfile():
                        continue
                    f = tf.extractfile(member)
                    if f is None:
                        self.unscanned.append({
                            "id": entry_id + "!" + member.name,
                            "reason": "tar-entry-unreadable"})
                        continue
                    self.scan_bytes(entry_id + "!" + member.name,
                                    f.read(), depth + 1)
        except Exception:
            pass  # not an archive; raw bytes already scanned

    def scan_path(self, path):
        if os.path.isdir(path):
            for root, dirs, files in os.walk(path):
                dirs.sort()
                for fn in sorted(files):
                    self.scan_path(os.path.join(root, fn))
            return
        try:
            with open(path, "rb") as f:
                data = f.read()
        except OSError:
            self.unscanned.append({"id": path, "reason": "unreadable"})
            self.entry_ids.append(path)
            return
        self.scan_bytes(path, data, 0)


def check_template(path):
    with open(path, "rb") as f:
        data = f.read()
    text = data.decode("utf-8", errors="replace")
    counts = {tok: text.count(tok) for tok in TEMPLATE_TOKENS}
    counts["angle-placeholder"] = len(ANGLE_PLACEHOLDER.findall(text))
    result = {
        "tool": TOOL, "version": VERSION, "mode": "check-template",
        "file": path, "sha256": sha256_hex(data),
        "counts": counts, "total": sum(counts.values()),
    }
    print(json.dumps(result, ensure_ascii=False, indent=1))
    return 0 if result["total"] == 0 else 1


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--patterns", help="pattern JSON outside the repo")
    ap.add_argument("--index-out", help="write scan index JSON here")
    ap.add_argument("--check-template", metavar="FILE",
                    help="count unfilled markers in a template file")
    ap.add_argument("paths", nargs="*")
    args = ap.parse_args()

    if args.check_template:
        return check_template(args.check_template)
    if not args.patterns or not args.paths:
        ap.print_usage(sys.stderr)
        return 2
    try:
        compiled, pattern_hash = load_patterns(args.patterns)
    except Exception as e:
        print("pattern file error: %s" % type(e).__name__, file=sys.stderr)
        return 2

    scanner = Scanner(compiled)
    for p in args.paths:
        scanner.scan_path(p)

    total = len(scanner.entries) + len(scanner.unscanned)
    hit_entries = [e for e in scanner.entries if e["hits"]]
    index = {
        "tool": TOOL,
        "version": VERSION,
        "python": sys.version.split()[0],
        "patternSetHash": pattern_hash,
        "patternCategories": sorted(compiled.keys()),
        "scannedListHash": sha256_hex(
            "\n".join(sorted(scanner.entry_ids)).encode("utf-8")),
        "totalEntries": total,
        "scannedEntries": len(scanner.entries),
        "unscannedEntries": len(scanner.unscanned),
        "unscanned": scanner.unscanned,
        "mediaEntriesScannedAsRawBytes": sum(
            1 for e in scanner.entries if e["media"]),
        "metadataNote": "raw-byte scan covers image/mp4 metadata",
        "hitEntryCount": len(hit_entries),
        "entries": scanner.entries,
    }
    text = json.dumps(index, ensure_ascii=False, indent=1)
    if args.index_out:
        with open(args.index_out, "w", encoding="utf-8") as f:
            f.write(text + "\n")
    print("scanned=%d total=%d unscanned=%d hitEntries=%d "
          "patternSetHash=%s scannedListHash=%s" % (
              len(scanner.entries), total, len(scanner.unscanned),
              len(hit_entries), pattern_hash, index["scannedListHash"]))
    for e in hit_entries:
        print("HIT %s %s disposition=%s" % (
            e["id"], json.dumps(e["hits"], sort_keys=True),
            e["disposition"]))
    return 0 if not hit_entries and not scanner.unscanned else 1


if __name__ == "__main__":
    raise SystemExit(main())
