# (1445) 問い2 の表：型 K の州×種ごとに、門ごとの状態を 1870〜1950 で数える。
#  首都か（capcol の capitalRegion＝Credit.Step の借り手は首都〔Regions[0]〕の投資家だけ）・国の資本家の人数（class_s・1900 年）・
#  資本家の所得が負の年（class_s の 1870〜1949 の標本 9 年）・与信の返せる額の上限が 0 の年（nation_s の creditRepayableCapMean＝0）・
#  呼びの時点の貯蓄が負の年（trrail の natInvestorSavingsSumPhiLow＜0）÷呼びのある年・0 以下の呼びの割合。
# 引数：<raw> <out> <種の始め> <種の終わり>。出力：<out>/q6_ktable.tsv・標準出力
import sys, csv, collections
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
cap = {}
for s in range(s0, s1 + 1):
    with open(f"{raw}/capcol_s{s}.tsv", encoding='utf-8') as f:
        h = next(f).rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            c = ln.split('\t'); y = int(c[ix['year']])
            if 1870 <= y <= 1950: cap.setdefault((s, c[ix['nation']]), collections.Counter())[c[ix['capitalRegion']]] += 1
cls = collections.defaultdict(dict)
with open(f"{out}/q1_cls.tsv", encoding='utf-8') as f:
    next(f)
    for ln in f:
        c = ln.rstrip('\n').split('\t'); cls[(int(c[0]), c[1])][int(c[2])] = [float(x) for x in c[3:]]
T = collections.defaultdict(lambda: [0, 0, 0, 0.0, 0.0, ''])
with open(f"{out}/q2_trrail.tsv", encoding='utf-8') as f:
    for r in csv.DictReader(f, delimiter='\t'):
        a = T[(int(r['seed']), r['region'])]; a[5] = r['nation']; nc = float(r['natCallsPhiLow'])
        if nc > 0: a[0] += 1; a[1] += float(r['savSum']) < 0
        a[3] += nc; a[4] += float(r['zeroCalls']); a[2] += 1
Y = [1870, 1880, 1890, 1900, 1910, 1920, 1930, 1940, 1949]
with open(f"{out}/q6_ktable.tsv", 'w', encoding='utf-8', newline='') as fo:
    fo.write("seed\tregion\tnation\tcapitalShareOfQuarters\tcapK1900\tearnNegYears\trepayCap0Years\tsampledYears\tnegSavYears\tcallYears\tzeroCallShare\n")
    for (s, rg), a in sorted(T.items()):
        n = a[5]; cc = cap.get((s, n), collections.Counter()); tot = sum(cc.values())
        d = cls.get((s, n), {}); ys = [y for y in Y if y in d]
        en = sum(d[y][3] < 0 for y in ys); rc = sum(d[y][8] <= 0 for y in ys)
        fo.write(f"{s}\t{rg}\t{n}\t{cc[rg]/tot if tot else 0:.2f}\t{d.get(1900, [float('nan')])[0]:.3g}\t{en}\t{rc}\t{len(ys)}\t{a[1]}\t{a[0]}\t{a[4]/a[3] if a[3] else 0:.3f}\n")
print(open(f"{out}/q6_ktable.tsv", encoding='utf-8').read())
