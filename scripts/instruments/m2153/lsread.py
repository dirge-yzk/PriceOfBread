# (2153) 合流の記録（採否に使わない）：腕 Z の計器つきの種 6〜10 の landsale_s から、国ごとに
#   新しい列 emptyLandClaimPopMonths（人数 1e-12 以下で土地の請求の元が正の層×月）と rp1NationMonths（rp が全て 1 の月）を並べる。
#   ls の反証役 v 中の材料＝rp1 が 0 の四半期のうち空の層が居た四半期の数を数える。使い方：python -I -X utf8 lsread.py <landsale_s のファイル...>
import sys, collections
agg = collections.defaultdict(lambda: [0, 0.0, 0.0, 0, 0, 0])  # 行・空の和・rp1 の和・空>0 の行・rp1=0 の行・rp1=0 かつ空>0 の行
for p in sys.argv[1:]:
    with open(p, 'rb') as f:
        lines = f.read().decode('utf-8').splitlines()
    h = lines[0].split('\t'); ie = h.index('emptyLandClaimPopMonths'); ir = h.index('rp1NationMonths'); ino = h.index('nation')
    for ln in lines[1:]:
        c = ln.split('\t')
        if len(c) <= ie or c[ie] == '': continue
        e = float(c[ie]); r = float(c[ir] or 0); a = agg[c[ino]]
        a[0] += 1; a[1] += e; a[2] += r; a[3] += e > 0; a[4] += r == 0; a[5] += (r == 0 and e > 0)
print('nation\trows\temptySum\trp1Sum\trowsEmptyPos\trowsRp1Zero\trowsRp1ZeroAndEmptyPos')
for n, a in sorted(agg.items()):
    print(f'{n}\t{a[0]}\t{a[1]:.0f}\t{a[2]:.0f}\t{a[3]}\t{a[4]}\t{a[5]}')
t = [sum(a[i] for a in agg.values()) for i in range(6)]
print(f'ALL\t{t[0]}\t{t[1]:.0f}\t{t[2]:.0f}\t{t[3]}\t{t[4]}\t{t[5]}')
