#!/usr/bin/env python3
"""Pixel-equivalence evidence for JPEG APP1-APP15/COM strip (round 2).
Isolated: reads run1 manifest + gen files, re-downloads 20 upstream originals
into pixel-check/originals, re-applies builder strip logic verbatim,
byte-compares to run1 gen, decodes pixels before/after and compares.
No commit/push/promote/pointer changes.
"""
import hashlib, io, json, os, struct, sys, urllib.request
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent          # second-round-evidence/
OUT = Path(__file__).resolve().parent                    # pixel-check/
GEN = next((ROOT / "run1").glob("gen-*"))
manifest = json.loads((GEN / "manifest.json").read_text())
targets = [f for f in manifest["files"] if f.get("strippedSegments")]
assert len(targets) == 20, len(targets)

def sha(b): return hashlib.sha256(b).hexdigest()

# --- builder strip logic, verbatim from fetch_textures_v2.py strip_jpeg_metadata ---
def strip_jpeg_metadata(data):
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

def segments(data):
    """All header segments before SOS: (marker, payload bytes excl. marker+len)."""
    segs = []; i = 2
    while i < len(data) - 1:
        assert data[i] == 0xFF, i
        marker = data[i + 1]
        if marker == 0xDA:
            segs.append((marker, data[i:])); break
        ln = int.from_bytes(data[i + 2:i + 4], "big")
        segs.append((marker, data[i + 4:i + 2 + ln]))
        i += 2 + ln
    return segs

# --- EXIF/TIFF parsing ---
TAGS = {0x010E:"ImageDescription",0x010F:"Make",0x0110:"Model",0x0112:"Orientation",
 0x011A:"XResolution",0x011B:"YResolution",0x0128:"ResolutionUnit",0x0131:"Software",
 0x0132:"DateTime",0x013B:"Artist",0x013E:"WhitePoint",0x013F:"PrimaryChromaticities",
 0x0211:"YCbCrCoefficients",0x0213:"YCbCrPositioning",0x0214:"ReferenceBlackWhite",
 0x8298:"Copyright",0x8769:"ExifIFDPointer",0x8825:"GPSIFDPointer",
 0x0100:"ImageWidth",0x0101:"ImageLength",0x0102:"BitsPerSample",0x0103:"Compression",
 0x0106:"PhotometricInterpretation",0x0111:"StripOffsets",0x0115:"SamplesPerPixel",
 0x0116:"RowsPerStrip",0x0117:"StripByteCounts",0x011C:"PlanarConfiguration",
 0x0201:"JPEGInterchangeFormat",0x0202:"JPEGInterchangeFormatLength",
 0x9000:"ExifVersion",0x9003:"DateTimeOriginal",0x9004:"DateTimeDigitized",
 0xA001:"ColorSpace",0xA002:"PixelXDimension",0xA003:"PixelYDimension",
 0x9101:"ComponentsConfiguration",0xA000:"FlashpixVersion",0xA217:"SensingMethod",0xA300:"FileSource",0xA301:"SceneType",0x9286:"UserComment"}
TSIZE = {1:1,2:1,3:2,4:4,5:8,6:1,7:1,8:2,9:4,10:8,11:4,12:8}
def parse_tiff(t):
    bo = "<" if t[:2] == b"II" else ">"
    assert t[:2] in (b"II", b"MM") and struct.unpack(bo+"H", t[2:4])[0] == 42
    def val(typ, cnt, raw4):
        n = TSIZE[typ] * cnt
        raw = raw4[:n] if n <= 4 else t[struct.unpack(bo+"I", raw4)[0]:][:n]
        if typ == 2: return raw.rstrip(b"\0").decode("utf-8", "replace")
        if typ in (1, 6, 7): return list(raw) if cnt > 1 else raw[0]
        fmt = {3:"H",4:"I",8:"h",9:"i",11:"f",12:"d"}[typ] if typ in (3,4,8,9,11,12) else None
        if fmt:
            v = list(struct.unpack(bo + fmt*cnt, raw))
            return v[0] if cnt == 1 else v
        if typ in (5, 10):
            f = "I" if typ == 5 else "i"
            pairs = [struct.unpack(bo+f+f, raw[j*8:j*8+8]) for j in range(cnt)]
            v = [f"{a}/{b}" for a, b in pairs]
            return v[0] if cnt == 1 else v
        return raw.hex()
    def ifd(off, depth=0):
        out = {}
        if off == 0 or depth > 3: return out, 0
        cnt = struct.unpack(bo+"H", t[off:off+2])[0]
        for k in range(cnt):
            e = t[off+2+k*12: off+14+k*12]
            tag, typ, c = struct.unpack(bo+"HHI", e[:8])
            try: out[TAGS.get(tag, hex(tag))] = val(typ, c, e[8:12])
            except Exception as ex: out[TAGS.get(tag, hex(tag))] = f"<parse error {ex}>"
        nxt = struct.unpack(bo+"I", t[off+2+cnt*12:off+6+cnt*12])[0]
        return out, nxt
    ifd0, nxt = ifd(struct.unpack(bo+"I", t[4:8])[0])
    res = {"byteOrder": "little" if bo == "<" else "big", "IFD0": ifd0}
    if "ExifIFDPointer" in ifd0:
        res["ExifIFD"], _ = ifd(ifd0["ExifIFDPointer"], 1)
    if "GPSIFDPointer" in ifd0:
        res["GPSIFD"], _ = ifd(ifd0["GPSIFDPointer"], 1)
    if nxt:
        res["IFD1_thumbnail"], _ = ifd(nxt, 1)
    return res

def parse_app1(payload):
    if payload.startswith(b"Exif\0\0"):
        return {"type": "EXIF", **parse_tiff(payload[6:])}
    if payload.startswith(b"http://ns.adobe.com/xap/1.0/\0"):
        return {"type": "XMP", "bytes": len(payload),
                "text": payload[29:].decode("utf-8", "replace")[:4000]}
    return {"type": "unknown APP1", "headHex": payload[:32].hex(), "bytes": len(payload)}

def parse_icc(payload):
    # APP2: "ICC_PROFILE\0" + seq(1) + total(1) + profile chunk
    assert payload[:12] == b"ICC_PROFILE\0", payload[:12]
    seq, total = payload[12], payload[13]
    prof = payload[14:]
    info = {"type": "ICC_PROFILE", "chunkSeq": seq, "chunkTotal": total,
            "chunkBytes": len(prof), "profileSha256": sha(prof)}
    if len(prof) >= 132:
        info["profileDeclaredSize"] = struct.unpack(">I", prof[0:4])[0]
        info["profileClass"] = prof[12:16].decode("ascii", "replace")
        info["colorSpace"] = prof[16:20].decode("ascii", "replace")
        info["pcs"] = prof[20:24].decode("ascii", "replace")
        info["creator"] = prof[4:8].decode("ascii", "replace")
        info["manufacturer"] = prof[40:44].decode("ascii", "replace")
        info["model"] = prof[44:48].decode("ascii", "replace")
        info["creationDateTime"] = list(struct.unpack(">6H", prof[24:36]))
        ntags = struct.unpack(">I", prof[128:132])[0]
        tags = {}
        for k in range(ntags):
            e = prof[132+k*12:144+k*12]
            sig = e[:4].decode("ascii", "replace")
            off, size = struct.unpack(">II", e[4:12])
            tags[sig] = {"offset": off, "size": size}
            if sig in ("desc", "cprt") and off + size <= len(prof):
                d = prof[off:off+size]
                if d[:4] == b"desc" and len(d) > 12:
                    ln = struct.unpack(">I", d[8:12])[0]
                    tags[sig]["text"] = d[12:12+max(ln-1,0)].decode("ascii", "replace")
                elif d[:4] == b"mluc" and len(d) > 28:
                    cnt, recsz = struct.unpack(">II", d[8:16])
                    if cnt >= 1 and recsz >= 12:
                        ln, o2 = struct.unpack(">II", d[20:28])
                        tags[sig]["text"] = d[o2:o2+ln].decode("utf-16-be", "replace")
                elif d[:4] == b"text":
                    tags[sig]["text"] = d[8:].rstrip(b"\0").decode("ascii", "replace")
        info["tags"] = tags
    return info

def parse_app13(payload):
    if payload.startswith(b"Photoshop 3.0\0"):
        body = payload[14:]
        blocks = []; i = 0
        while i + 11 <= len(body):
            if body[i:i+4] != b"8BIM":
                blocks.append({"parseStopAt": i, "headHex": body[i:i+16].hex()}); break
            rid = struct.unpack(">H", body[i+4:i+6])[0]
            name_len = body[i+6]
            p = i + 7 + name_len
            if (1 + name_len) % 2: p += 1
            if p + 4 > len(body): break
            size = struct.unpack(">I", body[p:p+4])[0]
            data = body[p+4:p+4+size]
            blk = {"resourceId": hex(rid), "size": size, "sha256": sha(data)}
            if rid == 0x0404: blk["kind"] = "IPTC-NAA"
            if rid == 0x040F: blk["kind"] = "ICC profile (Photoshop IRB)"
            if rid == 0x0422: blk["kind"] = "EXIF (Photoshop IRB)"
            if rid == 0x0424: blk["kind"] = "XMP (Photoshop IRB)"
            if rid == 0x0409: blk["kind"] = "thumbnail (JPEG)"
            if rid in (0x0404,):
                blk["headHex"] = data[:64].hex()
                recs=[]; j=0
                while j+5<=len(data) and data[j]==0x1C:
                    rec,ds=data[j+1],data[j+2]; ln=struct.unpack(">H",data[j+3:j+5])[0]
                    recs.append({"record":rec,"dataset":ds,
                        "value":data[j+5:j+5+ln].decode("utf-8","replace")})
                    j+=5+ln
                blk["iptcRecords"]=recs
            blocks.append(blk)
            i = p + 4 + size + (size % 2)
        return {"type": "Photoshop 3.0 IRB", "bytes": len(payload), "blocks": blocks}
    if payload.startswith(b"Adobe_Photoshop2.5"):
        return {"type": "Adobe_Photoshop2.5", "bytes": len(payload)}
    return {"type": "unknown APP13", "headHex": payload[:32].hex(), "bytes": len(payload)}

def classify(marker, payload):
    name = {0xE1:"APP1",0xE2:"APP2",0xED:"APP13",0xFE:"COM"}.get(marker, f"APP{marker-0xE0}")
    base = {"marker": hex(marker), "name": name, "segmentPayloadBytes": len(payload),
            "segmentTotalBytes": len(payload) + 4}
    try:
        if marker == 0xE1: base.update(parse_app1(payload))
        elif marker == 0xE2 and payload.startswith(b"ICC_PROFILE\0"): base.update(parse_icc(payload))
        elif marker == 0xED: base.update(parse_app13(payload))
        elif marker == 0xFE: base.update({"type":"COM","text":payload.decode("utf-8","replace")})
        else: base.update({"type":"other","headHex":payload[:32].hex()})
    except Exception as ex:
        base.update({"type":"parse-error","error":repr(ex),"headHex":payload[:32].hex()})
    return base

from PIL import Image
import numpy as np

results = []
for f in targets:
    name = Path(f["file"]).name
    url, dl_sha = f["downloadUrl"], f["downloadSha256"]
    entry = {"file": name, "manifestPath": f["file"], "downloadUrl": url,
             "expectedDownloadSha256": dl_sha,
             "manifestStrippedSegments": f["strippedSegments"],
             "manifestOutputSha256": f.get("sha256"), "manifestOutputBytes": f.get("bytes")}
    req = urllib.request.Request(url, headers={"User-Agent": "mycelium-v3-sample/1.0"})
    with urllib.request.urlopen(req, timeout=120) as r:
        data = r.read()
    (OUT / "originals" / name).write_bytes(data)
    entry["downloadedBytes"] = len(data)
    entry["downloadedSha256"] = sha(data)
    entry["downloadSha256Match"] = entry["downloadedSha256"] == dl_sha
    if not entry["downloadSha256Match"]:
        entry["conclusion"] = "STOP: downloadSha256 mismatch, not compared further"
        results.append(entry); print(name, "HASH MISMATCH"); continue

    segs = segments(data)
    entry["allHeaderMarkers"] = [hex(m) for m, _ in segs]
    entry["strippedSegmentSemantics"] = [
        classify(m, p) for m, p in segs if 0xE1 <= m <= 0xEF or m == 0xFE]
    entry["retainedHeaderMarkers"] = [hex(m) for m, _ in segs
                                      if not (0xE1 <= m <= 0xEF or m == 0xFE)]
    # orientation / ICC flags
    orient = None; has_icc = False
    for s in entry["strippedSegmentSemantics"]:
        if s.get("type") == "EXIF":
            orient = s.get("IFD0", {}).get("Orientation")
        if s.get("type") == "ICC_PROFILE": has_icc = True
    entry["exifOrientation"] = orient
    entry["exifOrientationState"] = ("absent (no Orientation tag in IFD0)" if orient is None
                                     else f"present: {orient}")
    entry["hasIccProfile"] = has_icc

    stripped, dropped = strip_jpeg_metadata(data)
    (OUT / "stripped" / name).write_bytes(stripped)
    entry["recomputedDropped"] = dropped
    entry["droppedMatchesManifest"] = dropped == f["strippedSegments"]
    entry["strippedBytes"] = len(stripped)
    entry["strippedSha256"] = sha(stripped)
    gen_bytes = (GEN / name).read_bytes()
    entry["run1GenBytes"] = len(gen_bytes)
    entry["run1GenSha256"] = sha(gen_bytes)
    entry["strippedByteIdenticalToRun1Gen"] = stripped == gen_bytes

    # pixel decode before/after (PIL, no EXIF transpose applied)
    im_a = Image.open(io.BytesIO(data)); im_a.load()
    im_b = Image.open(io.BytesIO(stripped)); im_b.load()
    a = np.asarray(im_a); b = np.asarray(im_b)
    entry["pixels"] = {
        "decoder": f"Pillow {Image.__version__ if hasattr(Image,'__version__') else ''}".strip(),
        "before": {"size": list(im_a.size), "mode": im_a.mode,
                   "arrayShape": list(a.shape), "arraySha256": sha(a.tobytes())},
        "after": {"size": list(im_b.size), "mode": im_b.mode,
                  "arrayShape": list(b.shape), "arraySha256": sha(b.tobytes())},
        "sizeEqual": im_a.size == im_b.size, "modeEqual": im_a.mode == im_b.mode,
        "arrayEqual": bool(a.shape == b.shape and np.array_equal(a, b)),
        "maxAbsDiff": int(np.abs(a.astype(np.int32) - b.astype(np.int32)).max())
                      if a.shape == b.shape else None,
        "differingElements": int(np.count_nonzero(a != b)) if a.shape == b.shape else None,
    }
    def sos_tail(d):
        segs2=segments(d); return segs2[-1][1] if segs2[-1][0]==0xDA else b""
    entry["sosOnwardSha256Before"] = sha(sos_tail(data))
    entry["sosOnwardSha256After"] = sha(sos_tail(stripped))
    entry["sosOnwardIdentical"] = sos_tail(data) == sos_tail(stripped)
    entry["promoteGateFlag"] = ("ICC present: per roundtable rule, actual Unity import-path "
        "visual/QA required before promote (flag only, not done here)" if has_icc else
        ("orientation != 1: import-path QA required" if orient not in (1, None) else "none"))
    entry["conclusion"] = ("pixel-identical" if entry["pixels"]["arrayEqual"]
                           and entry["strippedByteIdenticalToRun1Gen"] else "DIFFERS - see fields")
    results.append(entry)
    print(name, "orient=", orient, "icc=", has_icc,
          "byteEq=", entry["strippedByteIdenticalToRun1Gen"],
          "pixEq=", entry["pixels"]["arrayEqual"], "maxDiff=", entry["pixels"]["maxAbsDiff"])

report = {
  "scope": "20 JPEG files with non-empty strippedSegments in run1 manifest",
  "run1GenerationDir": str(GEN), "run1GenerationId": manifest["generation_id"],
  "builderStripSource": "fetch_textures_v2.py strip_jpeg_metadata (copied verbatim)",
  "method": "re-download upstream URL from manifest, verify downloadSha256, "
            "classify stripped segments, re-strip, byte-compare vs run1 gen file, "
            "Pillow-decode original vs stripped (no EXIF transpose) and compare arrays",
  "files": results,
  "summary": {
    "total": len(results),
    "downloadSha256AllMatch": all(r["downloadSha256Match"] for r in results),
    "droppedMatchesManifestAll": all(r.get("droppedMatchesManifest") for r in results),
    "strippedByteIdenticalToRun1GenAll": all(r.get("strippedByteIdenticalToRun1Gen") for r in results),
    "pixelsAllEqual": all(r.get("pixels", {}).get("arrayEqual") for r in results),
    "orientationNotOne": [r["file"] for r in results if r.get("exifOrientation") not in (1, None)],
    "orientationMissing": [r["file"] for r in results if r.get("exifOrientation") is None],
    "withIccProfile": [r["file"] for r in results if r.get("hasIccProfile")],
  },
}
(OUT / "pixel-check-report.json").write_text(json.dumps(report, ensure_ascii=False, indent=2))
print(json.dumps(report["summary"], ensure_ascii=False, indent=2))
