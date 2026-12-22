"""(2197) 記録の根の読み（門ではない）：切り下げた国と、対外資産（capitalAbroad）が名目 GDP の何倍まで積もったか。
使い方：python -I -X utf8 devalue_cap.py <種の起点> <本数> <札>=<生> [<札>=<生> …]
切り下げの最初の四半期＝nation_s の ledgerDevalueCumulative が初めて正になった四半期（横の数＝その時の累計÷年の名目 GDP）。
根＝CapitalMarket.cs の〈不信＝切り下げの累計÷月の名目 GDP−0.02〉× 投資家の貯蓄 × 5%。累計は大人の入れ替わりの率でしか薄れない（Politics.cs）＝一度の切り下げで一世代のあいだ毎四半期逃げる。"""
import sys
sb, n = int(sys.argv[1]), int(sys.argv[2])
for spec in sys.argv[3:]:
    lab, d = spec.split('=', 1)
    print(f'== {lab} {d}')
    print('種\t切り下げた国の数\tうち 1800 年より前\t最初の 3（四半期・国・累計÷GDP）\t対外資産が GDP の 1 倍を超えた国の数\t最大の 4（倍・国・四半期）\t1820 年の世界の対外資産÷世界の GDP（年末・各国の通貨の額の和どうし）')
    for s in range(sb, sb + n):
        dev, pk, end = {}, {}, {}
        with open(f'{d}/nation_s{s}.tsv', encoding='utf-8') as f:
            h = {c: i for i, c in enumerate(f.readline().rstrip('\n').split('\t'))}
            for l in f:
                a = l.rstrip('\n').split('\t')
                try: q = int(a[0])
                except ValueError: continue
                k = a[h['nation']]; v = float(a[h['ledgerDevalueCumulative']] or 0); g = float(a[h['nominalGdpPerYear']]); c = float(a[h['capitalAbroad']])
                if a[h['year']] == '1820': end[k] = (c, g)
                if v > 1e-6 and k not in dev: dev[k] = (q, v / g if g > 0 else -1)
                if g > 0 and c / g > pk.get(k, (0,))[0]: pk[k] = (c / g, q)
        big = sorted(((r, k, q) for k, (r, q) in pk.items() if r > 1), reverse=True)
        t = sum(g for _, g in end.values())
        print(s, len(dev), sum(q < 68 for q, _ in dev.values()), '・'.join(f'{q} {k} {x:.3f}' for q, k, x in sorted((q, k, x) for k, (q, x) in dev.items())[:3]),
              len(big), '・'.join(f'{r:.1f} {k} {q}' for r, k, q in big[:4]), f'{sum(c for c, _ in end.values()) / t:.3f}' if t > 0 else '-', sep='\t')
