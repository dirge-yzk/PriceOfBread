# (1852) 合流（波252）の記録の台本：腕 Z の宣言 --known-extra spend_s:slotId（c252mp）の違いが全て〈基準の slotId−1〉か（89 以上の財と、財の数を足した余りの席）を数える（反証役 v の低・記録だけ・門にしない）。
# 呼び方：python -I -X utf8 slotid_check.py <基準の生 ins> <腕の生 ins> [種の数=10]
import sys, os
base, arm = sys.argv[1], sys.argv[2]
n = int(sys.argv[3]) if len(sys.argv) > 3 else 10
tot = diff = minus1 = other = lowslot = 0
for s in range(1, n + 1):
    pb, pa = os.path.join(base, f'spend_s{s}.tsv'), os.path.join(arm, f'spend_s{s}.tsv')
    if not (os.path.exists(pb) and os.path.exists(pa)):
        print(f's{s} 表なし'); continue
    lb = open(pb, 'rb').read().split(b'\n'); la = open(pa, 'rb').read().split(b'\n')
    h = lb[0].rstrip(b'\r').split(b'\t'); k = h.index(b'slotId')
    if len(lb) != len(la):
        print(f's{s} 行数が違う {len(lb)} {len(la)}'); other += 1; continue
    for x, y in zip(lb[1:], la[1:]):
        if x == y: tot += 1; continue
        tot += 1; diff += 1
        fx, fy = x.rstrip(b'\r').split(b'\t'), y.rstrip(b'\r').split(b'\t')
        if len(fx) != len(fy) or any(a != b for i, (a, b) in enumerate(zip(fx, fy)) if i != k):
            other += 1; continue
        sx, sy = int(fx[k]), int(fy[k])
        if sy == sx - 1 and sx >= 89: minus1 += 1
        elif sy == sx - 1: lowslot += 1
        else: other += 1
print(f'行 {tot}・違う行 {diff}・slotId が基準−1（基準 89 以上）{minus1}・基準−1（基準 88 以下）{lowslot}・他の違い {other}')
sys.exit(0 if other == 0 and lowslot == 0 else 1)
