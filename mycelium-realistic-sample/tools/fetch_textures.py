#!/usr/bin/env python3
"""Fetch CC0 PBR sets from Poly Haven, record manifest, derive Unity packs.
Normal convention: Poly Haven nor_gl = OpenGL Y+ = Unity tangent-space. No flip.
Smoothness pack: RGB=0 (metallic 0), A = 1 - roughness (512px, from 1k rough).
Fungal layer albedo/normal derived from lichen_rock (tint/desat), documented.
Residue + peel mask are procedural (this script), documented as such."""
import hashlib, io, json, os, urllib.request, datetime
from PIL import Image, ImageEnhance, ImageFilter
import random

ROOT = os.path.expanduser("~/workspace/mycelium-realistic-sample")
TEX = os.path.join(ROOT, "Assets/Resources/tex")
os.makedirs(TEX, exist_ok=True)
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

def get(url):
    req = urllib.request.Request(url, headers={"User-Agent": "mycelium-v3-sample/1.0"})
    with urllib.request.urlopen(req, timeout=120) as r:
        return r.read()

SELF_MADE = "自製/專案所有，無外部授權"  # derived/procedural files: NOT CC0, do not relicense
def record(local, slug, kind, url, data, note="", license=None):
    if license not in ("CC0 1.0", SELF_MADE):  # fail-closed: unknown source stops, never defaults CC0
        raise ValueError(f"record({local}): license must be explicit CC0 1.0 or SELF_MADE, got {license!r}")
    mtime = os.path.getmtime(os.path.join(TEX, local))
    manifest["files"].append({
        "file": "Assets/Resources/tex/" + local, "slug": slug, "map": kind,
        "license": license,
        "localMtimeDate": datetime.datetime.fromtimestamp(
            mtime, datetime.timezone(datetime.timedelta(hours=8))).date().isoformat(),
        "licenseUrl": "https://polyhaven.com/license" if license == "CC0 1.0" else "",
        "assetUrl": "https://polyhaven.com/a/" + slug if slug else "",
        "downloadUrl": url, "bytes": len(data),
        "sha256": hashlib.sha256(data).hexdigest(), "note": note})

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
buf = io.BytesIO(); img.save(buf, "JPEG", quality=88)
open(os.path.join(TEX, "fungal_diff.jpg"), "wb").write(buf.getvalue())
record("fungal_diff.jpg", "lichen_rock", "derived albedo 1k", "", buf.getvalue(),
       "lichen_rock diff desaturated 0.45, violet tint, 2k->1k; 底圖 Poly Haven CC0",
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

out = os.path.join(ROOT, "evidence-v3/asset-manifest.json")
os.makedirs(os.path.dirname(out), exist_ok=True)
json.dump(manifest, open(out, "w"), indent=1, ensure_ascii=False)
print("manifest files:", len(manifest["files"]), "total bytes:",
      sum(f["bytes"] for f in manifest["files"]))
