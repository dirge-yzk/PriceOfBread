# (2349) 内戦の数（記録だけ・mh の事前登録の〈反乱側へ回る弾薬と馬が増える〉の読み）：python -I -X utf8 civil.py <基線の生>:<起点> <腕の生>:<起点>
#  nation_s の civilWarMonths（国×四半期の内戦の月）の和と、内戦に入った回数（前の四半期 0→正）。種ごとの値と両側 5% の幅（対にしない）
import csv, sys, math, statistics as st
from concurrent.futures import ProcessPoolExecutor
def one(a):
    d, s = a; m = 0; n = 0; prev = {}
    with open(f'{d}/nation_s{s}.tsv', encoding='utf-8', newline='') as h:
        r = csv.reader(h, delimiter='\t'); H = next(r); i, j, k = H.index('quarter'), H.index('nationUid') if 'nationUid' in H else H.index('nation'), H.index('civilWarMonths')
        for x in r:
            v = float(x[k] or 0); m += v
            if v > 0 and not prev.get(x[j], 0) > 0: n += 1
            prev[x[j]] = v
    return m, n
if __name__ == '__main__':
    R = []
    for g in sys.argv[1:3]:
        d, b = g.rsplit(':', 1); b = int(b)
        with ProcessPoolExecutor(5) as ex: R.append(list(ex.map(one, [(d, s) for s in range(b, b + 10)])))
    for i, nm in enumerate(('内戦の月（国の和）', '内戦に入った回数')):
        a, b = [x[i] for x in R[0]], [x[i] for x in R[1]]; w = 2.101 * math.sqrt(st.variance(a) / 10 + st.variance(b) / 10)
        print(nm, f'基線 {st.mean(a):.1f}', f'腕 {st.mean(b):.1f}', f'比 {st.mean(b) / st.mean(a):.3f}' if st.mean(a) else '-', f'幅 ±{w:.1f}', '幅の外' if abs(st.mean(b) - st.mean(a)) > w else '幅の内', *(f'{v:.0f}' for v in a), '|', *(f'{v:.0f}' for v in b), sep='\t')
