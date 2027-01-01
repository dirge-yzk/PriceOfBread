namespace PriceOfBread.SimCore;

public static class Colonial
{
    /// <summary>船の燃料選び（<see cref="ChooseFuelGood"/>）だけが読む：首都の原油の産出が、船の要る原油のこの割合を越える時だけ石炭から原油へ替える。軍の燃料は読まない（(2449) 車両と機体の割合で買う）。</summary>
    internal const double OilViableProductionFrac = 0.25;

    /// <summary>AI が国の無い土地を取る前の損得（<see cref="Diplomacy.LandGainOf"/>）だけが読む、植民地 1 か所の補給の船の負担の見込み（蒸気の割り引きの前）＝海路の距離÷1 万 km×住民（植民地 1 単位の人口で割る）×ColonyShipOccupyPerDist。popK＝1,000 人。
    /// 実際の船は塞がらず、誰も払わない（本国と植民地の荷は、清算がもう海の荷として船を使わせている）。遠くを治める費用の代わりに判断だけが読む例外〔例外 ⑨ 台帳番号待ち〕＝支配度の作り直しで消す。</summary>
    internal static double ShipBurdenOf(World w, Coefficients c, string place, double popK)
    {
        bool suezOpen = w.Diplomacy?.ChokeOpenFor(Diplomacy.SuezId, w.SelfPower) ?? false;
        bool panamaOpen = w.Diplomacy?.ChokeOpenFor(Diplomacy.PanamaId, w.SelfPower) ?? false;
        double unitPopK = w.Diplomacy is { } dip && dip.ColonyUnitPop > 1e-9 ? dip.ColonyUnitPop : 1.0;
        var (lat, lon) = Places.Coord(place);
        double km = (Math.Abs(lat) < 1e-9 && Math.Abs(lon) < 1e-9) ? 0 : Geo.SeaDistanceKm(w.Latitude, w.Longitude, lat, lon, suezOpen, panamaOpen);
        return c.ColonyShipOccupyPerDist * (km / Diplomacy.DistanceNormKm * Math.Max(0, popK / unitPopK));
    }

    internal static bool AbsenteeRgo(Region r, Producer s)
        => r.Tier == RegionTier.Colonial && s.IsRgo && ExportCrop(s.GoodId) && Array.IndexOf(r.Resources, s.GoodId) >= 0;

    internal static bool ExportCrop(int goodId)
        => goodId >= 0 && goodId < Catalog.Goods.Length && !(Catalog.Goods[goodId].Tier == GoodTier.Staple || Catalog.Goods[goodId].GrainChain);

    internal static Pop? AbsenteeOwner(World w, Region r)
    {
        var cap = w.Region;
        if (ReferenceEquals(cap, r) || cap.InvestorPopIndex < 0 || cap.InvestorPopIndex >= cap.Pops.Count) return null;
        return cap.Pops[cap.InvestorPopIndex] is { } inv && EmptyPopEstate.Lives(inv) ? inv : null;   // (2288) 首都の投資家に人が居なければ不在地主は居ない
    }

    internal static void RemitAbsenteeRent(World w, Region r, double[] net)
    {
        var owner = AbsenteeOwner(w, r);
        bool ins = Instruments.On; if (ins && owner is not null) Instruments.AbsRentMonth(w, r);   // (2010) c289ar absrent_s：月数（持ち主が無い州は数えない・計器だけ・世界は変えない）
        for (int k = 0; k < r.Pops.Count && k < net.Length; k++)
        {
            double a = net[k]; net[k] = 0;
            if (owner is null) continue;
            var local = r.Pops[k]; bool gone = !EmptyPopEstate.Lives(local);
            if (gone) { owner.LandRentPerMonth += local.LandRentPerMonth; local.LandRentPerMonth = default; }   // (2288) 空の口座に残る地代の記録は不在地主の産地の分だけ（PassIncome）＝正味が赤字の月も持ち主へ
            if (!(Math.Abs(a) > 0)) continue;
            var (payer, payee) = a > 0 ? (local, owner) : (owner, local);
            double moved = World.Transfer((w, [payer]), (w, [payee], [1.0]), Math.Abs(a), income: true);
            payer.EarnedPerMonth -= new MoneyPerMonth(moved); if (ins) Instruments.AbsRentMoved(w, r, a > 0 ? moved : -moved);   // (2010) 実際に移った額
            if (a > 0 && !gone)
            {
                var land = new MoneyPerMonth(moved); if (land > local.LandRentPerMonth) land = local.LandRentPerMonth > default(MoneyPerMonth) ? local.LandRentPerMonth : default;
                local.LandRentPerMonth -= land; owner.LandRentPerMonth += land;
            }
        }
    }

    internal static (int GoodId, double Want) ChooseFuelGood(Region r, Coefficients c, double coalWant)
    {
        const int oilG = Catalog.CrudeOilId, coalG = Catalog.CoalId;
        double oilNeed = c.ColonyFuelOilEnergyRatio > 1e-9 ? coalWant / c.ColonyFuelOilEnergyRatio : 0;
        bool oilViable = c.ColonyFuelOilEnergyRatio > 1e-9 && oilG < r.Markets.Length
                      && r.Markets[oilG].LastProduced > OilViableProductionFrac * oilNeed;
        if (oilViable && coalG < r.Markets.Length
            && Math.Max(r.Markets[oilG].Price, 1e-9) / c.ColonyFuelOilEnergyRatio < Math.Max(r.Markets[coalG].Price, 1e-9))
            return (oilG, oilNeed);
        return (coalG, coalWant);
    }

    internal static double BuyUpkeepGood(World w, Region r, int goodId, double want, TreasuryCat cat)
    {
        if (!(want > 1e-9) || goodId >= r.Markets.Length) return 0;
        want *= EconomyStep.StatePriceAfford(r, w.Coef, goodId);
        if (!(want > 1e-9)) return 0;
        want *= w.FiscalFundingRatio.Value;
        if (!(want > 1e-9)) return 0;
        return InternationalMarket.Procure(w, r, goodId, want, null, cat);
    }
}
