# -*- coding: utf-8 -*-
"""(1450) c156fx の記録の読み手（門ではない）：金利で為替を守る力の残り（事前登録 1 の前提 4）。

使い方: python fx_rec.py <名>=<生のフォルダ> [<名>=<生のフォルダ> ...]
読む表: nation_s*.tsv（国×四半期）。エンジンの関数を呼ばない。
政策金利 IR と兌換の度合い Conv は paper_fx.py と同じ近似（国債の政策金利の項から逆に解く）。
為替÷購買力平価の代理＝fxRate×priceLevel（paper_fx.py と同じ）。
金に縛られる行（Conv>=0.999）を除いた国×四半期で:
  - IR と log(fxRate×priceLevel) のピアソン相関
  - IR の三分位ごとの log(fxRate×priceLevel) の中央値
  - 同じ国の次の四半期の Δlog(fxRate) と IR の相関（1 四半期遅れの長い道）
"""
import sys, os, math, statistics

BOND_W, GOLD_DISC = 0.02, 0.6


def cols(h):
    return {n: i for i, n in enumerate(h.rstrip('\r\n').split('\t'))}


def pearson(xs, ys):
    n = len(xs)
    if n < 3:
        return float('nan')
    mx, my = sum(xs) / n, sum(ys) / n
    sxy = sum((x - mx) * (y - my) for x, y in zip(xs, ys))
    sxx = sum((x - mx) ** 2 for x in xs)
    syy = sum((y - my) ** 2 for y in ys)
    return sxy / math.sqrt(sxx * syy) if sxx > 0 and syy > 0 else float('nan')


def read(d):
    ir_l, dev_l, lag_ir, lag_dfx = [], [], [], []
    nseed = 0
    for s in range(1, 21):
        p = os.path.join(d, f'nation_s{s}.tsv')
        if not os.path.exists(p):
            continue
        nseed += 1
        prev = {}
        with open(p, 'r', encoding='utf-8') as f:
            c = cols(f.readline())
            it, idc, ifx, ipl, ipop = (c['bondPolicyRateTermPerYear'], c['bondConvertibilityDiscountMeanFactor'],
                                       c['fxRate'], c['priceLevel'], c['totalPopulationK'])
            iu = c.get('nationUid', c.get('nation'))
            for line in f:
                a = line.rstrip('\r\n').split('\t')
                try:
                    term, disc, fx, pl, pop = float(a[it]), float(a[idc]), float(a[ifx]), float(a[ipl]), float(a[ipop])
                except (ValueError, IndexError):
                    continue
                key = a[iu]
                if not (disc > 0) or term != term or not (pop > 0) or not (fx > 0) or not (pl > 0):
                    prev.pop(key, None)
                    continue
                ir = term / (BOND_W * disc)
                conv = min(1.0, max(0.0, (1.0 - disc) / (1.0 - GOLD_DISC)))
                pv = prev.get(key)
                if pv is not None and pv[1] < 0.999:
                    lag_ir.append(pv[0])
                    lag_dfx.append(math.log(fx / pv[2]))
                prev[key] = (ir, conv, fx)
                if conv < 0.999:
                    ir_l.append(ir)
                    dev_l.append(math.log(fx * pl))
    return nseed, ir_l, dev_l, lag_ir, lag_dfx


def main():
    for arg in sys.argv[1:]:
        name, d = arg.split('=', 1)
        nseed, ir_l, dev_l, lag_ir, lag_dfx = read(d)
        print(f'== {name}  種 {nseed}  金に縛られない国×四半期 {len(ir_l)}')
        if not ir_l:
            continue
        print(f'  相関 IR と log(為替×物価): {pearson(ir_l, dev_l):+.4f}')
        srt = sorted(ir_l)
        t1, t2 = srt[len(srt) // 3], srt[2 * len(srt) // 3]
        for lab, lo, hi in (('低', -1e9, t1), ('中', t1, t2), ('高', t2, 1e9)):
            v = [y for x, y in zip(ir_l, dev_l) if lo <= x < hi]
            if v:
                print(f'  IR の三分位 {lab}（{lo if lo > -1e8 else 0:.3f}〜）: n {len(v)}  log(為替×物価) の中央 {statistics.median(v):+.4f}')
        print(f'  1 四半期遅れ: n {len(lag_ir)}  相関 IR(t) と Δlog 為替(t→t+1): {pearson(lag_ir, lag_dfx):+.4f}')


if __name__ == '__main__':
    main()
