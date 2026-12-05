#!/usr/bin/env python3
# (1530) c171vd probe の k の分布の要約。呼び方：python probe_k.py <probe の出力（cap_s<種>.tsv）> <種の起点> <種の数>
import csv, os, sys
sys.stdout.reconfigure(encoding='utf-8', newline='\n')
d, s0, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
print('# (1530) c171vd probe（使い捨て・D:/PoB_work/c171vd_work/probe・旗 0 の木 bf82e04e3 の SimCore・種 %d〜%d・668 四半期・日ごとに捕捉を見た）の k の分布' % (s0, s0 + n - 1))
print('# k_des＝捕捉の月の州の鉱物の DesiredOutput（>0）の和÷その月の産出の和・k_cap＝能力 Capacity（>0）の和÷産出の和（1 回目の形）')
R = []
for s in range(s0, s0 + n):
    with open(os.path.join(d, 'cap_s%d.tsv' % s), encoding='utf-8', newline='') as h: R += list(csv.DictReader(h, delimiter='\t'))
op = [r for r in R if r['q'] == '0']; la = [r for r in R if r['q'] != '0']
for nm, S in (('open(q=0)', op), ('later', la)):
    for key in ('sumDes', 'sumCap'):
        k = sorted(float(r[key]) / float(r['firstOut']) for r in S); m = len(k)
        if not m: print('%s\t%s\tn=0' % (nm, key)); continue
        w = sum(float(r[key]) for r in S) / sum(float(r['firstOut']) for r in S)
        print('%s\t%s\tn=%d\tp10=%.4g\tp25=%.4g\tmed=%.4g\tp75=%.4g\tp90=%.4g\tmin=%.4g\tmax=%.4g\tsumRatio=%.4g\tin[0.9,1.1]=%d\tin[0.5,2]=%d' % (
            nm, key, m, k[m // 10], k[m // 4], k[m // 2], k[3 * m // 4], k[9 * m // 10], k[0], k[-1], w, sum(0.9 <= x <= 1.1 for x in k), sum(0.5 <= x <= 2 for x in k)))
print('# 後から開く州の k_des の上位 10（種・四半期・年・州・k_des・k_cap）')
for r in sorted(la, key=lambda r: -float(r['sumDes']) / float(r['firstOut']))[:10]:
    f = float(r['firstOut']); print('LTOP\t%s\t%s\t%s\t%s\tk_des=%.4g\tk_cap=%.4g' % (r['seed'], r['q'], r['year'], r['region'], float(r['sumDes']) / f, float(r['sumCap']) / f))
print('ZERO\tlater=%d\topen=%d\t（産出だけ正・目標 0＝新の式で捕捉が次の月へ回る州）' % (sum(1 for r in la if not float(r['sumDes']) > 0), sum(1 for r in op if not float(r['sumDes']) > 0)))
