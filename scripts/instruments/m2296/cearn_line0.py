# (2296) cearn_s の検算（ident.sh --rewritten-tables cearn_s@<この台本>）：cearn_line0.py <基準の表> <腕の表>   通れば終了 0
# 経路の外の列は全欄がバイトで一致・経路の 3 列は基準の行番号を測る木の行へ写した値と一致（ident_check._cearn_remap と同じ対応）。
# 違うのは 1 点だけ：行番号 0 の経路（Estate.cs:0＝呼び手が行を渡さない口）は行ではない＝写さず、同じ字を求める。ident_check はこれを〈写せない行〉と読み、Estate.cs の注が 1 字でも変わると表の全部を不一致にする。
# 木は環境 CEARN_BASE（既定 f80b48417）と CEARN_TREE（既定 D:/PoB_work/wt_m2296z）。
import csv,os,re,sys
R=os.path.dirname(os.path.abspath(__file__));sys.path.insert(0,os.path.join(R,'..','ident'))
import ident_check as I
T=os.environ.get('CEARN_TREE','D:/PoB_work/wt_m2296z')
I.CEARN.update(root=T,base=os.environ.get('CEARN_BASE','f80b48417'),tree=T)
memo={}
def want(v):
    if v not in memo: memo[v]=v if re.match(r'^[A-Za-z0-9_]+\.cs:0:',v) else I._cearn_remap(v)
    return memo[v]
n=mv=0
with open(sys.argv[1],encoding='utf-8',newline='') as a,open(sys.argv[2],encoding='utf-8',newline='') as b:
    ra,rb=csv.reader(a,delimiter='\t'),csv.reader(b,delimiter='\t');h=next(ra)
    if next(rb)!=h: print('見出しが違う');sys.exit(1)
    rc={i for i,c in enumerate(h) if c in I.CEARN_ROUTE_COLS}
    if len(rc)!=3: print('経路の列が 3 つでない');sys.exit(1)
    for x in ra:
        y=next(rb,None);n+=1
        if y is None or len(x)!=len(y): print(f'行 {n} の数が違う');sys.exit(1)
        for i,v in enumerate(x):
            if (want(v) if i in rc else v)!=y[i]: print(f'行 {n} 列 {h[i]} が違う：{v} → {y[i]}');sys.exit(1)
            mv+=v!=y[i]
    if next(rb,None) is not None: print('腕の行が多い');sys.exit(1)
print(f'行 {n}・経路の行番号を写した欄 {mv}・ほかは全欄一致')
