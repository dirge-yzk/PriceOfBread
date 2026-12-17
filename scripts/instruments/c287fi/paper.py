# (1996) c287fi 紙の台本（記録だけ・採否に使わない）：器の外の 1 棟の限界の率が投入の充足 LastInputFill を読むと、何が動くか。
# 呼び方：python -I -X utf8 paper.py <基線の生> <腕の生 または -> <種の起点> <種の終わり>
# 数える物（基線と腕の各々）：
#   A〜D  c285fo/paper2.py と同じ定義（prodcap_s：A 席の道 lastInputFill<1 の能力の割合・B 不足のうち投入の部分・C 器の外〔isRgo 1〕採算が正で lastInputFill<1 の能力の割合・D 席の道の重みつき平均）
#   E     器の外（isRgo 1・採算が正）の能力の重みつき lastInputFill の平均＝同じ盤面の v の新÷旧の集計（頭数の控えが正の個体の上界）
#   P     nsrate_s の候補の行（新の率＞0）の数と、そのうち prodcap の最も近い年（prodcap は 1784 年からの抜き取りの年だけ＝1783 年の行は 1784 年で読む・差が同じなら後の年）・国の名・財（採算が正の作り手全て）の重みつき充足が 1 未満の行の数（率が下がりうる候補の上界＝選びの替わりうる候補）
#         P と I は〈1783 年〉と〈1784 年以降〉に分けて出す（事前登録 §4 の予言 1・2 を読むため・腕の前の反証役の中の指摘・追記 2）
#   I     nsfill_s（この線の計器・腕だけ）の合計：数えた器の外の個体・充足＜1 の個体・Σ頭数×v の旧と新・新÷旧
import sys, os, math

def rows(path):
    with open(path, 'rb') as f:
        ls = f.read().decode('utf-8').splitlines()
    if not ls: return
    h = ls[0].split('\t'); ix = {n: i for i, n in enumerate(h)}
    for ln in ls[1:]:
        c = ln.split('\t')
        if len(c) < len(h): continue
        yield c, ix

def fnum(x):
    try:
        v = float(x); return v if math.isfinite(v) else None
    except ValueError:
        return None

def count(d, s0, s1):
    a = dict(capF=0.0, capF1=0.0, inW=0.0, defT=0.0, defI=0.0, capR=0.0, capR1=0.0, rW=0.0, seeds=0)
    for e in ('83', 'L'):
        for k in ('pN', 'pE', 'pYr', 'pLow', 'iN', 'iF', 'iRows'): a[k + e] = 0
        for k in ('iOld', 'iNew'): a[k + e] = 0.0
    for s in range(s0, s1 + 1):
        p = os.path.join(d, 'prodcap_s%d.tsv' % s)
        if not os.path.exists(p):
            print('欠け', p); continue
        a['seeds'] += 1
        agg = {}
        for c, ix in rows(p):
            cap = fnum(c[ix['capacity']]); out = fnum(c[ix['output']]); lif = fnum(c[ix['lastInputFill']]); pf = fnum(c[ix['profitFactor']])
            if cap is None or out is None or lif is None or pf is None or cap <= 0: continue
            if c[ix['isRgo']] == '0':
                a['capF'] += cap; a['inW'] += cap * lif
                if lif < 1: a['capF1'] += cap
                fill = min(out / cap, 1.0)
                if 0 < fill < 1:
                    dt = -math.log(fill); di = -math.log(min(max(lif, 1e-12), 1.0))
                    a['defT'] += cap * dt; a['defI'] += cap * min(di, dt)
            elif pf > 0:
                a['capR'] += cap; a['rW'] += cap * lif
                if lif < 1: a['capR1'] += cap
            if pf > 0:
                k = (c[ix['year']], c[ix['ownerNation']], c[ix['good']])
                g = agg.setdefault(k, [0.0, 0.0]); g[0] += cap; g[1] += cap * lif
        yrs = sorted({int(k[0]) for k in agg})
        def near(y):
            return str(min(yrs, key=lambda x: (abs(x - y), -x))) if yrs else None
        q = os.path.join(d, 'nsrate_s%d.tsv' % s)
        if os.path.exists(q):
            for c, ix in rows(q):
                r = fnum(c[ix['newRate']])
                if r is None or r <= 0: continue
                e = '83' if c[ix['year']] == '1783' else 'L'
                a['pN' + e] += 1
                if c[ix['eligible']] == '1': a['pE' + e] += 1
                g = agg.get((near(int(c[ix['year']])), c[ix['nation']], c[ix['good']]))
                if g and g[0] > 0:
                    a['pYr' + e] += 1
                    if g[1] / g[0] < 1: a['pLow' + e] += 1
        q = os.path.join(d, 'nsfill_s%d.tsv' % s)
        if os.path.exists(q):
            for c, ix in rows(q):
                e = '83' if c[ix['year']] == '1783' else 'L'
                a['iRows' + e] += 1
                a['iN' + e] += int(c[ix['n']]); a['iF' + e] += int(c[ix['nFillLt1']])
                a['iOld' + e] += fnum(c[ix['valueOld']]) or 0.0; a['iNew' + e] += fnum(c[ix['valueNew']]) or 0.0
    return a

def show(tag, a):
    f = lambda x, y: (x / y) if y > 0 else float('nan')
    print('%s 種 %d' % (tag, a['seeds']))
    print('  A %.3f・B %.3f・C %.3f・D %.4f' % (f(a['capF1'], a['capF']), f(a['defI'], a['defT']), f(a['capR1'], a['capR']), f(a['inW'], a['capF'])))
    print('  E 器の外（採算が正）の重みつき充足 %.4f' % f(a['rW'], a['capR']))
    for e, yl in (('83', '1783 年'), ('L', '1784 年以降')):
        print('  P[%s] 候補の行（新の率>0）%d（うち席になる工場 %d）・prodcap の最も近い年と国と財が引ける行 %d・その財の採算が正の作り手の重みつき充足<1 の行 %d（割合 %.3f）' % (yl, a['pN' + e], a['pE' + e], a['pYr' + e], a['pLow' + e], f(a['pLow' + e], a['pYr' + e])))
    for e, yl in (('83', '1783 年'), ('L', '1784 年以降')):
        if a['iRows' + e]:
            print('  I[%s] nsfill 行 %d・個体 %d・充足<1 %d（割合 %.3f）・Σ頭数×v 旧 %.6g 新 %.6g 新÷旧 %.4f' % (yl, a['iRows' + e], a['iN' + e], a['iF' + e], f(a['iF' + e], a['iN' + e]), a['iOld' + e], a['iNew' + e], f(a['iNew' + e], a['iOld' + e])))
        else:
            print('  I[%s] nsfill の表なし（または行なし）' % yl)

if __name__ == '__main__':
    base, arm, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    show('基線 ' + base, count(base, s0, s1))
    if arm != '-': show('腕 ' + arm, count(arm, s0, s1))
