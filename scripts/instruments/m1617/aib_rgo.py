# (1617) 合流の記録の読み手（反証役 v2 の高〈AI の +1 棟が工場の器の外の財へ寄る〉）：aib_s の startedGoods を種ごとに足し、
# 工場の器の外の財（goods.json の inputs が空＝RGO・役務）の割合と、硫黄・蒸気機関・機械の件数を基線と腕で並べる（読むだけ・判定ではない）。
#   python -I -X utf8 aib_rgo.py base=<基線の ins> arm=<腕の ins> <種の起点> <種の終わり> [goods.json]
import sys, os, json, statistics
args = dict(a.split('=', 1) for a in sys.argv[1:] if '=' in a)
pos = [a for a in sys.argv[1:] if '=' not in a]
s0, s1 = int(pos[0]), int(pos[1])
gj = pos[2] if len(pos) > 2 else os.path.join(os.path.dirname(__file__), '..', '..', '..', 'PriceOfBread.SimCore', 'goods.json')
goods = json.load(open(gj, encoding='utf-8-sig'))
factory = {g['name'] for g in goods if g['inputs'] and g['tier'] != 'Service'}

def read(ins, seed):
    p = os.path.join(ins, f'aib_s{seed}.tsv')
    if not os.path.exists(p): return None
    tot = fac = 0; per = {}
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ig = h.index('startedGoods')
        for line in f:
            c = line.rstrip('\r\n').split('\t')
            if len(c) <= ig or not c[ig]: continue
            for kv in c[ig].split(';'):
                if ':' not in kv: continue
                g, n = kv.rsplit(':', 1); n = int(float(n))
                tot += n; per[g] = per.get(g, 0) + n
                if g in factory: fac += n
    return tot, fac, per

print('seed\tside\tstarted\tnonEligibleShare\t硫黄\t蒸気機関\t機械\ttop3')
sh = {'base': [], 'arm': []}
for s in range(s0, s1 + 1):
    for side in ('base', 'arm'):
        r = read(args[side], s)
        if r is None: print(f'{s}\t{side}\t-'); continue
        tot, fac, per = r
        x = (tot - fac) / tot if tot else float('nan'); sh[side].append(x)
        top = ','.join(f'{g}:{n}' for g, n in sorted(per.items(), key=lambda t: -t[1])[:3])
        print(f'{s}\t{side}\t{tot}\t{x:.3f}\t{per.get("硫黄",0)}\t{per.get("蒸気機関",0)}\t{per.get("機械",0)}\t{top}')
for side in ('base', 'arm'):
    v = sh[side]
    if v: print(f'median {side} nonEligibleShare {statistics.median(v):.3f} min {min(v):.3f} max {max(v):.3f} n {len(v)}')
