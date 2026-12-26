import json, os, subprocess, sys, time, hashlib, shutil
E=os.getcwd()
def builder(root, extra=[], env=None, fixture=True):
    e=dict(os.environ)
    if fixture: e["FETCH_TEX_DOWNLOAD_FIXTURE_DIR"]=f"{E}/fixture-tex"
    if env: e.update(env)
    r=subprocess.run([sys.executable,"-B","fetch_textures_v2.py","--output-root",root,
      "--checklist",f"{E}/checklist-b0639af.md","--baseline-manifest",f"{E}/baseline-rerun.json",
      "--run-date","2026-12-28"]+extra,capture_output=True,text=True,env=e)
    return r
out={}
# 3.15 symlink alias: hold lock via real path, run via symlink alias -> blocked
root=f"{E}/extra-symlink-root"; shutil.rmtree(root,ignore_errors=True)
r=builder(root); assert r.returncode==0, r.stderr
alias=f"{E}/extra-symlink-alias"
try: os.unlink(alias)
except FileNotFoundError: pass
os.symlink(root,alias)
import fcntl
lf=open(f"{root}/.fetch-textures.lock","r+"); fcntl.flock(lf,fcntl.LOCK_EX|fcntl.LOCK_NB)
r2=builder(alias); lf.close()
out["3.15_symlink_alias_blocked"]={"rc":r2.returncode,"stderr_tail":r2.stderr.strip()[-200:]}
# 3.4/3.21 deletion after grace: grace=1s, three flips
root2=f"{E}/extra-grace-root"; shutil.rmtree(root2,ignore_errors=True)
gens=[]
for i in range(3):
    r=builder(root2,["--grace-seconds","1"]); assert r.returncode==0,r.stderr
    gens.append(json.loads(r.stdout)["generation_id"]); time.sleep(1.2)
r=builder(root2,["--grace-seconds","1"]); assert r.returncode==0,r.stderr
d=json.loads(r.stdout); gens.append(d["generation_id"])
out["3.4_grace_deletion"]={"gens":gens,"deleted_reported":d["orphans_deleted"],
  "dirs_now":sorted(os.listdir(root2))}
# 3.22 old generation immutable across later runs (hash tree before/after)
def tree_hash(p):
    h=hashlib.sha256()
    for f in sorted(os.listdir(p)):
        h.update(f.encode()); h.update(open(f"{p}/{f}","rb").read())
    return h.hexdigest()
old=f"{root2}/gen-{gens[2]}"; before=tree_hash(old)
r=builder(root2,["--grace-seconds","3600"]); assert r.returncode==0
out["3.22_old_gen_immutable"]={"before":before,"after":tree_hash(old)}
# 6.3 PYTHONHASHSEED invariance (fixture, two roots)
mans=[]
for seed in ("0","12345"):
    rr=f"{E}/extra-hashseed-{seed}"; shutil.rmtree(rr,ignore_errors=True)
    r=builder(rr,env={"PYTHONHASHSEED":seed}); assert r.returncode==0,r.stderr
    p=json.load(open(f"{rr}/pointer.json")); m=json.load(open(f"{rr}/gen-{p['generation_id']}/manifest.json"))
    m.pop("generation_id"); m.pop("generated"); mans.append(m)
out["6.3_hashseed_manifest_equal"]=mans[0]==mans[1]
print(json.dumps(out,indent=1))
json.dump(out,open("extra-checks.json","w"),indent=1)
