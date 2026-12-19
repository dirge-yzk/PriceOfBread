# (2100) c313ds 紙の台本（記録だけ・(2086) c309ds の写し・中身は替えていない）：国の船の容量の和（trnation_s の shipCapacityEnd・年の終わり）を基線と腕で種ごとに比べる。
#   呼び方：python -I -X utf8 ship_ratio.py <基線の生> <腕の生> [--year 1850] [--seeds 1-10]（S11 は --seeds 11-20）
#   出力：種ごとの和・比（腕÷基線）・0.99〜1.01 の外かの印・塵の桁の国（0＜容量＜1e-3）の数。
#   (2086) この比は止める線から記録へ下ろした（作者 11-16 ①＝門は止める線・史実の桁・単体の機構の試験に絞る）。〈外〉の印は採否に使わない。
import sys, os
args = sys.argv[1:]
base, arm = args[0], args[1]
year = 1850; seeds = list(range(1, 11))
if '--year' in args: year = int(args[args.index('--year') + 1])
if '--seeds' in args:
    a, b = args[args.index('--seeds') + 1].split('-'); seeds = list(range(int(a), int(b) + 1))

def read(d, s):
    p = os.path.join(d, f'trnation_s{s}.tsv')
    if not os.path.exists(p): return None
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t')
        iy, ic = h.index('year'), h.index('shipCapacityEnd')
        tot, dust, n = 0.0, 0, 0
        for line in f:
            c = line.rstrip('\n').split('\t')
            if int(c[iy]) != year: continue
            v = float(c[ic]); n += 1
            if v == v: tot += v
            if 0 < v < 1e-3: dust += 1
    return tot, dust, n

out = 0
for s in seeds:
    rb, ra = read(base, s), read(arm, s)
    if rb is None or ra is None: print(f's{s} 欠け'); continue
    r = ra[0] / rb[0] if rb[0] > 0 else float('nan')
    flag = '' if 0.99 <= r <= 1.01 else ' 外'
    if flag: out += 1
    print(f's{s} {year} 基線 {rb[0]:.6g}（国 {rb[2]}・塵 {rb[1]}） 腕 {ra[0]:.6g}（国 {ra[2]}・塵 {ra[1]}） 比 {r:.6f}{flag}')
print(f'0.99〜1.01 の外の種 {out}')
