"""(2417) c385pdh の読み：労働時間の項を扶養力から消した線の生を、基線 m2416 の生と比べる（読むだけ）。
  合流：python -I -X utf8 read_pdh.py <線の M の生（種 1〜10）> <線の S11 の生（種 11〜20）> [--base <基線の M の生> <基線の S11 の生>]
  前半：python -I -X utf8 read_pdh.py --first <1 四半期の生> [--base …]      在る種だけで門⑤を読む
  自己の試し：python -I -X utf8 read_pdh.py --self
【線】登録 measurements/m2417_20261230_prereg_pdh.txt
  ⑤〔狙いの量〕最初の四半期・同じ種どうしの扶養力（anchor_s の capacity）の新÷旧が、親の capBase と arableSum から出した予言から 0.5% を超えて外れる国が 1 つでも→終了 1＝採らない
  W1〔世界の数〕世界の人口（popK の和・10〜12 月期）の 10 種の中央の新÷旧が、予言 1800 年 1.010・1900 年 .989・1950 年 .984 から 3% を超えて外れる（種 1〜10 と 11〜20 を別々に）→終了 3＝訳を 1 回読み、記録の先頭に書いて採る
【終了の番号】0＝どれにも当たらない／1＝⑤の破れ／3＝W1 だけの当たり／2＝決められない（表・列・種・国の欠け、数でない値）
【記録だけ】国の人口・扶養力・食の充足（anchor_s の foodFill）・実質の産出（nation_s の realGdpPerYear）の新÷旧（10 種の中央どうし）。同じ番号の種を対にするのは最初の四半期だけ。"""
import os, statistics as st, sys
A = sys.argv[1:]; B = ['D:/PoB_work/keep_2416/base_ins', 'D:/PoB_work/keep_2416/a11']
if '--base' in A: i = A.index('--base'); B = A[i + 1:i + 3]; A = A[:i] + A[i + 3:]
N9 = ['イギリス', 'フランス', 'プロイセン', 'ロシア', 'オーストリア', 'オスマン', '日本', 'アメリカ', '清']
YW = {1800: 1.010, 1900: .989, 1950: .984}; YS = (1800, 1850, 1900, 1913, 1950); TOL5, TOLW = .005, .03


class Undecided(Exception): pass


def table(d, name, s, cols):
    p = f'{d}/{name}_s{s}.tsv'
    if not os.path.isfile(p): raise Undecided(f'表が無い：{p}')
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t'); miss = [c for c in cols if c not in h]
        if miss: raise Undecided(f'列が無い：{p} {miss}')
        ix = [h.index(c) for c in cols]
        for l in f:
            v = l.rstrip('\r\n').split('\t'); yield [v[i] for i in ix]


def num(x, what):
    v = float(x) if x else float('nan')
    if v != v or abs(v) == float('inf'): raise Undecided(f'数でない値：{what} {x!r}')
    return v


def opening(d, s):
    """最初の四半期の {国: (扶養力, 土台, 耕地)}"""
    o = {}
    for q, n, c, cb, ar in table(d, 'anchor', s, ['quarter', 'nation', 'capacity', 'capBase', 'arableSum']):
        if q != '0': break
        o[n] = tuple(num(x, f'種 {s} {n}') for x in (c, cb, ar))
    return o


def predict(cap, cb, ar, hours):
    """新÷旧＝土台の比÷消す倍。耕地が決める国は土台が動かず、元の人口が決める国は 0.97 倍（耕地で受ける）。"""
    old = 1 - .015 * (hours - 12)   # 最初の四半期の時間は 12〜14
    return (1.0 if ar >= cb * .999 else max(cb * .97, ar) / cb) / old


def gate5(line, base, hours):
    bad = []; rows = []
    for n in N9:
        if n not in line or n not in base: raise Undecided(f'最初の四半期に {n} が無い')
        got = line[n][0] / base[n][0]; want = predict(*base[n], hours[n]); rows.append((n, got, want))
        if not abs(got / want - 1) <= TOL5: bad.append(n)
    return bad, rows


def hours0(d, s):
    o = {}
    for q, n, h in table(d, 'scalars', s, ['quarter', 'nation', 'workHoursValue']):
        if q != '0': break
        o[n] = num(h, f'時間 種 {s} {n}')
    return o


def years(d, s):
    w = {}; o = {}
    for q, y, n, p, c, ff in table(d, 'anchor', s, ['quarter', 'year', 'nation', 'popK', 'capacity', 'foodFill']):
        if int(q) % 4 != 3 or int(y) not in YS: continue
        y = int(y); w[y] = w.get(y, 0.0) + num(p, f'人口 種 {s} {n} {y}')
        if n in N9: o[('人口', n, y)] = float(p); o[('扶養力', n, y)] = float(c); o[('食の充足', n, y)] = float(ff)
    for q, y, n, g in table(d, 'nation', s, ['quarter', 'year', 'nation', 'realGdpPerYear']):
        if int(q) % 4 == 3 and int(y) in YS and n in N9: o[('実質の産出', n, int(y))] = float(g)
    if set(w) != set(YS): raise Undecided(f'年が欠けている：{d} 種 {s} {sorted(w)}')
    return w, o


def world(line, base):
    """line・base＝種ごとの {年: 人口}。返り＝当たった年と行"""
    bad = []; rows = []
    for y in YS:
        r = st.median(w[y] for w in line) / st.median(w[y] for w in base); want = YW.get(y); hit = want is not None and not abs(r / want - 1) <= TOLW
        rows.append((y, r, want, hit)); bad += [y] if hit else []
    return bad, rows


def selftest():
    b = {n: (1000.0, 1200.0, 1200.0) for n in N9}; b['フランス'] = (1000.0, 1200.0, 900.0); h = {n: 14.0 for n in N9}
    ln = {n: (1000 / .97, 0, 0) for n in N9}; ln['フランス'] = (1000.0, 0, 0)
    w0 = [{y: 100.0 for y in YS}] * 10; ck = []
    ck.append(('予言どおり', gate5(ln, b, h)[0] == [])); ck.append(('何もしない実装', len(gate5(b, b, h)[0]) == 8))
    for f, k in ((1.0049, 0), (1.0051, 1), (.9951, 0), (.9949, 1)):
        x = dict(ln); x['清'] = (1000 / .97 * f, 0, 0); ck.append((f'0.5% の端 {f}', len(gate5(x, b, h)[0]) == k))
    ck.append(('耕地へ替わる国', abs(predict(0, 1000.0, 985.0, 14.0) - .985 / .97) < 1e-12)); ck.append(('12 時間の国', predict(0, 1000.0, 900.0, 12.0) == .97))
    for f, k in ((1.0, []), (1.0402, []), (1.0405, [1800])):
        x = [{**w0[0], 1800: 100.0 * f, 1900: 98.9, 1950: 98.4}] * 10; ck.append((f'3% の端 {f}', world(x, w0)[0] == k))
    x = dict(ln); x['清'] = (float('nan'), 0, 0); ck.append(('数でない値は当たり', gate5(x, b, h)[0] == ['清']))
    x = dict(ln); del x['清']
    try: gate5(x, b, h); ck.append(('国の欠け', False))
    except Undecided: ck.append(('国の欠け', True))
    for n, ok in ck: print('当たり' if ok else '外れ', n)
    print(f'自己の試し {sum(o for _, o in ck)}/{len(ck)}'); return 0 if all(o for _, o in ck) else 1


def main():
    if A == ['--self']: return selftest()
    first = A[:1] == ['--first']; D = A[1:] if first else A
    if len(D) != (1 if first else 2) or len(B) != 2: raise Undecided('渡す物は〈線の M の生・線の S11 の生〉か〈--first 生〉')
    seeds = [(D[0 if s < 11 or first else 1], B[0 if s < 11 else 1], s) for s in range(1, 21)]
    if first: seeds = [x for x in seeds if os.path.isfile(f'{x[0]}/anchor_s{x[2]}.tsv')]
    if not seeds: raise Undecided('種が 1 つも無い')
    print('⑤〔狙いの量〕最初の四半期の扶養力の新÷旧（見た値／予言）'); bad5 = []; worst = 0
    for ld, bd, s in seeds:
        bad, rows = gate5(opening(ld, s), opening(bd, s), hours0(bd, s)); bad5 += [(s, n) for n in bad]; worst = max([worst] + [abs(g / w - 1) for _, g, w in rows])
        print(f'種 {s}\t' + ' '.join(f'{n} {g:.4f}/{w:.4f}' for n, g, w in rows))
    print(f'⑤ {"破れ " + str(bad5) if bad5 else "内"}・一番大きい外れ {100 * worst:.3f}%（線 0.5%）')
    if first: return 1 if bad5 else 0
    badw = []; rec = {}
    for g, name in ((range(1, 11), '種 1〜10'), (range(11, 21), '種 11〜20')):
        L, R = [], []
        for ld, bd, s in seeds:
            if s in g: L.append(years(ld, s)); R.append(years(bd, s))
        bad, rows = world([x[0] for x in L], [x[0] for x in R]); badw += [(name, y) for y in bad]
        print(f'W1〔世界の数〕世界の人口の新÷旧 {name}：' + ' '.join(f'{y}:{r:.4f}' + (f'（予言 {w}{"・当たり" if h else ""}）' if w else '') for y, r, w, h in rows))
        for what in ('人口', '扶養力', '食の充足', '実質の産出'):
            for n in N9:
                out = []
                for y in YS:
                    a, b = ([x[1][(what, n, y)] for x in X if (what, n, y) in x[1]] for X in (L, R)); m = st.median(b) if b else 0
                    out.append(f'{y}:{st.median(a) / m:.3f}' if a and m > 0 else f'{y}:無し')
                rec.setdefault((what, n), []).append(' '.join(out))
    print('記録（採否に使わない）：新÷旧＝10 種の中央どうし'); [print(f'{w}\t{n}\t' + '\t｜\t'.join(v)) for (w, n), v in rec.items()]
    r = 1 if bad5 else 3 if badw else 0
    print(f'結び：⑤ {"破れ＝採らない" if bad5 else "内"}・W1 {"当たり＝訳を 1 回読んで採る " + str(badw) if badw else "内"}・終了 {r}'); return r


sys.stdout.reconfigure(encoding='utf-8')
try: sys.exit(main())
except Undecided as e: print('決められない：' + str(e)); sys.exit(2)
