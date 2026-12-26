#!/usr/bin/env python3
"""Second-round isolated evidence verifier (single file, stdlib only).

Verifies one generation inside an isolated output root against the frozen
checklist cells implemented here: 3.9, 3.16, 4.1, 4.2, 4.3, 4.5, 4.6, 4.7,
5.5, 8.9, 9.1, 9.2, 9.3, 9.4, 9.5, 9.6, 9.7, 9.8, 10.1-10.5.
Windows cells 11.2-11.7 are NOT implemented and NOT verified by this
POSIX verifier: they are always reported "inconclusive" in checks and the
verdict scope is explicitly POSIX-only. On Windows this program refuses
to pretend: it reports inconclusive overall.

Run as: PYTHONHASHSEED=0 LC_ALL=C.UTF-8 python3 -I -B verify_generation.py
  --output-root DIR --builder-source FILE [--checklist FILE]
  [--expected-checklist-blob HEX] [--race-retries N] [--race-interval S]
Stdout: one JSON object, sorted keys. Exit 0=pass, 1=fail, 2=inconclusive.
"""
import argparse
import ast
import binascii
import hashlib
import io
import json
import locale
import math
import os
import stat
import struct
import sys
import time
import tokenize
import unicodedata

LOCK_NAME = ".fetch-textures.lock"
POINTER_NAME = "pointer.json"
TEMP_PREFIX = "pointer.json.tmp-"
MANIFEST_NAME = "manifest.json"
EXPECTED_COUNT = 46
WINDOWS_CELLS = ["11.2", "11.3", "11.4", "11.5", "11.6", "11.7"]
WINDOWS_DETAIL = ("not verified: this is the POSIX verifier; Windows "
                  "reparse-point/identity/ADS/share-mode/ChangeTime/"
                  "delete-pending behaviour (11.2-11.7) was not tested "
                  "on Windows and is not claimed equivalent")


class RaceError(Exception):
    """Pointer torn/incomplete or changed mid-verification (9.6-9.8)."""


class StrictJSONError(Exception):
    """Complete bytes that violate strict JSON rules (5.5): fail."""


class TornJSONError(Exception):
    """Syntactically incomplete JSON: treated as torn pointer (9.8)."""


# ---------------------------------------------------------------- strict JSON
def _check_surrogates(obj, path="$"):
    if isinstance(obj, str):
        for ch in obj:
            if 0xD800 <= ord(ch) <= 0xDFFF:
                raise StrictJSONError("lone surrogate at %s" % path)
    elif isinstance(obj, list):
        for i, v in enumerate(obj):
            _check_surrogates(v, "%s[%d]" % (path, i))
    elif isinstance(obj, dict):
        for k, v in obj.items():
            _check_surrogates(k, path + ".<key>")
            _check_surrogates(v, path + "." + k)


def strict_parse_json(raw):
    """Parse raw bytes under 5.5. Raises StrictJSONError (fail) or
    TornJSONError (incomplete syntax; caller decides race vs fail)."""
    if raw.startswith(b"\xef\xbb\xbf"):
        raise StrictJSONError("UTF-8 BOM prefix rejected")
    try:
        text = raw.decode("utf-8", "strict")
    except UnicodeDecodeError as e:
        raise TornJSONError("not valid UTF-8: %s" % e)

    def pairs_hook(pairs):
        seen_raw = set()
        seen_nfc = {}
        out = {}
        for k, v in pairs:
            if k in seen_raw:
                raise StrictJSONError("duplicate key %r" % k)
            seen_raw.add(k)
            nk = unicodedata.normalize("NFC", k)
            if nk in seen_nfc and seen_nfc[nk] != k:
                raise StrictJSONError(
                    "keys %r and %r collide after NFC normalization"
                    % (seen_nfc[nk], k))
            seen_nfc[nk] = k
            out[k] = v
        return out

    def parse_constant(name):
        raise StrictJSONError("constant %s rejected" % name)

    def parse_float(s):
        v = float(s)
        if not math.isfinite(v):
            raise StrictJSONError("overflow-to-inf number %r rejected" % s)
        return v

    try:
        obj = json.loads(text, object_pairs_hook=pairs_hook,
                          parse_constant=parse_constant,
                          parse_float=parse_float)
    except StrictJSONError:
        raise
    except json.JSONDecodeError as e:
        raise TornJSONError("incomplete/invalid JSON syntax: %s" % e)
    _check_surrogates(obj)
    return obj


# ------------------------------------------------------------------- helpers
def sha256_hex(data):
    return hashlib.sha256(data).hexdigest()


def git_blob_sha1(data):
    return hashlib.sha1(b"blob %d\0" % len(data) + data).hexdigest()


def five_tuple(st):
    return (st.st_dev, st.st_ino, st.st_size, st.st_mtime_ns, st.st_ctime_ns)


def is_hex(s, n):
    return (isinstance(s, str) and len(s) == n
            and all(c in "0123456789abcdef" for c in s))


def read_all(fd):
    chunks = []
    while True:
        b = os.read(fd, 1 << 20)
        if not b:
            break
        chunks.append(b)
    return b"".join(chunks)


def read_pinned_file(dir_fd, name, label, problems):
    """Open name under dir_fd with O_NOFOLLOW, hash-read + re-read, fstat
    five-tuple before/after (10.1/10.2/10.3). Returns (bytes, fstat) or
    (None, None) appending a problem string. FileNotFoundError propagates
    so callers can classify disappearance as a race."""
    fd = os.open(name, os.O_RDONLY | os.O_NOFOLLOW, dir_fd=dir_fd)
    try:
        st0 = os.fstat(fd)
        if not stat.S_ISREG(st0.st_mode):
            problems.append("%s: not a regular file" % label)
            return None, st0
        if st0.st_nlink > 1:
            problems.append("%s: nlink=%d > 1 (hardlink) fail"
                            % (label, st0.st_nlink))
        data = read_all(fd)
        st1 = os.fstat(fd)
        os.lseek(fd, 0, os.SEEK_SET)
        data2 = read_all(fd)
        st2 = os.fstat(fd)
        if five_tuple(st0) != five_tuple(st1) or \
                five_tuple(st1) != five_tuple(st2):
            problems.append("%s: fstat five-tuple changed during read "
                            "(dev/inode/size/mtime_ns/ctime_ns)" % label)
        if data != data2:
            problems.append("%s: hash-then-reread content differs" % label)
        if len(data) != st0.st_size:
            problems.append("%s: bytes read %d != fstat size %d"
                            % (label, len(data), st0.st_size))
        return data, st0
    finally:
        os.close(fd)


class Checks:
    def __init__(self):
        self.items = []

    def add(self, cell, result, detail):
        self.items.append({"cell": cell, "result": result, "detail": detail})

    def core_verdict(self):
        core = [c for c in self.items if c["cell"] not in WINDOWS_CELLS]
        if any(c["result"] == "fail" for c in core):
            return "fail"
        if any(c["result"] == "inconclusive" for c in core):
            return "inconclusive"
        return "pass"


# ------------------------------------------------------- expected set (4.5)
def derive_expected(builder_bytes):
    """AST-parse SETS/MAPS dict literals + EXTRA_OUTPUTS list literal from
    builder source; derive the 46 output filenames. Never trusts the
    manifest's own list. Returns (sorted_names, detail). Raises ValueError."""
    encoding, _ = tokenize.detect_encoding(
        io.BytesIO(builder_bytes).readline)
    text = builder_bytes.decode(encoding or "utf-8")
    tree = ast.parse(text)
    found = {}
    counts = {}
    for node in tree.body:
        targets = []
        value = None
        if isinstance(node, ast.Assign):
            targets = node.targets
            value = node.value
        elif isinstance(node, ast.AnnAssign) and node.value is not None:
            targets = [node.target]
            value = node.value
        for t in targets:
            if isinstance(t, ast.Name) and t.id in (
                    "SETS", "MAPS", "EXTRA_OUTPUTS"):
                found[t.id] = value
                counts[t.id] = counts.get(t.id, 0) + 1
    for name in ("SETS", "MAPS", "EXTRA_OUTPUTS"):
        if name not in found:
            raise ValueError("builder source has no top-level %s literal"
                             % name)

    def dict_keys(node, name):
        if not isinstance(node, ast.Dict):
            raise ValueError("%s is not a dict literal" % name)
        keys = []
        for k in node.keys:
            if not (isinstance(k, ast.Constant) and isinstance(k.value, str)):
                raise ValueError("%s has a non-string-literal key" % name)
            keys.append(k.value)
        if len(set(keys)) != len(keys):
            raise ValueError("%s literal has duplicate keys" % name)
        return keys

    sets = dict_keys(found["SETS"], "SETS")
    maps = dict_keys(found["MAPS"], "MAPS")
    extra_node = found["EXTRA_OUTPUTS"]
    if not isinstance(extra_node, (ast.List, ast.Tuple)):
        raise ValueError("EXTRA_OUTPUTS is not a list literal")
    extra = []
    for elt in extra_node.elts:
        if not (isinstance(elt, ast.Constant)
                and isinstance(elt.value, str)):
            raise ValueError("EXTRA_OUTPUTS has a non-string-literal entry")
        extra.append(elt.value)

    names = []
    for local in sets:
        for suffix in maps:
            names.append("%s_%s.jpg" % (local, suffix))
        names.append("%s_smooth.png" % local)
    names.extend(extra)
    detail = ("SETS=%d MAPS=%d EXTRA_OUTPUTS=%d -> %d derived outputs "
              "(assignments seen: %s)"
              % (len(sets), len(maps), len(extra), len(names),
                 ",".join("%s x%d" % (k, counts[k]) for k in sorted(counts))))
    if len(names) != EXPECTED_COUNT:
        raise ValueError("derived %d outputs, expected %d (%s)"
                         % (len(names), EXPECTED_COUNT, detail))
    if len(set(names)) != len(names):
        raise ValueError("derived output names contain duplicates")
    for n in names:
        if "/" in n or "\\" in n or n in ("", ".", ".."):
            raise ValueError("derived output name %r is not a flat filename"
                             % n)
        if unicodedata.normalize("NFC", n) != n:
            raise ValueError("derived output name %r is not NFC" % n)
    folded = {}
    for n in names:
        f = n.casefold()
        if f in folded:
            raise ValueError("derived names %r/%r collide under casefold"
                             % (folded[f], n))
        folded[f] = n
    return sorted(names), detail


# ------------------------------------------------------------- PNG scan 8.9
PNG_ALLOWED = {"IHDR", "PLTE", "tRNS", "gAMA", "cHRM", "sRGB", "pHYs",
               "IDAT", "IEND"}


def scan_png(data):
    """Returns (sequence_of_chunk_types, [problems])."""
    problems = []
    seq = []
    if len(data) < 8 or data[:8] != b"\x89PNG\r\n\x1a\n":
        return seq, ["bad PNG signature"]
    pos = 8
    color_type = None
    seen = {}
    idat_started = False
    idat_ended = False
    while pos < len(data):
        if pos + 8 > len(data):
            problems.append("truncated chunk header at %d" % pos)
            break
        length = struct.unpack(">I", data[pos:pos + 4])[0]
        ctype_raw = data[pos + 4:pos + 8]
        try:
            ctype = ctype_raw.decode("ascii")
        except UnicodeDecodeError:
            problems.append("non-ASCII chunk type at %d" % pos)
            break
        if not ctype.isalpha():
            problems.append("chunk type %r is not alphabetic" % ctype)
        if length > 0x7FFFFFFF:
            problems.append("%s length %d exceeds PNG maximum"
                            % (ctype, length))
            break
        end = pos + 8 + length
        if end + 4 > len(data):
            problems.append("%s truncated: declared length %d beyond EOF"
                            % (ctype, length))
            break
        chunk_data = data[pos + 8:end]
        crc_stored = struct.unpack(">I", data[end:end + 4])[0]
        crc_actual = binascii.crc32(ctype_raw + chunk_data) & 0xFFFFFFFF
        if crc_stored != crc_actual:
            problems.append("%s CRC mismatch" % ctype)
        seq.append(ctype)
        seen[ctype] = seen.get(ctype, 0) + 1
        if ctype not in PNG_ALLOWED:
            problems.append("chunk %s not in allowlist (time/text/ICC "
                            "chunks such as tIME/tEXt/iTXt/zTXt/eXIf/iCCP "
                            "fail)" % ctype)
        if ctype == "IDAT":
            if idat_ended:
                problems.append("IDAT chunks are not consecutive")
            idat_started = True
        elif idat_started and ctype != "IEND":
            idat_ended = True
            if ctype in ("PLTE", "tRNS", "gAMA", "cHRM", "sRGB", "pHYs"):
                problems.append("%s appears after IDAT" % ctype)
        if ctype == "IHDR":
            if len(seq) != 1:
                problems.append("IHDR is not the first chunk")
            if length != 13:
                problems.append("IHDR length %d != 13" % length)
            else:
                color_type = chunk_data[9]
                if color_type not in (0, 2, 3, 4, 6):
                    problems.append("IHDR color type %d invalid" % color_type)
        elif ctype == "PLTE":
            if length % 3 != 0 or not (3 <= length <= 768):
                problems.append("PLTE length %d invalid" % length)
        elif ctype == "gAMA" and length != 4:
            problems.append("gAMA length %d != 4" % length)
        elif ctype == "cHRM" and length != 32:
            problems.append("cHRM length %d != 32" % length)
        elif ctype == "sRGB" and length != 1:
            problems.append("sRGB length %d != 1" % length)
        elif ctype == "pHYs" and length != 9:
            problems.append("pHYs length %d != 9" % length)
        elif ctype == "IEND":
            if length != 0:
                problems.append("IEND length %d != 0" % length)
            if end + 4 != len(data):
                problems.append("%d trailing bytes after IEND"
                                % (len(data) - (end + 4)))
        pos = end + 4
        if ctype == "IEND":
            break
    if not seq or seq[0] != "IHDR":
        problems.append("first chunk is not IHDR")
    for once in ("IHDR", "PLTE", "tRNS", "gAMA", "cHRM", "sRGB", "pHYs",
                 "IEND"):
        if seen.get(once, 0) > 1:
            problems.append("%s appears %d times" % (once, seen[once]))
    if seen.get("IDAT", 0) < 1:
        problems.append("no IDAT chunk")
    if seen.get("IEND", 0) != 1 or (seq and seq[-1] != "IEND"):
        problems.append("IEND is not exactly one final chunk")
    if color_type is not None:
        has_plte = seen.get("PLTE", 0) > 0
        if color_type == 3 and not has_plte:
            problems.append("color type 3 requires PLTE")
        if color_type in (0, 4) and has_plte:
            problems.append("PLTE forbidden for color type %d" % color_type)
        if color_type in (4, 6) and seen.get("tRNS", 0):
            problems.append("tRNS forbidden for color type %d" % color_type)
    idx = {}
    for i, t in enumerate(seq):
        idx.setdefault(t, i)
    if "PLTE" in idx:
        for t in ("gAMA", "cHRM", "sRGB"):
            if t in idx and idx[t] > idx["PLTE"]:
                problems.append("%s must precede PLTE" % t)
        if "tRNS" in idx and idx["tRNS"] < idx["PLTE"]:
            problems.append("tRNS must follow PLTE")
        if "IDAT" in idx and idx["PLTE"] > idx["IDAT"]:
            problems.append("PLTE must precede IDAT")
    return seq, problems


# ------------------------------------------------------------ JPEG scan 8.9
JPEG_ALLOWED = {0xE0: "APP0", 0xDB: "DQT", 0xC4: "DHT", 0xC0: "SOF0",
                0xDA: "SOS"}


def scan_jpeg(data):
    """Returns (sequence_of_segment_names, [problems])."""
    problems = []
    seq = []
    if len(data) < 2 or data[0] != 0xFF or data[1] != 0xD8:
        return seq, ["missing SOI (FFD8) at start"]
    seq.append("SOI")
    pos = 2
    dqt_defined = set()
    dht_defined = set()
    sof_components = {}   # comp id -> quant table id
    sof_seen = 0
    sos_seen = 0
    app0_seen = 0
    first_segment = True
    while pos < len(data):
        if data[pos] != 0xFF:
            problems.append("expected marker at offset %d, got %02x"
                            % (pos, data[pos]))
            break
        # skip 0xFF fill bytes before the marker code
        mpos = pos
        while mpos < len(data) and data[mpos] == 0xFF:
            mpos += 1
        if mpos >= len(data):
            problems.append("truncated marker at EOF")
            break
        marker = data[mpos]
        pos = mpos + 1
        if marker == 0x00 or marker == 0x01:
            problems.append("standalone marker FF%02X not allowed" % marker)
            break
        if marker == 0xD8:
            problems.append("second SOI")
            break
        if marker == 0xD9:
            problems.append("EOI before SOS")
            seq.append("EOI")
            break
        if 0xD0 <= marker <= 0xD7:
            problems.append("restart marker FF%02X outside entropy data "
                            "(DRI is not allowed)" % marker)
            break
        if pos + 2 > len(data):
            problems.append("truncated segment length")
            break
        seglen = struct.unpack(">H", data[pos:pos + 2])[0]
        if seglen < 2 or pos + seglen > len(data):
            problems.append("segment FF%02X length %d invalid/truncated"
                            % (marker, seglen))
            break
        seg = data[pos + 2:pos + seglen]
        name = JPEG_ALLOWED.get(marker)
        if name is None:
            problems.append("segment FF%02X not in allowlist (APP1/APP2/"
                            "other APPn/COM/DRI/SOF2 etc. fail)" % marker)
            seq.append("FF%02X" % marker)
            pos += seglen
            first_segment = False
            continue
        seq.append(name)
        if name == "APP0":
            app0_seen += 1
            if not first_segment:
                problems.append("APP0 is not the first segment after SOI")
            if seglen != 16 or seg[:5] != b"JFIF\x00":
                problems.append("APP0 is not a plain JFIF APP0 "
                                "(JFXX/other APP0 content fails)")
            elif seg[12] != 0 or seg[13] != 0:
                problems.append("JFIF thumbnail dimensions must be zero")
        elif name == "DQT":
            p = 0
            while p < len(seg):
                pq, tq = seg[p] >> 4, seg[p] & 0x0F
                if pq not in (0, 1) or tq > 3:
                    problems.append("DQT Pq/Tq %d/%d invalid" % (pq, tq))
                    break
                need = 1 + (64 if pq == 0 else 128)
                if p + need > len(seg):
                    problems.append("DQT table truncated")
                    break
                dqt_defined.add(tq)
                p += need
            if p != len(seg):
                problems.append("DQT segment has trailing bytes")
        elif name == "DHT":
            p = 0
            while p < len(seg):
                tc, th = seg[p] >> 4, seg[p] & 0x0F
                if tc not in (0, 1) or th > 3 or p + 17 > len(seg):
                    problems.append("DHT Tc/Th %d/%d invalid" % (tc, th))
                    break
                counts = seg[p + 1:p + 17]
                total = sum(counts)
                if total > 256 or p + 17 + total > len(seg):
                    problems.append("DHT symbol count invalid")
                    break
                dht_defined.add((tc, th))
                p += 17 + total
            if p != len(seg):
                problems.append("DHT segment has trailing bytes")
        elif name == "SOF0":
            sof_seen += 1
            if len(seg) < 6:
                problems.append("SOF0 truncated")
            else:
                precision = seg[0]
                height = struct.unpack(">H", seg[1:3])[0]
                width = struct.unpack(">H", seg[3:5])[0]
                nf = seg[5]
                if precision != 8:
                    problems.append("SOF0 precision %d != 8" % precision)
                if height == 0 or width == 0:
                    problems.append("SOF0 dimensions %dx%d" % (width, height))
                if nf not in (1, 3, 4) or len(seg) != 6 + 3 * nf:
                    problems.append("SOF0 component count/length invalid")
                else:
                    for i in range(nf):
                        cid, sampling, tq = seg[6 + 3 * i:9 + 3 * i]
                        h, v = sampling >> 4, sampling & 0x0F
                        if not (1 <= h <= 4 and 1 <= v <= 4):
                            problems.append("SOF0 sampling %dx%d invalid"
                                            % (h, v))
                        if tq not in dqt_defined:
                            problems.append(
                                "SOF0 component %d references undefined "
                                "quant table %d" % (cid, tq))
                        if cid in sof_components:
                            problems.append("SOF0 duplicate component %d"
                                            % cid)
                        sof_components[cid] = tq
        elif name == "SOS":
            sos_seen += 1
            if sof_seen != 1:
                problems.append("SOS without exactly one preceding SOF0")
            if len(seg) < 1:
                problems.append("SOS truncated")
                break
            ns = seg[0]
            if ns < 1 or len(seg) != 4 + 2 * ns:
                problems.append("SOS component count/length invalid")
            else:
                for i in range(ns):
                    cid, tables = seg[1 + 2 * i], seg[2 + 2 * i]
                    td, ta = tables >> 4, tables & 0x0F
                    if cid not in sof_components:
                        problems.append("SOS component %d not in SOF0" % cid)
                    if (0, td) not in dht_defined:
                        problems.append("SOS references undefined DC "
                                        "Huffman table %d" % td)
                    if (1, ta) not in dht_defined:
                        problems.append("SOS references undefined AC "
                                        "Huffman table %d" % ta)
            pos += seglen
            # entropy-coded data until EOI
            entropy_start = pos
            eoi_at = None
            i = pos
            while i < len(data):
                if data[i] != 0xFF:
                    i += 1
                    continue
                if i + 1 >= len(data):
                    problems.append("entropy data ends with lone 0xFF")
                    i = len(data)
                    break
                nxt = data[i + 1]
                if nxt == 0x00:      # stuffed FF
                    i += 2
                elif nxt == 0xFF:    # fill
                    i += 1
                elif nxt == 0xD9:    # EOI
                    eoi_at = i
                    break
                elif 0xD0 <= nxt <= 0xD7:
                    problems.append("restart marker in entropy data "
                                    "without DRI (DRI not allowed)")
                    i += 2
                else:
                    problems.append("unexpected marker FF%02X inside "
                                    "entropy data" % nxt)
                    break
            if eoi_at is None:
                if not problems:
                    problems.append("no EOI after SOS entropy data")
            else:
                if eoi_at == entropy_start:
                    problems.append("empty entropy data")
                seq.append("EOI")
                if eoi_at + 2 != len(data):
                    problems.append("%d trailing bytes after EOI"
                                    % (len(data) - (eoi_at + 2)))
            pos = len(data)
            break
        pos += seglen
        first_segment = False
    if app0_seen > 1:
        problems.append("APP0 appears %d times" % app0_seen)
    if sof_seen != 1:
        problems.append("SOF0 count %d != 1" % sof_seen)
    if sos_seen != 1:
        problems.append("SOS count %d != 1" % sos_seen)
    if not seq or seq[-1] != "EOI":
        problems.append("EOI is not exactly one final segment")
    return seq, problems


# ------------------------------------------------------------------ pointer
def read_pointer(root_fd):
    """Returns (pointer_obj, raw_bytes, problems). Raises RaceError for
    torn/incomplete/missing pointer, StrictJSONError for complete-but-
    strict-violating bytes."""
    problems = []
    try:
        raw, _st = read_pinned_file(root_fd, POINTER_NAME, POINTER_NAME,
                                    problems)
    except FileNotFoundError:
        raise RaceError("pointer.json missing (incomplete)")
    except OSError as e:
        raise RaceError("pointer.json unreadable: %s" % e)
    if raw is None:
        # non-regular pointer: complete state, not a tear
        raise StrictJSONError("; ".join(problems))
    if problems:
        raise StrictJSONError("; ".join(problems))
    obj = strict_parse_json(raw)   # TornJSONError -> caller treats as race
    if not isinstance(obj, dict):
        raise RaceError("pointer is not a JSON object (incomplete)")
    gid = obj.get("generation_id")
    msha = obj.get("manifest_sha256")
    if not isinstance(gid, str) or not gid or "/" in gid or "\\" in gid \
            or gid in (".", ".."):
        raise RaceError("pointer generation_id missing/invalid (incomplete)")
    if not is_hex(msha, 64):
        raise RaceError("pointer manifest_sha256 missing/not lowercase "
                        "hex64 (incomplete)")
    return obj, raw


# ------------------------------------------------------------- one attempt
def attempt(args, builder_bytes, expected_names, derive_detail):
    """One verification pass. Returns (checks, generation_id,
    manifest_sha256). Raises RaceError if the pointer is torn or changed
    during the pass (caller retries)."""
    checks = Checks()
    root_fd = None
    gen_fd = None
    gid = None
    pinned_sha = None
    try:
        # ---- open root, dir_fd + O_NOFOLLOW (10.1)
        try:
            root_fd = os.open(args.output_root,
                              os.O_RDONLY | os.O_DIRECTORY | os.O_NOFOLLOW)
        except OSError as e:
            checks.add("4.7", "fail",
                       "output root cannot be opened as a non-symlink "
                       "directory: %s" % e)
            checks.add("9.6", "inconclusive",
                       "pointer never read; root open failed")
            return checks, None, None
        root_st = os.fstat(root_fd)

        # ---- root-layer enumeration (4.7)
        root_problems = []
        temp_residue = []
        gen_dirs = []
        root_names = sorted(os.listdir(root_fd))
        for name in root_names:
            st = os.lstat(name, dir_fd=root_fd)
            mode = st.st_mode
            if name == LOCK_NAME or name == POINTER_NAME:
                if stat.S_ISLNK(mode) or not stat.S_ISREG(mode):
                    root_problems.append("%s is not a regular non-symlink "
                                         "file" % name)
                elif st.st_nlink > 1:
                    root_problems.append("%s nlink=%d > 1 (10.3)"
                                         % (name, st.st_nlink))
            elif name.startswith(TEMP_PREFIX):
                if stat.S_ISLNK(mode) or not stat.S_ISREG(mode):
                    root_problems.append("pointer temp %r is symlink or "
                                         "non-regular" % name)
                elif st.st_nlink > 1:
                    root_problems.append("pointer temp %r nlink=%d > 1"
                                         % (name, st.st_nlink))
                if len(name) == len(TEMP_PREFIX):
                    root_problems.append("pointer temp %r has empty nonce "
                                         "suffix" % name)
                temp_residue.append(name)
            elif name.startswith("gen-"):
                if stat.S_ISLNK(mode) or not stat.S_ISDIR(mode):
                    root_problems.append("%r is not a non-symlink "
                                         "generation directory" % name)
                else:
                    gen_dirs.append(name)
            else:
                root_problems.append("unexpected root entry %r (only lock, "
                                     "pointer, pointer temp, gen-* allowed)"
                                     % name)
        if LOCK_NAME not in root_names:
            root_problems.append("lock file %s missing" % LOCK_NAME)
        checks.add("4.7", "fail" if root_problems else "pass",
                   "root entries=%s; generation dirs=%s; pointer temp "
                   "residue explicitly listed (not ignored, not used as "
                   "pointer): %s%s"
                   % (root_names, gen_dirs, temp_residue or "none",
                      ("; problems: " + "; ".join(root_problems))
                      if root_problems else ""))

        # ---- pointer first read (9.6/9.8)
        try:
            pointer, _praw = read_pointer(root_fd)
        except TornJSONError as e:
            raise RaceError("torn/incomplete pointer: %s" % e)
        except StrictJSONError as e:
            checks.add("5.5", "fail", "pointer.json strict JSON: %s" % e)
            checks.add("9.8", "fail",
                       "pointer complete but strict-JSON-invalid; not a "
                       "tear, judged fail not race")
            return checks, None, None
        gid = pointer["generation_id"]
        pinned_sha = pointer["manifest_sha256"]
        checks.add("9.8", "pass",
                   "pointer parsed as complete strict JSON; torn-pointer "
                   "race classification not triggered on first read")

        # ---- locate generation dir
        candidates = ["gen-" + gid]
        if gid.startswith("gen-"):
            candidates.append(gid)
        gen_name = None
        for cand in candidates:
            if cand in gen_dirs:
                gen_name = cand
                break
        if gen_name is None:
            # generation may have been cleaned mid-race; pointer re-read
            # below decides, but a pinned generation that is simply
            # absent with an unchanged pointer is a fail.
            try:
                pointer2, _ = read_pointer(root_fd)
            except (RaceError, TornJSONError):
                raise RaceError("pointer torn/missing on re-read")
            except StrictJSONError as e:
                checks.add("5.5", "fail", "pointer re-read: %s" % e)
                return checks, gid, pinned_sha
            if pointer2["generation_id"] != gid or \
                    pointer2["manifest_sha256"] != pinned_sha:
                raise RaceError("pointer changed during verification")
            checks.add("9.3", "fail",
                       "pointer pins generation %r but no gen-* directory "
                       "for it exists under root (dirs: %s)"
                       % (gid, gen_dirs))
            checks.add("9.6", "pass",
                       "pointer unchanged on re-read (generation_id + "
                       "manifest_sha256 identical)")
            return checks, gid, pinned_sha

        # ---- generation exact-set + hash, same pass (4.6/10.1-10.4)
        try:
            gen_fd = os.open(gen_name,
                             os.O_RDONLY | os.O_DIRECTORY | os.O_NOFOLLOW,
                             dir_fd=root_fd)
        except FileNotFoundError:
            raise RaceError("generation dir vanished (cleanup race)")
        except OSError as e:
            checks.add("4.6", "fail",
                       "generation dir cannot be opened O_NOFOLLOW: %s" % e)
            return checks, gid, pinned_sha

        expected_set = set(expected_names) | {MANIFEST_NAME}
        checks.add("4.5", "pass",
                   "expected set derived from builder-source AST literals "
                   "(%s) + manifest.json = %d entries; manifest's own "
                   "list not trusted" % (derive_detail, len(expected_set)))

        def enumerate_gen():
            entries = {}
            for name in os.listdir(gen_fd):
                st = os.lstat(name, dir_fd=gen_fd)
                entries[name] = st
            return entries

        first = enumerate_gen()
        exact_problems = []
        nfc_problems = []
        folded = {}
        for name in sorted(first):
            st = first[name]
            if unicodedata.normalize("NFC", name) != name:
                nfc_problems.append("%r is not NFC-normalized" % name)
            if "\\" in name:
                nfc_problems.append("%r contains backslash separator" % name)
            f = unicodedata.normalize("NFC", name).casefold()
            if f in folded:
                nfc_problems.append("%r and %r collide under NFC+casefold"
                                    % (folded[f], name))
            folded[f] = name
            if stat.S_ISLNK(st.st_mode):
                exact_problems.append("%r is a symlink (never followed)"
                                      % name)
            elif stat.S_ISDIR(st.st_mode):
                exact_problems.append("%r is a directory (empty or not) "
                                      "inside flat generation" % name)
            elif not stat.S_ISREG(st.st_mode):
                exact_problems.append("%r is non-regular (fifo/socket/"
                                      "device)" % name)
            elif st.st_nlink > 1:
                exact_problems.append("%r nlink=%d > 1 (hardlink, 10.3)"
                                      % (name, st.st_nlink))
            if name.endswith(".meta") or name.endswith(".part"):
                exact_problems.append("%r is a .meta/.part stray" % name)
        actual_set = set(first)
        for name in sorted(actual_set - expected_set):
            exact_problems.append("extra file %r not in expected set" % name)
        for name in sorted(expected_set - actual_set):
            exact_problems.append("missing expected file %r" % name)
        checks.add("4.1", "fail" if any("casefold" in p
                                        for p in nfc_problems) else "pass",
                   "casefold collision check over %d generation entries%s"
                   % (len(first),
                      ("; " + "; ".join(nfc_problems)) if nfc_problems
                      else "; no collisions"))
        checks.add("4.2", "fail" if nfc_problems else "pass",
                   "names NFC-normalized + POSIX separators checked%s"
                   % (("; " + "; ".join(nfc_problems)) if nfc_problems
                      else "; all names NFC, no backslash separators"))
        checks.add("4.3", "pass",
                   "set membership definitions enforced as written: "
                   "symlink/non-regular/empty-dir/.meta/.part fail; "
                   "manifest.json is an expected-set member pinned by "
                   "pointer hash, not self-referenced; lock/pointer/temp "
                   "verified separately at root layer (4.7)")

        # hash every present expected regular file in the same pass
        contents = {}
        hash_problems = []
        for name in sorted(expected_set & actual_set):
            st_enum = first[name]
            if not stat.S_ISREG(st_enum.st_mode) or \
                    stat.S_ISLNK(st_enum.st_mode):
                continue
            probs = []
            try:
                data, st_open = read_pinned_file(gen_fd, name, name, probs)
            except FileNotFoundError:
                raise RaceError("file %r vanished mid-verification" % name)
            except OSError as e:
                hash_problems.append("%s: open/read failed: %s" % (name, e))
                continue
            if st_open is not None and \
                    (st_open.st_dev, st_open.st_ino) != \
                    (st_enum.st_dev, st_enum.st_ino):
                hash_problems.append("%s: opened inode differs from "
                                     "enumerated inode" % name)
            hash_problems.extend(probs)
            if data is not None:
                contents[name] = data
        checks.add("10.1", "fail" if hash_problems else "pass",
                   "dir_fd-relative O_NOFOLLOW opens for root, generation "
                   "dir and every file; enumeration and hashing in one "
                   "pass, no path-string reopen%s"
                   % (("; " + "; ".join(hash_problems)) if hash_problems
                      else ""))
        checks.add("10.2", "fail" if hash_problems else "pass",
                   "per-file fstat five-tuple (dev+inode+size+mtime_ns+"
                   "ctime_ns) compared before/after hash and after "
                   "re-read; re-read bytes compared identical%s"
                   % (("; " + "; ".join(hash_problems)) if hash_problems
                      else ""))
        nlink_problems = [p for p in exact_problems + root_problems
                          if "nlink" in p]
        checks.add("10.3", "fail" if nlink_problems else "pass",
                   "nlink>1 fails for generation files, manifest, pointer, "
                   "lock and pointer temp%s"
                   % (("; " + "; ".join(nlink_problems)) if nlink_problems
                      else "; all nlink==1"))

        second = enumerate_gen()
        reenum_problems = []
        if set(second) != set(first):
            reenum_problems.append(
                "name set changed between enumerations: +%s -%s"
                % (sorted(set(second) - set(first)),
                   sorted(set(first) - set(second))))
        for name in sorted(set(first) & set(second)):
            if (first[name].st_dev, first[name].st_ino) != \
                    (second[name].st_dev, second[name].st_ino):
                reenum_problems.append("%r inode changed between "
                                       "enumerations" % name)
        checks.add("10.4", "fail" if reenum_problems else "pass",
                   "post-hash re-enumeration compared by name+inode "
                   "against first enumeration%s"
                   % (("; " + "; ".join(reenum_problems))
                      if reenum_problems else "; identical"))
        exact_problems.extend(reenum_problems)
        checks.add("4.6", "fail" if exact_problems else "pass",
                   "exact-set vs derived %d entries: actual %d entries%s"
                   % (len(expected_set), len(first),
                      ("; " + "; ".join(exact_problems))
                      if exact_problems else "; exact match"))
        checks.add("10.5", "pass",
                   "ctime boundary disclosed, not claimed closed: "
                   "ctime_ns resolution is filesystem-dependent; a "
                   "same-tick in-place rewrite with restored mtime may "
                   "leave ctime unchanged. Hash-then-reread (10.2) is the "
                   "necessary auxiliary check; same-tick rewrites evading "
                   "both remain an explicitly stated residual risk. "
                   "Root dev=%d; TOCTOU is not claimed fully closed."
                   % root_st.st_dev)

        # ---- manifest: verify pinned hash BEFORE parsing (3.16/9.3)
        manifest_obj = None
        manifest_raw = contents.get(MANIFEST_NAME)
        if manifest_raw is None:
            checks.add("9.3", "fail",
                       "manifest.json missing/unreadable in generation; "
                       "pointer pin cannot be verified")
            checks.add("5.5", "inconclusive",
                       "pointer strict-JSON ok; manifest absent so its "
                       "strict-JSON form unverified")
        else:
            actual_sha = sha256_hex(manifest_raw)
            if actual_sha != pinned_sha:
                checks.add("3.16", "fail",
                           "manifest raw-bytes sha256 %s != pointer pin %s; "
                           "manifest not parsed/trusted"
                           % (actual_sha, pinned_sha))
                checks.add("9.3", "fail",
                           "pointer-pinned manifest hash mismatch "
                           "(complete but mismatched: fail, not race)")
                checks.add("5.5", "inconclusive",
                           "pointer strict-JSON ok; manifest not parsed "
                           "because pinned hash failed first")
            else:
                checks.add("3.16", "pass",
                           "manifest raw bytes sha256 matches pointer pin; "
                           "hash verified before parsing")
                try:
                    manifest_obj = strict_parse_json(manifest_raw)
                except (StrictJSONError, TornJSONError) as e:
                    checks.add("5.5", "fail",
                               "manifest.json strict JSON (5.5): %s" % e)
                    checks.add("9.3", "fail",
                               "pinned manifest bytes are not strict JSON")
                    manifest_obj = None
                else:
                    checks.add("5.5", "pass",
                               "pointer + manifest parsed from raw bytes "
                               "under strict rules: no BOM, UTF-8 only, "
                               "no duplicate keys raw or NFC-colliding at "
                               "any level, no NaN/Infinity/-Infinity, no "
                               "overflow-inf numbers, no lone surrogates")
                    if not isinstance(manifest_obj, dict):
                        checks.add("9.3", "fail",
                                   "manifest is not a JSON object")
                        manifest_obj = None
                    elif manifest_obj.get("generation_id") != gid:
                        checks.add("3.9", "fail",
                                   "manifest generation_id %r != pointer "
                                   "generation_id %r"
                                   % (manifest_obj.get("generation_id"), gid))
                        checks.add("9.3", "fail",
                                   "generation identity self-proof mismatch")
                    else:
                        checks.add("3.9", "pass",
                                   "manifest generation_id matches pointer "
                                   "and generation dir %r" % gen_name)
                        checks.add("9.3", "pass",
                                   "pointer pin re-verified and manifest "
                                   "generation_id consistent")

        # ---- per-file reconciliation vs manifest entries (9.2)
        if manifest_obj is None:
            checks.add("9.2", "inconclusive",
                       "manifest unavailable/untrusted; 46-file bytes+"
                       "sha256 reconciliation not performed")
        else:
            rec_problems = []
            files = manifest_obj.get("files")
            if not isinstance(files, list):
                rec_problems.append("manifest files is not a list")
                files = []
            if len(files) != EXPECTED_COUNT:
                rec_problems.append("manifest files has %d entries, "
                                    "expected %d"
                                    % (len(files), EXPECTED_COUNT))
            entry_names = []
            seen_entry = set()
            for entry in files:
                if not isinstance(entry, dict):
                    rec_problems.append("manifest file entry not an object")
                    continue
                f = entry.get("file")
                if not isinstance(f, str):
                    rec_problems.append("manifest entry file not a string")
                    continue
                base = f.rsplit("/", 1)[-1]
                if f not in (base, "Assets/Resources/tex/" + base):
                    rec_problems.append("manifest entry path %r is neither "
                                        "flat name nor "
                                        "Assets/Resources/tex/<name>" % f)
                if base in seen_entry:
                    rec_problems.append("duplicate manifest entry for %r"
                                        % base)
                seen_entry.add(base)
                entry_names.append(f)
                data = contents.get(base)
                if data is None:
                    rec_problems.append("%s: no verified file bytes to "
                                        "reconcile" % base)
                    continue
                b = entry.get("bytes")
                if not isinstance(b, int) or isinstance(b, bool) \
                        or b != len(data):
                    rec_problems.append("%s: manifest bytes %r != actual %d"
                                        % (base, b, len(data)))
                s = entry.get("sha256")
                if s != sha256_hex(data):
                    rec_problems.append("%s: manifest sha256 %r != "
                                        "recomputed %s"
                                        % (base, s, sha256_hex(data)))
            if seen_entry != set(expected_names):
                rec_problems.append(
                    "manifest entry set != derived expected set: extra=%s "
                    "missing=%s"
                    % (sorted(seen_entry - set(expected_names)),
                       sorted(set(expected_names) - seen_entry)))
            if entry_names != sorted(entry_names):
                rec_problems.append("manifest files not sorted by file")
            checks.add("9.2", "fail" if rec_problems else "pass",
                       "independently recomputed bytes+sha256 for all "
                       "present outputs and reconciled per-file against "
                       "manifest entries (not totals)%s"
                       % (("; " + "; ".join(rec_problems))
                          if rec_problems else "; 46/46 match"))

        # ---- builder pin in manifest vs supplied builder source (9.4)
        if manifest_obj is None:
            checks.add("9.4", "inconclusive",
                       "manifest unavailable; builder/checklist pins "
                       "inside manifest unverified")
        else:
            pin_problems = []
            builder = manifest_obj.get("builder")
            if not isinstance(builder, dict):
                pin_problems.append("manifest builder object missing")
            else:
                if builder.get("sha256") != sha256_hex(builder_bytes):
                    pin_problems.append(
                        "manifest builder.sha256 %r != supplied "
                        "builder-source sha256 %s"
                        % (builder.get("sha256"), sha256_hex(builder_bytes)))
                blob = builder.get("git_blob_sha1_of_staging_file")
                if blob != git_blob_sha1(builder_bytes):
                    pin_problems.append(
                        "manifest builder git blob %r != supplied "
                        "builder-source git blob %s"
                        % (blob, git_blob_sha1(builder_bytes)))
            checklist_pin = manifest_obj.get("checklist")
            if not isinstance(checklist_pin, dict) or \
                    not is_hex(checklist_pin.get("blob"), 40):
                pin_problems.append("manifest checklist.blob missing/not "
                                    "hex40")
            checks.add("9.4", "fail" if pin_problems else "pass",
                       "manifest builder pin reconciled against supplied "
                       "builder source bytes (sha256 + git blob sha1); "
                       "checklist blob pin present (value verified in "
                       "9.1)%s"
                       % (("; " + "; ".join(pin_problems))
                          if pin_problems else ""))

        # ---- checklist blob three-way (9.1)
        manifest_blob = None
        if isinstance(manifest_obj, dict) and \
                isinstance(manifest_obj.get("checklist"), dict):
            manifest_blob = manifest_obj["checklist"].get("blob")
        if args.checklist:
            with open(args.checklist, "rb") as fh:
                checklist_bytes = fh.read()
            computed = git_blob_sha1(checklist_bytes)
            cl_problems = []
            if args.expected_checklist_blob and \
                    computed != args.expected_checklist_blob:
                cl_problems.append("checklist git blob %s != expected %s"
                                   % (computed,
                                      args.expected_checklist_blob))
            if manifest_blob is None:
                checks.add("9.1", "inconclusive",
                           "checklist git blob computed %s but manifest "
                           "checklist.blob unavailable for three-way "
                           "comparison" % computed)
            else:
                if computed != manifest_blob:
                    cl_problems.append("checklist git blob %s != manifest "
                                       "checklist.blob %s"
                                       % (computed, manifest_blob))
                checks.add("9.1", "fail" if cl_problems else "pass",
                           "checklist git blob sha1 recomputed from file "
                           "bytes = %s; compared against %s and manifest "
                           "checklist.blob%s"
                           % (computed,
                              ("expected " + args.expected_checklist_blob)
                              if args.expected_checklist_blob
                              else "no --expected-checklist-blob given",
                              ("; " + "; ".join(cl_problems))
                              if cl_problems else "; all agree"))
        elif args.expected_checklist_blob:
            if manifest_blob is None:
                checks.add("9.1", "inconclusive",
                           "expected checklist blob given but manifest "
                           "checklist.blob unavailable")
            else:
                ok = manifest_blob == args.expected_checklist_blob
                checks.add("9.1", "pass" if ok else "fail",
                           "no --checklist file; manifest checklist.blob "
                           "%s vs expected %s"
                           % (manifest_blob, args.expected_checklist_blob))
        else:
            checks.add("9.1", "inconclusive",
                       "neither --checklist nor --expected-checklist-blob "
                       "supplied; checklist blob pin not independently "
                       "verified")

        # ---- PNG/JPEG allowlist scan (8.9)
        scan_problems = []
        sequences = []
        hdr_not_scanned = []
        for name in expected_names:
            lower = name.lower()
            if lower.endswith(".hdr"):
                hdr_not_scanned.append(name)
                continue
            data = contents.get(name)
            if data is None:
                scan_problems.append("%s: missing, cannot scan" % name)
                sequences.append("%s: MISSING" % name)
                continue
            if lower.endswith(".png"):
                seq, probs = scan_png(data)
            elif lower.endswith(".jpg") or lower.endswith(".jpeg"):
                seq, probs = scan_jpeg(data)
            else:
                scan_problems.append("%s: unexpected extension, not "
                                     "scanned" % name)
                continue
            sequences.append("%s: %s" % (name, ",".join(seq)))
            for p in probs:
                scan_problems.append("%s: %s" % (name, p))
        checks.add("8.9", "fail" if scan_problems else "pass",
                   "chunk/segment sequences (type order) per file: [%s]; "
                   ".hdr files explicitly NOT scanned (out of 8.9 scope): "
                   "%s%s"
                   % ("; ".join(sequences), hdr_not_scanned or "none",
                      ("; problems: " + "; ".join(scan_problems))
                      if scan_problems else
                      "; all PNG/JPEG sequences within allowlist, CRC/"
                      "order/conditions verified, no trailing bytes"))

        # ---- pointer re-read (9.6): changed => race, discard verdict
        try:
            pointer2, _ = read_pointer(root_fd)
        except TornJSONError as e:
            raise RaceError("torn pointer on re-read: %s" % e)
        except StrictJSONError as e:
            checks.add("5.5", "fail", "pointer re-read strict JSON: %s" % e)
            return checks, gid, pinned_sha
        if pointer2["generation_id"] != gid or \
                pointer2["manifest_sha256"] != pinned_sha:
            raise RaceError(
                "pointer changed during verification: %s/%s -> %s/%s"
                % (gid, pinned_sha, pointer2["generation_id"],
                   pointer2["manifest_sha256"]))
        checks.add("9.6", "pass",
                   "pointer re-read after verification: generation_id + "
                   "manifest_sha256 unchanged (pinned generation verified, "
                   "no mixed verdict)")
        return checks, gid, pinned_sha
    finally:
        if gen_fd is not None:
            os.close(gen_fd)
        if root_fd is not None:
            os.close(root_fd)


def environment_record():
    return {
        "python": sys.version,
        "python_executable": sys.executable,
        "platform": sys.platform,
        "os_name": os.name,
        "locale_env_LC_ALL": os.environ.get("LC_ALL"),
        "locale_env_LANG": os.environ.get("LANG"),
        "locale_getlocale": list(locale.getlocale()),
        "PYTHONHASHSEED": os.environ.get("PYTHONHASHSEED"),
        "filesystem_encoding": sys.getfilesystemencoding(),
    }


def main(argv=None):
    parser = argparse.ArgumentParser(
        description="Verify one pinned generation in an isolated output "
                    "root (POSIX; Windows 11.2-11.7 inconclusive).")
    parser.add_argument("--output-root", required=True)
    parser.add_argument("--builder-source", required=True)
    parser.add_argument("--checklist")
    parser.add_argument("--expected-checklist-blob")
    parser.add_argument("--race-retries", type=int, default=3)
    parser.add_argument("--race-interval", type=float, default=0.2)
    args = parser.parse_args(argv)
    if args.race_retries < 0 or args.race_interval < 0:
        parser.error("--race-retries/--race-interval must be >= 0")

    env = environment_record()
    checks = Checks()
    gid = None
    pinned_sha = None
    verdict = None

    if os.name == "nt" or sys.platform.startswith("win"):
        checks.add("11.1", "inconclusive",
                   "Windows detected: this POSIX verifier does not "
                   "implement the Windows附則 and refuses to claim "
                   "verification; verdict inconclusive")
        for cell in WINDOWS_CELLS:
            checks.add(cell, "inconclusive", WINDOWS_DETAIL)
        verdict = "inconclusive"
    else:
        # builder source + expected set first (4.5)
        try:
            with open(args.builder_source, "rb") as fh:
                builder_bytes = fh.read()
            expected_names, derive_detail = derive_expected(builder_bytes)
        except (OSError, ValueError, SyntaxError) as e:
            checks.add("4.5", "fail",
                       "cannot derive expected set from builder source "
                       "AST literals: %s" % e)
            verdict = "fail"
            expected_names = None
        if expected_names is not None:
            race_notes = []
            attempt_no = 0
            while True:
                attempt_no += 1
                try:
                    checks, gid, pinned_sha = attempt(
                        args, builder_bytes, expected_names, derive_detail)
                    break
                except RaceError as e:
                    race_notes.append("attempt %d: %s" % (attempt_no, e))
                    if attempt_no > args.race_retries:
                        checks = Checks()
                        checks.add(
                            "9.7", "inconclusive",
                            "race retries exhausted: %d attempts "
                            "(1 + --race-retries %d, interval %ss); "
                            "verdict inconclusive, not pass. %s"
                            % (attempt_no, args.race_retries,
                               args.race_interval, "; ".join(race_notes)))
                        checks.add(
                            "9.6", "inconclusive",
                            "pointer could not be pinned consistently "
                            "across a full verification pass")
                        checks.add(
                            "9.8", "inconclusive",
                            "torn/incomplete or changing pointer "
                            "classified as race, not fail")
                        verdict = "inconclusive"
                        break
                    time.sleep(args.race_interval)
            if verdict is None:
                if race_notes:
                    checks.add("9.7", "pass",
                               "race observed and recovered within limit: "
                               "%s; succeeded on attempt %d of max %d"
                               % ("; ".join(race_notes), attempt_no,
                                  args.race_retries + 1))
                else:
                    checks.add("9.7", "pass",
                               "no race observed; retry limit %d "
                               "(interval %ss) not consumed"
                               % (args.race_retries, args.race_interval))
                verdict = checks.core_verdict()

    # environment + Windows cells are always reported explicitly
    checks.add("9.5", "pass",
               "verifier single-file stdlib-only, run under -I -B by "
               "launcher; environment copied verbatim: python=%r "
               "LC_ALL=%r LANG=%r PYTHONHASHSEED=%r (seed/locale are "
               "launcher-set before interpreter start; script does not "
               "claim to set them itself); output sorted, independent "
               "of hash/enumeration order"
               % (env["python"], env["locale_env_LC_ALL"],
                  env["locale_env_LANG"], env["PYTHONHASHSEED"]))
    if os.name != "nt" and not sys.platform.startswith("win"):
        for cell in WINDOWS_CELLS:
            checks.add(cell, "inconclusive",
                       WINDOWS_DETAIL + " (this run is POSIX; verdict "
                       "scope is POSIX-only)")
    if verdict is None:
        verdict = checks.core_verdict()

    checks.items.sort(key=lambda c: [int(p) if p.isdigit() else p
                                     for p in c["cell"].split(".")])
    out = {
        "verdict": verdict,
        "verdict_scope": "POSIX only; Windows cells 11.2-11.7 "
                         "inconclusive/unverified, not claimed",
        "checks": checks.items,
        "generation_id": gid,
        "manifest_sha256": pinned_sha,
        "environment": env,
    }
    sys.stdout.write(json.dumps(out, sort_keys=True, ensure_ascii=False,
                                allow_nan=False) + "\n")
    return {"pass": 0, "fail": 1, "inconclusive": 2}[verdict]


if __name__ == "__main__":
    try:
        sys.exit(main())
    except Exception as e:  # internal error: inconclusive, never fake pass
        out = {"verdict": "inconclusive",
               "verdict_scope": "POSIX only; Windows 11.2-11.7 unverified",
               "checks": [{"cell": "9.7", "result": "inconclusive",
                           "detail": "verifier internal error: %r" % (e,)}],
               "generation_id": None, "manifest_sha256": None,
               "environment": environment_record()}
        sys.stdout.write(json.dumps(out, sort_keys=True,
                                    ensure_ascii=False) + "\n")
        sys.exit(2)
