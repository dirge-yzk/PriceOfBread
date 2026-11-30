"""(1480) sx：発火の条件により近い数（計器の国だけ＝cpop_s は州×POP）。
兵（classId 5）の popK＞1e-6 かつ、forced の輪の階級 0 の候補になり得る大衆（農民 1・工場労働者 2・使用人 12）の popK の和 ≦ 1e-6（Eps＝1e-9 千人）の州×四半期。
併せて〈≦0.001 千人（1 人）〉の件数。python count_cpop.py <dir>..."""
import sys, os, collections
EL = {'1', '2', '12'}
for d in sys.argv[1:]:
    files = sorted([f for f in os.listdir(d) if f.startswith('cpop_s') and f.endswith('.tsv')], key=lambda f: int(f[6:-4]))
    tot_eps = 0; tot_1 = 0; ev = collections.OrderedDict(); nat = set()
    for f in files:
        sd = int(f[6:-4])
        cur = None; sol = 0.0; el = 0.0
        def flush():
            global tot_eps, tot_1
            if cur is None: return
            if sol > 1e-6 and el <= 1e-3:
                tot_1 += 1
                if el <= 1e-6:
                    tot_eps += 1
                k = (sd, cur[2], cur[1]); e = ev.setdefault(k, [cur[3], cur[3], 0, 0.0]); e[1] = cur[3]; e[2] += 1; e[3] = max(e[3], sol)
        with open(os.path.join(d, f), encoding='utf-8') as fh:
            fh.readline()
            for line in fh:
                p = line.split('\t', 9)
                key = (p[0], p[2], p[3], p[1])
                nat.add(p[2])
                if key != cur:
                    flush(); cur = key; sol = 0.0; el = 0.0
                try: v = float(p[8])
                except ValueError: continue
                if p[5] == '5': sol += v
                elif p[5] in EL: el += v
            flush()
    print(f'## {d}: 種 {len(files)}・国 {len(nat)}・兵＞1e-6K かつ大衆（農民・工場労働者・使用人）≦1e-6K の州×四半期 {tot_eps}・同 ≦0.001K {tot_1}')
    for k, e in ev.items():
        print(f'  s{k[0]} {k[1]}（{k[2]}） {e[0]}〜{e[1]} {e[2]} 四半期・兵の最大 {e[3]:.4g}K')
