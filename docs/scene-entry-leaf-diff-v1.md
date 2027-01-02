# scene-entry leaf diff v1 (id3674-1 / id3675, mechanical)
# enumeration source: FROZEN checker only, never the adapter
#   allowlist/type table (those are the checked side).
# checker: 121373B sha256 5bf6eb19ae51c850f5374cb74b98796b795a70fea2d873479791ff51c03f5395
# sources: synthetic_package = runtime dict-key leaf paths in
#   the frozen synthetic package; ast-get/ast-pop/ast-subscript/
#   ast-in = string constants in field-access positions in the
#   frozen checker source (AST). False-positive rule: candidate
#   must be identifier-shaped ^[A-Za-z_][A-Za-z0-9_]*$; all
#   other string constants are excluded by construction, and
#   identifier-shaped non-fields must be classified per-name
#   below or they count as unclassified.
# limits: synthetic walk sees only paths present in the
#   synthetic example; AST names are bare names, not paths;
#   dynamic access (variable keys, .items() loops) and the
#   schema prose are not enumerated. Absence here is not proof
#   a field is unconsumed; presence is not proof it is judged.
# counts: synthetic=167 covered=167 uncovered=0 ast_names=137 checker_only_classified=17 checker_only_unclassified=0 adapter_only_typed=46 passthrough=5 allowlist_only_names=20
## synthetic leaves: path <TAB> disposition <TAB> source
assignment[].expected_disposition	typed	synthetic_package
assignment[].expected_geometry_hash	typed	synthetic_package
assignment[].expected_material_property_hash	typed	synthetic_package
assignment[].expected_new_guid	typed	synthetic_package
assignment[].instance_id	typed	synthetic_package
assignment[].mesh_guid	typed	synthetic_package
assignment[].mesh_path	typed	synthetic_package
assignment[].sibling_chain	typed	synthetic_package
assignment[].slot_index	typed	synthetic_package
bake.artifact_file_hashes	passthrough: pair-list checked in _precheck_types	synthetic_package
bake.artifact_hash	typed	synthetic_package
bake.artifact_list_reconciled_ref	typed	synthetic_package
bake.baked	typed	synthetic_package
bake.condition_domain	typed	synthetic_package
bake.condition_domain_verified_ref	typed	synthetic_package
bake.denominator	typed	synthetic_package
bake.denominator_verified_ref	typed	synthetic_package
bake.frozen_artifact_hash	typed	synthetic_package
bake.generator_commit	typed	synthetic_package
bake.params_hash	typed	synthetic_package
bake.renderer_count	typed	synthetic_package
bake.reopen_id_stable	typed	synthetic_package
bake.seed	typed	synthetic_package
bake.unity_version	typed	synthetic_package
census[].all_one_flag	typed	synthetic_package
census[].building	typed	synthetic_package
census[].category	typed	synthetic_package
census[].geometry_hash	typed	synthetic_package
census[].instance_id	typed	synthetic_package
census[].material_guid	typed	synthetic_package
census[].mesh_guid	typed	synthetic_package
census[].mesh_path	typed	synthetic_package
census[].old_material_guid	typed	synthetic_package
census[].renderer_type	typed	synthetic_package
census[].sibling_chain	typed	synthetic_package
census[].sibling_index	typed	synthetic_package
census[].slot_count	typed	synthetic_package
census[].slot_index	typed	synthetic_package
census[].submesh_count	typed	synthetic_package
census[].uv_channel	typed	synthetic_package
census[].uv_present	typed	synthetic_package
evidence.compile	typed	synthetic_package
evidence.fps	typed	synthetic_package
evidence.restore_drill.baseline_hash	typed	synthetic_package
evidence.restore_drill.synthetic	typed	synthetic_package
evidence.visual	typed	synthetic_package
exclusion_rows[].category	typed	synthetic_package
exclusion_rows[].mesh_guid	typed	synthetic_package
exclusion_rows[].mesh_path	typed	synthetic_package
exclusion_rows[].sibling_chain	typed	synthetic_package
exclusion_rows[].slot_index	typed	synthetic_package
exempt_list[].evidence_ref	typed	synthetic_package
exempt_list[].exempt_reason	typed	synthetic_package
exempt_list[].instance_id	typed	synthetic_package
exempt_list[].mesh_guid	typed	synthetic_package
exempt_list[].mesh_path	typed	synthetic_package
exempt_list[].sibling_chain	typed	synthetic_package
exempt_list[].slot_index	typed	synthetic_package
frozen_hashes.assignment_sha256	typed	synthetic_package
frozen_hashes.census_sha256	typed	synthetic_package
frozen_hashes.exempt_list_sha256	typed	synthetic_package
frozen_hashes.registry_sha256	typed	synthetic_package
geometry_samples[]	typed	synthetic_package
input_assets[][]	typed	synthetic_package
known_revisions[]	typed	synthetic_package
manifest[].all_one_flag	typed	synthetic_package
manifest[].building	typed	synthetic_package
manifest[].category	typed	synthetic_package
manifest[].density_reason	typed	synthetic_package
manifest[].disposition	typed	synthetic_package
manifest[].exempt_evidence_ref	typed	synthetic_package
manifest[].exempt_reason	typed	synthetic_package
manifest[].geometry_hash	typed	synthetic_package
manifest[].instance_id	typed	synthetic_package
manifest[].material_class	typed	synthetic_package
manifest[].material_guid	typed	synthetic_package
manifest[].material_property_hash	typed	synthetic_package
manifest[].mesh_guid	typed	synthetic_package
manifest[].mesh_path	typed	synthetic_package
manifest[].new_material_guid	typed	synthetic_package
manifest[].old_material_guid	typed	synthetic_package
manifest[].renderer_type	typed	synthetic_package
manifest[].rollback_ref	typed	synthetic_package
manifest[].sibling_chain	typed	synthetic_package
manifest[].sibling_index	typed	synthetic_package
manifest[].slot_count	typed	synthetic_package
manifest[].slot_index	typed	synthetic_package
manifest[].source_ref	typed	synthetic_package
manifest[].submesh_count	typed	synthetic_package
manifest[].texel_density_target	typed	synthetic_package
manifest[].uv_channel	typed	synthetic_package
manifest[].uv_present	typed	synthetic_package
manifest[].uv_reason	typed	synthetic_package
manifest[].uv_source	typed	synthetic_package
meta.anchor_package_kind	typed	synthetic_package
meta.anchor_run_id	typed	synthetic_package
meta.assignment_anchor.assignment_sha256	typed	synthetic_package
meta.assignment_anchor.census_sha256	typed	synthetic_package
meta.assignment_anchor.frozen_at_roundtable_id	typed	synthetic_package
meta.assignment_anchor.frozen_by	typed	synthetic_package
meta.assignment_external_freeze_ref	typed	synthetic_package
meta.assignment_sha256	typed	synthetic_package
meta.baseline_scene_revision	typed	synthetic_package
meta.building_count	typed	synthetic_package
meta.category_counts.*	typed	synthetic_package
meta.census_count_unit	typed	synthetic_package
meta.census_id	typed	synthetic_package
meta.census_independence	typed	synthetic_package
meta.census_independence_verified_ref	typed	synthetic_package
meta.census_producer	typed	synthetic_package
meta.census_sha256	typed	synthetic_package
meta.census_tool	typed	synthetic_package
meta.census_tool_version	typed	synthetic_package
meta.census_total	typed	synthetic_package
meta.declared_input_count	typed	synthetic_package
meta.declared_manifest_sha256	typed	synthetic_package
meta.entry_route_verified	typed	synthetic_package
meta.exclusion_counts.*	typed	synthetic_package
meta.exclusion_keys_sha256	typed	synthetic_package
meta.exempt_list_sha256	typed	synthetic_package
meta.exporter_version	typed	synthetic_package
meta.freeze_anchor_ids.*	typed	synthetic_package
meta.frozen_category_counts.*	typed	synthetic_package
meta.frozen_import_settings_hash	typed	synthetic_package
meta.geometry_samples_bound_ref	typed	synthetic_package
meta.import_settings_hash	typed	synthetic_package
meta.input_closure_verified_ref	typed	synthetic_package
meta.input_manifest_sha256	typed	synthetic_package
meta.manifest_declared_roundtable_id	typed	synthetic_package
meta.manifest_sha256	typed	synthetic_package
meta.package_kind	typed	synthetic_package
meta.package_versions.*	typed	synthetic_package
meta.project_version	typed	synthetic_package
meta.quant_nearest_neighbor_verified_ref	typed	synthetic_package
meta.registry_sha256	typed	synthetic_package
meta.run_id	typed	synthetic_package
meta.runtime_commit	typed	synthetic_package
meta.scene_hash	typed	synthetic_package
meta.scene_hash_kind	typed	synthetic_package
meta.slot_dimension_verified	typed	synthetic_package
meta.snapshot_id	typed	synthetic_package
meta.snapshot_revision	typed	synthetic_package
meta.snapshot_sha256	typed	synthetic_package
reachable_evidence[]	typed	synthetic_package
registry[].asset_path	typed	synthetic_package
registry[].guid	typed	synthetic_package
registry[].material_class	typed	synthetic_package
run_ids.assignment	typed	synthetic_package
run_ids.census	typed	synthetic_package
run_ids.evidence	typed	synthetic_package
run_ids.exempt_list	typed	synthetic_package
run_ids.manifest	typed	synthetic_package
run_ids.registry	typed	synthetic_package
run_ids.snapshot	typed	synthetic_package
snapshot_rows[].instance_id	typed	synthetic_package
snapshot_rows[].mesh_guid	typed	synthetic_package
snapshot_rows[].mesh_path	typed	synthetic_package
snapshot_rows[].old_material_guid	typed	synthetic_package
snapshot_rows[].sibling_chain	typed	synthetic_package
snapshot_rows[].slot_index	typed	synthetic_package
snapshot_sha256_actual	typed	synthetic_package
synthetic	typed	synthetic_package
texel_rows[].mesh_guid	typed	synthetic_package
texel_rows[].mesh_path	typed	synthetic_package
texel_rows[].sibling_chain[]	typed	synthetic_package
texel_rows[].slot_index	typed	synthetic_package
texel_rows[].texel_density_target	typed	synthetic_package
## checker AST field names: name <TAB> disposition <TAB> sources
GEOM_SAMPLES_DECLARED	classified: ast-in only: declared-cap code string, not an input leaf	ast-in
MALFORMED_PACKAGE	classified: ast-in only: issue-code string searched in checker source text, not an input leaf	ast-in
all_one_flag	allowlisted	ast-get,ast-subscript
anchor_package_kind	allowlisted	ast-get,ast-subscript
anchor_run_id	allowlisted	ast-get
artifact_file_hashes	allowlisted	ast-get,ast-subscript
artifact_hash	allowlisted	ast-get
artifact_list_reconciled_ref	allowlisted	ast-get
assignment	allowlisted	ast-subscript
assignment_anchor	allowlisted	ast-get,ast-subscript
assignment_external_freeze_ref	allowlisted	ast-get
assignment_sha256	allowlisted	ast-get,ast-in,ast-pop,ast-subscript
bake	allowlisted	ast-get,ast-subscript
baked	allowlisted	ast-get
baseline_hash	allowlisted	ast-get
baseline_scene_revision	allowlisted	ast-get,ast-subscript
building_count	allowlisted	ast-get
category	allowlisted	ast-get
census	allowlisted	ast-subscript
census_complete	allowlisted	ast-get
census_id	allowlisted	ast-subscript
census_independence	allowlisted	ast-get
census_sha256	allowlisted	ast-get,ast-pop,ast-subscript
census_total	allowlisted	ast-get,ast-subscript
condition_domain	allowlisted	ast-get
condition_domain_verified_ref	allowlisted	ast-get
declared_cap_codes	classified: checker result key, not an input leaf	ast-subscript
declared_input_count	allowlisted	ast-get,ast-subscript
declared_manifest_sha256	allowlisted	ast-get
denominator	allowlisted	ast-get
denominator_verified_ref	allowlisted	ast-get
density_reason	allowlisted	ast-get,ast-subscript
disposition	allowlisted	ast-get,ast-subscript
entry_issues	classified: checker result key, not an input leaf	ast-subscript
entry_ready	classified: checker result key, not an input leaf	ast-subscript
entry_ready_bool	classified: checker result key, not an input leaf	ast-subscript
entry_route_verified	allowlisted	ast-get
evidence	allowlisted	ast-get,ast-subscript
evidence_ref	allowlisted	ast-subscript
exclusion_counts	allowlisted	ast-get
exclusion_keys_sha256	allowlisted	ast-get,ast-subscript
exclusion_rows	allowlisted	ast-get,ast-pop,ast-subscript
exempt_evidence_ref	allowlisted	ast-get,ast-subscript
exempt_list	allowlisted	ast-subscript
exempt_reason	allowlisted	ast-get,ast-subscript
exit_entry	classified: checker result key, not an input leaf	ast-subscript
exit_overall	classified: checker result key, not an input leaf	ast-subscript
exit_schema	classified: checker result key, not an input leaf	ast-subscript
expected_disposition	allowlisted	ast-get,ast-subscript
expected_geometry_hash	allowlisted	ast-get,ast-subscript
expected_material_property_hash	allowlisted	ast-get,ast-pop,ast-subscript
expected_new_guid	allowlisted	ast-get,ast-pop,ast-subscript
exporter_version	allowlisted	ast-get,ast-subscript
freeze_anchor_ids	allowlisted	ast-get,ast-subscript
frozen_artifact_hash	allowlisted	ast-get
frozen_at_roundtable_id	allowlisted	ast-get
frozen_by	allowlisted	ast-get,ast-subscript
frozen_category_counts	allowlisted	ast-get,ast-pop,ast-subscript
frozen_hashes	allowlisted	ast-get,ast-subscript
frozen_import_settings_hash	allowlisted	ast-get
generator_commit	allowlisted	ast-get
geometry_hash	allowlisted	ast-get,ast-subscript
geometry_samples	allowlisted	ast-get,ast-subscript
geometry_samples_bound_ref	allowlisted	ast-get,ast-subscript
geometry_slots	allowlisted	ast-get
geometry_vectors	allowlisted	ast-get
guid	allowlisted	ast-subscript
import_settings_hash	allowlisted	ast-get
inconclusive	classified: ast-in only: verdict string searched in checker source text, not an input leaf	ast-in
input_assets	allowlisted	ast-get,ast-subscript
input_closure_verified_ref	allowlisted	ast-get
input_manifest_sha256	allowlisted	ast-get,ast-subscript
instance_id	allowlisted	ast-get,ast-subscript
known_revisions	allowlisted	ast-get
manifest	allowlisted	ast-subscript
manifest_declared_roundtable_id	allowlisted	ast-get
manifest_sha256	allowlisted	ast-get
material_class	allowlisted	ast-get,ast-subscript
material_guid	allowlisted	ast-get,ast-in,ast-pop,ast-subscript
material_property_hash	allowlisted	ast-get,ast-pop,ast-subscript
mesh_guid	allowlisted	ast-get,ast-pop,ast-subscript
mesh_path	allowlisted	ast-get,ast-subscript
meta	allowlisted	ast-subscript
migration	allowlisted	ast-get,ast-subscript
migration_issues	classified: checker result key, not an input leaf	ast-subscript
migration_verdict	classified: checker result key, not an input leaf	ast-subscript
new_census	allowlisted	ast-subscript
new_material_guid	allowlisted	ast-get,ast-subscript
normals	allowlisted	ast-get
old_assignment	allowlisted	ast-subscript
old_material_guid	allowlisted	ast-get,ast-subscript
overall_verdict	classified: checker result key, not an input leaf	ast-subscript
package_kind	allowlisted	ast-get,ast-subscript
package_versions	allowlisted	ast-get,ast-subscript
params_hash	allowlisted	ast-get
pos	allowlisted	ast-get
project_version	allowlisted	ast-get,ast-subscript
quant_nearest_neighbor_verified_ref	allowlisted	ast-get
quat	allowlisted	ast-get
reachable_evidence	allowlisted	ast-get
registry	allowlisted	ast-subscript
renderer_count	allowlisted	ast-get
reopen_id_stable	allowlisted	ast-get
restore_drill	allowlisted	ast-get
rollback_ref	allowlisted	ast-get,ast-subscript
run_id	allowlisted	ast-get
run_ids	allowlisted	ast-get,ast-subscript
runtime_commit	allowlisted	ast-get
scale	allowlisted	ast-get
scene_hash	allowlisted	ast-get,ast-subscript
scene_hash_kind	allowlisted	ast-get
schema_consistent	classified: checker result key, not an input leaf	ast-subscript
schema_issues	classified: checker result key, not an input leaf	ast-subscript
seed	allowlisted	ast-get
sibling_chain	allowlisted	ast-get,ast-subscript
sibling_index	allowlisted	ast-get,ast-subscript
slot_count	allowlisted	ast-get,ast-subscript
slot_dimension_verified	allowlisted	ast-get
slot_index	allowlisted	ast-get,ast-subscript
slots	allowlisted	ast-get
snapshot_id	allowlisted	ast-get,ast-pop
snapshot_revision	allowlisted	ast-get
snapshot_rows	allowlisted	ast-get,ast-subscript
snapshot_sha256	allowlisted	ast-get
snapshot_sha256_actual	allowlisted	ast-get,ast-subscript
source_ref	allowlisted	ast-get,ast-subscript
submesh_count	allowlisted	ast-get,ast-pop,ast-subscript
synthetic	allowlisted	ast-get,ast-subscript
texel	classified: checker-internal dict; adapter encoding is texel_rows	ast-get
texel_density_target	allowlisted	ast-get,ast-subscript
unity_version	allowlisted	ast-get
uv_channel	allowlisted	ast-get,ast-subscript
uv_present	allowlisted	ast-get
uv_reason	allowlisted	ast-get,ast-subscript
uv_source	allowlisted	ast-get
uvs	allowlisted	ast-get
verts	classified: checker-internal geometry_preimage kw, not a package leaf	ast-get
## reverse: type-table typed, not in synthetic enumeration
census[].export_timestamp	typed	type-table-only
census[].file_mtime	typed	type-table-only
geometry_slots[]	typed	type-table-only
geometry_vectors[].normals	typed	type-table-only
geometry_vectors[].pos	typed	type-table-only
geometry_vectors[].quat	typed	type-table-only
geometry_vectors[].scale	typed	type-table-only
geometry_vectors[].slots	typed	type-table-only
geometry_vectors[].tangents	typed	type-table-only
geometry_vectors[].uvs	typed	type-table-only
meta.category_counts	typed	type-table-only
meta.census_complete	typed	type-table-only
meta.exclusion_counts	typed	type-table-only
meta.freeze_anchor_ids	typed	type-table-only
meta.frozen_category_counts	typed	type-table-only
meta.package_versions	typed	type-table-only
meta.quant_float32_provenance	typed	type-table-only
migration.new_census[].all_one_flag	typed	type-table-only
migration.new_census[].building	typed	type-table-only
migration.new_census[].category	typed	type-table-only
migration.new_census[].export_timestamp	typed	type-table-only
migration.new_census[].file_mtime	typed	type-table-only
migration.new_census[].geometry_hash	typed	type-table-only
migration.new_census[].instance_id	typed	type-table-only
migration.new_census[].material_guid	typed	type-table-only
migration.new_census[].material_property_hash	typed	type-table-only
migration.new_census[].mesh_guid	typed	type-table-only
migration.new_census[].mesh_path	typed	type-table-only
migration.new_census[].old_material_guid	typed	type-table-only
migration.new_census[].renderer_type	typed	type-table-only
migration.new_census[].sibling_chain	typed	type-table-only
migration.new_census[].sibling_index	typed	type-table-only
migration.new_census[].slot_count	typed	type-table-only
migration.new_census[].slot_index	typed	type-table-only
migration.new_census[].submesh_count	typed	type-table-only
migration.new_census[].uv_channel	typed	type-table-only
migration.new_census[].uv_present	typed	type-table-only
migration.old_assignment[].expected_disposition	typed	type-table-only
migration.old_assignment[].expected_geometry_hash	typed	type-table-only
migration.old_assignment[].expected_material_property_hash	typed	type-table-only
migration.old_assignment[].expected_new_guid	typed	type-table-only
migration.old_assignment[].instance_id	typed	type-table-only
migration.old_assignment[].mesh_guid	typed	type-table-only
migration.old_assignment[].mesh_path	typed	type-table-only
migration.old_assignment[].sibling_chain	typed	type-table-only
migration.old_assignment[].slot_index	typed	type-table-only
## reverse: passthrough leaves (reason; subfields typed/checked)
bake.artifact_file_hashes	passthrough: pair-list checked in _precheck_types	type-table-only-or-synthetic
evidence.restore_drill	passthrough: shape-checked in _precheck_types (dict/bool)	type-table-only-or-synthetic
meta.assignment_anchor	passthrough: nested object, fields typed in _precheck_types	type-table-only-or-synthetic
migration.new_census	passthrough: rows checked as census rows	type-table-only-or-synthetic
migration.old_assignment	passthrough: rows checked as assignment rows	type-table-only-or-synthetic
## reverse: allowlist names checker AST never touches by name
asset_path	allowlisted	allowlist-only
building	allowlisted	allowlist-only
category_counts	allowlisted	allowlist-only
census_count_unit	allowlisted	allowlist-only
census_independence_verified_ref	allowlisted	allowlist-only
census_producer	allowlisted	allowlist-only
census_tool	allowlisted	allowlist-only
census_tool_version	allowlisted	allowlist-only
compile	allowlisted	allowlist-only
exempt_list_sha256	allowlisted	allowlist-only
export_timestamp	allowlisted	allowlist-only
file_mtime	allowlisted	allowlist-only
fps	allowlisted	allowlist-only
quant_float32_provenance	allowlisted	allowlist-only
registry_sha256	allowlisted	allowlist-only
renderer_type	allowlisted	allowlist-only
snapshot	allowlisted	allowlist-only
tangents	allowlisted	allowlist-only
texel_rows	allowlisted	allowlist-only
visual	allowlisted	allowlist-only
## AST form census (id3681-2 completeness rule)
call_unpack	0	ast-census
dict_unpack	0	ast-census
get	234	ast-census
getattr	0	ast-census
in_str	12	ast-census
items	13	ast-census
pop	18	ast-census
setdefault	6	ast-census
subscript_str	413	ast-census
# getattr/dict_unpack/call_unpack census 0 = excluded by construction in frozen checker
## dynamic/helper audit: line form receiver arg classification
L96	items	r		whole-row hash/canon: unknown row fields are adapter-allowlist rejected
L152	get	new_by_key	k	internal-dict (checker-built, not a package leaf)
L214	items	v		whole-row hash/canon: unknown row fields are adapter-allowlist rejected
L313	items	r		whole-row hash/canon: unknown row fields are adapter-allowlist rejected
L359	get	pkg.get("run_ids", {})	name	field-name loop/dynamic key over package object; names are tuple constants in checker source or allowlisted object fields
L366	get	anchors	k	field-name loop/dynamic key over package object; names are tuple constants in checker source or allowlisted object fields
L371	items	pkg["frozen_hashes"]		package-map-keys: frozen_hashes keys drive meta.get(k); key set is package data, cell inconclusive for type-table closure
L372	get	meta	k	field-name loop/dynamic key over package object; names are tuple constants in checker source or allowlisted object fields
L386	get	meta	f	field-name loop/dynamic key over package object; names are tuple constants in checker source or allowlisted object fields
L429	items	asg_by		internal-dict (checker-built, not a package leaf)
L430	get	cen_by	k	internal-dict (checker-built, not a package leaf)
L441	get	cen_by	k	internal-dict (checker-built, not a package leaf)
L463	get	c	f	whole-row hash/canon: unknown row fields are adapter-allowlist rejected
L463	get	r	f	whole-row hash/canon: unknown row fields are adapter-allowlist rejected
L475	get	asg_by	k	internal-dict (checker-built, not a package leaf)
L490	get	asg_by	k	internal-dict (checker-built, not a package leaf)
L506	get	reg_by	r.get("new_material_guid")	internal-dict (checker-built, not a package leaf)
L545	get	{"primary": "512", "secondary": "256", "vertex_color": ""}	r.get("material_class")	literal dict lookup by allowlisted field value
L575	get	snap	k	internal-dict (checker-built, not a package leaf)
L616	get	meta	k	field-name loop/dynamic key over package object; names are tuple constants in checker source or allowlisted object fields
L616	items	fh		package-map-keys: frozen_hashes keys drive meta.get(k); key set is package data, cell inconclusive for type-table closure
L623	get	meta	field	field-name loop/dynamic key over package object; names are tuple constants in checker source or allowlisted object fields
L623	get	meta	ref	field-name loop/dynamic key over package object; names are tuple constants in checker source or allowlisted object fields
L700	get	recomputed	r.get("category")	internal-dict (checker-built, not a package leaf)
L702	get	recomputed	r.get("category")	internal-dict (checker-built, not a package leaf)
L732	get	cen_by	_k	internal-dict (checker-built, not a package leaf)
L753	items	asg_by		internal-dict (checker-built, not a package leaf)
L755	setdefault	expected_pairs	(a2["expected_new_guid"], a2.get("expected_material_property_hash"))	internal-dict (checker-built, not a package leaf)
L761	get	expected_pairs	pair	internal-dict (checker-built, not a package leaf)
L776	get	ev	name	field-name loop/dynamic key over package object; names are tuple constants in checker source or allowlisted object fields
L784	get	texel	_tk	internal-dict (checker-built, not a package leaf)
L800	get	_gv	_f	field-name loop/dynamic key over package object; names are tuple constants in checker source or allowlisted object fields
L832	get	_box	_key	internal-dict (checker-built, not a package leaf)
L1084	pop	p["manifest"]	0	selftest fixture list pop (checker test code, not package field access)
L1088	pop	p["manifest"]	next(i for i, r in enumerate(p["manifest"]) if r["instance_id"] == "inst-multi" 	selftest fixture list pop (checker test code, not package field access)
L1108	pop	p["exempt_list"]		selftest fixture list pop (checker test code, not package field access)
L1127	pop	p["assignment"]	0	selftest fixture list pop (checker test code, not package field access)
L1267	items	_vec		internal-dict (checker-built, not a package leaf)
L1285	items	r		whole-row hash/canon: unknown row fields are adapter-allowlist rejected
L1287	items	r		whole-row hash/canon: unknown row fields are adapter-allowlist rejected
L1338	pop	nc	0	selftest fixture list pop (checker test code, not package field access)
L1548	pop	p["assignment"]	0	selftest fixture list pop (checker test code, not package field access)
L1704	setdefault	_sites	_validate_start + _off	internal-dict (checker-built, not a package leaf)
L1706	setdefault	_sites	_validate_start + _off	internal-dict (checker-built, not a package leaf)
L1708	setdefault	_sites	_validate_start + _off	internal-dict (checker-built, not a package leaf)
L1712	setdefault	_sites	_wrap_start + _off	internal-dict (checker-built, not a package leaf)
L1715	setdefault	_sites	_mig_start + _off	internal-dict (checker-built, not a package leaf)
L1766	items	_sites		internal-dict (checker-built, not a package leaf)
L1777	get	_sites	ln	internal-dict (checker-built, not a package leaf)
L1781	items	_sites		internal-dict (checker-built, not a package leaf)
L1865	items	_codes		internal-dict (checker-built, not a package leaf)
## optional top-level branches vs synthetic presence
bake	in-synthetic	optional-branch
evidence	in-synthetic	optional-branch
exclusion_rows	in-synthetic	optional-branch
geometry_samples	in-synthetic	optional-branch
geometry_slots	ABSENT-from-synthetic: optional branch not enumerated by walk	optional-branch
geometry_vectors	ABSENT-from-synthetic: optional branch not enumerated by walk	optional-branch
input_assets	in-synthetic	optional-branch
known_revisions	in-synthetic	optional-branch
migration	ABSENT-from-synthetic: optional branch not enumerated by walk	optional-branch
reachable_evidence	in-synthetic	optional-branch
run_ids	in-synthetic	optional-branch
snapshot_sha256_actual	in-synthetic	optional-branch
synthetic	in-synthetic	optional-branch
texel_rows	in-synthetic	optional-branch
## adapter-only typed: per-column kind + source (id3688-3ii; kind is adapter-side, unverified)
census[].export_timestamp	kind=scalar (adapter ROW_TYPES/OBJECT_TYPES/default-str); allowlist-only: no independent source, inconclusive	adapter-only-source
census[].file_mtime	kind=scalar (adapter ROW_TYPES/OBJECT_TYPES/default-str); allowlist-only: no independent source, inconclusive	adapter-only-source
geometry_slots[]	kind=str_list (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
geometry_vectors[].normals	kind=num_list_list (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
geometry_vectors[].pos	kind=num_list (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
geometry_vectors[].quat	kind=num_list (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
geometry_vectors[].scale	kind=num_list (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
geometry_vectors[].slots	kind=str_list (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
geometry_vectors[].tangents	kind=num_list_list (adapter ROW_TYPES/OBJECT_TYPES/default-str); allowlist-only: no independent source, inconclusive	adapter-only-source
geometry_vectors[].uvs	kind=num_list_list (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
meta.category_counts	kind=int_map (adapter ROW_TYPES/OBJECT_TYPES/default-str); allowlist-only: no independent source, inconclusive	adapter-only-source
meta.census_complete	kind=bool (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
meta.exclusion_counts	kind=int_map (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
meta.freeze_anchor_ids	kind=int_map (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
meta.frozen_category_counts	kind=int_map (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
meta.package_versions	kind=str_map (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
meta.quant_float32_provenance	kind=str (default) (adapter ROW_TYPES/OBJECT_TYPES/default-str); allowlist-only: no independent source, inconclusive	adapter-only-source
migration.new_census[].all_one_flag	kind=bool (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].building	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); allowlist-only: no independent source, inconclusive	adapter-only-source
migration.new_census[].category	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].export_timestamp	kind=scalar (adapter ROW_TYPES/OBJECT_TYPES/default-str); allowlist-only: no independent source, inconclusive	adapter-only-source
migration.new_census[].file_mtime	kind=scalar (adapter ROW_TYPES/OBJECT_TYPES/default-str); allowlist-only: no independent source, inconclusive	adapter-only-source
migration.new_census[].geometry_hash	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].instance_id	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].material_guid	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].material_property_hash	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].mesh_guid	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].mesh_path	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].old_material_guid	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].renderer_type	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); allowlist-only: no independent source, inconclusive	adapter-only-source
migration.new_census[].sibling_chain	kind=int_list (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].sibling_index	kind=int (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].slot_count	kind=int (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].slot_index	kind=int (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].submesh_count	kind=int (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].uv_channel	kind=int (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.new_census[].uv_present	kind=bool (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.old_assignment[].expected_disposition	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.old_assignment[].expected_geometry_hash	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.old_assignment[].expected_material_property_hash	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.old_assignment[].expected_new_guid	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.old_assignment[].instance_id	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.old_assignment[].mesh_guid	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.old_assignment[].mesh_path	kind=str (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.old_assignment[].sibling_chain	kind=int_list (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
migration.old_assignment[].slot_index	kind=int (adapter ROW_TYPES/OBJECT_TYPES/default-str); name-only corroboration, kind unverified: checker AST touches the name, adapter kind (below) has no independent source, inconclusive for type closure	adapter-only-source
## inconclusive cells (explicit; listing is not coverage, id3688-3ii)
census[].export_timestamp	INCONCLUSIVE allowlist-only, no independent source	inconclusive-cell
census[].file_mtime	INCONCLUSIVE allowlist-only, no independent source	inconclusive-cell
geometry_vectors[].tangents	INCONCLUSIVE allowlist-only, no independent source	inconclusive-cell
meta.category_counts	INCONCLUSIVE allowlist-only, no independent source	inconclusive-cell
meta.quant_float32_provenance	INCONCLUSIVE allowlist-only, no independent source	inconclusive-cell
migration.new_census[].building	INCONCLUSIVE allowlist-only, no independent source	inconclusive-cell
migration.new_census[].export_timestamp	INCONCLUSIVE allowlist-only, no independent source	inconclusive-cell
migration.new_census[].file_mtime	INCONCLUSIVE allowlist-only, no independent source	inconclusive-cell
migration.new_census[].renderer_type	INCONCLUSIVE allowlist-only, no independent source	inconclusive-cell
package-map-keys (frozen_hashes keys -> meta.get(k))	INCONCLUSIVE key set is package data	inconclusive-cell
geometry_slots	INCONCLUSIVE ABSENT-from-synthetic branch, not enumerated by walk; listing absence is not coverage	inconclusive-cell
geometry_vectors	INCONCLUSIVE ABSENT-from-synthetic branch, not enumerated by walk; listing absence is not coverage	inconclusive-cell
migration	INCONCLUSIVE ABSENT-from-synthetic branch, not enumerated by walk; listing absence is not coverage	inconclusive-cell
quantization-gate-trigger	INCONCLUSIVE empty/absent geometry = quantization NOT JUDGED; parse success is not a quantization pass; G17 strings/provenance claims in other fields are outside the gate (id3693-3)	inconclusive-cell
## appendix: adapter-only 46->45 reconciliation (id3688-3ii)
# id3676 declared adapter-only typed 46 for v1.3; the v1.3 leaf-diff body itself (11614B sha256 2a269173ec179531008173084bf7f039796b1b96dd38a2d981cfddbedb58eed4, blob 7f695b4dfaf4f3b59bd4f0cdd56a18bb241e6a24) counts 45 in its header and lists 45 paths in section 2. Set compared against v1.4 (7424229b) adapter-only section: identical, symmetric difference empty. No column disappeared or merged; 46 was a declaration miscount in the roundtable text, not a leaf change. This version adds meta.quant_float32_provenance (id3688 gate), so adapter-only typed becomes 46 for a real, named reason; that column is allowlist-only inconclusive like the other eight.
## uncovered synthetic leaves
(none)	-	-
## unclassified checker-only AST names
(none)	-	-
