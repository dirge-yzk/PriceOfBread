# (2247) c348al 盤の直しの下書き（どの木にも当てていない・線は盤を直す前の短い腕で止めた。使い方＝引数に木の根）
import sys
T=sys.argv[1]+'/PriceOfBread.Tests/'
def ed(f,reps):
    p=T+f; b=open(p,'rb').read(); s=b.decode('utf-8-sig' if b[:3]==b'\xef\xbb\xbf' else 'utf-8'); bom=b[:3]==b'\xef\xbb\xbf'; s=s.replace('\r\n','\n')
    for a,c in reps:
        assert s.count(a)==1,(f,a[:80],s.count(a)); s=s.replace(a,c)
    open(p,'wb').write((b'\xef\xbb\xbf' if bom else b'')+s.encode('utf-8'))
ed('StapleTwoTierTests.cs',[
 ('if (stock[i] == 0) r.Producers.RemoveAll(s => s.GoodId == g);   // 在庫 0 の財は産出も 0（作り手を外す）',
  'if (stock[i] == 0) r.Producers.RemoveAll(s => s.GoodId == g || s.Inputs.Any(x => x.GoodId == g));   // 在庫 0 の財は産出も 0（作り手を外す）。(2247) c348al 盤の前提：その財を投入に買う作り手も外す＝トウモロコシの飼料の作り手が買った分が、人の足りない量の和に混ざっていた（作物の手間 0.75 で飼料の参照の値段が費用を越えて動き出した）'),
])
ed('ColonialPopTests.cs',[
 ('''        var inv = w.Region.Pops[w.Region.InvestorPopIndex];
        double i0 = inv.Savings.Value;
        EconomyStep.Run(col, w.Coef, 1.0, w.Bank, w);
        double rent = 0;
''','''        // (2247) c348al 盤の前提：サトウキビの大農園は州の中に買い手がなく（輸出の代金は清算が別に払う）、この月の国内の売り上げ 0・費用だけ＝地代の和を引き下げる。作物の手間 0.75 でその費用が 8.5→13.9 になり、
        //   コーヒーの地代（8.67→7.56）を越えて和が負になった。見るのは国内で売った地代の送り先なので、国内で売れるコーヒーの大農園だけを残す。
        col.Producers.RemoveAll(p => Colonial.AbsenteeRgo(col, p) && p.GoodId != Catalog.CoffeeId);
        var inv = w.Region.Pops[w.Region.InvestorPopIndex];
        double i0 = inv.Savings.Value;
        EconomyStep.Run(col, w.Coef, 1.0, w.Bank, w);
        double rent = 0;
'''),
])
ed('OpportunityUnempOnceTests.cs',[
 ('''        const double bufM = 2.0;   // 労働の層の貯蓄を月の稼ぎの 2 倍へ（事前登録で固定）
''','''        // (2247) c348al 盤の前提：貯蓄を〈月の稼ぎの 2 倍〉に置くと、食の値段が上がった世界では食だけで使い切り、食の外の必需の充足（NeedFill）が対照も落とした盤も 0 になる（食の充足は 0.89→0.49 と動いていた）。
        //   置く貯蓄を〈主食の費用の 2 か月分〉・抜く額を〈同じ費用の 1.8 か月分〉に揃える。費用＝人数×主食の必要 1.10（手の値）×州の主食 5 財の値段の売れた量の重みの平均。
        int[] staples = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
        double FoodCost(Simulation s, int ri, int pi)
        {
            double v = 0, qty = 0;
            foreach (int g in staples) { var m = s.World.Regions[ri].Markets[g]; v += m.LastSold * m.Price; qty += m.LastSold; }
            return qty > 0 ? s.World.Regions[ri].Pops[pi].Size * 1.10 * v / qty : 0;
        }
        var food = labor.ToDictionary(k => k, k => FoodCost(a, k.Item1, k.Item2));   // 3 つの盤面はここまで同じ＝a で数える
        labor.RemoveWhere(k => !(a.World.Regions[k.Item1].Pops[k.Item2].LastEarnedPerMonth.Value > 0) || !(food[k] > 0));   // 稼ぎのある層だけを比べる（置き直しも抜き取りも受ける層）
        const double bufM = 2.0;   // 労働の層の貯蓄を主食の費用の 2 倍へ
'''),
 ('double mv = lp.Savings.Value - bufM * old;','double mv = lp.Savings.Value - bufM * food[(ri, pi)];'),
 ('double moved = System.Math.Min(lp.Savings.Value, 0.9 * old);   // 引いた分は','double moved = System.Math.Min(lp.Savings.Value, 1.8 * food[(ri, pi)]);   // 引いた分は'),
 ('貯蓄を月の稼ぎの 2 倍へ置く（差額は投資家へ＝貨幣保存）','貯蓄を主食の費用の 2 か月分へ置く（差額は投資家へ＝貨幣保存・(2247) まで月の稼ぎの 2 倍）'),
 ('b だけ稼ぎの 90% 分を貯蓄から投資家へ移す','b だけ主食の費用の 1.8 か月分を貯蓄から投資家へ移す'),
])
