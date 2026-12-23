"""(2218) c342gf 逃げた国の損得の数え直し（着手前の生だけに掛ける）。使い方：python -I -X utf8 back_gf.py <生のフォルダ>
種×国ごとに（世界の金建て）：国内の資本の逃避の累計（capDomFlightGotInCall＋othDomFlightGotInCall）と、戻りの累計（capBackInCall＋othBackInCall＝配当と引き揚げの戻り。普通の投資の分も入る）。
逃避の累計が 10 万以上の種×国だけを足す。"""
import sys
print('種\t国の数\t逃避（百万）\t戻り（百万）\t戻りが上回った国'); T=[0,0.0,0.0,0]
for s in range(1,11):
    f=open(f'{sys.argv[1]}/invfin_s{s}.tsv',encoding='utf-8-sig'); h={k:i for i,k in enumerate(f.readline().rstrip('\r\n').split('\t'))}
    g=lambda v,k:(lambda x:x if x==x else 0.0)(float(v[h[k]]) if v[h[k]]!='na' else 0.0)
    a={}
    for l in f:
        v=l.rstrip('\r\n').split('\t'); e=g(v,'fxRate'); r=a.setdefault(v[h['nation']],[0.0,0.0])
        r[0]+=(g(v,'capDomFlightGotInCall')+g(v,'othDomFlightGotInCall'))*e; r[1]+=(g(v,'capBackInCall')+g(v,'othBackInCall'))*e
    k=[r for r in a.values() if r[0]>=1e5]; x=[len(k),sum(r[0] for r in k)/1e6,sum(r[1] for r in k)/1e6,sum(r[1]>r[0] for r in k)]
    T=[p+q for p,q in zip(T,x)]; print(s,x[0],f'{x[1]:.4g}',f'{x[2]:.4g}',x[3],sep='\t',flush=True)
print('計',T[0],f'{T[1]:.5g}',f'{T[2]:.5g}',T[3],sep='\t')
