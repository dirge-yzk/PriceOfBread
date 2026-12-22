# (2202) 兵の給与に食の分を足した線 c338sp の記録：主な 5 か国の外も含む全ての国の〈訓練の充足 0・装備の充足・艦の数・席の受け取りの比〉を国ごとに並べる（記録だけ・門ではない）。
# 使い方：python -I -X utf8 pay_other.py <基準の生> <腕の生> <種の起点> <種の数>
# stock_s は 9 か国が四半期ごと・ほかの国は年 1 行＝行の数で割った割合で読む。seatPayRate（soldiervac_s）は基準〈受け取り÷基本の単価〉・腕〈受け取り÷（基本＋幹部の満額）〉＝定義が違うので前後を直に比べない（腕の 0.5 未満は基本の充足も低い疑い）。
import sys
B, A, SB, N = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
PER = ['1783-1801', '1802-1850', '1851-1950']
per = lambda y: 0 if y <= 1801 else 1 if y <= 1850 else 2
def rd(d, t, s):
    with open(f'{d}/{t}_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for l in f: yield ix, l.rstrip('\r\n').split('\t')
def load(d):
    st, sv = {}, {}
    for s in range(SB, SB + N):
        for ix, x in rd(d, 'stock', s):
            if float(x[ix['soldierK']]) <= 0: continue
            a = st.setdefault((x[ix['nation']], per(int(x[ix['year']]))), [0, 0, 0.0, 0.0, 0.0])
            a[0] += 1; a[1] += float(x[ix['trainingFillShare']]) <= 1e-9; a[2] += float(x[ix['capitalEquipFillShare']]); a[3] += float(x[ix['fleetUnitsStock']]); a[4] += float(x[ix['soldierK']])
        for ix, x in rd(d, 'soldiervac', s):
            v = float(x[ix['seatPayRate']])
            if v != v: continue
            a = sv.setdefault((x[ix['nation']], per(int(x[ix['year']]))), [0, 0, 0])
            a[0] += 1; a[1] += v < 1 - 1e-9; a[2] += v < 0.5
    return st, sv
b, a = load(B), load(A)
for p in range(3):
    print(f'== {PER[p]}（基準 | 腕）国\t行\t訓練 0 の割合\t装備の充足の平均\t艦の平均\t兵（千人）の平均\t席の比 <1 の割合\t<0.5 の割合')
    ks = sorted({k[0] for k in list(b[0]) + list(a[0]) if k[1] == p}, key=lambda n: -a[0].get((n, p), [0, 0])[1])
    def one(d, n):
        s = d[0].get((n, p)); v = d[1].get((n, p))
        if not s: return ['-'] * 7
        return [str(s[0]), f'{s[1]/s[0]:.2f}', f'{s[2]/s[0]:.2f}', f'{s[3]/s[0]:.1f}', f'{s[4]/s[0]:.1f}'] + ([f'{v[1]/v[0]:.2f}', f'{v[2]/v[0]:.2f}'] if v else ['-', '-'])
    for n in ks:
        x, y = one(b, n), one(a, n); print(n + '\t' + '\t'.join(f'{i}|{j}' for i, j in zip(x, y)))
    for nm, d in (('基準', b), ('腕', a)):
        t = [v for k, v in d[0].items() if k[1] == p]; print(f'全ての国 {nm}\t行 {sum(v[0] for v in t)}\t訓練 0 の行 {sum(v[1] for v in t)}')
