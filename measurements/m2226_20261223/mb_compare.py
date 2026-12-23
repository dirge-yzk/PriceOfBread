import sys,math
sys.path.insert(0,'D:/PoB_work/wt_m2226/scripts/instruments/tools')
from statkit import perm_p
def rd(p):
    z={}
    for l in open(p,encoding='utf-8'):
        v=l.rstrip('\n').split('\t')
        if len(v)>=16 and v[0] in('全','清抜き'): z['\t'.join(v[:3])]=[float(i) for i in v[6:16]]
    return z
B=rd('D:/PoB_work/wt_m2226/measurements/m2226_20261223/read_mb_base.txt');A=rd('D:/PoB_work/m2226_w/mb_read_cg.txt')
C=rd('D:/PoB_work/wt_m2226/measurements/m2226_20261223/readM_mbcg/mb_read.txt')
m=lambda v:sum(v)/len(v)
print('国の組\t年\t量\t基線\tcg だけ\t変化\tp\tmb＋cg\tcg だけとの変化\tp')
for k in A:
    if all(map(math.isfinite,A[k]+B[k])):
        b,a,c=m(B[k]),m(A[k]),m(C[k])
        print(k,f'{b:.4g}',f'{a:.4g}',f'{100*(a/b-1):+.1f}%' if b else '-',f"{perm_p(A[k],B[k],'two')[0]:.4f}",f'{c:.4g}',f'{100*(c/a-1):+.1f}%' if a else '-',f"{perm_p(C[k],A[k],'two')[0]:.4f}",sep='\t')
