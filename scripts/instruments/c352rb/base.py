# 使い方: python -I -X utf8 base.py <生のフォルダ> <種,種..> [最後の年]
# 〈つながる州〉＝その種のその国で、期間の中に他州から 1 度でも買えた州（natGot の和＞0）。前半と後半はその州だけの並びで分け直す。飛び地の州は全州の列にだけ入る。
# 〈自州分〉＝表の procureGotUnitsPerYear（自州の在庫から買えた分だけ・他州の分は入らない）。〈全部〉＝線路の財＋機関車の買えた量＝自州分＋他州分。
# 旧い版の〈買÷欲〉は自州分÷欲しい量、〈他州分〉は他州分÷自州分だった＝base10.txt の 2 列はその読み。
import sys, csv
from collections import defaultdict
d=sys.argv[1]; seeds=sys.argv[2].split(','); last=int(sys.argv[3]) if len(sys.argv)>3 else 9999
NINE={'フランス','イギリス','アメリカ','プロイセン','オーストリア','ロシア','オスマン帝国','オスマン','日本','ドイツ'}
def f(x):
    try: v=float(x); return v if v==v else 0.0
    except: return 0.0
for grp in ('全国','清','清のほか'):
  tot=defaultdict(float)
  for s in seeds:
    rows=defaultdict(list)
    with open(f'{d}/trrail_s{s}.tsv',encoding='utf-8-sig') as fh:
        rd=csv.reader(fh,delimiter='\t'); h=next(rd); ix={n:i for i,n in enumerate(h)}
        for r in rd:
            if len(r)<len(h) or int(float(r[0]))>last: continue
            if grp=='清' and r[1]!='清': continue
            if grp=='清のほか' and r[1]=='清': continue
            rows[(int(float(r[0])),r[1])].append((r[2],f(r[ix['procureWantUnitsPerYear']]),f(r[ix['procureGotRailUnitsPerYear']]),f(r[ix['procureGotLocoUnitsPerYear']]),f(r[ix['procureGotUnitsPerYear']]),f(r[ix['natGotPhiLow']])+f(r[ix['natGotPhiMid']])+f(r[ix['natGotPhiHigh']]),f(r[ix['railTrackEnd']]),f(r[ix['needEnd']]),f(r[ix['g2Viol']])))
    link=defaultdict(float)
    for (y,n),v in rows.items():
        for x in v: link[(n,x[0])]+=x[5]
    t=defaultdict(float)
    ysum=defaultdict(float)
    for (y,n),v in rows.items():
        ysum[y]+=sum(x[6] for x in v)
        b=[(x[0],x[1],(x[2]+x[3])) for x in v if x[1]>1e-6]   # want は 2 財の和
        t['買えた和']+=sum(x[4] for x in v); t['他州から']+=sum(x[5] for x in v); t['欲しい和']+=sum(x[1] for x in v); t['g2']+=sum(x[8] for x in v)
        t['全部']+=sum(x[2]+x[3] for x in v)
        t['対の外']+=sum(abs(x[2]-x[3]) for x in v)
        bl=[x for x in b if link[(n,x[0])]>0]
        if len(bl)>=2 and sum(x[2] for x in bl)>0:
            k=len(bl)//2; F=sum(x[2] for x in bl[:k])/sum(x[1] for x in bl[:k]); B=sum(x[2] for x in bl[k:])/sum(x[1] for x in bl[k:])
            t['L国年']+=1; t['L差']+=F-B; t['L前']+=F>B
            fl=[x[2]/x[1] for x in bl]
            if min(fl)<0.1 and max(fl)>0.9: t['L同居']+=1
        if len(b)<2: continue
        g=sum(x[2] for x in b)
        if not g>0: continue
        t['国年']+=1
        fl=[x[2]/x[1] for x in b]
        k=len(b)//2
        F=sum(x[2] for x in b[:k])/sum(x[1] for x in b[:k]); B=sum(x[2] for x in b[k:])/sum(x[1] for x in b[k:])
        t['前半が上' if F>B else '後半が上']+=1; t['前半−後半']+=F-B
        W=sum(x[1] for x in b); m=g/W
        t['開き']+=(sum(x[1]*(z-m)**2 for x,z in zip(b,fl))/W)**.5
        t['充足']+=m
        if min(fl)<0.1 and max(fl)>0.9: t['0.1未満と0.9超が同居']+=1
        if min(fl)<=0: t['0の州がある']+=1
    ny=max(1,t['国年']); nl=max(1,t['L国年'])
    print(f"{grp} 種{s} 国年{ny:.0f} 充足平均{t['充足']/ny:.3f} 開き{t['開き']/ny:.4f} 前半が上{t['前半が上']:.0f}/後半{t['後半が上']:.0f} 前−後{t['前半−後半']/ny:+.4f} [つながる州 国年{t['L国年']:.0f} 前半が上{t['L前']/nl:.0%} 前−後{t['L差']/nl:+.4f} 同居{t['L同居']:.0f}] 同居{t['0.1未満と0.9超が同居']:.0f} 0の州{t['0の州がある']:.0f} 自州分{t['買えた和']:.4g} 他州÷自州{t['他州から']/max(1e-9,t['買えた和']):.3f} 自州÷欲{t['買えた和']/max(1e-9,t['欲しい和']):.3f} 全部{t['全部']:.4g} 全部÷欲{t['全部']/max(1e-9,t['欲しい和']):.3f} 他州÷全部{t['他州から']/max(1e-9,t['全部']):.3f} 対の外÷自州{t['対の外']/max(1e-9,t['買えた和']):.2g} g2違反{t['g2']:.0f} 線路和 "+' '.join(f"{y}:{ysum[y]:.4g}" for y in (1800,1820,1850,1870,1900,1930,1949) if y in ysum))
