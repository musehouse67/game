#!/usr/bin/env python3
"""r6 evidence re-measurement (PR #12 frozen criteria + round-table id550-552).

Recomputes, from raw PNGs + a pre-registered config JSON:
  ROI pairs   : mean/median Y diff (uncleared-cleared) >=51/>=40,
                delta(R-B) = (R-B)_cleared - (R-B)_uncleared (ART-BIBLE:110
                frozen, id560/579), mean >=+8 AND median >0, where the
                median delta is median(cleared R-B) - median(uncleared R-B)
                (np.median; even n = mean of middle two); worst pair judges.
  Michelson   : >=3 lines, protocol-fixed inner-edge offset 8px / width 64px
                (ART-BIBLE:113, id560), C>=0.30; minimum judges.
  Black dots  : along-seam lines >=200px, per-side baseline = median Y of
                each side's platform band, never pooled (id558/560);
                inner-edge offset = seam centreline to platform inner edge,
                interval [offset, offset+width]; protocol-fixed width 32px,
                primary offset 16px + sensitivity 32px, sampling_side both,
                all 2 sides x 2 offsets must pass (id556/560/563),
                black = Y<0.5*base,
                runs >=3px count, total <=2% of line, spacing CV<0.2 with
                >=4 runs = periodic = fail; worst line judges.

Config schema:
{
 "roi_pairs":[{"name":str,"image":path,
   "cleared":[x,y,w,h],"uncleared":[x,y,w,h]}],
 "michelson_lines":[{"name":str,"image":path,"start":[x,y],"end":[x,y],
   "boundary_at": float,  # px along line from start where boundary sits
   "michelson_platform_width_px":64,"michelson_inner_edge_offset_px":8}],
 "seam_lines":[{"name":str,"image":path,"start":[x,y],"end":[x,y],
   "blackdot_platform_width_px":32,"blackdot_inner_edge_offset_px":16,
   "blackdot_sensitivity_inner_edge_offset_px":32,"sampling_side":"both"}]
}
Usage: r6-measure.py config.json  -> JSON verdicts on stdout.
"""
import hashlib, json, math, sys
import numpy as np
from PIL import Image

class UnmeasuredError(Exception):
    """Platform band / sampling window cannot fit: record unmeasured (id592)."""

def load(p):
    im = Image.open(p).convert("RGB")
    if im.size != (1920, 1080):
        raise ValueError(f"{p}: size {im.size} != 1920x1080 (unmeasured, id550)")
    return np.asarray(im).astype(np.float64)

def Y(a):  # a: (...,3)
    return 0.2126*a[...,0] + 0.7152*a[...,1] + 0.0722*a[...,2]

def roi(img, box):
    x,y,w,h = box
    if w < 128 or h < 128: raise ValueError(f"ROI {box} <128px")
    if x < 0 or y < 0 or x+w > img.shape[1] or y+h > img.shape[0]:
        raise ValueError(f"ROI {box} out of 1920x1080 bounds")
    return img[y:y+h, x:x+w]

def sample_line(img, start, end, offset=0.0):
    """Bilinear-free nearest sampling, 1px steps, optional perpendicular offset."""
    (x0,y0),(x1,y1) = start,end
    for (x,y) in (start,end):
        if not (0 <= x <= img.shape[1]-1 and 0 <= y <= img.shape[0]-1):
            raise ValueError(f"illegal line coordinate {[x,y]} outside 1920x1080 (id592)")
    L = math.hypot(x1-x0, y1-y0)
    n = int(round(L)) + 1
    ux,uy = (x1-x0)/L, (y1-y0)/L
    px,py = -uy, ux
    xs_f = np.round(x0 + ux*np.arange(n) + px*offset)
    ys_f = np.round(y0 + uy*np.arange(n) + py*offset)
    if (xs_f.min() < 0 or xs_f.max() > img.shape[1]-1
            or ys_f.min() < 0 or ys_f.max() > img.shape[0]-1):
        raise UnmeasuredError(
            f"sample_line out of bounds (unmeasured, id589): "
            f"x [{xs_f.min():.0f},{xs_f.max():.0f}] y [{ys_f.min():.0f},{ys_f.max():.0f}] "
            f"not within 1920x1080")
    return img[ys_f.astype(int), xs_f.astype(int)], L

def roi_pairs(cfg):
    out=[]
    for p in cfg.get("roi_pairs",[]):
        img = load(p["image"])
        c,u = roi(img,p["cleared"]), roi(img,p["uncleared"])
        if c.shape != u.shape: raise ValueError(f"{p['name']}: ROI sizes differ")
        yc,yu = Y(c),Y(u)
        rbc, rbu = c[...,0]-c[...,2], u[...,0]-u[...,2]
        r = {"name":p["name"],
             "mean_Y_diff": float(yu.mean()-yc.mean()),
             "median_Y_diff": float(np.median(yu)-np.median(yc)),
             "dRB_mean": float(rbc.mean()-rbu.mean()),
             "dRB_median": float(np.median(rbc)-np.median(rbu))}
        r["pass"] = (r["mean_Y_diff"]>=51 and r["median_Y_diff"]>=40
                     and r["dRB_mean"]>=8 and r["dRB_median"]>0)
        out.append(r)
    return {"pairs":out,
            "pass": bool(out) and len(out)>=2 and all(r["pass"] for r in out),
            "note":"worst pair judges; <2 pairs cannot pass"}

def michelson(cfg):
    out=[]; widths=set(); offsets=set()
    for ln in cfg.get("michelson_lines",[]):
        img = load(ln["image"])
        s,L = sample_line(img, ln["start"], ln["end"])
        if L < 200: raise ValueError(f"{ln['name']}: line <200px")
        y = Y(s); b = int(round(ln["boundary_at"]))
        for k in ln:
            if k.startswith("blackdot_") or k.startswith("platform_"):
                raise ValueError(f"{ln['name']}: field {k} not allowed on michelson line (id560/564, fields separated)")
        if ln.get("michelson_inner_edge_offset_px") != 8 or ln.get("michelson_platform_width_px") != 64:
            raise ValueError(f"{ln['name']}: michelson offset/width protocol-fixed 8/64 (ART-BIBLE:113), got {ln.get('michelson_inner_edge_offset_px')}/{ln.get('michelson_platform_width_px')}")
        w,off = 64,8
        widths.add(w); offsets.add(off)
        left  = y[b-off-w:b-off]; right = y[b+off:b+off+w]
        if len(left)<w or len(right)<w or b-off-w < 0:
            out.append({"name":ln["name"],"unmeasured":True,
                        "reason":"michelson platform window cannot fit (id592)",
                        "pass":False})
            continue
        lm, rm = float(left.mean()), float(right.mean())
        C = abs(lm-rm)/(lm+rm) if (lm+rm) else 0.0
        out.append({"name":ln["name"],"platform_means":[lm,rm],"C":float(C),
                    "pass": bool(C>=0.30)})
    consistent = len(widths)<=1 and len(offsets)<=1
    return {"lines":out,"platform_widths":sorted(widths),
            "michelson_inner_edge_offsets":sorted(offsets),
            "pass": bool(out) and len(out)>=3 and consistent
                    and all(r["pass"] for r in out),
            "note":"minimum C judges; <3 lines or width/offset drift cannot pass"}

def seam(cfg):
    out=[]; widths=set()
    for ln in cfg.get("seam_lines",[]):
        img = load(ln["image"])
        for k in ln:
            if k.startswith("michelson_") or k.startswith("platform_") or k=="sample_side":
                raise ValueError(f"{ln['name']}: field {k} not allowed on seam line (id560/564, fields separated, legacy banned)")
        if ln.get("blackdot_platform_width_px") != 32:
            raise ValueError(f"{ln['name']}: blackdot width protocol-fixed 32 (id560/563), got {ln.get('blackdot_platform_width_px')}")
        offs = (ln.get("blackdot_inner_edge_offset_px"),
                ln.get("blackdot_sensitivity_inner_edge_offset_px"))
        if offs != (16,32):
            raise ValueError(f"{ln['name']}: blackdot inner-edge offsets protocol-fixed 16/32, got {offs} (id556; cannot fit = unmeasured)")
        if ln.get("sampling_side") != "both":
            raise ValueError(f"{ln['name']}: sampling_side must be 'both' (ART-BIBLE:112, id560), got {ln.get('sampling_side')}")
        w = 32
        widths.add(w)
        s,L = sample_line(img, ln["start"], ln["end"])
        if L < 200: raise ValueError(f"{ln['name']}: line <200px")
        y = Y(s)
        sides = (+1,-1)
        per_offset=[]
        for off in offs:
         for sgn in sides:  # per-side verdicts, never pool sides (id558)
            side=[]
            try:
                for d in range(off, off+w):
                    band,_ = sample_line(img, ln["start"], ln["end"], offset=sgn*d)
                    side.append(Y(band))
            except UnmeasuredError as e:
                per_offset.append({"inner_edge_offset_px":off,"side":sgn,
                    "unmeasured":True,"reason":str(e),"pass":False})
                continue
            base = float(np.median(np.concatenate(side)))
            black = y < 0.5*base
            runs=[]; i=0
            while i < len(black):
                if black[i]:
                    j=i
                    while j < len(black) and black[j]: j+=1
                    if j-i >= 3: runs.append((i,j-i))
                    i=j
                else: i+=1
            total = sum(r[1] for r in runs)
            frac = total/len(black)
            cv=None; periodic=False
            if len(runs) >= 4:
                starts=np.array([r[0] for r in runs],float)
                gaps=np.diff(starts)
                cv=float(gaps.std()/gaps.mean()) if gaps.mean() else None
                periodic = cv is not None and cv < 0.2
            per_offset.append({"inner_edge_offset_px":off,"side":sgn,"baseline_Y":base,
                "runs":runs,"black_frac":float(frac),"spacing_CV":cv,
                "pass": bool(frac<=0.02 and not periodic)})
        out.append({"name":ln["name"],"per_offset":per_offset,
                    "pass": all(o["pass"] for o in per_offset)})
    consistent = len(widths)<=1
    return {"lines":out,"platform_widths":sorted(widths),
            "inner_edge_offsets_px":[16,32],
            "pass": bool(out) and len(out)>=3 and consistent
                    and all(r["pass"] for r in out),
            "note":"worst line judges; primary 16 + sensitivity 32 both must pass (id556)"}

if __name__ == "__main__":
    raw = open(sys.argv[1],"rb").read()
    cfg = json.loads(raw)
    res = {"config_sha256": hashlib.sha256(raw).hexdigest(),
           "roi":roi_pairs(cfg),"michelson":michelson(cfg),"seam":seam(cfg)}
    res["overall_pass"] = all(res[k]["pass"] for k in ("roi","michelson","seam"))
    print(json.dumps(res, indent=1, ensure_ascii=False))
