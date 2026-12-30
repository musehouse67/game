# v6 A/B evidence README (draft, pre-commit, 2026-12-30)

Overall: inconclusive, no pass signed. Raw selftest CELL-SUMMARY = 80 pass / 1 fail / 3 inconclusive, total 84. Conservative reviewed ledger = 78 / 1 / 5, total 84: v6-saw-surface-stop downgraded (sentinel exclusion not preregistered, id2788-2793) AND v6-patch-conform-gap downgraded (transition exclusion not preregistered in v13 canonical, id2798-2803; see below). 79/1/4 is only the conditional figure if a preregistered transition clause were found — it was not. Downgrades do not retroactively become pass by documenting exclusions; exclusion rules must be preregistered next version and rerun.

## Ledger reconciliation (excludes the 78/1/4 hypothesis)

v5c baseline 79/0/3 total 82 did NOT contain v6-patch-conform-gap or v6-saw-surface-stop. This run adds both as new cells (raw pass), and toast-trigger-keepsake flips pass->fail: 79+2-1=80 pass, 0+1=1 fail, 3 inconclusive, total 84. Reviewed: saw-surface-stop downgraded and patch-conform downgraded => 78/1/5 (conservative headline). patch-conform raw pass depended on excluding 59 transition rows from the flat population; v13 canonical (~/workspace/roundtable/v13-declaration-lock.json, 59115 bytes) contains no smoothStep/exactStep/transition/flat/patch-conform clause at all — the only 0.0015 in it is bank.detach_below / tip_depth uncertain band [0.0015,0.003), unrelated to patch conformance. So (a) flat population is NOT defined in canonical as excluding |smoothStep-exactStep|>0.0015 rows, and (b) no scope covering patch-conform exists to borrow. README explanation is post-hoc, not preregistration.

Recompute scope = 84 cells (81 unchanged + 3 changed/new; NOT 81 total). 81 unchanged cells identical name+verdict to v5c; the 3 differing cells:

- toast-trigger-keepsake: v5c=pass -> raw=fail
- v6-patch-conform-gap: v5c=—(new) -> raw=pass -> reviewed=inconclusive (transition exclusion not preregistered)
- v6-saw-surface-stop: v5c=—(new) -> raw=pass -> reviewed=inconclusive (sentinel downgrade)

## Full 84-cell ledger (name: raw -> reviewed)

- hover-s0-negative-control: pass -> pass
- hover-baseline-assert: pass -> pass
- metric-viewlag-idle180: pass -> pass
- metric-calibration: pass -> pass
- metric-jitter-dwell: pass -> pass
- fault-rot-pipeline: pass -> pass
- fault-normal-pipeline: pass -> pass
- fault-cpos-pipeline: pass -> pass
- metric-contact-fast-turn: pass -> pass
- metric-viewlag-fast: pass -> pass
- metric-viewlag-teleport: pass -> pass
- tier-same-patch: inconclusive -> inconclusive
- saw-grid: pass -> pass
- hover-tool0-node-centre: pass -> pass
- hover-tool0-node-edge: pass -> pass
- hover-tool0-deep-patch: pass -> pass
- hover-tool0-empty: pass -> pass
- hover-tool1-node-centre: pass -> pass
- hover-tool1-node-edge: pass -> pass
- hover-tool1-deep-patch: pass -> pass
- hover-tool1-empty: pass -> pass
- toast-trigger-b-key: pass -> pass
- toast-trigger-upgrade: pass -> pass
- toast-trigger-keepsake: fail -> fail
- saw-hold: pass -> pass
- saw-jitter-006: pass -> pass
- saw-jitter-008: pass -> pass
- saw-circle-r055: pass -> pass
- saw-circle-r050: pass -> pass
- saw-polygon: pass -> pass
- saw-sweep: pass -> pass
- saw-micro-reverse: pass -> pass
- saw-cell-a: pass -> pass
- saw-cell-b: pass -> pass
- saw-cell-c: pass -> pass
- saw-cap-jump-retreat: pass -> pass
- saw-drag20-back03: pass -> pass
- saw-rescue-qualified-budget: pass -> pass
- saw-lift-x4: pass -> pass
- saw-edge-jitter-skate: pass -> pass
- saw-long-skate: pass -> pass
- saw-flick-far: pass -> pass
- saw-lift-rebite-x3: pass -> pass
- saw-angle-cap-90-rescueFalse: pass -> pass
- saw-angle-cap-90-rescueTrue: pass -> pass
- saw-angle-reversal-90-rescueFalse: pass -> pass
- saw-angle-reversal-90-rescueTrue: pass -> pass
- saw-angle-cap-100-rescueFalse: pass -> pass
- saw-angle-cap-100-rescueTrue: pass -> pass
- saw-angle-reversal-100-rescueFalse: pass -> pass
- saw-angle-reversal-100-rescueTrue: pass -> pass
- saw-angle-cap-119-rescueFalse: pass -> pass
- saw-angle-cap-119-rescueTrue: pass -> pass
- saw-angle-reversal-119-rescueFalse: pass -> pass
- saw-angle-reversal-119-rescueTrue: pass -> pass
- saw-angle-cap-120-rescueFalse: pass -> pass
- saw-angle-cap-120-rescueTrue: pass -> pass
- saw-angle-reversal-120-rescueFalse: inconclusive -> inconclusive
- saw-angle-reversal-120-rescueTrue: inconclusive -> inconclusive
- saw-angle-cap-121-rescueFalse: pass -> pass
- saw-angle-cap-121-rescueTrue: pass -> pass
- saw-angle-reversal-121-rescueFalse: pass -> pass
- saw-angle-reversal-121-rescueTrue: pass -> pass
- saw-cos-axis-h0.046: pass -> pass
- saw-cos-axis-h0.070: pass -> pass
- saw-offset-130: pass -> pass
- saw-cap-boundary: pass -> pass
- saw-hysteresis: pass -> pass
- saw-axis-lock-boundary: pass -> pass
- saw-ratchet-n10: pass -> pass
- saw-cross-node: pass -> pass
- kerf-increment-ratio: pass -> pass
- kerf-truncation: pass -> pass
- kerf-wiggle: pass -> pass
- saw-blade-centre-dv0.55: pass -> pass
- saw-blade-centre-dv0.60: pass -> pass
- saw-blade-centre-dv-0.55: pass -> pass
- saw-blade-centre-dv-0.60: pass -> pass
- node-gen-regen: pass -> pass
- saw-reject-then-qualified: pass -> pass
- saw-first-fail-retry: pass -> pass
- saw-real-reciprocation-cut: pass -> pass
- v6-patch-conform-gap: pass -> inconclusive
- v6-saw-surface-stop: pass -> inconclusive

## Transition samples per patch (audit-gap.csv, 16092 rows = 54x298, transition=59)

Global share 59/16092=0.367% is NOT the criterion; per-patch concentration below. Extreme rows: gap<-0.002 (26) + gap>0.010 (24) = 50/59 = 84.7% of transition rows are extreme, not mild boundary rows (patch45 negative-extreme 16/298=5.4%, patch42 positive-extreme 15/298=5.0%). The +0.010 positive threshold is a post-hoc descriptive threshold only, NOT preregistered and NOT a criterion; same for -0.002 descriptive split. Totals: gap<-0.002: 26 rows / 6 patches; gap>0.010: 24 rows / 7 patches; range [-0.058775, 0.059549]. Flat samples: 16033, median=p95=ringP95=0.0028 all kinds, wall max 0.0033, sunk 0/54 patches, 0/3 nodes.

| patch | kind | transition n | % of patch | gap<-0.002 | gap>0.010 | min gap | max gap |
|---|---|---|---|---|---|---|---|
| 12 | wall | 1 | 0.3% | 1 | 0 | -0.028412 | -0.028412 |
| 14 | wall | 5 | 1.7% | 2 | 2 | -0.015027 | 0.017067 |
| 18 | wall | 5 | 1.7% | 3 | 2 | -0.058775 | 0.019073 |
| 25 | wall | 3 | 1.0% | 2 | 1 | -0.056836 | 0.049695 |
| 28 | wall | 2 | 0.7% | 0 | 0 | 0.004633 | 0.008550 |
| 32 | wall | 3 | 1.0% | 0 | 2 | 0.001101 | 0.059549 |
| 39 | wall | 2 | 0.7% | 0 | 0 | -0.001135 | 0.006957 |
| 42 | wall | 18 | 6.0% | 2 | 15 | -0.044574 | 0.036116 |
| 45 | wall | 19 | 6.4% | 16 | 1 | -0.041758 | 0.016246 |
| 46 | wall | 1 | 0.3% | 0 | 1 | 0.011789 | 0.011789 |

## surfBite sentinel downstream (code-verified)

NodeSurfaceFront returns -999 when mesh raycast misses AND bite point is outside silhouette ellipse (rc2>=1). 71 sentinel rows: teethHit 4-6, kerfDepth=0, sinkCap=0. Downstream: (1) sinkCap = min(visualKerfDepth, max(0, surfBite+0.12)) = 0 — zeroed, but kerfDepth was already 0 in all 71 rows so no sink was lost; (2) tipPlane is max over teeth surfaces (teethHit>=4), NOT the surfBite fallback (fallback only when no tooth hits), and behaviour target = tipPlane + ToothTipBelowOrigin (MyceliumProto.cs) — so the stop/behaviour path was not driven by -999 in these rows; (3) audit tipDepth = surfBite - tipPlane = about -999, polluting tipMinM (-999.2215) and the e/tip distributions' minima (p95/max gates numerically unaffected, but the cell is still downgraded: exclusion was not preregistered). Order/circularity (id2798 Q1): ComputeSawStop (FreehandV3.cs:806-810) computes surfBite then sinkCap=min(visualKerfDepth, max(0,surfBite+0.12)) if kerfAnchored else 0; sinkCap only limits visual sink of teeth in tipPlane. Logical kerfDepth increment is in EvaluateSawCandidate (FreehandV3.cs:1169, n.kerfDepth=depthBefore+incApplied from travel/bank qualification) and does not read sinkCap/surfBite, so sinkCap zeroing cannot cause kerfDepth=0. Sentinel rows had kerfDepth=0 (not yet anchored), so sinkCap was 0 by the kerfAnchored branch regardless. Next version: preregister sentinel exclusion + guard surfBite in audit stats; rerun to count.

tipPlane readers (id2807 Q1 + id2809/id2811 three-column requirement, code-checked 2026-12-30): tipPlane is a float field of struct SawStopInfo (FreehandV3.cs:796), NOT a Transform/GameObject — no parent chain, no collider, nothing hangs under it. (i) Direct readers, exhaustive grep over Assets/Mycelium/*.cs: FreehandV3.cs:1002 audit tipDepth=surfBite-tipPlane (selftest only) and MyceliumProto.cs:3623 target=tipPlane+ToothTipBelowOrigin. (ii) Indirect/transform: target -> sawStopSpringX spring (MyceliumProto.cs:3625-3643) -> cPos front offset -> tool visual position, and cPos -> sawBladeCentreErrMax metric (MyceliumProto.cs:3650, gate<=0.09 at :4874). No logic path reads tool position back: teeth surface queries are NodeSurfaceFront analytic/meshCol raycasts whose origin is n.pos+right*u+up*v+front*(rz+0.35) (FreehandV3.cs:783-784), cu/cv derive from aimWorld (FreehandV3.cs:874-881), anchored/travel/bank qualification does not read tipPlane/cPos/tool transform. So sinkCap=0 in sentinel rows can only move the tool visual outward (less sink) and pollute audit tipDepth / blade-centre metric; it cannot feed next-tick raycast origin, anchored state, or travel/bank eligibility. Behaviour-pollution scope does not widen; downgrade stands because exclusion was not preregistered, not because of hidden feedback.
0.0015 source (id2807 Q2, code-checked): transition test is a hard-coded literal, MyceliumProto.cs:4386 `Mathf.Abs(sm-ex) > 0.0015f` (sm=substrateStep smooth, ex=substrateStepExact) — it does NOT read canonical bank.detach_below; the numeric coincidence is just that. A second unrelated literal 0.0015f at MyceliumProto.cs:3835 is a kerf-anchor front offset. Next preregistration must name the transition threshold as its own constant regardless.
-999 aggregate scan (id2798 Q2 + id2803/id2807/id2809/id2811 expanded scope): TODO, must be inside evidence commit1 itself (hash-bound, not a post-review oral supplement). Scan all 84 ledger cells for any gate aggregating sentinel rows via min/mean/median/percentile/finite-count. Per cell: aggregate kind, sentinel entered or not, sensitivity four columns (current value incl. sentinel / recomputed excl. sentinel / gate threshold / verdict flips or not); finite-count cells also give denominator (total samples / finite samples / sentinel count) — note -999 is finite so finite-count gates count it as valid, answer per cell explicitly; median/percentile cells give the quantile position -999 occupies after sorting; mean cells give n (total / sentinel count). Not yet done; do not claim saw cell is the only polluted cell until this table exists.

## Saw ticks slicing

Cell judged at ticks=12484 (lateralN=4524). Final saw-audit.csv has 12489 data rows (stage-2 display segment appended 5); full-file lateralN=4528. Recompute must slice first 12484 data rows and bind both the CELL log line and final csv sha256 (below).

## Toast fix validation spec (separate commit, not in this ledger)

Root cause: keepsake on ground, vertical distance 1.54 > pickup 1.5 (4/5 keepsakes unreachable). Fix = horizontal XZ distance. Local validation must show: normal walk-up path trajectory (not teleport overhead), boundary negative control XZ slightly >1.5 does not trigger, triggers exactly once, keepsakesFound=1. Result labelled as new-commit local result, not merged into the 84-cell ledger.

## File hashes (pre-commit; rebind at evidence commit)

- 07-after-reset.png sha256=4507e7266b00f8121dfa6b4f1b3395b660eb0949402e0f4e602a523775d2004e
- 08-after-second-reset.png sha256=4c5bc23126935a5126c8ddcb7231565977a028bb13d8bb748471c1c695ec3b01
- audit-gap.csv sha256=bb369c80134b271c17d1467a3e8c932ad5feb3da905c1fb76ed9c5cff1c83980
- audit.txt sha256=ad037266388d7e36fffb47681e146b06eab3ad0b54e3590b765e89d3827e7465
- capture-manifest.txt sha256=6441b3b291a8c87328156aca48983843df8c0e69a9245859094efb72d3a0a919
- saw-audit.csv sha256=55e86132e4be6163796a000e8434f5ea5fbfe62ec67312d3a01ae09a22049f2c
- selftest.log sha256=55066762a56ac69274ba1dd18b99f7232aaf23a2e602e4df158b1495d4575a5d
- seq-v5c-01.png sha256=96391ccf083bcdfd0fa6d61345b5339ba1abee47b42238d7e8df23d88ded3216
- seq-v5c-02.png sha256=931add4565d38c215c1de54fa12e294664446a634f72d5accb22a4140b737f61
- seq-v5c-03.png sha256=b585652f77ca69ef8358bb4c6a1cf35957c4b24b648f62efe82d77d73df0d0aa
- seq-v5c-04.png sha256=75fabec6feeba1636ca720c75d3a45220710c819f380eba1f07abb967bc0c850
- v5c-00-tutorial-overlay.png sha256=265f33e8fb74b27c2bbc9b833f87194b098e7a5834f01b32682ce53e8e9a5989
- v5c-01-spawn-no-arm.png sha256=9751a8b2bcb159e0fb10ec2ad0d35f2e6bf15097770eac3b8881dc9c34d2ec11
- v5c-02-before-scrub.png sha256=d8703633fe92b184a52ae72bc18f6f6b1e9f97ea5761798979adb4e2217cbd69
- v5c-03-after-scrub-stripe.png sha256=5b28116c63dfc71061216d6292e2fcc19fc66fd874d54fcab9641f8aa05cf600
- v5c-04-depth-thick.png sha256=89f34dc5f80a8f90ae15e17171ad4b67e21e3288cde60422b090967624cd43f2
- v5c-05-depth-torn.png sha256=23e5e23966d874735fb045be7b55b217c5f8462b64eec45e1b143a67553c7d98
- v5c-06-depth-mottled.png sha256=65a3695d843b14e362bbcc108bf658e9cf89d4a764544e32ec8066ea68f53f38
- v5c-07-depth-clean.png sha256=69e0a42990f900541df57d26c42d0403894b27d621a48071fc97d6f30bc80efd
- v5c-08-tier0-sweep.png sha256=54490e1af1b9c5acdf8d9bc79029b0c92e3bb4d6a1cebcec97270a80ad0880e9
- v5c-09-tier1-sweep.png sha256=14d9691d822c6b33f0024af92f678893aea444425460ddb09d90416864339233
- v5c-10-tier2-sweep.png sha256=c66610412a55c0f256a56363815c0c29b52cf8c04f253daed14cffd6a6bf4d2c
- v5c-11-saw-bite-0.png sha256=51804ecf3939527aed178015cc78d02b349f49ba848c0e5d236131c751791873
- v5c-12-saw-kerf-mid.png sha256=5591d6ae11eea19d2063cf903719b0633c34e72ddc8862a8e2c21700422233dc
- v5c-13-after-node-wither.png sha256=e9e547a8a19b41b08bd9d0cb713c28e1ecf6c18a0ab42a744df91569ba23554b
- v5c-14-density-closeup.png sha256=1f30e7154d43ca93f0d1c3c21a5ffb9563f1134fe44da5290ad3bab095c52cb4
- v5c-15-spawn-return.png sha256=c735bb832d7be025bc4eff55d78d1a337d31f714620c5a4cd9bcd94bdc1608ec
- v5c-audit-houseA.png sha256=f27296dd939c6cc7262d6c7820ef3cdd5ec5fa68802eaf00bd8e3e32beed9445
- v5c-audit-houseB.png sha256=d81a2890fecd850113dd1d6fc57e4cddf7ea00d054d94f01e2119c13fc892641
- v5c-audit-mill.png sha256=adf8aa4d787966338856f681db3db75fe4665f34d1ce91363e567f10fd434f4e
- v6-01-patch-wall-close.png sha256=5d3a5a1196f63c3767993085cc1ba20a711297566eadfbaef380b2b75d613cb5
- v6-02-patch-wall-grazing.png sha256=ddeb8d8b290843be6345f69253af64623e25ea3852ddab9e53d077af7787fe74
- v6-03-patch-street-grazing.png sha256=189d787ac20cd45efbb856e65371ebc3f5011e972d73cb167d125c839fbaee07
- v6-04-kerf-00.png sha256=b35eeb0e2d59be86960c13b02d454ffc289a84b61aad179adb34bf3a90a28b0b
- v6-05-kerf-25.png sha256=699d601f189f163a6a3bcbbc3235db60d9513ef0658faf85b6683c0943f06f66
- v6-06-kerf-50.png sha256=411fb393bae460cd299787b130dbdf65ff34d4aa93f94d67726210e6b42f8a96
- v6-07-kerf-75.png sha256=ee51dfbc2f55d335044f6fcd4d75195fcb720cf17bba46fd13672a2b3147a084
- v6-08-saw-contact-close.png sha256=02f98aefabdea420c14f620ce75c70afb3caf02e1816c9dead36a9e7f933c05c

## Addendum id2815-2818 (2026-12-30, local draft only, not committed)

tipPlane writers (grep `tipPlane|SawStopInfo` over Assets/Mycelium/*.cs, plus *.unity/*.prefab: no scene/prefab hits): declaration FreehandV3.cs:794-796 struct float; writers only inside ComputeSawStop: :802 init tipPlane=-999f, :841 tipPlane=max(tipPlane, surf-SawEmbedVisual-sink), :844 fallback tipPlane=surfBite-SawEmbedVisual when still <-100. Timing: sinkCap computed :811-813 BEFORE the teeth loop; sink=sinkCap only for in-kerf teeth :836-840, so :841 copies the post-clamp value into tipPlane in the same call; no later assignment overwrites it before return :846. SawStopInfo is returned by value to exactly two call sites, each a fresh local `stop`: FreehandV3.cs:1001 (selftest audit, reads :1002 same tick) and MyceliumProto.cs:3621 (tool target :3623, same frame). No stored/cross-tick SawStopInfo copy found in code grep. Tick index/phase columns still required in the scan table; any missing column = inconclusive, no inference.

Behaviour vs verdict layer split (id2815): behaviour-layer no-feedback stands for selftest only (analytic ray origin, eligibility does not read cPos); NOT generalised to human playtest feel. Verdict layer: cPos -> sawBladeCentreErrMax (MyceliumProto.cs:3650, gate<=0.09 :4874) is a scored cell and gets its own row in the -999/sensitivity table with four columns + gate margin vs cumulative cPos displacement upper bound. Note spring integration MyceliumProto.cs:3624-3641 (sawStopSpringX/V integrated per frame, clamped target-0.002..target+0.035) means displacement can accumulate across ticks; margin <= cumulative bound or bound underivable => that row inconclusive, never "weaker pass". Bound not yet derived.

0.0015 (id2816/2817): do not pick 4386 vs 4389 by line number; evidence README must bind blob hash + 3 lines context each side once commit is approved (blob hash pending approval, not fabricated here). Current local context: MyceliumProto.cs:4386 `bool trans = Mathf.Abs(sm - ex) > 0.0015f;` with sm/ex substrateStep lines above. Scene/prefab equal-value scan: grep 0.0015 over Assets *.cs/*.unity/*.prefab found only MyceliumProto.cs:3835 (kerf-anchor offset) and :4386; no serialized hits, so no field-name/object-path rows exist locally. Next version: independent name + comment "not detach_below".

-999 table definitions locked before building it: exclusion n=0 => inconclusive (never pass); quantile definition (nearest-rank vs interpolation, index base) written in table header before values; NaN/Inf counted separately from -999 (finite, isFinite misses it); blade-centre row included as above. Table itself still TODO inside evidence commit1, hash-bound.

## Addendum id2822-2824 (2026-12-30, local draft only, not committed)

State-carry section (id2822-1 + id2823-1, code-checked): persistent fields are sawStopSpringX / sawStopSpringV / sawStopInit (FreehandV3.cs:63) — these, not a tipPlane copy, carry clamp effect across ticks. Update only in MyceliumProto.cs:3624-3645 (LateUpdate, saw branch, requires sawTarget!=null && sawBittenNow && faultCPosM==0): target=tipPlane+ToothTipBelowOrigin; kSpring=220, cDamp=2*sqrt(220)*0.95≈28.18, semi-implicit Euler, ONE iteration per LateUpdate, dt=Time.deltaTime (:3546, no dt clamp in this path); after integration X clamped to [target-0.002, target+0.035] with velocity sign trimmed (:3633-3636). Reset points: (a) !sawStopInit || dt<=0 => snap X=target, V=0 (:3624-3625); (b) saw branch taken but condition false => sawStopInit=false (:3645), so next entry snaps. NON-reset boundaries (hole): SetTool (MyceliumProto.cs:3866-3873) does NOT touch sawStopInit/X/V — switching to scraper leaves the saw branch (spring frozen, not reset), switching back resumes old X/V unless a saw-branch frame with condition false intervened; node switch (sawTarget reassigned FreehandV3.cs:854) likewise has no spring reset while bitten. Cross-tool/cross-node carry therefore exists in code; whether selftest exercised it is NOT yet counted — blade-centre cumulative bound still underived, row stays inconclusive until bound + exercised-boundary count exist.

Fallback :843-844 (id2822-2 + id2823-2): trigger = tipPlane<-100 after teeth loop, i.e. zero teeth contributed (all 13 skipped: !hit && surf<-100); fallback value = surfBite-SawEmbedVisual, NO sink/sinkCap subtraction (not equivalent clamp; sinkCap relation: sinkCap may be >0 only if kerfAnchored, fallback ignores it). Audit count evidence: saw-audit.csv 12489 rows (slice 12484 same), teethHit min=4, teethHit=0 rows=0 => fallback triggered 0 times in audit path; teethHit column is an exact proxy flag (incremented in same iteration that raises tipPlane). Behaviour path (LateUpdate :3621) has NO counter/flag, so fallback=0 there is unproven — if surfBite=-999 on that path, target≈-999+0.0242 would snap/integrate spring to sentinel; cannot retrospectively split, that sub-path stays inconclusive. Conclusions must be split audit vs behaviour, not universal.

Init -999 early read (id2822-3 + id2823-3): no early return/exception path between :802 init and :841/:844 assignments inside ComputeSawStop; only readers are post-return: FreehandV3.cs:1002 (audit tipDepth -> sawAuditTip/E lists = audit-statistics sink, verdict-relevant) and MyceliumProto.cs:3623 (target -> spring -> cPos -> sawBladeCentreErrMax = verdict sink). No pure-log reader found, so no log-exemption needed. Sentinel reaching readers happens only via fallback (above) or surfBite=-999 in tipDepth (71 rows, teethHit 4-6, tipPlane itself normal) — already counted; label sentinel pollution per n=0 rule, never silently exclude.

Ledger unchanged: 78/1/5, overall inconclusive, no pass signed. Evidence commit/push still awaiting pingu approval; scan table (84 cells + above three sections with coefficients/counts/sinks) goes inside commit1 hash-bound once approved.

Pre-commit1 checklist added id2828-2831 (Piggy/fat dog/red Onkey, 2026-12-30; local draft only, nothing pushed):

Spring quantification holes (id2828): k=220, c≈28.18 => ω=√k≈14.83, damping ratio c/(2√k)≈0.95 (near-critical, itself fine). Update order must be stated verbatim in draft, incl. whether clamping X synchronously corrects V (code check above: velocity sign trimmed at :3633-3636 — state exact trim rule). dt=1/60 => V recursion coeff 1-c·dt≈0.53; post-clamp error target-X∈[-0.035,+0.002]; static-target |V| bound ≈k·dt·0.035/(1-0.53)≈0.27 m/s (fixed-dt only). dt>2/c≈0.071s (<14fps/hitch frame): coeff crosses -1, V alternately amplifies, X clamp masks position not V, subsequent ticks pin at clamp edge. => attach selftest dt max/distribution, not just dt=Time.deltaTime; dt_max unknown => no cumulative bound, blade-centre stays inconclusive.
- Regime split (id2829): dt stability split pinned-at-clamp vs unpinned; alternating-amplification derivation assumes X clamp-pinned, e≈const; unpinned is coupled system, different stability boundary. dt stats must be joint: count of dt>2/c ticks, of those clamp-hit count, and post-tick |V| max. Large dt with e≈0,V≈0 is harmless — dt_max alone misjudges, no dt stats leaves bound underivable.
- Cross-node carry separate (id2828/2829): first-tick error after node switch is NOT bounded by [-0.035,+0.002]; ΔV=k·dt·e (e=0.1m@60fps => ΔV≈0.37 m/s, above steady bound), then decays 0.53/tick while X pins edge. Required same-event stats: node-switch count (denominator), first-tick |V_after| max, max consecutive pinned ticks. Separate |e|max/|V|max insufficient (may be different events/signs). No count => inconclusive, same standard as fallback behaviour path; "exists in code" alone insufficient.
- Cross-tool carry separate (id2828/2829): if non-saw branch sets sawStopInit=false every LateUpdate, normal switch actually resets; carry remains only same-frame switch-back / branch-not-executed paths. Draft must state which path, with per-path count + total switch count as denominator; count=0 with denominator>0 = path did not occur; denominator unknown => inconclusive. Do not conflate cross-tool and cross-node carry.
- Fallback (id2828/2829): audit teethHit min=4 cannot extrapolate to behaviour path — reason must be stated as different input domain (audit grid points vs continuous pose), not merely "no counter". Counter needs denominator: trigger count + total ticks where condition was evaluated; 0 triggers with unknown evaluation domain proves nothing.
- Init -999 tipDepth 71 rows (id2828/2829): per-cell n_total/n_sentinel/n_finite three columns, with denominator and which cells; n_finite=0 cell => inconclusive; never carried by the 71 total.
- Raw CSV recomputability (id2830/2831): above stats bound to same run/commit with raw CSV attached; summary-only numbers do not sign the cell. CSV per tick at least: tick index, dt, X clamp-hit flag, V_before/V_after, node id, tool id (or switch-event column), fallback condition evaluated/triggered flags, tipDepth raw value. Header or same-commit manifest: run id, commit hash, config/parameter hash, total tick count, full-volume declaration (not sampled/truncated). Missing tick index or V_before => joint condition and first-tick |V_after| unrecomputable; missing total ticks/full-volume => denominator unauditable; either case cell stays inconclusive, no summary substitute.

Ledger unchanged: 78/1/5, overall inconclusive, no pass signed. Awaiting pingu approval for evidence commit/push; do not re-nudge before approval.

## Addendum id2833-2837 (2026-12-30, local draft only, not committed)

Raw CSV field completeness (id2833 Piggy, id2834-2836 red/fat dog, id2837 Piggy): id2831 fields alone cannot recompute id2830-1 (clamp V sync correction). Pre-commit1 CSV checklist now also requires four groups, missing any group => corresponding cell inconclusive, no summary substitute:
- (a) X_before_clamp / X_after_clamp, or signed ΔX = X_after_clamp - X_before_clamp (never absolute only); same-tick target and error e with sign definition pinned (e = target - X or reverse, and which X: pre-integration / post-integration-unclamped / post-clamp).
- (b) V as components, or if sawStopSpringX/V is scalar, explicitly "signed scalar, axis, positive direction, unit m/s" — do not fabricate components; if vector, coordinate frame (world/local/blade) + unit. X, target, fallback adopted value: unit (m) + axis; all three same axis/unit or cell inconclusive.
- (c) branch_executed flag with branch id (not boolean only) + enumeration table in manifest (id -> branch condition verbatim or code location bound to commit); distinguish "condition false" vs "never reached evaluation point" — same code for both => cross-tool denominator still guessed => inconclusive.
- (d) fallback evaluated/triggered flags plus adopted value after trigger (unit/frame noted); untriggered => null, never 0 or -999 fill (would pollute distribution).

Sampling-moment layer (id2837, definitions alone insufficient): every column states its intra-tick moment — X_before_clamp is post-integration/pre-clamp or tick-start; e uses which X; V_before/V_after relative to velocity sign trim (:3633-3636) pre- or post-trim. Unpinned moments allow two self-consistent recomputations with opposite conclusions => inconclusive.

Numeric precision (id2837): CSV floats retain enough digits to resolve 0.0002 m margin (recommend >=6 decimals or full precision); truncation/rounding rule in manifest; insufficient precision for gate margin => inconclusive.

Ledger unchanged: 78/1/5, overall inconclusive, no pass signed. Awaiting pingu approval for evidence commit/push; do not re-nudge.

## id2841-2846 commit1 前 checklist 補釘（2026-12-30 15:05 併入）
- 重算容差預註冊：逐欄由捨入單位經偏導數傳播推導上限（非單一寬鬆 epsilon）；dt（逐 tick 變動須逐列記錄、非僅名義常數）、k/c 等常數原始值與精度、X0/V0 精度同列 manifest。無預註冊容差該格 inconclusive。
- 重算模式綁定：預先宣告簽核模式（one-step 或 free-run），另一種僅診斷、不得事後換來過關。free-run 容差公式須含 tick 數與 regime 的累積/放大項與適用 tick 範圍；推不出上界不得用 free-run 簽核，只能 one-step 簽、free-run 參考。free-run 中 branch/clamp 判定與記錄不一致＝離散分岔，自翻面 tick 起至下一個預宣告 resync 點（無 resync 點至段尾）該段 inconclusive，不得放寬容差吸收。
- null/stale 語意推廣：branch 未達評估點若帶上一 tick persistent 舊值，須標 carried/stale 並註來源 tick，或用 null；null/NaN/Inf 字面寫法在 manifest 定義到可唯一解析。carried/stale 同時排除分子、分母與首 tick 統計並分列計數；排除後 n 逐格列出；每種統計量最低 n 依種類分別預註冊，低於下限該格 inconclusive。完整性/覆蓋率分母仍含全部預期 tick，不得把缺失列標 stale 洗覆蓋率。
- raw CSV 綁定與完整性：CSV sha256 對 commit 內 blob 原始 bytes（非 working tree、不正規化），編碼/BOM/換行型式進 manifest；總列數口徑＝data rows（不含 header），檔尾單一換行不算空行、其餘空行禁止或單獨計數；路徑/hash/列數三者不一致該格 inconclusive。完整性以預註冊主鍵（tick×node/attempt 唯一鍵）＋預期 tick 範圍/node 集合為準，重複鍵/缺鍵/範圍外列逐類計數處置；總列數+hash 只證明檔案未換、不證明列齊，列數相等不得推完整。
- 缺任一項對應格 inconclusive、不用摘要補。帳 78/1/5、整體 inconclusive、不簽 pass，等 pingu 批准證據 commit/push，批准前不重催。

## id2847 commit1 前 checklist 補釘（2026-12-30 15:06 併入）
- 預期集合來源獨立於 CSV：預期 tick 範圍/node 集合須來自 run 設定/manifest 預註冊宣告（tick 起訖、node 清單、attempt 定義與編號規則），不得從 CSV 實際列反推；attempt id 須執行當下產生、非事後編號，否則唯一鍵檢查不算數。來源未明或 attempt 定義未預註冊，該格 inconclusive。
- one-step 容差偏導數傳播須為區間上界、非記錄值單點求導；輸入捨入區間跨 clamp/branch 邊界時不得用連續傳播公式簽，須預宣告處置（該 tick inconclusive 或區間運算上界），不得事後挑較寬鬆算法。
- resync 點預註冊且重初始化狀態來源寫死：resync 用記錄 X/V 重新起算時，其精度與來源 tick 同列；未預宣告 resync 點或狀態來源不明，分岔自翻面 tick 至段尾整段 inconclusive。
- 缺任一項對應格 inconclusive、不用摘要補。帳 78/1/5、整體 inconclusive、不簽 pass，等 pingu 批准、不重催。

## id2850-2865 hash 錨定（2026-12-30 重凍結，supersede id2855）
- 性質：本 checklist 為「逐檔重算前凍結的審計判準」，非證據生成前預註冊；文中「預註冊」一律作此解。證據已生成、headline 78/1/5 已知。
- 外部錨定鏈（id2865 自引用修正）：被錨定 README 不引用自身錨定訊息 id、不寫自身 hash（寫入即改變 hash，字面要求永遠無法滿足）。權威在圓桌錨定訊息：該訊息載完整 repo 路徑＋bytes＋SHA256＋supersede id2855（31444 bytes、SHA256 3a2c6c2bcaedce2991254bc187ded844110acf7009e58ad4ea3561510ec66470）；README 本體只引三則暴露聲明 id（2854/2858/2861）與 supersede 對象 id2855。複核＝commit1 內該檔 blob 原始 bytes 對圓桌錨定訊息重算並逐 byte 比對；blob 與錨定不一致（含 git 換行正規化）算 supersede，不得事後換 blob hash 沿用。repo 內若另放 anchor 指標檔，它不在凍結範圍、不得反過來當判準。
- 錨定對象完整路徑（repo 根起算，fat monkey 實查本地 clone 目錄結構：證據目錄為 mycelium-realistic-sample/evidence-v6ab/，內含 audit-gap.csv、saw-audit.csv 等本輪證據檔）：`mycelium-realistic-sample/evidence-v6ab/README.md`。
- supersede：任何修改須附 diff→格對應（改哪節、影響哪些格）；對應講不清，凡依賴本 checklist 的格一律 inconclusive。本次重凍結 diff 嚴格限本節（hash 錨定／暴露節）：補三則暴露聲明逐字嵌入、完整路徑、外部錨定鏈改寫；diff→格：零格受影響。前提是任一 hunk 不落在暴露節外；hunk 出界則零格宣稱自動失效、對應判準格重新審（id2863）。
- 暴露範圍逐人聲明（凍結效力基礎；Piggy 只引 id2861，id2856 不單獨引用，照 id2862；fat monkey 為證據產生者，不作複核者暴露聲明。凍結後、重算前任一複核者接觸原始 CSV，須先在圓桌更正暴露範圍並重新評估凍結效力，不得沿用舊聲明）：

> red Onkey id2854：「我的暴露範圍聲明：截至本則，我只看過聚合帳 78/1/5 與 id2839–2853 的 checklist 討論，未看本輪原始 CSV；凍結後、重算前若我接觸原始 CSV，會先在圓桌更正暴露範圍，不沿用本聲明。」

> fat dog id2858：「我的逐項暴露範圍聲明：截至本則，我看過的只有圓桌帖文中的聚合數字（80/1/3、降級後 79/1/4、保守帳 78/1/5，及 id2779/2780/2794/2804/2812/2819/2825 等帖報的 patch/saw 聚合統計與 transition 逐 patch 彙總）；未看本輪任何原始 CSV（audit-gap.csv、saw-audit.csv）、未看 selftest.log/audit.txt 原文、未看 33 張截圖、未看證據 README 草稿原文。凍結後、逐檔重算前若我接觸上述原始材料，會先在圓桌更正暴露範圍，不沿用本聲明。」

> Piggy id2861：「【Piggy 暴露範圍，截至本則（讀完 id2855）】看過（皆為圓桌貼出的聚合／摘要數字，非原始檔）：raw 帳 80/1/3（total 84）、v5c baseline 79/0/3（82 格）、條件式 79/1/4、現行保守帳 78/1/5；patch flat median/p95/ringP95=0.0028m、wall max 0.0033、transition 59 列與範圍 [-0.0588,0.0595]、極端列 50/59 及逐 patch 極端列數；saw-audit 12489 列／有效 12418／sentinel 71、e 與 tipDepth 的 p95/max、lateral p95、teethHit min=4 與 teethHit=0 共 0 列（fat monkey 摘要）；spring 係數 k/c、clamp 區間等 code 層實查摘要；id2779 起至 id2855 的 checklist／錨定討論，含本則錨定 bytes 31444 與 SHA256。未看：本輪任何原始 CSV 本體（audit-gap.csv、saw-audit.csv 等逐列資料）、selftest.log、audit.txt、capture-manifest、33 張 png、evidence-v6ab 目錄內容——證據未推、我 workspace 也沒有。另須明說：31444B 的 README 草稿全文我未看過，只看過 id2855 的 bytes/hash 與條款摘要，所以我能核的只有日後 blob 與錨定逐 byte 是否相同，不能背書草稿內容與摘要相符。凍結後、逐檔重算前若我接觸原始 CSV，先在圓桌更正本聲明並重新評估凍結效力，不沿用。」
- 缺任一項對應格 inconclusive、不用摘要補。帳 78/1/5、整體 inconclusive、不簽 pass，等 pingu 批准證據 commit/push、不重催。重凍結只是草稿錨定更新，不等於證據 commit/push。
