using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1817) c243cw 2 の 57：置く前の州でも資本家の値打ち W に席を数える（PlaceSlots と同じ読み口で取り分を席に直す）機構の番人。
/// 盤面は試験の中で置く（頭数・取り分・国営の席・持ち主・倒産）。旧の式（2787901a3 の PlaceSlots の本文と CapitalistSeatWorth の置き済みの式）は試験に写す。
/// 事前登録 measurements/m1817_20261212/prereg_cw.txt の G1〜G4（G5 は MeritRiseRatioTests.G6）。</summary>
public class CapitalistSeatWorthPlaceTests
{
    private static Scenario Fr(ulong s) => new()
    {
        Seed = s, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
        FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
        EducationLaw = EducationLaw.Religious,
    };

    private static bool Open(Region r, Producer p) => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0 && !p.Bankrupt;

    /// <summary>手で置いた盤面：資本家の持つ 4 つの工場＝頭数あり（国営の比 1/3）・眠り（国営の比 2/7）・頭数あり（BuiltScale＞Scale）・倒産。他の Eligible は 0。</summary>
    private static (World W, Region R, List<Producer> Ps) HandBoard(ulong seed)
    {
        var sim = new Simulation(Fr(seed), new NullAgent());
        var w = sim.World;
        var r = w.Regions.First(x => x.InvestorPopIndex >= 0 && x.Producers.Count(p => Open(x, p)) >= 4);
        var ps = r.Producers.Where(p => Open(r, p)).Take(4).ToList();
        foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.BuiltScale = 0; p.HeadsLastMonth = 0; }
        int inv = r.InvestorPopIndex;
        ps[0].HeadsLastMonth = 10; ps[0].Scale = 0.3; ps[0].BuiltScale = 0.1; ps[0].OwnerPopIndex = inv;
        ps[1].HeadsLastMonth = 0; ps[1].Scale = 0.7; ps[1].BuiltScale = 0.2; ps[1].OwnerPopIndex = inv;
        ps[2].HeadsLastMonth = 4; ps[2].Scale = 0.2; ps[2].BuiltScale = 0.5; ps[2].OwnerPopIndex = inv;
        ps[3].HeadsLastMonth = 6; ps[3].Scale = 0.4; ps[3].BuiltScale = 0; ps[3].OwnerPopIndex = inv; ps[3].Bankrupt = true;
        Assert.False(r.SlotsPlaced);
        return (w, r, ps);
    }

    /// <summary>自然の盤面：助走と同じく置きを止めて（WarmupFrozen）1 四半期回した世界＝頭数が立ち、どの州も置く前。</summary>
    private static World NaturalBoard(ulong seed)
    {
        var sim = new Simulation(Fr(seed), new NullAgent());
        sim.World.WarmupFrozen = true;
        sim.Run(1);
        return sim.World;
    }

    private static long Bits(double x) => BitConverter.DoubleToInt64Bits(x);

    /// <summary>旧の式（2787901a3）の置き済みの州の値打ち：持ち主が資本家・Eligible・Scale−min(BuiltScale, Scale) の正の和×(B×(1＋w))×束の費用。</summary>
    private static double OldPlacedWorth(Region r, Coefficients c)
    {
        double seats = 0;
        foreach (var p in r.Producers)
        {
            if (p.OwnerPopIndex != r.InvestorPopIndex || !r.SlotsPlaced || !(c.FactorySlots > 0) || !(c.RecipeEquipment > 0) || !FactoryEquipment.Eligible(p)) continue;
            double s = p.Scale - Math.Min(p.BuiltScale, p.Scale);
            if (s > 0) seats += s;
        }
        return seats > 0 ? seats * (FactoryEquipment.SlotBundleCount(c) * (1.0 + c.ConstructionLaborWageFrac)) * EconomyStep.BundleCost(r, c) : 0.0;
    }

    private static double HeadSeatsHand(Producer s) => s.HeadsLastMonth * s.Productivity * FactoryEquipment.RawLabor(s) / Simulation.SlotLaborPerHead;

    /// <summary>旧の PlaceSlots の本文（2787901a3 の写し）。</summary>
    private static void OldPlace(Region r, Coefficients c)
    {
        if (r.SlotsPlaced || !(c.FactorySlots > 0) || !(c.RecipeEquipment > 0)) return;
        double sumSeat = 0, sumShare = 0;
        foreach (var s in r.Producers)
        {
            if (!FactoryEquipment.Eligible(s) || s.Bankrupt || !(s.HeadsLastMonth > 0) || !(Discovery.Gate(r, s) > 0)) continue;
            double ns = HeadSeatsHand(s);
            if (!(ns >= 0)) continue;
            sumSeat += ns; sumShare += s.Scale;
        }
        if (!(sumSeat > 0)) return;
        double k = sumShare > 1e-12 ? sumSeat / sumShare : 0.0;
        foreach (var s in r.Producers)
        {
            if (!FactoryEquipment.Eligible(s)) continue;
            double ns = s.Bankrupt || !(Discovery.Gate(r, s) > 0) ? 0.0 : s.HeadsLastMonth > 0 ? HeadSeatsHand(s) : s.Scale * k;
            if (!(ns >= 0)) continue;
            int units0 = World.StateUnits(s, c, false);
            double ratio = s.BuiltScale > 1e-9 ? Math.Min(1.0, s.BuiltScale / Math.Max(s.Scale, 1e-9)) : 0.0;
            s.Scale = ns;
            if (s.BuiltScale > 1e-9) s.BuiltScale = ratio * ns;
            s.StateTarget = Math.Max(0, s.StateTarget - units0 + World.StateUnits(s, c, true));
        }
        r.SlotsPlaced = true;
    }

    /// <summary>G1：置く前の州の W は、PlaceSlots の直後の W とビットで同じ（段差なし）。手の盤面は値が正（対照）。自然の盤面は全ての州で同じ・値が正の州が 1 つ以上。
    /// μ1（置く前を 0）・μ2（k を掛けない）・μ4（国営の比を引かない）で赤。</summary>
    [Fact]
    public void G1_置きの直前と直後で資本家の席の値打ちが同じ()
    {
        var (w, r, _) = HandBoard(4401);
        double before = Meritocracy.CapitalistSeatWorth(r, w.Coef);
        Assert.True(before > 0, $"前提：置く前の州の席の値打ちが正（{before:R}）");
        FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.True(r.SlotsPlaced);
        double after = Meritocracy.CapitalistSeatWorth(r, w.Coef);
        Assert.True(Bits(before) == Bits(after), $"手の盤面：直前 {before:R} ≠ 直後 {after:R}");

        var nw = NaturalBoard(4402);
        int pos = 0, n = 0;
        foreach (var rr in nw.Regions)
        {
            if (rr.SlotsPlaced || rr.InvestorPopIndex < 0) continue;
            double b = Meritocracy.CapitalistSeatWorth(rr, nw.Coef);
            FactoryEquipment.PlaceSlots(rr, nw.Coef);
            double a = Meritocracy.CapitalistSeatWorth(rr, nw.Coef);
            Assert.True(Bits(b) == Bits(a), $"{rr.Name}：直前 {b:R} ≠ 直後 {a:R}（置き {rr.SlotsPlaced}）");
            n++; if (b > 0) pos++;
        }
        Assert.True(n > 0 && pos > 0, $"対照：置く前の州 {n}・値が正の州 {pos}");
    }

    /// <summary>G2：置き済みの州の値は旧の式とビットで同じ（手の盤面と自然の盤面の全ての置き済みの州）。</summary>
    [Fact]
    public void G2_置き済みの州は旧の式とビットで同じ()
    {
        var (w, r, _) = HandBoard(4403);
        FactoryEquipment.PlaceSlots(r, w.Coef);
        double old = OldPlacedWorth(r, w.Coef);
        Assert.True(old > 0 && Bits(old) == Bits(Meritocracy.CapitalistSeatWorth(r, w.Coef)), $"手の盤面：旧 {old:R}");
        var nw = NaturalBoard(4404);
        int n = 0;
        foreach (var rr in nw.Regions)
        {
            if (rr.InvestorPopIndex < 0) continue;
            FactoryEquipment.PlaceSlots(rr, nw.Coef);
            if (!rr.SlotsPlaced) continue;
            double o = OldPlacedWorth(rr, nw.Coef);
            Assert.True(Bits(o) == Bits(Meritocracy.CapitalistSeatWorth(rr, nw.Coef)), $"{rr.Name}：旧 {o:R}");
            if (o > 0) n++;
        }
        Assert.True(n > 0, "対照：値が正の置き済みの州が無い");
    }

    /// <summary>G3：PlaceSlots の結果（全ての作り手の Scale・BuiltScale・StateTarget と SlotsPlaced）は、同じ種の別の盤面に旧の本文を掛けた結果とビットで同じ。μ3（倒産と門 0 を 0 にしない）で赤。</summary>
    [Fact]
    public void G3_置きの結果は旧の本文とビットで同じ()
    {
        var (wa, ra, _) = HandBoard(4405);
        var (wb, rb, _) = HandBoard(4405);
        FactoryEquipment.PlaceSlots(ra, wa.Coef);
        OldPlace(rb, wb.Coef);
        Same(ra, rb);
        var na = NaturalBoard(4406);
        var nb = NaturalBoard(4406);
        int placed = 0;
        for (int i = 0; i < na.Regions.Count; i++)
        {
            FactoryEquipment.PlaceSlots(na.Regions[i], na.Coef);
            OldPlace(nb.Regions[i], nb.Coef);
            Same(na.Regions[i], nb.Regions[i]);
            if (na.Regions[i].SlotsPlaced) placed++;
        }
        Assert.True(placed > 0, "対照：自然の盤面で置かれた州が無い");
    }

    private static void Same(Region a, Region b)
    {
        Assert.Equal(b.SlotsPlaced, a.SlotsPlaced);
        Assert.Equal(b.Producers.Count, a.Producers.Count);
        for (int j = 0; j < a.Producers.Count; j++)
        {
            Producer x = a.Producers[j], y = b.Producers[j];
            Assert.True(Bits(x.Scale) == Bits(y.Scale) && Bits(x.BuiltScale) == Bits(y.BuiltScale) && x.StateTarget == y.StateTarget,
                $"{a.Name}#{j}：新 {x.Scale:R}/{x.BuiltScale:R}/{x.StateTarget} ≠ 旧 {y.Scale:R}/{y.BuiltScale:R}/{y.StateTarget}");
        }
    }

    /// <summary>G4：式の端＝頭数 0（置かれない州）の席の部分は 0・BuiltScale＞Scale は民間の席 0・資本家 0 人と持ち金 0 で昇る流れは有限。</summary>
    [Fact]
    public void G4_式の端は有限()
    {
        var (w, r, ps) = HandBoard(4407);
        foreach (var p in ps) p.HeadsLastMonth = 0;
        Assert.Equal(0.0, Meritocracy.CapitalistSeatWorth(r, w.Coef));
        FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.False(r.SlotsPlaced);   // 頭数の立った工場が無い州は置かない＝置いた後も席は無い（極限）

        var (w2, r2, ps2) = HandBoard(4408);
        foreach (var p in ps2) p.BuiltScale = p.Scale + 1.0;   // 国営の席が取り分を超える＝民間の席 0
        double v = Meritocracy.CapitalistSeatWorth(r2, w2.Coef);
        Assert.True(double.IsFinite(v) && v == 0.0, $"BuiltScale＞Scale：{v:R}");

        var (w3, r3, _) = HandBoard(4409);
        var cap = r3.Pops[r3.InvestorPopIndex];
        cap.SetSavings(0);
        double worth = cap.Savings.Value + Meritocracy.CapitalistSeatWorth(r3, w3.Coef);
        double f0 = Meritocracy.RiseFlow(0.01, 50, 3, 0, worth);
        Assert.True(double.IsFinite(worth) && worth > 0 && double.IsFinite(f0) && f0 > 0 && f0 < 0.01 * 50, $"資本家 0 人・持ち金 0：W {worth:R}・流れ {f0:R}");
    }
}
