"""(2251) 計器 artfam_s（線 c348ag）の最初の読み＝線甲（来月の食の分を残す）を席へ出す条件 ①。記録だけ。
使い方：python -I -X utf8 artfam_read.py <生> <種の始め> <種の終わり>
決め（生を見る前・予言の文書）：不足＝人数×(1−充足)（充足 1 未満の行だけ）・母集合＝tier が Core か Integrated・全期間を 1 つに集めた和のうち b＜cMin の行の分。線 4 分の 3。死者の比と行の数の比、期ごとの値は隣に並べるだけ。"""
import collections as C, sys
from concurrent.futures import ProcessPoolExecutor as P
D, S0, S1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
ERA = ((1784, 1823), (1824, 1850), (1851, 1913), (1914, 1950))
def go(s):
    o = C.Counter()
    with open(f'{D}/artfam_s{s}.tsv', encoding='utf-8') as f:
        h = {k: i for i, k in enumerate(f.readline().rstrip('\n').split('\t'))}
        iy, it, ik, ib, ic, ir, iff, im = (h[k] for k in ('year', 'tier', 'artisanK', 'b', 'cMin', 'earned', 'foodFill', 'famineDeaths'))
        for l in f:
            v = l.rstrip('\n').split('\t'); y = int(v[iy]); e = next((f'{a}-{b}' for a, b in ERA if a <= y <= b), '1783')
            g = '本国' if v[it] in ('Core', 'Integrated') else '植民地格'; k = float(v[ik]); ff = float(v[iff]); d = float(v[im]); low = float(v[ib]) < float(v[ic])
            for ee in (e, '全期間'):
                o[g, ee, '行'] += 1; o[g, ee, '人月'] += k
                if float(v[ir]) < 0: o[g, ee, '赤字の行'] += 1
                if ff < 1:
                    o[g, ee, '不足の行'] += 1; o[g, ee, '不足'] += k * (1 - ff)
                    if low: o[g, ee, '不足の行_低'] += 1; o[g, ee, '不足_低'] += k * (1 - ff)
                o[g, ee, '死'] += d
                if low: o[g, ee, '死_低'] += d; o[g, ee, '低の行'] += 1
    return s, o
if __name__ == '__main__':
    with P(5) as p: R = dict(p.map(go, range(S0, S1 + 1)))
    T = C.Counter()
    for o in R.values(): T.update(o)
    q = lambda a, b: f'{a / b:.4f}' if b else '-'
    print('母集合\t期\t行\tb＜cMin の行の割合\t赤字の行の割合\t不足（人数×(1−充足)）のうち b＜cMin\t不足の行のうち\t死のうち\t不足÷人月\t死（千人・種の和）')
    for g in ('本国', '植民地格'):
        for e in [f'{a}-{b}' for a, b in ERA] + ['全期間']:
            z = lambda k: T[g, e, k]
            print(g, e, z('行'), q(z('低の行'), z('行')), q(z('赤字の行'), z('行')), q(z('不足_低'), z('不足')), q(z('不足の行_低'), z('不足の行')), q(z('死_低'), z('死')), q(z('不足'), z('人月')), round(z('死'), 1), sep='\t')
    print('種ごと（本国・全期間・不足のうち b＜cMin）\t' + ' '.join(f'{s}:{q(o["本国", "全期間", "不足_低"], o["本国", "全期間", "不足"])}' for s, o in R.items()))
