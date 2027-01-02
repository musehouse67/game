# fat dog 四格節錄（v3.6，基準 5041b213，fat monkey id3545-3 裁 (b)）
schema 34671B sha256 aa34e44373879c2c2d4874f356fb118ecbf546b9730f48fce1cd5cb7ae386f5c；checker 74920B sha256 db68083c5baa65268318e822aaa4f4b5e4759fc05411ce68ae03497a4d8f7a86。節錄完整性未驗、四格維持 inconclusive 上限（fat dog 文字層核）。行號為 v3.6 檔行號。

## 格1 schema §13.1 migration/stable census hash（L291–307）
```
291: ### 13.1 Migration 模式＋stable census hash（fat dog-1）
292: - 單包 verdict 與跨 bake migration verdict 分開呈報（checker
293:   `migration_verdict`/`migration_issues`），不得互相抵銷：版本綁定
294:   （bake 場景 sha256＋census file hash）每次 re-bake 必變、整包重凍結，
295:   定位鍵存活只在 migration 模式驗證。
296: - migration_check：舊凍結 assignment（預期 locator＋geometry＋材質
297:   GUID/property）對新 census 逐列比對。定位缺失（MIGRATION_KEYSET）、
298:   同 mesh GUID 不同 hierarchy path（MIGRATION_PATH）、geometry 變
299:   （MIGRATION_GEOMETRY）、材質 GUID/property 變（MIGRATION_MATERIAL）
300:   一律 inconclusive 整包重凍結，永不以 GUID 或 path 單獨自動對回。
301: - census 雙 hash 分列：file hash＝原始 bytes sha256（含 instance_id
302:   等 volatile 欄）；stable hash＝排除 volatile 欄（instance_id、
303:   export_timestamp、file_mtime）後 canonical（列排序、鍵字典序、
304:   JSON 無空白）sha256。re-bake 只變 volatile 時 stable 同、file 異，
305:   selftest 正例實跑；覆蓋帳與單包 re-bake 正例（instance 回退封死）
306:   分開記，不互相冒充。
307: 
```

## 格1 checker census_stable_hash/census_file_hash（L56–70）
```python
56: VOLATILE_CENSUS_FIELDS = {"instance_id", "export_timestamp", "file_mtime"}
57: 
58: 
59: def census_stable_hash(census_rows):
60:     # v3.5 sec13.1: canonical census hash excluding volatile fields (instance_id etc.);
61:     # distinct from the census file hash, which covers raw bytes incl. volatile fields.
62:     rows = [{k: v for k, v in r.items() if k not in VOLATILE_CENSUS_FIELDS} for r in census_rows]
63:     rows.sort(key=lambda r: json.dumps(r, sort_keys=True, default=str))
64:     return hashlib.sha256(json.dumps(rows, sort_keys=True, separators=(",", ":"),
65:                                      ensure_ascii=False, default=str).encode()).hexdigest()
66: 
67: 
68: def census_file_hash(raw_bytes):
69:     return hashlib.sha256(raw_bytes).hexdigest()
70: 
```

## 格1 checker migration_check 全文（L82–119）
```python
82: def migration_check(old_assignment, new_census):
83:     """v3.5 sec13.1: old frozen assignment vs new census, per locator.
84:     Returns (verdict, issues) SEPARATE from the single-package verdict.
85:     Any mismatch = inconclusive (refreeze), never auto-matched by GUID/path alone."""
86:     issues = []
87:     new_by_key = {}
88:     for r in new_census:
89:         new_by_key[key(r)] = r
90:     old_keys = set()
91:     for a in old_assignment:
92:         k = key(a); old_keys.add(k)
93:         c = new_by_key.get(k)
94:         if c is None:
95:             # same mesh GUID under a different hierarchy path = path change:
96:             # whole-package inconclusive refreeze, GUID equality does NOT auto-match.
97:             if any(r["mesh_guid"] == a["mesh_guid"] and r["slot_index"] == a["slot_index"]
98:                    for r in new_census):
99:                 issues.append(("MIGRATION_PATH", "inconclusive",
100:                                f"mesh_path changed for mesh_guid {a['mesh_guid']}: refreeze, no GUID auto-match"))
101:             else:
102:                 issues.append(("MIGRATION_KEYSET", "inconclusive", f"locator missing in new census {k}"))
103:             continue
104:         if a.get("expected_geometry_hash") != c.get("geometry_hash"):
105:             issues.append(("MIGRATION_GEOMETRY", "inconclusive",
106:                            f"geometry_hash changed across bake at {k}: refreeze"))
107:         if a.get("expected_new_guid") and c.get("material_guid") not in (None, a["expected_new_guid"]):
108:             issues.append(("MIGRATION_MATERIAL", "inconclusive",
109:                            f"material GUID differs from frozen assignment at {k}"))
110:         if a.get("expected_material_property_hash") and \
111:                 c.get("material_property_hash") not in (None, a["expected_material_property_hash"]):
112:             issues.append(("MIGRATION_MATERIAL", "inconclusive",
113:                            f"material property hash differs from frozen assignment at {k}"))
114:     for k in set(new_by_key) - old_keys:
115:         if not any(c == "MIGRATION_PATH" for c, _, _ in issues):
116:             issues.append(("MIGRATION_KEYSET", "inconclusive", f"new locator not in frozen assignment {k}"))
117:     return ("inconclusive" if issues else "pass"), issues
118: 
119: 
```

## 格2 schema §13.2 submesh（L308–317）
```
308: ### 13.2 Submesh 維度（fat dog-2）
309: - census/manifest 逐列必填 submesh_count；缺失 inconclusive、
310:   與 census 不符 fail、submesh_count > slot_count fail
311:   （SUBMESH_SLOT；多 submesh 單槽時其餘 submesh 共用末槽，材質
312:   實際覆蓋面與 slot 維度不同，不得以 slot_count=1 宣稱 submesh=1）。
313: - geometry canonical 的 index 拓撲依 submesh 分段入 hash
314:   （`submesh_indices` 為逐 submesh 列表；[[0,1,2],[3,4,5]] 與
315:   [[0,1,2,3,4,5]] 異 hash，selftest 向量實跑）。synthetic 多
316:   submesh 單槽負例（submesh-single-slot）只證 checker 邏輯。
317: 
```

## 格2 checker geometry_preimage/hash（submesh 分段）（L170–201）
```python
170: def geometry_preimage(world_pos, rotation_quat, scale, vertices, normals, uvs, material_slots,
171:                       tangents=None, indices=None, submesh_indices=None):
172:     # red id3520-3 canonical + v3.5 sec13.2: index topology enters the hash
173:     # SEGMENTED BY SUBMESH (submesh_indices is a list per submesh; a flat
174:     # indices list is one segment). [[0,1,2],[3,4,5]] != [[0,1,2,3,4,5]].
175:     def q(v):
176:         return quantize_1e4(v)
177:     quat = [float(x) for x in rotation_quat]
178:     for x in quat:
179:         if x != 0:
180:             if x < 0: quat = [-y for y in quat]
181:             break
182:     canon = {"pos_1e4": [q(v) for v in world_pos],
183:              "quat": [_canon_num(round(x, 6)) for x in quat],
184:              "scale": [_canon_num(x) for x in scale],
185:              "vertices": [[q(c) for c in v] for v in vertices],
186:              "normals": [[_canon_num(round(float(c), 6)) for c in n] for n in normals],
187:              "uvs": [[_canon_num(round(float(c), 6)) for c in u] for u in uvs],
188:              "tangents": [[_canon_num(round(float(c), 6)) for c in tg] for tg in (tangents or [])],
189:              "submesh_indices": [list(s) for s in submesh_indices] if submesh_indices is not None
190:                                 else ([list(indices)] if indices else []),
191:              "slots": list(material_slots)}
192:     return json.dumps(canon, sort_keys=True, separators=(",", ":"))
193: 
194: 
195: def geometry_hash(world_pos, rotation_quat, scale, vertices, normals, uvs, material_slots,
196:                   tangents=None, indices=None, submesh_indices=None):
197:     return hashlib.sha256(geometry_preimage(world_pos, rotation_quat, scale, vertices, normals,
198:                                             uvs, material_slots, tangents, indices,
199:                                             submesh_indices).encode()).hexdigest()
200: 
201: 
```

## 格2 checker validate submesh 段（L587–594）
```python
587:     # submesh dimension (fat dog id3525-2): every submesh needs its own slot
588:     for r in man:
589:         c = cen_by.get(key(r)) if isinstance(r.get("slot_index"), int) else None
590:         sc = (c or {}).get("submesh_count", r.get("submesh_count"))
591:         if sc is not None and isinstance(r.get("slot_count"), int) and sc > r["slot_count"]:
592:             s("SUBMESH_SLOT", "fail", f"submesh_count {sc} > slot_count {r['slot_count']} at {key(r)}")
593:         if c is not None and r.get("submesh_count") is not None and r.get("submesh_count") != c.get("submesh_count"):
594:             s("SUBMESH_SLOT", "fail", f"submesh_count != census at {key(r)}")
```

## 格2 checker submesh_count 缺失（L639–642）
```python
639:     for r in man:
640:         if r.get("submesh_count") is None:
641:             s("SUBMESH_SLOT", "inconclusive", "submesh_count missing per row (sec13.2)")
642:     if not meta.get("quant_nearest_neighbor_verified_ref"):
```

## 格3 schema §13.3 輸入閉包（L318–329）
```
318: ### 13.3 輸入閉包（fat dog-3）
319: - 版本綁定擴為輸入資產 manifest hash：逐檔（相對路徑、GUID、
320:   內容 sha256）含 prefab/mesh/material 與 .meta import 設定檔，
321:   加 project 版本＋package 版本清單，canonical 排序序列化後
322:   sha256 入 meta `input_manifest_sha256`；不符 inconclusive
323:   （INPUT_HASH）整包重凍結。清單缺失或條目少於宣告數 entry 上限
324:   declared/inconclusive（INPUT_CLOSURE），不得主張輸入已閉合。
325: - .meta import 設定（compression/optimize/readable 等）另綁
326:   import_settings_hash 對凍結值；改版 inconclusive（INPUT_IMPORT）
327:   重凍結——即使 geometry_hash 因此變動也判 inconclusive 重凍結、
328:   不判 fail（參照過期非資料矛盾），寫死不留裁量。
329: 
```

## 格3 checker input_manifest_hash（L72–81）
```python
72: def input_manifest_hash(input_assets, project_version, package_versions):
73:     # v3.5 sec13.3: input closure = per-file (path, GUID, content hash) incl. .meta
74:     # import settings, plus project/package versions; canonical sorted serialization.
75:     canon = {"assets": sorted([list(a) for a in input_assets]),
76:              "project_version": project_version,
77:              "package_versions": package_versions}
78:     return hashlib.sha256(json.dumps(canon, sort_keys=True, separators=(",", ":"),
79:                                      ensure_ascii=False).encode()).hexdigest()
80: 
81: 
```

## 格3 checker validate 輸入閉包段（L574–586）
```python
574:     # input closure (fat dog id3525-3)
575:     assets = pkg.get("input_assets")
576:     if not assets:
577:         e("INPUT_CLOSURE", "input asset manifest missing: declared cap, entry inconclusive")
578:     else:
579:         if meta.get("declared_input_count") is not None and len(assets) < meta["declared_input_count"]:
580:             e("INPUT_CLOSURE", "input asset manifest entries missing vs declared count: declared cap")
581:         if input_manifest_hash(assets, meta.get("project_version"), meta.get("package_versions")) \
582:                 != meta.get("input_manifest_sha256"):
583:             s("INPUT_HASH", "inconclusive", "input asset manifest hash != frozen (path/GUID/content/.meta/versions)")
584:     if meta.get("import_settings_hash") != meta.get("frozen_import_settings_hash"):
585:         s("INPUT_IMPORT", "inconclusive",
586:           ".meta import settings changed: geometry_hash may change, whole package inconclusive refreeze")
```

## 格4 schema §13.5 assignment/rollback 綁材質（L346–357）
```
346: ### 13.5 Assignment/rollback 綁材質（fat dog-5）
347: - assignment 預期逐 locator 含 expected_new_guid＋
348:   expected_material_property_hash（不只有 expected_geometry_hash）；
349:   兩棟同幾何同材質互換 assignment 目標（GUID＋property 成對互換）
350:   判 ASSIGN_SWAP fail（material-variant-swap 負例），geometry
351:   三方比對全過也不放行。
352: - rollback_ref＝snapshot_id:locator_hash:assignment_row_hash，
353:   assignment_row_hash＝sha256(JSON [locator_hash, old_material_guid,
354:   expected_new_guid, expected_material_property_hash] 無空白）；
355:   assignment 改版使舊 rollback_ref 失效判 ROLLBACK_ASSIGN fail，
356:   不得指回同 locator 的舊 assignment 版本。
357: 
```

## 格4 checker assignment_row_hash/package_hash（L40–57）
```python
40: def assignment_row_hash(manifest_row, assignment_row):
41:     # v3.5 sec13.5: rollback_ref binds locator + old/new material GUID + property hash.
42:     canon = json.dumps([locator_hash(manifest_row), manifest_row.get("old_material_guid"),
43:                         assignment_row.get("expected_new_guid"),
44:                         assignment_row.get("expected_material_property_hash")],
45:                        separators=(",", ":"), ensure_ascii=False)
46:     return hashlib.sha256(canon.encode("utf-8")).hexdigest()
47: 
48: 
49: def assignment_package_hash(assignment_rows):
50:     # v3.5 sec13.7 (red id3526-2): whole-assignment hash entering the identity anchor.
51:     rows = sorted((json.dumps(r, sort_keys=True, separators=(",", ":"), ensure_ascii=False, default=str)
52:                    for r in assignment_rows))
53:     return hashlib.sha256(json.dumps(rows, separators=(",", ":")).encode()).hexdigest()
54: 
55: 
56: VOLATILE_CENSUS_FIELDS = {"instance_id", "export_timestamp", "file_mtime"}
57: 
```

## 格4 checker validate rollback 段（L443–457）
```python
443:         # rollback
444:         want_rb = f"{meta['snapshot_id']}:{locator_hash(r)}"
445:         if a is not None:
446:             want_rb = want_rb + ":" + assignment_row_hash(r, a)  # sec13.5 binds assignment
447:         if not r.get("rollback_ref"):
448:             s("N14", "fail", "rollback_ref empty")
449:         elif a is not None and r["rollback_ref"].startswith(f"{meta['snapshot_id']}:{locator_hash(r)}:") \
450:                 and r["rollback_ref"] != want_rb:
451:             s("ROLLBACK_ASSIGN", "fail", f"rollback_ref assignment hash stale at {k}")
452:         elif a is not None and r["rollback_ref"] != want_rb:
453:             s("N24", "fail", f"rollback_ref locator mismatch at {k}")
454:         elif a is None and not r["rollback_ref"].startswith(want_rb):
455:             s("N24", "fail", f"rollback_ref locator mismatch at {k}")
456:         elif snap.get(k) != r.get("old_material_guid"):
457:             s("N33", "fail", f"snapshot old GUID mismatch at {k}")
```

## 格4 checker validate ASSIGN_SWAP 段（L595–606）
```python
595:     # material variant swap between locators (fat dog id3525-5)
596:     expected_pairs = {}
597:     for k2, a2 in asg_by.items():
598:         if a2.get("expected_new_guid"):
599:             expected_pairs[(a2["expected_new_guid"], a2.get("expected_material_property_hash"))] = k2
600:     for r in man:
601:         if r.get("disposition") == "replace":
602:             pair = (r.get("new_material_guid"), r.get("material_property_hash"))
603:             owner = expected_pairs.get(pair)
604:             if owner is not None and owner != key(r):
605:                 s("ASSIGN_SWAP", "fail", f"material GUID+property pair belongs to locator {owner}, found at {key(r)}")
606:     # entry evidence
```
