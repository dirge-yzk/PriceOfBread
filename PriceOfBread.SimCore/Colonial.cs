namespace PriceOfBread.SimCore;

public static class Colonial
{
    internal const double OilViableProductionFrac = 0.25;

    public static void Step(World w, Coefficients c)
    {
        int colonies = w.SelfPower?.Colonies ?? 0;
        var r = w.Region;
        if (colonies <= 0) { w.LastColonialUpkeepPerMonth = new MoneyPerMonth(0); w.ColonialShipBurden = 0; return; }

        bool suezOpen = w.Diplomacy?.ChokeOpenFor(Diplomacy.SuezId, w.SelfPower) ?? false;
        bool panamaOpen = w.Diplomacy?.ChokeOpenFor(Diplomacy.PanamaId, w.SelfPower) ?? false;
        double shipBurden = 0;
        double colUnitPop = w.Diplomacy is { } dipM && dipM.ColonyUnitPop > 1e-9 ? dipM.ColonyUnitPop : 1.0;
        void AccumUpkeep(double clat, double clon, double popWeight)
        {
            double km = (Math.Abs(clat) < 1e-9 && Math.Abs(clon) < 1e-9) ? 0 : Geo.SeaDistanceKm(w.Latitude, w.Longitude, clat, clon, suezOpen, panamaOpen);
            double massDist = km / Diplomacy.DistanceNormKm * Math.Max(0, popWeight);
            shipBurden += c.ColonyShipOccupyPerDist * massDist;
        }
        foreach (var cr in w.Regions)
        {
            if (cr.Tier != RegionTier.Colonial) continue;
            var ccr = Places.Coord(cr.Name);
            double pw = cr.SumPopulation() / colUnitPop;
            AccumUpkeep(ccr.Lat, ccr.Lon, pw);
        }
        double steam = w.ShipSteamShare.Value;
        double steamMult = c.ShipTier2CapMult * Discovery.GoodGate(r, c.ShipTier2GoodId);
        if (steamMult > 1.0) shipBurden *= (1.0 - steam) + steam / steamMult;
        w.ColonialShipBurden = shipBurden;
        w.LastColonialUpkeepPerMonth = new MoneyPerMonth(0);
        double coalWant = c.ShipFuelRate * steam * OccupiedShipCapacity(w);
        var (fuelG, fuelWant) = ChooseFuelGood(r, c, coalWant);
        BuyUpkeepGood(w, r, fuelG, fuelWant);
    }

    internal static double OccupiedShipCapacity(World w)
    {
        double b = w.ColonialShipBurden;
        return b > 0 ? w.ShipCapacity * b / (1.0 + b) : 0.0;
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

    internal static double BuyUpkeepGood(World w, Region r, int goodId, double want, TreasuryCat cat = TreasuryCat.ColonialUpkeep)
    {
        if (!(want > 1e-9) || goodId >= r.Markets.Length) return 0;
        want *= EconomyStep.StatePriceAfford(r, w.Coef, goodId);
        if (!(want > 1e-9)) return 0;
        if (cat == TreasuryCat.ColonialUpkeep) w.LastColonialUpkeepPerMonth += new MoneyPerMonth(want * Math.Max(r.Markets[goodId].Price, 1e-9));
        want *= w.FiscalFundingRatio.Value;
        if (!(want > 1e-9)) return 0;
        return InternationalMarket.Procure(w, r, goodId, want, null, cat);
    }
}
