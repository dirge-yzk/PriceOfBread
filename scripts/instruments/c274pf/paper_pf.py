# -*- coding: utf-8 -*-
"""(1939) 線ロの紙の予言：基線の生（pband_s・nation_s）から、下の留め 0.4 が縛っていた所を数える。
買い値の楔（独占・距離・保険）は入れない（名目の値段÷参照だけ＝下側の見積もり）。
  python -I -X utf8 scripts/instruments/c274pf/paper_pf.py --base <生> [--seeds 1-10] [--goods <goods.json>] [--out <出力>]
各家計の財（必要が正の日用品・奢侈品と、必要が正の役務）について、国×年の本国の中央値 ln(値段÷(参照×物価))＋ln(その年の国の物価の平均)
＝名目の値段÷参照 が、留めの効き始め (1÷0.4)^(1÷弾力) を超えた国×年の割合と、その国×年で旧の因子 0.4 に対する新の因子 (参照÷値段)^弾力 の比の平均を出す。
"""
import argparse, csv, json, math, os, statistics, sys
from collections import defaultdict

csv.field_size_limit(1 << 30)


def seeds_of(s):
    a, b = s.split('-') if '-' in s else (s, s)
    return list(range(int(a), int(b) + 1))


def rows(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        for row in r:
            yield ix, row


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--base', required=True)
    ap.add_argument('--seeds', default='1-10')
    ap.add_argument('--goods', default='PriceOfBread.SimCore/goods.json')
    ap.add_argument('--out')
    a = ap.parse_args()
    gs = json.load(open(a.goods, encoding='utf-8-sig'))
    el = {g['name']: g['elasticity'] for g in gs if g['baseNeed'] > 0 and (g['tier'] in ('Daily', 'Luxury') or g['tier'] == 'Service')}
    tier = {g['name']: g['tier'] for g in gs}
    cells = defaultdict(lambda: [0, 0, 0.0])   # good -> [cells, bind, sum(new/old)]
    plhi = [0, 0]
    for s in seeds_of(a.seeds):
        pl = defaultdict(list)
        for ix, r in rows(os.path.join(a.base, f'nation_s{s}.tsv')):
            try:
                v = float(r[ix['priceLevel']])
            except ValueError:
                continue
            if math.isfinite(v) and v > 0:
                pl[(r[ix['nation']], r[ix['year']])].append(v)
        plm = {k: sum(v) / len(v) for k, v in pl.items()}
        for k, v in plm.items():
            plhi[0] += 1; plhi[1] += v > 2.5
        for ix, r in rows(os.path.join(a.base, f'pband_s{s}.tsv')):
            g = r[ix['good']]
            if g not in el:
                continue
            k = (r[ix['nation']], r[ix['year']])
            try:
                u = float(r[ix['lnPriceOverRefPlP50']])
            except ValueError:
                continue
            if not math.isfinite(u) or k not in plm:
                continue
            ln_nom = u + math.log(plm[k])
            e = el[g]
            c = cells[g]; c[0] += 1
            if e > 0 and ln_nom > math.log(1 / 0.4) / e:
                c[1] += 1; c[2] += math.exp(-e * ln_nom) / 0.4
    out = [f'# paper_pf base={a.base} seeds={a.seeds}（名目の値段÷参照・楔なし＝下側の見積もり）',
           f'国×年の物価の平均が 2.5 倍超: {plhi[1]}/{plhi[0]}',
           '財\t格\t弾力\t効き始め(倍)\t国×年\t縛っていた国×年\t割合\t新÷旧の因子の平均（縛っていた所）']
    for g in sorted(cells, key=lambda g: -cells[g][1] / max(cells[g][0], 1)):
        n, b, sm = cells[g]
        e = el[g]
        out.append(f'{g}\t{tier[g]}\t{e}\t{(1 / 0.4) ** (1 / e):.2f}\t{n}\t{b}\t{b / max(n, 1):.4f}\t{(sm / b if b else float("nan")):.4f}')
    text = '\n'.join(out) + '\n'
    if a.out:
        open(a.out, 'wb').write(text.encode('utf-8'))
    sys.stdout.write(text)


if __name__ == '__main__':
    main()
