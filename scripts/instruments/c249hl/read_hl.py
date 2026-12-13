# (1838) c249hl 空洞化の型 A（主食の好む食の割合 λ を月の流れの比で決める）の読み手。
# 呼び方: python -I -X utf8 read_hl.py --base-m <基線 M の生> --base-s <基線 S11 の生> --arm-m <腕 M の生> --arm-s <腕 S11 の生> [--m-seeds 1-10] [--s-seeds 11-20]
# 事前登録の紙の台本も同じ台本（腕＝基線を渡すと両側が同じ数になる＝今の盤面の数）。
# ① セントマイケルの型 A（M は種 8・S11 は種 18）：運びの能力が跳んだ四半期 q0 の前後。
#    同じ数え方の 2 本＝region（人口・稼ぎ・充足）と popclose（飢えの死）。蓄えの道は cpop（M だけ・S11 に cpop と fd は無い）。
# ② 植民地格の州の農民の層で、1 四半期に蓄えが 8 割以上減った州×四半期の件数（cpop・M だけ＝S11 に州ごとの蓄えの表は無い）。
# ③ 4 州×20 種の底÷ピーク（ピークより後の最小÷ピーク・region の populationK）：1/4 未満の数・1/10 未満の数・中央値。
# ④ 全ての国の主食の買い（f2_s・国×月）：1 回目（好む食）と 2 回目（安い食）の量・届かない食の割合・計器の λ＝1 の人口の割合。
import argparse, csv, glob, os, statistics, sys

csv.field_size_limit(1 << 30)
REG4 = ['セントマイケル', 'エドモントン', 'アリススプリングス', 'フォートウィリアム']
SM = 'セントマイケル'


def rng(s):
    a, b = s.split('-'); return list(range(int(a), int(b) + 1))


def rows(path):
    # 無い表は None（生成器の関数の中の return None は空の生成器になる＝外で分ける）
    return _rows(path) if os.path.exists(path) else None


def _rows(path):
    with open(path, encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd)
        ix = {k: i for i, k in enumerate(h)}
        for r in rd:
            if len(r) == len(h): yield ix, r


def fl(v):
    try: return float(v)
    except ValueError: return float('nan')


def region_series(d, sd, names):
    out = {n: {} for n in names}; tier = {}
    g = rows(os.path.join(d, f'region_s{sd}.tsv'))
    if g is None: return None, None
    for ix, r in g:
        n = r[ix['region']]
        q = int(r[ix['quarter']])
        tier[(q, n)] = r[ix['tier']]
        if n in out: out[n][q] = r
        out.setdefault('_ix', ix)
    return out, tier


def first_jump(ser, ix):
    qs = sorted(ser)
    for a, b in zip(qs, qs[1:]):
        t0, t1 = fl(ser[a][ix['transportCapEnd']]), fl(ser[b][ix['transportCapEnd']])
        if t1 >= 1000 and t0 < 600: return b
    return None


def part1(d, sd, lab, q0_fix=None):
    # q0_fix＝基線の q0（腕の側で跳びが無い時はそれに固定して読む＝事前登録 §4 の追記・腕の前の反証役の指摘 4）。返り値＝読んだ q0。
    ser, _ = region_series(d, sd, [SM])
    if ser is None: print(f'  {lab} 種 {sd}：region が無い'); return None
    ix = ser['_ix']; s = ser[SM]; q0 = first_jump(s, ix)
    if q0 is None and q0_fix is not None and q0_fix in s:
        q0 = q0_fix; print(f'  {lab} 種 {sd}：運びの能力の跳びが無い＝基線の q0={q0} に固定して読む')
    if q0 is None: print(f'  {lab} 種 {sd}：運びの能力の跳び（1000 以上・前の四半期 600 未満）が無い'); return None
    pop = lambda q: fl(s[q][ix['populationK']]) if q in s else float('nan')
    mean = lambda col, a, b: statistics.fmean([fl(s[q][ix[col]]) for q in range(a, b + 1) if q in s] or [float('nan')])
    fam = 0.0
    g = rows(os.path.join(d, f'popclose_s{sd}.tsv'))
    if g is not None:
        for jx, r in g:
            if r[jx['region']] == SM and q0 <= int(r[jx['quarter']]) <= q0 + 40: fam += fl(r[jx['deathsFamineK']])
    print(f'  {lab} 種 {sd}：q0={q0}（{s[q0][ix["year"]]}・{s[q0][ix["nation"]]}）人口 q0−1 {pop(q0-1):.4g}・q0+8 {pop(q0+8):.4g}・q0+40 {pop(q0+40):.4g}（÷q0−1＝{pop(q0+40)/pop(q0-1):.3f}）'
          f'・稼ぎ 月 q0+1〜+8 の平均 {mean("earnedPerMonth", q0+1, q0+8):.4g}・充足 q0+1〜+8 {mean("foodFillShare", q0+1, q0+8):.3f}・飢えの死 q0〜+40 {fam:.4g}')
    g = rows(os.path.join(d, f'cpop_s{sd}.tsv'))
    if g is None: print(f'  {lab} 種 {sd}：cpop が無い（農民の蓄えの道は読めない）'); return q0
    sav = {}
    for jx, r in g:
        if r[jx['region']] == SM and r[jx['className']] == '農民':
            q = int(r[jx['quarter']])
            if q0 - 2 <= q <= q0 + 4: sav[q] = (fl(r[jx['savingsStart']]), fl(r[jx['savings']]))
    path = '・'.join(f'{q}:{sav[q][1]:.4g}' for q in sorted(sav))
    keep = sav[q0 + 1][1] / sav[q0][0] if q0 in sav and q0 + 1 in sav and sav[q0][0] > 0 else float('nan')
    print(f'    農民の蓄え（四半期末）{path}・q0 の初め {sav.get(q0, (float("nan"),))[0]:.4g}→q0+1 の末＝残る割合 {keep:.3f}')
    return q0


def part2(d, seeds, lab):
    hit = tot = 0; seen = 0
    for sd in seeds:
        _, tier = region_series(d, sd, [])
        g = rows(os.path.join(d, f'cpop_s{sd}.tsv'))
        if g is None or tier is None: continue
        seen += 1
        for jx, r in g:
            if r[jx['className']] != '農民': continue
            q = int(r[jx['quarter']]); n = r[jx['region']]
            if tier.get((q, n)) != 'Colonial': continue
            s0, s1 = fl(r[jx['savingsStart']]), fl(r[jx['savings']])
            if not (s0 >= 1.0): continue
            tot += 1
            if s1 <= 0.2 * s0: hit += 1
    print(f'  {lab}：種 {seen} 本・植民地格の農民の州×四半期（初めの蓄え 1 以上）{tot}・8 割以上減った {hit}')
    return hit, tot


def part3(dm, ds, mseeds, sseeds, lab):
    res = {n: [] for n in REG4}
    for d, seeds in ((dm, mseeds), (ds, sseeds)):
        for sd in seeds:
            ser, _ = region_series(d, sd, REG4)
            if ser is None: continue
            ix = ser.get('_ix')
            for n in REG4:
                s = ser[n]
                if not s: continue
                qs = sorted(s); v = [fl(s[q][ix['populationK']]) for q in qs]
                k = max(range(len(v)), key=lambda i: v[i]); pk = v[k]
                if not (pk > 0): continue
                res[n].append(min(v[k:]) / pk)
    for n in REG4:
        x = res[n]
        if not x: print(f'  {lab} {n}：行が無い'); continue
        print(f'  {lab} {n}：種 {len(x)}・1/4 未満 {sum(1 for t in x if t < 0.25)}・1/10 未満 {sum(1 for t in x if t < 0.1)}・中央値 {statistics.median(x):.2f}')


def part4(dm, ds, mseeds, sseeds, lab):
    a = dict(got1=0.0, got2=0.0, need=0.0, unmet=0.0, lam1=0.0, pop=0.0); seen = 0
    for d, seeds in ((dm, mseeds), (ds, sseeds)):
        for sd in seeds:
            g = rows(os.path.join(d, f'f2_s{sd}.tsv'))
            if g is None: continue
            seen += 1
            for jx, r in g:
                a['got1'] += fl(r[jx['got1Qty']]); a['got2'] += fl(r[jx['got2Qty']]); a['need'] += fl(r[jx['marketNeedQty']])
                a['unmet'] += fl(r[jx['unmetFoodQty']]); a['lam1'] += fl(r[jx['lam1PopK']]); a['pop'] += fl(r[jx['allPopK']])
    print(f'  {lab}：種 {seen}・1 回目（好む食）{a["got1"]:.6g}・2 回目（安い食）{a["got2"]:.6g}・2 回目÷(1+2) {a["got2"]/(a["got1"]+a["got2"]):.4f}'
          f'・届かない÷市場の必要 {a["unmet"]/a["need"]:.4f}・計器の λ＝1 の人口÷全人口 {a["lam1"]/a["pop"]:.4f}')


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--base-m', required=True); ap.add_argument('--base-s', required=True)
    ap.add_argument('--arm-m', required=True); ap.add_argument('--arm-s', required=True)
    ap.add_argument('--m-seeds', default='1-10'); ap.add_argument('--s-seeds', default='11-20')
    ap.add_argument('--sm-m', type=int, default=8); ap.add_argument('--sm-s', type=int, default=18)
    o = ap.parse_args(); ms, ss = rng(o.m_seeds), rng(o.s_seeds); q0m = q0s = None
    for side, dm, ds in (('基線', o.base_m, o.base_s), ('腕', o.arm_m, o.arm_s)):
        print(f'== {side}（M {dm}・S11 {ds}）')
        print('① セントマイケルの型 A'); qm = part1(dm, o.sm_m, 'M', q0m); qs = part1(ds, o.sm_s, 'S11', q0s)
        if side == '基線': q0m, q0s = qm, qs
        print('② 植民地格の農民の蓄えの 8 割減（M だけ）'); part2(dm, ms, 'M')
        print('③ 4 州×20 種の底÷ピーク'); part3(dm, ds, ms, ss, '20 種')
        print('④ 主食の 1 回目と 2 回目'); part4(dm, ds, ms, ss, '20 種')


if __name__ == '__main__':
    main()
