#!/usr/bin/env python3
# (1525) c170vd 紙の台本（記録の読み手）：鉱脈の初めの量を〈産出の能力の年率×年数〉へ直す線の記録を、基線の生と腕の生から同じ種で並べて出す。
#   呼び方：python paper_vd.py <基線の生> <腕の生> <種の起点> <種の数>   （例：E:/PoB_work/keep_1523/base_ins <腕>/ins 1 10・S11 は 11 10）
#   読む表：mintreg_s<種>.tsv（M と S11）・minecap_s<種>.tsv（M だけ・無ければ飛ばす）。エンジンの関数は呼ばない（表の列だけを読む）。
#   記録（門ではない＝作者 2026-11-16 の①）：
#     R1 捕捉：州ごとに depositFrac が初めて nan でなくなった四半期。州の最初の行で捕捉＝開幕（または州ができた四半期）・後で捕捉＝後から開く。
#        同じ州が基線と腕で同じ四半期に捕捉されたら k＝(1−f基線)/(1−f腕)（その四半期の末の残りの比）＝初めの量の 新÷旧 の推定（捕捉の四半期の産出が両腕で同じなら厳密）。
#     R2 早い床：捕捉から 20 四半期以内に品位が床（≦DepositGradeFloor 0.15）へ落ちた州の数（狙いの観測量）。
#     R3 床の州×年：年末の行（q%4==3）で品位が床の州×年・最後の行の depositFrac の平均・<0.1 の州の数。
#     R4 金銀：prodAg・prodAu（行の時点の産出）の和・造幣が買えた量 qtyAg・qtyAu の和。
#     R5 minecap：鉱物の産出の和（全年）・1850/1900/1949 の産出の和・床の品位の産出の割合（gradeBin0）・残りの比の産出の重み（depFracOutW）。
import sys, csv, os, statistics
FLOOR = 0.15 + 1e-9
def read_mintreg(path):
    if not os.path.exists(path): return None
    first, cap, fcap, rows = {}, {}, {}, {}
    agp = aup = agq = auq = 0.0
    with open(path, encoding='utf-8', newline='') as h:
        r = csv.reader(h, delimiter='\t'); hd = next(r)
        I = {n: i for i, n in enumerate(hd)}
        for x in r:
            k = x[I['region']]; q = int(x[I['q']])   # 州の名で数える（国が変わっても同じ州）
            if k not in first: first[k] = q
            d = x[I['depositFrac']]; g = float(x[I['grade']])
            if d != 'nan' and k not in cap: cap[k] = q; fcap[k] = float(d)
            rows.setdefault(k, []).append((q, d, g))
            for nm in ('prodAg', 'prodAu', 'qtyAg', 'qtyAu'):
                v = float(x[I[nm]])
                if v == v:
                    if nm == 'prodAg': agp += v
                    elif nm == 'prodAu': aup += v
                    elif nm == 'qtyAg': agq += v
                    else: auq += v
    return dict(first=first, cap=cap, fcap=fcap, rows=rows, agp=agp, aup=aup, agq=agq, auq=auq)
def summ(m):
    op = sum(1 for k in m['cap'] if m['cap'][k] == m['first'][k]); la = len(m['cap']) - op
    early = 0; fy = 0; lastf = []; low = 0
    for k, s in m['rows'].items():
        if k in m['cap']:
            q0 = m['cap'][k]
            if any(q0 <= q <= q0 + 20 and g <= FLOOR for (q, d, g) in s): early += 1
        fy += sum(1 for (q, d, g) in s if q % 4 == 3 and g <= FLOOR)
        d = s[-1][1]
        if d != 'nan': lastf.append(float(d)); low += float(d) < 0.1
    return dict(open=op, later=la, never=len(m['first']) - len(m['cap']), early=early, flooryr=fy,
                lastmean=(sum(lastf) / len(lastf)) if lastf else float('nan'), low=low,
                agp=m['agp'], aup=m['aup'], agq=m['agq'], auq=m['auq'])
def read_minecap(path):
    if not os.path.exists(path): return None
    tot = 0.0; by = {}; fl = {}; dw = {}
    with open(path, encoding='utf-8', newline='') as h:
        r = csv.reader(h, delimiter='\t'); hd = next(r); I = {n: i for i, n in enumerate(hd)}
        for x in r:
            y = int(x[I['year']]); o = float(x[I['outputSum']])
            if not (o == o): continue
            tot += o
            if y in (1850, 1900, 1949):
                by[y] = by.get(y, 0) + o
                g0 = float(x[I['gradeBin0']]); fl[y] = fl.get(y, 0) + (o * g0 if g0 == g0 else 0)
                df = float(x[I['depFracOutW']]); dw[y] = dw.get(y, 0) + (o * df if df == df else 0)
    return dict(tot=tot, by=by, fl=fl, dw=dw)
def main():
    base, arm, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    print('# paper_vd base=%s arm=%s seeds=%d..%d' % (base, arm, s0, s0 + n - 1))
    print('seed\tside\topen\tlater\tnever\tearlyFloor20q\tfloorRegionYears\tlastDepFracMean\tlastDep<0.1\tprodAg\tprodAu\tmintAg\tmintAu')
    ks_open, ks_late = [], []; chg = {'open': [0, 0, 0], 'later': [0, 0, 0]}; T = {'base': {}, 'arm': {}}
    for s in range(s0, s0 + n):
        mb = read_mintreg(os.path.join(base, 'mintreg_s%d.tsv' % s)); ma = read_mintreg(os.path.join(arm, 'mintreg_s%d.tsv' % s))
        if mb is None or ma is None: print('%d\tMISSING' % s); continue
        for side, m in (('base', mb), ('arm', ma)):
            x = summ(m); print('%d\t%s\t%d\t%d\t%d\t%d\t%d\t%.6g\t%d\t%.6g\t%.6g\t%.6g\t%.6g' % (s, side, x['open'], x['later'], x['never'], x['early'], x['flooryr'], x['lastmean'], x['low'], x['agp'], x['aup'], x['agq'], x['auq']))
            for kk in ('open', 'later', 'early', 'flooryr', 'low', 'agp', 'aup', 'agq', 'auq'): T[side][kk] = T[side].get(kk, 0) + x[kk]
        for k, q in mb['cap'].items():
            if ma['cap'].get(k) != q: continue
            fb, fa = mb['fcap'][k], ma['fcap'][k]
            if not (1 - fa > 0): continue
            kv = (1 - fb) / (1 - fa); grp = 'open' if q == mb['first'][k] else 'later'
            (ks_open if grp == 'open' else ks_late).append(kv)
            chg[grp][0 if kv > 1 + 1e-9 else 1 if kv < 1 - 1e-9 else 2] += 1
        cb = read_minecap(os.path.join(base, 'minecap_s%d.tsv' % s)); ca = read_minecap(os.path.join(arm, 'minecap_s%d.tsv' % s))
        if cb and ca:
            for side, c in (('base', cb), ('arm', ca)):
                print('%d\t%s_minecap\ttotOut=%.6g\t%s' % (s, side, c['tot'], '\t'.join('y%d:out=%.6g,floorShare=%.4g,depFracW=%.4g' % (y, c['by'].get(y, 0), c['fl'].get(y, 0) / c['by'][y] if c['by'].get(y) else float('nan'), c['dw'].get(y, 0) / c['by'][y] if c['by'].get(y) else float('nan')) for y in (1850, 1900, 1949))))
                T[side]['mineOut'] = T[side].get('mineOut', 0) + c['tot']
    print('# 合計（種の和）')
    for kk in ('open', 'later', 'early', 'flooryr', 'low', 'agp', 'aup', 'agq', 'auq', 'mineOut'):
        b, a = T['base'].get(kk), T['arm'].get(kk)
        if b is None: continue
        print('TOTAL\t%s\tbase=%.6g\tarm=%.6g\tarm/base=%s' % (kk, b, a, ('%.4g' % (a / b)) if b else 'nan'))
    for grp, ks in (('open', ks_open), ('later', ks_late)):
        c = chg[grp]
        if ks: print('K\t%s\tn=%d\tk>1:%d\tk<1:%d\tk=1:%d\tmin=%.4g\tmedian=%.4g\tmax=%.4g' % (grp, len(ks), c[0], c[1], c[2], min(ks), statistics.median(ks), max(ks)))
        else: print('K\t%s\tn=0' % grp)
main()
