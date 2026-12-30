using PriceOfBread.SimCore;

namespace PriceOfBread.Tests;

/// <summary>海の荷の時間を手の数に置く盤の道具（本体の道からは呼ばない）。船の時間は km と港の待ちで決まる（<see cref="SeaHaulTests"/> が既定の係数で見る）ので、
/// 距離を見ない試験は、ここで〈重さ 1 が片端で 1 か月・どの道でも同じ〉に置く＝潜在量・船腹・律速率を、重さの数のまま手で書ける。</summary>
internal static class SeaBoard
{
    /// <summary>重さの盤：速さは無限（km が効かない）・帆船の港 2 か月＝両端で 1 ずつ・汽船 1 隻は帆船 2.5 隻分・石炭も乗組もなし・1 隻の積む重さ 30。港の設備は待ちを減らすので、盤の側で 0 に置く。</summary>
    internal static void Weight(Coefficients c)
    {
        c.ShipSailKmPerMonth = c.ShipSteamKmPerMonth = double.PositiveInfinity;
        c.ShipSailPortMonths = 2.0; c.ShipSteamPortMonths = 0.8; c.ShipSteamCoalPerMonth = 0; c.ShipLoadPerUnit = 30.0; c.ShipCrewPerLoad = 0;
    }

    /// <summary>清算が読む係数と、国ごとの係数の両方を重さの盤にする。</summary>
    internal static void Weight(MultiNationSim sim) { Weight(sim.Coef); foreach (var n in sim.Nations) Weight(n.World.Coef); }

    /// <summary>港の設備の得がいつも費用を大きく超える盤（港の月を長く置く）＝足りない分を 1 度に全部建てたい。払いはお金で決まる。製材は使わない（製材の代金と品切れは PortGateTests が見る）。</summary>
    internal static void PortsPay(params Coefficients[] cs) { foreach (var c in cs) { c.ShipSailPortMonths = c.ShipSteamPortMonths = 1e9; c.PortLumberPerUnit = 0; } }

    /// <summary>石炭の費用も見る重さの盤：帆船は上と同じ。汽船は港で待たず（港 0）、時間の全部を海の上で過ごす（速さ 1 km/月）＝荷は <see cref="Pot"/> で置く。汽船 1 隻は帆船 2.5 隻分・月の石炭 0.12。</summary>
    internal static void WeightCoal(Coefficients c) { Weight(c); c.ShipSteamKmPerMonth = 1.0; c.ShipSteamPortMonths = 0; c.ShipSteamCoalPerMonth = 0.12; }

    /// <summary>州の海の荷を置く：潜在量 p（帆船の時間 p）と、汽船の時間 0.4p になる海の運び。</summary>
    internal static void Pot(Region r, double p) { r.LastTradePotential = p; r.LastSeaHaul = 0.4 * p; r.PortCapacity = 0; }

    /// <summary>商船だけが市場に来る月：国の商船の注文を立て（Transport.PlanShips）、注文の立った州の市場は在庫だけから分け（届いた比＝min(1, 在庫÷注文)・作り 0・ほかの買い手なし。yards＝注文の立った州の造船所の〈能力×前の月の材料の届き〉を先に在庫へ足す）、需要と品切れを 1 度記し、輸送の段（Transport.Step）を 1 回。</summary>
    internal static Transport.ShipOrders? Month(World w, Coefficients c, bool yards = false)
    {
        var o = Transport.PlanShips(w, c, w.ShipCapacity);
        foreach (var row in o?.Rows ?? [])
            for (int k = 0; k < row.Q.Length; k++)
            {
                double q = row.Q[k]; if (!(q > 0)) continue;
                var m = row.R.Markets[c.ShipGoodIds[k]]; if (yards) foreach (var p in row.R.Producers) if (p.GoodId == c.ShipGoodIds[k]) m.Stock += p.Capacity * p.LastInputFill;
                m.LastRation = new Share(System.Math.Min(1.0, m.Stock / q)); m.LastDemand += q; m.LastShortage = System.Math.Max(0, q - m.Stock);
            }
        Transport.Step(w, c, o); return o;
    }

    /// <summary>試験が自分で足す、国の海の荷が取る帆船の時間（既定の係数の式：運び÷速さ＋(潜在量−設備)×港の月÷2。Transport の関数を呼ばない）。</summary>
    internal static double SailTime(World w)
    {
        double s = 0; var c = w.Coef;
        foreach (var r in w.Regions)
            s += System.Math.Max(0, r.LastSeaHaul) / c.ShipSailKmPerMonth + System.Math.Max(0, System.Math.Max(0, r.LastTradePotential) - System.Math.Max(0, r.PortCapacity)) * c.ShipSailPortMonths / 2;
        return s;
    }
}
