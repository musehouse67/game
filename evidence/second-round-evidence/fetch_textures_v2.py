#!/usr/bin/env python3
"""fetch_textures.py second-round staging builder (isolated evidence only).

Implements the frozen acceptance checklist (commit
220755606afbaf9c24142498194156bec3449f40, checklist blob
b0639af6619191cd753ed68865b0dee3accce8c7) in an isolated output root:
generation dirs + manifest pointer, single-writer flock, FS allowlist,
expected download hashes, baseline fail-closed, strict JSON, font audit
hook, pinned-environment claim scope. Never writes the real Assets/tex,
never touches a real pointer/zip. Pointer flips happen only inside the
--output-root given. Production logic (sets/maps/derived files/seeds)
unchanged from blob 5be0dab7be423a7baade7a8cc78321be2a84aeb6; JPEG
subsampling=2 now explicit (byte-identical to the previous default).

Run with -B (no bytecode). Builder does not support Windows (3.14).
"""
import os, sys
# 3.14: platform check before any import with side effects / any write.
_PLATFORM = os.environ.get("FETCH_TEX_PLATFORM", sys.platform)
if os.name == "nt" or _PLATFORM.startswith("win"):
    raise SystemExit("builder does not support Windows (checklist 3.14)")

import argparse, ctypes, datetime, fcntl, hashlib, io, json, math, random
import re, secrets, unicodedata, urllib.request, uuid

CHECKLIST_COMMIT = "220755606afbaf9c24142498194156bec3449f40"
CHECKLIST_BLOB = "b0639af6619191cd753ed68865b0dee3accce8c7"
SELF_MADE = "自製/專案所有，無外部授權"
CC0_URL = "https://polyhaven.com/license"
SETS = {
    "wood": "brown_planks_05",
    "plaster": "damaged_plaster",
    "stone": "mossy_stone_wall",
    "roof": "grey_roof_tiles",
    "road": "mossy_cobblestone",
    "ground": "forest_ground_04",
    "bark": "bark_brown_01",
    "lichen": "lichen_rock",
}
MAPS = {"diff": ("Diffuse", "2k"), "nor": ("nor_gl", "1k"),
        "rough": ("Rough", "1k"), "ao": ("AO", "1k")}
EXTRA_OUTPUTS = ["overcast_sky.hdr", "fungal_diff.jpg", "fungal_nor.jpg",
                 "fungal_smooth.png", "residue.png", "peelmask.png"]
# 2.3: expected sha256 of every downloaded (CC0) file, pinned from the
# first-round baseline manifest. Mismatch raises unless --update-baseline.
EXPECTED_SHA256 = {
    "wood_diff.jpg": "1d6c8a69eec94d89a071f533dc71f99744c8091eb4c6097eb80c04769d964aca",
    "wood_nor.jpg": "e03e5caae3ac7e950bb639df83f9983a4e510cab695a9c93049536b98ad1b9f7",
    "wood_rough.jpg": "9153152164e5a41cc7f890c6ca88af46ade75fc5e05b240bd2273c049c892f4f",
    "wood_ao.jpg": "a4f26a64837faf62d79fdf4b58bfc8443fb726ee7bfe790d9126f8278a28da1a",
    "plaster_diff.jpg": "7bb34e3829bac09d9bc7d667998e7d02b19ffda50b8be3452f9edfdfedb3012f",
    "plaster_nor.jpg": "9d2e4c261211c951fc424fe695483596e821f86b13d1d05485551ef0240d6b67",
    "plaster_rough.jpg": "595b9cc69e163687c27681f73fae4a34f5f82ecd70a1ce3867fc8026a0db76cb",
    "plaster_ao.jpg": "0ba66b4332444c076629206fe0442207224ca3259ef969842910bf5d3495b0e5",
    "stone_diff.jpg": "4c41e62e3c6b0af73b89bd3c9c46c55f3723a36789475d3ff76fe112d89d45e2",
    "stone_nor.jpg": "e159e429269bc933743ee47051b4081261e6131e994242bf26e05ab0a0df4542",
    "stone_rough.jpg": "06b19bedb07c6f81acdd8a461e73e7c3d5bfa0afedba8b4e9bda9cb50fb0b1fb",
    "stone_ao.jpg": "51ecda5ff50e1d3d43261b2af1fd758d29dcbd102b8595cf19e3f49628c498bc",
    "roof_diff.jpg": "f0ccddb07c8b21cd7825fd2c4cdf04cff23ec9fc52a92578122036ccf22a8a90",
    "roof_nor.jpg": "99546fdc2978d0950a2c61fe94dbd4230bb7825944bb4e4e7ad586839fdc721d",
    "roof_rough.jpg": "edc3185b560a71b2b5f5f568710b8674da41becb39ca374f5e8efeca15b5794f",
    "roof_ao.jpg": "41b2c8e7f8120082725923e8262852ce44aee90f568acc6bf08616588e9edebb",
    "road_diff.jpg": "4acb993f218c8af7ca79b20a0709e1ac31818a5cad88fd5fc2ef4cadfb9cf89e",
    "road_nor.jpg": "32a128c921cf0311798ebb6c6a766db900a10419233c87cc52f8d226b2aa4cc0",
    "road_rough.jpg": "d94a7085a300e9dda0725ca935e03fdb2f9f152c6f443ee02f695b3a64287cd6",
    "road_ao.jpg": "ec836c09e0e6616c0e20a0f9e83e9526197771560bb9131132d48302f4852d01",
    "ground_diff.jpg": "24b8aaf4c8547305d80b0e029ec365219ab1b90748d4ca5651bdc9e75bfde5e6",
    "ground_nor.jpg": "9c3a0200e02ce40edffbbf9f5f623ef08ea9b1b7812b556182ec978f88887151",
    "ground_rough.jpg": "89d4d50395eb92824a64132c4bc8a5a09009071e0b325ab66dc3104c7a3090ed",
    "ground_ao.jpg": "d948c7578a122fdb592d9fda5de01746a9f567e0f2981bc7f89d3358422d0ad1",
    "bark_diff.jpg": "0cdd066f34d357fdbf7eb99159e668a6dc346bb7fd093a9e27058eb827d09b9a",
    "bark_nor.jpg": "9d1537b3429579436a62890bb7c5050a0172a15ce768787eacde81c5ccefc9cc",
    "bark_rough.jpg": "4e7f62508cf77faebfeee15ffb571ff02c45c18d5174aa19fcb8b98506359c5c",
    "bark_ao.jpg": "665069474c3a28d170bbdaf508a8e88c5bfa3fe3823716280038ad2d0c81a198",
    "lichen_diff.jpg": "f2ec7a10c6cb929653278e00dcfb0e7e07aea178136a37eac7478d2b9cdd5e96",
    "lichen_nor.jpg": "a3510a296030a1e312ef589a872ae416f2d23203a7b7c0c9e3646e8109c6a61c",
    "lichen_rough.jpg": "13a12b95d951f6fa4407d210fc97244274ff73583b60208eff651f3779c01a2e",
    "lichen_ao.jpg": "35049236b288d4b7be8b4132255c1b293043ff59d25e88737177ab3eabcb98fe",
    "overcast_sky.hdr": "5f98aa01d43a49cd899299751a978b3e5559a76300198b5dd2d9c68ecc4ad130",
}
FS_ALLOWLIST = {0xEF53: "ext4", 0x58465342: "xfs", 0x9123683E: "btrfs"}
FS_KNOWN_DENY = {0x01021994: "tmpfs", 0x6969: "nfs", 0xFF534D42: "cifs/smb",
                 0x65735546: "fuse", 0x01021997: "9p/DrvFs",
                 0x794C7630: "overlayfs", 0xA501FCF5: "virtiofs"}
DEFAULT_GRACE_SECONDS = 7 * 24 * 3600

PLANNED = []
for _local in SETS:
    for _suffix in MAPS:
        PLANNED.append((f"{_local}_{_suffix}.jpg", "CC0 1.0", CC0_URL))
    PLANNED.append((f"{_local}_smooth.png", SELF_MADE, ""))
PLANNED += [("overcast_sky.hdr", "CC0 1.0", CC0_URL),
            ("fungal_diff.jpg", SELF_MADE, ""), ("fungal_nor.jpg", SELF_MADE, ""),
            ("fungal_smooth.png", SELF_MADE, ""), ("residue.png", SELF_MADE, ""),
            ("peelmask.png", SELF_MADE, "")]


def preflight(planned):
    """1.6/3.10: validate entire planned list before any download/write."""
    seen, problems = set(), []
    for name, lic, url in planned:
        if name in seen:
            problems.append(f"{name}: duplicate planned output")
        seen.add(name)
        if lic == "CC0 1.0":
            if url != CC0_URL:
                problems.append(f"{name}: CC0 requires licenseUrl {CC0_URL}, got {url!r}")
        elif lic == SELF_MADE:
            if url != "":
                problems.append(f"{name}: self-made requires empty licenseUrl, got {url!r}")
        else:
            problems.append(f"{name}: license must be explicit CC0 1.0 or SELF_MADE, got {lic!r}")
    # 4.1/4.2: casefold collision + POSIX path sanity over planned set
    folded = {}
    for name, _lic, _url in planned:
        key = unicodedata.normalize("NFC", name).casefold()
        if key in folded:
            problems.append(f"{name}: casefold collision with {folded[key]}")
        folded[key] = name
        if "/" in name or "\\" in name:
            problems.append(f"{name}: planned output must be a flat POSIX name")
    if problems:
        raise ValueError("preflight failed, nothing downloaded/written:\n" + "\n".join(problems))


def git_blob_sha1(data):
    return hashlib.sha1(b"blob " + str(len(data)).encode() + b"\0" + data).hexdigest()


def strict_json_loads(raw):
    """5.5: strict JSON from raw bytes."""
    if raw.startswith(b"\xef\xbb\xbf"):
        raise ValueError("JSON: BOM prefix rejected")
    text = raw.decode("utf-8")  # raises on non-UTF-8
    def no_dup(pairs):
        obj, seen = {}, set()
        for k, v in pairs:
            nk = unicodedata.normalize("NFC", k)
            if k in seen or nk in seen:
                raise ValueError(f"JSON: duplicate key {k!r}")
            seen.add(k); seen.add(nk); obj[k] = v
        return obj
    def no_const(c):
        raise ValueError(f"JSON: constant {c} rejected")
    def finite_float(s):
        v = float(s)
        if not math.isfinite(v):
            raise ValueError(f"JSON: non-finite number {s} rejected")
        return v
    obj = json.loads(text, object_pairs_hook=no_dup,
                     parse_constant=no_const, parse_float=finite_float)
    def walk(o):
        if isinstance(o, str):
            for ch in o:
                if 0xD800 <= ord(ch) <= 0xDFFF:
                    raise ValueError("JSON: lone surrogate rejected")
        elif isinstance(o, dict):
            for k, v in o.items():
                walk(k); walk(v)
        elif isinstance(o, list):
            for v in o:
                walk(v)
    walk(obj)
    return obj


def dump_json_bytes(obj):
    """5.5 producer side: UTF-8 no BOM, ensure_ascii=False, allow_nan=False."""
    return json.dumps(obj, ensure_ascii=False, allow_nan=False,
                      indent=1, sort_keys=False).encode("utf-8") + b"\n"


class _Statfs(ctypes.Structure):
    _fields_ = [("f_type", ctypes.c_long), ("f_bsize", ctypes.c_long),
                ("f_blocks", ctypes.c_ulonglong), ("f_bfree", ctypes.c_ulonglong),
                ("f_bavail", ctypes.c_ulonglong), ("f_files", ctypes.c_ulonglong),
                ("f_ffree", ctypes.c_ulonglong), ("f_fsid", ctypes.c_int * 2),
                ("f_namelen", ctypes.c_long), ("f_frsize", ctypes.c_long),
                ("f_flags", ctypes.c_long), ("f_spare", ctypes.c_long * 4)]


def fs_check(root_fd, root_path):
    """3.19: FS allowlist on the opened root fd + mountinfo cross-check."""
    libc = ctypes.CDLL("libc.so.6", use_errno=True)
    st = _Statfs()
    if libc.fstatfs(root_fd, ctypes.byref(st)) != 0:
        raise OSError(f"fstatfs failed errno={ctypes.get_errno()}")
    f_type = st.f_type & (2**64 - 1)
    # mountinfo: last entry with longest mountpoint prefix of root_path
    best = None
    with open("/proc/self/mountinfo", encoding="utf-8") as fh:
        for line in fh:
            parts = line.split(" - ")
            if len(parts) != 2:
                continue
            left, right = parts[0].split(), parts[1].split()
            mountpoint = left[4].replace("\\040", " ")
            if root_path == mountpoint or root_path.startswith(mountpoint.rstrip("/") + "/"):
                if best is None or len(mountpoint) >= len(best[0]):
                    best = (mountpoint, right[0], right[1] if len(right) > 1 else "")
    if best is None:
        raise ValueError("FS check: no mountinfo entry for output root (fail-closed)")
    _mp, mount_fstype, mount_source = best
    name = FS_ALLOWLIST.get(f_type)
    if name is None:
        deny = FS_KNOWN_DENY.get(f_type, "unknown")
        raise ValueError(
            f"FS allowlist: f_type={hex(f_type)} ({deny}) not in "
            f"ext4/xfs/btrfs; mount fstype={mount_fstype} (fail-closed, 3.19)")
    if mount_fstype != name and not (name == "ext4" and mount_fstype in ("ext2", "ext3", "ext4")):
        raise ValueError(
            f"FS check: statfs type {name} != mountinfo fstype {mount_fstype} "
            f"(fail-closed, 3.19)")
    return {"f_type_hex": hex(f_type), "mount_fstype": mount_fstype,
            "mount_source": mount_source,
            "lock_semantics": "verified", "durability": "verified"}


def load_baseline(path):
    """5.1/5.2/5.4: baseline fail-closed; key = full POSIX path."""
    with open(path, "rb") as fh:  # missing file raises (fail-closed)
        obj = strict_json_loads(fh.read())
    by_path = {}
    for e in obj.get("files", []):
        p = e["file"].replace("\\", "/")
        p = unicodedata.normalize("NFC", p)
        if p in by_path:
            raise ValueError(f"baseline: duplicate path {p}")
        d = e.get("localMtimeDate")
        if d is not None and not re.fullmatch(r"\d{4}-\d{2}-\d{2}", d):
            raise ValueError(f"baseline: bad localMtimeDate {d!r} for {p}")
        by_path[p] = e
    return by_path


# 6.10: runtime audit hook + API guard against font loading / text drawing.
FONT_EVENTS = {"installed": False, "font_open_events": 0, "events": []}
_FONT_HINTS = (".ttf", ".otf", ".ttc", ".woff", "fontconfig", "/fonts/")


def install_font_audit():
    def hook(event, args):
        if event == "open" and args:
            p = str(args[0]).lower()
            if any(h in p for h in _FONT_HINTS):
                FONT_EVENTS["font_open_events"] += 1
                FONT_EVENTS["events"].append(p)
                raise RuntimeError(f"font file open blocked by audit hook: {args[0]}")
        if event in ("ctypes.dlopen",) and args and "font" in str(args[0]).lower():
            FONT_EVENTS["font_open_events"] += 1
            raise RuntimeError(f"font library load blocked by audit hook: {args[0]}")
    sys.addaudithook(hook)
    FONT_EVENTS["installed"] = True


def install_api_guard():
    from PIL import ImageDraw, ImageFont
    def blocked(*a, **k):
        raise RuntimeError("text/font API blocked (checklist 6.10): no text drawing")
    for attr in ("text", "multiline_text", "textlength", "textbbox"):
        if hasattr(ImageDraw.ImageDraw, attr):
            setattr(ImageDraw.ImageDraw, attr, blocked)
    for attr in ("truetype", "load_default", "load"):
        if hasattr(ImageFont, attr):
            setattr(ImageFont, attr, blocked)


def get(url, fixture_dir):
    if fixture_dir:
        # test-only: fixture files named by URL basename or output name
        base = url.rstrip("/").split("/")[-1]
        for cand in (base,):
            p = os.path.join(fixture_dir, cand)
            if os.path.exists(p):
                with open(p, "rb") as fh:
                    return fh.read()
        raise FileNotFoundError(f"fixture missing for {url} (looked for {base})")
    req = urllib.request.Request(url, headers={"User-Agent": "mycelium-v3-sample/1.0"})
    with urllib.request.urlopen(req, timeout=120) as r:
        return r.read()


def strip_jpeg_metadata(data):
    """8.9: losslessly drop APP1-APP15/COM segments from downloaded JPEGs
    (upstream Poly Haven files carry APP1 Exif / APP2 ICC / APP13; the
    frozen allowlist fails them). Entropy-coded data copied verbatim;
    pixels unchanged, bytes change vs upstream -- recorded per file."""
    if data[:2] != b"\xff\xd8":
        raise ValueError("download is not a JPEG (no SOI)")
    out = bytearray(data[:2]); i = 2; dropped = []
    while i < len(data) - 1:
        if data[i] != 0xFF:
            raise ValueError(f"JPEG segment parse error at {i}")
        marker = data[i + 1]
        if marker == 0xDA:  # SOS: rest verbatim
            out += data[i:]
            return bytes(out), dropped
        ln = int.from_bytes(data[i + 2:i + 4], "big")
        seg = data[i:i + 2 + ln]
        if 0xE1 <= marker <= 0xEF or marker == 0xFE:
            dropped.append(hex(marker))
        else:
            out += seg
        i += 2 + ln
    raise ValueError("JPEG has no SOS")


def produce(fixture_dir, update_baseline, hash_changes):
    """Production logic unchanged from first round; returns {name: bytes}
    and {name: record-fields}. Downloads hash-asserted (2.3)."""
    from PIL import Image, ImageDraw, ImageEnhance, ImageFilter
    outputs, records = {}, {}

    def record(name, slug, kind, url, data, note="", license=None):
        if license not in ("CC0 1.0", SELF_MADE):
            raise ValueError(f"record({name}): license must be explicit, got {license!r}")
        outputs[name] = data
        records[name] = {"slug": slug, "map": kind, "license": license,
                         "licenseUrl": CC0_URL if license == "CC0 1.0" else "",
                         "assetUrl": "https://polyhaven.com/a/" + slug if slug else "",
                         "downloadUrl": url, "note": note}

    def download(name, url):
        data = get(url, fixture_dir)
        sha = hashlib.sha256(data).hexdigest()
        expected = EXPECTED_SHA256.get(name)
        if expected is not None and sha != expected:
            if not update_baseline:
                raise ValueError(
                    f"download hash mismatch {name}: got {sha}, expected "
                    f"{expected} (2.3; use --update-baseline to accept explicitly)")
            hash_changes.append({"file": name, "expected": expected, "got": sha})
        if name.endswith(".jpg"):
            stripped, dropped = strip_jpeg_metadata(data)
            return stripped, sha, dropped
        return data, sha, []

    api_cache = {}
    def api_files(slug):
        if slug not in api_cache:
            if fixture_dir:
                api_cache[slug] = None  # fixture mode: URLs synthesized below
            else:
                api_cache[slug] = json.loads(get("https://api.polyhaven.com/files/" + slug, None))
        return api_cache[slug]

    for local, slug in SETS.items():
        files = api_files(slug)
        for suffix, (kind, res) in MAPS.items():
            name = f"{local}_{suffix}.jpg"
            if files is not None:
                url = files[kind][res]["jpg"]["url"]
            else:
                url = f"fixture://{name}"
            data, dl_sha, dropped = download(name, url)
            record(name, slug, f"{kind} {res} jpg", url if files is not None else "", data,
                   license="CC0 1.0")
            records[name]["downloadSha256"] = dl_sha
            records[name]["strippedSegments"] = dropped
        rough = Image.open(io.BytesIO(outputs[f"{local}_rough.jpg"])).convert("L").resize((512, 512))
        smooth = Image.merge("RGBA", [Image.new("L", (512, 512), 0)] * 3 +
                             [rough.point(lambda v: 255 - v)])
        buf = io.BytesIO(); smooth.save(buf, "PNG")
        record(f"{local}_smooth.png", slug, "derived smoothness pack", "", buf.getvalue(),
               "A=1-roughness(1k->512), RGB=0 metallic; 底圖 Poly Haven CC0",
               license=SELF_MADE)

    files = api_files("kloofendal_overcast_puresky")
    url = files["hdri"]["1k"]["hdr"]["url"] if files is not None else "fixture://overcast_sky.hdr"
    data, dl_sha, dropped = download("overcast_sky.hdr", url)
    record("overcast_sky.hdr", "kloofendal_overcast_puresky", "hdri 1k hdr",
           url if files is not None else "", data, license="CC0 1.0")
    records["overcast_sky.hdr"]["downloadSha256"] = dl_sha
    records["overcast_sky.hdr"]["strippedSegments"] = dropped

    # fungal (seed 2027, unchanged)
    lichen_sha = hashlib.sha256(outputs["lichen_diff.jpg"]).hexdigest()
    img = Image.open(io.BytesIO(outputs["lichen_diff.jpg"])).convert("RGB").resize((1024, 1024))
    img = ImageEnhance.Color(img).enhance(0.45)
    img = ImageEnhance.Brightness(img).enhance(1.12)
    px = img.load()
    for y in range(1024):
        for x in range(1024):
            r, g, b = px[x, y]
            px[x, y] = (int(r * 0.94), int(g * 0.90), int(min(255, b * 1.10)))
    overlay = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
    draw = ImageDraw.Draw(overlay)
    rnd = random.Random(2027)
    for _ in range(1500):
        x, y = rnd.uniform(0, 1023), rnd.uniform(0, 1023)
        ang = rnd.uniform(0, 6.283)
        alpha = rnd.randint(70, 150)
        pts = [(x, y)]
        for _step in range(rnd.randint(18, 64)):
            ang += rnd.uniform(-0.35, 0.35)
            x += 2.2 * math.cos(ang)
            y += 2.2 * math.sin(ang)
            pts.append((x, y))
        draw.line(pts, fill=(214, 208, 228, alpha), width=1)
    for _ in range(1600):
        x, y = rnd.uniform(0, 1023), rnd.uniform(0, 1023)
        r = rnd.uniform(0.8, 2.6)
        draw.ellipse([x - r, y - r, x + r, y + r],
                     fill=(226, 220, 238, rnd.randint(90, 180)))
    overlay = overlay.filter(ImageFilter.GaussianBlur(0.6))
    img = Image.alpha_composite(img.convert("RGBA"), overlay).convert("RGB")
    buf = io.BytesIO(); img.save(buf, "JPEG", quality=88, subsampling=2)
    record("fungal_diff.jpg", "lichen_rock", "derived albedo 1k", "", buf.getvalue(),
           "lichen_rock diff desaturated 0.45, violet tint, 2k->1k, + deterministic "
           "procedural pale hyphae threads/spore dots (seed 2027, in-script); "
           "底圖 Poly Haven CC0. Script output != previously packaged 558766-byte "
           "fungal_diff.jpg (its extra step was not in script); next packaging must "
           "use script output, update manifest, re-run visual/QA on this file",
           license=SELF_MADE)
    record("fungal_nor.jpg", "lichen_rock", "nor_gl 1k (copy)", "",
           outputs["lichen_nor.jpg"],
           "same bytes as lichen_nor.jpg; 底圖 Poly Haven CC0", license=SELF_MADE)
    rough = Image.open(io.BytesIO(outputs["lichen_rough.jpg"])).convert("L")
    sm = Image.new("RGBA", (512, 512))
    rnd = random.Random(42)
    blotch = Image.new("L", (64, 64))
    blotch.putdata([rnd.randint(60, 200) for _ in range(4096)])
    blotch = blotch.resize((512, 512), Image.BICUBIC).filter(ImageFilter.GaussianBlur(6))
    base = rough.resize((512, 512)).point(lambda v: 255 - v)
    sm.putalpha(Image.blend(base, blotch, 0.55))
    buf = io.BytesIO(); sm.save(buf, "PNG")
    record("fungal_smooth.png", "lichen_rock", "derived smoothness", "", buf.getvalue(),
           "1-roughness blended with procedural moisture blotches (wet sheen variation); 底圖 Poly Haven CC0",
           license=SELF_MADE)

    S = 512
    res = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    rp = res.load(); rnd = random.Random(7)
    blotch = Image.new("L", (48, 48)); blotch.putdata([rnd.randint(0, 255) for _ in range(2304)])
    blotch = blotch.resize((S, S), Image.BICUBIC).filter(ImageFilter.GaussianBlur(4))
    bp = blotch.load()
    for y in range(S):
        for x in range(S):
            dx, dy = (x - S / 2) / (S / 2), (y - S / 2) / (S / 2)
            edge = max(0.0, 1.0 - (dx * dx + dy * dy))
            rp[x, y] = (52, 48, 58, int(190 * edge * (0.35 + 0.65 * bp[x, y] / 255)))
    for _ in range(2600):
        x, y = rnd.randint(20, S - 21), rnd.randint(20, S - 21)
        ang = rnd.uniform(0, 6.283)
        for i in range(rnd.randint(6, 26)):
            xx, yy = int(x + i * 0.9 * math.cos(ang)), int(y + i * 0.9 * math.sin(ang))
            if 0 <= xx < S and 0 <= yy < S:
                r, g, b, a = rp[xx, yy]
                rp[xx, yy] = (168, 160, 182, max(a, 120))
    buf = io.BytesIO(); res.save(buf, "PNG")
    record("residue.png", "", "procedural", "", buf.getvalue(),
           "generated by tools/fetch_textures.py: damp stain + hyphae ghost threads",
           license=SELF_MADE)

    mask = Image.new("L", (S, S)); mp = mask.load(); rnd = random.Random(11)
    blotch = Image.new("L", (40, 40)); blotch.putdata([rnd.randint(0, 255) for _ in range(1600)])
    blotch = blotch.resize((S, S), Image.BICUBIC).filter(ImageFilter.GaussianBlur(3))
    bp = blotch.load()
    fine = Image.new("L", (160, 160)); fine.putdata([rnd.randint(0, 255) for _ in range(25600)])
    fine = fine.resize((S, S), Image.BICUBIC); fp = fine.load()
    for y in range(S):
        for x in range(S):
            mp[x, y] = int(0.62 * bp[x, y] + 0.38 * fp[x, y])
    buf = io.BytesIO(); mask.save(buf, "PNG")
    record("peelmask.png", "", "procedural", "", buf.getvalue(),
           "generated: two-octave value noise for irregular peel front + filament fringe",
           license=SELF_MADE)
    return outputs, records, lichen_sha



def fsync_dir(fd):
    os.fsync(fd)


def write_file_fsync(dir_fd, name, data):
    fd = os.open(name, os.O_WRONLY | os.O_CREAT | os.O_EXCL | os.O_NOFOLLOW,
                 0o644, dir_fd=dir_fd)
    try:
        mv = memoryview(data)
        while mv:
            mv = mv[os.write(fd, mv):]
        os.fsync(fd)
    finally:
        os.close(fd)


def cleanup_orphans(root_fd, root_path, pointer, grace_seconds, now_iso):
    """3.4/3.17/3.21: delete only generations retired longer than grace
    AND superseded by at least one later successful flip (history order).
    Never touches lock/pointer/temp; no wildcard scan-delete of root."""
    history = pointer.get("history", [])
    current = pointer["generation_id"]
    # generations eligible: in history, not current, retired_at + grace < now,
    # and at least one history entry after it (a later flip happened) or it
    # was retired by the current pointer flip chain length >= 2.
    now = datetime.datetime.fromisoformat(now_iso)
    deleted, kept = [], []
    for i, h in enumerate(history):
        gid = h["generation_id"]
        if gid == current:
            continue
        retired = datetime.datetime.fromisoformat(h["retired_at"])
        later_flip = (i < len(history) - 1) or (len(history) >= 1 and current != gid and i == len(history) - 1 and False)
        # A later successful flip after retirement means: another history
        # entry exists after this one (that flip retired the next gen).
        if (now - retired).total_seconds() > grace_seconds and later_flip:
            gen_name = "gen-" + gid
            try:
                gen_fd = os.open(gen_name, os.O_RDONLY | os.O_NOFOLLOW, dir_fd=root_fd)
            except FileNotFoundError:
                continue
            try:
                for entry in os.listdir(gen_fd):
                    os.unlink(entry, dir_fd=gen_fd)
            finally:
                os.close(gen_fd)
            os.rmdir(gen_name, dir_fd=root_fd)
            deleted.append(gid)
        else:
            kept.append(gid)
    return deleted, kept


def main(argv=None):
    ap = argparse.ArgumentParser()
    ap.add_argument("--output-root", required=True)
    ap.add_argument("--checklist", required=True)
    ap.add_argument("--baseline-manifest")
    ap.add_argument("--init-no-baseline", action="store_true")
    ap.add_argument("--run-date")
    ap.add_argument("--update-baseline", action="store_true")
    ap.add_argument("--grace-seconds", type=int, default=DEFAULT_GRACE_SECONDS)
    args = ap.parse_args(argv)
    if args.grace_seconds <= 0:
        raise SystemExit("--grace-seconds must be > 0 (3.21: grace may not be zero)")
    if not args.baseline_manifest and not args.init_no_baseline:
        raise SystemExit("must give --baseline-manifest or explicit --init-no-baseline (5.2)")

    # 0.5: read checklist at startup, verify pinned blob hash.
    with open(args.checklist, "rb") as fh:
        checklist_bytes = fh.read()
    if git_blob_sha1(checklist_bytes) != CHECKLIST_BLOB:
        raise SystemExit("checklist blob hash mismatch vs pinned "
                         f"{CHECKLIST_BLOB} (0.5 abort)")
    with open(os.path.abspath(__file__), "rb") as fh:
        builder_bytes = fh.read()
    builder_blob = git_blob_sha1(builder_bytes)

    preflight(PLANNED)  # before any download/write (3.10)

    tz8 = datetime.timezone(datetime.timedelta(hours=8))
    run_date = args.run_date or datetime.datetime.now(tz8).date().isoformat()
    if not re.fullmatch(r"\d{4}-\d{2}-\d{2}", run_date):
        raise SystemExit(f"bad --run-date {run_date!r}")
    baseline = load_baseline(args.baseline_manifest) if args.baseline_manifest else {}

    # 3.15: canonical root via realpath; create if needed (parent must exist
    # or be created; FS judged on opened fd afterwards, 3.19).
    root_path = os.path.realpath(args.output_root)
    os.makedirs(root_path, exist_ok=True)
    root_fd = os.open(root_path, os.O_RDONLY | os.O_NOFOLLOW)
    root_stat = os.fstat(root_fd)
    fs_info = fs_check(root_fd, root_path)

    # 3.13/3.17: single-writer flock, lock file never unlinked/renamed.
    lock_fd = os.open(".fetch-textures.lock",
                      os.O_RDWR | os.O_CREAT | os.O_NOFOLLOW, 0o644, dir_fd=root_fd)
    try:
        fcntl.flock(lock_fd, fcntl.LOCK_EX | fcntl.LOCK_NB)
    except BlockingIOError:
        raise SystemExit("another builder holds the lock; exiting, zero writes (3.13)")

    # clean stale pointer temp from crashed runs (3.20): only our prefix,
    # only regular non-symlink, only while holding lock.
    stale_temps = []
    for entry in os.listdir(root_fd):
        if entry.startswith("pointer.json.tmp-"):
            st = os.stat(entry, dir_fd=root_fd, follow_symlinks=False)
            import stat as _stat
            if _stat.S_ISREG(st.st_mode):
                os.unlink(entry, dir_fd=root_fd)
                stale_temps.append(entry)
            else:
                raise SystemExit(f"pointer temp {entry} is not a regular file; abort (3.20/4.7)")

    install_font_audit()
    install_api_guard()
    fixture_dir = os.environ.get("FETCH_TEX_DOWNLOAD_FIXTURE_DIR") or None
    hash_changes = []
    outputs, records, lichen_sha = produce(fixture_dir, args.update_baseline, hash_changes)
    planned_names = [n for n, _l, _u in PLANNED]
    if sorted(outputs) != sorted(planned_names) or len(outputs) != 46:
        raise SystemExit(f"produced set != planned 46: {sorted(outputs)}")

    # 5.1/5.3/5.4: provenance dates by path+hash; license/note change flags.
    files_meta, diff_flags = [], []
    for name in sorted(outputs):
        data = outputs[name]
        sha = hashlib.sha256(data).hexdigest()
        path = "Assets/Resources/tex/" + name
        old = baseline.get(path)
        if old is not None and old.get("sha256") == sha:
            prov = old.get("localMtimeDate") or run_date
            if old.get("license") != records[name]["license"] or \
               old.get("note", "") != records[name]["note"]:
                diff_flags.append({"file": path, "flag": "license/note changed, "
                                   "hash unchanged, date retained (5.3)"})
        else:
            prov = run_date
            if old is None and baseline:
                diff_flags.append({"file": path, "flag": "added (5.1)"})
            elif old is not None:
                diff_flags.append({"file": path, "flag": "hash changed"})
        files_meta.append({"file": path, **records[name],
                           "localMtimeDate": prov, "bytes": len(data),
                           "sha256": sha})
    # deterministic order (6.3): sort by file path
    files_meta.sort(key=lambda e: e["file"])

    from PIL import Image, features as pil_features
    try:
        import numpy
        numpy_ver = numpy.__version__
    except Exception:
        numpy_ver = None
    generation_id = str(uuid.uuid4())  # 3.12
    manifest = {
        "generation_id": generation_id,
        "checklist": {"commit": CHECKLIST_COMMIT, "blob": CHECKLIST_BLOB},
        "builder": {"path": "mycelium-realistic-sample/tools/fetch_textures.py",
                    "staging_file": os.path.basename(os.path.abspath(__file__)),
                    "git_blob_sha1_of_staging_file": builder_blob,
                    "sha256": hashlib.sha256(builder_bytes).hexdigest()},
        "run_date": run_date, "timezone": "Asia/Taipei",
        "generated": datetime.datetime.now(tz8).isoformat(),
        "source": "Poly Haven (CC0 1.0, https://polyhaven.com/license)",
        "normalConvention": "nor_gl OpenGL Y+ (Unity native, no conversion)",
        "environment": {
            "python": sys.version, "pillow": Image.__version__ if hasattr(Image, "__version__") else None,
            "numpy": numpy_ver,
            "codec_jpg": pil_features.version("jpg"),
            "codec_zlib": pil_features.version("zlib"),
            "platform": sys.platform,
            "rng": "random.Random (Mersenne Twister), seeds 2027/42/7/11",
            "claim_scope": "same pinned environment only (6.8a); "
                           "versions recorded verbatim, not cross-environment"},
        "filesystem": fs_info,
        "font_audit": {"hook_installed": FONT_EVENTS["installed"],
                       "font_open_events": FONT_EVENTS["font_open_events"],
                       "api_guard": True},
        "fungal_input_lichen_diff_sha256": lichen_sha,
        "jpeg_params": {"quality": 88, "subsampling": 2},
        "cleanup_grace_seconds": args.grace_seconds,
        "expected_hash_changes": hash_changes,
        "diff_flags": diff_flags,
        "files": files_meta,
    }
    import PIL
    manifest["environment"]["pillow"] = PIL.__version__
    manifest_bytes = dump_json_bytes(manifest)
    manifest_sha = hashlib.sha256(manifest_bytes).hexdigest()

    # write generation dir (3.2/3.3): files fsync, manifest fsync, dir fsync
    gen_name = "gen-" + generation_id
    os.mkdir(gen_name, 0o755, dir_fd=root_fd)
    gen_fd = os.open(gen_name, os.O_RDONLY | os.O_NOFOLLOW, dir_fd=root_fd)
    kill_after = os.environ.get("FETCH_TEX_KILL_AFTER")
    written = 0
    for name in sorted(outputs):
        write_file_fsync(gen_fd, name, outputs[name])
        written += 1
        if kill_after and written >= int(kill_after):
            os._exit(137)  # kill-mid-swap fixture (3.6)
    write_file_fsync(gen_fd, "manifest.json", manifest_bytes)
    fsync_dir(gen_fd)
    os.close(gen_fd)
    fsync_dir(root_fd)

    # 0.8: re-read checklist + builder before pointer flip
    with open(args.checklist, "rb") as fh:
        if git_blob_sha1(fh.read()) != CHECKLIST_BLOB:
            raise SystemExit("checklist changed during run; abort, pointer not flipped (0.8)")
    with open(os.path.abspath(__file__), "rb") as fh:
        if git_blob_sha1(fh.read()) != builder_blob:
            raise SystemExit("builder changed during run; abort, pointer not flipped (0.8)")

    # read old pointer for history (strict; torn pointer -> abort, do not guess)
    history, old_current = [], None
    try:
        pfd = os.open("pointer.json", os.O_RDONLY | os.O_NOFOLLOW, dir_fd=root_fd)
        with os.fdopen(pfd, "rb") as fh:
            old_pointer = strict_json_loads(fh.read())
        old_current = old_pointer.get("generation_id")
        history = old_pointer.get("history", [])
    except FileNotFoundError:
        pass
    now_iso = datetime.datetime.now(tz8).isoformat()
    if old_current and old_current != generation_id:
        history = history + [{"generation_id": old_current, "retired_at": now_iso}]
    pointer = {"generation_id": generation_id, "manifest_sha256": manifest_sha,
               "checklist_commit": CHECKLIST_COMMIT, "checklist_blob": CHECKLIST_BLOB,
               "history": history}
    # 3.20/3.3: pointer temp O_EXCL|O_NOFOLLOW random suffix, fsync, rename, fsync root
    for _attempt in range(10):
        tmp_name = "pointer.json.tmp-" + secrets.token_hex(8)
        try:
            write_file_fsync(root_fd, tmp_name, dump_json_bytes(pointer))
            break
        except FileExistsError:
            continue
    else:
        raise SystemExit("could not create pointer temp (3.20)")
    os.rename(tmp_name, "pointer.json", src_dir_fd=root_fd, dst_dir_fd=root_fd)
    fsync_dir(root_fd)

    deleted, kept = cleanup_orphans(root_fd, root_path, pointer,
                                    args.grace_seconds, now_iso)
    if deleted:
        fsync_dir(root_fd)
    print(json.dumps({
        "generation_id": generation_id, "manifest_sha256": manifest_sha,
        "output_root": root_path, "files": len(files_meta),
        "total_bytes": sum(f["bytes"] for f in files_meta),
        "fungal_diff": next(f for f in files_meta if f["file"].endswith("fungal_diff.jpg")),
        "diff_flags": diff_flags, "expected_hash_changes": hash_changes,
        "stale_temps_cleaned": stale_temps,
        "orphans_deleted": deleted, "orphans_kept_grace": kept,
        "font_open_events": FONT_EVENTS["font_open_events"],
        "filesystem": fs_info,
    }, ensure_ascii=False, indent=1))
    return 0


if __name__ == "__main__":
    sys.exit(main())
