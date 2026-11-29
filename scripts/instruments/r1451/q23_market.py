# (1451) 問い 2・3：機関車の行の接触（disccontact_s・discflow_s）と、線路・機関車・蒸気機関・鋼の市場（nationgood_s）と、発見の前の建設の買い（railspend_s）。
# python q23_market.py <名=フォルダ>...
import sys, csv, os, statistics as st
csv.field_size_limit(10**9)
def f(x):
    try: return float(x)
    except: return 0.0
DEC=[1800,1810,1820,1830,1840,1850,1870,1900]
# (1454) 合流：財は名前で選ぶ（番号を書かない）。元の名 GOODS は GoodIdGuardTests の〈財の表の直書き〉に当たった＝名だけ替えた（中身と働きは同じ）。
WATCH_NAMES=['線路','機関車','蒸気機関','鋼']
for a in sys.argv[1:]:
    name,d=a.split('=',1)
    print('=====',name,d)
    # 接触：機関車の行・運び手の財ごと・10 年ごとの額（10 種の和）と買い手の国×種の数
    cv={}; cb={}; flow={}
    for s in range(1,11):
        p=os.path.join(d,'disccontact_s%d.tsv'%s)
        if os.path.exists(p):
            with open(p,encoding='utf-8') as fh:
                r=csv.reader(fh,delimiter='\t'); next(r)
                for row in r:
                    if row[3]!='機関車': continue
                    k=(int(row[1])//10*10,row[5]); cv[k]=cv.get(k,0)+f(row[6]); cb.setdefault(k,set()).add((s,row[2]))
        p=os.path.join(d,'discflow_s%d.tsv'%s)
        if os.path.exists(p):
            with open(p,encoding='utf-8') as fh:
                r=csv.reader(fh,delimiter='\t'); next(r)
                for row in r:
                    k=(int(row[1])//10*10,row[2]); flow[k]=flow.get(k,0)+f(row[3])
    print(' 接触（機関車の行）：10 年ごと・運び手ごとの額の和（10 種）｜買い手の国×種')
    for k in sorted(cv):
        if k[0]<=1910: print('  %d %s %.1f | %d'%(k[0],k[1],cv[k],len(cb[k])))
    print(' discflow：世界の運び手の財の取引額（10 年ごと・10 種の和＝接触の分母の材料）')
    gs=sorted(set(k[1] for k in flow))
    for y in range(1800,1920,10):
        print('  %d '%y+' '.join('%s %.0f'%(g,flow.get((y,g),0)) for g in gs))
    # 市場
    acc={}
    for s in range(1,11):
        with open(os.path.join(d,'nationgood_s%d.tsv'%s),encoding='utf-8') as fh:
            r=csv.reader(fh,delimiter='\t'); h=next(r); ix={k:i for i,k in enumerate(h)}
            for row in r:
                g=row[ix['good']]; y=int(row[0])
                if g not in WATCH_NAMES or y not in DEC: continue
                e=acc.setdefault((g,y),{'prod':0,'dem':0,'imp':0,'stock':0,'px':[],'np':0})
                pr=f(row[ix['producedQty']]); e['prod']+=pr; e['dem']+=f(row[ix['demandQty']]); e['imp']+=f(row[ix['crossImportQty']]); e['stock']+=f(row[ix['stockQty']])
                if pr>0: e['np']+=1; e['px'].append(f(row[ix['priceMeanGold']]))
    print(' 市場（nationgood・年の行・10 種の和）：財 年 産出 需要 越境の輸入の量 在庫 産出のある国×種 その値段の中央')
    for g in WATCH_NAMES:
        for y in DEC:
            e=acc.get((g,y))
            if e: print('  %s %d %.0f %.0f %.0f %.0f %d %.3f'%(g,y,e['prod'],e['dem'],e['imp'],e['stock'],e['np'],st.median(e['px']) if e['px'] else float('nan')))
    # 発見の前の建設と保守の買い（旗 0 だけ正）
    pre={}
    for s in range(1,11):
        with open(os.path.join(d,'railspend_s%d.tsv'%s),encoding='utf-8') as fh:
            r=csv.reader(fh,delimiter='\t'); h=next(r); ix={k:i for i,k in enumerate(h)}
            for row in r:
                y=int(row[0])//10*10
                e=pre.setdefault(y,[0,0,0,0,set()])
                q=f(row[ix['preBuildLocoQty']])+f(row[ix['preMaintLocoQty']])
                e[0]+=f(row[ix['preBuildRailQty']])+f(row[ix['preMaintRailQty']]); e[1]+=q
                e[2]+=f(row[ix['postBuildRailQty']])+f(row[ix['postMaintRailQty']]); e[3]+=f(row[ix['postBuildLocoQty']])+f(row[ix['postMaintLocoQty']])
                if q>0: e[4].add((s,row[2]))
    print(' railspend（10 年ごと・10 種の和）：発見の前の線路の量・機関車の量｜発見の後の線路・機関車｜発見の前に機関車を買った国×種')
    for y in sorted(pre):
        if y<=1910: print('  %d %.0f %.0f | %.0f %.0f | %d'%(y,pre[y][0],pre[y][1],pre[y][2],pre[y][3],len(pre[y][4])))
