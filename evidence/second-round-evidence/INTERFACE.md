# Second-round isolated evidence — interface (internal)

Frozen input: checklist commit 220755606afbaf9c24142498194156bec3449f40,
blob b0639af6619191cd753ed68865b0dee3accce8c7 (docs/mycelium/fetch-textures-acceptance.md),
main 1026e7854de4aba7d8b8d807261b16e5ff4786ae.
Builder entry in that commit: mycelium-realistic-sample/tools/fetch_textures.py
blob 5be0dab7be423a7baade7a8cc78321be2a84aeb6 (orig copy: fetch_textures.py.orig).
Repo manifest txt blob 730dc821cd268df59aa3c25841946eb7e231b3bb.

Isolation: everything under ~/workspace/roundtable/second-round-evidence/.
Real Assets/tex, zip, real pointer untouched. Pointer flips happen only
inside isolated output roots (run1/, run2/, test roots).

## Files
- fetch_textures_v2.py  builder (staging copy; NOT committed)
- verify_generation.py  verifier, single file, stdlib only
- run_negative_tests.py negative fixtures harness
- checklist-b0639af.md  frozen checklist verbatim
- run1/ run2/           isolated output roots (two clean runs)
- evidence-report.md    final per-cell table (0.12 format)

## Output root layout (builder)
- .fetch-textures.lock   regular file, never unlinked/renamed
- pointer.json           {"generation_id": str, "manifest_sha256": hex,
                          "checklist_commit": str, "checklist_blob": str,
                          "history": [{"generation_id": str, "retired_at": iso8601}]}
- pointer.json.tmp-<nonce>  transient only (O_EXCL|O_NOFOLLOW)
- gen-<uuid>/            generation dir: 46 output files (flat) + manifest.json
Nothing else allowed at root.

## manifest.json (inside generation)
UTF-8 no BOM, ensure_ascii=False, allow_nan=False, sorted keys where sensible.
{
 "generation_id": str,
 "checklist": {"commit": "...", "blob": "b0639af..."},
 "builder": {"path": "mycelium-realistic-sample/tools/fetch_textures.py",
             "staging_file": "fetch_textures_v2.py",
             "git_blob_sha1_of_staging_file": hex, "sha256": hex},
 "run_date": "YYYY-MM-DD", "timezone": "Asia/Taipei",
 "environment": {"python": str, "pillow": str, "numpy": str|null,
   "codec_jpg": str, "codec_zlib": str, "platform": str,
   "claim_scope": "same pinned environment only"},
 "filesystem": {"f_type_hex": str, "mount_fstype": str, "mount_source": str,
   "lock_semantics": "verified", "durability": "verified"},
 "font_audit": {"hook_installed": true, "font_open_events": 0, "api_guard": true},
 "fungal_input_lichen_diff_sha256": hex,
 "jpeg_params": {"quality": 88, "subsampling": <int as used>},
 "cleanup_grace_seconds": int,
 "files": [ {"file": "Assets/Resources/tex/<name>", "slug":..., "map":...,
   "license":..., "licenseUrl":..., "assetUrl":..., "downloadUrl":...,
   "bytes": int, "sha256": hex, "localMtimeDate": "YYYY-MM-DD",
   "note": str} x46 sorted by file ]
}

## Builder CLI
python3 -B fetch_textures_v2.py --output-root DIR --checklist FILE
  [--baseline-manifest FILE | --init-no-baseline]
  [--run-date YYYY-MM-DD] [--update-baseline] [--grace-seconds N]
Env overrides for tests: FETCH_TEX_PLATFORM (mock sys.platform),
FETCH_TEX_DOWNLOAD_FIXTURE_DIR (read downloads from local dir by basename
instead of network; test-only), FETCH_TEX_KILL_AFTER (int: os._exit(137)
after N files written into generation; kill-mid-swap fixture).
Exit non-zero on any fail-closed raise; lock contention exit non-zero, zero writes.

## Verifier CLI
PYTHONHASHSEED=0 LC_ALL=C.UTF-8 python3 -I -B verify_generation.py
  --output-root DIR --builder-source FILE [--checklist FILE]
  [--expected-checklist-blob HEX] [--race-retries N] [--race-interval S]
Stdout: one JSON object {"verdict": "pass|fail|inconclusive", "checks":[...],
 "generation_id":..., "manifest_sha256":..., "environment":{...}} sorted keys.
Exit 0 pass, 1 fail, 2 inconclusive.
Expected file set derived by AST-parsing builder source SETS/MAPS literals
+ the fixed extra outputs list literal EXTRA_OUTPUTS in builder source
(builder must define EXTRA_OUTPUTS = [...] of filenames; PLANNED built from
SETS/MAPS/EXTRA_OUTPUTS). Verifier must not trust manifest's own list.
