#!/usr/bin/env python3
"""Scene-entry exempt-cap blind-seal tool (dry-run + formal, same commit).

Implements roundtable id3813 / dry-run design v2.2 on top of cap proposal
v2.2 sec.4-5 and exempt criteria v4.2 sec.1-5.  Stdlib only: AES-256-GCM,
X25519 and HPKE base mode (DHKEM(X25519,HKDF-SHA256)+HKDF-SHA256+
AES-256-GCM, RFC 9180) are implemented here so the pinned tool has no
third-party dependency whose upgrade would silently change behaviour.

Salt / key / share_red / nonce / HPKE ephemeral randomness comes only from
os.urandom (OS CSPRNG).  Secrets are never written to stdout/stderr, argv,
env or temp files; the pattern list built for the sec.3-7 scan lives only in
memory and only its sha256 + per-category counts leave the process.
"""
import argparse
import base64
import hashlib
import hmac
import json
import os
import re
import shutil
import sys
import tempfile

VERSION = "exempt-cap-source-v2.2"
DOMAIN = b"exempt-cap-source-v2.2"
DEFINITIONS_DOMAIN = b"exempt-cap-definitions-v2.2"
HPKE_INFO = b"exempt-cap-share-v2.2"
PADDING_TIER = 1048576
DEFINITIONS_PATHS = [
    "docs/scene-entry-exempt-criteria-v4.md",
    "docs/scene-entry-exempt-cap-source-proposal-v2.md",
    "docs/scene-entry-manifest-schema-v3.8.md",
    "tools/scene_entry_manifest_check_v3_8.py",
]
BUCKETS = ["exempt_candidate", "exclusion_candidate", "unclassified",
           "replace_candidate", "out_of_scope_candidate"]
REASONS = ["vertex_color_keep", "non_building", "proxy_only",
           "all_one_deferred"]
TOTAL_ORDER = [("exempt_candidate", "-"),
               ("exempt_candidate", "vertex_color_keep"),
               ("exempt_candidate", "non_building"),
               ("exempt_candidate", "proxy_only"),
               ("exempt_candidate", "all_one_deferred"),
               ("exclusion_candidate", "-"), ("unclassified", "-"),
               ("replace_candidate", "-"), ("out_of_scope_candidate", "-"),
               ("universe", "-"), ("authoring_universe", "-"),
               ("double_count_extra", "-")]
CORE_KEYS = ["version", "snapshot_hash", "definitions_hash", "tool_commit",
             "tool_file_sha256", "counter", "share_recipient_red",
             "share_recipient_fatdog", "known_info_declaration_ids",
             "padding_tier_bytes", "supersedes_commitment"]
SEAL_EXTRA_KEYS = ["commitment", "nonce", "ciphertext_sha256",
                   "sealed_share_red_sha256", "sealed_share_fatdog_sha256"]
HEX64 = re.compile(r"^[0-9a-f]{64}$")
HEX40 = re.compile(r"^[0-9a-f]{40}$")
SLUG = re.compile(r"^[a-z][a-z0-9_-]{0,31}$")
# sec.3-7 anchored scan parameters (also carried in the input package).
SCAN_THRESHOLDS = {"canary": 16, "salt": 8, "share_red": 8,
                   "share_fatdog": 8, "key": 8, "counts": 24}
SEPARATORS = b" \t\n\r-_:.,;|"
SEPARATORS_URLSAFE = b" \t\n\r:.,;|"


class Abort(Exception):
    """Fail-closed abort: no commitment / manifest / blob is produced."""


def write_secret_exclusive(path, data):
    fd = os.open(path, os.O_WRONLY | os.O_CREAT | os.O_EXCL, 0o600)
    try:
        os.write(fd, data)
    finally:
        os.close(fd)


def write_outputs_atomic(out_dir, outputs):
    out_dir = os.path.abspath(out_dir)
    parent = os.path.dirname(out_dir) or "."
    os.makedirs(parent, exist_ok=True)
    if os.path.lexists(out_dir):
        raise Abort("output directory already exists")
    tmp = tempfile.mkdtemp(prefix=".exempt-cap-out-", dir=parent)
    try:
        for name, data in outputs.items():
            if name != os.path.basename(name):
                raise Abort("output name malformed")
            with open(os.path.join(tmp, name), "wb") as fh:
                fh.write(data)
        os.rename(tmp, out_dir)
    except BaseException:
        shutil.rmtree(tmp, ignore_errors=True)
        raise


def sha256_hex(data):
    return hashlib.sha256(data).hexdigest()


def lp(data):
    return len(data).to_bytes(8, "big") + data


# ---------------------------------------------------------------- AES-GCM
def _gf_mul(a, b):
    p = 0
    for _ in range(8):
        if b & 1:
            p ^= a
        hi = a & 0x80
        a = (a << 1) & 0xFF
        if hi:
            a ^= 0x1B
        b >>= 1
    return p


def _build_sbox():
    sbox = []
    for i in range(256):
        inv = 0
        if i:
            r, b, e = 1, i, 254
            while e:
                if e & 1:
                    r = _gf_mul(r, b)
                b = _gf_mul(b, b)
                e >>= 1
            inv = r
        s = inv
        for rot in (1, 2, 3, 4):
            s ^= ((inv << rot) | (inv >> (8 - rot))) & 0xFF
        sbox.append((s ^ 0x63) & 0xFF)
    return sbox


_SBOX = _build_sbox()
_RCON = [1, 2, 4, 8, 16, 32, 64, 128, 27, 54, 108, 216, 171, 77]


def _mul2(x):
    return ((x << 1) ^ (0x1B if x & 0x80 else 0)) & 0xFF


_TE = []
for _rot in range(4):
    _tab = []
    for _i in range(256):
        _s = _SBOX[_i]
        _w = (_mul2(_s) << 24) | (_s << 16) | (_s << 8) | (_mul2(_s) ^ _s)
        _tab.append(((_w >> (8 * _rot)) | (_w << (32 - 8 * _rot))) & 0xFFFFFFFF
                    if _rot else _w)
    _TE.append(_tab)
_TE0, _TE1, _TE2, _TE3 = _TE


def _aes256_round_keys(key):
    assert len(key) == 32
    w = [int.from_bytes(key[i:i + 4], "big") for i in range(0, 32, 4)]
    for i in range(8, 60):
        temp = w[i - 1]
        if i % 8 == 0:
            temp = ((_SBOX[(temp >> 16) & 0xFF] ^ _RCON[i // 8 - 1]) << 24
                    | _SBOX[(temp >> 8) & 0xFF] << 16
                    | _SBOX[temp & 0xFF] << 8
                    | _SBOX[(temp >> 24) & 0xFF])
        elif i % 8 == 4:
            temp = (_SBOX[(temp >> 24) & 0xFF] << 24
                    | _SBOX[(temp >> 16) & 0xFF] << 16
                    | _SBOX[(temp >> 8) & 0xFF] << 8
                    | _SBOX[temp & 0xFF])
        w.append(w[i - 8] ^ temp)
    return w


def _aes_encrypt_block(rk, block):
    x0 = int.from_bytes(block[0:4], "big") ^ rk[0]
    x1 = int.from_bytes(block[4:8], "big") ^ rk[1]
    x2 = int.from_bytes(block[8:12], "big") ^ rk[2]
    x3 = int.from_bytes(block[12:16], "big") ^ rk[3]
    for rnd in range(1, 14):
        k = 4 * rnd
        x0, x1, x2, x3 = (
            _TE0[x0 >> 24] ^ _TE1[(x1 >> 16) & 0xFF] ^ _TE2[(x2 >> 8) & 0xFF]
            ^ _TE3[x3 & 0xFF] ^ rk[k],
            _TE0[x1 >> 24] ^ _TE1[(x2 >> 16) & 0xFF] ^ _TE2[(x3 >> 8) & 0xFF]
            ^ _TE3[x0 & 0xFF] ^ rk[k + 1],
            _TE0[x2 >> 24] ^ _TE1[(x3 >> 16) & 0xFF] ^ _TE2[(x0 >> 8) & 0xFF]
            ^ _TE3[x1 & 0xFF] ^ rk[k + 2],
            _TE0[x3 >> 24] ^ _TE1[(x0 >> 16) & 0xFF] ^ _TE2[(x1 >> 8) & 0xFF]
            ^ _TE3[x2 & 0xFF] ^ rk[k + 3],
        )
    out = []
    for c, x in enumerate((x0, x1, x2, x3)):
        cols = (x0, x1, x2, x3)
        word = 0
        for r in range(4):
            byte = (cols[(c + r) % 4] >> (24 - 8 * r)) & 0xFF
            word = (word << 8) | _SBOX[byte]
        out.append(word ^ rk[56 + c])
    return b"".join(w.to_bytes(4, "big") for w in out)


class _GHash:
    def __init__(self, h_bytes):
        self.h = int.from_bytes(h_bytes, "big")
        # Shoup 4-bit tables over GF(2^128) with GCM polynomial.
        self.tables = []
        for pos in range(32):
            row = []
            for nib in range(16):
                x = nib << (124 - 4 * pos)
                row.append(self._mul(x, self.h))
            self.tables.append(row)

    @staticmethod
    def _mul(x, y):
        # carry-less multiply then reduce mod x^128+x^7+x^2+x+1 (bit-reflected
        # GCM convention: work on reversed-bit representation via integers
        # where bit i is coefficient of x^(127-i)).
        z = 0
        v = y
        for i in range(128):
            if (x >> (127 - i)) & 1:
                z ^= v
            if v & 1:
                v = (v >> 1) ^ 0xE1000000000000000000000000000000
            else:
                v >>= 1
        return z

    def update(self, data):
        y = 0
        for off in range(0, len(data), 16):
            block = data[off:off + 16].ljust(16, b"\0")
            y ^= int.from_bytes(block, "big")
            acc = 0
            for pos in range(32):
                acc ^= self.tables[pos][(y >> (124 - 4 * pos)) & 0xF]
            y = acc
        return y.to_bytes(16, "big")


def _gcm_crypt(key, nonce, data, aad, decrypt=False, tag=None):
    rk = _aes256_round_keys(key)
    j0 = nonce + b"\0\0\0\1"
    h = _aes_encrypt_block(rk, b"\0" * 16)
    out = bytearray()
    counter = 2
    for off in range(0, len(data), 16):
        ctr = nonce + counter.to_bytes(4, "big")
        ks = _aes_encrypt_block(rk, ctr)
        chunk = data[off:off + 16]
        out += bytes(a ^ b for a, b in zip(chunk, ks))
        counter += 1
    ct = bytes(out) if not decrypt else data
    gh = _GHash(h)
    padded_aad = aad + b"\0" * (-len(aad) % 16)
    padded_ct = ct + b"\0" * (-len(ct) % 16)
    lengths = (len(aad) * 8).to_bytes(8, "big") + (len(ct) * 8).to_bytes(8, "big")
    s = gh.update(padded_aad + padded_ct + lengths)
    ej0 = _aes_encrypt_block(rk, j0)
    calc_tag = bytes(a ^ b for a, b in zip(s, ej0))
    if decrypt:
        if tag is None or not hmac.compare_digest(calc_tag, tag):
            raise Abort("AEAD tag verification failed")
        return bytes(out)
    return bytes(out), calc_tag


def aes_gcm_encrypt(key, nonce, plaintext, aad):
    return _gcm_crypt(key, nonce, plaintext, aad)


def aes_gcm_decrypt(key, nonce, ciphertext, tag, aad):
    return _gcm_crypt(key, nonce, ciphertext, aad, decrypt=True, tag=tag)


# ---------------------------------------------------------------- X25519
_P = 2 ** 255 - 19


def x25519(scalar_bytes, u_bytes):
    k = bytearray(scalar_bytes)
    k[0] &= 248
    k[31] &= 127
    k[31] |= 64
    n = int.from_bytes(k, "little")
    x1 = int.from_bytes(u_bytes, "little") & ((1 << 255) - 1)
    x2, z2, x3, z3, swap = 1, 0, x1, 1, 0
    a24 = 121665
    for t in range(254, -1, -1):
        bit = (n >> t) & 1
        swap ^= bit
        if swap:
            x2, x3 = x3, x2
            z2, z3 = z3, z2
        swap = bit
        a = (x2 + z2) % _P
        aa = a * a % _P
        b = (x2 - z2) % _P
        bb = b * b % _P
        e = (aa - bb) % _P
        c = (x3 + z3) % _P
        d = (x3 - z3) % _P
        da = d * a % _P
        cb = c * b % _P
        x3 = (da + cb) ** 2 % _P
        z3 = x1 * (da - cb) ** 2 % _P
        x2 = aa * bb % _P
        z2 = e * (aa + a24 * e) % _P
    if swap:
        x2, x3 = x3, x2
        z2, z3 = z3, z2
    result = x2 * pow(z2, _P - 2, _P) % _P
    if result == 0:
        raise Abort("X25519 all-zero shared secret")
    return result.to_bytes(32, "little")


def x25519_public(private_bytes):
    return x25519(private_bytes, (9).to_bytes(32, "little"))


# ---------------------------------------------------------------- HPKE
def _hkdf_extract(salt, ikm):
    if not salt:
        salt = b"\0" * 32
    return hmac.new(salt, ikm, hashlib.sha256).digest()


def _hkdf_expand(prk, info, length):
    out, t, counter = b"", b"", 1
    while len(out) < length:
        t = hmac.new(prk, t + info + bytes([counter]), hashlib.sha256).digest()
        out += t
        counter += 1
    return out[:length]


_HPKE_SUITE = b"HPKE" + (0x0020).to_bytes(2, "big") + (0x0001).to_bytes(2, "big") \
    + (0x0002).to_bytes(2, "big")
_KEM_SUITE = b"KEM" + (0x0020).to_bytes(2, "big")


def _labeled_extract(suite, salt, label, ikm):
    return _hkdf_extract(salt, b"HPKE-v1" + suite + label + ikm)


def _labeled_expand(suite, prk, label, info, length):
    labeled_info = length.to_bytes(2, "big") + b"HPKE-v1" + suite + label + info
    return _hkdf_expand(prk, labeled_info, length)


def _hpke_key_schedule(shared_secret, info):
    psk_id_hash = _labeled_extract(_HPKE_SUITE, b"", b"psk_id_hash", b"")
    info_hash = _labeled_extract(_HPKE_SUITE, b"", b"info_hash", info)
    context = bytes([0]) + psk_id_hash + info_hash  # mode_base = 0
    secret = _labeled_extract(_HPKE_SUITE, shared_secret, b"secret", b"")
    key = _labeled_expand(_HPKE_SUITE, secret, b"key", context, 32)
    nonce = _labeled_expand(_HPKE_SUITE, secret, b"base_nonce", context, 12)
    return key, nonce


def _dhkem_encap(recipient_public):
    ephemeral_private = os.urandom(32)
    enc = x25519_public(ephemeral_private)
    dh = x25519(ephemeral_private, recipient_public)
    kem_context = enc + recipient_public
    eae_prk = _labeled_extract(_KEM_SUITE, b"", b"eae_prk", dh)
    shared = _labeled_expand(_KEM_SUITE, eae_prk, b"shared_secret",
                             kem_context, 32)
    return shared, enc


def _dhkem_decap(enc, recipient_private):
    recipient_public = x25519_public(recipient_private)
    dh = x25519(recipient_private, enc)
    kem_context = enc + recipient_public
    eae_prk = _labeled_extract(_KEM_SUITE, b"", b"eae_prk", dh)
    return _labeled_expand(_KEM_SUITE, eae_prk, b"shared_secret",
                           kem_context, 32)


def hpke_seal(recipient_public, plaintext, aad):
    shared, enc = _dhkem_encap(recipient_public)
    key, nonce = _hpke_key_schedule(shared, HPKE_INFO)
    ct, tag = aes_gcm_encrypt(key, nonce, plaintext, aad)
    return enc + ct + tag


def hpke_open(recipient_private, blob, aad):
    if len(blob) != 80:
        raise Abort("sealed share blob length is not 80")
    enc, ct, tag = blob[:32], blob[32:64], blob[64:]
    shared = _dhkem_decap(enc, recipient_private)
    key, nonce = _hpke_key_schedule(shared, HPKE_INFO)
    return aes_gcm_decrypt(key, nonce, ct, tag, aad)


def share_aad(role, recipient_public):
    return lp(b"share") + lp(role.encode()) + lp(recipient_public)


# ---------------------------------------------------------------- canonical
def esc(value):
    return (value.replace("\\", "\\\\").replace("\t", "\\t")
            .replace("\n", "\\n").replace("\r", "\\r"))


def unesc(value):
    out, i = [], 0
    while i < len(value):
        ch = value[i]
        if ch == "\\":
            i += 1
            if i >= len(value) or value[i] not in "\\tnr":
                raise Abort("invalid canonical escape")
            out.append({"\\": "\\", "t": "\t", "n": "\n", "r": "\r"}[value[i]])
        else:
            out.append(ch)
        i += 1
    return "".join(out)


def canonical_line(fields):
    return ("\t".join(esc(str(f)) for f in fields) + "\n").encode()


def parse_canonical(data):
    try:
        text = data.decode("utf-8")
    except UnicodeDecodeError:
        raise Abort("canonical bytes are not UTF-8")
    if not text.endswith("\n") or "\r" in text:
        raise Abort("canonical lines must end with LF and contain no raw CR")
    rows = []
    for line in text[:-1].split("\n"):
        if line == "":
            raise Abort("empty canonical line")
        rows.append([unesc(f) for f in line.split("\t")])
    return rows


def validate_rows(rows):
    """rows: list of dicts bucket/reason/instance_id/mesh_guid/mesh_path/
    sibling_chain/slot_index.  Returns rows sorted canonically."""
    seen_key, locator_bucket, locator_instance = set(), {}, {}
    for r in rows:
        if r["bucket"] not in BUCKETS:
            raise Abort("unknown bucket")
        if r["bucket"] == "exempt_candidate":
            if r["reason"] not in REASONS:
                raise Abort("exempt row reason not in closed set")
        elif r["reason"] != "-":
            raise Abort("non-exempt row reason must be -")
        if not isinstance(r["slot_index"], int) or isinstance(r["slot_index"], bool) \
                or r["slot_index"] < 0:
            raise Abort("slot_index must be a non-negative integer")
        for field in ("instance_id", "mesh_guid", "mesh_path"):
            if not r[field]:
                raise Abort("locator field must not be empty: " + field)
        locator = (r["mesh_guid"], r["mesh_path"], r["sibling_chain"],
                   r["slot_index"])
        key = (locator, r["bucket"], r["reason"])
        if key in seen_key:
            raise Abort("duplicate (locator,bucket,reason)")
        seen_key.add(key)
        if locator in locator_bucket and locator_bucket[locator] != r["bucket"]:
            raise Abort("same locator in two buckets")
        locator_bucket[locator] = r["bucket"]
        if locator in locator_instance and \
                locator_instance[locator] != r["instance_id"]:
            raise Abort("same locator with inconsistent instance_id")
        locator_instance[locator] = r["instance_id"]
    return sorted(rows, key=lambda r: (r["instance_id"], r["mesh_guid"],
                                       r["mesh_path"], r["sibling_chain"],
                                       r["slot_index"], r["bucket"],
                                       r["reason"]))


def locator_of(r):
    return (r["mesh_guid"], r["mesh_path"], r["sibling_chain"],
            r["slot_index"])


def build_counts(rows):
    rows = validate_rows(rows)
    if any(r["bucket"] == "unclassified" for r in rows):
        raise Abort("unclassified non-empty")
    out = []
    for r in rows:
        out.append(canonical_line(["row", r["bucket"], r["reason"],
                                   r["instance_id"], r["mesh_guid"],
                                   r["mesh_path"], r["sibling_chain"],
                                   r["slot_index"]]))
    distinct = {}
    for bucket, reason in TOTAL_ORDER[:9]:
        distinct[(bucket, reason)] = len({
            locator_of(r) for r in rows
            if r["bucket"] == bucket and (reason == "-" or r["reason"] == reason)})
    census = len({locator_of(r) for r in rows
                  if r["bucket"] != "out_of_scope_candidate"})
    authoring = len({locator_of(r) for r in rows})
    double_extra = sum(distinct[("exempt_candidate", reason)]
                       for reason in REASONS) - distinct[("exempt_candidate", "-")]
    totals = []
    for bucket, reason in TOTAL_ORDER:
        if bucket == "universe":
            value = census
        elif bucket == "authoring_universe":
            value = authoring
        elif bucket == "double_count_extra":
            value = double_extra
        else:
            value = distinct[(bucket, reason)]
        totals.append(value)
        out.append(canonical_line(["total", bucket, reason, value]))
    asserts = [
        ("bucket_sum_equals_universe",
         totals[0] + totals[5] + totals[6] + totals[7] == totals[9]),
        ("reason_sum_equals_exempt_plus_double_extra",
         totals[1] + totals[2] + totals[3] + totals[4] == totals[0] + totals[11]),
        ("census_plus_out_of_scope_equals_authoring",
         totals[9] + totals[8] == totals[10]),
    ]
    for name, ok in asserts:
        if not ok:
            raise Abort("counts assert failed: " + name)
        out.append(canonical_line(["assert", name, "pass"]))
    return b"".join(out)


def fixture_bytes(rows):
    rows = validate_rows(rows)
    return b"".join(canonical_line(
        ["row", r["bucket"], r["reason"], r["instance_id"], r["mesh_guid"],
         r["mesh_path"], r["sibling_chain"], r["slot_index"]]) for r in rows)


def parse_fixture(data):
    rows = []
    for fields in parse_canonical(data):
        if len(fields) != 8 or fields[0] != "row":
            raise Abort("fixture line is not an 8-field row record")
        if not re.fullmatch(r"0|[1-9][0-9]*", fields[7]):
            raise Abort("slot_index not canonical decimal")
        rows.append({"bucket": fields[1], "reason": fields[2],
                     "instance_id": fields[3], "mesh_guid": fields[4],
                     "mesh_path": fields[5], "sibling_chain": fields[6],
                     "slot_index": int(fields[7])})
    if fixture_bytes(rows) != data:
        raise Abort("fixture bytes are not canonical (sort/escape/order)")
    return rows


CANARY = "synthetic-canary-3813-0123456789abcdef-XYZ"


def synthetic_fixture_rows():
    long_sibling = "/".join("segment-%02d-padding" % i for i in range(32))
    rows = []

    def add(bucket, reason, inst, guid, path, sibling="root", slot=0):
        rows.append({"bucket": bucket, "reason": reason, "instance_id": inst,
                     "mesh_guid": guid, "mesh_path": path,
                     "sibling_chain": sibling, "slot_index": slot})

    add("exempt_candidate", "vertex_color_keep", CANARY,
        "a" * 32, "synthetic/canary.mesh")
    add("exempt_candidate", "vertex_color_keep", "inst-double",
        "b" * 32, "synthetic/double.mesh", "root/child", 1)
    add("exempt_candidate", "non_building", "inst-double",
        "b" * 32, "synthetic/double.mesh", "root/child", 1)
    add("exempt_candidate", "non_building", "inst-nb",
        "c" * 32, "synthetic/nonbuilding.mesh")
    add("exempt_candidate", "proxy_only", "inst-proxy",
        "d" * 32, "synthetic/proxy.mesh", "")
    add("exempt_candidate", "all_one_deferred", "inst-allone",
        "e" * 32, "synthetic/allone.mesh")
    add("exclusion_candidate", "-", "inst-excl",
        "f" * 32, "synthetic/excluded.mesh")
    add("replace_candidate", "-", "inst-repl",
        "0" * 32, "synthetic/replace.mesh")
    add("out_of_scope_candidate", "-", "inst-oos",
        "1" * 32, "synthetic/outofscope.mesh")
    add("replace_candidate", "-", "inst-esc-tab",
        "2" * 32, "synthetic/tab\tin-path.mesh")
    add("replace_candidate", "-", "inst-esc-lf",
        "3" * 32, "synthetic/lf\nin-path.mesh")
    add("replace_candidate", "-", "inst-esc-cr",
        "4" * 32, "synthetic/cr\rin-path.mesh")
    add("replace_candidate", "-", "inst-esc-backslash",
        "5" * 32, "synthetic/back\\slash.mesh")
    add("replace_candidate", "-", "inst-long-sibling",
        "6" * 32, "synthetic/long-sibling.mesh", long_sibling, 2)
    add("replace_candidate", "-", "inst-path-255",
        "7" * 32, "synthetic/" + "p" * 245)          # 255 bytes total
    add("replace_candidate", "-", "inst-path-256",
        "8" * 32, "synthetic/" + "q" * 246)          # 256 bytes total
    add("replace_candidate", "-", "inst-nfc",
        "9" * 32, "synthetic/caf\u00e9-nfc.mesh")
    add("replace_candidate", "-", "inst-nfd",
        "a1" * 16, "synthetic/cafe\u0301-nfd.mesh")
    add("exempt_candidate", "proxy_only", "inst-slot7",
        "b2" * 16, "synthetic/multi-slot.mesh", "root", 7)
    add("replace_candidate", "-", "inst-slot7",
        "b2" * 16, "synthetic/multi-slot.mesh", "root", 8)
    return rows


FIXTURE_MAPPING = [
    ("bucket exempt_candidate x4 reasons", "canary/double/nonbuilding/proxy/allone rows"),
    ("bucket exclusion_candidate", "inst-excl"),
    ("bucket replace_candidate", "inst-repl + escape/boundary rows"),
    ("bucket out_of_scope_candidate", "inst-oos"),
    ("bucket unclassified empty (empty-bucket positive)", "no unclassified row; total row = 0"),
    ("double-count same locator two reasons", "inst-double x2"),
    ("empty sibling_chain", "inst-proxy"),
    ("escapes tab/LF/CR/backslash", "inst-esc-* x4"),
    ("long sibling_chain >=32 segments and >255B", "inst-long-sibling"),
    ("canonical boundary 255/256 byte path", "inst-path-255, inst-path-256"),
    ("NFC/NFD distinct bytes sorting", "inst-nfc, inst-nfd"),
    ("multi-slot same mesh", "inst-slot7 slots 7/8"),
    ("canary >=32 chars in counts", "instance_id = canary token"),
    ("total 12 rows + 3 asserts recomputed", "build_counts over all rows"),
    ("single-row + empty-bucket mini cases", "selftest only, not in fixture"),
    ("unclassified non-empty negative", "selftest / sec.3-8 probe only"),
]


# ---------------------------------------------------------------- manifests
def manifest_bytes(pairs):
    return b"".join(canonical_line([k, v]) for k, v in pairs)


def parse_manifest(data, keys):
    fields = parse_canonical(data)
    if [f[0] for f in fields] != keys or any(len(f) != 2 for f in fields):
        raise Abort("manifest key order/set mismatch")
    if manifest_bytes([(f[0], f[1]) for f in fields]) != data:
        raise Abort("manifest bytes not canonical")
    return dict(fields)


def validate_core(core):
    if core["version"] != VERSION:
        raise Abort("core version mismatch")
    for field in ("snapshot_hash", "definitions_hash", "tool_file_sha256",
                  "share_recipient_red", "share_recipient_fatdog"):
        if not HEX64.fullmatch(core[field]):
            raise Abort("core field not 64 lower hex: " + field)
    if not HEX40.fullmatch(core["tool_commit"]):
        raise Abort("tool_commit not 40 lower hex")
    if not SLUG.fullmatch(core["counter"]):
        raise Abort("counter not a slug")
    if core["padding_tier_bytes"] != str(PADDING_TIER):
        raise Abort("padding tier mismatch")
    if core["supersedes_commitment"] != "-" and \
            not HEX64.fullmatch(core["supersedes_commitment"]):
        raise Abort("supersedes_commitment malformed")
    ids = core["known_info_declaration_ids"]
    if not re.fullmatch(r"[0-9]+(,[0-9]+)*", ids):
        raise Abort("known_info_declaration_ids malformed")
    id_list = [int(x) for x in ids.split(",")]
    if id_list != sorted(set(id_list)):
        raise Abort("known_info_declaration_ids not ascending unique")
    return id_list


def definitions_hash(definitions):
    """definitions: list of (path, bytes) in DEFINITIONS_PATHS order."""
    if [p for p, _ in definitions] != DEFINITIONS_PATHS:
        raise Abort("definitions path set/order mismatch")
    preimage = lp(DEFINITIONS_DOMAIN)
    for path, data in definitions:
        preimage += lp(path.encode()) + lp(data)
    return sha256_hex(preimage)


def commitment_value(core, counts, salt):
    preimage = b"".join([
        lp(DOMAIN),
        lp(bytes.fromhex(core["snapshot_hash"])),
        lp(bytes.fromhex(core["definitions_hash"])),
        lp(bytes.fromhex(core["tool_commit"])),
        lp(bytes.fromhex(core["tool_file_sha256"])),
        lp(counts), lp(salt)])
    return sha256_hex(preimage), preimage


# ---------------------------------------------------------------- sec.3-7 scan
def _b64_forms(secret):
    """All base64 encodings' fully-determined substrings, offsets 0/1/2."""
    forms = {}
    for name, alt in (("base64", None), ("base64url", b"-_")):
        determined = []
        for offset in range(3):
            stream = b"\0" * offset + secret
            enc = base64.b64encode(stream, altchars=alt)
            first_group = -(-offset // 3)
            last_group = (offset + len(secret)) // 3  # exclusive, complete only
            determined.append(enc[4 * first_group:4 * last_group])
        forms[name] = determined
        forms[name + "_padded"] = [base64.b64encode(secret, altchars=alt)]
    return forms


def generate_patterns(secrets):
    """secrets: {category: bytes}.  Returns sorted [(category/form, bytes)].
    The list itself is secret material: callers must not persist it."""
    patterns = set()
    for category, secret in secrets.items():
        t = SCAN_THRESHOLDS[category]
        for i in range(len(secret) - t + 1):
            patterns.add((category + "/raw", secret[i:i + t]))
        for form, text in (("hex", secret.hex().encode()),
                           ("hexupper", secret.hex().upper().encode())):
            for i in range(len(text) - 2 * t + 1):
                patterns.add((category + "/" + form, text[i:i + 2 * t]))
        need = 4 * (-(-t // 3))
        for form, texts in _b64_forms(secret).items():
            for text in texts:
                for i in range(len(text) - need + 1):
                    patterns.add((category + "/" + form, text[i:i + need]))
    return sorted(patterns)


def pattern_list_identity(patterns):
    serial = b"".join(lp(cat.encode()) + lp(pat) for cat, pat in patterns)
    counts = {}
    for cat, _ in patterns:
        counts[cat] = counts.get(cat, 0) + 1
    return sha256_hex(serial), counts


def counts_skeleton(counts):
    """Structure skeleton + value-field spans (byte offsets in counts)."""
    skeleton = bytearray()
    value_spans = []
    pos = 0
    for line in counts.split(b"\n")[:-1]:
        fields = line.split(b"\t")
        kind = fields[0]
        for idx, field in enumerate(fields):
            if idx:
                skeleton += b"\t"
                pos += 1
            is_value = (kind == b"row" and idx >= 3) or \
                       (kind == b"total" and idx == 3)
            if is_value:
                value_spans.append((pos, pos + len(field)))
                skeleton += b"\0"
                pos += len(field)
            else:
                skeleton += field
                pos += len(field)
        skeleton += b"\n"
        pos += 1
    return bytes(skeleton), value_spans


def exclusion_segments(counts):
    skeleton, _ = counts_skeleton(counts)
    segments, current = [], bytearray()
    for byte in skeleton:
        if byte == 0:
            if len(current) >= 24:
                segments.append(bytes(current))
            current = bytearray()
        else:
            current.append(byte)
    if len(current) >= 24:
        segments.append(bytes(current))
    return segments


def _occurrences(haystack, needle):
    starts, i = [], haystack.find(needle)
    while i != -1:
        starts.append(i)
        i = haystack.find(needle, i + 1)
    return starts


def _normalize(data, separators):
    """Remove separator bytes; return (normalized, index_map to original)."""
    out, index_map = bytearray(), []
    sep = set(separators)
    for i, byte in enumerate(data):
        if byte not in sep:
            out.append(byte)
            index_map.append(i)
    return bytes(out), index_map


def _gram_scan(surface, needles):
    """needles: list of bytes -> [(offset, needle_index)] via gram lookup
    grouped by needle length (patterns are windows of secret texts)."""
    by_length = {}
    for idx, needle in enumerate(needles):
        by_length.setdefault(len(needle), {}).setdefault(needle, []).append(idx)
    matches = []
    for length, table in by_length.items():
        if length == 0 or length > len(surface):
            continue
        for offset in range(len(surface) - length + 1):
            found = table.get(surface[offset:offset + length])
            if found:
                matches.extend((offset, idx) for idx in found)
    return matches


def scan_surfaces(surfaces, patterns, counts, segments):
    """surfaces: {name: bytes}.  Returns (hits, excluded) lists of dicts.
    A counts hit is excluded only if it is a substring of an anchored
    exclusion segment and no occurrence in counts overlaps a value field
    (checked in both raw and separator-normalized space)."""
    _, value_spans = counts_skeleton(counts)
    norm_counts, norm_index = _normalize(counts, SEPARATORS)
    norm_segments = [_normalize(s, SEPARATORS)[0] for s in segments]

    def overlaps_value(start, length):
        return any(start < end and start + length > begin
                   for begin, end in value_spans)

    def counts_excludable(needle, normalized):
        if normalized:
            if not any(needle in seg for seg in norm_segments):
                return False
            occ = _occurrences(norm_counts, needle)
            if not occ:
                return False
            return all(not overlaps_value(
                norm_index[s],
                norm_index[s + len(needle) - 1] + 1 - norm_index[s])
                for s in occ)
        if not any(needle in seg for seg in segments):
            return False
        occ = _occurrences(counts, needle)
        return bool(occ) and all(
            not overlaps_value(s, len(needle)) for s in occ)

    hits, excluded = [], []
    # raw pass, then separator-normalized pass per separator set
    passes = [(False, None, patterns)]
    for separators in (SEPARATORS, SEPARATORS_URLSAFE):
        norm_patterns = []
        for category, pattern in patterns:
            is_urlsafe = category.endswith(("base64url", "base64url_padded"))
            if (separators is SEPARATORS_URLSAFE) != is_urlsafe:
                continue
            norm = pattern.translate(None, delete=separators)
            if norm:
                norm_patterns.append((category, norm))
        passes.append((True, separators, norm_patterns))
    for normalized, separators, pats in passes:
        needles = [pat for _, pat in pats]
        if not needles:
            continue
        for name, surface in surfaces.items():
            haystack = surface.translate(None, delete=separators) \
                if normalized else surface
            if normalized and haystack == surface and all(
                    pat.translate(None, delete=separators) == pat
                    for _, pat in pats[:0]):
                pass  # still scan: normalized patterns may differ
            for offset, idx in _gram_scan(haystack, needles):
                category, needle = pats[idx]
                if normalized and needle == patterns and False:
                    continue
                record = {"surface": name, "category": category,
                          "offset": offset, "length": len(needle),
                          "normalized": normalized,
                          "fragment_sha256": sha256_hex(needle)}
                if category.startswith("counts/") and \
                        counts_excludable(needle, normalized):
                    pool = norm_segments if normalized else segments
                    record["exclusion_segment"] = next(
                        i for i, seg in enumerate(pool) if needle in seg)
                    excluded.append(record)
                else:
                    hits.append(record)
    # drop normalized duplicates identical to a raw hit on same surface
    raw_keys = {(h["surface"], h["category"], h["fragment_sha256"])
                for h in hits if not h["normalized"]}
    hits = [h for h in hits if not h["normalized"] or
            (h["surface"], h["category"], h["fragment_sha256"])
            not in raw_keys]
    return hits, excluded


# ---------------------------------------------------------------- package/run
def _b64d(text):
    if not isinstance(text, str):
        raise Abort("base64 field malformed")
    try:
        return base64.b64decode(text.encode(), validate=True)
    except Exception:
        raise Abort("base64 field malformed")


def load_package(package_bytes, expected_sha256):
    if sha256_hex(package_bytes) != expected_sha256:
        raise Abort("input package sha256 does not match anchored value")
    try:
        pkg = json.loads(package_bytes.decode("utf-8"))
    except Exception:
        raise Abort("input package is not valid JSON")
    if not isinstance(pkg, dict) or pkg.get("format") != "exempt-cap-input-package-v1":
        raise Abort("input package format mismatch")
    return pkg


def check_mode(core, pkg, mode):
    ids = validate_core(core)
    test_fps = set(pkg.get("forbidden_test_fingerprints", []))
    fps = {core["share_recipient_red"], core["share_recipient_fatdog"]}
    if len(fps) != 2:
        raise Abort("share recipients must use distinct keys")
    if mode == "dryrun":
        if core["supersedes_commitment"] != "-":
            raise Abort("dry-run mode refuses supersedes commitment")
        if core["counter"] != "dryrun":
            raise Abort("dry-run mode refuses non-dryrun counter")
        if ids != [0]:
            raise Abort("dry-run mode refuses non-zero declaration ids")
    elif mode == "formal":
        if core["counter"] == "dryrun" or ids == [0] or 0 in ids:
            raise Abort("formal mode refuses dry-run reserved values")
        if core["counter"] != pkg.get("allowed_counter"):
            raise Abort("formal counter is not the assigned counter "
                        "(unknown counter fail-closed)")
        if fps & test_fps:
            raise Abort("formal mode refuses test fingerprints")
    else:
        raise Abort("unknown mode")
    if core["supersedes_commitment"] != "-":
        superseded = pkg.get("superseded_core_b64")
        if not superseded:
            raise Abort("supersedes set but superseded core not supplied; "
                        "tool cannot verify, fail-closed")
        old = parse_manifest(_b64d(superseded), CORE_KEYS)
        old_ids = validate_core(old)
        if old["counter"] == "dryrun" or 0 in old_ids or \
                {old["share_recipient_red"],
                 old["share_recipient_fatdog"]} & test_fps:
            raise Abort("superseded core is a dry-run seal")


def _prepare_impl(pkg, mode):
    """Validate everything before any randomness/output.  Returns context."""
    fixture = _b64d(pkg["fixture_b64"])
    rows = parse_fixture(fixture)
    counts = build_counts(rows)
    definitions = [(d["path"], _b64d(d["b64"])) for d in pkg["definitions"]]
    template = _b64d(pkg["core_template_b64"])
    core = parse_manifest(template, CORE_KEYS)
    check_mode(core, pkg, mode)
    if core["snapshot_hash"] != sha256_hex(fixture):
        raise Abort("snapshot_hash does not match fixture")
    if core["definitions_hash"] != definitions_hash(definitions):
        raise Abort("definitions_hash does not match definitions files")
    tool_bytes = open(os.path.abspath(__file__), "rb").read()
    if core["tool_file_sha256"] != sha256_hex(tool_bytes):
        raise Abort("tool_file_sha256 does not match this tool file")
    recipients = {}
    for role, field in (("red", "share_recipient_red"),
                        ("fatdog", "share_recipient_fatdog")):
        info = pkg["recipients"][role]
        public = bytes.fromhex(info["pubkey_hex"])
        if len(public) != 32:
            raise Abort("recipient pubkey not 32 bytes: " + role)
        fingerprint = sha256_hex(public)
        if fingerprint != info["fingerprint"] or fingerprint != core[field]:
            raise Abort("recipient fingerprint mismatch: " + role)
        recipients[role] = public
    if recipients["red"] == recipients["fatdog"]:
        raise Abort("share recipients must use distinct keys")
    if pkg.get("scan_thresholds") != SCAN_THRESHOLDS:
        raise Abort("scan thresholds differ from design v2.2 sec.3-7")
    if _b64d(pkg["separators_b64"]) != SEPARATORS or \
            _b64d(pkg["separators_urlsafe_b64"]) != SEPARATORS_URLSAFE:
        raise Abort("separator sets differ from design v2.2 sec.3-7")
    segments = [_b64d(s) for s in pkg["exclusion_segments_b64"]]
    if segments != exclusion_segments(counts):
        raise Abort("exclusion segments do not match counts skeleton")
    canary = pkg["canary"].encode()
    if len(pkg["canary"]) < 32 or canary not in counts:
        raise Abort("canary missing from counts or shorter than 32 chars")
    return {"fixture": fixture, "rows": rows, "counts": counts,
            "template": template, "core": core, "recipients": recipients,
            "segments": segments, "canary": canary}


def prepare(pkg, mode):
    try:
        return _prepare_impl(pkg, mode)
    except Abort:
        raise
    except Exception:
        raise Abort("input package malformed")


def run_seal(pkg, mode):
    ctx = prepare(pkg, mode)
    core, counts, template = ctx["core"], ctx["counts"], ctx["template"]
    salt = os.urandom(32)
    key = os.urandom(32)
    share_red = os.urandom(32)
    share_fatdog = bytes(a ^ b for a, b in zip(key, share_red))
    nonce = os.urandom(12)
    commitment, preimage = commitment_value(core, counts, salt)
    real_len = len(counts) + 32
    plaintext_len = -(-(8 + real_len) // PADDING_TIER) * PADDING_TIER
    plaintext = real_len.to_bytes(8, "big") + counts + salt
    plaintext += b"\0" * (plaintext_len - len(plaintext))
    ct, tag = aes_gcm_encrypt(key, nonce, plaintext, template)
    ciphertext_blob = nonce + ct + tag
    sealed = {}
    for role, share in (("red", share_red), ("fatdog", share_fatdog)):
        sealed[role] = hpke_seal(ctx["recipients"][role], share,
                                 share_aad(role, ctx["recipients"][role]))
    seal_pairs = [(k, core[k]) for k in CORE_KEYS] + [
        ("commitment", commitment), ("nonce", nonce.hex()),
        ("ciphertext_sha256", sha256_hex(ciphertext_blob)),
        ("sealed_share_red_sha256", sha256_hex(sealed["red"])),
        ("sealed_share_fatdog_sha256", sha256_hex(sealed["fatdog"]))]
    seal_manifest = manifest_bytes(seal_pairs)
    # sec.3-7 first scan, in memory only: emitted text + blobs + report draft.
    secrets = {"canary": ctx["canary"], "salt": salt, "share_red": share_red,
               "share_fatdog": share_fatdog, "key": key, "counts": counts}
    patterns = generate_patterns(secrets)
    pattern_sha, pattern_counts = pattern_list_identity(patterns)
    fields = [("domain", DOMAIN), ("snapshot_hash",
              bytes.fromhex(core["snapshot_hash"])),
              ("definitions_hash", bytes.fromhex(core["definitions_hash"])),
              ("tool_commit", bytes.fromhex(core["tool_commit"])),
              ("tool_file_sha256", bytes.fromhex(core["tool_file_sha256"])),
              ("canonical_counts", counts), ("salt", salt)]
    report = {
        "mode": mode, "commitment": commitment,
        "seal_manifest_sha256": sha256_hex(seal_manifest),
        "core_sha256": sha256_hex(template),
        "canonical_counts_sha256": sha256_hex(counts),
        "ciphertext_sha256": sha256_hex(ciphertext_blob),
        "ciphertext_len": len(ciphertext_blob),
        "sealed_share_red_sha256": sha256_hex(sealed["red"]),
        "sealed_share_fatdog_sha256": sha256_hex(sealed["fatdog"]),
        "nonce_sha256": sha256_hex(nonce),
        "salt_sha256": sha256_hex(salt),
        "commitment_structure": [
            {"field": name, "length": len(value),
             "sha256": sha256_hex(value)} for name, value in fields],
        "pattern_list_sha256": pattern_sha,
        "pattern_counts": pattern_counts,
        "exclusion_segments_sha256": sha256_hex(
            b"".join(lp(s) for s in ctx["segments"])),
    }
    # First scan covers emitted text (stdout/report), not the ciphertext or
    # sealed blobs themselves, which are intended encrypted outputs.
    surfaces = {"seal_manifest": seal_manifest,
                "report": json.dumps(report, sort_keys=True).encode()}
    hits, excluded = scan_surfaces(surfaces, patterns, counts,
                                   ctx["segments"])
    report["first_scan_hits"] = hits
    report["first_scan_excluded"] = excluded
    if hits:
        raise Abort("first scan found unexcluded secret pattern in outputs")
    return {"report": report, "seal_manifest": seal_manifest,
            "ciphertext_blob": ciphertext_blob, "sealed": sealed,
            "counts": counts}


def assemble_package(params):
    fixture = fixture_bytes(synthetic_fixture_rows())
    rows = parse_fixture(fixture)
    counts = build_counts(rows)
    definitions = []
    for path in DEFINITIONS_PATHS:
        with open(params["definition_files"][path], "rb") as fh:
            definitions.append((path, fh.read()))
    tool_bytes = open(os.path.abspath(__file__), "rb").read()
    recipients, fingerprints = {}, {}
    for role in ("red", "fatdog"):
        try:
            public = bytes.fromhex(params["recipients"][role]["pubkey_hex"])
        except Exception:
            raise Abort("recipient pubkey malformed: " + role)
        if len(public) != 32:
            raise Abort("recipient pubkey not 32 bytes: " + role)
        fingerprints[role] = sha256_hex(public)
        recipients[role] = {"pubkey_hex": public.hex(),
                            "fingerprint": fingerprints[role]}
    if fingerprints["red"] == fingerprints["fatdog"]:
        raise Abort("share recipients must use distinct keys")
    core_pairs = [
        ("version", VERSION), ("snapshot_hash", sha256_hex(fixture)),
        ("definitions_hash", definitions_hash(definitions)),
        ("tool_commit", params["tool_commit"]),
        ("tool_file_sha256", sha256_hex(tool_bytes)),
        ("counter", "dryrun"),
        ("share_recipient_red", fingerprints["red"]),
        ("share_recipient_fatdog", fingerprints["fatdog"]),
        ("known_info_declaration_ids", "0"),
        ("padding_tier_bytes", str(PADDING_TIER)),
        ("supersedes_commitment", "-")]
    template = manifest_bytes(core_pairs)
    segments = exclusion_segments(counts)
    pkg = {
        "format": "exempt-cap-input-package-v1",
        "run_id": params["run_id"],
        "fixture_b64": base64.b64encode(fixture).decode(),
        "definitions": [{"path": p,
                         "b64": base64.b64encode(d).decode(),
                         "sha256": sha256_hex(d), "bytes": len(d)}
                        for p, d in definitions],
        "definitions_anchor_commit": params["definitions_anchor_commit"],
        "core_template_b64": base64.b64encode(template).decode(),
        "recipients": recipients,
        "canary": CANARY,
        "scan_thresholds": SCAN_THRESHOLDS,
        "separators_b64": base64.b64encode(SEPARATORS).decode(),
        "separators_urlsafe_b64": base64.b64encode(
            SEPARATORS_URLSAFE).decode(),
        "pattern_serialization": "sorted by (category,bytes); "
                                 "LP(category_utf8)+LP(pattern) concatenated",
        "exclusion_segments_b64": [base64.b64encode(s).decode()
                                   for s in segments],
        "forbidden_test_fingerprints": [fingerprints["red"],
                                        fingerprints["fatdog"]],
        "allowed_counter": None,
        "superseded_core_b64": None,
        "fixture_mapping": FIXTURE_MAPPING,
        "environment": params.get("environment", {}),
    }
    package_bytes = (json.dumps(pkg, ensure_ascii=False, sort_keys=True,
                                indent=1) + "\n").encode()
    return pkg, package_bytes, counts, segments


def decrypt_sealed(core_template, ciphertext_blob, key):
    if len(ciphertext_blob) < 12 + 16:
        raise Abort("ciphertext blob too short")
    nonce, ct, tag = (ciphertext_blob[:12], ciphertext_blob[12:-16],
                      ciphertext_blob[-16:])
    plaintext = aes_gcm_decrypt(key, nonce, ct, tag, core_template)
    if len(plaintext) % PADDING_TIER:
        raise Abort("plaintext not padded to tier")
    real_len = int.from_bytes(plaintext[:8], "big")
    if real_len < 32 or 8 + real_len > len(plaintext):
        raise Abort("real_len out of range")
    counts = plaintext[8:8 + real_len - 32]
    salt = plaintext[8 + real_len - 32:8 + real_len]
    if any(plaintext[8 + real_len:]):
        raise Abort("padding not zero")
    return counts, salt, nonce


def _selftest_package(tmp_definitions):
    red_priv, dog_priv = os.urandom(32), os.urandom(32)
    params = {
        "run_id": "selftest",
        "tool_commit": "1234567890abcdef1234567890abcdef12345678",
        "definitions_anchor_commit": "selftest",
        "definition_files": tmp_definitions,
        "recipients": {
            "red": {"pubkey_hex": x25519_public(red_priv).hex()},
            "fatdog": {"pubkey_hex": x25519_public(dog_priv).hex()}},
        "environment": {"selftest": True},
    }
    pkg, package_bytes, counts, segments = assemble_package(params)
    return pkg, package_bytes, counts, red_priv, dog_priv


def selftest():
    checks = []

    def check(name, condition):
        checks.append((name, bool(condition)))
        if not condition:
            raise Abort("selftest failed: " + name)

    def expect_abort(name, fn):
        try:
            fn()
        except Abort:
            checks.append((name, True))
            return
        raise Abort("selftest probe did not abort: " + name)

    ct, tag = aes_gcm_encrypt(bytes(32), bytes(12), bytes(16), b"")
    check("aes256-gcm NIST vector",
          ct.hex() == "cea7403d4d606b6e074ec5d3baf39d18"
          and tag.hex() == "d0d1c8a799996bf0265b98b5d48ab919")
    priv = bytes.fromhex(
        "77076d0a7318a57d3c16c17251b26645df4c2f87ebc0992ab177fba51db92c2a")
    check("x25519 RFC7748 public",
          x25519_public(priv).hex() ==
          "8520f0098930a754748b7ddcb43ef75a0dbf3a0d26381af4eba4a98eaa9b4e6a")
    check("x25519 RFC7748 shared",
          x25519(priv, bytes.fromhex(
              "de9edb7d7b7dc1b4d35b61c2ece435373f8343c85b78674dadfc7e146f882b4f")
          ).hex() ==
          "4a5d9d5ba4ce2de1728e3bf480350f25e07e21c947d19e3376f09b3c1e161742")
    rows = synthetic_fixture_rows()
    counts = build_counts(rows)
    check("fixture counts totals",
          b"total\texempt_candidate\t-\t6\n" in counts
          and b"total\tunclassified\t-\t0\n" in counts
          and b"total\tdouble_count_extra\t-\t1\n" in counts
          and b"total\tauthoring_universe\t-\t19\n" in counts)
    single = [{"bucket": "replace_candidate", "reason": "-",
               "instance_id": "only", "mesh_guid": "c" * 32,
               "mesh_path": "synthetic/only.mesh", "sibling_chain": "",
               "slot_index": 0}]
    check("single-row mini fixture", b"total\tuniverse\t-\t1\n"
          in build_counts(single))
    expect_abort("unclassified non-empty aborts", lambda: build_counts(
        single + [dict(single[0], bucket="unclassified",
                       instance_id="u", mesh_guid="d" * 32)]))
    expect_abort("duplicate key aborts",
                 lambda: build_counts(single + single))
    expect_abort("cross-bucket locator aborts", lambda: build_counts(
        single + [dict(single[0], bucket="exclusion_candidate")]))

    import tempfile
    with tempfile.TemporaryDirectory() as tmp:
        definition_files = {}
        for path in DEFINITIONS_PATHS:
            local = os.path.join(tmp, path.replace("/", "_"))
            with open(local, "wb") as fh:
                fh.write(b"selftest definition " + path.encode() + b"\n")
            definition_files[path] = local
        pkg, package_bytes, _, red_priv, dog_priv = \
            _selftest_package(definition_files)
        pkg = load_package(package_bytes, sha256_hex(package_bytes))
        result1 = run_seal(pkg, "dryrun")
        result2 = run_seal(pkg, "dryrun")
        r1, r2 = result1["report"], result2["report"]
        check("two runs counts/core hash equal",
              r1["canonical_counts_sha256"] == r2["canonical_counts_sha256"]
              and r1["core_sha256"] == r2["core_sha256"])
        check("two runs random quantities differ",
              len({r1["commitment"], r2["commitment"]}) == 2
              and r1["salt_sha256"] != r2["salt_sha256"]
              and r1["nonce_sha256"] != r2["nonce_sha256"]
              and r1["ciphertext_sha256"] != r2["ciphertext_sha256"]
              and r1["sealed_share_red_sha256"]
              != r2["sealed_share_red_sha256"])
        check("ciphertext blob length",
              r1["ciphertext_len"] == 12 + PADDING_TIER + 16)
        template = _b64d(pkg["core_template_b64"])
        core = parse_manifest(template, CORE_KEYS)
        shares = {}
        for role, private in (("red", red_priv), ("fatdog", dog_priv)):
            public = bytes.fromhex(pkg["recipients"][role]["pubkey_hex"])
            shares[role] = hpke_open(private, result1["sealed"][role],
                                     share_aad(role, public))
        check("shares are 32B", all(len(s) == 32 for s in shares.values()))
        expect_abort("cross-open red share with fatdog key fails",
                     lambda: hpke_open(
                         dog_priv, result1["sealed"]["red"],
                         share_aad("fatdog", bytes.fromhex(
                             pkg["recipients"]["fatdog"]["pubkey_hex"]))))
        key = bytes(a ^ b for a, b in zip(shares["red"], shares["fatdog"]))
        dec_counts, salt, nonce = decrypt_sealed(
            template, result1["ciphertext_blob"], key)
        check("decrypt counts/salt/commitment",
              dec_counts == result1["counts"]
              and commitment_value(core, dec_counts, salt)[0]
              == r1["commitment"] and nonce.hex()
              == parse_manifest(result1["seal_manifest"],
                                CORE_KEYS + SEAL_EXTRA_KEYS)["nonce"])
        blob = bytearray(result1["ciphertext_blob"])
        for name, mutate in (
                ("tamper nonce", lambda b: b.__setitem__(0, b[0] ^ 1)),
                ("tamper length area", lambda b: b.__setitem__(12, b[12] ^ 1)),
                ("tamper ciphertext body",
                 lambda b: b.__setitem__(100, b[100] ^ 1)),
                ("tamper tag", lambda b: b.__setitem__(-1, b[-1] ^ 1))):
            mutated = bytearray(blob)
            mutate(mutated)
            expect_abort(name, lambda m=bytes(mutated): decrypt_sealed(
                template, m, key))
        expect_abort("tamper truncate", lambda: decrypt_sealed(
            template, bytes(blob[:-1]), key))
        expect_abort("tamper extend", lambda: decrypt_sealed(
            template, bytes(blob) + b"\0", key))

        # sec.3-7 scan probes
        secrets = {"canary": CANARY.encode(), "salt": salt,
                   "share_red": shares["red"], "share_fatdog": shares["fatdog"],
                   "key": key, "counts": dec_counts}
        patterns = generate_patterns(secrets)
        segments = exclusion_segments(dec_counts)
        hits, excluded = scan_surfaces(
            {"log": b"clean log line\n"}, patterns, dec_counts, segments)
        check("scan clean surface", not hits)
        planted = salt.hex().encode()
        segmented = b"-".join(planted[i:i + 2]
                               for i in range(0, len(planted), 2))
        hits, _ = scan_surfaces({"log": b"x " + segmented + b" y"},
                                patterns, dec_counts, segments)
        check("scan segmented hex salt hits", bool(hits))
        hits, excluded = scan_surfaces(
            {"log": segments[0]}, patterns, dec_counts, segments)
        check("scan structural segment excluded only",
              not hits and bool(excluded))
        value_fragment = dec_counts[dec_counts.find(CANARY.encode()):
                                    dec_counts.find(CANARY.encode()) + 24]
        hits, _ = scan_surfaces({"log": value_fragment}, patterns,
                                dec_counts, segments)
        check("scan counts value fragment hits", bool(hits))

        # sec.3-8 negative probes (mutated packages must abort in prepare)
        import copy

        def mutated_pkg(mutator):
            clone = copy.deepcopy(pkg)
            mutator(clone)
            return clone

        def set_core(clone, **changes):
            pairs = [(k, changes.get(k, core[k])) for k in CORE_KEYS]
            clone["core_template_b64"] = base64.b64encode(
                manifest_bytes(pairs)).decode()

        expect_abort("probe fingerprint mismatch", lambda: prepare(
            mutated_pkg(lambda c: c["recipients"]["red"].update(
                pubkey_hex=x25519_public(os.urandom(32)).hex())), "dryrun"))
        expect_abort("probe package hash mismatch", lambda: load_package(
            package_bytes, "0" * 64))
        expect_abort("probe definitions mismatch", lambda: prepare(
            mutated_pkg(lambda c: set_core(
                c, definitions_hash="0" * 64)), "dryrun"))
        expect_abort("probe dryrun counter in formal mode",
                     lambda: prepare(pkg, "formal"))
        expect_abort("probe declaration id 0 in formal mode",
                     lambda: prepare(mutated_pkg(
                         lambda c: set_core(c, counter="someone")), "formal"))
        formal_pkg = mutated_pkg(lambda c: (
            set_core(c, counter="someone",
                     known_info_declaration_ids="3813"),
            c.update(allowed_counter="someone")))
        expect_abort("probe test fingerprint in formal mode",
                     lambda: prepare(formal_pkg, "formal"))
        expect_abort("probe formal counter in dryrun mode",
                     lambda: prepare(formal_pkg, "dryrun"))
        expect_abort("probe unknown counter fail-closed",
                     lambda: prepare(mutated_pkg(lambda c: (
                         set_core(c, counter="unknownperson",
                                  known_info_declaration_ids="3813"),
                         c.update(allowed_counter="someone"))), "formal"))
        expect_abort("probe template format tamper", lambda: prepare(
            mutated_pkg(lambda c: c.update(core_template_b64=base64.b64encode(
                _b64d(c["core_template_b64"]).replace(b"dryrun", b"dryruX")
            ).decode())), "dryrun"))
        bad_fixture = fixture_bytes(rows) + canonical_line(
            ["row", rows[7]["bucket"], rows[7]["reason"],
             rows[7]["instance_id"], rows[7]["mesh_guid"],
             rows[7]["mesh_path"], rows[7]["sibling_chain"],
             rows[7]["slot_index"]])
        expect_abort("probe duplicate row in fixture", lambda: prepare(
            mutated_pkg(lambda c: c.update(
                fixture_b64=base64.b64encode(bad_fixture).decode())),
            "dryrun"))
        # id3822 fixes 2/3/6 probes
        expect_abort("probe same recipient key aborts", lambda: prepare(
            mutated_pkg(lambda c: (
                c["recipients"].update(fatdog=dict(c["recipients"]["red"])),
                set_core(c, share_recipient_fatdog=core["share_recipient_red"]))),
            "dryrun"))
        expect_abort("probe dryrun supersedes aborts", lambda: prepare(
            mutated_pkg(lambda c: set_core(
                c, supersedes_commitment="a" * 64)), "dryrun"))
        expect_abort("probe missing package key aborts cleanly",
                     lambda: prepare(mutated_pkg(
                         lambda c: c.pop("fixture_b64")), "dryrun"))
        expect_abort("probe bad base64 aborts cleanly", lambda: prepare(
            mutated_pkg(lambda c: c.update(fixture_b64="!!!")), "dryrun"))
        expect_abort("probe bad recipient hex aborts cleanly",
                     lambda: prepare(mutated_pkg(lambda c: c["recipients"][
                         "red"].update(pubkey_hex="zz")), "dryrun"))
        atomic_out = os.path.join(tmp, "atomic-out")
        def _atomic_fail():
            write_outputs_atomic(atomic_out, {"ok.bin": b"x",
                                              "bad/name": b"y"})
        expect_abort("probe atomic out-dir failure aborts", _atomic_fail)
        check("atomic out-dir failure leaves no half output",
              not os.path.lexists(atomic_out)
              and not [n for n in os.listdir(tmp)
                       if n.startswith(".exempt-cap-out-")])
        secret_out = os.path.join(tmp, "share.bin")
        write_secret_exclusive(secret_out, b"s" * 32)
        check("open-share output mode 0600",
              (os.stat(secret_out).st_mode & 0o777) == 0o600)
        def _overwrite_secret():
            try:
                write_secret_exclusive(secret_out, b"t" * 32)
            except FileExistsError:
                raise Abort("secret output exists")
        expect_abort("probe secret output refuses overwrite",
                     _overwrite_secret)
        check("secret output unchanged after refused overwrite",
              open(secret_out, "rb").read() == b"s" * 32)
    return checks


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    sub.add_parser("selftest")
    p = sub.add_parser("make-fixture")
    p.add_argument("--out", required=True)
    p = sub.add_parser("assemble-package")
    p.add_argument("--params", required=True)
    p.add_argument("--out", required=True)
    p = sub.add_parser("run")
    p.add_argument("--mode", choices=["dryrun", "formal"], required=True)
    p.add_argument("--input-package", required=True)
    p.add_argument("--expected-package-sha256", required=True)
    p.add_argument("--out-dir", required=True)
    p = sub.add_parser("open-share")
    p.add_argument("--role", choices=["red", "fatdog"], required=True)
    p.add_argument("--private-key-file", required=True,
                   help="local file with 32-byte raw or 64-char hex key; "
                        "never printed")
    p.add_argument("--sealed-share", required=True)
    p.add_argument("--recipient-pubkey-hex", required=True)
    p.add_argument("--out", required=True,
                   help="where to write the opened share (local only)")
    p = sub.add_parser("keygen")
    p.add_argument("--private-key-out", required=True)
    args = parser.parse_args(argv)
    try:
        if args.command == "selftest":
            checks = selftest()
            for name, _ in checks:
                print("pass\t" + name)
            print("selftest\t%d/%d" % (len(checks), len(checks)))
        elif args.command == "make-fixture":
            data = fixture_bytes(synthetic_fixture_rows())
            with open(args.out, "wb") as fh:
                fh.write(data)
            print("fixture_bytes\t%d\nfixture_sha256\t%s"
                  % (len(data), sha256_hex(data)))
        elif args.command == "assemble-package":
            with open(args.params, "rb") as fh:
                params = json.loads(fh.read().decode())
            pkg, package_bytes, counts, segments = assemble_package(params)
            with open(args.out, "wb") as fh:
                fh.write(package_bytes)
            print("package_bytes\t%d\npackage_sha256\t%s"
                  % (len(package_bytes), sha256_hex(package_bytes)))
            print("counts_sha256\t%s" % sha256_hex(counts))
            print("exclusion_segments\t%d" % len(segments))
        elif args.command == "run":
            with open(args.input_package, "rb") as fh:
                package_bytes = fh.read()
            pkg = load_package(package_bytes, args.expected_package_sha256)
            result = run_seal(pkg, args.mode)
            outputs = {"seal-manifest.txt": result["seal_manifest"],
                       "ciphertext.bin": result["ciphertext_blob"],
                       "sealed-share-red.bin": result["sealed"]["red"],
                       "sealed-share-fatdog.bin": result["sealed"]["fatdog"],
                       "run-report.json": (json.dumps(
                           result["report"], ensure_ascii=False,
                           sort_keys=True, indent=1) + "\n").encode()}
            write_outputs_atomic(args.out_dir, outputs)
            sys.stdout.write(result["seal_manifest"].decode())
            print("pass")
        elif args.command == "open-share":
            with open(args.private_key_file, "rb") as fh:
                raw = fh.read().strip()
            try:
                private = bytes.fromhex(raw.decode()) if len(raw) == 64 else raw
            except Exception:
                raise Abort("private key malformed")
            if len(private) != 32:
                raise Abort("private key is not 32 bytes")
            with open(args.sealed_share, "rb") as fh:
                blob = fh.read()
            try:
                public = bytes.fromhex(args.recipient_pubkey_hex)
            except Exception:
                raise Abort("recipient pubkey malformed")
            share = hpke_open(private, blob, share_aad(args.role, public))
            write_secret_exclusive(args.out, share)
            print("share_opened\t%s\tsha256\t%s"
                  % (args.role, sha256_hex(share)))
        elif args.command == "keygen":
            private = os.urandom(32)
            public = x25519_public(private)
            write_secret_exclusive(args.private_key_out,
                                   private.hex().encode() + b"\n")
            print("pubkey_hex\t%s\nfingerprint\t%s"
                  % (public.hex(), sha256_hex(public)))
    except Abort as exc:
        print("abort\t" + str(exc), file=sys.stderr)
        return 3
    except Exception as exc:
        print("abort\tinput-or-io-error\t" + type(exc).__name__,
              file=sys.stderr)
        return 3
    return 0


if __name__ == "__main__":
    sys.exit(main())
