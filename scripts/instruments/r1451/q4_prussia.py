# (1451) 問い 4：国の 1913 年の線路（trrail_s の railTrackEnd の州の和）を、発見の年・railGateFlag・敷きの届き（procure）と並べる。
# python q4_prussia.py <名=フォルダ>... [--nation=プロイセン] [--year=1913]
import sys, csv, os
csv.field_size_limit(10**9)
nation='プロイセン'; Y=1913
args=[]
for a in sys.argv[1:]:
    if a.startswith('--nation='): nation=a.split('=')[1]
    elif a.startswith('--year='): Y=int(a.split('=')[1])
    else: args.append(a)
def f(x):
    try: return float(x)
    except: return 0.0
for a in args:
    name,d=a.split('=',1)
    print('=====',name,nation,Y)
    print('種\t発見の年\t州の数\tRailTrack 和\tneed 和\tφ(和)\t買った容量/年(発見〜Y の和)\twant 単位(和)\tgot 単位(和)\t在庫 0 の財月\t貯蓄で縛られた財月\t世界の RailTrack 和\t世界の発見済みの国の数(Y)\t世界の線路の lastDemand（Y・nationgood）\t自国の線路の値段')
    for s in range(1,11):
        dy=None; known=set()
        with open(os.path.join(d,'disc_s%d.tsv'%s),encoding='utf-8') as fh:
            r=csv.reader(fh,delimiter='\t'); next(r)
            for row in r:
                if row[0]=='E' and row[4]=='機関車':
                    if row[3]==nation: dy=int(row[2])
                    if int(row[2])<=Y: known.add(row[3])
        tr=nd=0; nreg=0; bought=want=got=z=sb=0; wtr=0
        with open(os.path.join(d,'trrail_s%d.tsv'%s),encoding='utf-8') as fh:
            r=csv.reader(fh,delimiter='\t'); h=next(r); ix={k:i for i,k in enumerate(h)}
            for row in r:
                y=int(row[0])
                if y==Y: wtr+=f(row[ix['railTrackEnd']])
                if row[1]!=nation or y>Y: continue
                if y==Y: tr+=f(row[ix['railTrackEnd']]); nd+=f(row[ix['needEnd']]); nreg+=1
                bought+=f(row[ix['boughtCapPerYear']])
                if 'procureWantUnitsPerYear' in ix:
                    want+=f(row[ix['procureWantUnitsPerYear']]); got+=f(row[ix['procureGotUnitsPerYear']]); z+=f(row[ix['procureStockZeroGoodMonths']]); sb+=f(row[ix['procureSavingsBindGoodMonths']])
        wd=0; px=float('nan')
        p=os.path.join(d,'nationgood_s%d.tsv'%s)
        if os.path.exists(p):
            with open(p,encoding='utf-8') as fh:
                r=csv.reader(fh,delimiter='\t'); h=next(r); ix={k:i for i,k in enumerate(h)}
                for row in r:
                    if row[ix['good']]!='線路' or int(row[0])!=Y: continue
                    wd+=f(row[ix['demandQty']])
                    if row[1]==nation: px=f(row[ix['priceMeanGold']])
        print('%d\t%s\t%d\t%.1f\t%.1f\t%.3f\t%.1f\t%.1f\t%.1f\t%.0f\t%.0f\t%.0f\t%d\t%.1f\t%.3f'%(s,dy if dy else '----',nreg,tr,nd,tr/nd if nd>0 else float('nan'),bought,want,got,z,sb,wtr,len(known),wd,px))
