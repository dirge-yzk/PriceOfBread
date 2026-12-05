"""(1480) sx 反証の低 2：兵の条件を外した数え（計器の国だけ＝cpop_s は州×POP）。
階級 0 の候補になり得る大衆（農民 1・工場労働者 2・使用人 12）の popK の和 ≦ 1e-6 で、
大衆の外（兵 5 を含む他の階級）の popK の和 ＞ 1e-6（＝源がありうる）の州×四半期。兵の有無で分けて数える。
python count_cpop_any.py <dir>..."""
import sys, os
EL = {'1', '2', '12'}
for d in sys.argv[1:]:
    files = sorted([f for f in os.listdir(d) if f.startswith('cpop_s') and f.endswith('.tsv')], key=lambda f: int(f[6:-4]))
    n_any = 0; n_sol = 0; n_nosol = 0; regs = set()
    for f in files:
        sd = int(f[6:-4])
        acc = {}
        with open(os.path.join(d, f), encoding='utf-8') as fh:
            fh.readline()
            for line in fh:
                p = line.split('\t', 9)
                try: v = float(p[8])
                except ValueError: continue
                a = acc.setdefault((p[0], p[2], p[3], p[1]), [0.0, 0.0, 0.0])
                if p[5] in EL: a[0] += v
                elif p[5] == '5': a[1] += v
                else: a[2] += v
        for k, (el, sol, oth) in acc.items():
            if el <= 1e-6 and (sol + oth) > 1e-6:
                n_any += 1; regs.add((sd, k[1], k[2]))
                if sol > 1e-6: n_sol += 1
                else: n_nosol += 1
    print(f'## {d}: 種 {len(files)}・大衆≦1e-6K かつ他＞1e-6K の州×四半期 {n_any}（兵あり {n_sol}・兵なし {n_nosol}）・種×国×州 {len(regs)}')
    for r in sorted(regs)[:20]:
        print('  ', r)
