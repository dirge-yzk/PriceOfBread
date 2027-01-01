# (2451) 合流（波393）の c393sel の狙いの量②を、登録の読みと〈不足を先月の記した需要で切った読み〉で並べる（腕の前に書いた・反証役 2 人の〈高〉への答え・読むだけ）。
#   python -I -X utf8 fam_sel.py <生 M>[,<生 S11>]
# 訳：paydownfam_s の shortQty＝Market.LastShortage は (2430)（bd668c9a2・2027-01-01）で〈記した需要−在る量〉から〈1 回目の注文−在る量〉へ意味が替わった。線 0.50 と紙の上の端 0.96 は替わる前の木（668caefeb）の数。
# 切った読み＝不足を min(shortQty, demandQty) に置く＝旧の定義（記した需要を超えない）の上の端で、旧の値そのものではない。
# 判じる条（予言の §3）：終わりの番号 0＝登録の②が 0.50 以上／1＝登録の②も切った読みも 0.50 未満／4＝登録の②は 0.50 未満・条 (a)〜(d) が全て立つ（止めて読む→採る側）／5＝登録の②は 0.50 未満・条のどれかが立たない（採らない）／2＝行が 20 本未満
import collections as C, csv, glob, random, re, sys
R = []; seeds = set()
for d in sys.argv[1].split(','):
    for p in sorted(glob.glob(f'{d}/paydown_s*.tsv')): seeds.add(int(re.search(r'_s(\d+)\.tsv$', p)[1]))
    for p in sorted(glob.glob(f'{d}/paydownfam_s*.tsv')):
        s = int(re.search(r'_s(\d+)\.tsv$', p)[1])
        with open(p, encoding='utf-8-sig') as f:
            for r in csv.DictReader(f, delimiter='\t'):
                x = {k: float(r[k]) for k in ('shortQty', 'oldQty', 'newQty', 'demandQty', 'pay', 'priceNext')}
                x.update(s=s, m=int(r['month']), y=int(r['year']), fd=int(r['fromDeep']), reg=r['region'], g=r['good'], stop=r['stop'], one=r['one']); R.append(x)
def parts(x, cut):
    h = min(x['shortQty'], x['demandQty']) if cut else x['shortQty']; o = min(x['oldQty'], h); return min(x['newQty'], h) - o, h - o
def fill(X, cut):
    v = [parts(x, cut) for x in X]; n, d = sum(a for a, _ in v), sum(b for _, b in v); return n / d if d > 0 else float('nan')
def boot(X, cut, n=2000):
    by = C.defaultdict(lambda: [0., 0.])
    for x in X: a, b = parts(x, cut); by[x['s']][0] += a; by[x['s']][1] += b
    k = sorted(by); r = random.Random(2451); o = []
    for _ in range(n):
        z = r.choices(k, k=len(k)); a, b = sum(by[i][0] for i in z), sum(by[i][1] for i in z); o.append(a / b if b > 0 else float('nan'))
    o.sort(); return o[int(.05 * n)], o[int(.95 * n) - 1]
R = [x for x in R if x['shortQty'] > 0]
print(f'種 {len(seeds)}・不足の在る行 {len(R)}・起きた種 {len({x["s"] for x in R})}')
if len(R) < 20: print('決められない（行が 20 本未満＝単体の門で決める）'); sys.exit(2)
rem = lambda x, cut: parts(x, cut)[1] - parts(x, cut)[0]
def side(nm, X):
    if not X: print(f'{nm}：行 0'); return
    f, c = fill(X, False), fill(X, True); a, b = boot(X, False), boot(X, True)
    print(f'{nm}：行 {len(X)}・登録の② {f:.3f}（種の引き直し 5〜95% {a[0]:.3f}〜{a[1]:.3f}）・切った② {c:.3f}（{b[0]:.3f}〜{b[1]:.3f}）'); return f, c, b[0]
A = side('全部', R); G = [x for x in (side('種 1〜10', [x for x in R if x['s'] <= 10]), side('種 11〜20', [x for x in R if x['s'] > 10])) if x]
T = sorted(R, key=lambda x: -rem(x, False)); tot = sum(rem(x, False) for x in R); TC = sorted(R, key=lambda x: -parts(x, True)[1]); top5 = fill(TC[5:], True)
ov = [x for x in R if x['shortQty'] > x['demandQty']]; sv = sum(rem(x, False) for x in ov) / tot if tot > 0 else 0.
print(f'不足が記した需要を超える行 {len(ov)}・不足の和の {sum(x["shortQty"] for x in ov) / sum(x["shortQty"] for x in R):.3f}・登録の読みで埋まらなかった隙間の {sv:.3f}')
ex = sum(max(0., x['shortQty'] - max(x['demandQty'], x['newQty'])) for x in R) / tot if tot > 0 else 0.
print(f'登録の読みで埋まらなかった隙間のうち、記した需要を超えた分 {ex:.3f}'); print(f'切った読みの分母の大きい 5 行を除いた切った② {top5:.3f}')
print('登録の読みの隙間の大きい 5 行：' + '｜'.join(f'種 {x["s"]} {x["y"]} 年 {x["reg"]} {x["g"]} 止まり {x["stop"]} 不足 {x["shortQty"]:.3g} 需要 {x["demandQty"]:.3g} 着 {x["newQty"]:.3g} 隙間の {rem(x, False) / tot:.3f}' for x in T[:5]))
g1, g2 = C.Counter(), C.Counter()
for x in R: g1[x['stop']] += rem(x, False); g2[x['stop']] += rem(x, True)
for nm, g in (('登録', g1), ('切った', g2)): t = sum(g.values()); print(f'{nm}の隙間の止まり方：' + '・'.join(f'{k} {v / t:.2f}' for k, v in g.most_common()) if t > 0 else f'{nm}：隙間なし')
z = [x for x in R if x['stop'] == 'NoBuy' and x['demandQty'] < 1e-6]; print(f'記した需要が 1e-6 未満の〈買えない〉の行 {len(z)}・登録の隙間の {sum(rem(x, False) for x in z) / tot if tot > 0 else 0:.3f}')
print('飢饉からの月ごと（登録・切った・行）：' + ' '.join(f'{k}:{fill(v, False):.2f}/{fill(v, True):.2f}/{len(v)}' for k in range(-3, 7) for v in [[x for x in R if x['fd'] == k]] if v))
for o in ('1', '0'):
    v = [x for x in R if x['one'] == o]
    if v: print(f'売り手 {"1 人" if o == "1" else "2 人以上"}：行 {len(v)}・登録 {fill(v, False):.3f}・切った {fill(v, True):.3f}')
f, c, lo = A
if f >= .5: print('条：登録の②が 0.50 以上＝通る'); sys.exit(0)
if not c >= .5: print('条：登録の②も切った②も 0.50 未満＝採らない'); sys.exit(1)
K = [('(a) 切った②が 2 つの組のどちらでも 0.50 以上・種の引き直しの下から 5% も 0.50 以上', len(G) == 2 and all(x[1] >= .5 for x in G) and lo >= .5), ('(b) 切った読みの分母の大きい 5 行を除いても 0.50 以上', top5 >= .5), ('(c) 登録の読みで埋まらなかった隙間の半分より多くが、記した需要を超えた分', ex > .5)]
for n, h in K: print(f'{"○" if h else "★"} {n}')
ok = all(h for _, h in K); print('条：' + ('〈止めて読む〉の (a)〜(c) が立つ。(d)＝狙いの量①と単体の門と止める線が全て通れば採る' if ok else '〈止めて読む〉の条のどれかが立たない＝採らない')); sys.exit(4 if ok else 5)
