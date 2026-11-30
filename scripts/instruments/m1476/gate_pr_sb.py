# (1476) 合流の写し：種の起点を環境変数 SB（既定 1）で替える（S11＝SB=11）。元の台本から変えたのは種の range の 1 行だけ。
# (1473) c159pr 腕の門（機構の観測量）と記録：trrail_s の末尾 5 列（procureGotRail・procureGotLoco・paired・unpairedRail・unpairedLoco）を
# trnation_s の railGateFlag（自国の発見）で f0・f1 に分けて年代ごとに足す。門＝全ての州×年で unpaired の和 ≦ 1e-6×(got の和)（事前登録の腕 B の機構の観測量）。
# 使い方: python gate_pr.py <生のフォルダ> <札> [<trnation_s のフォルダ＝刈り込みで消えた時の基準の生（バイト一致の表）>]
import sys, os, csv
raw, tag = sys.argv[1], sys.argv[2]
natdir = sys.argv[3] if len(sys.argv) > 3 else raw
COLS = ['procureGotRailUnitsPerYear', 'procureGotLocoUnitsPerYear', 'pairedUnitsPerYear', 'unpairedRailUnitsPerYear', 'unpairedLocoUnitsPerYear']
def rows(name, s):
    p = os.path.join(natdir if name == 'trnation' else raw, f'{name}_s{s}.tsv')
    if not os.path.exists(p): return None, []
    with open(p, encoding='utf-8') as f:
        rd = csv.reader(f, delimiter='\t'); h = next(rd)
        return {k: i for i, k in enumerate(h)}, list(rd)
def fl(x):
    try: return float(x)
    except ValueError: return float('nan')
acc = {}; seeds = 0; bad = 0; rowsN = 0; unpRows = 0
for s in range(int(os.environ.get("SB","1")), int(os.environ.get("SB","1")) + 10):
    hn, nr = rows('trnation', s); ht, tr = rows('trrail', s)
    if hn is None or ht is None: continue
    if any(c not in ht for c in COLS): print(f'種 {s}：列が無い'); continue
    seeds += 1
    flag = {(r[hn['year']], r[hn['nation']]): r[hn['railGateFlag']] for r in nr}
    for r in tr:
        y = int(r[ht['year']]); f = flag.get((r[ht['year']], r[ht['nation']]), '?')
        v = [fl(r[ht[c]]) for c in COLS]
        if any(x != x for x in v): bad += 1; continue
        rowsN += 1
        if v[3] + v[4] > 0: unpRows += 1
        k = (y // 10 * 10 if y < 1950 else 1950, f)
        a = acc.setdefault(k, [0.0] * 5)
        for i in range(5): a[i] += v[i]
print(f'# {tag}：{raw}（種 {seeds}・州×年 {rowsN}・非有限の行 {bad}）・10 種の和')
print('decade\tf\tgotRail\tgotLoco\tpaired\tunpairedRail\tunpairedLoco\tunpairedShare')
T = [0.0] * 5
for k in sorted(acc):
    a = acc[k]
    for i in range(5): T[i] += a[i]
    g = a[0] + a[1]
    print(f'{k[0]}\t{k[1]}\t' + '\t'.join(f'{x:.6g}' for x in a) + f'\t{(a[3] + a[4]) / g if g > 0 else float("nan"):.4g}')
g = T[0] + T[1]; u = T[3] + T[4]
print(f'全体：got {g:.6g}・paired {T[2]:.6g}・unpaired {u:.6g}（線路の財 {T[3]:.6g}・機関車 {T[4]:.6g}）・unpaired＞0 の州×年 {unpRows}')
ok = seeds == 10 and bad == 0 and g > 0 and u <= 1e-6 * g
print(f'門（unpaired の和 ≦ 1e-6×got の和・種 10・非有限 0・got＞0）：{"緑" if ok else "赤"}（比 {u / g if g > 0 else float("nan"):.3g}）')
