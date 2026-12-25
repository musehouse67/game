# r7 negative tests (9 cases incl dRB mean=12 median=0) (tools/r6-negative-tests.py vs signed tools/r6-measure.py)

| case | exit code | output summary | expected |
|---|---|---|---|
| dRB mean<8, median>0 fails | 0 | dRB_mean=4.0 dRB_median=4.0 pass=False | OK |
| dRB mean=8 boundary passes mean rule | 0 | dRB_mean=8.0 pass=True | OK |
| even-sample median = mean of central two | 0 | dRB_median=13.0 (expect 13) | OK |
| dRB mean=12, median=0 fails (id571) | 0 | dRB_mean=12.0 dRB_median=0.0 pass=False | OK |
| sampling_side != both rejected | 1 | ValueError: s0: sampling_side must be 'both' (ART-BIBLE:112, id560), got left | OK |
| offsets label-swapped 32/16 rejected | 1 | ValueError: s0: blackdot inner-edge offsets protocol-fixed 16/32, got (32, 16) (id556; cannot fit = unmeasured | OK |
| blackdot width != 32 rejected | 1 | ValueError: s0: blackdot width protocol-fixed 32 (id560/563), got 16 | OK |
| platform band out of bounds = unmeasured (no clip) | 0 | unmeasured=True pass=False | OK |
| illegal coordinate outside image rejected | 1 | ValueError: illegal line coordinate [-5, 200] outside 1920x1080 (id592) | OK |
NEGATIVE_TESTS: ALL OK
