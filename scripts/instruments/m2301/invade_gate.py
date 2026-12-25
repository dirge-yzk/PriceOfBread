# (2296) 清の侵略の門のどれが開いたか（warentry_s・記録だけ・腕の後に選んだ読み）：python -I -X utf8 invade_gate.py <国> <基準の生> <腕の生>   四半期あたりの断りの数（種 1〜10 の平均・5 年ごと）
import sys,collections
K='r_ok r_surplus r_ship r_sea r_canned r_maxDep r_dependent r_weak'.split()+['sumForce','sumNeedLand','lsLandPower','landSurplus']
n0=sys.argv[1]
print('生','年',*K,sep='\t')
for nm,d in(('基線',sys.argv[2]),('腕',sys.argv[3])):
    A=collections.defaultdict(float);N=collections.Counter()
    for s in range(1,11):
        with open(f'{d}/warentry_s{s}.tsv',encoding='utf-8-sig') as f:
            h=f.readline().rstrip('\n').split('\t');ix=[h.index(k) for k in K]
            for l in f:
                c=l.rstrip('\n').split('\t')
                if c[2]!=n0: continue
                y=(int(c[1])-1783)//5
                if y>13: break
                N[y]+=1
                for k,i in zip(K,ix):
                    v=float(c[i] or 0);A[y,k]+=v if v==v else 0
    for y in sorted(N): print(nm,1783+5*y,*(f'{A[y,k]/N[y]:.3g}' for k in K),sep='\t')
