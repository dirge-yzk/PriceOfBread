namespace PriceOfBread.SimCore;

// (1932) c272sh nation_s の右端（shipSteamShare の後ろ）の 3 列。読むだけ・乱数なし・エンジンの関数を呼ばない・値を書かない。
// 国ごとの船腹÷買い足しの散らばりの根が、軍艦の材料（帆船）の混ざりかを読む。事前登録 measurements/m1932_20261216_prereg_sh.txt。
public static partial class Instruments
{
    internal const string NationShHeaderText = "warshipSailingInputQty\tshipGoodsSoldQty\tshipGoodsDemandQty";

    /// <summary>軍艦の作り手の産出×軍艦の製法の帆船の係数・船の財の LastSold の和・LastDemand の和（国の全州）。</summary>
    internal static string[] NationShCols(World w)
    {
        double coef = 0;
        foreach (var inp in Catalog.Goods[Catalog.WarshipId].Inputs) if (inp.GoodId == Catalog.SailingShipId) coef += inp.QtyPerOutput;
        double warOut = 0, sold = 0, demand = 0;
        var ship = w.Coef.ShipGoodIds;
        foreach (var r in w.Regions)
        {
            foreach (var p in r.Producers) if (p.GoodId == Catalog.WarshipId) warOut += p.Output;
            foreach (int gi in ship)
                if (gi >= 0 && gi < r.Markets.Length) { sold += r.Markets[gi].LastSold; demand += r.Markets[gi].LastDemand; }
        }
        return [F(warOut * coef), F(sold), F(demand)];
    }
}
