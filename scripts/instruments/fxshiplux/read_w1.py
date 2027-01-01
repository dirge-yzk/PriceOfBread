"""fx/shiplux の狙いの量 W1：贅沢の割り当てが引いた船と乗組の見込み（lux_s の shipDue）の和 ÷ 実の払い（trnation_s の shipPaidPerYear＋crewPaidPerYear）の和。線と突き合わせ方は measurements/fx_shiplux_20270101_prereg.txt の 4 の W1 と 8。
使い方：python -I -X utf8 read_w1.py <生のフォルダ> <種の並び 例 141-150> ／ 手で作った小さい表での確かめ：read_w1.py selftest
突き合わせ：lux_s の年は四半期の末、trnation_s の年は 1 年の終わりに、どちらも進んだ後の年が入る＝年の字では 3 四半期ずれる。lux_s の quarter を 4 で割った商が同じ 4 行を 1 年とし、払いの表の 1784＋商 の行と並べる。期と 10 年は払いの表の年で切る。
片方の表にしか無い国×年は、分子からも分母からも外し、数と額を先に出す。払いの表の数でない行（年の終わりに国が無い）も、無い行と同じに扱う。外した額が、どちらかの期で、どちらかの側の 1% を超えたら決められない（9 か国だけの lux_s は、払いの側で捕まる）。
終了の番号：0＝両方の期で 0.9〜1.1／1＝外れた（採らない）／2＝決められない。額は国の通貨のままの和。"""
import sys, os, csv, io, math, collections, contextlib, tempfile
TERMS = ((1784, 1889), (1890, 1949)); LO, HI, DROP, FIRST = .9, 1.1, .01, 1784
class Bad(Exception): pass
def table(d, t, s):
    p = f'{d}/{t}_s{s}.tsv'
    if not os.path.exists(p): raise Bad(f'{p} が無い')
    with open(p, encoding='utf-8-sig', newline='') as f: yield from csv.DictReader(f, delimiter='\t', quoting=csv.QUOTE_NONE)
def load(d, seeds):
    due, paid = collections.defaultdict(float), {}
    for s in seeds:
        years = set(); last = -1
        for r in table(d, 'lux', s):
            if 'shipDue' not in r: raise Bad(f'種 {s} の lux_s に shipDue の列が無い＝直した木の生でない')
            q, y, v = int(r['quarter']), int(r['year']), float(r['shipDue']); last = max(last, q)
            if y != FIRST - 1 + (q + 1) // 4: raise Bad(f'種 {s} の四半期 {q} の年が {y}＝年の付き方が登録と違う')
            if not math.isfinite(v): raise Bad(f'種 {s} {y} {r["nation"]} の shipDue が数でない')
            due[s, FIRST + q // 4, r['nation']] += v
        for r in table(d, 'trnation', s):
            k = s, int(r['year']), r['nation']; years.add(k[1]); v = float(r['shipPaidPerYear']) + float(r['crewPaidPerYear'])
            if k in paid: raise Bad(f'{k} の払いの行が 2 つ')
            if math.isfinite(v): paid[k] = v
        if not years or min(years) != FIRST or FIRST + last // 4 != max(years): raise Bad(f'種 {s}：2 つの表の年の幅が違う（四半期の末 {last}・払いの年 {min(years, default=None)}〜{max(years, default=None)}）')
    return due, paid
def read(d, seeds):
    try: due, paid = load(d, seeds)
    except (Bad, KeyError, ValueError) as e: print(f'W1：決められない（{type(e).__name__} {e}）'); return 2
    both = due.keys() & paid.keys(); code = 0
    cut = lambda ks, a, b: [k for k in ks if a <= k[1] <= b]
    tot = lambda m, ks: math.fsum(m[k] for k in ks)
    def rat(ks): p = tot(paid, ks); return tot(due, ks) / p if p > 0 else math.nan
    print('== 片方の表にしか無い国×年（外した数と、その側の額の割合）')
    for a, b in TERMS:
        for nm, m in (('払いの行が無い（見込みの側）', due), ('lux_s の行が無い（払いの側）', paid)):
            al = cut(m, a, b); off = [k for k in al if k not in both]; t = tot(m, al); x = tot(m, off) / t if t > 0 else math.nan; bad = not x <= DROP; code = 2 if bad else code
            print(f'{a}〜{b} {nm}：{len(off)}/{len(al)} 国×年・額の {100 * x:.4f}%{"（★1% を超えた＝決められない）" if bad else ""}')
    print('== 見込みの和÷実の払いの和（1784 年と 1785 年は別の行）')
    for a, b in [(1784, 1784), (1785, 1785), (1786, 1789)] + [(y, y + 9) for y in range(1790, 1950, 10)]:
        ks = cut(both, a, b); z = [rat([k for k in ks if k[0] == s]) for s in seeds]; print(f'{a}〜{b}：{rat(ks):.4f}（払い {tot(paid, ks):.4g}・種ごとの最小と最大 {min(z):.3f} {max(z):.3f}）')
    for a, b in TERMS:
        ks = cut(both, a, b); t = tot(paid, ks); by = collections.defaultdict(list)
        for k in ks: by[k[2]].append(k)
        top = sorted(by.items(), key=lambda i: (-tot(paid, i[1]), i[0]))[:12]
        print(f'{a}〜{b} 国ごと（払いの大きい 12 か国）：' + '・'.join(f'{n} {rat(v):.3f}（払いの {100 * tot(paid, v) / t:.1f}%）' for n, v in top if t > 0))
    for a, b in TERMS:
        x = rat(cut(both, a, b)); ok = LO <= x <= HI; print(f'W1 {a}〜{b}：{x:.4f}（線 {LO}〜{HI}）→ {"通る" if ok else "★外れ"}')
        if not ok and code == 0: code = 2 if math.isnan(x) else 1
    print(f'W1 の結び：終了 {code}（{("通る", "★採らない", "★決められない")[code]}）'); return code
def selftest():
    """2 か国×種 1 つ×1784〜1949 年の手の表。見込みは払いの 1/4 を四半期ごとに置く＝比は全部 1。1784 年に払いの山を置く＝年の字で突き合わせると外れる。"""
    pay = lambda y, n: (1000.0 if y == FIRST else 10.0) * (3 if n == 'A' else 1)
    def run(f=1.0, first=1.0, lone=False, gone=False, col=True, shift=0):
        with tempfile.TemporaryDirectory() as d:
            with open(f'{d}/lux_s1.tsv', 'w', encoding='utf-8') as g:
                g.write('year\tquarter\tnation' + ('\tshipDue' if col else '') + '\n')
                for q in range(664):
                    for n in 'AB':
                        y = FIRST + q // 4
                        if n == 'B' and (lone or gone and q >= 42): continue
                        g.write(f'{FIRST - 1 + (q + 1) // 4 + shift}\t{q}\t{n}' + (f'\t{pay(y, n) / 4 * f * (first if y == FIRST else 1)!r}' if col else '') + '\n')
            with open(f'{d}/trnation_s1.tsv', 'w', encoding='utf-8') as g:
                g.write('year\tnation\tshipPaidPerYear\tcrewPaidPerYear\n')
                for y in range(FIRST, 1950):
                    for n in 'AB':
                        if n == 'B' and gone and y > 1794: continue
                        g.write(f'{y}\t{n}\t' + ('nan\tnan' if n == 'B' and gone and y == 1794 else f'{pay(y, n) * .75!r}\t{pay(y, n) * .25!r}') + '\n')
            o = io.StringIO()
            with contextlib.redirect_stdout(o): c = read(d, [1])
            return c, o.getvalue()
    bad = 0
    for nm, kw, code, text in (('合う表', {}, 0, '1784〜1784：1.0000'), ('見込みが 1.2 倍', {'f': 1.2}, 1, 'W1 1784〜1889：1.2000'), ('最初の年だけ 0.64', {'first': .64}, 1, '1784〜1784：0.6400'), ('1 か国が lux_s に無い', {'lone': True}, 2, '額の 25.0000%'),
                               ('1 か国が 1794 年の途中で消える（数でない行）', {'gone': True}, 0, '見込みの側）：1/'), ('船の列が無い', {'col': False}, 2, 'shipDue の列が無い'), ('年の付き方が違う', {'shift': 1}, 2, '年の付き方')):
        c, o = run(**kw); ok = c == code and text in o; bad += not ok; print(f'{nm}：終了 {c}（期待 {code}）' + ('' if ok else '★違う\n' + o))
    print('確かめ：' + (f'★{bad} 件違う' if bad else '期待どおり')); return 1 if bad else 0
if __name__ == '__main__':
    if sys.argv[1:] == ['selftest']: sys.exit(selftest())
    a, _, b = sys.argv[2].partition('-'); sys.exit(read(sys.argv[1].rstrip('/\\'), range(int(a), int(b or a) + 1)))
