#!/usr/bin/env python3
"""Negative tests for tools/r6-measure.py (roundtable id 571/578/589).

Each case runs the signed measurement script as a subprocess on a
synthetic 1920x1080 PNG + config and records exit code + verdict,
distinguishing rule rejection (verdict fail / ValueError with a
protocol message) from program crash (traceback without protocol
message). Usage: r6-negative-tests.py [path-to-r6-measure.py]
Prints a markdown table; exit 0 iff every case behaves as expected.
"""
import json, os, subprocess, sys, tempfile
from PIL import Image

SCRIPT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(
    os.path.dirname(os.path.abspath(__file__)), "r6-measure.py")

def base_image(path, cleared_rgb, uncleared_rgb):
    im = Image.new("RGB", (1920, 1080), (90, 100, 130))
    for x in range(100, 300):
        for y in range(100, 300):
            im.putpixel((x, y), cleared_rgb)
    for x in range(500, 700):
        for y in range(100, 300):
            im.putpixel((x, y), uncleared_rgb)
    im.save(path)

def cfg_for(img, seam=None):
    return {
        "roi_pairs": [
            {"name": "p1", "image": img, "cleared": [100, 100, 200, 200],
             "uncleared": [500, 100, 200, 200]},
            {"name": "p2", "image": img, "cleared": [100, 100, 200, 200],
             "uncleared": [500, 100, 200, 200]}],
        "michelson_lines": [
            {"name": f"m{i}", "image": img, "start": [200, 500 + i * 100],
             "end": [700, 500 + i * 100], "boundary_at": 250,
             "michelson_platform_width_px": 64,
             "michelson_inner_edge_offset_px": 8} for i in range(3)],
        "seam_lines": seam if seam is not None else [
            {"name": f"s{i}", "image": img, "start": [200 + i * 100, 200],
             "end": [200 + i * 100, 600], "blackdot_platform_width_px": 32,
             "blackdot_inner_edge_offset_px": 16,
             "blackdot_sensitivity_inner_edge_offset_px": 32,
             "sampling_side": "both"} for i in range(3)],
    }

def run(cfg, cwd):
    p = os.path.join(cwd, "cfg.json")
    with open(p, "w") as f:
        json.dump(cfg, f)
    r = subprocess.run([sys.executable, SCRIPT, p], capture_output=True,
                       text=True, cwd=cwd)
    return r

def main():
    rows = []
    ok_all = True
    with tempfile.TemporaryDirectory() as d:
        img = os.path.join(d, "synth.png")
        # Case 1: dRB mean < 8 but median > 0 must fail the ROI rule.
        # cleared R-B = 0, uncleared R-B = -4 -> dRB mean = +4, median +4.
        base_image(img, (40, 40, 40), (150, 160, 154))
        r = run(cfg_for(img), d)
        v = json.loads(r.stdout) if r.returncode == 0 else {}
        pair = v.get("roi", {}).get("pairs", [{}])[0]
        ok = (r.returncode == 0 and pair.get("pass") is False
              and pair.get("dRB_mean", 99) < 8 and pair.get("dRB_median", -1) > 0)
        rows.append(("dRB mean<8, median>0 fails", r.returncode,
                     f"dRB_mean={pair.get('dRB_mean')} dRB_median={pair.get('dRB_median')} pass={pair.get('pass')}", ok))
        ok_all &= ok
        # Case 2: dRB mean exactly 8 boundary passes the mean rule.
        # cleared R-B = 0, uncleared R-B = -8 -> dRB mean = +8.
        base_image(img, (40, 40, 40), (150, 160, 158))
        r = run(cfg_for(img), d)
        v = json.loads(r.stdout) if r.returncode == 0 else {}
        pair = v.get("roi", {}).get("pairs", [{}])[0]
        ok = (r.returncode == 0 and abs(pair.get("dRB_mean", 0) - 8) < 1e-9
              and pair.get("pass") is True)
        rows.append(("dRB mean=8 boundary passes mean rule", r.returncode,
                     f"dRB_mean={pair.get('dRB_mean')} pass={pair.get('pass')}", ok))
        ok_all &= ok
        # Case 3: even-sample median = mean of two central values.
        # cleared ROI half R-B=0, half R-B=10 -> median 5 (not 0 or 10).
        base_image(img, (40, 40, 40), (150, 160, 158))
        im = Image.open(img)
        for x in range(100, 200):
            for y in range(100, 300):
                im.putpixel((x, y), (50, 40, 40))
        im.save(img)
        r = run(cfg_for(img), d)
        v = json.loads(r.stdout) if r.returncode == 0 else {}
        pair = v.get("roi", {}).get("pairs", [{}])[0]
        # median(cleared R-B)=5, median(uncleared)=-8 -> dRB_median=13
        ok = r.returncode == 0 and abs(pair.get("dRB_median", 0) - 13) < 1e-9
        rows.append(("even-sample median = mean of central two", r.returncode,
                     f"dRB_median={pair.get('dRB_median')} (expect 13)", ok))
        ok_all &= ok
        # Case 3b (r7, id614/619): dRB mean=12 but median=0 must fail
        # (ART-BIBLE:110 mean>=+8 AND median>0 conjunctive).
        # uncleared R-B=-8 uniform; cleared 60% R-B=-8, 40% R-B=+22
        # -> cleared mean R-B=+4 (dRB_mean=12), median R-B=-8 (dRB_median=0).
        base_image(img, (32, 40, 40), (150, 160, 158))
        im = Image.open(img)
        for x in range(100, 180):
            for y in range(100, 300):
                im.putpixel((x, y), (62, 40, 40))
        im.save(img)
        r = run(cfg_for(img), d)
        v = json.loads(r.stdout) if r.returncode == 0 else {}
        pair = v.get("roi", {}).get("pairs", [{}])[0]
        ok = (r.returncode == 0 and pair.get("pass") is False
              and abs(pair.get("dRB_mean", 0) - 12) < 1e-9
              and abs(pair.get("dRB_median", 99)) < 1e-9)
        rows.append(("dRB mean=12, median=0 fails (id571)", r.returncode,
                     f"dRB_mean={pair.get('dRB_mean')} dRB_median={pair.get('dRB_median')} pass={pair.get('pass')}", ok))
        ok_all &= ok
        # Case 4: four-group violations rejected (side / swapped offsets).
        base_image(img, (40, 40, 40), (150, 160, 158))
        for label, mutate in [
                ("sampling_side != both rejected",
                 lambda s: s.update(sampling_side="left")),
                ("offsets label-swapped 32/16 rejected",
                 lambda s: s.update(blackdot_inner_edge_offset_px=32,
                                    blackdot_sensitivity_inner_edge_offset_px=16)),
                ("blackdot width != 32 rejected",
                 lambda s: s.update(blackdot_platform_width_px=16))]:
            cfg = cfg_for(img)
            mutate(cfg["seam_lines"][0])
            r = run(cfg, d)
            ok = r.returncode != 0 and "ValueError" in r.stderr
            rows.append((label, r.returncode,
                         r.stderr.strip().splitlines()[-1][:110] if r.stderr else "",
                         ok))
            ok_all &= ok
        # Case 5: clip out-of-bounds platform band -> unmeasured, not clipped.
        cfg = cfg_for(img)
        cfg["seam_lines"][0].update(start=[30, 200], end=[30, 600])
        r = run(cfg, d)
        v = json.loads(r.stdout) if r.returncode == 0 else {}
        line = v.get("seam", {}).get("lines", [{}])[0]
        unm = any(o.get("unmeasured") for o in line.get("per_offset", []))
        ok = r.returncode == 0 and unm and line.get("pass") is False
        rows.append(("platform band out of bounds = unmeasured (no clip)",
                     r.returncode, f"unmeasured={unm} pass={line.get('pass')}", ok))
        ok_all &= ok
        # Case 6: illegal coordinate outside image -> ValueError exit != 0.
        cfg = cfg_for(img)
        cfg["seam_lines"][0].update(start=[-5, 200], end=[30, 600])
        r = run(cfg, d)
        ok = r.returncode != 0 and "illegal line coordinate" in r.stderr
        rows.append(("illegal coordinate outside image rejected", r.returncode,
                     r.stderr.strip().splitlines()[-1][:110] if r.stderr else "",
                     ok))
        ok_all &= ok
    print("| case | exit code | output summary | expected |")
    print("|---|---|---|---|")
    for name, code, summary, ok in rows:
        print(f"| {name} | {code} | {summary} | {'OK' if ok else 'MISMATCH'} |")
    print("NEGATIVE_TESTS:", "ALL OK" if ok_all else "FAILURES PRESENT")
    return 0 if ok_all else 1

if __name__ == "__main__":
    sys.exit(main())
