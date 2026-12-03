# (1598) c182fs 突然変異を 1 本当てる（バイトで読み書き＝改行と BOM を保つ）。呼び方：mut_apply.py <木> <m0〜m6>
import sys, os
T, M = sys.argv[1], sys.argv[2]

def edit(rel, old, new):
    p = os.path.join(T, rel)
    b = open(p, 'rb').read()
    o, n = old.encode('utf-8'), new.encode('utf-8')
    if b.count(o) != 1:
        sys.exit('当たらない %s %s %d' % (M, rel, b.count(o)))
    open(p, 'wb').write(b.replace(o, n))

FE = 'PriceOfBread.SimCore/FactoryEquipment.cs'
ES = 'PriceOfBread.SimCore/EconomyStep.cs'
CO = 'PriceOfBread.SimCore/Coefficients.p04_trade.cs'
TS = 'PriceOfBread.Tests/FactorySlotTests.cs'
if M == 'm0':
    pass
elif M == 'm1':   # 減価の関数と呼びを戻す
    edit(FE, '    internal static void Dismantle(', '''    internal static void DepreciateSlots(Region r, double dep)
    {
        foreach (var s in r.Producers)
        {
            if (!Eligible(s)) continue;
            double pr = s.Scale - s.BuiltScale;
            if (pr > 0) s.Scale = s.BuiltScale + pr * (1.0 - dep);
        }
    }

    internal static void Dismantle(''')
    edit(ES, '            // (1598) c182fs 旗 FactorySlots の席は減価しない', '            if (slotsOn) FactoryEquipment.DepreciateSlots(region, dep); //')
elif M == 'm2':   # 頭数 0 の 0 の代入を外す（Scale を残す）
    edit(FE, '            double ratio = s.BuiltScale > 1e-9 ? Math.Min(', '            if (!(s.HeadsLastMonth > 0)) continue;\n            double ratio = s.BuiltScale > 1e-9 ? Math.Min(')
elif M == 'm3':   # 置き済みを Eligible の数で決める（全て頭数 0 でも置き済み＝指示文の形・追記 1）
    edit(FE, '        if (!anyHeads) return;\n', '        if (!anyHeads && !r.Producers.Any(Eligible)) return;\n')
elif M == 'm4':   # :824 の工場の prodW＝0 を外す
    edit(ES, '            if (slotsOn && FactoryEquipment.Eligible(s)) { prodW[pi] = 0; continue; }', '            //')
elif M == 'm5':   # 既定を 0 へ戻す
    edit(CO, '    public double FactorySlots = 1;', '    public double FactorySlots = 0;')
elif M == 'm6':   # (β) の盤面だけ旗 0（何もしない実装）
    edit(TS, '        var w = Make(39, 1).World;', '        var w = Make(39, 0).World;')
else:
    sys.exit('知らない変異 ' + M)
