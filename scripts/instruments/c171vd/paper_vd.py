#!/usr/bin/env python3
# (1525) c170vd 紙の台本（記録の読み手）：鉱脈の初めの量を〈産出の能力の年率×年数〉へ直す線の記録を、基線の生と腕の生から同じ種で並べて出す。
#   呼び方：python paper_vd.py <基線の生> <腕の生> <種の起点> <種の数>   （例：E:/PoB_work/keep_1523/base_ins <腕>/ins 1 10・S11 は 11 10）
#   読む表：mintreg_s<種>.tsv（M と S11）・minecap_s<種>.tsv（M だけ・無ければ飛ばす）。エンジンの関数は呼ばない（表の列だけを読む）。
#   記録（門ではない＝作者 2026-11-16 の①）：
#     R1 捕捉：州ごとに depositFrac が初めて nan でなくなった四半期。州の最初の行で捕捉＝開幕（または州ができた四半期）・後で捕捉＝後から開く。
#        同じ州が基線と腕で同じ四半期に捕捉されたら k＝(1−f基線)/(1−f腕)（その四半期の末の残りの比）＝初めの量の 新÷旧 の推定。
#        開幕は両腕で捕捉の四半期の産出が同じならほぼ厳密。後から開く州の k は〈推定〉（捕捉の時点で両腕の世界が分かれている・f基線＝0 なら過小）。
#     R2 早い床：捕捉から 20 四半期以内に品位が床（≦DepositGradeFloor 0.15）へ落ちた州の数（開幕・後からに分ける）。
#     R3 床の州×年：年末の行（q%4==3）で品位が床の州×年・最後の行の depositFrac の平均・<0.1 の州の数・品位が一度でも 1 未満になった州（膝に届いた州）の数（開幕・後からに分ける）。
#     R4 金銀：prodAg・prodAu（行の時点の産出）の和・造幣が買えた量 qtyAg・qtyAu の和（開幕・後から・捕捉なしの州に分ける）。
#        R4y 年の系列：1850・1900・1940 年の prodAu・prodAg の世界の和と比 1900/1850・1940/1900（史実の桁の比べの材料・単位に依らない比）。
#     R5 minecap：鉱物の産出の和（全年）・1850/1900/1949 の産出の和・床の品位の産出の割合（gradeBin0）・品位 1 未満の産出の割合（1−gradeBin3）・残りの比の産出の重み（depFracOutW）。
#        minecap は国×財×年の表＝州の開幕・後からには分けられない。
#     KTOP k の上位 10 州（種・州・組）。capAll÷capProducing は表に無い（probe_k.txt の種 1・2 だけ）。
#     LATER 後から開く州ごとに捕捉の年・品位が床に初めて落ちた年（両腕）・k（推定）。
import sys, csv, os, statistics
sys.stdout.reconfigure(encoding='utf-8', newline='\n')
FLOOR = 0.15 + 1e-9
def yq(q): return 1783 + q // 4
def read_mintreg(path):
    if not os.path.exists(path): return None
    first, cap, fcap, rows = {}, {}, {}, {}
    with open(path, encoding='utf-8', newline='') as h:
        r = csv.reader(h, delimiter='\t'); hd = next(r)
        I = {n: i for i, n in enumerate(hd)}
        for x in r:
            k = x[I['region']]; q = int(x[I['q']])   # 州の名で数える（国が変わっても同じ州）
            if k not in first: first[k] = q
            d = x[I['depositFrac']]; g = float(x[I['grade']])
            if d != 'nan' and k not in cap: cap[k] = q; fcap[k] = float(d)
            v = []
            for nm in ('prodAg', 'prodAu', 'qtyAg', 'qtyAu'):
                f = float(x[I[nm]]); v.append(f if f == f else 0.0)
            rows.setdefault(k, []).append((q, d, g, v))
    grp = {k: ('never' if k not in cap else 'open' if cap[k] == first[k] else 'later') for k in first}
    return dict(first=first, cap=cap, fcap=fcap, rows=rows, grp=grp)
GROUPS = ('open', 'later', 'never')
def summ(m):
    x = {g: dict(n=0, early=0, flooryr=0, lastf=[], low=0, knee=0, agp=0.0, aup=0.0, agq=0.0, auq=0.0) for g in GROUPS}
    yr = {}
    for k, s in m['rows'].items():
        g = m['grp'][k]; a = x[g]; a['n'] += 1
        if k in m['cap']:
            q0 = m['cap'][k]
            if any(q0 <= q <= q0 + 20 and gr <= FLOOR for (q, d, gr, v) in s): a['early'] += 1
            if any(gr < 1.0 for (q, d, gr, v) in s): a['knee'] += 1
        a['flooryr'] += sum(1 for (q, d, gr, v) in s if q % 4 == 3 and gr <= FLOOR)
        d = s[-1][1]
        if d != 'nan': a['lastf'].append(float(d)); a['low'] += float(d) < 0.1
        for (q, d, gr, v) in s:
            a['agp'] += v[0]; a['aup'] += v[1]; a['agq'] += v[2]; a['auq'] += v[3]
            y = yq(q)
            if y in (1850, 1900, 1940):
                t = yr.setdefault(y, [0.0, 0.0]); t[0] += v[0]; t[1] += v[1]
    for g in GROUPS:
        lf = x[g].pop('lastf'); x[g]['lastmean'] = (sum(lf) / len(lf)) if lf else float('nan')
    return x, yr
def read_minecap(path):
    if not os.path.exists(path): return None
    tot = 0.0; by = {}; fl = {}; dw = {}; lt1 = {}
    with open(path, encoding='utf-8', newline='') as h:
        r = csv.reader(h, delimiter='\t'); hd = next(r); I = {n: i for i, n in enumerate(hd)}
        for x in r:
            y = int(x[I['year']]); o = float(x[I['outputSum']])
            if not (o == o): continue
            tot += o
            if y in (1850, 1900, 1949):
                by[y] = by.get(y, 0) + o
                g0 = float(x[I['gradeBin0']]); fl[y] = fl.get(y, 0) + (o * g0 if g0 == g0 else 0)
                g3 = float(x[I['gradeBin3']]); lt1[y] = lt1.get(y, 0) + (o * (1 - g3) if g3 == g3 else 0)
                df = float(x[I['depFracOutW']]); dw[y] = dw.get(y, 0) + (o * df if df == df else 0)
    return dict(tot=tot, by=by, fl=fl, dw=dw, lt1=lt1)
def floor_year(s):
    for (q, d, gr, v) in s:
        if gr <= FLOOR: return yq(q)
    return None
def main():
    base, arm, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    print('# paper_vd base=%s arm=%s seeds=%d..%d' % (base, arm, s0, s0 + n - 1))
    print('seed\tside\tgroup\tn\tearlyFloor20q\tfloorRegionYears\tlastDepFracMean\tlastDep<0.1\treachedKnee\tprodAg\tprodAu\tmintAg\tmintAu')
    ks = {'open': [], 'later': []}; chg = {'open': [0, 0, 0], 'later': [0, 0, 0]}; T = {'base': {}, 'arm': {}}
    YR = {'base': {}, 'arm': {}}; KALL = []; LATER = []
    fb0 = {'open': 0, 'later': 0}; qmis = 0; oneside = 0
    for s in range(s0, s0 + n):
        mb = read_mintreg(os.path.join(base, 'mintreg_s%d.tsv' % s)); ma = read_mintreg(os.path.join(arm, 'mintreg_s%d.tsv' % s))
        if mb is None or ma is None: print('%d\tMISSING' % s); continue
        for side, m in (('base', mb), ('arm', ma)):
            x, yr = summ(m)
            for g in GROUPS:
                a = x[g]
                print('%d\t%s\t%s\t%d\t%d\t%d\t%.6g\t%d\t%d\t%.6g\t%.6g\t%.6g\t%.6g' % (s, side, g, a['n'], a['early'], a['flooryr'], a['lastmean'], a['low'], a['knee'], a['agp'], a['aup'], a['agq'], a['auq']))
                for kk in ('n', 'early', 'flooryr', 'low', 'knee', 'agp', 'aup', 'agq', 'auq'):
                    T[side][(g, kk)] = T[side].get((g, kk), 0) + a[kk]
            for y, t in yr.items():
                u = YR[side].setdefault(y, [0.0, 0.0]); u[0] += t[0]; u[1] += t[1]
        for k, q in mb['cap'].items():
            if k not in ma['cap']: oneside += 1; continue
            if ma['cap'][k] != q: qmis += 1; continue
            fb, fa = mb['fcap'][k], ma['fcap'][k]
            if not (1 - fa > 0): continue
            kv = (1 - fb) / (1 - fa); grp = 'open' if q == mb['first'][k] else 'later'
            if fb <= 1e-12: fb0[grp] += 1
            ks[grp].append(kv); KALL.append((kv, s, k, grp))
            chg[grp][0 if kv > 1 + 1e-9 else 1 if kv < 1 - 1e-9 else 2] += 1
        oneside += sum(1 for k in ma['cap'] if k not in mb['cap'])
        for k, q in mb['cap'].items():
            if mb['grp'][k] != 'later': continue
            kq = ma['cap'].get(k)
            kv = ((1 - mb['fcap'][k]) / (1 - ma['fcap'][k])) if (kq == q and 1 - ma['fcap'][k] > 0) else float('nan')
            LATER.append((s, k, yq(q), floor_year(mb['rows'][k]), floor_year(ma['rows'][k]) if k in ma['rows'] else None, kv))
        cb = read_minecap(os.path.join(base, 'minecap_s%d.tsv' % s)); ca = read_minecap(os.path.join(arm, 'minecap_s%d.tsv' % s))
        if cb and ca:
            for side, c in (('base', cb), ('arm', ca)):
                print('%d\t%s_minecap\ttotOut=%.6g\t%s' % (s, side, c['tot'], '\t'.join('y%d:out=%.6g,floorShare=%.4g,gradeLt1Share=%.4g,depFracW=%.4g' % (y, c['by'].get(y, 0), c['fl'].get(y, 0) / c['by'][y] if c['by'].get(y) else float('nan'), c['lt1'].get(y, 0) / c['by'][y] if c['by'].get(y) else float('nan'), c['dw'].get(y, 0) / c['by'][y] if c['by'].get(y) else float('nan')) for y in (1850, 1900, 1949))))
                T[side][('all', 'mineOut')] = T[side].get(('all', 'mineOut'), 0) + c['tot']
                for y in (1900, 1949):
                    T[side][('all', 'out%d' % y)] = T[side].get(('all', 'out%d' % y), 0) + c['by'].get(y, 0)
                    T[side][('all', 'lt1_%d' % y)] = T[side].get(('all', 'lt1_%d' % y), 0) + c['lt1'].get(y, 0)
    print('# 合計（種の和）')
    for key in sorted(T['base'].keys()):
        b, a = T['base'].get(key), T['arm'].get(key)
        if b is None or a is None: continue
        print('TOTAL\t%s\t%s\tbase=%.6g\tarm=%.6g\tarm/base=%s' % (key[0], key[1], b, a, ('%.4g' % (a / b)) if b else 'nan'))
    for side in ('base', 'arm'):
        for y in (1900, 1949):
            o = T[side].get(('all', 'out%d' % y))
            if o: print('GRADELT1\t%s\t%d\tshare=%.4g' % (side, y, T[side][('all', 'lt1_%d' % y)] / o))
    for side in ('base', 'arm'):
        Y = YR[side]
        if all(y in Y for y in (1850, 1900, 1940)):
            def rt(a, b, i): return ('%.4g' % (Y[a][i] / Y[b][i])) if Y[b][i] else 'nan'
            print('R4Y\t%s\tAg1850=%.6g\tAg1900=%.6g\tAg1940=%.6g\tAu1850=%.6g\tAu1900=%.6g\tAu1940=%.6g\tAg1900/1850=%s\tAg1940/1900=%s\tAu1900/1850=%s\tAu1940/1900=%s' % (
                side, Y[1850][0], Y[1900][0], Y[1940][0], Y[1850][1], Y[1900][1], Y[1940][1], rt(1900, 1850, 0), rt(1940, 1900, 0), rt(1900, 1850, 1), rt(1940, 1900, 1)))
    for grp in ('open', 'later'):
        c = ks[grp]; tag = '' if grp == 'open' else '\t推定'
        if c: print('K\t%s\tn=%d\tk>1:%d\tk<1:%d\tk=1:%d\tmin=%.4g\tmedian=%.4g\tmax=%.4g\tfBase0=%d%s' % (grp, len(c), chg[grp][0], chg[grp][1], chg[grp][2], min(c), statistics.median(c), max(c), fb0[grp], tag))
        else: print('K\t%s\tn=0' % grp)
    print('KOUT\tcaptureQuarterMismatch=%d\tcapturedOneSideOnly=%d' % (qmis, oneside))
    for kv, s, k, grp in sorted(KALL, reverse=True)[:10]:
        print('KTOP\t%d\t%s\t%s\tk=%.6g' % (s, k, grp, kv))
    for s, k, cy, fb, fa, kv in LATER:
        print('LATER\t%d\t%s\tcapYear=%d\tbaseFloorYear=%s\tarmFloorYear=%s\tk=%s' % (s, k, cy, fb if fb else 'none', fa if fa else 'none', ('%.6g' % kv) if kv == kv else 'nan'))
main()
