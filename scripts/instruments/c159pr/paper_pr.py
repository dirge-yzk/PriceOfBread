# (1473) c159pr 紙の台本（読むだけ）：今の盤面の生（trrail_s・trnation_s・10 種）から、世界の線路の和を自国の発見で f0・f1 に分け、
# 旗 RailPairedBuy の見込み（f の足しの財の比 rs・ls の小さい方×2＝対にできる割合〈推〉）を掛けた予言を並べる。普の 1913 年の線路 0 の種も数える。
# 使い方: python paper_pr.py <生のフォルダ> <札> [<財の比の表 summary_share_base.txt>]
import sys, os, csv
raw, tag = sys.argv[1], sys.argv[2]
share = sys.argv[3] if len(sys.argv) > 3 else None
YEARS = (1810, 1820, 1830, 1850, 1880, 1913, 1950)

def rows(name, s):
    p = os.path.join(raw, f'{name}_s{s}.tsv')
    if not os.path.exists(p): return None, []
    with open(p, encoding='utf-8') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd)
        return {k: i for i, k in enumerate(h)}, list(rd)

def fl(x):
    try: return float(x)
    except ValueError: return float('nan')

sh = {}
if share and os.path.exists(share):
    with open(share, encoding='utf-8', errors='replace') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd); ix = {k: i for i, k in enumerate(h)}
        for r in rd: sh[(int(r[ix['year']]), r[ix['f']])] = (fl(r[ix['railShare']]), fl(r[ix['locoShare']]))

tot = {}; prus = []; seeds = 0; unp = {}
for s in range(1, 11):
    hn, nr = rows('trnation', s); ht, tr = rows('trrail', s)
    if hn is None or ht is None: continue
    seeds += 1
    flag = {(r[hn['year']], r[hn['nation']]): r[hn['railGateFlag']] for r in nr}
    pt = 0.0; pflag = '?'
    for r in tr:
        y = int(r[ht['year']]); n = r[ht['nation']]
        f = flag.get((r[ht['year']], n), '?')
        t = fl(r[ht['railTrackEnd']])
        if y in YEARS: tot[(y, f)] = tot.get((y, f), 0.0) + t
        if y == 1913 and n == 'プロイセン': pt += t; pflag = f
    prus.append((s, pt, pflag))

print(f'# {tag}：{raw}（種 {seeds}）・1 種あたり（10 種の平均）')
print('year\tf\ttrackSum\trailShare\tlocoShare\tpairFactor(推)\ttrackPred(推)\tunpairedShare(推)')
for y in YEARS:
    for f in ('0', '1'):
        t = tot.get((y, f), 0.0) / max(1, seeds)
        rs, ls = sh.get((y, f), (float('nan'), float('nan')))
        k = 2 * min(rs, ls) if rs == rs else float('nan')
        print(f'{y}\t{f}\t{t:.4g}\t{rs:.4g}\t{ls:.4g}\t{k:.4g}\t{t * k:.4g}\t{abs(rs - ls):.4g}')
z = sum(1 for _, t, _ in prus if not (t > 0))
print('普の 1913 年の線路（種・和・自国の発見の旗）：' + ' '.join(f's{s}:{t:.4g}({f})' for s, t, f in prus))
print(f'普の 1913 年に線路 0 の種：{z}/{seeds}')
