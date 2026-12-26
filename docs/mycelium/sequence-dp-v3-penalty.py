# Sequence model DP v3: v2 + incremental mainline penalty ledger (worst case)
# Ledger (per 5-zone chapter): allocation 30 ONCE per chapter.
# At each zone opening and at chapter-end final settlement:
#   cumulative_deficit = max(0, min(45, sum sealed-zone costs) - 30)
#   charge = max(0, cumulative_deficit - charged_deficit) * 10
# Worst case: every sealed zone fails its guard roll, cost 15 each.
# Carry rule: durability-POINTS cap only (pts<=8); no blade-count limit.
# Shop only at zone opening, after penalty assessment. Debt (budget<0)
# blocks all purchases until building income clears it; progression unblocked.
zones=[(7,2,4),(7,2,4),(7,2,4),(7,2,3),(8,2,3)]
escrow=[40,30,20,10,0]
supply_cum=[3,6,9,12,16]
seal_cost=[20,16,14]
preserver_price=[0,200,600]
def deficit(sealed):  # worst case cost 15/sealed zone, cap 45, allocation 30
    return max(0, min(45, 15*sealed) - 30)
# state: (budget,lime,blade_pts,blades_bought,tier,cleared,charged_deficit)
states={(100,40,0,0,0,0,0):(0,[])}
for zi,(tr,exp,bld) in enumerate(zones):
    normal=tr-exp
    new={}
    for (bud,lime,pts,bought,tier,cleared,charged),(saved,path) in states.items():
        sealed_before=zi-cleared
        d=deficit(sealed_before)
        charge=max(0,d-charged)*10
        bud-=charge; charged=max(charged,d)
        for ntier in range(tier,3):
            pcost=preserver_price[ntier]-preserver_price[tier]
            if pcost>max(bud,0): continue  # debt: zero-spend allowed, purchases blocked
            for buy in range(0, supply_cum[zi]-bought+1):
                bcost=buy*15
                if pcost+bcost>max(bud,0): break
                npts=pts+buy*2
                if npts>8: break  # durability-points carry cap (points only)
                for fn in range(normal+1):
                    for fe in range(exp+1):
                        dur=fn*2+fe*3
                        if dur>npts: continue
                        fine=fn+fe
                        for seal in range(tr-fine+1):
                            lcost=seal*seal_cost[ntier]
                            if lcost>lime: break
                            rem=tr-fine-seal
                            if lcost+escrow[zi]<=lime:
                                key=(bud-pcost-bcost+bld*100, lime-lcost-escrow[zi], npts-dur, bought+buy, ntier, cleared, charged)
                                val=saved+fine+seal+rem
                                if key not in new or val>new[key][0]:
                                    new[key]=(val,path+[(zi+1,'seal',fine,seal,buy,ntier,charge)])
                            key=(bud-pcost-bcost+bld*100, lime-lcost+38, npts-dur, bought+buy, ntier, cleared+1, charged)
                            val=saved+fine+seal
                            if key not in new or val>new[key][0]:
                                new[key]=(val,path+[(zi+1,'clear',fine,seal,buy,ntier,charge)])
    from collections import defaultdict
    groups=defaultdict(list)
    for k,v in new.items(): groups[(k[5],k[4],k[3],k[2],k[6])].append((k,v))
    states={}
    for g,items in groups.items():
        for k,v in items:
            dominated=any(k2[0]>=k[0] and k2[1]>=k[1] and v2[0]>=v[0] and (k2[0],k2[1],v2[0])!=(k[0],k[1],v[0]) for k2,v2 in items)
            if not dominated: states[k]=v
    print(f"after Z{zi+1}: {len(states)} states, max saved so far {max(v[0] for v in states.values())}")
best={}
for k,v in states.items():
    c=k[5]
    # chapter-end final settlement: sealed_final zones, incremental charge
    d=deficit(5-c)
    final_charge=max(0,d-k[6])*10
    end_budget=k[0]-final_charge
    total_penalty=max(k[6],d)*10
    if c not in best or v[0]>best[c][0]:
        best[c]=(v[0],k,v[1],final_charge,end_budget,total_penalty)
for c in sorted(best):
    s,k,p,fc,eb,tp=best[c]
    print(f"cleared={c} max_saved={s}/36 end_budget_after_final={eb} end_lime={k[1]} tier={k[4]} final_charge={fc} total_penalty={tp} path={p}")
print("global max", max(v[0] for v in states.values()))
