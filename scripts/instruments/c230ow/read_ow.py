# (1776) c230ow 合流の読み手（記録だけ・門にしない）。
# 使い方：python -I -X utf8 read_ow.py <基線の生> <腕の生> <種の起点> <種の数>
# 出すもの：
#  [A] 5 行（＋狙いの外の缶詰・電動機）の最初の国と年（disc_s の E 行＝伝わりを含む実際の発見）・窓の内の種の数・1950 年までに開いた国の数（基線と腕）
#      加えて（追記 2）最初の年から 20 年の内（年≦初年＋20）に開いた国の数の種ごとの列と中央（紙の paper_ow.py と同じ数え方）
#  [B] 腕の engineer_s の T 行（未発見・時計の段 S＞0 の年）の世界の割合 s の分布（5 行）・加えて（追記 2）その種で最初の国が開いた年より前と後（後＝まだ開いていない国）に分けた中央
#  [C] 同じ盤面の旧と新の自国の項（旧＝x÷(x＋8.92e-4)・x＝a÷自国の労働・新＝s÷(s＋h)・h は腕の係数 0.005）を数え直した中央値と、旧≠新の行の数
#  [D] 計器の独立の確かめ：同じ四半期・同じ行の T 行の国ごとの a の和 t が worldEngineerPerMonth w を越えないこと・t÷w の中央
import sys, csv, collections, statistics
base, arm, s0, ns = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
seeds = list(range(s0, s0 + ns))
TARGET = ['ルブラン法', '甜菜糖', 'ガス灯', '機関車', '転炉鋼']
ROWS = TARGET + ['缶詰', '電動機']
WIN = {'ルブラン法': (1770, 1819), '甜菜糖': (1790, 1839), 'ガス灯': (1790, 1839), '機関車': (1810, 1859), '転炉鋼': (1830, 1889), '缶詰': (1790, 1830), '電動機': (1860, 1950)}
H_OLD, H_NEW = 8.92e-4, 0.005
def rows(p):
    try:
        with open(p, encoding='utf-8') as f:
            r = csv.reader(f, delimiter='\t'); h = next(r); return h, list(r)
    except FileNotFoundError:
        return None, []
def disc(d, label):
    print(f'[A] {label} {d}')
    first = collections.defaultdict(list); count = collections.defaultdict(list); c20 = collections.defaultdict(list); have = 0
    for s in seeds:
        h, R = rows(f'{d}/disc_s{s}.tsv')
        if h is None: continue
        have += 1
        ix = {k: i for i, k in enumerate(h)}
        ev = collections.defaultdict(list)
        for r in R:
            if r[ix['kind']] != 'E' or r[ix['row']] not in ROWS: continue
            ev[r[ix['row']]].append((int(r[ix['year']]), r[ix['nation']]))
        for row in ROWS:
            L = sorted(ev[row]); first[row].append(L[0] if L else None); count[row].append(len({n for _, n in L}))
            c20[row].append(len({n for y, n in L if y <= L[0][0] + 20}) if L else 0)
            if label == '腕': FIRSTY[(s, row)] = L[0][0] if L else None
    tot = 0
    for row in ROWS:
        F = first[row]; ys = [f[0] for f in F if f]; w = WIN[row]; inw = sum(1 for y in ys if w[0] <= y <= w[1])
        if row in TARGET: tot += inw
        who = collections.Counter(f[1] for f in F if f)
        print(f'  {row}{"" if row in TARGET else "（狙いの外）"}: 窓の内 {inw}/{have}・開いた種 {len(ys)}/{have}・初年 {sorted(ys)}・最初の国 {dict(who.most_common(5))}・開いた国の数 {count[row]}')
    print(f'  5 行の窓の内の合計 {tot}/{5 * have}')
    for row in ROWS:
        print(f'  20 年の内の国の数 {row}: {c20[row]}・中央 {statistics.median(c20[row]) if c20[row] else "-"}')
FIRSTY = {}
disc(base, '基線'); disc(arm, '腕')
ratios = []; sh = collections.defaultdict(list); shb = collections.defaultdict(list); sha = collections.defaultdict(list); oldv = []; newv = []; differ = 0; n_cmp = 0; maxrel = 0.0; nrel = 0; have = 0
for s in seeds:
    h, R = rows(f'{arm}/engineer_s{s}.tsv')
    if h is None or 'worldShare' not in h: continue
    have += 1
    ix = {k: i for i, k in enumerate(h)}
    asum = collections.defaultdict(float); wv = {}
    for r in R:
        if r[ix['kind']] != 'T': continue
        key = (r[ix['quarter']], r[ix['row']]); a = float(r[ix['engineerPerMonth']])
        asum[key] += a if a > 0 else 0
        w = float(r[ix['worldEngineerPerMonth']])
        if w == w: wv.setdefault(key, w)
        if r[ix['row']] not in TARGET or r[ix['knownFlag']] == '1' or r[ix['techTerm']] == 'nan': continue
        if not (float(r[ix['techTerm']]) > 0): continue
        x = float(r[ix['worldShare']]); lab = float(r[ix['ownLaborPerMonth']])
        if x == x:
            sh[r[ix['row']]].append(x); fy = FIRSTY.get((s, r[ix['row']]))
            (sha if fy is not None and int(r[ix['year']]) >= fy else shb)[r[ix['row']]].append(x)
        if x == x and lab > 0:
            xo = a / lab if a > 0 else 0; o = xo / (xo + H_OLD) if xo > 0 else 0; nw = x / (x + H_NEW) if x > 0 else 0
            oldv.append(o); newv.append(nw); n_cmp += 1
            if abs(o - nw) > 1e-12: differ += 1
    for key, w in wv.items():
        t = asum.get(key, 0.0)
        if w > 0: maxrel = max(maxrel, (t - w) / w); ratios.append(t / w); nrel += 1
print(f'[B] 腕の s の分布（未発見・技術の項が正・{have} 種）')
for row in TARGET:
    L = sorted(sh[row])
    if not L: print(f'  {row}: 標本なし'); continue
    pc = lambda p: L[min(len(L) - 1, int(p * len(L)))]
    print(f'  {row}: 標本 {len(L)}・中央 {pc(0.5):.2e}・90% {pc(0.9):.2e}・99% {pc(0.99):.2e}・最大 {L[-1]:.2e}')
    mb = statistics.median(shb[row]) if shb[row] else float('nan'); ma = statistics.median(sha[row]) if sha[row] else float('nan')
    print(f'    最初の国が開く前 標本 {len(shb[row])}・中央 {mb:.2e}｜後（まだ開いていない国）標本 {len(sha[row])}・中央 {ma:.2e}')
print(f'[C] 同じ行の旧と新の自国の項：比べた {n_cmp}・旧≠新 {differ}・旧の中央 {statistics.median(oldv) if oldv else "-"}・新の中央 {statistics.median(newv) if newv else "-"}')
print(f'[D] T 行の国ごとの a の和 t と世界の和 w：(t−w)÷w の最大 {maxrel:.3e}（1e-9 の桁以下なら計器の和が本体の和を越えない）・t÷w の中央 {statistics.median(ratios) if ratios else "-"}（四半期×行 {nrel}・代表の作り手の無い国は T 行に出ない＝t≦w）')
