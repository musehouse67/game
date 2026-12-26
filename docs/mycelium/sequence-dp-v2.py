zones=[(7,2,4),(7,2,4),(7,2,4),(7,2,3),(8,2,3)]  # traces,exposed,buildings
escrow=[40,30,20,10,0]; supply_cum=[3,6,9,12,16]
seal_cost=[20,16,14]; preserver_price=[0,200,600]  # cumulative
states={(100,40,0,0,0,0):(0,[])}  # budget,lime,blade_pts,bought,tier,cleared -> saved,path
for zi,(tr,exp,bld) in enumerate(zones):
    normal=tr-exp; new={}
    for (bud,lime,pts,bought,tier,cleared),(saved,path) in states.items():
        for ntier in range(tier,3):
            pcost=preserver_price[ntier]-preserver_price[tier]
            if pcost>bud: continue
            for buy in range(0,supply_cum[zi]-bought+1):
                if pcost+buy*15>bud: break
                npts=pts+buy*2
                if npts>8: break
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
                                k=(bud-pcost-buy*15+bld*100,lime-lcost-escrow[zi],npts-dur,bought+buy,ntier,cleared)
                                v=saved+fine+seal+rem
                                if k not in new or v>new[k][0]: new[k]=(v,path+[(zi+1,'seal',fine,seal,buy,ntier)])
                            k=(bud-pcost-buy*15+bld*100,lime-lcost+38,npts-dur,bought+buy,ntier,cleared+1)
                            v=saved+fine+seal
                            if k not in new or v>new[k][0]: new[k]=(v,path+[(zi+1,'clear',fine,seal,buy,ntier)])
    from collections import defaultdict
    groups=defaultdict(list)
    for k,v in new.items(): groups[(k[5],k[4],k[3],k[2])].append((k,v))
    states={}
    for g,items in groups.items():
        for k,v in items:
            if not any(k2[0]>=k[0] and k2[1]>=k[1] and v2[0]>=v[0] and (k2[0],k2[1],v2[0])!=(k[0],k[1],v[0]) for k2,v2 in items):
                states[k]=v
    print(f"after Z{zi+1}: {len(states)} states, max {max(v[0] for v in states.values())}")
best={}
for k,v in states.items():
    if k[5] not in best or v[0]>best[k[5]][0]: best[k[5]]=(v[0],k,v[1])
for c in sorted(best):
    s,k,p=best[c]; print(f"cleared={c} max_saved={s}/36 end_budget={k[0]} end_lime={k[1]} tier={k[4]} path={p}")
print("global max",max(v[0] for v in states.values()))
