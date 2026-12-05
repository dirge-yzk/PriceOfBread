#!/usr/bin/env python3
# (1530) c171vd 紙の予言の台本（腕の前・記録の読み手）：鉱脈の初めの量を別の式にした時の R4Y（mintreg の金銀の産出の 1850・1900・1940 年の種の和の比）を、
#   基線の生の mintreg の depositFrac の道筋に〈新÷旧の初めの量 k〉を当てて予言する。エンジンの関数は呼ばない（表の列だけを読む）。
#   呼び方：python predict_vd2.py <基線の生（mintreg_s<種>.tsv）> <probe の出力（cap_s<種>.tsv）> <種の起点> <種の数> <形 des|cap|one>
#     des＝初めの量を捕捉の月の州の鉱物の DesiredOutput（>0 だけ）の和の年率×年数（この線の形）
#     cap＝能力 Capacity（>0 だけ）の和の年率×年数（1 回目 (1525) の形＝合流 (1528) の腕 M の実測で紙を較正する）
#     one＝k＝1（旗 0＝何もしない実装＝基線の R4Y をそのまま返すことの確かめ）
#   k＝新の初めの量÷旧の初めの量＝（捕捉の月の和）÷（捕捉の月の産出の和）。probe（D:/PoB_work/c171vd_work/probe）が日ごとに捕捉を見て書いた値。
#   道筋の当て方（一次の近似〈推〉）：
#     旧の 1 四半期の掘った量 E（旧の初めの量の単位）＝f(q−1)−f(q)＋0.6×大鉱脈の回数（f が 0.3 より上がった四半期を大鉱脈と読む＝BonanzaDepositYears÷DepositYearsAtBirth＝0.6）。
#     旧の f が 0 に張り付いた四半期は E が見えない＝最後に見えた〈品位 1 あたりの掘る速さ〉×旧の品位で埋める（下限は f(q−1)）。
#     新の掘る量＝E×品位(新)÷品位(旧)（能力は品位に比例＝EconomyStep の mineralMul）・新の f＝f(q−1)＋0.6×回数−新の掘る量÷k（0 で止める）。
#     新の金銀の産出＝旧の産出×品位(新の f)÷品位(旧の f)。値段と採算の戻りは入れない（記録・〈推〉）。
#   品位(f)＝f≧0.5 で 1・それ未満は 0.15＋0.85×max(0,f)÷0.5（DepositGradeKnee 0.5・DepositGradeFloor 0.15＝p10 :33・:34 の値を写した）。
import sys, csv, os, statistics
sys.stdout.reconfigure(encoding='utf-8', newline='\n')
KNEE, FLOOR, BON = 0.5, 0.15, 0.6
YEARS = (1850, 1900, 1940)
def g(f): return 1.0 if f >= KNEE else FLOOR + (1.0 - FLOOR) * max(0.0, f) / KNEE
def yq(q): return 1783 + q // 4
def read_probe(path, mode):
    k = {}; delay = 0; rows = 0
    with open(path, encoding='utf-8', newline='') as h:
        for x in csv.DictReader(h, delimiter='\t'):
            rows += 1
            first = float(x['firstOut']); new = {'des': float(x['sumDes']), 'cap': float(x['sumCap']), 'one': first}[mode]
            if not (new > 0): delay += 1; kv = float('nan')   # 新の式で初めの量が 0＝その月は捕捉しない（次の月に回る）＝旧の道筋のまま（記録）
            else: kv = new / first
            k[x['region']] = (kv, int(x['q']), first)
    return k, delay, rows
def read_mintreg(path):
    rows = {}
    with open(path, encoding='utf-8', newline='') as h:
        r = csv.reader(h, delimiter='\t'); hd = next(r); I = {n: i for i, n in enumerate(hd)}
        for x in r:
            v = []
            for nm in ('prodAg', 'prodAu'):
                f = float(x[I[nm]]); v.append(f if f == f else 0.0)
            d = x[I['depositFrac']]
            rows.setdefault(x[I['region']], []).append((int(x[I['q']]), float(d) if d != 'nan' else None, v))
    return rows
def walk(s, k):
    """1 州の道筋：[(q, 比 新÷旧の産出)]"""
    out = []; started = False; fo_prev = fn_prev = None; rfull = None
    for (q, fo, v) in s:
        if fo is None: out.append((q, 1.0)); continue
        if not started:
            started = True
            fn = max(0.0, 1.0 - (1.0 - fo) / k)
        else:
            d = fo_prev - fo; nb = 0
            if d < -0.3: nb = max(1, int(round(-d / BON)))
            e = max(0.0, d + BON * nb)
            if fo <= 1e-12:
                est = rfull * g(fo_prev) if rfull is not None else 0.0
                e = max(e, est)
            else:
                gp = g(fo_prev)
                if gp > 0: rfull = e / gp
            en = e * g(fn_prev) / g(fo_prev)
            fn = max(0.0, fn_prev + BON * nb - en / k)
        out.append((q, g(fn) / g(fo)))
        fo_prev, fn_prev = fo, fn
    return out
def main():
    base, probe, s0, n, mode = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4]), sys.argv[5]
    print('# predict_vd2 base=%s probe=%s seeds=%d..%d mode=%s' % (base, probe, s0, s0 + n - 1, mode))
    Y = {'base': {y: [0.0, 0.0] for y in YEARS}, 'pred': {y: [0.0, 0.0] for y in YEARS}}
    K = {'open': [], 'later': []}; KW = {'open': [0.0, 0.0], 'later': [0.0, 0.0]}; CH = {'open': [0, 0, 0], 'later': [0, 0, 0]}
    miss = qmis = delays = prow = 0
    for s in range(s0, s0 + n):
        pk, dl, pr = read_probe(os.path.join(probe, 'cap_s%d.tsv' % s), mode); delays += dl; prow += pr
        m = read_mintreg(os.path.join(base, 'mintreg_s%d.tsv' % s))
        for reg, rows in m.items():
            rows.sort(key=lambda t: t[0])
            capq = next((q for (q, fo, v) in rows if fo is not None), None)
            kv = 1.0
            if capq is not None:
                if reg not in pk: miss += 1
                else:
                    kk, pq, first = pk[reg]
                    if pq != capq: qmis += 1
                    elif kk == kk:
                        kv = kk; grp = 'open' if capq == rows[0][0] else 'later'
                        K[grp].append(kv); KW[grp][0] += kv * first; KW[grp][1] += first
                        CH[grp][0 if kv > 1 + 1e-9 else 1 if kv < 1 - 1e-9 else 2] += 1
            path = walk(rows, kv) if capq is not None else [(q, 1.0) for (q, fo, v) in rows]
            for (q, fo, v), (q2, r) in zip(rows, path):
                y = yq(q)
                if y in Y['base']:
                    Y['base'][y][0] += v[0]; Y['base'][y][1] += v[1]
                    Y['pred'][y][0] += v[0] * r; Y['pred'][y][1] += v[1] * r
    print('CHECK\tprobeRows=%d\tnotInProbe=%d\tcaptureQuarterMismatch=%d\tnewInitZero(delay)=%d' % (prow, miss, qmis, delays))
    for grp in ('open', 'later'):
        c = K[grp]
        if c:
            c2 = sorted(c); w = KW[grp][0] / KW[grp][1] if KW[grp][1] else float('nan')
            print('K\t%s\tn=%d\tk>1:%d\tk<1:%d\tk=1:%d\tp10=%.4g\tmedian=%.4g\tp90=%.4g\tmin=%.4g\tmax=%.4g\tweightedByOldInit=%.4g' % (
                grp, len(c), CH[grp][0], CH[grp][1], CH[grp][2], c2[len(c2) // 10], statistics.median(c2), c2[len(c2) * 9 // 10], c2[0], c2[-1], w))
        else: print('K\t%s\tn=0' % grp)
    for side in ('base', 'pred'):
        y = Y[side]
        def rt(a, b, i): return ('%.4g' % (y[a][i] / y[b][i])) if y[b][i] else 'nan'
        print('R4Y\t%s\tAg1850=%.6g\tAg1900=%.6g\tAg1940=%.6g\tAu1850=%.6g\tAu1900=%.6g\tAu1940=%.6g\tAg1900/1850=%s\tAg1940/1900=%s\tAu1900/1850=%s\tAu1940/1900=%s' % (
            side, y[1850][0], y[1900][0], y[1940][0], y[1850][1], y[1900][1], y[1940][1], rt(1900, 1850, 0), rt(1940, 1900, 0), rt(1900, 1850, 1), rt(1940, 1900, 1)))
    # 10 倍の線（合流 (1528) の予言 [5] の形を写す＝外＝下の端未満か上の端超）
    LINES = (('Ag1900/1850', 1900, 1850, 0, 0.6, 70), ('Au1900/1850', 1900, 1850, 1, 0.4, 70), ('Au1940/1900', 1940, 1900, 1, 0.3, 30), ('Ag1940/1900', 1940, 1900, 0, 0.15, 15))
    y = Y['pred']; out = 0
    for nm, a, b, i, lo, hi in LINES:
        v = y[a][i] / y[b][i] if y[b][i] else float('nan')
        bad = not (lo <= v <= hi); out += bad
        print('LINE\t%s\tpred=%.4g\tinside=[%g,%g]\t%s' % (nm, v, lo, hi, 'OUT' if bad else 'in'))
    print('LINES_OUT\t%d' % out)
main()
