# (2053) c301cw の門の台本（紙の台本）。python -I -X utf8 gate_cw.py <基線の生> <腕の生> <種の起点> <種の数> [--parts <親の数え.tsv> <線の数え.tsv>]
# G1 桁の線：cons_s の plannedUnitsPerMonth×monthsCount（建設の量）を、全ての種の和で年ごとに比べ、腕÷基線が 1/10〜10 倍の外の年の数（0 で緑）。
#    国×年の外れは記録だけ（軌道が分かれるので門にしない）。
# G2 跳ね（種 5・72 四半期の使い捨ての数えの木）：州×月で〈うち建設の工賃〉が 1e5 を超えた件数（線の数えで 0 なら緑）。親の件数と旧の規則の数えを並べる。
import sys, os, csv, math
def tab(p):
    with open(p, encoding='utf-8', newline='') as f:
        r = csv.reader(f, delimiter='\t'); h = next(r); return h, list(r)
def fnum(s):
    try: return float(s)
    except: return float('nan')
MISS = []   # 追記 2：欠けが 1 つでもあれば G1 は赤（反証役の指摘 6）
def cons_by_year(d, s0, n):
    yr = {}; ny = {}
    for s in range(s0, s0 + n):
        p = os.path.join(d, f'cons_s{s}.tsv')
        if not os.path.exists(p): print(f'  欠け: {p}'); MISS.append(p); continue
        h, rows = tab(p); iy, inn, ip, im = h.index('year'), h.index('nation'), h.index('plannedUnitsPerMonth'), h.index('monthsCount')
        for r in rows:
            v = fnum(r[ip]) * fnum(r[im])
            if not math.isfinite(v): continue
            y = int(r[iy]); yr[y] = yr.get(y, 0.0) + v; k = (r[inn], y); ny[k] = ny.get(k, 0.0) + v
    return yr, ny
def g1(base, arm, s0, n):
    by, bn = cons_by_year(base, s0, n); ay, an = cons_by_year(arm, s0, n)
    out = 0; checked = 0; worst = (1.0, None)
    for y in sorted(set(by) | set(ay)):
        b, a = by.get(y, 0.0), ay.get(y, 0.0)
        if b <= 0 and a <= 0: continue
        checked += 1
        ratio = a / b if b > 0 else float('inf')
        if not (0.1 <= ratio <= 10.0): out += 1
        if worst[1] is None or abs(math.log(max(ratio, 1e-300))) > abs(math.log(max(worst[0], 1e-300))): worst = (ratio, y)
    nout = sum(1 for k in set(bn) | set(an) if bn.get(k, 0) > 0 and not (0.1 <= an.get(k, 0) / bn[k] <= 10.0))
    tb, ta = sum(by.values()), sum(ay.values())
    print(f'G1 壊さない門・桁（世界×年の建設の量・基線との比べで史実の門ではない）: 欠け {len(MISS)}・ 調べた年 {checked}・1/10〜10 倍の外 {out}・最も離れた年 {worst[1]} 比 {worst[0]:.4g}・全期の和 基線 {tb:.6g} 腕 {ta:.6g} 比 {ta/tb if tb>0 else float("nan"):.4g}')
    print(f'   記録：国×年で 1/10〜10 倍の外 {nout}（門にしない）')
    print(f'G1 判定: {"緑" if out == 0 and checked > 0 and not MISS else "赤"}')
def parts(p):
    with open(p, encoding='utf-8', newline='') as f: lines = f.read().split('\n')
    i2 = [i for i, l in enumerate(lines) if l.startswith('年\t月の通し')][0]
    h = lines[i2].split('\t'); idem, icon = h.index('記した需要'), h.index('うち建設の工賃')
    big_dem = big_con = 0; mx = 0.0; old_big = 0
    for l in lines[i2 + 1:]:
        if not l.strip(): continue
        c = l.split('\t'); d, w = fnum(c[idem]), fnum(c[icon])
        if d > 1e5: big_dem += 1
        if w > 1e5: big_con += 1
        if w > mx: mx = w
        # 同じ行の注（工賃の額・賃金）から旧の規則の量〈工賃の額÷賃金〉を数え直す＝同じ盤面の旧の規則
        tail = next((x for x in c if x.startswith('工賃の割合=')), '')
        if not (w > 0): continue   # 注は同じ州の建設があった行だけその州の物（他の行は前の州の値が残る）
        try:
            fee = float(tail.split('工賃の額=')[1].split()[0]); wage = float(tail.split('賃金=')[1].split()[0])
            if wage > 0 and fee / wage > 1e5: old_big += 1
        except Exception: pass
    return big_dem, big_con, mx, old_big
if __name__ == '__main__':
    a = sys.argv[1:]
    if '--parts' in a:
        i = a.index('--parts'); pp, lp = a[i + 1], a[i + 2]; a = a[:i] + a[i + 3:]
        for name, p in (('親', pp), ('線', lp)):
            bd, bc, mx, ob = parts(p)
            print(f'G2 {name}: 需要>1e5 の州×月 {bd}・うち建設の工賃>1e5 {bc}・建設の工賃の州×月の最大 {mx:.6g}・同じ行の旧の規則〈工賃の額÷賃金〉>1e5 {ob}')
        print(f'G2 判定（線の建設の工賃>1e5 が 0）: {"緑" if parts(lp)[1] == 0 else "赤"}')
    if len(a) >= 4: g1(a[0], a[1], int(a[2]), int(a[3]))
