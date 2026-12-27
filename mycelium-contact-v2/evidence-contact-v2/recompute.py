import re, csv, json, hashlib, statistics, collections, math, os
import sys
logpath=sys.argv[1] if len(sys.argv)>1 else os.path.join(os.path.dirname(os.path.abspath(__file__)),'selftest.log')
lines=open(logpath).read().splitlines()
pat=re.compile(r'PIECE seq=(\d+) patch=(\d+) zone=(\w+) thick=(\d) bladeSpeed=([\d.]+) bladeP90=([\d.]+) inputAvg=([\d.]+) inputP90=([\d.]+) duration=([\d.]+) bladePath=([\d.]+) lagCm=([\d.]+) inputLagMs=([\d.]+) capHit=(\w+) discarded=(\w+)(?: reason=(\S+))? A=([\d.]+|na) P=([\d.]+|na)')
pieces=[]; decl_line=None
for i,l in enumerate(lines,1):
    if 'DECLARATION contact-v2' in l and decl_line is None: decl_line=i
    m=pat.search(l)
    if m:
        g=m.groups()
        pieces.append(dict(logLine=i,seq=int(g[0]),patch=int(g[1]),zone=g[2],thick=int(g[3]),bladeSpeed=float(g[4]),bladeP90=float(g[5]),inputAvg=float(g[6]),inputP90=float(g[7]),duration=float(g[8]),bladePath=float(g[9]),lagCm=float(g[10]),inputLagMs=float(g[11]),capHit=g[12]=='True',discarded=g[13]=='True',A=float(g[15]) if g[15]!='na' else None,P=float(g[16]) if g[16]!='na' else None,phase='pre-declaration' if decl_line is None else 'post-declaration-reset-fixture'))
judged=[p for p in pieces if p['phase']=='pre-declaration']
meas=[p for p in judged if p['seq']>=13]
pre=[p for p in judged if p['seq']<13]
print('total PIECE',len(pieces),'pre-decl',len(judged),'seq1-12 pre-PREREG',len(pre),'seq13-76 measurement',len(meas),'post',len(pieces)-len(judged))
def pct(xs,q):
    if not xs: return 0
    xs=sorted(xs); idx=q*(len(xs)-1); lo=math.floor(idx); hi=min(lo+1,len(xs)-1)
    return xs[lo]+(xs[hi]-xs[lo])*(idx-lo)
def row(name,rows,lo,hi):
    inb=[r for r in rows if lo<=r['bladeSpeed']<=hi]
    print(name,'n',len(rows),'inBand(F3)',len(inb),round(len(inb)/len(rows),3) if rows else None,'p50',round(pct([r['bladeSpeed'] for r in rows],.5),3),'p90',round(pct([r['bladeSpeed'] for r in rows],.9),3),'dur',round(sum(r['duration'] for r in rows),2),'path',round(sum(r['bladePath'] for r in rows),3))
for label,rows in [('ALL76',judged),('MEAS64',meas),('PRE12',pre)]:
    print('---',label)
    row('pooled 0.20-0.30',rows,0.20,0.30)
    for z,lo,hi in [('soft',0.20,0.30),('fibre',0.20,0.30),('anchor',0.13,0.19)]:
        row(z,[r for r in rows if r['zone']==z],lo,hi)
    # zone-band pooled
    zb=[r for r in rows if (0.13<=r['bladeSpeed']<=0.19 if r['zone']=='anchor' else 0.20<=r['bladeSpeed']<=0.30)]
    print('zone-band pooled in',len(zb),'/',len(rows),round(len(zb)/len(rows),3))
    noanch=[r for r in rows if r['zone']!='anchor']
    print('pooled excl anchor in',len([r for r in noanch if 0.2<=r['bladeSpeed']<=0.3]),'/',len(noanch))
print('lag piece-avg inputLagMs p50/p90',round(pct([r['inputLagMs'] for r in judged],.5),3),round(pct([r['inputLagMs'] for r in judged],.9),3))
print('lag piece-avg lagCm p50/p90/max',round(pct([r['lagCm'] for r in judged],.5),3),round(pct([r['lagCm'] for r in judged],.9),3),max(r['lagCm'] for r in judged))
print('inputP90 p90',round(pct([r['inputP90'] for r in judged],.9),3))
soft=[r for r in judged if r['zone']=='soft']
print('soft capHit true',sum(r['capHit'] for r in soft),'dur cap',round(sum(r['duration'] for r in soft if r['capHit']),2),'soft dur',round(sum(r['duration'] for r in soft),2))
print('soft speed F3 counter',collections.Counter(r['bladeSpeed'] for r in soft))
print('soft inBand F3',len([r for r in soft if r['bladeSpeed']<=0.30]))
# quality recount code thresholds
for layer,name in [(0,'thin'),(1,'mid'),(2,'thick')]:
    rows=[r for r in judged if r['thick']==layer]
    warn=death=0; details=[]
    for r in rows:
        A,P=r['A'],r['P']
        aD=A<0.06 or A>0.60; pD=P<0.20 or P>1.20
        aW=not aD and (A<0.15 or A>0.40); pW=not pD and (P<0.30 or P>0.90)
        if aD or pD: death+=1; details.append((r['seq'],'death',A,P))
        elif aW or pW: warn+=1; details.append((r['seq'],'warn',A,P))
    print(name,'n',len(rows),'warn',warn,'quota',len(rows)//4,'death',death,'aMed',round(pct([r['A'] for r in rows],.5),3),'pMed',round(pct([r['P'] for r in rows],.5),3),details)
    rows2=[r for r in meas if r['thick']==layer]
    print(' meas-only',name,len(rows2))
print('release density all76 per10s contact',round(len(judged)/sum(r['duration'] for r in judged)*10,2),'meas64',round(len(meas)/sum(r['duration'] for r in meas)*10,2))
for z in ['soft','fibre','anchor']:
    rows=[r for r in judged if r['zone']==z]
    print(z,'secPerMetreBladePath',round(sum(r['duration'] for r in rows)/sum(r['bladePath'] for r in rows),3),'releasesPer10s',round(len(rows)/sum(r['duration'] for r in rows)*10,2))
print('pooled sec/m',round(sum(r['duration'] for r in judged)/sum(r['bladePath'] for r in judged),3))
# TEAR lag samples pre-decl
tears=[]
for i,l in enumerate(lines,1):
    m=re.search(r'TEAR patch=(\d+) zone=(\w+) bladeSpeed=([\d.]+) lagCm=([\d.]+) frontU=([\d.]+)',l)
    if m and (decl_line is None or i<decl_line): tears.append(m.groups())
print('TEAR pre-decl',len(tears),collections.Counter(t[3] for t in tears))
# param hash
ptpath=sys.argv[2] if len(sys.argv)>2 else os.path.join(os.path.dirname(os.path.abspath(__file__)),'param-table.txt')
pt=open(ptpath).read()
kv=[]
for raw in pt.split('\n'):
    line=raw.strip()
    if not line or line.startswith('#') or '=' not in line: continue
    if line.startswith('lockTime='): continue
    kv.append(line)
kv.sort()
print('param canonical sha256',hashlib.sha256(('\n'.join(kv)+'\n').encode()).hexdigest(),'lines',len(kv))
locked=['spreadIntervalSec=45','spreadGrowPerMin=0.06','spreadCap=14','spreadGraceSec=60','epsilonPatches=2','scrapeDps=0.85','sawSeconds=1.4','reachMeters=3.2']
print('locked present',[(k,k in kv) for k in locked])
print('locked subset sha256 sorted',hashlib.sha256(('\n'.join(sorted(locked))+'\n').encode()).hexdigest())
# write csv
out=os.path.join(os.path.dirname(os.path.abspath(__file__)),'pieces-recomputed.csv')
with open(out,'w',newline='') as f:
    w=csv.writer(f); w.writerow(['logLine','phase','seq','patch','zone','thick','bladeSpeed_F3','bladeP90_F3','inputAvg_F3','inputP90_F3','duration_F3','bladePath_F3','pathOverDuration_fromF3','lagCmAvg_F1','inputLagMsAvg_F1','capHit','discarded','A_F3','P_F3','qualityClass_fromAP_F3'])
    for r in pieces:
        A,P=r['A'],r['P']; qc=''
        if A is not None:
            aD=A<0.06 or A>0.60; pD=P<0.20 or P>1.20; aW=not aD and (A<0.15 or A>0.40); pW=not pD and (P<0.30 or P>0.90)
            qc='death' if (aD or pD) else 'warning' if (aW or pW) else 'ok'
        w.writerow([r['logLine'],r['phase'],r['seq'],r['patch'],r['zone'],r['thick'],f"{r['bladeSpeed']:.3f}",f"{r['bladeP90']:.3f}",f"{r['inputAvg']:.3f}",f"{r['inputP90']:.3f}",f"{r['duration']:.3f}",f"{r['bladePath']:.3f}",f"{r['bladePath']/r['duration']:.6f}",f"{r['lagCm']:.1f}",f"{r['inputLagMs']:.1f}",r['capHit'],r['discarded'],r['A'],r['P'],qc])
print('csv',out)
