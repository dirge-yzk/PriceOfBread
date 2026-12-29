# (2405) 線 c381cx の働きの足しの読み（結果を見た後に組んだ・記録だけ・門ではない）。読むだけ・エンジンの関数は呼ばない。
#   python -I -X utf8 line_tax.py <生のフォルダ>:<種の始> ...
# 行ごとのずれ＝Σ|取った額−割り当てが引いた税|÷Σ割り当てが引いた税（lux_s の行ごと）・和のずれ＝その和の差。商人の届かない月＝mbill_s の ableK÷foodMonthsK（予言は 0.5% 未満）。
import sys
def F(x):
    try: return float(x)
    except ValueError: return float('nan')
def rows(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            v = l.rstrip('\n').split('\t'); yield [v[i] if i < len(v) else '' for i in ix]
for a in sys.argv[1:]:
    d, s0 = a.rsplit(':', 1); s0 = int(s0); T = K = D = A = M = 0.0
    for s in range(s0, s0 + 10):
        for t, k in rows(f'{d}/lux_s{s}.tsv', ['tax', 'taxTaken']):
            t, k = F(t), F(k)
            if t == t and k == k: T += t; K += k; D += abs(k - t)
        for x, y in rows(f'{d}/mbill_s{s}.tsv', ['ableK', 'foodMonthsK']):
            x, y = F(x), F(y)
            if x == x and y == y: A += x; M += y
    print(f'{d} 種 {s0}〜{s0+9}：行ごとのずれ {100*D/T:.4f}%・和のずれ {100*(K-T)/T:+.4f}%・ableK÷foodMonthsK {100*A/M:.4f}%')
