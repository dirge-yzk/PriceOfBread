# (1672) c200pl 突然変異：使い捨ての木 <tree> に 1 つの突然変異 <name> を当てる（バイトで読み書き・当たる所が 1 か所でなければ止める）。
# 使い方：python -I -X utf8 mut_pl.py <tree> <name>     name＝old・mu1・mu2・mu3・mu4・mu5
#   old＝2bf1afb28 の形（W2〜W4 を全て外す）・mu1＝W3 を外す・mu2＝W1 を 1.0・mu3＝W3 を 1.0・mu4＝W2 を外す・mu5＝W4 を外す
# 結果の表：python -I -X utf8 mut_pl.py --table <trx のフォルダ> <name,...>
import sys, os, glob, re

SIM = 'PriceOfBread.SimCore/Simulation.cs'; TER = 'PriceOfBread.SimCore/Territory.cs'; MNS = 'PriceOfBread.SimCore/MultiNationSim.cs'
W2 = (SIM, 'World.UpdatePriceLevel(World.Coef); foreach (var r in World.Regions) r.PriceLevel = World.PriceLevel;', 'World.UpdatePriceLevel(World.Coef);')
W3 = (TER, 'r.Discovered = to.Discovered; r.PriceLevel = to.PriceLevel;', 'r.Discovered = to.Discovered;')
W3c = (TER, 'r.PriceLevel = to.PriceLevel;', 'r.PriceLevel = 1.0;')
W4 = (MNS, 'foreach (var rr in regs) { rr.Discovered = nw.Discovered; rr.PriceLevel = nw.PriceLevel; }', 'foreach (var rr in regs) { rr.Discovered = nw.Discovered; }')
W1c = (SIM, 'r.PriceLevel = World.PriceLevel;   // (1668)', 'r.PriceLevel = 1.0;   // (1668)')
MUTS = {'old': [W2, W3, W4], 'mu1': [W3], 'mu2': [W1c], 'mu3': [W3c], 'mu4': [W2], 'mu5': [W4]}

def apply(tree, name):
    for f, a, b in MUTS[name]:
        p = os.path.join(tree, f); s = open(p, 'rb').read()
        n = s.count(a.encode('utf-8'))
        if n != 1: sys.exit(f'{name}: {f} に当たる所が {n} か所')
        open(p, 'wb').write(s.replace(a.encode('utf-8'), b.encode('utf-8')))
        print(f'{name}: {f} を書き換えた')

def table(d, names):
    tests = ['T1', 'T2', 'T3', 'T4', 'T5', 'T6']
    print('mutant\t' + '\t'.join(tests) + '\tred')
    for nm in names:
        fs = glob.glob(os.path.join(d, f'{nm}.trx'))
        if not fs: print(f'{nm}\t(trx なし)'); continue
        x = open(fs[0], 'rb').read().decode('utf-8-sig')
        res = {}
        for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', x):
            t = re.search(r'\.(T\d)_', m.group(1)); res[t.group(1) if t else m.group(1)] = m.group(2)
        row = ['赤' if res.get(t) == 'Failed' else ('緑' if res.get(t) == 'Passed' else '?') for t in tests]
        print(nm + '\t' + '\t'.join(row) + '\t' + ','.join(t for t, r in zip(tests, row) if r == '赤'))

if __name__ == '__main__':
    if sys.argv[1] == '--table': table(sys.argv[2], sys.argv[3].split(','))
    else: apply(sys.argv[1], sys.argv[2])
