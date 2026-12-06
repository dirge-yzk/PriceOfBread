# (1675) 合流：反証役 pl の v2 の低〈国の数（分離と建国）と破綻の頻度を基線と並べて記録〉を数える（記録・採否に使わない）。
# 使い方：python -I -X utf8 natcount.py <基準の生> <腕の生> <種の起点> <種の数>
#   nation_s<種>.tsv から、種ごとに 国の数（nationUid の異なる数＝開幕の国＋建国・分離）・国家の債務不履行の累計の和（sovereignDefaultCumulativeCount の国ごとの最大の和）を数える。
import sys

def count(d, sd):
    L = open(f'{d}/nation_s{sd}.tsv', 'rb').read().decode('utf-8').splitlines()
    h = L[0].split('\t'); ix = {n: i for i, n in enumerate(h)}
    uids = set(); dmax = {}
    for l in L[1:]:
        if not l: continue
        a = l.split('\t'); u = a[ix['nationUid']]; uids.add(u)
        try: v = float(a[ix['sovereignDefaultCumulativeCount']])
        except ValueError: v = 0.0
        if v > dmax.get(u, 0.0): dmax[u] = v
    return len(uids), sum(dmax.values())

base, arm, sb, n = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
print('seed\tnations_base\tnations_arm\tdefaults_base\tdefaults_arm')
tb = [0, 0, 0.0, 0.0]
for sd in range(sb, sb + n):
    nb, db = count(base, sd); na, da = count(arm, sd)
    tb[0] += nb; tb[1] += na; tb[2] += db; tb[3] += da
    print(f'{sd}\t{nb}\t{na}\t{db:g}\t{da:g}')
print(f'SUM\t{tb[0]}\t{tb[1]}\t{tb[2]:g}\t{tb[3]:g}')
