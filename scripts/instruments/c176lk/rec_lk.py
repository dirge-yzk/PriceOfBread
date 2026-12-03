# (1516) c168lk：(1501) c165lk の台本の写し（2 回目）。足した物＝2b（在庫÷目標の帯の分布・(1515) の教訓②の形）。生の道は引数（基準は m1515＝D:/PoB_work/keep_1515/base_ins・a11＝E:/PoB_work/keep_1515/a11・N1＝E:/PoB_work/keep_1515/n1）。
# (1501) c165lk 記録の段（design_lock_1201.md §2-5 の 1〜7）。読むだけ・門にしない（作者 2026-11-16 の①＝ヌル腕の幅と並べるのは記録だけ）。
# 使い方：python -I -X utf8 rec_lk.py --base <基線の生> --arm <腕の生> [--seeds 1-10] [--out <ファイル>]
#   生は計器つきの出力（<名>_s<種>.tsv が並ぶフォルダ）。表が無い側は n/a と書く（例：KEEPNULL の n1 に pcost・tradeskip・pband は無い）。
# 行の定義（エンジンの関数を呼ばない・表の列だけで数える）：
#   国に作り手の居ない行＝pcost の regionsWithProducer＝0。
#   錠＝その行で 0＜demandQty＜1 かつ lnPriceOverLandedRegionP10＞ln5（P10 の値÷州の着値＞5・design_lock §1-3 の数と一致）。--bestdel で lnPriceOverBestDelP10 に替える。
#   需要 0＝demandQty＝0。在庫不足＝国に作り手の居ない行で demandQty≧1 かつ stockOverTargetP50＜0.2（全ての財）。
import argparse, math, os, sys
from collections import defaultdict

P = argparse.ArgumentParser()
P.add_argument('--base', required=True); P.add_argument('--arm', required=True)
P.add_argument('--seeds', default='1-10'); P.add_argument('--out', default=None); P.add_argument('--bestdel', action='store_true')
A = P.parse_args()
a, b = A.seeds.split('-'); SEEDS = list(range(int(a), int(b) + 1))
LN5 = math.log(5.0)
G3 = ['パーム油', 'サトウキビ', 'アヘン']
G5 = G3 + ['茶', 'コーヒー']
NAT5 = ['イギリス', '清', 'ロシア', '日本', 'アメリカ']
NAT3 = ['イギリス', 'フランス', 'ネーデルラント']   # (1501) 反証役：nationgood の国名は 'ネーデルラント'（'オランダ' では 1d の 3 行が黙って空）
PER = [(1783, 1849), (1850, 1899), (1900, 1950)]
out = []
def w(s): out.append(s)

def rows(d, t, s):
    p = os.path.join(d, f'{t}_s{s}.tsv')
    if not os.path.exists(p):
        p2 = os.path.join(d, 'ins', f'{t}_s{s}.tsv')
        if not os.path.exists(p2): return None
        p = p2
    f = open(p, encoding='utf-8'); h = f.readline().rstrip('\n').split('\t')
    return h, f

def fl(x):
    try: return float(x)
    except ValueError: return float('nan')

def collect(d):
    R = {}
    # 1・5・6 nationgood
    ng_imp = defaultdict(float); ng_dem = defaultdict(float); ng_all = 0.0; ng_g = defaultdict(float); small = [0.0, 0]; ok = False
    for s in SEEDS:
        r = rows(d, 'nationgood', s)
        if r is None: continue
        ok = True; h, f = r; ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            c = ln.rstrip('\n').split('\t'); y = int(c[ix['year']]); g = c[ix['good']]; n = c[ix['nation']]
            q = fl(c[ix['crossImportQty']]); dq = fl(c[ix['demandQty']])
            if not math.isnan(q):
                ng_all += q; ng_g[g] += q
                if g in G3:
                    for k, (lo, hi) in enumerate(PER):
                        if lo <= y <= hi: ng_imp[(g, k)] += q
                if dq < 1 and q > 0: small[0] += q; small[1] += 1
            if n in NAT3 and g in G3 and not math.isnan(dq): ng_dem[(n, g, y)] += dq
        f.close()
    R['ng'] = (ng_imp, ng_dem, ng_all, ng_g, small) if ok else None
    # 2 pcost
    pc = defaultdict(int); ok = False
    col = 'lnPriceOverBestDelP10' if A.bestdel else 'lnPriceOverLandedRegionP10'
    for s in SEEDS:
        r = rows(d, 'pcost', s)
        if r is None: continue
        ok = True; h, f = r; ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            c = ln.rstrip('\n').split('\t'); g = c[ix['good']]
            dq = fl(c[ix['demandQty']]); sot = fl(c[ix['stockOverTargetP50']])
            if fl(c[ix['regionsWithProducer']]) != 0: continue
            if dq >= 1:
                pc[('dem1', '*')] += 1
                if not math.isnan(sot):   # (1516) 2b：在庫÷目標の帯（境の前後で連続か・下と上の外れの釣り合い）
                    for lo, hi in BANDS:
                        if lo <= sot < hi: pc[('band', f'{lo}-{hi}')] += 1; break
                if sot < 0.2: pc[('short', '*')] += 1
            if dq == 0: pc[('dem0', g)] += 1
            elif 0 < dq < 1:
                pc[('small', g)] += 1
                if fl(c[ix[col]]) > LN5: pc[('lock', g)] += 1
        f.close()
    R['pc'] = pc if ok else None
    # 3 tradeskip
    ts = defaultdict(int); ok = False
    for s in SEEDS:
        r = rows(d, 'tradeskip', s)
        if r is None: continue
        ok = True; h, f = r; ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            c = ln.split('\t', 12)
            if c[ix['good']] != 'パーム油' or c[ix['nation']] not in NAT5: continue
            n = c[ix['nation']]
            for k in ('rows', 'rowIdle', 'rowNoNeed', 'rowDealtCross', 'rowDealtDomOnly', 'rowNoDeal'): ts[(n, k)] += int(c[ix[k]])
        f.close()
    R['ts'] = ts if ok else None
    # 4 sellr（ロンドン・マンチェスターの石鹸の最初の行＝パーム油の作り方〈表の並びの順・design_lock §1-3〉）
    sr = {}; ok = False
    for s in SEEDS[:1]:
        r = rows(d, 'sellr', s)
        if r is None: continue
        ok = True; h, f = r; ix = {k: i for i, k in enumerate(h)}; seen = set()
        for ln in f:
            if '石鹸' not in ln: continue
            c = ln.rstrip('\n').split('\t')
            if c[ix['good']] != '石鹸' or c[ix['region']] not in ('ロンドン', 'マンチェスター'): continue
            key = (c[ix['region']], c[ix['year']])   # (1501) 反証役：年の最初の 1 行で止める（四半期ごとの上書きをしない）
            if key in seen: continue
            seen.add(key); sr[(c[ix['region']], int(c[ix['year']]))] = (fl(c[ix['rentR']]), fl(c[ix['laborWeight']]))
        f.close()
    R['sr'] = sr if ok else None
    # 7 pband
    pb = defaultdict(float); ok = False
    for s in SEEDS:
        r = rows(d, 'pband', s)
        if r is None: continue
        ok = True; h, f = r; ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            c = ln.rstrip('\n').split('\t'); g = c[ix['good']]
            for k in ('signFlipMonths', 'bandHitMonths', 'regionMonths'):
                v = fl(c[ix[k]]); pb[('*', k)] += v
                if g in G5: pb[(g, k)] += v
        f.close()
    R['pb'] = pb if ok else None
    return R

BANDS = [(0, 0.1), (0.1, 0.2), (0.2, 0.3), (0.3, 0.5), (0.5, 0.8), (0.8, 1.25), (1.25, 2), (2, 5), (5, float('inf'))]

def ratio(x, y):
    return 'n/a' if x is None or y is None else ('inf' if y == 0 and x != 0 else ('1' if y == 0 else f'{x / y:.4g}'))

B = collect(A.base); M = collect(A.arm)
w(f'# rec_lk base={A.base} arm={A.arm} seeds={A.seeds} lockcol={"bestDel" if A.bestdel else "landed"}')
w('## 1 越境の輸入（nationgood crossImportQty・世界・種の和）\tbase\tarm\tarm/base')
for g in G3:
    for k, (lo, hi) in enumerate(PER):
        x = B['ng'][0][(g, k)] if B['ng'] else None; y = M['ng'][0][(g, k)] if M['ng'] else None
        w(f'1\t{g}\t{lo}-{hi}\t{x}\t{y}\t{ratio(y, x)}')
if B['ng']:
    for n in NAT3:
        for g in G3:
            ys = sorted({k[2] for k in B['ng'][1] if k[0] == n and k[1] == g})
            w(f'1d\t{n}\t{g}\t' + ' '.join(f'{yy}:{B["ng"][1][(n, g, yy)]:.4g}/{(M["ng"][1][(n, g, yy)] if M["ng"] else float("nan")):.4g}' for yy in ys))
w('## 2 pcost の行の数（国に作り手の居ない行・種の和）')
for kind, gs in (('lock', G5), ('dem0', G5), ('small', G5)):
    for g in gs:
        x = B['pc'][(kind, g)] if B['pc'] is not None else None; y = M['pc'][(kind, g)] if M['pc'] is not None else None
        w(f'2\t{kind}\t{g}\t{x}\t{y}\t{ratio(y, x)}')
for kind in ('short', 'dem1'):
    x = B['pc'][(kind, '*')] if B['pc'] is not None else None; y = M['pc'][(kind, '*')] if M['pc'] is not None else None
    w(f'2\t{kind}\t*\t{x}\t{y}\t{ratio(y, x)}')
w('## 2b 在庫÷目標（stockOverTargetP50）の帯（国に作り手の居ない行・需要 1 以上・種の和）＝(1515) の教訓②の形：境の前後で連続か・下（＜0.5）と上（≧2）の外れの釣り合い')
for lo, hi in BANDS:
    k = f'{lo}-{hi}'; x = B['pc'][('band', k)] if B['pc'] is not None else None; y = M['pc'][('band', k)] if M['pc'] is not None else None
    w(f'2b	{k}	{x}	{y}	{ratio(y, x)}')
for nm, sel in (('下<0.5', lambda lo: lo < 0.5), ('上>=2', lambda lo: lo >= 2)):
    x = sum(B['pc'][('band', f'{lo}-{hi}')] for lo, hi in BANDS if sel(lo)) if B['pc'] is not None else None
    y = sum(M['pc'][('band', f'{lo}-{hi}')] for lo, hi in BANDS if sel(lo)) if M['pc'] is not None else None
    w(f'2b	{nm}	{x}	{y}	{ratio(y, x)}')
w('## 3 tradeskip パーム油の行の出口（種の和）')
for n in NAT5:
    for k in ('rows', 'rowIdle', 'rowNoNeed', 'rowDealtCross', 'rowDealtDomOnly', 'rowNoDeal'):
        x = B['ts'][(n, k)] if B['ts'] is not None else None; y = M['ts'][(n, k)] if M['ts'] is not None else None
        w(f'3\t{n}\t{k}\t{x}\t{y}\t{ratio(y, x)}')
w('## 4 sellr 石鹸の最初の行（種 1・rentR・laborWeight）')
for reg in ('ロンドン', 'マンチェスター'):
    for yy in (1790, 1800, 1850, 1900, 1950):
        x = B['sr'].get((reg, yy)) if B['sr'] is not None else None; y = M['sr'].get((reg, yy)) if M['sr'] is not None else None
        w(f'4\t{reg}\t{yy}\t{x}\t{y}')
w('## 5 床まで運ぶ小さい輸入（nationgood・国の需要＜1 の行の越境の輸入の和と行の数＝国の粒度）')
x = B['ng'][4] if B['ng'] else None; y = M['ng'][4] if M['ng'] else None
w(f'5\tsmall\t{x}\t{y}')
w('## 6 越境の輸入の世界の和と財ごとの比')
x = B['ng'][2] if B['ng'] else None; y = M['ng'][2] if M['ng'] else None
w(f'6\tall\t{x}\t{y}\t{ratio(y, x)}')
for g in ('茶', 'コーヒー', '香辛料'):
    x = B['ng'][3][g] if B['ng'] else None; y = M['ng'][3][g] if M['ng'] else None
    w(f'6\t{g}\t{x}\t{y}\t{ratio(y, x)}')
w('## 7 pband 符号の反転と帯の端の月（種の和・pxmonth には財ごとの列が無い＝使わない）')
for g in G5 + ['*']:
    for k in ('signFlipMonths', 'bandHitMonths', 'regionMonths'):
        x = B['pb'][(g, k)] if B['pb'] is not None else None; y = M['pb'][(g, k)] if M['pb'] is not None else None
        w(f'7\t{g}\t{k}\t{x}\t{y}\t{ratio(y, x)}')
# 8・9 は腕の前の反証役の指摘（中 1・低 3）で足した記録（2026-12-02・結果の前）。
def colsum(d, t, cols):
    acc = {c: 0.0 for c in cols}; ok = False
    for s in SEEDS:
        r = rows(d, t, s)
        if r is None: continue
        h, f = r; ok = True; ix = {c: h.index(c) for c in cols}
        for ln in f:
            v = ln.rstrip('\n').split('\t')
            for c in cols:
                x = fl(v[ix[c]])
                if x == x: acc[c] += x
        f.close()
    return acc if ok else None
CS = ['skips', 'skipsPricedOut', 'offerWeight', 'shadowWeight', 'addedWeight']
w('## 8 capskip 飛ばした売り手へ足した量（種の和・旗 1 の予言は addedWeight が〈減る〉＝X_lp は旧の式・unmetQ は新の X から積む）')
cb = colsum(A.base, 'capskip', CS); cm = colsum(A.arm, 'capskip', CS)
for c in CS:
    x = cb[c] if cb else None; y = cm[c] if cm else None
    w(f'8\t{c}\t{x}\t{y}\t{ratio(y, x)}')
XE = ['xpEndPriceHigh', 'xpEndXPriceSmall', 'xpEndXNeedSmall', 'xpEndYZero', 'xpEndBudget', 'xpEndCapMid', 'xpEndDealt', 'xpEndGuard']
w('## 9 tradeskip 清算の買いの出口（種の和・XPriceSmall と XNeedSmall の割合を並べる＝式を 1 本に減らす候補の記録）')
tb = colsum(A.base, 'tradeskip', XE); tm = colsum(A.arm, 'tradeskip', XE)
for c in XE:
    x = tb[c] if tb else None; y = tm[c] if tm else None
    sx = (x / sum(tb.values())) if tb and sum(tb.values()) > 0 else None; sy = (y / sum(tm.values())) if tm and sum(tm.values()) > 0 else None
    w(f'9\t{c}\t{x}\t{y}\t{ratio(y, x)}\tshare {"n/a" if sx is None else f"{sx:.4f}"}/{"n/a" if sy is None else f"{sy:.4f}"}')
txt = '\n'.join(out) + '\n'
if A.out:
    open(A.out, 'wb').write(txt.encode('utf-8'))
sys.stdout.write(txt if not A.out else f'wrote {A.out} {len(out)} lines\n')
