# (1922) c270mt の門の台本（肉の値段のデータの 2 回目・門の型：世界）。(1917) c269mt の gate_mt.py を写し、GD4 の量を〈実際に買えた量＝demandQty−shortageQty〉へ替えた（反証役 v2 の中・腕の前）。
# 計器の生 TSV だけを読む（SimCore を呼ばない）。
# 使い方: python -I -X utf8 gate_mt.py <基線の ins> <腕の ins> [種の起点=1] [種の数=10]
#   合流は M に〈D:/PoB_work/keep_1921/base_ins と M の ins と 1〉、S11 に〈E:/PoB_work/keep_1921/a11 と S11 の ins と 11〉を渡す。
# 門（事前登録 measurements/m1922_20261215_prereg_mt.txt と同じ字）
#   GD2 向き：1900 年の英仏露清×{加工肉・干物}＝8 組で、値÷(小麦粉の値＋0.201) が基線の同じ種より上がった組が 7 以上の種が 8 以上。
#   GD4 向き：1900 年の加工肉・干物・缶詰の世界の実際に買えた量（demandQty−shortageQty）の和の 腕÷基線 が 1 未満の種が 8 以上。
#   （[記録] 欲しい量＝demandQty の和の比も並べて出す＝(1917) の GD4 の字）
#   GD5 費用の道（事前登録の追記 1〔腕の前・反証役の中〕で記録 R1 から門へ上げた）：1900 年の英仏露清×{加工肉・干物}＝8 組で、
#     pcost.unitCostCapW（作り手の単位の費用・容量の重み）が基線の同じ種より上がった組が 7 以上の種が 8 以上。行が無い組は上がらない側に数える。
#   （事前登録の追記 3〔腕の前・反証役の高〕：GD3〔比が 1.5〜4 の組が 6 以上〕と GD4 の下の端〔1/3 以上〕は記録へ下げた。
#     作者 2026-11-16 の門の決まり〔止める線・史実の桁の線 10 倍・単体の機構の試験〕に合わないため。桁の線〔目標 2〜3 の 1/10〜10 倍＝0.2〜30〕も記録で出す）
#   （GD1 の壊れない＝破綻・非有限・1e10 倍・計算量は合流の既存の読み手〔read_m1921.sh〕で読む。この台本は読まない）
# 記録（門にしない）：1900 年の世界の人口の比・作り手の州の数の 1 割を超える減り・畜産と漁獲の開幕 5 年の値の 3 倍超・遠征の数・革と石鹸とチーズと肥料の値の比。
import csv, os, sys

NATIONS = ('イギリス', 'フランス', 'ロシア', '清')
MEAT2 = ('加工肉', '干物')
MEAT3 = ('加工肉', '干物', '缶詰')
YEAR = 1900

def rows(path):
    with open(path, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t')
        head = next(r)
        ix = {h: i for i, h in enumerate(head)}
        for row in r:
            yield ix, row

def fnum(x):
    try:
        return float(x)
    except ValueError:
        return float('nan')

def pick(names, n):
    if n in names: return n
    c = sorted(x for x in names if x.endswith(n))
    return c[0] if c else None

def nationgood(d, s):
    t = {}
    for ix, row in rows(os.path.join(d, f'nationgood_s{s}.tsv')):
        if int(row[ix['year']]) != YEAR: continue
        t[(row[ix['nation']], row[ix['good']])] = (fnum(row[ix['priceMeanGold']]), fnum(row[ix['demandQty']]) - fnum(row[ix['shortageQty']]), fnum(row[ix['demandQty']]))
    return t

def ratios(t):
    names = {k[0] for k in t}
    out = {}
    for n in NATIONS:
        nm = pick(names, n)
        for g in MEAT2:
            v = float('nan')
            if nm is not None and (nm, g) in t and (nm, '小麦粉') in t:
                v = t[(nm, g)][0] / (t[(nm, '小麦粉')][0] + 0.201)
            out[(n, g)] = v
    return out

def meat3(t, j=1):
    # j=1：実際に買えた量（門）・j=2：欲しい量（記録）
    return sum(v[j] for k, v in t.items() if k[1] in MEAT3 and v[j] == v[j])

def unitcost(d, s):
    t = {}
    p = os.path.join(d, f'pcost_s{s}.tsv')
    if not os.path.exists(p): return t
    for ix, row in rows(p):
        if int(row[ix['year']]) != YEAR or row[ix['good']] not in MEAT2: continue
        t[(row[ix['nation']], row[ix['good']])] = fnum(row[ix['unitCostCapW']])
    return t

def cost_up(cb, ca):
    nb, na = {k[0] for k in cb}, {k[0] for k in ca}
    up, det = 0, []
    for n in NATIONS:
        xb, xa = pick(nb, n), pick(na, n)
        for g in MEAT2:
            vb = cb.get((xb, g), float('nan')) if xb else float('nan')
            va = ca.get((xa, g), float('nan')) if xa else float('nan')
            u = va == va and vb == vb and vb > 0 and va > vb
            up += u
            det.append(f'{n}・{g} {va / vb:.3f}' if vb == vb and va == va and vb > 0 else f'{n}・{g} -')
    return up, det

def worldpop(d, s):
    q = (YEAR - 1783) * 4
    seen = {}
    for ix, row in rows(os.path.join(d, f'nation_s{s}.tsv')):
        qq = int(row[ix['quarter']])
        if qq < q: continue
        if qq > q: break
        seen[row[ix['nation']]] = fnum(row[ix['totalPopulationK']])
    return sum(v for v in seen.values() if v == v)

def opening_px(d, s):
    acc = {}
    p = os.path.join(d, f'pxgoods_s{s}.tsv')
    if not os.path.exists(p): return acc
    for ix, row in rows(p):
        y = int(row[ix['year']])
        if not (1784 <= y <= 1788) or row[ix['goodName']] not in ('畜産', '漁獲'): continue
        acc.setdefault((row[ix['nation']], row[ix['goodName']]), []).append(fnum(row[ix['priceMean']]))
    return {k: sum(v) / len(v) for k, v in acc.items() if v}

def regions(d, s):
    p = os.path.join(d, f'goods_s{s}.tsv')
    t = {}
    for ix, row in rows(p):
        t.setdefault(int(row[ix['quarter']]), {})[(row[ix['nation']], row[ix['goodName']])] = fnum(row[ix['activeRegions']])
    return t

def count_lines(p):
    if not os.path.exists(p): return -1
    with open(p, 'rb') as f:
        return sum(1 for _ in f) - 1

def main():
    bd, ad = sys.argv[1], sys.argv[2]
    s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
    ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    gd2 = gd3 = gd4 = gd3m = gd4lo = gd4d = gd5 = 0
    rec, rec5 = [], []
    print('種\t組\t基線の比\t腕の比\t上がった\t1.5〜4')
    for s in range(s0, s0 + ns):
        tb, ta = nationgood(bd, s), nationgood(ad, s)
        rb, ra = ratios(tb), ratios(ta)
        up = band = mag = 0
        for k in rb:
            u = ra[k] == ra[k] and rb[k] == rb[k] and ra[k] > rb[k]
            b = ra[k] == ra[k] and 1.5 <= ra[k] <= 4.0
            m = ra[k] == ra[k] and 0.2 <= ra[k] <= 30.0
            up += u; band += b; mag += m
            print(f'{s}\t{k[0]}・{k[1]}\t{rb[k]:.4f}\t{ra[k]:.4f}\t{int(u)}\t{int(b)}')
        mb, ma = meat3(tb), meat3(ta)
        r4 = ma / mb if mb > 0 else float('nan')
        ok4 = r4 == r4 and r4 < 1.0
        mbd, mad = meat3(tb, 2), meat3(ta, 2)
        r4d = mad / mbd if mbd > 0 else float('nan')
        gd4d += r4d == r4d and r4d < 1.0
        lo4 = r4 == r4 and r4 >= 1.0 / 3.0
        u5, d5 = cost_up(unitcost(bd, s), unitcost(ad, s))
        gd5 += u5 >= 7
        rec5.append((s, u5, d5))
        gd2 += up >= 7; gd3 += band >= 6; gd4 += ok4; gd3m += mag == 8; gd4lo += lo4
        pb, pa = worldpop(bd, s), worldpop(ad, s)
        ob, oa = opening_px(bd, s), opening_px(ad, s)
        px3 = [f'{k[0]}・{k[1]} {oa[k]/ob[k]:.2f}' for k in ob if k in oa and ob[k] > 0 and oa[k] / ob[k] > 3]
        gb, ga = regions(bd, s), regions(ad, s)
        qs = sorted(set(gb) & set(ga))
        drop = []
        if qs:
            q = max(x for x in qs if x <= 524) if any(x <= 524 for x in qs) else qs[-1]
            for k, v in gb[q].items():
                if k[1] in ('畜産', '漁獲', '肉', '加工肉', '干物') and k in ga[q] and v > 0 and ga[q][k] < 0.9 * v:
                    drop.append(f'{k[0]}・{k[1]} {v:.0f}→{ga[q][k]:.0f}')
        else:
            q = -1
        side = []
        for g in ('革', '石鹸', 'チーズ', '肥料'):
            v = []
            names_b, names_a = {k[0] for k in tb}, {k[0] for k in ta}
            for n in NATIONS:
                nb, na = pick(names_b, n), pick(names_a, n)
                if nb and na and (nb, g) in tb and (na, g) in ta and tb[(nb, g)][0] > 0:
                    v.append(ta[(na, g)][0] / tb[(nb, g)][0])
            side.append(f'{g} ' + ('/'.join(f'{x:.2f}' for x in v) if v else '-'))
        inv_b, inv_a = count_lines(os.path.join(bd, f'invade_s{s}.tsv')), count_lines(os.path.join(ad, f'invade_s{s}.tsv'))
        rec.append((s, up, band, r4, ok4, pa / pb if pb > 0 else float('nan'), px3, q, drop, side, inv_b, inv_a, r4d))
    print('# 種ごと：種\tGD2 上がった組\tGD3 帯の内の組\tGD4 肉 3 財の買えた量 腕÷基線\tGD4 内\t[記録] 肉 3 財の欲しい量 腕÷基線\t[記録] 1900 年の世界の人口 腕÷基線\t[記録] 開幕 5 年の畜産・漁獲の値 3 倍超\t[記録] 作り手の州の数 −1 割超（四半期）\t[記録] 革・石鹸・チーズ・肥料の値 腕÷基線（英仏露清）\t[記録] 遠征の行 基線→腕')
    for r in rec:
        pop_flag = '' if 0.8 <= r[5] <= 1.25 else ' ★外'
        print(f'{r[0]}\t{r[1]}/8\t{r[2]}/8\t{r[3]:.4f}\t{int(r[4])}\t{r[12]:.4f}\t{r[5]:.4f}{pop_flag}\t{len(r[6])} {";".join(r[6])}\t{len(r[8])}（q{r[7]}） {";".join(r[8][:6])}\t{" ".join(r[9])}\t{r[10]}→{r[11]}')
    print('# GD5 種ごと：種\t単位の費用が上がった組\t組ごとの 腕÷基線')
    for r in rec5:
        print(f'{r[0]}\t{r[1]}/8\t{"; ".join(r[2])}')
    print(f'GD2\t{gd2}/{ns}\t{"通る" if gd2 >= 8 else "落ちる"}')
    print(f'GD4\t{gd4}/{ns}\t{"通る" if gd4 >= 8 else "落ちる"}')
    print(f'[記録] GD3 比 1.5〜4 の組が 6 以上の種\t{gd3}/{ns}')
    print(f'[記録] 桁の線 比 0.2〜30 に 8 組とも入る種\t{gd3m}/{ns}')
    print(f'[記録] GD4 の下の端 肉 3 財の買えた量 腕÷基線 1/3 以上の種\t{gd4lo}/{ns}')
    print(f'[記録] 欲しい量（demandQty・(1917) の GD4 の字）で 腕÷基線 1 未満の種\t{gd4d}/{ns}')
    print(f'GD5\t{gd5}/{ns}\t{"通る" if gd5 >= 8 else "落ちる"}')
    print(f'判定（GD2・GD4・GD5）\t{"通る" if gd2 >= 8 and gd4 >= 8 and gd5 >= 8 else "落ちる"}')

if __name__ == '__main__':
    main()
