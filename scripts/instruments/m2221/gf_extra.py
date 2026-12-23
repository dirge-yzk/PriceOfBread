"""(2221) c342gf の反証役の求めへの記録（門でない）。使い方：python -I -X utf8 gf_extra.py <基準の生> <腕の生> [種の起点]
外資の引き揚げの累計＝invfin_s の capFlightGotInCall＋othFlightGotInCall の和×その行の為替・新規の投資の累計＝fciNewFlowStockDelta×為替の和。
開幕 10 年の戦争の数＝wars_s の始まりの年が 1793 年より前の戦争の数（列が無ければ - と書く）。"""
import sys,os
B,A=sys.argv[1:3]; SB=int(sys.argv[3]) if len(sys.argv)>3 else 1
def rd(p):
    if not os.path.exists(p): return None,[]
    f=open(p,encoding='utf-8-sig'); h=f.readline().rstrip('\r\n').split('\t'); return {k:i for i,k in enumerate(h)},(l.rstrip('\r\n').split('\t') for l in f)
def fl(x):
    try: v=float(x)
    except ValueError: return 0.0
    return v if v==v else 0.0
def one(d,s):
    h,it=rd(f'{d}/invfin_s{s}.tsv'); w=n=None
    if h:
        w=n=0.0
        for v in it: e=fl(v[h['fxRate']]); w+=(fl(v[h['capFlightGotInCall']])+fl(v[h['othFlightGotInCall']]))*e; n+=fl(v[h['fciNewFlowStockDelta']])*e
    h,it=rd(f'{d}/wars_s{s}.tsv'); k=None
    if h:
        c=next((x for x in('startYear','yearStart','start') if x in h),None)
        if c: k=sum(1 for v in it if fl(v[h[c]])<1793)
    return w,n,k
print('種\t引き揚げ（百万）基準\t腕\t新規の投資（百万）基準\t腕\t1793 年より前の戦争 基準\t腕'); T=[0.0]*6
for s in range(SB,SB+10):
    b,a=one(B,s),one(A,s); r=[b[0],a[0],b[1],a[1],b[2],a[2]]
    r=[None if x is None else (x/1e6 if i<4 else x) for i,x in enumerate(r)]
    T=[t+(x or 0) for t,x in zip(T,r)]; print(s,*('-' if x is None else f'{x:.4g}' for x in r),sep='\t')
print('和',*(f'{t:.5g}' for t in T),sep='\t')
