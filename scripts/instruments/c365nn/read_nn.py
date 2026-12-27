"""(2332) c365nn の読み手（世界の数＝記録だけ・腕の前に固定）。使い方：python -I -X utf8 read_nn.py <生のフォルダ> <種の始> <種の終>
①建国ごとの行：子と親の物価・為替（建国の四半期から 6 つ）と、表が在る種では兌換の度合い・金本位の印（fiscal_s の月の行の四半期の末）。
②建国した国の兌換の停止（印が 1 から 0 へ変わった月）と、払えた率が 1 を割った月の数（建国から 8 四半期・fiscal_s）。
③教育：作った量が正で、不足が注文の 1e-6 以下の国×年（＝配給が最後の順位まで届いた）の数と、教育を作る国×年に対する割合（nationgood_s）。"""
import csv, os, sys
D, a, b = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
F = lambda x: float(x) if x not in ('', 'nan', None) else float('nan')
born = 0; bs = set(); full = tot = 0; fs = set(); dem = sh = 0
for s in range(a, b + 1):
    S = list(csv.DictReader(open(f'{D}/sectreas_s{s}.tsv', encoding='utf-8-sig'), delimiter='\t'))
    if S:
        want = {int(r['quarter']) + d for r in S for d in range(-1, 7)}; N = {}
        with open(f'{D}/nation_s{s}.tsv', encoding='utf-8-sig') as f:
            h = f.readline().rstrip('\r\n').split('\t'); iq, iN, ip, ix = (h.index(c) for c in ('quarter', 'nation', 'priceLevel', 'fxRate'))
            for l in f:
                q = int(l[:l.index('\t')])
                if q in want: x = l.rstrip('\r\n').split('\t'); N[q, x[iN]] = (F(x[ip]), F(x[ix]))
        C = {}; p = f'{D}/fiscal_s{s}.tsv'
        if os.path.exists(p):
            names = {n for _, n in N}
            with open(p, encoding='utf-8-sig') as f:
                h = f.readline().rstrip('\r\n').split('\t'); im, iN, iv, ig, ir = (h.index(c) for c in ('monthIndex', 'nation', 'convertibilityShare', 'onGold', 'payRateShare'))
                for l in f:
                    x = l.rstrip('\r\n').split('\t')
                    if x[iN] in names: C[int(x[im]), x[iN]] = (F(x[iv]), F(x[ig]), F(x[ir]))
        for r in S:
            q, par = int(r['quarter']), r['parent']; born += 1; bs.add(s)
            new = sorted({n for qq, n in N if qq == q} - {n for qq, n in N if qq == q - 1})
            row = lambda n, k: '・'.join(f'{N[q + i, n][k]:.4f}' if (q + i, n) in N else '無し' for i in range(-1, 7))
            print(f"種 {s} 建国 四半期 {q}（{r['year']} 年）{par}→{'・'.join(new)}\n  親の物価 {row(par, 0)}\n  親の為替 {row(par, 1)}")
            for n in new:
                print(f'  {n} の物価 {row(n, 0)}\n  {n} の為替 {row(n, 1)}')
                ms = sorted(m for m, nn in C if nn == n)[:24]
                if ms: print(f"  {n} の月ごとの 兌換・印：{' '.join(f'{C[m, n][0]:.2f}/{C[m, n][1]:.0f}' for m in ms)}\n  停止 {sum(C[u, n][1] > C[v, n][1] for u, v in zip(ms, ms[1:]))} 回・払えない月 {sum(C[m, n][2] < 1 - 1e-12 for m in ms)}/{len(ms)}")
    p = f'{D}/nationgood_s{s}.tsv'
    if os.path.exists(p):
        with open(p, encoding='utf-8-sig') as f:
            h = f.readline().rstrip('\r\n').split('\t'); ig, ip, id_, is_ = (h.index(c) for c in ('good', 'producedQty', 'demandQty', 'shortageQty'))
            for l in f:
                if '\t教育\t' not in l: continue
                x = l.rstrip('\r\n').split('\t')
                if x[ig] != '教育' or not F(x[ip]) > 0: continue
                tot += 1; dem += F(x[id_]); sh += F(x[is_])
                if F(x[is_]) <= 1e-6 * F(x[id_]): full += 1; fs.add(s)
print(f'まとめ {D} 種 {a}〜{b}：建国 {born} 件（{len(bs)}/{b - a + 1} 種）・教育が最後の順位まで届いた国×年 {full}/{tot}（{len(fs)}/{b - a + 1} 種）・不足÷注文 {sh / dem if dem else float("nan"):.4f}')
