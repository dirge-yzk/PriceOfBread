# (1754) dc §0-2 紙の台本：比の時計 w'=W/L（L＝平＋農＋W の売れ高・labor 表 Q4）で、旧の W0 の開く点と同じ比の点を行の d ごとに解く。
# 使い方: python -I -X utf8 clockpaper.py <括弧のある世界の生 n1> <今の世界の生> [W0=7854.08] [幅=0.1]
import sys, os, glob, csv, statistics as st
csv.field_size_limit(10**9)
def rows(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r)
        for x in r: yield dict(zip(h, x))
def traj(d):
    out = {}; ds = set()
    for p in sorted(glob.glob(os.path.join(d, 'clock_s*.tsv'))):
        s = os.path.basename(p)[7:-4]
        W = {}
        for x in rows(p):
            if x['kind'] == 'W': W[int(x['year'])] = float(x['worldTotalPerMonth'])
            elif x['kind'] == 'T': ds.add(int(x['decade']))
        L = {}
        for x in rows(os.path.join(d, f'labor_s{s}.tsv')):
            if int(x['quarter']) % 4 != 3: continue
            y = int(x['year']); L[y] = L.get(y, 0) + float(x['plainSoldPerMonth']) + float(x['farmSoldPerMonth'])
        for y, w in W.items():
            if y in L: out.setdefault(y, []).append((w, w / (L[y] + w)))
    yrs = sorted(out)
    return [(y, st.median(t[0] for t in out[y]), st.median(t[1] for t in out[y])) for y in yrs], sorted(x for x in ds if x > 1780)
n1, cur = sys.argv[1], sys.argv[2]
W0 = float(sys.argv[3]) if len(sys.argv) > 3 else 7854.08
wd = float(sys.argv[4]) if len(sys.argv) > 4 else 0.1
tn, decs = traj(n1); tc, _ = traj(cur)
dset = sorted({(x - 1780) / 10 for x in decs})
print(f'[1] 行の d（時計の行の年代から）: {dset}')
print('[2] n1（括弧のある世界・種の中央値）で旧の時計 S=1/2（W=W0·d）に初めて届く年と、その年の比 w\'=W/L・解いた W0\'_d=w\'/d')
sol = []
for d in dset:
    hit = next(((y, w, r) for y, w, r in tn if w >= W0 * d), None)
    if hit is None: print(f'  d={d:4.1f}\t届かない（n1 の W の最大 {max(w for _, w, _ in tn):.0f} < W0·d={W0*d:.0f}）'); continue
    y, w, r = hit; sol.append((d, r / d)); print(f'  d={d:4.1f}\t{y}\tW={w:.0f}\tw\'={r:.5f}\tW0\'_d={r/d:.6f}')
if sol:
    v = [x for _, x in sol]
    print(f'  W0\'_d の最大÷最小 = {max(v)/min(v):.2f}（1 本の W0\' で全ての行の開く点を写せるなら 1 に近い）・中央値 {st.median(v):.6f}')
rs = [r for _, _, r in tn]; rs2 = sorted(rs); hi = rs2[int(0.9 * (len(rs2) - 1))]
cand = {'規則a（dk [5] の W0 の規則を比に当てる＝0.8×w\'_hi÷(d_max×(1+幅/2))）': 0.8 * hi / (max(dset) * (1 + wd / 2)),
        '規則b（W0\'_d の中央値）': st.median(v) if sol else float('nan')}
def S(r, d, w0): s = (r / (w0 * d) - 1) / wd + 0.5; return min(1, max(0, s))
for name, w0 in cand.items():
    print(f'[3] {name}: W0\'={w0:.6f}')
    for lab, t in (('n1', tn), ('今', tc)):
        first = []
        for d in dset:
            y = next((y for y, _, r in t if S(r, d, w0) >= 0.5), None)
            first.append(f'd{d:g}:{y if y else "-"}')
        print(f'  {lab}: S≧1/2 に初めて届く年 ' + ' '.join(first))
print('[4] 比 w\' の軌道（種の中央値・10 年ごと）')
for lab, t in (('n1', tn), ('今', tc)):
    print('  ' + lab + ': ' + ' '.join(f'{y}:{r:.4f}' for y, _, r in t if y % 10 in (3, 5) and (y - 1783) % 20 in (0, 2)))
print('[5] 旧の時計（絶対量 W・W0）で S≧1/2 に初めて届く年（記録）')
for lab, t in (('n1', tn), ('今', tc)):
    print(f'  {lab}: ' + ' '.join(f'd{d:g}:' + str(next((y for y, w, _ in t if w >= W0 * d), '-')) for d in dset))
