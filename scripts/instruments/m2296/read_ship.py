# (2296) 船の容量を開幕の値と月の比に分けて読む（ep の事前登録 [14]・記録だけ）：python -I -X utf8 read_ship.py <基準の生> <腕の生>
# 開幕の値＝opening_s の time=opened の shipCapacity。1・2・3 か月の比＝m1÷opened・m2÷m1・m3÷m2（前の時点との比）。4・8 四半期＝trnation_s の 1784・1785 年の shipCapacityEnd。幅＝10 対 10 の両側 5%（対にしない・2.10）
import sys,csv,statistics as st,math
N=('イギリス','スペイン','ポルトガル')
def rd(d,s):
    o={}
    with open(f'{d}/opening_s{s}.tsv',encoding='utf-8-sig',newline='') as f:
        for r in csv.DictReader(f,delimiter='\t'):
            if r['nation'] in N and r['time'] in('opened','m1','m2','m3'): o[r['nation'],r['time']]=float(r['shipCapacity'])
    with open(f'{d}/trnation_s{s}.tsv',encoding='utf-8-sig',newline='') as f:
        for r in csv.DictReader(f,delimiter='\t'):
            if r['nation'] in N and r['year'] in('1784','1785'): o[r['nation'],r['year']]=float(r['shipCapacityEnd'])
    return o
B=[rd(sys.argv[1],s) for s in range(1,11)];A=[rd(sys.argv[2],s) for s in range(1,11)]
print('国\t読む値\t基線\t腕\t差%\t幅%\t腕の種ごと')
for n in N:
    Q=[('開幕の値',lambda o:o[n,'opened']),('1か月÷開幕',lambda o:o[n,'m1']/o[n,'opened']),('2か月÷1か月',lambda o:o[n,'m2']/o[n,'m1']),('3か月÷2か月',lambda o:o[n,'m3']/o[n,'m2']),('2か月÷開幕',lambda o:o[n,'m2']/o[n,'opened']),('1784年末',lambda o:o[n,'1784']),('1785年末',lambda o:o[n,'1785'])]
    for k,f in Q:
        b=[f(o) for o in B];a=[f(o) for o in A];mb,ma=st.mean(b),st.mean(a);w=2.10*math.sqrt((st.variance(a)+st.variance(b))/10)
        print(n,k,f'{mb:.6g}',f'{ma:.6g}',f'{(ma/mb-1)*100:+.3f}{"*" if abs(ma-mb)>w else ""}',f'{w/mb*100:.3f}',' '.join(f'{x:.5g}' for x in a),sep='\t')
