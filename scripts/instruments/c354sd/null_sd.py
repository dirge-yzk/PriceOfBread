"""(2277) c354sd 紙の台本：何もしない実装と効きの無い組で read_sd.py の線がどう読むか。使い方：python -X utf8 null_sd.py <基線の M の生> <基線の S11 の生>"""
import sys, multiprocessing, itertools, random, statistics as st
sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); import read_sd as R
if __name__=='__main__':
    with multiprocessing.Pool(8) as p: X=p.map(R.one,[(sys.argv[1],s) for s in range(1,11)]+[(sys.argv[2],s) for s in range(11,21)],1)
    print('#### 1 何もしない（基線と同じ 20 種）'); R.report('同じ',X,X,True)
    print('#### 2 効きの無い組（種 1〜10 を基線・種 11〜20 を腕と見る）'); R.report('無効',X[:10],X[10:],True)
    rnd=random.Random(1); lo=[]; tri={n:[] for n in R.TRI}
    for _ in range(400):
        i=list(range(20)); rnd.shuffle(i); B=[X[k] for k in range(20)]; A=[X[k] for k in i]
        lo.append(min(R.med([R.rat(a.get(('staple',d),0),b.get(('staple',d),0)) for b,a in zip(B,A)]) for d in R.DEC))
    print('#### 3 主食の S1 の値（基線の 20 種を並べ替えて組む 400 回）5% 点・最小', sorted(lo)[20], min(lo))
