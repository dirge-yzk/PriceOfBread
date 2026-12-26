# 国の無い土地の侵略の門（設計 D:/PoB_work/spare_1205/root1226_emptyland.md 版 3 の〈波の門〉）：python -I -X utf8 emptyland2.py <生> <種の起点> [種の数]
#   読む物は invade_s と warentry_s だけ（S11 も書く）。門の字と幅は走りの前に事前登録で固定する。
import csv,sys,collections as C,statistics as st
F=lambda v:float(v) if v not in('','nan','-',None) else float('nan')
IT=('Tax','Monopoly','Admin','Ship')
def main():
    d,b=sys.argv[1],int(sys.argv[2]);n=int(sys.argv[3]) if len(sys.argv)>3 else 10;rows=[];state=C.Counter()
    for s in range(b,b+n):
        for r in csv.DictReader(open(f'{d}/invade_s{s}.tsv',encoding='utf-8-sig'),delimiter='\t'):
            if r['targetIsNation']!='0': state[r['invader']]+=1
            else: rows.append((s,r))
    sub=[x for x in rows if x[1]['submitted']=='1']
    # W1 船の負担の式：母集合＝屈服し、取った後の最初の月の歩の時に標的の土地の全部を持っていた行
    seen=[x for x in sub if F(x[1]['landShipBurdenAddedLandCount'])==F(x[1]['landCount'])>0];out=len(sub)-len(seen)
    bad=[];rat=[]
    for s,r in seen:
        p,a=F(r['landShipBurdenIndex']),F(r['landShipBurdenAddedIndex']);rat.append(a/p if p>0 else 1.0 if a==0 else float('inf'))
        if not 0.9*p<=a<=1.1*p: bad.append((s,r['year'],r['invader'],r['target'],p,a))
    print(f'W1 屈服 {len(sub)} 行・母集合 {len(seen)} 行・除いた行 {out}（取った直後に土地が渡った・試合の終わり）・外れ {len(bad)} 行'+(f'・比 {min(rat):.4f}〜{max(rat):.4f}' if rat else ''))
    for x in bad: print('  外れ',*x)
    print('W1 判定:','読めない（母集合 0）' if not sub else '通った' if seen and not bad and out<=0.05*len(sub) else '破れた')
    neg=[]
    for s,r in rows:
        v=[F(r[f'land{k}PerMonth']) for k in IT]
        if not v[0]+v[1]-v[2]-v[3]>-1e-6*sum(map(abs,v)): neg.append((s,r['year'],r['invader'],r['target'],*('%.4g'%x for x in v)))
    print(f'W2 国の無い標的 {len(rows)} 行・見込みが正でない {len(neg)} 行');[print('  外れ',*x) for x in neg[:20]]
    print('W2 判定:','読めない（母集合 0）' if not rows else '破れた' if neg else '通った')
    for y in(5,20):
        q=[x for x in sub if F(x[1][f'land{y}yHeldCount'])==F(x[1]['landCount'])>0]
        if not q: print(f'{y} 年後 読める行が無い');continue
        E={k:sum(F(r[f'land{k}PerMonth']) for _,r in q) for k in IT};A={k:sum(F(r[f'land{y}y{k}PerMonth']) for _,r in q) for k in IT}
        net=lambda r:F(r[f'land{y}yTaxPerMonth'])+F(r[f'land{y}yMonopolyPerMonth'])-F(r[f'land{y}yAdminPerMonth'])-F(r[f'land{y}yShipPerMonth'])
        loss=[x for x in q if not net(x[1])>0]
        # 国をまたぐ和は通貨が違う＝比は国ごとに出し、門は行ごとの比の中央値（住民 1 人あたりでなく同じ行の中の比）で読む
        print(f'{y} 年後 読める行 {len(q)}/{len(sub)}（1 年の間、土地の全部を持っていた行）・実の損得が正でない {len(loss)} 行（{100*len(loss)/len(q):.0f}%）')
        for lab in['（全ての国）']+[k for k,_ in C.Counter(r['invader'] for _,r in q).most_common()]:
            m=[r for _,r in q if lab=='（全ての国）' or r['invader']==lab];o=[lab,len(m),f"負 {sum(not net(r)>0 for r in m)}"]
            for k in IT:
                e,a=[F(r[f'land{k}PerMonth']) for r in m],[F(r[f'land{y}y{k}PerMonth']) for r in m]
                o.append(f'{k} 行の比の中央 '+(f'{st.median(x/z if z>0 else 1.0 if x<=0 else float("inf") for x,z in zip(e,a)):.2f}')+('' if lab=='（全ての国）' else f'・和の比 {sum(e)/sum(a):.2f}' if sum(a)>0 else '・実 0'))
            print('  ',*o,sep=' ｜ ')
    for lab,y1 in(('1850 年まで',1850),('全期間',9999)):
        k=C.Counter(r['invader'] for _,r in rows if int(r['year'])<=y1);u=C.Counter(r['invader'] for _,r in sub if int(r['year'])<=y1)
        print(lab,'国の無い土地への侵略',sum(k.values()),'（うち屈服',sum(u.values()),'）',[(c,v,u[c]) for c,v in k.most_common()])
    print('国のある標的への侵略',sum(state.values()),state.most_common(6))
    for c in('清','マラータ同盟','フランス'): print(c,'種ごと（1850 年まで・仕掛け）',[sum(q==s and r['invader']==c and int(r['year'])<=1850 for q,r in rows) for s in range(b,b+n)])
if __name__=='__main__': main()
