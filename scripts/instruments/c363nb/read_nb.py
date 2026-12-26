"""(2322) c363nb の読み手（世界の数＝記録だけ・腕の前に固定）。使い方：python -I -X utf8 read_nb.py <生のフォルダ> <種の始> <種の終>
①建国ごとの行：親の物価（直前の四半期・その四半期）、子の物価（建国の四半期から 4 つ）、k＝子の〈お金÷産出〉÷分かれる前の親の〈お金÷産出〉（お金＝sectreas_s・産出＝nation_s の建国の四半期の親と子）
②社会保障の水準が段（0・1/3・2/3・1）でない国×四半期＝勢力への譲歩が 0.15 刻みで動かした跡（表は清算と講和の後に書く＝施行が置き直す前に見える）
③段の法の譲歩（lawstep_s の writerCode 4）の行の数と、うち社会保障。表が無ければ〈表なし〉と書く。
人頭税の請求の前後の比は scripts/instruments/c350fm/fm_read.py の〈建国〉の行（cearn_s の在る種 1〜10 だけ）で読む。"""
import csv, os, sys
D, a, b = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
F = lambda x: float(x) if x not in ('', 'nan', None) else float('nan')
born = 0; bseeds = set(); off = 0; oseeds = set(); nrow = 0; conc = ss = 0; nolaw = []
for s in range(a, b + 1):
    S = list(csv.DictReader(open(f'{D}/sectreas_s{s}.tsv', encoding='utf-8-sig'), delimiter='\t'))
    want = {int(r['quarter']) + d for r in S for d in range(-1, 5)}; N = {}
    with open(f'{D}/nation_s{s}.tsv', encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); iq, iN, ig, ip, iv = (h.index(c) for c in ('quarter', 'nation', 'realGdpPerYear', 'priceLevel', 'socialSecurityEndShare'))
        for l in f:
            x = l.rstrip('\r\n').split('\t'); q = int(x[iq]); v = F(x[iv]); nrow += 1
            if q in want: N[q, x[iN]] = (F(x[ig]), F(x[ip]))
            if v == v and abs(3 * v - round(3 * v)) > 1e-6: off += 1; oseeds.add(s); print(f'種 {s} 段でない社会保障 四半期 {q} {x[iN]} {v:.4f}')
    for r in S:
        q, par, m = int(r['quarter']), r['parent'], F(r['movedMoney']) / F(r['parentMoney']); born += 1; bseeds.add(s)
        new = sorted({n for qq, n in N if qq == q} - {n for qq, n in N if qq == q - 1}); g = {n: N[q, n][0] for n in new}; tot = sum(g.values()) + N.get((q, par), (0, 0))[0]
        for n in new: print(f"種 {s} 建国 四半期 {q}（{r['year']} 年）{par}→{n} 州 {r['regions']} 親の物価 {N.get((q - 1, par), (0, float('nan')))[1]:.4f}・{N.get((q, par), (0, float('nan')))[1]:.4f} 子の物価 {'・'.join(f'{N[q + i, n][1]:.4f}' if (q + i, n) in N else '無し' for i in range(4))} k {m / (g[n] / tot) if g[n] > 0 else float('nan'):.3f}")
    p = f'{D}/lawstep_s{s}.tsv'
    if not os.path.exists(p): nolaw.append(s); continue
    for r in csv.DictReader(open(p, encoding='utf-8-sig'), delimiter='\t'):
        if r['writerCode'] == '4': conc += 1; ss += r['axis'] == 'SocialSecurity'
print(f'まとめ {D} 種 {a}〜{b}：建国 {born} 件（{len(bseeds)}/{b - a + 1} 種）・社会保障が段でない国×四半期 {off}/{nrow}（{len(oseeds)}/{b - a + 1} 種）・段の法の譲歩 {conc} 行（うち社会保障 {ss}）' + (f'・lawstep_s が無い種 {len(nolaw)}' if nolaw else ''))
