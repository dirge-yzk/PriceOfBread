# (1985) c285fo 紙の台本：国営の建設の点数から埋まりの掛けを外す線の記録の数え（採否の門ではない＝門は単体の試験と合流の止める線）。
# 使い方：python -I -X utf8 paper.py <基線の生> [<腕の生>] [種の起点 種の終わり]   例：... D:/PoB_work/keep_1983/base_ins D:/.../ins 1 10
# 生のフォルダに aib_s<種>.tsv と capvan_s<種>.tsv があること。腕を渡さなければ基線だけを数える。
import sys, os, collections

def col(header, name):
    return header.index(name)

def read(path):
    with open(path, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    h = lines[0].split('\t')
    return h, [l.split('\t') for l in lines[1:] if l]

def num(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except ValueError:
        return 0.0

def count(d, s0, s1):
    r = collections.OrderedDict()
    goods = collections.Counter(); fills = []
    started = 0.0; tallied = 0; pickR = 0.0; pickD = 0.0; stNew = 0.0; seeds = 0
    prodN = 0.0; prodB = 0.0
    for s in range(s0, s1 + 1):
        pa = os.path.join(d, 'aib_s%d.tsv' % s); pc = os.path.join(d, 'capvan_s%d.tsv' % s)
        if not (os.path.exists(pa) and os.path.exists(pc)):
            continue
        seeds += 1
        h, rows = read(pa)
        iS, iG, iPR, iPD = col(h, 'startedCount'), col(h, 'startedGoods'), col(h, 'pickRegions'), col(h, 'pickDiff')
        iPC, iPB = col(h, 'stateProdCount'), col(h, 'stateProdBuildingCount')
        for row in rows:
            started += num(row[iS]); pickR += num(row[iPR]); pickD += num(row[iPD])
            if row[iG]:
                for kv in row[iG].split(';'):
                    if ':' in kv:
                        k, v = kv.rsplit(':', 1); goods[k] += int(num(v)); tallied += int(num(v))
            prodN += num(row[iPC]); prodB += num(row[iPB])
        h, rows = read(pc)
        iSeat, iFill, iNew = col(h, 'sigSeats'), col(h, 'sigFillSeats'), col(h, 'stateNewN')
        for row in rows:
            se = num(row[iSeat]); stNew += num(row[iNew])
            if se > 0: fills.append(num(row[iFill]) / se)
    fills.sort()
    q = lambda p: fills[min(len(fills) - 1, int(p * len(fills)))] if fills else float('nan')
    r['種の数'] = seeds
    r['国営の着工（startedCount の和）'] = started
    r['国営の着工（startedGoods の財ごとの和＝2 つ目の数え）'] = tallied
    r['新しい国営の作り手（capvan stateNewN の和）'] = stNew
    r['工事中の割合（stateProdBuildingCount÷stateProdCount の和）'] = prodB / prodN if prodN > 0 else float('nan')
    r['選びの州の回（pickRegions）'] = pickR
    r['旧の選びと新の選びが違う割合（pickDiff÷pickRegions）'] = pickD / pickR if pickR > 0 else float('nan')
    r['州×財の信号の席で重みを付けた埋まり（国×四半期）の 10・25・50・75・90%'] = ' '.join('%.3f' % q(p) for p in (0.1, 0.25, 0.5, 0.75, 0.9))
    r['埋まり 0.5 未満の国×四半期の割合'] = sum(1 for f in fills if f < 0.5) / len(fills) if fills else float('nan')
    r['着工の財の上位 8'] = ' '.join('%s:%d' % kv for kv in goods.most_common(8))
    return r

args = sys.argv[1:]
base = args[0]; arm = args[1] if len(args) > 1 and not args[1].isdigit() else None
rest = [a for a in args[1:] if a.isdigit()]
s0, s1 = (int(rest[0]), int(rest[1])) if len(rest) >= 2 else (1, 10)
b = count(base, s0, s1)
a = count(arm, s0, s1) if arm else None
print('# c285fo 紙の台本  基線=%s  腕=%s  種 %d〜%d' % (base, arm, s0, s1))
for k, v in b.items():
    if a is None:
        print('%s\t%s' % (k, v))
    else:
        av = a[k]
        ratio = ('%.3f' % (av / v)) if isinstance(v, float) and isinstance(av, float) and v not in (0.0,) else '-'
        print('%s\t基線 %s\t腕 %s\t腕÷基線 %s' % (k, v, av, ratio))
