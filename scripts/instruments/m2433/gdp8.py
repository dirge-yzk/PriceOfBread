# (2316) 清と残り 8 国（1 国ずつと和）の実質の産出（年の値・q%4==2）：基線 20 種対腕 20 種・組どうし・両側 5% の幅。記録だけ・M と S11 の後に選んだ読み：python -I -X utf8 gdp8.py <基M> <基S11> <腕M> <腕S11>
import sys,math,collections,statistics as st
from concurrent.futures import ProcessPoolExecutor
N8='イギリス フランス オーストリア プロイセン ロシア オスマン 日本 アメリカ'.split(); Y=(1820,1850,1880,1913,1949)
def one(a):
    d,s=a; o=collections.Counter()
    with open(f'{d}/nation_s{s}.tsv',encoding='utf-8-sig') as f:
        h=f.readline().rstrip('\n').split('\t'); iq,iy,inn,ig=[h.index(c) for c in('quarter','year','nation','realGdpPerYear')]
        for l in f:
            c=l.rstrip('\n').split('\t'); y=int(c[iy])
            if int(c[iq])%4==2 and y in Y:
                v=float(c[ig] or 0); o['世界',y]+=v
                if c[inn] in N8: o['8 国の和',y]+=v
                if c[inn] in N8 or c[inn]=='清': o[c[inn],y]+=v
    return o
if __name__=='__main__':
    bm,bs,am,as_=sys.argv[1:5]; J=[(bm,s) for s in range(1,11)]+[(bs,s) for s in range(11,21)]+[(am,s) for s in range(1,11)]+[(as_,s) for s in range(11,21)]
    with ProcessPoolExecutor(5) as ex: R=list(ex.map(one,J))
    print('国','年','基M','腕M','比M','基S11','腕S11','比S11','比20対20','幅%',sep='\t')
    for n in ['世界','清','8 国の和']+N8:
        for y in Y:
            v=[r[n,y] for r in R]; b,a=v[:20],v[20:]; m=[st.mean(v[i:i+10]) for i in (0,10,20,30)]; mb=st.mean(b); w=2.024*math.sqrt((st.variance(a)+st.variance(b))/20)
            print(n,y,f'{m[0]:.4g}',f'{m[2]:.4g}',f'{m[2]/m[0]:.3f}',f'{m[1]:.4g}',f'{m[3]:.4g}',f'{m[3]/m[1]:.3f}',f'{st.mean(a)/mb:.3f}'+('*' if abs(st.mean(a)-mb)>w else ''),f'{w/mb*100:.1f}',sep='\t')
