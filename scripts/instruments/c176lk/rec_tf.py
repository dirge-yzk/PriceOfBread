# (1516) c168lk：(1510) c167tf の台本の写し（中身は同じ・生の道は引数＝基準 m1515 は D:/PoB_work/keep_1515/base_ins・a11＝E:/PoB_work/keep_1515/a11・N1＝E:/PoB_work/keep_1515/n1）。
# (1510) c167tf 記録の段と〈機構が狙いどおり働いたか〉の観測（読むだけ・門にしない＝作者 2026-11-16 の①）。
# 使い方：python -I -X utf8 rec_tf.py --base <基線の生> --arm <腕の生> [--seeds 1-10] [--out <ファイル>]
#   生は計器つきの出力（<表>_s<種>.tsv が並ぶフォルダ・ins/ の下でもよい）。表が無い側は n/a と書く（KEEPNULL の n1 に pcost は無い）。
#   合流は M と S11 にそのまま掛ける（--base は同じ種の基線の生）。エンジンの関数を呼ばない・表の列だけで数える。
# 行（read_lk_1201.md §1-4 の 6 行・§2-1・§2-2・design_lock_1201.md :153）：
#   R1 q68 で 1 人あたりの稼ぎが開幕の 1/20 未満の州（開幕の tier ごと・開幕の人口 10 千人以上・開幕から在る州）
#   R2 同じく工場＋採掘の産出が開幕の 1/20 未満
#   R3 植民地の分離の発火（secession_s の goFlag＝1 の行）
#   R4 新しい国（最初の四半期＞4）のうち最初の 60 四半期に 1 人あたり実質 GDP が 0.5 を割った国（人口 10 千人以上の行）
#   R5 州の工場＋採掘の産出が 1 四半期に 100 倍以上（人口 10 千人以上・前の四半期が正）
#   R6 イギリスの本国格の州の割譲（cederule_s の tierBefore・Core だけ〈read_lk §2-1 の定義〉と Core＋Integrated・件数と種の数）
#   R7 pcost（国に作り手の居ない行）：錠（0＜需要＜1 かつ P10 の値÷州の着値＞5）・需要 0・0＜需要＜1・需要 1 以上・需要 1 以上で在庫÷目標＜0.2
#   R8 床まで運ぶ小さい輸入：nationgood の国の需要＜1 の行の越境の輸入の和と行の数（国の粒度）
#   W  〈働いたか〉：sellr の州×財の行（需要か産出が 1e-9 以上）のうち需要＜1 の行の数（旧と新で目標が違う行＝★(784) の数え）と、
#      その中で 目標＜1 の行の割合〈働いたかの観測量＝旗 0 は 0（床 1）・旗 1 は目標＝需要＜1 なので 1 に近い〉・0＜目標＜1 の割合（需要ちょうど 0 の行は目標 0 で入らない）・目標≧1 の行の割合。需要＜1e-9・産出正の行で目標＜1e-9 の割合。
#   R7 の G5 以外の財は〈他〉にまとめる（G5 の行は〈他〉に入らない）。
import argparse, math, os, re, sys
from collections import defaultdict

P = argparse.ArgumentParser()
P.add_argument('--base', required=True); P.add_argument('--arm', required=True)
P.add_argument('--seeds', default='1-10'); P.add_argument('--out', default=None)
A = P.parse_args()
a, b = A.seeds.split('-'); SEEDS = list(range(int(a), int(b) + 1))
LN5 = math.log(5.0)
G5 = ['パーム油', 'サトウキビ', 'アヘン', '茶', 'コーヒー']
EPS = 1e-9
Q68 = 68
out = []
def w(s): out.append(s)

def opn(d, t, s):
    for p in (os.path.join(d, f'{t}_s{s}.tsv'), os.path.join(d, 'ins', f'{t}_s{s}.tsv')):
        if os.path.exists(p):
            f = open(p, encoding='utf-8'); h = f.readline().rstrip('\n').split('\t')
            return {k: i for i, k in enumerate(h)}, f
    return None

def fl(x):
    try: return float(x)
    except ValueError: return float('nan')

def collect(d):
    R = {}
    # R1・R2・R5 region
    r12 = defaultdict(int); r5 = 0; ok = False
    for s in SEEDS:
        o = opn(d, 'region', s)
        if o is None: continue
        ok = True; ix, f = o
        iR, iT, iP, iE, iF, iX = ix['region'], ix['tier'], ix['populationK'], ix['earnedPerMonth'], ix['factoryOutputRefValuePerMonth'], ix['extractionOutputRefValuePerMonth']
        mx = max(iR, iT, iP, iE, iF, iX)
        first = {}; at = {}; prev = {}
        for ln in f:
            c = ln.split('\t', mx + 1)
            q = int(c[0]); r = c[iR]; p = fl(c[iP]); o2 = fl(c[iF]) + fl(c[iX])
            if q == 0: first[r] = (p, fl(c[iE]), o2, c[iT])
            elif q == Q68: at[r] = (p, fl(c[iE]), o2)
            pv = prev.get(r)
            if pv is not None and pv[0] == q - 1 and p >= 10 and pv[1] > 0 and o2 >= 100 * pv[1]: r5 += 1
            prev[r] = (q, o2)
        f.close()
        for r, (p0, e0, o0, t0) in first.items():
            if r not in at or p0 < 10: continue
            p, e, o2 = at[r]
            r12[(t0, 'n')] += 1
            if e0 > 0 and e / max(p, 1e-9) < 0.05 * e0 / p0: r12[(t0, 'earn')] += 1
            if o0 > 0 and o2 < 0.05 * o0: r12[(t0, 'out')] += 1
    R['r12'] = r12 if ok else None; R['r5'] = r5 if ok else None
    # R3 secession
    n3 = 0; ok = False
    for s in SEEDS:
        o = opn(d, 'secession', s)
        if o is None: continue
        ok = True; ix, f = o; ig = ix['goFlag']
        for ln in f:
            c = ln.split('\t', ig + 1)
            if fl(c[ig]) > 0: n3 += 1
        f.close()
    R['r3'] = n3 if ok else None
    # R4 nation（新しい国）
    r4 = [0, 0]; ok = False
    for s in SEEDS:
        o = opn(d, 'nation', s)
        if o is None: continue
        ok = True; ix, f = o; iN, iP, iR = ix['nation'], ix['populationK'], ix['realGdpPerYear']; mx = max(iN, iP, iR)
        ser = {}
        for ln in f:
            c = ln.split('\t', mx + 1)
            ser.setdefault(c[iN], []).append((int(c[0]), fl(c[iP]), fl(c[iR])))
        f.close()
        for n, rows in ser.items():
            if rows[0][0] <= 4: continue
            r4[0] += 1
            pc = [rr[2] / rr[1] for rr in rows[:60] if rr[1] >= 10]
            if pc and min(pc) < 0.5: r4[1] += 1
    R['r4'] = r4 if ok else None
    # R6 cederule
    r6 = [0, set(), 0, set()]; ok = False
    for s in SEEDS:
        o = opn(d, 'cederule', s)
        if o is None: continue
        ok = True; ix, f = o
        for ln in f:
            c = ln.rstrip('\n').split('\t')
            if c[ix['sender']] != 'イギリス': continue
            if c[ix['tierBefore']] == 'Core': r6[0] += 1; r6[1].add(s)
            if c[ix['tierBefore']] in ('Core', 'Integrated'): r6[2] += 1; r6[3].add(s)
        f.close()
    R['r6'] = (r6[0], len(r6[1]), r6[2], len(r6[3])) if ok else None
    # R7 pcost
    pc = defaultdict(int); ok = False
    for s in SEEDS:
        o = opn(d, 'pcost', s)
        if o is None: continue
        ok = True; ix, f = o
        for ln in f:
            c = ln.rstrip('\n').split('\t')
            if fl(c[ix['regionsWithProducer']]) != 0: continue
            g = c[ix['good']]; dq = fl(c[ix['demandQty']]); sot = fl(c[ix['stockOverTargetP50']])
            if dq >= 1:
                pc[('dem1', '*')] += 1
                if sot < 0.2: pc[('short', '*')] += 1
            elif dq == 0: pc[('dem0', g if g in G5 else '他')] += 1
            elif 0 < dq < 1:
                pc[('small', g if g in G5 else '他')] += 1
                if fl(c[ix['lnPriceOverLandedRegionP10']]) > LN5: pc[('lock', g if g in G5 else '他')] += 1
        f.close()
    R['r7'] = pc if ok else None
    # R8 nationgood
    r8 = [0.0, 0]; ok = False
    for s in SEEDS:
        o = opn(d, 'nationgood', s)
        if o is None: continue
        ok = True; ix, f = o
        for ln in f:
            c = ln.rstrip('\n').split('\t')
            q = fl(c[ix['crossImportQty']]); dq = fl(c[ix['demandQty']])
            if dq < 1 and q > 0: r8[0] += q; r8[1] += 1
        f.close()
    R['r8'] = r8 if ok else None
    # W sellr
    wv = defaultdict(int); ok = False
    for s in SEEDS:
        o = opn(d, 'sellr', s)
        if o is None: continue
        ok = True; ix, f = o; iD, iP, iT, iS = ix['lastDemand'], ix['lastProduced'], ix['targetStock'], ix['stock']; mx = max(iD, iP, iT, iS)
        for ln in f:
            c = ln.split('\t', mx + 1)
            dd = fl(c[iD]); pp = fl(c[iP]); ts = fl(c[iT]); st = fl(c[iS])
            if not (dd >= EPS or pp >= EPS): wv['skip'] += 1; continue
            wv['rows'] += 1
            if dd >= 1:
                # (1510) 反証の高の直し：W2 の物差し＝需要 1 以上の行（新旧とも目標＝需要の同じ式）で |目標−需要|≦0.3×需要 の割合（表の時点の食い違いの幅を同じ式で測る）
                wv['dge1'] += 1
                if abs(ts - dd) <= 0.3 * dd: wv['dge1_r03'] += 1
            if dd < 1:
                wv['dlt1'] += 1
                if st == 0: wv['dlt1_s0'] += 1
                elif 0 < st < 1: wv['dlt1_s01'] += 1   # 0＜在庫＜1＝値の式の在庫の項が旧と新で大きく違う行（在庫 0 は両方 gap＝1）
                if 0 < ts < 1: wv['dlt1_t01'] += 1
                if ts >= 1: wv['dlt1_tge1'] += 1
                # 同じ行で旧と新の規則を両方数える（表の列だけ・係数は既定 TargetStockBuffer＝1・TargetStockFloor＝1・相対 1e-4＝表の数字の桁）
                o_old = max(1.0, dd); o_new = dd
                if abs(ts - o_old) <= 1e-4 * max(o_old, 1e-12): wv['dlt1_eqold'] += 1
                if abs(ts - o_new) <= 1e-4 * max(o_new, 1e-12) or (o_new < EPS and 0 <= ts < EPS): wv['dlt1_eqnew'] += 1
                # W2（直した形）：需要＜1 の行で |目標−需要|≦0.3×需要（需要＜1e-9 の行は目標＜1e-9 を一致とする）
                if abs(ts - dd) <= 0.3 * dd or (dd < EPS and 0 <= ts < EPS): wv['dlt1_r03'] += 1
                if dd < EPS:
                    wv['d0p'] += 1
                    if 0 <= ts < EPS: wv['d0p_t0'] += 1
        f.close()
    R['w'] = wv if ok else None
    return R

def ratio(x, y):
    return 'n/a' if x is None or y is None else ('inf' if y == 0 and x != 0 else ('1' if y == 0 else f'{x / y:.4g}'))
def g(Rx, k, *kk):
    v = Rx[k]
    if v is None: return None
    for k2 in kk: v = v[k2]
    return v

B = collect(A.base); M = collect(A.arm)
w(f'# rec_tf base={A.base} arm={A.arm} seeds={A.seeds}\tbase\tarm\tarm/base')
for t in ('Colonial', 'Core', 'Integrated'):
    for k, lab in (('n', 'R0 州の数（開幕の人口10千人以上）'), ('earn', 'R1 稼ぎ1/20未満@q68'), ('out', 'R2 産出1/20未満@q68')):
        x = g(B, 'r12', (t, k)); y = g(M, 'r12', (t, k))
        w(f'{lab}\t{t}\t{x}\t{y}\t{ratio(y, x)}')
w(f'R3 分離の発火 goFlag\t*\t{B["r3"]}\t{M["r3"]}\t{ratio(M["r3"], B["r3"])}')
for i, lab in ((0, 'R4 新しい国'), (1, 'R4 新しい国で60四半期内に1人あたり実質GDP<0.5')):
    x = g(B, 'r4', i); y = g(M, 'r4', i); w(f'{lab}\t*\t{x}\t{y}\t{ratio(y, x)}')
w(f'R5 州の産出の1四半期100倍\t*\t{B["r5"]}\t{M["r5"]}\t{ratio(M["r5"], B["r5"])}')
for i, lab in ((0, 'R6 英の Core の州の割譲 件数'), (1, 'R6 英の Core の州の割譲 種の数'), (2, 'R6 英の Core＋Integrated の割譲 件数'), (3, 'R6 英の Core＋Integrated の割譲 種の数')):
    x = g(B, 'r6', i); y = g(M, 'r6', i); w(f'{lab}\t*\t{x}\t{y}\t{ratio(y, x)}')
for kind in ('lock', 'dem0', 'small'):
    for gg in G5 + ['他']:
        x = B['r7'][(kind, gg)] if B['r7'] is not None else None; y = M['r7'][(kind, gg)] if M['r7'] is not None else None
        w(f'R7 pcost {kind}\t{gg}\t{x}\t{y}\t{ratio(y, x)}')
for kind in ('short', 'dem1'):
    x = B['r7'][(kind, '*')] if B['r7'] is not None else None; y = M['r7'][(kind, '*')] if M['r7'] is not None else None
    w(f'R7 pcost {kind}\t*\t{x}\t{y}\t{ratio(y, x)}')
for i, lab in ((0, 'R8 需要<1の国の行の越境の輸入 和'), (1, 'R8 需要<1の国の行の越境の輸入 行の数')):
    x = g(B, 'r8', i); y = g(M, 'r8', i); w(f'{lab}\t*\t{x}\t{y}\t{ratio(y, x)}')
for k in ('rows', 'skip', 'dlt1', 'dlt1_t01', 'dlt1_tge1', 'dlt1_eqold', 'dlt1_eqnew', 'dlt1_r03', 'dge1', 'dge1_r03', 'dlt1_s0', 'dlt1_s01', 'd0p', 'd0p_t0'):
    x = B['w'][k] if B['w'] is not None else None; y = M['w'][k] if M['w'] is not None else None
    w(f'W sellr {k}\t*\t{x}\t{y}\t{ratio(y, x)}')
for Rx, nm in ((B, 'base'), (M, 'arm')):
    if Rx['w'] is None: continue
    d1 = Rx['w']['dlt1']; d0 = Rx['w']['d0p']
    w(f'W 規則 {nm}\t旧 max(1,需要) と一致÷需要<1 の行={Rx["w"]["dlt1_eqold"] / d1 if d1 else float("nan"):.4f}\t新 需要 と一致÷需要<1 の行={Rx["w"]["dlt1_eqnew"] / d1 if d1 else float("nan"):.4f}')
    g1 = Rx['w']['dge1']
    w(f'W2 {nm}\t需要<1 の行で |目標-需要|<=0.3*需要 の割合={Rx["w"]["dlt1_r03"] / d1 if d1 else float("nan"):.4f}\t物差し 需要>=1 の行の同じ割合={Rx["w"]["dge1_r03"] / g1 if g1 else float("nan"):.4f}')
    w(f'W 割合 {nm}\t目標<1 の行÷需要<1 の行={(d1 - Rx["w"]["dlt1_tge1"]) / d1 if d1 else float("nan"):.4f}\t0<目標<1 の行÷需要<1 の行={Rx["w"]["dlt1_t01"] / d1 if d1 else float("nan"):.4f}\t目標≧1 の行÷需要<1 の行={Rx["w"]["dlt1_tge1"] / d1 if d1 else float("nan"):.4f}\t需要<1e-9・産出正で目標<1e-9の割合={Rx["w"]["d0p_t0"] / d0 if d0 else float("nan"):.4f}')
txt = '\n'.join(out) + '\n'
if A.out:
    open(A.out, 'wb').write(txt.encode('utf-8'))
sys.stdout.write(txt if not A.out else f'wrote {A.out} {len(out)} lines\n')
