# (1969) 合流の記録の台本：器の外（RGO・採掘・置く前の州）の国営の完成を aib_s の nonSeatDoneRgo・nonSeatDonePre から数える（c281ss の反証役 v の中＝paper.py がこの 2 列を読まない）。
# 使い方: python -I -X utf8 nonseat.py <基線の生> <腕の生> [種の起点=1] [種の数=10]
# 出すもの: 種ごとの和（基線・腕）・10 種の和と腕÷基線・10 年ごとの和（基線・腕）。startedCount も並べる（分母の確かめ）。
import csv, sys, os, collections

COLS = ('nonSeatDoneRgo', 'nonSeatDonePre', 'startedCount')

def num(v):
    try:
        x = float(v)
        return x if x == x else 0.0
    except (TypeError, ValueError):
        return 0.0

def read(d, s):
    p = os.path.join(d, 'aib_s%d.tsv' % s)
    if not os.path.exists(p):
        return None
    tot = collections.Counter(); dec = collections.defaultdict(collections.Counter)
    with open(p, encoding='utf-8', newline='') as fh:
        for r in csv.DictReader(fh, delimiter='\t'):
            y = int(num(r.get('year')))
            for c in COLS:
                v = num(r.get(c)); tot[c] += v; dec[y // 10 * 10][c] += v
    return tot, dec

def main():
    base, arm = sys.argv[1], sys.argv[2]
    sb = int(sys.argv[3]) if len(sys.argv) > 3 else 1
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    T = {'base': collections.Counter(), 'arm': collections.Counter()}
    D = {'base': collections.defaultdict(collections.Counter), 'arm': collections.defaultdict(collections.Counter)}
    print('seed\t' + '\t'.join('base_' + c for c in COLS) + '\t' + '\t'.join('arm_' + c for c in COLS))
    for s in range(sb, sb + n):
        rb, ra = read(base, s), read(arm, s)
        if rb is None or ra is None:
            print('%d\t欠け base=%s arm=%s' % (s, rb is not None, ra is not None)); continue
        for k, r in (('base', rb), ('arm', ra)):
            T[k].update(r[0])
            for y, c in r[1].items(): D[k][y].update(c)
        print('%d\t' % s + '\t'.join('%.0f' % rb[0][c] for c in COLS) + '\t' + '\t'.join('%.0f' % ra[0][c] for c in COLS))
    for c in COLS:
        b, a = T['base'][c], T['arm'][c]
        print('sum\t%s\tbase=%.0f\tarm=%.0f\tarm/base=%s' % (c, b, a, ('%.3f' % (a / b)) if b else 'NA'))
    nb = T['base']['nonSeatDoneRgo'] + T['base']['nonSeatDonePre']; na = T['arm']['nonSeatDoneRgo'] + T['arm']['nonSeatDonePre']
    print('sum\tnonSeatDone(Rgo+Pre)\tbase=%.0f\tarm=%.0f\tarm/base=%s' % (nb, na, ('%.3f' % (na / nb)) if nb else 'NA'))
    print('decade\tbase_nonSeat\tarm_nonSeat\tbase_started\tarm_started')
    for y in sorted(set(D['base']) | set(D['arm'])):
        b, a = D['base'][y], D['arm'][y]
        print('%d\t%.0f\t%.0f\t%.0f\t%.0f' % (y, b['nonSeatDoneRgo'] + b['nonSeatDonePre'], a['nonSeatDoneRgo'] + a['nonSeatDonePre'], b['startedCount'], a['startedCount']))

main()
