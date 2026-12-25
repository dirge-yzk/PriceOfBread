# (2289) 国が消える予約の鎖の数え：python -I -X utf8 chain_bg.py <計測の生のフォルダ> [種 …]   種ごとに 1 行と、最後に〈起きた種の数〉。
# 併合＝講和（cessp）の負け手が 1 州で、その州が渡った（cess に同じ peaceSeq の行）。再併合＝内戦の終わり（cwend）の reunifyReservedFlag=1。
# 併合は年までしか分からない＝同じ年を候補として多めに数える（再併合は四半期）。残骸の平和的な復帰の予約は、この 4 つの表に出ない＝数えられない。
import csv,sys,os
D=sys.argv[1];S=[int(x) for x in sys.argv[2:]] or range(1,11)
def rd(t,s):
    with open(os.path.join(D,f'{t}_s{s}.tsv'),encoding='utf-8',newline='') as f: return list(csv.DictReader(f,delimiter='\t'))
hit=[0,0,0];n=0
for s in S:
    n+=1;gone={r['peaceSeq'] for r in rd('cess',s)}
    an=[(int(r['year']),r['winner'],r['loser']) for r in rd('cessp',s) if r['loserRegionCount']=='1' and r['peaceSeq'] in gone]
    re=[(int(r['quarter']),int(r['year']),r['parentName'],r['rebelName'],r['parentUid'],r['rebelUid']) for r in rd('cwend',s) if r['reunifyReservedFlag']=='1']
    aa=[(a,b) for a in an for b in an if a[0]==b[0] and a[2]==b[1]]
    rr=[(a,b) for a in re for b in re if a[0]==b[0] and a[5]==b[4]]
    ar=[(a,b) for a in an for b in re if a[0]==b[1] and a[2]==b[2]]
    for i,x in enumerate((aa,rr,ar)): hit[i]+=bool(x)
    print(f'種 {s}\t併合 {len(an)}\t再併合 {len(re)}\t鎖の候補 併合どうし {len(aa)} 再併合どうし {len(rr)}\t親が併合で消えた再併合 {len(ar)}',*aa,*rr,*ar)
print(f'起きた種の数\t併合どうし {hit[0]}/{n}\t再併合どうし {hit[1]}/{n}\t親が併合で消えた再併合 {hit[2]}/{n}\t0 件の時の率の上限（片側 95%） {1-0.05**(1/n):.3f}')
