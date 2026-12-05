# (1485) c161tb：portch_s の検算の台本（ident.sh の --rewritten-tables portch_s@scripts/instruments/c161tb/portch_check.py）。
#   python portch_check.py <基準の portch_s<種>.tsv> <腕の portch_s<種>.tsv>      0＝宣言どおり・1＝宣言の外の違い・2＝読めない
# 宣言（事前登録 measurements/m1485_20261201_prereg_tb.txt の [4]）：
#   (a) 見出し・行の数・鍵（year・nation・region）の並びが同じ。
#   (b) fareLandOldIndex・fareLandNewIndex 以外の全ての列がバイトで同じ。
#   (c) 腕の行で landKmOld・landKmNew が正で有限なら、fareLandOldIndex÷landKmOld と fareLandNewIndex÷landKmNew が相対 1e-9 で同じ（2 列は同じ倍率）。
#   (d) 腕と同じフォルダの trrail_s に同じ年×国×州の行があるとき：
#       railTrackEnd が 0 なら、腕の倍率は〈馬の倍率〉（基準の同じ州の、基準の trnation_s の railGateFlag が 0 の年の倍率）と相対 1e-9 で同じ。
#       railTrackEnd＞0 なら、腕の倍率は基準の同じ州の〈馬の倍率〉と〈線路の倍率〉（railGateFlag が 1 の年）の小さい方×(1−1e-9) 以上・大きい方×(1＋1e-9) 以下。
#       基準にその倍率の無い州（馬の倍率が 1 つに決まらない州を含む）は突き合わせない（数だけ出す）。
# 記録（判定に使わない・最初の出力の行に書く）：変わった行・(d) で突き合わせた行（線路 0・線路あり）・突き合わせなかった行。
# 標準ライブラリだけ（ident_check.py は -I で起こす）。
import math
import os
import sys

FARE = ('fareLandOldIndex', 'fareLandNewIndex')
REL = 1e-9


def read(p):
    with open(p, 'rb') as f:
        ls = f.read().split(b'\n')
    if ls and ls[-1] == b'':
        ls.pop()
    return [x.rstrip(b'\r').split(b'\t') for x in ls]


def num(b):
    s = b.decode('ascii', 'replace')
    if s in ('inf', '+inf'):
        return math.inf
    if s in ('nan', ''):
        return math.nan
    try:
        return float(s)
    except ValueError:
        return math.nan


def sibling(p, name):
    """同じフォルダの <name><種>.tsv（portch_s<種>.tsv の種を写す）。"""
    d, f = os.path.split(p)
    return os.path.join(d, f.replace('portch_s', name, 1))


def table(p, cols):
    """(year, nation, region…) の鍵 → 列の字。表か列が無ければ None。"""
    if not os.path.isfile(p):
        return None
    t = read(p)
    if not t:
        return None
    h = [x.decode('utf-8', 'replace') for x in t[0]]
    if any(c not in h for c in cols):
        return None
    ix = [h.index(c) for c in cols]
    return [tuple(r[i] for i in ix) for r in t[1:] if len(r) == len(h)]


def close(a, b):
    return abs(a - b) <= REL * max(abs(a), abs(b))


def mul(r, ix):
    """行の倍率（使う港の側・無ければ旧の港の側）。読めなければ None。"""
    for km, fare in (('landKmNew', 'fareLandNewIndex'), ('landKmOld', 'fareLandOldIndex')):
        k, f = num(r[ix[km]]), num(r[ix[fare]])
        if k > 0 and math.isfinite(k) and math.isfinite(f):
            return f / k
    return None


def main(pb, pa):
    try:
        B, A = read(pb), read(pa)
    except OSError as e:
        print(f'読めない {e}')
        return 2
    if not B or not A:
        print('空の表')
        return 2
    if B[0] != A[0]:
        print('(a) 見出しが違う')
        return 1
    h = [x.decode('utf-8', 'replace') for x in B[0]]
    need = ('year', 'nation', 'region', 'landKmOld', 'landKmNew') + FARE
    if any(c not in h for c in need):
        print('列が無い')
        return 2
    ix = {c: h.index(c) for c in need}
    fare_i = {ix[c] for c in FARE}
    if len(B) != len(A):
        print(f'(a) 行の数が違う 基準 {len(B) - 1}・腕 {len(A) - 1}')
        return 1
    # 基準の門（自国の発見）＝基準のフォルダの trnation_s の railGateFlag
    gate = {}
    tn = table(sibling(pb, 'trnation_s'), ('year', 'nation', 'railGateFlag'))
    for y, n, g in tn or ():
        gate[(y, n)] = g
    # 腕の線路＝腕のフォルダの trrail_s の railTrackEnd
    track = {}
    tt = table(sibling(pa, 'trrail_s'), ('year', 'nation', 'region', 'railTrackEnd'))
    for y, n, rg, t in tt or ():
        track[(y, n, rg)] = num(t)
    # 基準の州ごとの馬の倍率（門 0 の年）と線路の倍率（門 1 の年）
    horse, rail = {}, {}
    for r in B[1:]:
        if len(r) != len(h):
            print('(a) 基準の行の列の数が違う')
            return 2
        g = gate.get((r[ix['year']], r[ix['nation']]))
        k = mul(r, ix)
        if g is None or k is None:
            continue
        (horse if g == b'0' else rail).setdefault(r[ix['region']], []).append(k)

    def one(d, rg):
        v = d.get(rg)
        if not v:
            return None
        lo, hi = min(v), max(v)
        return lo if close(lo, hi) else None

    changed = dz = dr = skip = 0
    for n, (rb, ra) in enumerate(zip(B[1:], A[1:]), 2):
        if len(ra) != len(h):
            print(f'(a) 腕の行 {n} の列の数が違う')
            return 1
        for i in range(len(h)):
            if i not in fare_i and rb[i] != ra[i]:
                print(f'(b) 行 {n} の列 {h[i]} が違う（宣言の外）')
                return 1
        if any(rb[i] != ra[i] for i in fare_i):
            changed += 1
        ko, kn = num(ra[ix['landKmOld']]), num(ra[ix['landKmNew']])
        if ko > 0 and kn > 0 and math.isfinite(ko) and math.isfinite(kn):
            mo, mn = num(ra[ix['fareLandOldIndex']]) / ko, num(ra[ix['fareLandNewIndex']]) / kn
            if not (math.isfinite(mo) and math.isfinite(mn) and close(mo, mn)):
                print(f'(c) 行 {n}：2 列の倍率が違う 旧の港 {mo!r}・使う港 {mn!r}')
                return 1
        k = mul(ra, ix)
        t = track.get((ra[ix['year']], ra[ix['nation']], ra[ix['region']]))
        rg = ra[ix['region']]
        kh, kr = one(horse, rg), one(rail, rg)
        if k is None or t is None or not math.isfinite(t):
            skip += 1
        elif t == 0:
            if kh is None:
                skip += 1
            elif not close(k, kh):
                print(f'(d) 行 {n}：線路 0 の州の倍率 {k!r} が馬の倍率 {kh!r} と違う')
                return 1
            else:
                dz += 1
        else:
            if kh is None or kr is None:
                skip += 1
            elif not (min(kh, kr) * (1 - REL) <= k <= max(kh, kr) * (1 + REL)):
                print(f'(d) 行 {n}：線路のある州の倍率 {k!r} が馬 {kh!r} と線路 {kr!r} の間に無い')
                return 1
            else:
                dr += 1
    print(f'宣言どおり：行 {len(A) - 1}・変わった行 {changed}・(d) 線路 0 で突き合わせ {dz}・線路ありで突き合わせ {dr}・突き合わせなし {skip}')
    return 0


if __name__ == '__main__':
    if len(sys.argv) != 3:
        print('使い方：portch_check.py <基準の表> <腕の表>')
        sys.exit(2)
    sys.exit(main(sys.argv[1], sys.argv[2]))
