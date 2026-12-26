# (2296) 船の容量と鉄道の年ごとの長い読み（trnation_s・全ての国・記録だけ）：python -I -X utf8 ship_long.py <基準の生> <腕の生>。幅＝10 対 10 の両側 5%（対にしない・2.10）
import sys,csv,statistics as st,math,collections
Y=('1784','1790','1800','1820','1850','1880','1913','1949');N=('イギリス','スペイン','ポルトガル','フランス','ネーデルラント','アメリカ')
def rd(d,s):
    o=collections.Counter()
    with open(f'{d}/trnation_s{s}.tsv',encoding='utf-8-sig',newline='') as f:
        for r in csv.DictReader(f,delimiter='\t'):
            if r['year'] in Y:
                v=float(r['shipCapacityEnd'] or 0);v=v if v==v else 0
                o['世界',r['year']]+=v
                if r['nation'] in N: o[r['nation'],r['year']]+=v
    return o
R=[[rd(d,s) for s in range(1,11)] for d in sys.argv[1:3]]
print('国\t年\t基線\t腕\t差%\t幅%')
for n in ('世界',)+N:
    for y in Y:
        b,a=[[o[n,y] for o in r] for r in R];mb,ma=st.mean(b),st.mean(a)
        if not mb: continue
        w=2.10*math.sqrt((st.variance(a)+st.variance(b))/10);print(n,y,f'{mb:.5g}',f'{ma:.5g}',f'{(ma/mb-1)*100:+.1f}{"*" if abs(ma-mb)>w else ""}',f'{w/mb*100:.1f}',sep='\t')
