# (2163) 合流（波330）の記録の読み（反証役 v2 の中と低・門にしない）：新聞の機械 0.036→0.25 の世界での効き。
# 使い方: python -I -X utf8 np_mach.py <基線の生> <腕の生> <種の起点> <種の数> [<基線の新聞の機械の量=0.036> <腕の量=0.25>]
# 読む表（計器の生だけ・エンジンの関数は呼ばない）：
#   recipeout_s<種>.tsv：年ごとの作り方の outputSum（機械の全ての作り方の和・新聞の産出）
#   nationgood_s<種>.tsv：年ごとの国の財（機械の producedQty・demandQty・priceMeanGold・新聞の demandQty・shortageQty）
# 出す数（年 1850・1913・種の中央）：
#   機械の産出（recipeout）・新聞の産出・新聞が使う機械＝新聞の産出×量・その割合
#   機械の需要÷産出（nationgood の demandQty の和÷producedQty の和＝作り方の使いに建設と投資の需要を含む）
#   機械の値段（産出で重みを付けた priceMeanGold）・新聞の充足（1−shortageQty÷demandQty）
import sys, os, statistics as st
B, A, SB, N = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
QB = float(sys.argv[5]) if len(sys.argv) > 5 else 0.036
QA = float(sys.argv[6]) if len(sys.argv) > 6 else 0.25
YEARS = (1850, 1913)
MACH, NP = '機械', '新聞'

def fl(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except ValueError:
        return 0.0

def read_seed(d, s, q):
    out = {}
    p = os.path.join(d, 'recipeout_s%d.tsv' % s)
    if not os.path.exists(p):
        return None
    mo = {y: 0.0 for y in YEARS}; no = {y: 0.0 for y in YEARS}
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); iy, ig, io = h.index('year'), h.index('good'), h.index('outputSum')
        for ln in f:
            c = ln.rstrip('\n').split('\t')
            y = int(c[iy])
            if y not in mo: continue
            if c[ig] == MACH: mo[y] += fl(c[io])
            elif c[ig] == NP: no[y] += fl(c[io])
    g = {y: dict(mp=0.0, md=0.0, pw=0.0, nd=0.0, nsh=0.0) for y in YEARS}
    p = os.path.join(d, 'nationgood_s%d.tsv' % s)
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        iy, ig = h.index('year'), h.index('good')
        ip, idm, ish, ipr = h.index('producedQty'), h.index('demandQty'), h.index('shortageQty'), h.index('priceMeanGold')
        for ln in f:
            c = ln.rstrip('\n').split('\t')
            y = int(c[iy])
            if y not in g: continue
            if c[ig] == MACH:
                pq = fl(c[ip]); g[y]['mp'] += pq; g[y]['md'] += fl(c[idm]); g[y]['pw'] += pq * fl(c[ipr])
            elif c[ig] == NP:
                g[y]['nd'] += fl(c[idm]); g[y]['nsh'] += fl(c[ish])
    for y in YEARS:
        r = g[y]
        out[y] = dict(machOut=mo[y], npOut=no[y], npMach=no[y] * q,
                      npShare=(no[y] * q / mo[y]) if mo[y] > 0 else float('nan'),
                      machDemOverProd=(r['md'] / r['mp']) if r['mp'] > 0 else float('nan'),
                      machPrice=(r['pw'] / r['mp']) if r['mp'] > 0 else float('nan'),
                      npFill=(1.0 - r['nsh'] / r['nd']) if r['nd'] > 0 else float('nan'))
    return out

def med(rows, y, k):
    v = [r[y][k] for r in rows if r is not None and r[y][k] == r[y][k]]
    return st.median(v) if v else float('nan')

rb = [read_seed(B, s, QB) for s in range(SB, SB + N)]
ra = [read_seed(A, s, QA) for s in range(SB, SB + N)]
print('# 新聞の機械の世界での効き（記録・門にしない）基線=%s 腕=%s 種 %d〜%d 量 %g→%g' % (B, A, SB, SB + N - 1, QB, QA))
print('year\tkey\tbase_med\tarm_med\tarm/base')
for y in YEARS:
    for k in ('machOut', 'npOut', 'npMach', 'npShare', 'machDemOverProd', 'machPrice', 'npFill'):
        b, a = med(rb, y, k), med(ra, y, k)
        print('%d\t%s\t%.4f\t%.4f\t%s' % (y, k, b, a, ('%.3f' % (a / b)) if b not in (0.0,) and b == b else 'nan'))
