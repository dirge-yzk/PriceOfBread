# (1980) c284nv nsrate_s の読み手（記録・門ではない）：python -I -X utf8 nsrate.py <生> [種の起点=1] [種の数=10]
# 種ごとと和：行の数・旧＞0・新＞0・旧＞0 で新≦0・新＞旧・w0≦Eps（fallback）の行・v_B＜v̄ の行・RGO と置く前の州（eligible）の内訳。表が無い種は MISSING。
import csv, sys, os, collections

def num(v):
    try:
        x = float(v)
        return x if x == x else None
    except (TypeError, ValueError):
        return None

def main():
    if len(sys.argv) < 2:
        print('usage: nsrate.py raw [s0] [n]'); return 2
    d = sys.argv[1]
    s0 = int(sys.argv[2]) if len(sys.argv) > 2 else 1
    n = int(sys.argv[3]) if len(sys.argv) > 3 else 10
    keys = ('rows', 'oldPos', 'newPos', 'oldPosNewNot', 'newAboveOld', 'fallback', 'vBbelowBar', 'rgo', 'eligible')
    T = collections.Counter()
    print('seed\t' + '\t'.join(keys))
    for s in range(s0, s0 + n):
        p = os.path.join(d, 'nsrate_s%d.tsv' % s)
        if not os.path.exists(p):
            print('%d\tMISSING' % s); continue
        t = collections.Counter()
        with open(p, encoding='utf-8', newline='') as fh:
            for r in csv.DictReader(fh, delimiter='\t'):
                o, nw = num(r.get('oldRate')), num(r.get('newRate'))
                vb, vbar = num(r.get('vB')), num(r.get('vBar'))
                t['rows'] += 1
                if o is not None and o > 0: t['oldPos'] += 1
                if nw is not None and nw > 0: t['newPos'] += 1
                if o is not None and o > 0 and not (nw is not None and nw > 0): t['oldPosNewNot'] += 1
                if o is not None and nw is not None and nw > o: t['newAboveOld'] += 1
                if r.get('fallback') == '1': t['fallback'] += 1
                if vb is not None and vbar is not None and vb < vbar: t['vBbelowBar'] += 1
                if r.get('rgo') == '1': t['rgo'] += 1
                if r.get('eligible') == '1': t['eligible'] += 1
        T.update(t)
        print('%d\t' % s + '\t'.join(str(t[k]) for k in keys))
    print('sum\t' + '\t'.join(str(T[k]) for k in keys))
    return 0

if __name__ == '__main__':
    sys.exit(main())
