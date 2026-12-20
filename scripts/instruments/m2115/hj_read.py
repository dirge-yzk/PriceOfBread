# (2115) 合流の読み手：c317hj（(2114) 空洞化の根）の狙いの量と空洞化の振り分けを、基線と腕を同じ台本で読む（記録・採否は止める線と単体の門）。
#   python -I -X utf8 hj_read.py <基線の生> <腕の生> <種の起点> <種の数>
#   (A) 農民（className=農民・classId 1）の職探しの出 jobSearchOutK÷sizeK×1000（1820 年以後・国ごとの和・四半期あたり千人あたり）
#   (B) 押し込みの行き先 forcedDestFarmerK・forcedDestWorkerK（全ての国と級の和）と農民の割合
#   (C) urxrt_s の route ごとの urbanInK・urbanOutK の和（PopDecision・Meritocracy ほか）
#   (D) 工場労働者の大きさ（sizeK・国ごと・1820・1860・1913 年の最初の四半期・種の中央値）
import csv, sys, collections, statistics, os
csv.field_size_limit(1 << 30)
base, arm, s0, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
NAT = ['スペイン', 'ロシア', 'イギリス', 'フランス', 'プロイセン', '清']
YRS = [1820, 1860, 1913]

def read(d):
    js = collections.defaultdict(float); sz = collections.defaultdict(float)
    fd = [0.0, 0.0]; ur = collections.defaultdict(lambda: [0.0, 0.0])
    wk = collections.defaultdict(list); seen = 0
    for s in range(s0, s0 + n):
        p = os.path.join(d, 'clsflow_s%d.tsv' % s)
        if not os.path.exists(p):
            continue
        seen += 1
        first = {}
        with open(p, encoding='utf-8', newline='') as f:
            for r in csv.DictReader(f, delimiter='\t'):
                y = int(r['year']); nat = r['nation']; cn = r['className']
                fd[0] += float(r['forcedDestFarmerK'] or 0); fd[1] += float(r['forcedDestWorkerK'] or 0)
                if cn == '農民' and y >= 1820:
                    js[nat] += float(r['jobSearchOutK'] or 0); sz[nat] += float(r['sizeK'] or 0)
                if cn == '工場労働者' and y in YRS and nat in NAT:
                    k = (nat, y)
                    if k not in first:
                        first[k] = float(r['sizeK'] or 0)
        for k, v in first.items():
            wk[k].append(v)
        p = os.path.join(d, 'urxrt_s%d.tsv' % s)
        if os.path.exists(p):
            with open(p, encoding='utf-8', newline='') as f:
                for r in csv.DictReader(f, delimiter='\t'):
                    a = ur[r['route']]; a[0] += float(r['urbanInK'] or 0); a[1] += float(r['urbanOutK'] or 0)
    return js, sz, fd, ur, wk, seen

B = read(base); A = read(arm)
print('種 %d〜%d・基線の種 %d・腕の種 %d' % (s0, s0 + n - 1, B[5], A[5]))
print('(A) 農民の職探しの出（千人あたり四半期あたり・1820 年以後）')
print('国\t基線\t腕\t腕÷基線')
tb = sum(B[0].values()) * 1000 / max(sum(B[1].values()), 1e-12); ta = sum(A[0].values()) * 1000 / max(sum(A[1].values()), 1e-12)
for nat in NAT + ['（世界）']:
    if nat == '（世界）':
        b, a = tb, ta
    else:
        b = B[0][nat] * 1000 / B[1][nat] if B[1][nat] > 0 else float('nan')
        a = A[0][nat] * 1000 / A[1][nat] if A[1][nat] > 0 else float('nan')
    print('%s\t%.4f\t%.4f\t%s' % (nat, b, a, ('%.3f' % (a / b)) if b > 0 else '-'))
print('(B) 押し込みの行き先（千人・全期間の和）')
for nm, X in (('基線', B), ('腕', A)):
    t = X[2][0] + X[2][1]
    print('%s\t農民 %.1f\t工場労働者 %.1f\t農民の割合 %s' % (nm, X[2][0], X[2][1], ('%.4f' % (X[2][0] / t)) if t > 0 else '-'))
print('(C) urxrt_s（千人・全期間の和）')
print('route\t基線 in\t腕 in\t腕÷基線\t基線 out\t腕 out\t腕÷基線')
for rt in sorted(set(B[3]) | set(A[3])):
    bi, bo = B[3][rt]; ai, ao = A[3][rt]
    f = lambda x, y: ('%.3f' % (x / y)) if y > 0 else '-'
    print('%s\t%.0f\t%.0f\t%s\t%.0f\t%.0f\t%s' % (rt, bi, ai, f(ai, bi), bo, ao, f(ao, bo)))
print('(D) 工場労働者の大きさ（千人・その年の最初の四半期・種の中央値）')
print('国\t年\t基線\t腕\t腕÷基線')
for nat in NAT:
    for y in YRS:
        b = B[4].get((nat, y)); a = A[4].get((nat, y))
        if not b or not a:
            print('%s\t%d\t-\t-\t-' % (nat, y)); continue
        mb = statistics.median(b); ma = statistics.median(a)
        print('%s\t%d\t%.1f\t%.1f\t%s' % (nat, y, mb, ma, ('%.3f' % (ma / mb)) if mb > 0 else '-'))
