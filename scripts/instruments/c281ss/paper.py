# (1966) c281ss 紙の台本：国営の建設の点数を州×財の儲けの信号へ替える線の記録の読み（門ではない＝世界の数は全て記録）。
# 使い方: python -I -X utf8 paper.py <基線の生> <腕の生> [種の起点=1] [種の数=10]
# 読む表: capvan_s<種>.tsv（stateNewN・sigCellN・sigBelowN）・aib_s<種>.tsv（startedCount・startedOutlayPerMonth・buildingOutlayPerMonth・pendBuildingCount・raiseInBuildCount・stateProdCount・stateProdBuildingCount・pickRegions・pickDiff・startedGoods）
# 出すもの: 10 年ごとの stateNewN の和（種の平均）と腕÷基線・信号が負の州×財の割合・建設の支出・工事中の割合・着工の財の上位
import csv, sys, os, collections

def rows(path):
    if not os.path.exists(path):
        return None
    with open(path, encoding='utf-8', newline='') as fh:
        return list(csv.DictReader(fh, delimiter='\t'))

def num(v):
    try:
        x = float(v)
        return x if x == x else 0.0
    except (TypeError, ValueError):
        return 0.0

def read(d, seeds):
    dec = collections.Counter(); sig_n = 0.0; sig_below = 0.0; got = 0
    aib = collections.Counter(); goods = collections.Counter(); qn = 0
    for s in seeds:
        cv = rows(os.path.join(d, f'capvan_s{s}.tsv'))
        ab = rows(os.path.join(d, f'aib_s{s}.tsv'))
        if cv is None or ab is None:
            print(f'missing seed {s} in {d}'); continue
        got += 1
        for r in cv:
            y = int(num(r.get('year'))); dec[y // 10 * 10] += num(r.get('stateNewN'))
            sig_n += num(r.get('sigCellN')); sig_below += num(r.get('sigBelowN'))
        for r in ab:
            qn += 1
            for k in ('startedCount', 'startedOutlayPerMonth', 'buildingOutlayPerMonth', 'pendBuildingCount',
                      'raiseInBuildCount', 'stateProdCount', 'stateProdBuildingCount', 'pickRegions', 'pickDiff', 'calls'):
                aib[k] += num(r.get(k))
            for it in (r.get('startedGoods') or '').split(';'):
                if ':' in it:
                    g, n = it.rsplit(':', 1); goods[g] += num(n)
    return got, dec, sig_n, sig_below, aib, goods, qn

def main():
    sys.stdout.reconfigure(newline='\n')   # measurements/ は LF
    base, arm = sys.argv[1], sys.argv[2]
    s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    seeds = list(range(s0, s0 + n))
    B = read(base, seeds); A = read(arm, seeds)
    print(f'seeds from={s0} n={n} base_got={B[0]} arm_got={A[0]}')
    if B[0] == 0 or A[0] == 0:
        print('NO_DATA'); return
    print('decade\tbaseStateNewN\tarmStateNewN\tratio')
    for d in sorted(set(B[1]) | set(A[1])):
        b = B[1][d] / B[0]; a = A[1][d] / A[0]
        print(f'{d}\t{b:.4g}\t{a:.4g}\t{(a / b if b > 0 else float("nan")):.4g}')
    tb = sum(B[1].values()) / B[0]; ta = sum(A[1].values()) / A[0]
    print(f'allStateNewN\t{tb:.4g}\t{ta:.4g}\t{(ta / tb if tb > 0 else float("nan")):.4g}')
    for lab, X in (('base', B), ('arm', A)):
        sh = X[3] / X[2] if X[2] > 0 else float('nan')
        ag = X[4]; q = max(X[6], 1)
        bshare = ag['stateProdBuildingCount'] / ag['stateProdCount'] if ag['stateProdCount'] > 0 else float('nan')
        print(f'{lab}\tsigBelowShare\t{sh:.4f}\tstartedCount\t{ag["startedCount"]:.0f}\tstartedOutlayPerMonthSum\t{ag["startedOutlayPerMonth"]:.4g}'
              f'\tbuildingOutlayPerMonthMean\t{ag["buildingOutlayPerMonth"] / q:.4g}\tstateProdBuildingShare\t{bshare:.4f}'
              f'\tpickRegions\t{ag["pickRegions"]:.0f}\tpickDiff\t{ag["pickDiff"]:.0f}\traiseInBuild\t{ag["raiseInBuildCount"]:.0f}')
        print(f'{lab}\ttopStartedGoods\t' + ' '.join(f'{g}:{v:.0f}' for g, v in X[5].most_common(15)))

main()
