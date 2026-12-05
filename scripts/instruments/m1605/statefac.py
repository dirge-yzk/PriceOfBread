# (1605) 合流の記録（採否に使わない）：反証役 v2 の中 1（c183fs）の量を腕と基線で並べる。読むのは fslot_s と fiscal_s だけ（エンジンの関数を呼ばない）。
#   使い方: python -I -X utf8 statefac.py arm=<ins> base=<ins> <種の起点> <種の終わり>
#   出す物（種ごとの値の中央・最小・最大）：
#     ① 年 1850・1900・1950 の最初の四半期の行で ΣbuiltScaleSum÷ΣscaleSum（国営の席の割合）と、builtScaleSum÷scaleSum＞0.5 の州の数（国営が過半の州）
#     ② 20 年ごと（1860〜1879・1880〜1899・1900〜1919・1920〜1939）の ledgerStateFactoryPerMonth と claimStateLossPerMonth の和（fiscal_s の全ての行）
import sys, os, csv, statistics
kw = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
pos = [a for a in sys.argv[1:] if '=' not in a]
sb, se = int(pos[0]), int(pos[1])
YEARS = (1850, 1900, 1950)
PER = ((1860, 1879), (1880, 1899), (1900, 1919), (1920, 1939))

def fslot(ins, s):
    out = {}; q0 = {}
    if not os.path.exists(f'{ins}/fslot_s{s}.tsv'):   # a11（100 表）には fslot_s が無い＝― と出す
        return out
    with open(f'{ins}/fslot_s{s}.tsv', encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            y = int(r['year'])
            if y not in YEARS:
                continue
            q = int(r['quarter']); q0.setdefault(y, q)   # quarter は通しの番号＝その年の最初の四半期の行だけ
            if q != q0[y]:
                continue
            try:
                sc = float(r['scaleSum']); bu = float(r['builtScaleSum'])
            except ValueError:
                continue
            a = out.setdefault(y, [0.0, 0.0, 0])
            a[0] += sc; a[1] += bu
            if sc > 0 and bu / sc > 0.5:
                a[2] += 1
    return out

def fiscal(ins, s):
    out = {p: [0.0, 0.0] for p in PER}
    with open(f'{ins}/fiscal_s{s}.tsv', encoding='utf-8', newline='') as f:
        for r in csv.DictReader(f, delimiter='\t'):
            y = int(r['year'])
            for p in PER:
                if p[0] <= y <= p[1]:
                    try:
                        out[p][0] += float(r['ledgerStateFactoryPerMonth']); out[p][1] += float(r['claimStateLossPerMonth'])
                    except ValueError:
                        pass
    return out

def st(v):
    return f'中央 {statistics.median(v):.4g}（{min(v):.4g}〜{max(v):.4g}）' if v else '―'

for side in ('arm', 'base'):
    ins = kw[side]
    fs = {s: fslot(ins, s) for s in range(sb, se + 1)}
    fi = {s: fiscal(ins, s) for s in range(sb, se + 1)}
    print(f'# {side} {ins} 種 {sb}〜{se}')
    for y in YEARS:
        sh = [fs[s][y][1] / fs[s][y][0] for s in fs if y in fs[s] and fs[s][y][0] > 0]
        mj = [fs[s][y][2] for s in fs if y in fs[s]]
        print(f'  {y} 国営の席の割合 {st(sh)}・国営が過半の州 {st(mj)}')
    for p in PER:
        lf = [fi[s][p][0] for s in fi]; cl = [fi[s][p][1] for s in fi]
        print(f'  {p[0]}〜{p[1]} ledgerStateFactory の和 {st(lf)}・claimStateLoss の和 {st(cl)}')
