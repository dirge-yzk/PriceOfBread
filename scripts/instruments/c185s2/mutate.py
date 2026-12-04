# (1569) s2 の突然変異（(1610) c185s2 が写して muF を足した）（使い捨ての木で）：python -I -X utf8 mutate.py <木の根> <名>  ＝ファイルをバイトで書き換える（BOM と CR を保つ）。戻すのは git checkout。
import sys
root, name = sys.argv[1], sys.argv[2]
CAT, SIM, GJ = 'PriceOfBread.SimCore/Catalog.cs', 'PriceOfBread.SimCore/Simulation.cs', 'PriceOfBread.SimCore/goods.json'
GEN = 'new Input(Catalog.LaborId, Catalog.LaborPerOutputOf(d.Id))'
HOOK = '    private static void ToWeaponStrength(Producer p, double k)'
def edit(path, old, new, count=1):
    p = root + '/' + path; b = open(p, 'rb').read(); o, n = old.encode(), new.encode()
    k = b.count(o); assert (k == count if count else k >= 1), (path, old, k)
    open(p, 'wb').write(b.replace(o, n))
def gj_flour(v):  # goods.json の小麦粉の行の麦の量
    p = root + '/' + GJ; b = open(p, 'rb').read(); i = b.index('"name": "小麦粉"'.encode()); j = b.index(b'"qtyPerOutput": 1.3', i)
    open(p, 'wb').write(b[:j] + ('"qtyPerOutput": ' + v).encode() + b[j + len(b'"qtyPerOutput": 1.3'):])
M = {
    'mu0': lambda: (edit(CAT, 'FlourId => 0.05, BreadId => 0.25, _ => 0.5', 'FlourId => 0.5, BreadId => 0.5, _ => 0.5'), edit(CAT, 'RiceId => 0.88', 'RiceId => 0.4'), edit(CAT, 'I(WheatId,1.3)', 'I(WheatId,1.0)'), gj_flour('1')),
    'mu1': lambda: edit(CAT, 'BreadId => 0.25', 'BreadId => 0.5'),
    'muF': lambda: edit(CAT, 'FlourId => 0.05', 'FlourId => 0.5'),   # (1610) c185s2 粉ひきだけ 0.5 へ
    'mu2': lambda: (edit(CAT, 'I(WheatId,1.3)', 'I(WheatId,1.0)'), gj_flour('1')),
    'mu2p': lambda: edit(CAT, 'I(WheatId,1.3)', 'I(WheatId,1.0)'),
    'mu7': lambda: edit(CAT, 'RiceId => 0.88', 'RiceId => 0.4'),
    'mu4': lambda: edit(SIM, GEN, 'new Input(Catalog.LaborId, d.Id == Catalog.BreadId ? 0.5 : Catalog.LaborPerOutputOf(d.Id))', 0),
    'mu4p': lambda: edit(SIM, GEN, 'new Input(Catalog.LaborId, d.Id == Catalog.BreadId ? 0.1 : Catalog.LaborPerOutputOf(d.Id))', 0),
    'mu5': lambda: edit(SIM, HOOK, '    internal const double LaborPerOutput = 0.5;\n' + HOOK),
    'mu6': lambda: edit(SIM, HOOK, '    private static readonly Input[] MuLit = [new Input(Catalog.LaborId, 0.5)];\n' + HOOK),
}
M[name]()
print('applied', name)
