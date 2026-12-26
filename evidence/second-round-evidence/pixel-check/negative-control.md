# 負對照（red id1794e，commit 前）

同一解碼器 Pillow 10.2.0（numpy 1.26.4），同一比對式
（maxAbsDiff / differingElements，同 pixel_check.py）：取
`stripped/ground_ao.jpg`（sha256 `8bb16df97c35cd50de0ad2a290151e3c744e1011006c9f37bc392a52bd1e6e8f`）解碼陣列，
複製後改 1 像素（[0,0] channel 0：246 → 9）再比對。

- 未改對照：maxAbsDiff=0，
  differingElements=0
- 改 1 像素：maxAbsDiff=237，
  differingElements=1，
  differingPixels=1
- 結論：比對抓到 diff>0（detected=true）。
  全欄位見 negative-control.json。未產資產 bytes 進 repo（fixture 僅記憶體陣列）。

可重跑（在 pixel-check/ 目錄；script sha256 `804ec8fb091d71978a7af3eafbf5ee81def5d5e7ca94f52c4f9f2f09e0871ee2`）：

```python
import hashlib, io, json
from pathlib import Path
import numpy as np
from PIL import Image
src = Path("stripped/ground_ao.jpg"); data = src.read_bytes()
im = Image.open(io.BytesIO(data)); im.load()
a = np.asarray(im).copy(); b = a.copy()
orig = int(b[0,0,0]); b[0,0,0] = 255-orig if orig != 127 else 128
print("identical:", int(np.abs(a.astype(np.int32)-a.astype(np.int32)).max()), int(np.count_nonzero(a!=a)))
print("mutated:", int(np.abs(a.astype(np.int32)-b.astype(np.int32)).max()), int(np.count_nonzero(a!=b)))
```
