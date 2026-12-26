#!/usr/bin/env python3
"""Fetch CC0 PBR sets from Poly Haven, record manifest, derive Unity packs.
Normal convention: Poly Haven nor_gl = OpenGL Y+ = Unity tangent-space. No flip.
Smoothness pack: RGB=0 (metallic 0), A = 1 - roughness (512px, from 1k rough).
Fungal layer albedo/normal derived from lichen_rock (tint/desat + deterministic
procedural pale hyphae threads/spore dots, seed 2027), documented.
Residue + peel mask are procedural (this script), documented as such.

localMtimeDate semantics (provenance date, settled 2026-12-27, roundtable
id1688-1695): if a file's sha256 matches the previous manifest, its old
localMtimeDate is kept (previous manifest without that field -> the
pre-existing local file's mtime date, captured before any overwrite); only
new or hash-changed files get the run date. PREREQUISITE: a rerun must carry
the existing evidence-v3/asset-manifest.json as the old baseline (this script
reads it at startup); rerunning in an empty directory has no baseline, so
every date churns to the run date -- that is expected, not a bug.

Fail-closed: the full planned output list is preflight-validated (license /
licenseUrl pairing) before any download or file write, record() exact-matches
license (empty string raises too), and the manifest is written last via temp
file + atomic rename, so a mid-run failure never leaves a usable half
manifest. BUT tex files are written in place as they are produced: after ANY
failure the TEX directory is considered contaminated (mixed old/new bytes);
do not package from it -- fix the cause and rerun the whole batch.

Fungal provenance warning: the previously packaged fungal_diff.jpg
(558,766 bytes, sha256 a6432590...) contained an extra hyphae step that was
not in this script and cannot be reproduced byte-for-byte. The deterministic
hyphae step now in this script produces a DIFFERENT file; switching to the
script output means switching the reviewed asset, so the next packaging must
use the script output, update the manifest, and re-run visual/QA on that file.
Until then the zip's texture version remains builder-attested only."""
import hashlib, io, json, os, urllib.request, datetime
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter
import random

ROOT = os.path.expanduser("~/workspace/mycelium-realistic-sample")
TEX = os.path.join(ROOT, "Assets/Resources/tex")
SETS = {  # local name -> polyhaven slug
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
manifest = {"generated": datetime.datetime.now(datetime.timezone(datetime.timedelta(hours=8))).isoformat(),
            "source": "Poly Haven (CC0 1.0, https://polyhaven.com/license)",
            "normalConvention": "nor_gl OpenGL Y+ (Unity native, no conversion)",
            "files": []}

SELF_MADE = "自製/專案所有，無外部授權"  # derived/procedural files: NOT CC0, do not relicense
CC0_URL = "https://polyhaven.com/license"

# --- Preflight (fail-closed): validate the ENTIRE planned output list's
# license/licenseUrl pairing before any download or file write, so a bad
# pairing can never surface mid-run after some tex files were overwritten.
# (Manifest is additionally written last via temp + atomic rename below.
# After any failure the TEX dir is contaminated: rerun the whole batch.)
PLANNED = []  # (filename, license, licenseUrl)
for _local in SETS:
    for _suffix in MAPS:
        PLANNED.append((f"{_local}_{_suffix}.jpg", "CC0 1.0", CC0_URL))
    PLANNED.append((f"{_local}_smooth.png", SELF_MADE, ""))
PLANNED += [("overcast_sky.hdr", "CC0 1.0", CC0_URL),
            ("fungal_diff.jpg", SELF_MADE, ""), ("fungal_nor.jpg", SELF_MADE, ""),
            ("fungal_smooth.png", SELF_MADE, ""), ("residue.png", SELF_MADE, ""),
            ("peelmask.png", SELF_MADE, "")]
def preflight(planned):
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
        else:  # exact match only; "" / None / anything else fails closed
            problems.append(f"{name}: license must be explicit CC0 1.0 or SELF_MADE, got {lic!r}")
    if problems:
        raise ValueError("preflight failed, nothing downloaded/written:\n" + "\n".join(problems))
preflight(PLANNED)

# --- Old baseline for localMtimeDate provenance (see docstring). Read the
# existing manifest BEFORE overwriting anything; also capture pre-existing
# tex mtimes now, because the run overwrites those files in place.
TZ8 = datetime.timezone(datetime.timedelta(hours=8))
TODAY = datetime.datetime.now(TZ8).date().isoformat()
OLD_BY_FILE = {}
_old_manifest_path = os.path.join(ROOT, "evidence-v3/asset-manifest.json")
if os.path.exists(_old_manifest_path):
    with open(_old_manifest_path) as _f:
        for _e in json.load(_f).get("files", []):
            OLD_BY_FILE[os.path.basename(_e["file"])] = _e
PRE_MTIME_DATE = {}
for _name, _lic, _url in PLANNED:
    _p = os.path.join(TEX, _name)
    if os.path.exists(_p):
        PRE_MTIME_DATE[_name] = datetime.datetime.fromtimestamp(
            os.path.getmtime(_p), TZ8).date().isoformat()
os.makedirs(TEX, exist_ok=True)

def get(url):
    req = urllib.request.Request(url, headers={"User-Agent": "mycelium-v3-sample/1.0"})
    with urllib.request.urlopen(req, timeout=120) as r:
        return r.read()

def record(local, slug, kind, url, data, note="", license=None):
    if license not in ("CC0 1.0", SELF_MADE):  # fail-closed: unknown source stops, never defaults CC0
        raise ValueError(f"record({local}): license must be explicit CC0 1.0 or SELF_MADE, got {license!r}")
    sha = hashlib.sha256(data).hexdigest()
    # Provenance date: unchanged hash vs old baseline keeps the old date
    # (old manifest without the field -> pre-existing file's mtime date);
    # new/changed files get today. No baseline (empty-dir rerun) -> all
    # dates churn to today, which is expected (see docstring).
    old = OLD_BY_FILE.get(local)
    if old is not None and old.get("sha256") == sha:
        prov_date = old.get("localMtimeDate") or PRE_MTIME_DATE.get(local) or TODAY
    else:
        prov_date = TODAY
    manifest["files"].append({
        "file": "Assets/Resources/tex/" + local, "slug": slug, "map": kind,
        "license": license,
        "localMtimeDate": prov_date,
        "licenseUrl": CC0_URL if license == "CC0 1.0" else "",
        "assetUrl": "https://polyhaven.com/a/" + slug if slug else "",
        "downloadUrl": url, "bytes": len(data),
        "sha256": sha, "note": note})

for local, slug in SETS.items():
    files = json.loads(get("https://api.polyhaven.com/files/" + slug))
    for suffix, (kind, res) in MAPS.items():
        entry = files[kind][res]["jpg"]
        data = get(entry["url"])
        name = f"{local}_{suffix}.jpg"
        open(os.path.join(TEX, name), "wb").write(data)
        record(name, slug, f"{kind} {res} jpg", entry["url"], data, license="CC0 1.0")
        print(name, len(data))
    # smoothness pack from roughness
    rough = Image.open(os.path.join(TEX, f"{local}_rough.jpg")).convert("L").resize((512, 512))
    smooth = Image.merge("RGBA", [Image.new("L", (512, 512), 0)] * 3 +
                         [rough.point(lambda v: 255 - v)])
    buf = io.BytesIO(); smooth.save(buf, "PNG")
    open(os.path.join(TEX, f"{local}_smooth.png"), "wb").write(buf.getvalue())
    record(f"{local}_smooth.png", slug, "derived smoothness pack",
           "", buf.getvalue(), "A=1-roughness(1k->512), RGB=0 metallic; 底圖 Poly Haven CC0",
           license=SELF_MADE)

# overcast sky HDRI 1k
files = json.loads(get("https://api.polyhaven.com/files/kloofendal_overcast_puresky"))
entry = files["hdri"]["1k"]["hdr"]
data = get(entry["url"])
open(os.path.join(TEX, "overcast_sky.hdr"), "wb").write(data)
record("overcast_sky.hdr", "kloofendal_overcast_puresky", "hdri 1k hdr", entry["url"], data, license="CC0 1.0")
print("overcast_sky.hdr", len(data))

# fungal layer: derived from lichen_rock 2k diff / 1k nor, tinted pale violet-grey
img = Image.open(os.path.join(TEX, "lichen_diff.jpg")).convert("RGB").resize((1024, 1024))
img = ImageEnhance.Color(img).enhance(0.45)
img = ImageEnhance.Brightness(img).enhance(1.12)
px = img.load()
for y in range(1024):
    for x in range(1024):
        r, g, b = px[x, y]
        px[x, y] = (int(r * 0.94), int(g * 0.90), int(min(255, b * 1.10)))
# Deterministic procedural hyphae: pale branching threads + spore dots over
# the tinted base (fixed seed 2027; same input + same Pillow => same bytes).
# This replaces the un-scripted extra step behind the previously packaged
# 558,766-byte fungal_diff.jpg -- output will NOT equal that file (see
# docstring); next packaging uses this output and re-runs visual/QA.
overlay = Image.new("RGBA", (1024, 1024), (0, 0, 0, 0))
draw = ImageDraw.Draw(overlay)
rnd = random.Random(2027)
for _ in range(1500):  # hyphae threads: short random walks, slight curl
    x, y = rnd.uniform(0, 1023), rnd.uniform(0, 1023)
    ang = rnd.uniform(0, 6.283)
    alpha = rnd.randint(70, 150)
    pts = [(x, y)]
    for _step in range(rnd.randint(18, 64)):
        ang += rnd.uniform(-0.35, 0.35)
        x += 2.2 * __import__("math").cos(ang)
        y += 2.2 * __import__("math").sin(ang)
        pts.append((x, y))
    draw.line(pts, fill=(214, 208, 228, alpha), width=1)
for _ in range(1600):  # spore dots
    x, y = rnd.uniform(0, 1023), rnd.uniform(0, 1023)
    r = rnd.uniform(0.8, 2.6)
    draw.ellipse([x - r, y - r, x + r, y + r],
                 fill=(226, 220, 238, rnd.randint(90, 180)))
overlay = overlay.filter(ImageFilter.GaussianBlur(0.6))
img = Image.alpha_composite(img.convert("RGBA"), overlay).convert("RGB")
buf = io.BytesIO(); img.save(buf, "JPEG", quality=88)
open(os.path.join(TEX, "fungal_diff.jpg"), "wb").write(buf.getvalue())
record("fungal_diff.jpg", "lichen_rock", "derived albedo 1k", "", buf.getvalue(),
       "lichen_rock diff desaturated 0.45, violet tint, 2k->1k, + deterministic "
       "procedural pale hyphae threads/spore dots (seed 2027, in-script); "
       "底圖 Poly Haven CC0. Script output != previously packaged 558766-byte "
       "fungal_diff.jpg (its extra step was not in script); next packaging must "
       "use script output, update manifest, re-run visual/QA on this file",
       license=SELF_MADE)
nor = open(os.path.join(TEX, "lichen_nor.jpg"), "rb").read()
open(os.path.join(TEX, "fungal_nor.jpg"), "wb").write(nor)
record("fungal_nor.jpg", "lichen_rock", "nor_gl 1k (copy)", "", nor,
       "same bytes as lichen_nor.jpg; 底圖 Poly Haven CC0", license=SELF_MADE)
rough = Image.open(os.path.join(TEX, "lichen_rough.jpg")).convert("L")
# patchy wet sheen: smoothness varies spatially (moisture blotches)
sm = Image.new("RGBA", (512, 512))
rnd = random.Random(42)
blotch = Image.new("L", (64, 64))
blotch.putdata([rnd.randint(60, 200) for _ in range(4096)])
blotch = blotch.resize((512, 512), Image.BICUBIC).filter(ImageFilter.GaussianBlur(6))
base = rough.resize((512, 512)).point(lambda v: 255 - v)
alpha = Image.blend(base, blotch, 0.55)
sm.putalpha(alpha)
buf = io.BytesIO(); sm.save(buf, "PNG")
open(os.path.join(TEX, "fungal_smooth.png"), "wb").write(buf.getvalue())
record("fungal_smooth.png", "lichen_rock", "derived smoothness", "", buf.getvalue(),
       "1-roughness blended with procedural moisture blotches (wet sheen variation); 底圖 Poly Haven CC0",
       license=SELF_MADE)

# procedural residue (damp stain + hyphae ghost) and peel mask (filament noise)
S = 512
res = Image.new("RGBA", (S, S), (0, 0, 0, 0))
rp = res.load(); rnd = random.Random(7)
blotch = Image.new("L", (48, 48)); blotch.putdata([rnd.randint(0, 255) for _ in range(2304)])
blotch = blotch.resize((S, S), Image.BICUBIC).filter(ImageFilter.GaussianBlur(4))
bp = blotch.load()
for y in range(S):
    for x in range(S):
        dx, dy = (x - S/2) / (S/2), (y - S/2) / (S/2)
        edge = max(0.0, 1.0 - (dx*dx + dy*dy))
        a = int(190 * edge * (0.35 + 0.65 * bp[x, y] / 255))
        rp[x, y] = (52, 48, 58, a)
for _ in range(2600):  # pale hyphae threads
    x, y = rnd.randint(20, S-21), rnd.randint(20, S-21)
    ang = rnd.uniform(0, 6.283)
    for i in range(rnd.randint(6, 26)):
        xx, yy = int(x + i * 0.9 * __import__("math").cos(ang)), int(y + i * 0.9 * __import__("math").sin(ang))
        if 0 <= xx < S and 0 <= yy < S:
            r, g, b, a = rp[xx, yy]
            rp[xx, yy] = (168, 160, 182, max(a, 120))
buf = io.BytesIO(); res.save(buf, "PNG")
open(os.path.join(TEX, "residue.png"), "wb").write(buf.getvalue())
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
open(os.path.join(TEX, "peelmask.png"), "wb").write(buf.getvalue())
record("peelmask.png", "", "procedural", "", buf.getvalue(),
       "generated: two-octave value noise for irregular peel front + filament fringe",
       license=SELF_MADE)

# Fail-closed completeness: recorded set must equal the preflighted plan,
# else no manifest is written at all (and TEX is contaminated, rerun whole).
_recorded = [os.path.basename(f["file"]) for f in manifest["files"]]
if _recorded != [n for n, _lic, _url in PLANNED]:
    raise ValueError(f"recorded files != planned outputs: {_recorded}")
out = os.path.join(ROOT, "evidence-v3/asset-manifest.json")
os.makedirs(os.path.dirname(out), exist_ok=True)
# Atomic manifest write: temp file in same dir + rename, so a crash/raise
# can never leave a truncated or half-updated manifest behind.
_tmp = out + ".tmp"
with open(_tmp, "w") as _f:
    json.dump(manifest, _f, indent=1, ensure_ascii=False)
    _f.flush(); os.fsync(_f.fileno())
os.replace(_tmp, out)
print("manifest files:", len(manifest["files"]), "total bytes:",
      sum(f["bytes"] for f in manifest["files"]))
