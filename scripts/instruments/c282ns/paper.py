# (1971) c282ns 紙の台本（記録の読み・門ではない）：器の外（RGO・採掘・置く前の州）の国営の完成と国営の着工の形を、基線と腕の生から並べる。
# 使い方: python -I -X utf8 paper.py <基線の生> <腕の生> [種の起点=1] [種の数=10]
# 読む物: aib_s<種>.tsv の nonSeatDoneRgo・nonSeatDonePre・startedCount・startedGoods・stateProdCount・stateProdBuildingCount、capvan_s<種>.tsv の stateNewN。
# 出す物: 種ごとの器の外の完成（基線・腕）・10 種の和と腕÷基線・着工の財の上位 12（基線・腕）・stateNewN の和・工事中の割合（Σ工事中÷Σ国営の作り手）。
import csv, sys, os, collections

def num(v):
    try:
        x = float(v)
        return x if x == x else 0.0
    except (TypeError, ValueError):
        return 0.0

def rows(p):
    if not os.path.exists(p):
        return None
    with open(p, encoding='utf-8', newline='') as fh:
        return list(csv.DictReader(fh, delimiter='\t'))

def read(d, s):
    a = rows(os.path.join(d, 'aib_s%d.tsv' % s))
    if a is None:
        return None
    t = collections.Counter(); goods = collections.Counter()
    for r in a:
        for k in ('nonSeatDoneRgo', 'nonSeatDonePre', 'startedCount', 'stateProdCount', 'stateProdBuildingCount'):
            t[k] += num(r.get(k))
        for it in (r.get('startedGoods') or '').split(';'):
            if ':' in it:
                g, n = it.rsplit(':', 1); goods[g] += num(n)
    c = rows(os.path.join(d, 'capvan_s%d.tsv' % s)) or []
    for r in c:
        t['stateNewN'] += num(r.get('stateNewN'))
    return t, goods

def main():
    if len(sys.argv) < 3:
        print(__doc__ or 'usage: paper.py base arm [s0] [n]'); return 2
    base, arm = sys.argv[1], sys.argv[2]
    s0 = int(sys.argv[3]) if len(sys.argv) > 3 else 1
    n = int(sys.argv[4]) if len(sys.argv) > 4 else 10
    T = {'base': collections.Counter(), 'arm': collections.Counter()}
    G = {'base': collections.Counter(), 'arm': collections.Counter()}
    print('seed\tbase_nonSeat\tarm_nonSeat\tbase_started\tarm_started')
    for s in range(s0, s0 + n):
        rb, ra = read(base, s), read(arm, s)
        if rb is None or ra is None:
            print('%d\tMISSING' % s); continue
        for tag, (t, g) in (('base', rb), ('arm', ra)):
            T[tag].update(t); G[tag].update(g)
        print('%d\t%d\t%d\t%d\t%d' % (s, rb[0]['nonSeatDoneRgo'] + rb[0]['nonSeatDonePre'], ra[0]['nonSeatDoneRgo'] + ra[0]['nonSeatDonePre'], rb[0]['startedCount'], ra[0]['startedCount']))
    for k in ('nonSeatDoneRgo', 'nonSeatDonePre', 'startedCount', 'stateNewN'):
        b, a = T['base'][k], T['arm'][k]
        print('sum\t%s\tbase=%d\tarm=%d\tarm/base=%s' % (k, b, a, ('%.3f' % (a / b)) if b else 'NA'))
    for tag in ('base', 'arm'):
        pc, bc = T[tag]['stateProdCount'], T[tag]['stateProdBuildingCount']
        print('buildingShare\t%s\t%s' % (tag, ('%.3f' % (bc / pc)) if pc else 'NA'))
        print('topStarted\t%s\t%s' % (tag, ';'.join('%s:%d' % (g, c) for g, c in G[tag].most_common(12))))
    return 0

if __name__ == '__main__':
    sys.exit(main())
