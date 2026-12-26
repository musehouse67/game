import pathlib, io, contextlib
src=pathlib.Path("sequence-dp-v3-penalty.py").read_text()
def replace_once(code, old, new, label):
    assert code.count(old)==1, f"{label}: expected exactly 1 occurrence, found {code.count(old)}"
    out=code.replace(old, new, 1)
    assert new in out, f"{label}: replacement did not land"
    return out
def run(label, start_budget, exp):
    zones=[(7,exp,4),(7,exp,4),(7,exp,4),(7,exp,3),(8,exp,3)]
    code=replace_once(src, "zones=[(7,2,4),(7,2,4),(7,2,4),(7,2,3),(8,2,3)]", f"zones={zones!r}", "zones")
    code=replace_once(code, "states={(100,40,0,0,0,0,0):(0,[])}", f"states={{({start_budget},40,0,0,0,0,0):(0,[])}}", "states")
    buf=io.StringIO()
    with contextlib.redirect_stdout(buf):
        exec(compile(code,"v3-variant","exec"),{})
    print(f"=== {label} start_budget={start_budget} exp={exp} ===")
    print(buf.getvalue(),end="")
run("baseline",100,2); run("start0",0,2); run("start-150",-150,2)
run("exp0",100,0); run("exp1",100,1)
