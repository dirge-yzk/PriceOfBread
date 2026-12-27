# (2340) c367hl 時短の法を工場の働き手だけへ：世界の門 M1・M2 と、工場の賃金の止めて読む線を生から読む。事前登録 measurements/m2340_20261227_prereg_hl.txt の [4]。
# 使い方：python -I -X utf8 read_hl.py gate <生のフォルダ>                 M1・M2（lwk_s と monlaw_s・在れば region_s）
#         python -I -X utf8 read_hl.py wage <基線の生> <この線の生>          工場の賃金（labor_s の plainRealPriceIndex＝賃金÷物価）の国ごとの比（種の中央）
# 期待の倍は設計の式から手で作る（エンジンの関数を呼ばない）。
import os, re, statistics as st, sys


def rows(d, t, s, cols):
    with open(os.path.join(d, f'{t}_s{s}.tsv'), encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t')
        miss = [c for c in cols if c not in h]
        if miss:
            sys.exit(f'門は赤：{t}_s{s}.tsv に列 {miss} が無い（着手前の木の生か）')
        ix = [h.index(c) for c in cols]
        for l in f:
            p = l.rstrip('\r\n').split('\t')
            if len(p) > max(ix):
                yield [p[i] for i in ix]


def seeds(d, t):
    return sorted(int(m.group(1)) for m in (re.fullmatch(t + r'_s(\d+)\.tsv', f) for f in os.listdir(d)) if m)


def y(h):
    return h / (1 + (h / 63.0) ** 8 / 7)


HOURS = {0: 8, 1: 10, 2: 12, 3: 14}
RATIO = {k: y(min(63.0, h * 6.0)) / y(63.0) for k, h in HOURS.items()}


CODE10, CODE8 = 1, 0
SEEN = 1e-6   # 届きがこれより小さい州は、倍が丸めで 1 になる（治める割合 1e-17 の植民地が在る）＝〈1 より小さい〉の母集合から除いて数を書く


def owners(d, s):
    """(四半期, 州)→持ち主（表の時点）。region_s が無ければ空（食い違いの内訳だけが読めない・門は読まない）。"""
    if not os.path.exists(os.path.join(d, f'region_s{s}.tsv')):
        return {}
    return {(int(q), r): n for q, n, r in rows(d, 'region', s, ['quarter', 'nation', 'region'])}


def gate(d):
    n = bad = nolaw = farm = farmbad = ten = tenlow = tiny = eight = mis = moved = 0
    worst = 0.0
    lo = 1.0
    ss = seeds(d, 'lwk')
    for s in ss:
        law = {(int(q), n_): int(float(v)) for q, n_, v in rows(d, 'monlaw', s, ['quarter', 'nation', 'ShorterHours'])}
        own = None
        for q, nat, reg, role, reach, mul, code in rows(d, 'lwk', s, ['quarter', 'nation', 'region', 'role', 'lawReachShare', 'lawHoursMulIndex', 'lawHoursCode']):
            q, role, reach, mul, code = int(q), int(role), float(reach), float(mul), int(code)
            if not role & 1:
                farm += 1
                farmbad += mul != 1.0
                continue
            n += 1
            if code not in RATIO:
                nolaw += 1
                continue
            e = abs(mul - (1 - reach * (1 - RATIO[code])))
            worst = max(worst, e)
            bad += not e <= 1e-6
            lo = min(lo, mul)
            if code == CODE10:
                if reach >= SEEN:
                    ten += 1
                    tenlow += mul < 1.0
                else:
                    tiny += 1
            eight += code == CODE8
            if code not in (law.get((q, nat)), law.get((q - 1, nat))):
                mis += 1
                own = owners(d, s) if own is None else own
                moved += own.get((q - 1, reg)) not in (None, nat)
    print(f'種 {len(ss)}・工場労働者の行 {n}・経済の月の法が無い {nolaw}・式との差が 1e-6 を超える {bad}・最大の差 {worst:.3g}・最も小さい倍 {lo:.6f}')
    print(f'10 時間の行（届き {SEEN:g} 以上）{ten}・うち倍が 1 より小さい {tenlow}・届きが {SEEN:g} より小さくて除いた 10 時間の行 {tiny}・8 時間の行 {eight}{"（標本なし）" if eight == 0 else ""}')
    print(f'記録：経済の月の法が、表の国の法（その四半期か前）と違う行 {mis}・うち前の四半期と持ち主が違う州 {moved}')
    print(f'ほかの層（農民・技師）の行 {farm}・倍が 1 でない {farmbad}')
    m1 = n > 0 and bad == 0 and nolaw == 0 and ten > 0 and tenlow == ten
    m2 = farm > 0 and farmbad == 0
    print('判定:', 'M1', '通る' if m1 else '破れ', '・M2', '通る' if m2 else '破れ')


ERAS = [(1816, 1849), (1850, 1899), (1900, 1949)]


def wages(d):
    out = {}
    for s in seeds(d, 'labor'):
        acc = {}
        for yr, nat, v in rows(d, 'labor', s, ['year', 'nation', 'plainRealPriceIndex']):
            v = float(v)
            for e in ERAS:
                if e[0] <= int(yr) <= e[1] and v == v:
                    acc.setdefault((nat, e), []).append(v)
        for k, v in acc.items():
            out.setdefault(k, []).append(st.mean(v))
    return out


def wage(a, b):
    A, B = wages(a), wages(b)
    hit = 0
    for k in sorted(A):
        if k not in B or len(A[k]) < 5 or len(B[k]) < 5:
            continue
        ma, mb = st.median(A[k]), st.median(B[k])
        r = mb / ma if ma > 0 else float('nan')
        f = not 0.5 <= r <= 2.0
        hit += f
        print(f'{k[0]}\t{k[1][0]}〜{k[1][1]}\t{ma:.4f}\t{mb:.4f}\t{r:.3f}\t種 {len(A[k])}/{len(B[k])}{"  止めて読む" if f else ""}')
    print('判定: 止めて読む国×年代', hit)


if __name__ == '__main__':
    {'gate': gate, 'wage': wage}[sys.argv[1]](*sys.argv[2:])
