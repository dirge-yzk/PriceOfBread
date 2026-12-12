# (1814) c242js 腕の前の反証役（opus）が書いた台本の写し。F を〈その年に株式会社を持つ国(hasJS)・持たない国(noJS)〉と〈最初の年の群 early/late/never〉に分けて数える。
# 呼び方：python -I -X utf8 paper_f_split.py <生のフォルダ> <種の起点> <種の数>　出力の列＝群 年 行数 中央 上10% 0.375以上の行数
import sys,os,statistics as st,collections
sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import paper_f as pf
d,sb,n=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]);K=11.5
rows=collections.defaultdict(list)
for s in range(sb,sb+n):
    sab,sa,hrow,cap,capn,fcn,fcs,first=pf.load(d,s,K)
    for k,v in sab.items():
        c=cap.get(k,0);cn=capn.get(k,0)
        if not(sa[k]>0 and c>0 and cn>0):continue
        F=K*v/sa[k]/(c/cn)
        fy=first.get(k[0]);y=pf.Q[k[1]]
        # state at that year: has JS already?
        has = fy is not None and (fy==0 or fy<=y)
        rows[('hasJS' if has else 'noJS',y)].append(F)
        g='never' if fy is None else ('late' if fy>1830 else 'early')
        rows[(g,y)].append(F)
for key in sorted(rows,key=lambda t:(t[0],t[1])):
    v=sorted(rows[key]);print(key[0],key[1],len(v),f'{st.median(v):.3g}',f'{v[int(0.9*(len(v)-1))]:.3g}',f'{sum(x>=0.375 for x in v)}')
