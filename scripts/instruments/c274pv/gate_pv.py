# (1940) c274pv 人口の谷の線の門の台本（紙の台本・合流が M と S11 にそのまま掛ける）。
# 使い方：python -I -X utf8 gate_pv.py <基線の生> <基線の種の起点> <腕の生> <腕の種の起点> [種の数=10]
#   M ：gate_pv.py D:/PoB_work/keep_1934/base_ins 1 <M の生> 1
#   S11：gate_pv.py E:/PoB_work/keep_1938/a11 11 <S11 の生> 11
# 読む表：class_s（国×四半期×階級の人数）・clsflow_s（飢えの死・出の量）・pband_s（市場の充足＝N* の分母）・nation_s（国の人口）。
# 表が無い生（古いヌル腕など）は、その項を〈表なし〉と書いて飛ばす。
# 止める線（事前登録 measurements/m1940_20261216_prereg_pv.txt §3 と同じ数）：
#   S1 1900 年代の専門職の飢えの死：仏・普・英の医者か官僚の 1900〜1909 年の四半期の飢えの死の率（飢えの死の和÷人数の和）の種の中央値が
#      max(0.005, 基線の同じ物の 2 倍) を越える。
#   S2 官僚と医者の行き過ぎ：仏・普・英の 1870・1890・1900・1910 年に、腕の人数の種の中央値が 3×N*（N*＝基線の人数÷基線の市場の充足 の種の中央値）を越える。
#   S3 商人：仏・普・英の 1913 年に (a) 腕÷基線（種の中央値どうし）が 0.5 未満、または (b) 腕の中の 1913÷1850 の種の中央値が 50 を越える（史実の伸び 5 倍〈記憶〉の 10 倍）。
#   S4 出し手の層の空洞化：国ごと・種ごとに 農民＋工場労働者 の人数が国の階級の人数の和に占める割合（年の終わり・国の人数 20 千人以上の年）が、
#      その種の腕の中のピークの後に 1/10 未満に落ち、かつ基線の同じ種・同じ国ではピークの 1/4 以上を保った件。1 件でも止める。
#      割合で読む＝戦の併合や割譲で国の人数が縮む件（カオス性＝記録）を数えない。
#   S5 普の谷の形：腕の中の 1913÷1870 年の人口の種の中央値が、基線の 10 種の同じ比の最小を下回る。
#   S6 （腕の前の反証の高で足した）小商いの入りの行き過ぎ：どれかの種・国（工場労働者の人数 20 千人以上）の四半期で、工場労働者の pettyOutK÷sizeK が
#      min(0.05, 基線の全ての種・国の最大の 10 倍) を越える。
#   W1 （腕の前の反証の中で直した・狙いどおり働いたか＝外れたら採らない）：仏・普・英×医者・官僚×1890・1900・1910 年の 18 の枠で、
#      x＝(層の稼ぎ÷人数)÷(工場労働者の稼ぎ÷人数×1.5)（class_s の年の終わり）の種の中央値の |ln x| の平均が、腕で基線の 0.8 倍以上なら止める（x が 1 へ寄らない）。
# 記録（門にしない）：州の都市労働者が小商いで 1 四半期に半分以上移った件（merch_s）・点が 0 の州（都市労働者が空か稼ぎ 0）の数とそこの商人と職人の人数・仏・普・英の人口（腕÷基線・腕の中の 1870 年比）・医者と官僚と商人の人数（1850 年比）・中流の出の率（midFallOutK÷人数）。
import csv, sys, os, statistics as st, collections as C

NAT = ['フランス', 'プロイセン', 'イギリス']
PRO = {'医者': '医療', '官僚': '行政'}
DONOR = ('農民', '工場労働者')
WORKER = '工場労働者'

def fl(x):
    try: return float(x)
    except Exception: return float('nan')

def rd(path):
    if not os.path.exists(path): return None
    with open(path, encoding='utf-8') as fh:
        r = csv.reader(fh, delimiter='\t'); h = next(r); ix = {k: i for i, k in enumerate(h)}
        return ix, list(r)

def load(d, s):
    o = {}
    t = rd(f'{d}/class_s{s}.tsv')
    if t:
        ix, rows = t; last = {}
        for r in rows:
            if not r[0].startswith('q'): continue
            q = int(r[0][1:]); y = int(r[ix['year']]); k = (r[ix['nation']], r[ix['className']], y)
            if k not in last or q > last[k][0]: last[k] = (q, fl(r[ix['sizeK']]), fl(r[ix['earnedPerMonth']]))
        o['cls'] = {k: v[1:] for k, v in last.items()}
    t = rd(f'{d}/clsflow_s{s}.tsv')
    if t:
        ix, rows = t; fam = C.defaultdict(lambda: [0.0, 0.0]); ex = C.defaultdict(lambda: [0.0, 0.0]); pmax = (0.0, '')
        for r in rows:
            y = int(r[ix['year']]); n = r[ix['nation']]; c = r[ix['className']]
            if c == WORKER:
                szw = fl(r[ix['sizeK']])
                if szw >= 20:
                    v = fl(r[ix['pettyOutK']]) / szw
                    if v == v and v > pmax[0]: pmax = (v, f'{n} {y}')
            if n not in NAT: continue
            sz = fl(r[ix['sizeK']])
            if 1900 <= y < 1910 and c in PRO:
                a = fam[(n, c)]; a[0] += fl(r[ix['deathsFamineK']]); a[1] += sz
            if c in PRO or c == '商人':
                b = ex[(n, c, y // 10 * 10)]; b[0] += fl(r[ix['midFallOutK']]) if 'midFallOutK' in ix else float('nan'); b[1] += sz
        o['fam'] = {k: (v[0] / v[1] if v[1] > 0 else float('nan')) for k, v in fam.items()}
        o['exit'] = {k: (v[0] / v[1] if v[1] > 0 else float('nan')) for k, v in ex.items()}
        o['pmax'] = pmax
    t = rd(f'{d}/pband_s{s}.tsv')
    if t:
        ix, rows = t; o['fill'] = {}
        for r in rows:
            if r[ix['nation']] not in NAT or r[ix['good']] not in PRO.values(): continue
            dq, sh = fl(r[ix['demandQtyYear']]), fl(r[ix['shortageQtyYear']])
            if dq > 0: o['fill'][(r[ix['nation']], r[ix['good']], int(r[ix['year']]))] = max(1e-3, 1 - sh / dq)
    t = rd(f'{d}/merch_s{s}.tsv')
    if t:
        ix, rows = t; half = 0; zero = C.defaultdict(lambda: [0, 0.0])
        for r in rows:
            wk = fl(r[ix['workerK']])
            pin = fl(r[ix['merchPettyIn']]) + fl(r[ix['artisanPettyIn']])
            if wk >= 1 and pin == pin and pin >= 0.5 * wk: half += 1
            if r[ix['quarter']].isdigit() and int(r[ix['quarter']]) % 4 == 3 and (not (wk > 1e-6) or not (fl(r[ix['workerIncomePerCap']]) > 0)):
                z = zero[r[ix['nation']]]; z[0] += 1; z[1] += fl(r[ix['merchantK']]) + fl(r[ix['artisanK']])
        o['half'] = half; o['zero'] = dict(zero)
    t = rd(f'{d}/nation_s{s}.tsv')
    if t:
        ix, rows = t; last = {}
        for r in rows:
            q = int(r[ix['quarter']]); k = (r[ix['nation']], int(r[ix['year']]))
            if k not in last or q > last[k][0]: last[k] = (q, fl(r[ix['populationK']]))
        o['pop'] = {k: v[1] for k, v in last.items()}
    return o

def med(xs):
    xs = [x for x in xs if x == x]
    return st.median(xs) if xs else float('nan')

def main():
    bd, bs, ad, as_ = sys.argv[1], int(sys.argv[2]), sys.argv[3], int(sys.argv[4])
    n = int(sys.argv[5]) if len(sys.argv) > 5 else 10
    B = [load(bd, bs + i) for i in range(n)]; A = [load(ad, as_ + i) for i in range(n)]
    stops = []; out = []
    has = lambda L, k: all(k in x for x in L)
    # S1
    if has(B, 'fam') and has(A, 'fam'):
        for nn in NAT:
            for c in PRO:
                b = med([x['fam'].get((nn, c), float('nan')) for x in B]); a = med([x['fam'].get((nn, c), float('nan')) for x in A])
                line = max(0.005, 2 * b) if b == b else 0.005
                hit = a == a and a > line
                out.append(f'S1\t{nn}\t{c}\t飢えの死の率1900年代\t基線={b:.5f}\t腕={a:.5f}\t線={line:.5f}\t{"止める" if hit else "通る"}')
                if hit: stops.append(f'S1 {nn} {c}')
    else: out.append('S1\t表なし')
    # S2
    if has(B, 'cls') and has(B, 'fill') and has(A, 'cls'):
        for nn in NAT:
            for c, g in PRO.items():
                for y in (1870, 1890, 1900, 1910):
                    ns = med([x['cls'].get((nn, c, y), (float('nan'),))[0] / x['fill'].get((nn, g, y), float('nan')) for x in B])
                    a = med([x['cls'].get((nn, c, y), (float('nan'),))[0] for x in A])
                    hit = a == a and ns == ns and a > 3 * ns
                    out.append(f'S2\t{nn}\t{c}\t{y}\tN*={ns:.2f}\t腕={a:.2f}\t線={3*ns:.2f}\t{"止める" if hit else "通る"}')
                    if hit: stops.append(f'S2 {nn} {c} {y}')
    else: out.append('S2\t表なし')
    # S3
    if has(B, 'cls') and has(A, 'cls'):
        for nn in NAT:
            b13 = med([x['cls'].get((nn, '商人', 1913), (float('nan'),))[0] for x in B]); a13 = med([x['cls'].get((nn, '商人', 1913), (float('nan'),))[0] for x in A])
            r50 = med([x['cls'].get((nn, '商人', 1913), (float('nan'),))[0] / x['cls'].get((nn, '商人', 1850), (float('nan'),))[0] for x in A])
            b50 = med([x['cls'].get((nn, '商人', 1913), (float('nan'),))[0] / x['cls'].get((nn, '商人', 1850), (float('nan'),))[0] for x in B])
            ab = a13 / b13 if b13 > 0 else float('nan')
            hit = (ab == ab and ab < 0.5) or (r50 == r50 and r50 > 50)
            out.append(f'S3\t{nn}\t商人\t腕÷基線1913={ab:.3f}\t腕の1913÷1850={r50:.3f}\t基線の1913÷1850={b50:.3f}\t線=0.5未満か50超\t{"止める" if hit else "通る"}')
            if hit: stops.append(f'S3 {nn}')
    # S4
    if has(B, 'cls') and has(A, 'cls'):
        cnt = 0; nats = sorted({k[0] for x in A for k in x['cls']})
        for i in range(n):
            for nn in nats:
                def ser(x):
                    d = C.defaultdict(float); t = C.defaultdict(float)
                    for (a1, c, y), v in x['cls'].items():
                        if a1 != nn or v[0] != v[0]: continue
                        t[y] += v[0]
                        if c in DONOR: d[y] += v[0]
                    return {y: d[y] / t[y] for y in t if t[y] >= 20}
                sa, sb = ser(A[i]), ser(B[i])
                if not sa: continue
                pa = max(sa.values())
                if pa <= 0: continue
                ya = max(sa, key=lambda y: sa[y]); mina = min(v for y, v in sa.items() if y >= ya)
                if mina >= pa / 10: continue
                pb = max(sb.values()) if sb else 0; yb = max(sb, key=lambda y: sb[y]) if sb else 0
                minb = min(v for y, v in sb.items() if y >= yb) if sb else 0
                if pb > 0 and minb >= pb / 4:
                    cnt += 1; stops.append(f'S4 {nn} 種{as_+i}'); out.append(f'S4\t{nn}\t種{as_+i}\t腕の割合のピーク={pa:.3f}\t腕の後の最小={mina:.4f}\t基線のピーク={pb:.3f}\t基線の後の最小={minb:.4f}\t止める')
        out.append(f'S4\t件数={cnt}\t{"止める" if cnt else "通る"}')
    # S5 と人口の記録
    if has(B, 'pop') and has(A, 'pop'):
        for nn in NAT:
            for y in (1870, 1890, 1900, 1913):
                ab = med([x['pop'].get((nn, y), float('nan')) for x in A]) / med([x['pop'].get((nn, y), float('nan')) for x in B])
                ai = med([x['pop'].get((nn, y), float('nan')) / x['pop'].get((nn, 1870), float('nan')) for x in A])
                bi = med([x['pop'].get((nn, y), float('nan')) / x['pop'].get((nn, 1870), float('nan')) for x in B])
                out.append(f'記録\t人口\t{nn}\t{y}\t腕÷基線={ab:.3f}\t腕の中の1870年比={ai:.3f}\t基線の1870年比={bi:.3f}')
        bmin = min(x['pop'].get(('プロイセン', 1913), float('nan')) / x['pop'].get(('プロイセン', 1870), float('nan')) for x in B)
        am = med([x['pop'].get(('プロイセン', 1913), float('nan')) / x['pop'].get(('プロイセン', 1870), float('nan')) for x in A])
        hit = am == am and am < bmin
        out.append(f'S5\tプロイセン\t腕の1913÷1870={am:.3f}\t線=基線10種の最小{bmin:.3f}\t{"止める" if hit else "通る"}')
        if hit: stops.append('S5 プロイセン')
    else: out.append('S5\t表なし')
    # 記録：人数と出の率
    if has(A, 'cls'):
        for nn in NAT:
            for c in ('医者', '官僚', '商人', '職人', '教師', '技師'):
                for L, nm in ((B, '基線'), (A, '腕')):
                    v = [med([x['cls'].get((nn, c, y), (float('nan'),))[0] / x['cls'].get((nn, c, 1850), (float('nan'),))[0] for x in L]) for y in (1870, 1890, 1900, 1913)]
                    out.append(f'記録\t人数の1850年比\t{nn}\t{c}\t{nm}\t' + '\t'.join(f'{y}={u:.3f}' for y, u in zip((1870, 1890, 1900, 1913), v)))
    if has(A, 'exit'):
        for nn in NAT:
            for c in ('医者', '官僚', '商人'):
                for L, nm in ((B, '基線'), (A, '腕')):
                    v = [med([x['exit'].get((nn, c, dd), float('nan')) for x in L]) for dd in (1850, 1870, 1890, 1900)]
                    out.append(f'記録\t中流の出の率（四半期）\t{nn}\t{c}\t{nm}\t' + '\t'.join(f'{dd}年代={u:.4f}' for dd, u in zip((1850, 1870, 1890, 1900), v)))
    # S6 と記録（小商い）
    if has(B, 'pmax') and has(A, 'pmax'):
        bm = max(x['pmax'][0] for x in B); line = min(0.05, 10 * bm)
        am = max(A, key=lambda x: x['pmax'][0])['pmax']
        hit = am[0] > line
        out.append(f'S6\t工場労働者の小商いの出の率（四半期・国）\t基線の最大={bm:.5f}\t腕の最大={am[0]:.5f}（{am[1]}）\t線={line:.5f}\t{"止める" if hit else "通る"}')
        if hit: stops.append('S6')
    else: out.append('S6\t表なし')
    if has(B, 'half') and has(A, 'half'):
        out.append(f'記録\t州の都市労働者が小商いで1四半期に半分以上移った件（種の和）\t基線={sum(x["half"] for x in B)}\t腕={sum(x["half"] for x in A)}')
        for L, nm in ((B, '基線'), (A, '腕')):
            z = C.defaultdict(lambda: [0, 0.0])
            for x in L:
                for k, v in x['zero'].items(): z[k][0] += v[0]; z[k][1] += v[1]
            top = sorted(z.items(), key=lambda kv: -kv[1][0])[:6]
            out.append(f'記録\t点が0の州×年（種の和）\t{nm}\t件={sum(v[0] for v in z.values())}\t' + '・'.join(f'{k} {v[0]}件 商人と職人{v[1]:.1f}千人' for k, v in top))
    # W1（狙いどおり働いたか）
    if has(B, 'cls') and has(A, 'cls'):
        import math
        def dev(L):
            ds = []
            for nn in NAT:
                for c in PRO:
                    for y in (1890, 1900, 1910):
                        def xv(x):
                            a = x['cls'].get((nn, c, y)); w = x['cls'].get((nn, WORKER, y))
                            if not a or not w or not (a[0] > 0) or not (w[0] > 0) or not (w[1] > 0) or not (a[1] >= 0): return float('nan')
                            return (a[1] / a[0]) / (w[1] / w[0] * 1.5)
                        m = med([xv(x) for x in L])
                        if m == m and m > 0: ds.append(abs(math.log(m)))
            return (sum(ds) / len(ds) if ds else float('nan')), len(ds)
        db, nb = dev(B); da, na = dev(A)
        hit = not (da == da and db == db and da < 0.8 * db)
        out.append(f'W1\t医者と官僚のxの|ln x|の平均（1890・1900・1910・仏普英）\t基線={db:.4f}（{nb}枠）\t腕={da:.4f}（{na}枠）\t線=基線の0.8倍={0.8*db:.4f}未満で通る\t{"止める（狙いの外れ）" if hit else "通る"}')
        if hit: stops.append('W1')
    out.append('判定\t' + ('止める：' + '・'.join(stops) if stops else '止める線に当たらない'))
    sys.stdout.buffer.write(('\n'.join(out) + '\n').encode('utf-8'))   # LF のまま

if __name__ == '__main__':
    main()
