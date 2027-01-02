# Scene-entry leaf diff v1（id3674-1／id3675-2a，機械生成）

來源（獨立於 adapter allowlist）：凍結 checker 121373B sha256 5bf6eb19ae51c850f5374cb74b98796b795a70fea2d873479791ff51c03f5395 的 synthetic_package() 結構走訪 ＋ checker 原始碼 AST .get()/[] 欄位名掃描。adapter 型別表是被查對象，不是枚舉來源。生成函數：adapter schema_leaf_diff()，探針 schema-leaf-diff-independent 鎖 uncovered=[] 且 checker_only_unclassified=[]。

計數（僅索引，逐路徑表在下）：synthetic leaves 167、covered 167、uncovered 0、adapter-only typed 45、passthrough 5、checker AST field names 134、checker-only classified 14、checker-only unclassified 0、allowlist-only names 19。

## 1. Synthetic leaves 逐路徑（凍結 checker 枚舉 → 型別表處置）

- `assignment[].expected_disposition` — typed
- `assignment[].expected_geometry_hash` — typed
- `assignment[].expected_material_property_hash` — typed
- `assignment[].expected_new_guid` — typed
- `assignment[].instance_id` — typed
- `assignment[].mesh_guid` — typed
- `assignment[].mesh_path` — typed
- `assignment[].sibling_chain` — typed
- `assignment[].slot_index` — typed
- `bake.artifact_file_hashes` — passthrough: pair-list checked in _precheck_types
- `bake.artifact_hash` — typed
- `bake.artifact_list_reconciled_ref` — typed
- `bake.baked` — typed
- `bake.condition_domain` — typed
- `bake.condition_domain_verified_ref` — typed
- `bake.denominator` — typed
- `bake.denominator_verified_ref` — typed
- `bake.frozen_artifact_hash` — typed
- `bake.generator_commit` — typed
- `bake.params_hash` — typed
- `bake.renderer_count` — typed
- `bake.reopen_id_stable` — typed
- `bake.seed` — typed
- `bake.unity_version` — typed
- `census[].all_one_flag` — typed
- `census[].building` — typed
- `census[].category` — typed
- `census[].geometry_hash` — typed
- `census[].instance_id` — typed
- `census[].material_guid` — typed
- `census[].mesh_guid` — typed
- `census[].mesh_path` — typed
- `census[].old_material_guid` — typed
- `census[].renderer_type` — typed
- `census[].sibling_chain` — typed
- `census[].sibling_index` — typed
- `census[].slot_count` — typed
- `census[].slot_index` — typed
- `census[].submesh_count` — typed
- `census[].uv_channel` — typed
- `census[].uv_present` — typed
- `evidence.compile` — typed
- `evidence.fps` — typed
- `evidence.restore_drill.baseline_hash` — typed
- `evidence.restore_drill.synthetic` — typed
- `evidence.visual` — typed
- `exclusion_rows[].category` — typed
- `exclusion_rows[].mesh_guid` — typed
- `exclusion_rows[].mesh_path` — typed
- `exclusion_rows[].sibling_chain` — typed
- `exclusion_rows[].slot_index` — typed
- `exempt_list[].evidence_ref` — typed
- `exempt_list[].exempt_reason` — typed
- `exempt_list[].instance_id` — typed
- `exempt_list[].mesh_guid` — typed
- `exempt_list[].mesh_path` — typed
- `exempt_list[].sibling_chain` — typed
- `exempt_list[].slot_index` — typed
- `frozen_hashes.assignment_sha256` — typed
- `frozen_hashes.census_sha256` — typed
- `frozen_hashes.exempt_list_sha256` — typed
- `frozen_hashes.registry_sha256` — typed
- `geometry_samples[]` — typed
- `input_assets[][]` — typed
- `known_revisions[]` — typed
- `manifest[].all_one_flag` — typed
- `manifest[].building` — typed
- `manifest[].category` — typed
- `manifest[].density_reason` — typed
- `manifest[].disposition` — typed
- `manifest[].exempt_evidence_ref` — typed
- `manifest[].exempt_reason` — typed
- `manifest[].geometry_hash` — typed
- `manifest[].instance_id` — typed
- `manifest[].material_class` — typed
- `manifest[].material_guid` — typed
- `manifest[].material_property_hash` — typed
- `manifest[].mesh_guid` — typed
- `manifest[].mesh_path` — typed
- `manifest[].new_material_guid` — typed
- `manifest[].old_material_guid` — typed
- `manifest[].renderer_type` — typed
- `manifest[].rollback_ref` — typed
- `manifest[].sibling_chain` — typed
- `manifest[].sibling_index` — typed
- `manifest[].slot_count` — typed
- `manifest[].slot_index` — typed
- `manifest[].source_ref` — typed
- `manifest[].submesh_count` — typed
- `manifest[].texel_density_target` — typed
- `manifest[].uv_channel` — typed
- `manifest[].uv_present` — typed
- `manifest[].uv_reason` — typed
- `manifest[].uv_source` — typed
- `meta.anchor_package_kind` — typed
- `meta.anchor_run_id` — typed
- `meta.assignment_anchor.assignment_sha256` — typed
- `meta.assignment_anchor.census_sha256` — typed
- `meta.assignment_anchor.frozen_at_roundtable_id` — typed
- `meta.assignment_anchor.frozen_by` — typed
- `meta.assignment_external_freeze_ref` — typed
- `meta.assignment_sha256` — typed
- `meta.baseline_scene_revision` — typed
- `meta.building_count` — typed
- `meta.category_counts.*` — typed (map value)
- `meta.census_count_unit` — typed
- `meta.census_id` — typed
- `meta.census_independence` — typed
- `meta.census_independence_verified_ref` — typed
- `meta.census_producer` — typed
- `meta.census_sha256` — typed
- `meta.census_tool` — typed
- `meta.census_tool_version` — typed
- `meta.census_total` — typed
- `meta.declared_input_count` — typed
- `meta.declared_manifest_sha256` — typed
- `meta.entry_route_verified` — typed
- `meta.exclusion_counts.*` — typed (map value)
- `meta.exclusion_keys_sha256` — typed
- `meta.exempt_list_sha256` — typed
- `meta.exporter_version` — typed
- `meta.freeze_anchor_ids.*` — typed (map value)
- `meta.frozen_category_counts.*` — typed (map value)
- `meta.frozen_import_settings_hash` — typed
- `meta.geometry_samples_bound_ref` — typed
- `meta.import_settings_hash` — typed
- `meta.input_closure_verified_ref` — typed
- `meta.input_manifest_sha256` — typed
- `meta.manifest_declared_roundtable_id` — typed
- `meta.manifest_sha256` — typed
- `meta.package_kind` — typed
- `meta.package_versions.*` — typed (map value)
- `meta.project_version` — typed
- `meta.quant_nearest_neighbor_verified_ref` — typed
- `meta.registry_sha256` — typed
- `meta.run_id` — typed
- `meta.runtime_commit` — typed
- `meta.scene_hash` — typed
- `meta.scene_hash_kind` — typed
- `meta.slot_dimension_verified` — typed
- `meta.snapshot_id` — typed
- `meta.snapshot_revision` — typed
- `meta.snapshot_sha256` — typed
- `reachable_evidence[]` — typed
- `registry[].asset_path` — typed
- `registry[].guid` — typed
- `registry[].material_class` — typed
- `run_ids.assignment` — typed
- `run_ids.census` — typed
- `run_ids.evidence` — typed
- `run_ids.exempt_list` — typed
- `run_ids.manifest` — typed
- `run_ids.registry` — typed
- `run_ids.snapshot` — typed
- `snapshot_rows[].instance_id` — typed
- `snapshot_rows[].mesh_guid` — typed
- `snapshot_rows[].mesh_path` — typed
- `snapshot_rows[].old_material_guid` — typed
- `snapshot_rows[].sibling_chain` — typed
- `snapshot_rows[].slot_index` — typed
- `snapshot_sha256_actual` — typed
- `synthetic` — typed
- `texel_rows[].mesh_guid` — typed
- `texel_rows[].mesh_path` — typed
- `texel_rows[].sibling_chain[]` — typed
- `texel_rows[].slot_index` — typed
- `texel_rows[].texel_density_target` — typed

## 2. Adapter-only typed leaves（synthetic 無此列、仍入表）

含 optional 欄（census_complete、volatile 兩欄）、geometry_*、migration 兩列、free-form map 本體；逐路徑：

- `census[].export_timestamp` — typed
- `census[].file_mtime` — typed
- `geometry_slots[]` — typed
- `geometry_vectors[].normals` — typed
- `geometry_vectors[].pos` — typed
- `geometry_vectors[].quat` — typed
- `geometry_vectors[].scale` — typed
- `geometry_vectors[].slots` — typed
- `geometry_vectors[].tangents` — typed
- `geometry_vectors[].uvs` — typed
- `meta.category_counts` — typed
- `meta.census_complete` — typed
- `meta.exclusion_counts` — typed
- `meta.freeze_anchor_ids` — typed
- `meta.frozen_category_counts` — typed
- `meta.package_versions` — typed
- `migration.new_census[].all_one_flag` — typed
- `migration.new_census[].building` — typed
- `migration.new_census[].category` — typed
- `migration.new_census[].export_timestamp` — typed
- `migration.new_census[].file_mtime` — typed
- `migration.new_census[].geometry_hash` — typed
- `migration.new_census[].instance_id` — typed
- `migration.new_census[].material_guid` — typed
- `migration.new_census[].material_property_hash` — typed
- `migration.new_census[].mesh_guid` — typed
- `migration.new_census[].mesh_path` — typed
- `migration.new_census[].old_material_guid` — typed
- `migration.new_census[].renderer_type` — typed
- `migration.new_census[].sibling_chain` — typed
- `migration.new_census[].sibling_index` — typed
- `migration.new_census[].slot_count` — typed
- `migration.new_census[].slot_index` — typed
- `migration.new_census[].submesh_count` — typed
- `migration.new_census[].uv_channel` — typed
- `migration.new_census[].uv_present` — typed
- `migration.old_assignment[].expected_disposition` — typed
- `migration.old_assignment[].expected_geometry_hash` — typed
- `migration.old_assignment[].expected_material_property_hash` — typed
- `migration.old_assignment[].expected_new_guid` — typed
- `migration.old_assignment[].instance_id` — typed
- `migration.old_assignment[].mesh_guid` — typed
- `migration.old_assignment[].mesh_path` — typed
- `migration.old_assignment[].sibling_chain` — typed
- `migration.old_assignment[].slot_index` — typed

## 3. Passthrough（附理由，子欄 typed）

- `bake.artifact_file_hashes` — pair-list checked in _precheck_types
- `evidence.restore_drill` — shape-checked in _precheck_types (dict/bool)
- `meta.assignment_anchor` — nested object, fields typed in _precheck_types
- `migration.new_census` — rows checked as census rows
- `migration.old_assignment` — rows checked as assignment rows

## 4. Checker-only AST 欄位名（逐名分類）

- `declared_cap_codes` — checker result key, not an input leaf
- `entry_issues` — checker result key, not an input leaf
- `entry_ready` — checker result key, not an input leaf
- `entry_ready_bool` — checker result key, not an input leaf
- `exit_entry` — checker result key, not an input leaf
- `exit_overall` — checker result key, not an input leaf
- `exit_schema` — checker result key, not an input leaf
- `migration_issues` — checker result key, not an input leaf
- `migration_verdict` — checker result key, not an input leaf
- `overall_verdict` — checker result key, not an input leaf
- `schema_consistent` — checker result key, not an input leaf
- `schema_issues` — checker result key, not an input leaf
- `texel` — checker-internal dict; adapter encoding is texel_rows
- `verts` — checker-internal geometry_preimage kw, not a package leaf

未分類 checker-only：（無）

## 5. Allowlist-only 欄位名（checker AST 未以 .get()/[] 引用）

此類欄 checker 可能以其他方式消費或不消費；adapter 仍 typed，不宣稱 checker 已判：

- `asset_path`
- `building`
- `category_counts`
- `census_count_unit`
- `census_independence_verified_ref`
- `census_producer`
- `census_tool`
- `census_tool_version`
- `compile`
- `exempt_list_sha256`
- `export_timestamp`
- `file_mtime`
- `fps`
- `registry_sha256`
- `renderer_type`
- `snapshot`
- `tangents`
- `texel_rows`
- `visual`

帳 78/1/5、整體 inconclusive、不簽 pass、gate 未釋放。

