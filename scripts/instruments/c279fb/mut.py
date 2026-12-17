# (1957) c279fb 突然変異の当て方（使い捨ての木で 1 つずつ・バイトで読み書き）。使い方: python -I -X utf8 mut.py <木> <μ番号>
# μ0 は git checkout（mut_run.sh）で前の形 origin/c278fb のエンジンへ戻す。
import sys

M = {
    'm1': [('PriceOfBread.SimCore/World.cs',
            'if (p.Bankrupt || !(Discovery.Gate(r, p) > 0)) continue;   // ConstructionLeft',
            'if (p.ConstructionLeft > 0 || p.Bankrupt || !(Discovery.Gate(r, p) > 0)) continue;   // ConstructionLeft')],
    'm2': [('PriceOfBread.SimCore/SelfPlay.cs',
            'if (pr.Bankrupt) continue;   // (1957)',
            'if (pr.ConstructionLeft > 0 || pr.Bankrupt) continue;   // (1957)')],
    'm3': [('PriceOfBread.SimCore/World.cs',
            'return (int)Math.Floor(p.BuiltScale / u + 1e-9);',
            'return (int)Math.Ceiling(p.BuiltScale / u - 1e-9);')],
    'm4': [('PriceOfBread.SimCore/World.cs',
            'if (g < 0 && -g >= Math.Min(u, p.BuiltScale)) return -1;',
            'if (g < 0) return -1;')],
    'm5': [('PriceOfBread.SimCore/World.cs',
            'p.StateTarget = FloorUnits(p, Coef, Regions[regionIndex].SlotsPlaced); return false; }',
            'p.StateTarget = (int)Math.Ceiling(p.BuiltScale / FactoryEquipment.UnitSeats(p, Coef, Regions[regionIndex].SlotsPlaced) - 1e-9); return false; }')],
    'm6': [('PriceOfBread.SimCore/World.cs',
            'Math.Max(p.StateTarget, Math.Max(1, FloorUnits(p, Coef, r.SlotsPlaced)));',
            'Math.Max(p.StateTarget, FloorUnits(p, Coef, r.SlotsPlaced));')],
    # 追記 3（後半）：m7＝領土の移りを切り捨てへ戻す（TR3 で赤の予言）・m8＝工事中の上げの est を月の枠に足さない（単体の試験なし＝緑の予言・名指した穴）
    'm7': [('PriceOfBread.SimCore/Territory.cs',
            'World.CeilUnits(pr, from.Coef, r.SlotsPlaced)',
            'World.FloorUnits(pr, from.Coef, r.SlotsPlaced)')],
    'm8': [('PriceOfBread.SimCore/SelfPlay.cs',
            'if (inBuild) { monthlyBuild += est > 0 ? est : 0; continue; }',
            'if (inBuild) { continue; }')],
}

tree, m = sys.argv[1], sys.argv[2]
for rel, old, new in M[m]:
    p = tree + '/' + rel
    b = open(p, 'rb').read()
    o, n = old.encode('utf-8'), new.encode('utf-8')
    c = b.count(o)
    if c != 1:
        raise SystemExit(f'{m}: {rel} の一致が {c} 件')
    open(p, 'wb').write(b.replace(o, n))
print(m, 'applied')
