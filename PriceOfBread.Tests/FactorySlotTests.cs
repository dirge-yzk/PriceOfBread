using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1587) c180fv 旗 <c>FactorySlots</c>（工場の器・既定 0）の機構の番人。盤面は試験の中で置く。期待は手計算のリテラル（l＝0.5・λ0＝7・FactoryVa＝0.06・労働の参照価格＝0.5）で作る。
/// 事前登録 measurements/m1587_20261204_prereg_fv.txt の T0〜T7。突然変異 μ1〜μ5 は measurements/m1587_20261204/mutation.txt。</summary>
public class FactorySlotTests
{
    private static Scenario Fr(ulong s) => new()
    {
        Seed = s, StartYear = 1789, Kind = ScenarioKind.France, PoliticsEnabled = true, InitialPolity = Polity.Absolutist,
        FiscalEnabled = true, TaxRate = 0.10, InitialPollTax = 1.0, InitialTreasury = 1_000_000, BaseCoercion = 400,
        EducationLaw = EducationLaw.Religious,
    };

    private static Simulation Make(ulong seed, double slots, double years = 1.5)
    {
        var sim = new Simulation(Fr(seed), new NullAgent());
        sim.World.Coef.FactorySlots = slots;
        sim.World.Coef.SlotCapitalYears = years;
        return sim;
    }

    private static (Region r, List<Producer> ps) Four(World w)
    {
        foreach (var r in w.Regions)
        {
            var cand = r.Producers.Where(p => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0 && !p.Bankrupt).Take(4).ToList();
            if (cand.Count == 4)
            {
                foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.BuiltScale = 0; p.SmoothedMargin = 0; p.LastInputFill = 1.0; p.HeadsLastMonth = 0; }
                return (r, cand);
            }
        }
        throw new Xunit.Sdk.XunitException("門が開いた適格な個体が 4 つ揃う州が無い");
    }

    /// <summary>手計算の B＝κ×(月 7 ÷ 0.5 ×(0.06＋0.5×0.5)×12)÷(束の参照の費用×1.67)＝κ×52.08÷(束×1.67)。束の参照の費用は表（RefPrices）から別の道で数える。</summary>
    private static double ExpectedB(Coefficients c, double years)
    {
        double bundle = c.BuildingGoodBundle > 0
            ? c.ConsBuilding * Catalog.RefPrices[Catalog.BuildingId] + c.ConsMachine * Catalog.RefPrices[c.MachineGoodId]
            : c.ConsSteel * Catalog.RefPrices[c.SteelGoodId] + c.ConsMachine * Catalog.RefPrices[c.MachineGoodId] + c.ConsCement * Catalog.RefPrices[c.CementGoodId] + c.ConsLumber * Catalog.RefPrices[c.LumberGoodId];
        return years * (7.0 / 0.5 * 0.31 * 12.0) / (bundle * 1.67);
    }

    /// <summary>(1606) c184sb 旗 SlotWear の既定は 1（民間の席の傷みと国営の 1 棟の 1 本の式）。傷みの率は工業化度と同じ係数（0.003）。</summary>
    [Fact]
    public void 旗SlotWearは既定1()
    {
        var c = new Coefficients();
        Assert.Equal(1.0, c.SlotWear);
        Assert.Equal(0.003, c.IndDepreciation);
    }

    /// <summary>(1602) 既定 1。助走の無い世界（単独の Simulation）では置きの入口は月の頭（EconomyStep.cs:708）＝最初の月の頭は頭数が無く置かず、頭数が立った後の月の頭に置く。
    /// 1 四半期の後、置き済みの州があり、その席の和は 0 でない。旗 0 の対照は置かない。</summary>
    [Fact]
    public void 旗は既定1_助走の無い世界では頭数が立った後の月の頭に置き_席は0でない()
    {
        var c = new Coefficients();
        Assert.Equal(1.0, c.FactorySlots);
        Assert.Equal(1.5, c.SlotCapitalYears);
        var sim = new Simulation(Fr(31), new NullAgent());
        sim.Run(1);
        var placed = sim.World.Regions.Where(r => r.SlotsPlaced).ToList();
        Assert.NotEmpty(placed);
        foreach (var r in placed)
        {
            double seats = r.Producers.Where(FactoryEquipment.Eligible).Sum(p => p.Scale);
            Assert.True(seats > 0.01, $"{r.Name} 置き済みの州の席の和 {seats}（全ての工場が席 0 で置かれた？）");
        }
        var off = Make(31, 0);
        off.Run(1);
        Assert.All(off.World.Regions, r => Assert.False(r.SlotsPlaced));
    }

    [Fact]
    public void T1_置きは直に代入_素のlで割る_Scale0の工場も置く_能力は頭数の式と一致()
    {
        var w = Make(32, 1).World;
        var (r, ps) = Four(w);
        ps[0].HeadsLastMonth = 10; ps[0].Scale = 0.3; ps[0].BuiltScale = 0.1;   // (1750) c223se 電化の省人を消した＝l は名前どおり
        ps[1].HeadsLastMonth = 4; ps[1].Scale = 0;                                                    // Scale 0＝新÷旧の比が作れない
        ps[2].HeadsLastMonth = 0; ps[2].Scale = 0.7;                                                  // 頭数 0＝(1602) ④ 眠り＝取り分×州の換算 k
        double k = (10 * ps[0].Productivity * 0.5 / 7.0 + 4 * ps[1].Productivity * 0.5 / 7.0) / (0.3 + 0.0);   // 頭数から置いた席の和÷その工場の取り分の和
        Assert.False(r.SlotsPlaced);
        FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.True(r.SlotsPlaced);
        Assert.Equal(10 * ps[0].Productivity * 0.5 / 7.0, ps[0].Scale, 12);
        Assert.Equal(ps[0].Scale / 3.0, ps[0].BuiltScale, 12);                                        // 国営の比 0.1÷0.3 を保つ
        Assert.Equal(4 * ps[1].Productivity * 0.5 / 7.0, ps[1].Scale, 12);
        Assert.Equal(0.7 * k, ps[2].Scale, 10);
        // 置いた次の月の能力＝頭数×Productivity×倍率（旗 0 の式）
        Assert.Equal(10 * ps[0].Productivity * 2.0, FactoryEquipment.SlotCapacity(ps[0], 2.0), 10);
        Assert.Equal(4 * ps[1].Productivity * 1.3, FactoryEquipment.SlotCapacity(ps[1], 1.3), 10);
        // 2 回目は置かない（Scale を変えても動かない）
        ps[0].Scale = 9; FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.Equal(9.0, ps[0].Scale, 12);
    }

    [Fact]
    public void T2_席は建った束をBで割った分だけ増える_和は保たれない_利幅に比例()
    {
        var w = Make(33, 1, 2.0).World;
        var (r, ps) = Four(w);
        ps[0].Scale = 0; ps[0].SmoothedMargin = 1.0;
        ps[1].Scale = 2.0; ps[1].SmoothedMargin = 3.0;
        ps[2].Scale = 1.0; ps[2].SmoothedMargin = -2.0;   // 赤字＝重み 0
        double sumBefore = ps.Sum(p => p.Scale);
        double b = ExpectedB(w.Coef, 2.0);
        double built = 0.26, add = built / b;
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, built, null);
        Assert.Equal(add, given, 12);
        Assert.Equal(add * 0.25, ps[0].Scale, 12);
        Assert.Equal(2.0 + add * 0.75, ps[1].Scale, 12);
        Assert.Equal(1.0, ps[2].Scale, 12);
        Assert.Equal(sumBefore + add, ps.Sum(p => p.Scale), 12);   // Renormalize しない＝和が増える
    }

    [Fact]
    public void T3_頭数や人口を変えても席の能力は変わらない()
    {
        var w = Make(34, 1).World;
        var (r, ps) = Four(w);
        ps[0].Scale = 2.0;
        double c0 = FactoryEquipment.SlotCapacity(ps[0], 1.7);
        ps[0].HeadsLastMonth = 123;
        foreach (var p in r.Pops) p.Size *= 2;
        Assert.Equal(c0, FactoryEquipment.SlotCapacity(ps[0], 1.7), 12);
        Assert.Equal(2.0 * 7.0 / 0.5 * 1.7, c0, 10);
    }

    /// <summary>(1606) c184sb ① (α)（(1602) ⑤ の T4〈席は減価しない〉を ㉜ で新しい規則へ書き換えた）：B を桁違いに大きくして建設が席を足さない盤面（足すのは 1e-12 の桁）で EconomyStep.Run を 12 か月回し、
    /// 民間の席（Scale−BuiltScale）は月 0.003（設計の元の率・試験が手で置くリテラル）で 12 回傷み、BuiltScale≦Scale を保つ。旗 SlotWear 0 では民間の席が減らない＝赤。
    /// (1625) c189sw ㉜（(1606) の〈国営の席は減らない〉を新しい規則へ書き換えた）：国営の席（BuiltScale）も同じ率で 12 回傷む（国営だけの工場は席＝国営の席のまま）。</summary>
    [Fact]
    public void T4_α_建設が席を足さない盤面で12か月回すと民間と国営の席は傷みの率で減る()
    {
        var sim = FactorySlotLinkTests.Make(1, 1e12); var w = sim.World;
        Assert.Equal(0.003, w.Coef.IndDepreciation);
        var r = FactorySlotLinkTests.Board(w);
        FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.True(r.SlotsPlaced);
        var fac = r.Producers.Where(FactoryEquipment.Eligible).ToList();
        var open = fac.Where(p => p.Scale > 0).ToList();
        Assert.True(open.Count >= 4, "席を置いた工場が足りない " + open.Count);
        open[0].BuiltScale = open[0].Scale;           // 国営だけ
        open[1].BuiltScale = 0.5 * open[1].Scale;     // 国営と民間が混ざる
        var scale0 = fac.Select(p => p.Scale).ToArray();
        var built0 = fac.Select(p => p.BuiltScale).ToArray();
        double priv0 = fac.Sum(p => Math.Max(0, p.Scale - p.BuiltScale));
        Assert.True(priv0 * 0.003 > 1e-3, $"民間の席が小さすぎて傷みが見えない priv={priv0}");
        for (int m = 0; m < 12; m++) EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        double keep = Math.Pow(1.0 - 0.003, 12);
        int nPriv = 0;
        for (int k = 0; k < fac.Count; k++)
        {
            double pr0 = Math.Max(0, scale0[k] - built0[k]);
            if (pr0 > 1e-6) nPriv++;
            Assert.Equal(built0[k] * keep, fac[k].BuiltScale, 9);                 // (1625) 国営の席も 12 回傷む
            Assert.Equal(built0[k] * keep + pr0 * keep, fac[k].Scale, 6);         // 民間の席も 12 回傷む
            Assert.True(fac[k].BuiltScale <= fac[k].Scale + 1e-12, $"BuiltScale＞Scale {fac[k].BuiltScale}＞{fac[k].Scale}");
        }
        Assert.True(nPriv >= 3, "民間の席を持つ工場が足りない " + nPriv);
        Assert.Equal(open[0].BuiltScale, open[0].Scale, 9);   // 国営だけの工場の席は国営の席と同じ（どちらも傷む）
        Assert.True(open[0].BuiltScale < (1.0 - 0.03) * built0[fac.IndexOf(open[0])], "国営だけの工場の国営の席が傷んでいない");
    }

    /// <summary>(1602) ⑤ の旧の T4 の盤面を旗 SlotWear 0 で回す対照（旗 0 の道は残す＝(1606) の後も席は減価しない）。</summary>
    [Fact]
    public void T4_旗SlotWear0では建設が席を足さない盤面で12か月回しても民間と国営の席は減らない()
    {
        var sim = FactorySlotLinkTests.Make(1, 1e12); var w = sim.World;
        w.Coef.SlotWear = 0;
        var r = FactorySlotLinkTests.Board(w);
        FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.True(r.SlotsPlaced);
        var fac = r.Producers.Where(FactoryEquipment.Eligible).ToList();
        var open = fac.Where(p => p.Scale > 0).ToList();
        Assert.True(open.Count >= 4, "席を置いた工場が足りない " + open.Count);
        open[0].BuiltScale = open[0].Scale;           // 国営だけ
        open[1].BuiltScale = 0.5 * open[1].Scale;     // 国営と民間が混ざる
        double sum0 = fac.Sum(p => p.Scale);
        double priv0 = fac.Sum(p => Math.Max(0, p.Scale - p.BuiltScale));
        var built0 = fac.Select(p => p.BuiltScale).ToArray();
        Assert.True(priv0 * w.Coef.IndDepreciation > 1e-3, $"民間の席が小さすぎて減価が見えない priv={priv0}");
        for (int m = 0; m < 12; m++) EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        double sum1 = fac.Sum(p => p.Scale);
        Assert.True(sum1 >= sum0 - 1e-9 * sum0, $"席の和が減った {sum0}→{sum1}");
        Assert.True(sum1 - sum0 < 1e-6, $"建設が席を足さない盤面なのに席が増えた {sum0}→{sum1}");
        for (int k = 0; k < fac.Count; k++) Assert.Equal(built0[k], fac[k].BuiltScale, 12);
        Assert.Equal(open[0].BuiltScale, open[0].Scale, 9);   // 国営だけの工場の席は減らない
    }

    /// <summary>(1606) c184sb ③ (β)：国営の 1 棟の席（UnitSeats）＝同じ量の建った束を民間の席の増え（DistributeSlots）に渡した時の席の和。
    /// 束＝国営の建設が買う材料の束（0.6×費用÷束の参照の費用）・期待は試験が手で数える（0.6×費用÷(束×B)・B＝1.5×(7÷0.5×0.31×12)÷(束×1.67)）。
    /// 旗 SlotWear 0 の 1 棟＝費用÷(B×束×1.67)＝0.2% 大きい席の差で赤（桁 3 で見える：軽工業 384 対 384.77）。</summary>
    [Fact]
    public void T5β_国営の1棟の席は同じ建った束の民間の席の増えと同じ式()
    {
        var w = Make(36, 1).World;
        var (r, ps) = Four(w);
        r.SlotsPlaced = true;
        var p = ps[0];
        Assert.True(FactoryEquipment.SeatUnits(p, w.Coef, true), "席の棟の道に入らない");
        double bundle = w.Coef.BuildingGoodBundle > 0
            ? w.Coef.ConsBuilding * Catalog.RefPrices[Catalog.BuildingId] + w.Coef.ConsMachine * Catalog.RefPrices[w.Coef.MachineGoodId]
            : w.Coef.ConsSteel * Catalog.RefPrices[w.Coef.SteelGoodId] + w.Coef.ConsMachine * Catalog.RefPrices[w.Coef.MachineGoodId] + w.Coef.ConsCement * Catalog.RefPrices[w.Coef.CementGoodId] + w.Coef.ConsLumber * Catalog.RefPrices[w.Coef.LumberGoodId];
        double bundles = 0.6 * Catalog.FactorySpec(p.GoodId).Cost / bundle;
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, bundles, null);
        double unit = FactoryEquipment.UnitSeats(p, w.Coef, true);
        double hand = bundles / ExpectedB(w.Coef, 1.5);
        Assert.True(unit > 100, "1 棟の席が小さすぎる " + unit);
        Assert.Equal(hand, given, 6);
        Assert.Equal(hand, unit, 6);
    }

    [Fact]
    public void T5_Scale0の工場にも利幅が正なら配られる()
    {
        var w = Make(36, 1).World;
        var (r, ps) = Four(w);
        ps[3].Scale = 0; ps[3].SmoothedMargin = 2.0;
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, 0.1, null);
        Assert.True(given > 0);
        Assert.Equal(given, ps[3].Scale, 12);
        Assert.Equal(0.0, ps[0].Scale, 12);
    }

    [Fact]
    public void T6_投入の届かない工場には配られない_重みが全て0なら等分()
    {
        var w = Make(37, 1).World;
        var (r, ps) = Four(w);
        ps[0].SmoothedMargin = 1.0; ps[0].LastInputFill = 0.0;
        ps[1].SmoothedMargin = 1.0; ps[1].LastInputFill = 1.0;
        double given = FactoryEquipment.DistributeSlots(r, w.Coef, 0.1, null);
        Assert.Equal(0.0, ps[0].Scale, 12);
        Assert.Equal(given, ps[1].Scale, 12);
        // 投入の充足が部分的なら重みは 利幅×充足（0.25 : 1 → 0.2 : 0.8）
        var w4 = Make(37, 1).World;
        var (r4, hs) = Four(w4);
        hs[0].SmoothedMargin = 1.0; hs[0].LastInputFill = 0.25;
        hs[1].SmoothedMargin = 1.0; hs[1].LastInputFill = 1.0;
        double g4 = FactoryEquipment.DistributeSlots(r4, w4.Coef, 0.1, null);
        Assert.Equal(0.2 * g4, hs[0].Scale, 12);
        Assert.Equal(0.8 * g4, hs[1].Scale, 12);
        // 重みの和が 0（全員が利幅 0）なら候補に等分
        var w2 = Make(37, 1).World;
        var (r2, qs) = Four(w2);
        int cand = r2.Producers.Count(p => FactoryEquipment.Eligible(p) && Discovery.Gate(r2, p) > 0 && !p.Bankrupt);
        double g2 = FactoryEquipment.DistributeSlots(r2, w2.Coef, 0.1, null);
        Assert.True(g2 > 0 && cand >= 4);
        Assert.Equal(g2 / cand, qs[0].Scale, 12);
        Assert.Equal(g2 / cand, qs[3].Scale, 12);
        // NaN の利幅は 0 側へ倒す
        var w3 = Make(37, 1).World;
        var (r3, zs) = Four(w3);
        zs[0].SmoothedMargin = double.NaN; zs[1].SmoothedMargin = 1.0;
        FactoryEquipment.DistributeSlots(r3, w3.Coef, 0.1, null);
        Assert.False(double.IsNaN(zs[0].Scale)); Assert.False(double.IsNaN(zs[1].Scale));
        Assert.Equal(0.0, zs[0].Scale, 12);
    }

    /// <summary>(1602) ④ (β)：置きの 0 は倒産か門の閉じた工場だけ。眠っている工場（門が開き倒産でなく頭数 0）は取り分×州の換算 k（頭数から置いた席の和÷その工場の取り分の和＝試験が盤面から手で数える）。
    /// 頭数の立った工場が無い州は置かない（取り分は残る）。旗 0 では置かない（何もしない実装＝赤）。</summary>
    [Fact]
    public void T9_倒産と門の閉じた工場は置きで0_眠りの工場は取り分から席を得る_頭数の無い州は置かない()
    {
        var w = Make(39, 1).World;
        Region? rr = null; List<Producer>? open = null; Producer? closed = null;
        foreach (var x in w.Regions)
        {
            var o = x.Producers.Where(p => FactoryEquipment.Eligible(p) && Discovery.Gate(x, p) > 0 && !p.Bankrupt).Take(4).ToList();
            var c = x.Producers.FirstOrDefault(p => FactoryEquipment.Eligible(p) && !(Discovery.Gate(x, p) > 0));
            if (o.Count == 4 && c is not null) { rr = x; open = o; closed = c; break; }
        }
        Assert.True(rr is not null, "門の開いた工場 4 つと門の閉じた工場 1 つが揃う州が無い");
        var r = rr!; var ps = open!; var cl = closed!;
        foreach (var p in r.Producers) if (FactoryEquipment.Eligible(p)) { p.Scale = 0; p.BuiltScale = 0; p.HeadsLastMonth = 0; }
        ps[0].Scale = 0.4; ps[0].BuiltScale = 0.1;                     // 頭数が立つ工場（後で頭数を置く）
        ps[1].Scale = 0.6; ps[1].BuiltScale = 0.3;                     // 眠り（頭数 0・門が開く・倒産でない）
        ps[2].Scale = 0.5; ps[2].BuiltScale = 0.2; ps[2].Bankrupt = true;   // 倒産
        cl.Scale = 0.8; cl.HeadsLastMonth = 5;                          // 門の閉じた工場（頭数があっても 0）
        // 頭数の立った工場が無い：置かない・取り分は残る
        FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.False(r.SlotsPlaced, "頭数の立った工場が無い州が置き済みになった");
        Assert.Equal(0.6, ps[1].Scale, 12); Assert.Equal(0.5, ps[2].Scale, 12); Assert.Equal(0.8, cl.Scale, 12);
        // 頭数＞0 の工場が 1 つ
        ps[0].HeadsLastMonth = 10;
        double seat0 = 10 * ps[0].Productivity * 0.5 / 7.0;
        double k = seat0 / 0.4;
        FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.True(r.SlotsPlaced, "頭数＞0 の工場のある州が置き済みにならない");
        Assert.Equal(seat0, ps[0].Scale, 12); Assert.Equal(seat0 * 0.25, ps[0].BuiltScale, 12);
        Assert.True(ps[1].Scale > 0.6 * 1.5 || ps[1].Scale < 0.6 / 1.5, $"眠りの工場の席が取り分の単位のまま {ps[1].Scale}（換算 k={k} が 1 に近い盤面）");
        Assert.Equal(0.6 * k, ps[1].Scale, 10); Assert.Equal(0.6 * k * 0.5, ps[1].BuiltScale, 10);
        Assert.Equal(0.0, ps[2].Scale); Assert.Equal(0.0, ps[2].BuiltScale);
        Assert.Equal(0.0, cl.Scale);
        Assert.Equal(0.0, ps[3].Scale);
        // 旗 0：同じ盤面で置かない
        var w0 = Make(39, 0).World;
        var r0 = w0.Regions[w.Regions.IndexOf(r)];
        foreach (var p in r0.Producers) if (FactoryEquipment.Eligible(p)) p.HeadsLastMonth = 10;
        FactoryEquipment.PlaceSlots(r0, w0.Coef);
        Assert.False(r0.SlotsPlaced, "旗 0 で置かれた");
    }

    /// <summary>(1602) ③ (δ)：旗 1 の置き済みの州で国営の目標の動詞 +1 が 1 棟を建てる。完成で BuiltScale と Scale が 1 棟の席だけ増える
    /// （1 棟の席＝国営の建設の費用÷(κ×席の年の付加価値)＝FactorySpec の費用÷(1.5×7÷0.5×0.31×12)＝試験が手で数える・束の参照の費用は B と打ち消し合う）。
    /// 棟数（World.StateUnits）とカウンターの国営の数（FactoryCounter.State）が同じだけ 1 増え、目標＝棟数。</summary>
    [Fact]
    public void T10_旗1の置き済みの州で国営の目標の動詞の1が1棟の席を建てる_棟数はカウンターと同じ()
    {
        var sim = Make(53, 1); var w = sim.World;
        sim.Run(1);
        int tried = 0;
        foreach (var r in w.Regions.Where(x => x.SlotsPlaced))
        {
            int ri = w.Regions.IndexOf(r);
            foreach (var g in r.Producers.Where(p => FactoryEquipment.Eligible(p) && p.Scale > 0 && !p.Bankrupt && Discovery.Gate(r, p) > 0).Select(p => p.GoodId).Distinct().ToList())
            {
                var p = World.FindFactory(r, g);
                if (p is null || !FactoryEquipment.Eligible(p) || p.ConstructionLeft > 0) continue;
                tried++;
                int units0 = World.StateUnits(p, w.Coef), st0 = w.FactoryCounter(g).State;
                double built0 = p.BuiltScale, scale0 = p.Scale;
                w.SetTreasuryRaw(1e9);
                if (!w.SetStateTarget(ri, g, units0 + 1) || !(p.ConstructionLeft > 0)) continue;
                p.ConstructionLeft = 1e-12;   // 盤面：工事の残りを 1 日で終わる量に置く（進み方の式は読まない）
                w.StepConstruction(1);
                Assert.True(p.ConstructionLeft <= 0, "工事が完成していない");
                double unit = 0.6 * 1.67 * Catalog.FactorySpec(g).Cost / (1.5 * (7.0 / 0.5 * 0.31 * 12.0));   // (1606) ㉜ ③ 1 棟＝材料の束 0.6×費用÷束÷B（束の参照の費用は B と打ち消す）
                Assert.True(unit > 10 * w.Coef.FactoryBuildScale, $"1 棟の席が旧の 0.5 と見分けられない {unit}");
                Assert.Equal(unit, p.BuiltScale - built0, 6);
                Assert.Equal(unit, p.Scale - scale0, 6);
                Assert.Equal(units0 + 1, World.StateUnits(p, w.Coef));
                Assert.Equal(st0 + 1, w.FactoryCounter(g).State);
                Assert.Equal(World.StateUnits(p, w.Coef), p.StateTarget);
                return;
            }
        }
        throw new Xunit.Sdk.XunitException($"着工できる州と財が無い（試した {tried}）");
    }

    /// <summary>(1602) 反証の中 1 (ζ)：旗 1 の置き済みの州で、1 棟（建設 1 回の席＝試験が FactorySpec から独りで数える）に満たない国営の持分（接収の端数の型）は、
    /// 目標 0 の動詞で売り切れる（売れないと投げ売りが空振りする錠）。(1630) c190gd：旗 SlotWear の席の道は棟を四捨五入で数える（0.3 棟は棟 0）・売りは World.StateStep が持分で決める（旧の切り上げで棟 1 と数える Assert を書き換えた）。盤面：黒字・資本家の資金は十分・不満 0。</summary>
    [Fact]
    public void T12_旗1で1棟に満たない国営の持分も目標0で売り切れる()
    {
        var sim = Make(53, 1); var w = sim.World;
        sim.Run(1);
        int tried = 0;
        foreach (var r in w.Regions.Where(x => x.SlotsPlaced && x.InvestorPopIndex >= 0))
        {
            int ri = w.Regions.IndexOf(r);
            foreach (var g in r.Producers.Where(p => FactoryEquipment.Eligible(p) && p.Scale > 0 && !p.Bankrupt && Discovery.Gate(r, p) > 0).Select(p => p.GoodId).Distinct().ToList())
            {
                var p = World.FindFactory(r, g);
                if (p is null || !FactoryEquipment.Eligible(p) || !(p.Scale > 0)) continue;
                double unit = Catalog.FactorySpec(g).Cost / (1.5 * (7.0 / 0.5 * 0.31 * 12.0));
                if (!(0.3 * p.Scale < unit)) continue;
                tried++;
                p.BuiltScale = 0.3 * p.Scale;   // 盤面：接収の端数（1 棟に満たない国営の持分）
                p.LastRevenue = 100; p.LastCost = 10; p.SmoothedMargin = 0.1;
                var inv = r.Pops[r.InvestorPopIndex]; inv.SetSavings(1e12); inv.Militancy = 0;
                Assert.Equal(0, World.StateUnits(p, w.Coef));   // (1630) c190gd：旗 SlotWear の席の道は四捨五入＝0.3 棟は棟 0（旧の切り上げは 1）。売りは World.StateStep が持分で決める（事前登録 m1630 §7）
                p.StateTarget = 1;
                Assert.True(w.SetStateTarget(ri, g, 0), $"1 棟に満たない国営の持分を目標 0 で売れない（{w.CanSellFactory(ri, g).Reason}）");
                Assert.Equal(0.0, p.BuiltScale);
                Assert.Equal(0, World.StateUnits(p, w.Coef));
                Assert.Equal(0, p.StateTarget);
                return;
            }
        }
        throw new Xunit.Sdk.XunitException($"端数を置ける州と財が無い（試した {tried}）");
    }

    /// <summary>(1602) ② (ε)：旗 1 の置き済みの工場の頭数（HeadsLastMonth）は注入された人数＝席×min(1, 産出÷能力)（試験が月の後の席・産出・能力から手で数える）で、席を超えない。
    /// 建設が席を足さない盤面（κ 1e12）で 1 か月。対照：席より頭数が少ない工場（産出＜能力）が少なくとも 1 つある（頭数＝席の旧の規則なら見分けられる）。</summary>
    [Fact]
    public void T11_旗1の頭数は注入された人数_席を超えない()
    {
        var sim = FactorySlotLinkTests.Make(1, 1e12); var w = sim.World;
        var r = FactorySlotLinkTests.Board(w);
        FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.True(r.SlotsPlaced);
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        int n = 0, below = 0;
        foreach (var p in r.Producers)
        {
            if (!FactoryEquipment.Eligible(p) || p.Bankrupt || !(p.Scale > 0) || !(Discovery.Gate(r, p) > 0)) continue;
            double u = p.Capacity > 0 ? Math.Min(1.0, p.Output / p.Capacity) : 0.0;
            double want = p.Scale * u;
            Assert.True(Math.Abs(p.HeadsLastMonth - want) <= 1e-8 * Math.Max(1.0, p.Scale), $"頭数 {p.HeadsLastMonth} ≠ 席×稼働 {want}（席 {p.Scale}・産出 {p.Output}・能力 {p.Capacity}）");
            Assert.True(p.HeadsLastMonth <= p.Scale * (1 + 1e-9), $"頭数が席を超えた {p.HeadsLastMonth} {p.Scale}");
            n++;
            if (p.HeadsLastMonth < p.Scale * 0.99) below++;
        }
        Assert.True(n >= 4, "調べた工場が足りない " + n);
        Assert.True(below >= 1, "席より頭数が少ない工場が無い（頭数＝席と見分けられない盤面）");
    }

    [Fact]
    public void T7_旗1で1四半期回すと置きが済み_能力は席の式_保存則と型のセーブの往復()
    {
        var sim = Make(38, 1);
        sim.Run(2);
        var w = sim.World;
        int placed = 0, checkedN = 0;
        foreach (var r in w.Regions)
        {
            if (r.SlotsPlaced) placed++;
            if (!r.SlotsPlaced) continue;
            foreach (var p in r.Producers)
            {
                Assert.False(double.IsNaN(p.Scale) || double.IsNaN(p.Capacity) || p.Scale < 0 || p.Capacity < 0);
                if (!FactoryEquipment.Eligible(p) || p.Bankrupt || !(p.HeadsLastMonth > 0)) continue;
                // (1602) ② 頭数＝注入された人数（席×稼働）＝席を超えない（旧：頭数＝月の頭の Scale で今の Scale と 20% の内）。席は月の中で減らない（減価 0）。
                Assert.True(p.HeadsLastMonth <= p.Scale * (1 + 1e-9), $"頭数が席を超えた {p.HeadsLastMonth} {p.Scale}");
                checkedN++;
            }
        }
        Assert.True(placed > 0 && checkedN > 5, $"置いた州 {placed}・調べた工場 {checkedN}");
    }

    [Fact]
    public void T8_助走の終わりに置きが済み_型のセーブの往復が同じ版で一致()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.World.Coef.FactorySlots = 1;
        sim.WarmupEconomy(2);
        int placed = sim.Nations.Sum(n => n.World.Regions.Count(r => r.SlotsPlaced));
        Assert.True(placed > 0, "助走の終わりの置きが 1 州も済んでいない");
        sim.Run(1);
        using var ms1 = new MemoryStream();
        SaveGame.Save(sim, ms1);
        ms1.Position = 0;
        var sim2 = SaveGame.Load(ms1);
        Assert.Equal(sim.Nations.SelectMany(n => n.World.Regions.Select(r => r.SlotsPlaced)), sim2.Nations.SelectMany(n => n.World.Regions.Select(r => r.SlotsPlaced)));
        using var ms2 = new MemoryStream();
        SaveGame.Save(sim2, ms2);
        Assert.Equal(ms1.ToArray(), ms2.ToArray());
    }
}

/// <summary>(1593) 線 c181ft 旗 <c>FactorySlots</c> の EconomyStep への接続 3 か所（:824 重みの輪の外・:837 民間の席の減価・:1970 席の増え）を、EconomyStep.Run を直に 1 か月回して読む。
/// 事前登録 measurements/m1593_20261204_prereg_ft.txt の ㉕。突然変異 μ3〜μ5 は measurements/m1593_20261204/mutation.txt。built は計器（fslot_s の builtUnits）から読む＝DistributeSlots の戻り値でなく本体が建てた束の量。</summary>
[Collection("Instruments")]
public class FactorySlotLinkTests
{
    internal static Simulation Make(double slots, double years = 1.5, ulong seed = 41)
    {
        var sc = NationConfig.Britain().ToScenario(seed, sharedWorld: true);
        var co = new Coefficients { FactorySlots = slots, SlotCapitalYears = years };
        typeof(Scenario).GetProperty(nameof(Scenario.Coef))!.SetValue(sc, co);
        return new Simulation(sc, new NullAgent());
    }

    private static bool Open(Region r, Producer p) => FactoryEquipment.Eligible(p) && Discovery.Gate(r, p) > 0 && !p.Bankrupt;

    /// <summary>資本家のいる州で、門の開いた適格な工場に頭数を置く（旗 1 なら PlaceSlots が席を置く）。門の閉じた個体は月の終わりに引退して他の席を縮め直す＝盤面から外す（頭数 0・Scale 0）。</summary>
    internal static Region Board(World w, double heads = 10)
    {
        var r = w.Regions.First(x => x.CapitalEnabled && x.InvestorPopIndex >= 0 && x.Producers.Count(p => Open(x, p)) >= 4);
        foreach (var p in r.Producers)
        {
            if (!FactoryEquipment.Eligible(p)) continue;
            bool open = Open(r, p);
            p.HeadsLastMonth = open ? heads : 0; p.SmoothedMargin = open ? 1.0 : 0; p.LastInputFill = 1.0;
            if (!open) { p.Scale = 0; p.BuiltScale = 0; }
        }
        r.Pops[r.InvestorPopIndex].SetSavings(1e9);
        return r;
    }

    private static double ExpectedB(Coefficients c, double years)
    {
        double bundle = c.BuildingGoodBundle > 0
            ? c.ConsBuilding * Catalog.RefPrices[Catalog.BuildingId] + c.ConsMachine * Catalog.RefPrices[c.MachineGoodId]
            : c.ConsSteel * Catalog.RefPrices[c.SteelGoodId] + c.ConsMachine * Catalog.RefPrices[c.MachineGoodId] + c.ConsCement * Catalog.RefPrices[c.CementGoodId] + c.ConsLumber * Catalog.RefPrices[c.LumberGoodId];
        return years * (7.0 / 0.5 * 0.31 * 12.0) / (bundle * 1.67);
    }

    private static double BuiltOf(World w, Region r)
    {
        var c = Instruments.FslotCells(w, r);
        return double.Parse(c[Array.IndexOf(Instruments.FslotHeaderText.Split('\t'), "builtUnits") - 5], System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string TmpDir() => System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_fslink_" + Guid.NewGuid().ToString("N"));

    /// <summary>(1606) c184sb ①（(1602) の〈減価は引かない〉を ㉜ で新しい規則へ書き換えた）：席の和の 1 か月の増え＝建った束÷B−席×0.003（(1625) c189sw ㉜：民間の席から国営の席を含む席の全体へ）（傷みは月の頭の段＝建設の前）。旗 SlotWear 0 では傷みの項が無い＝赤。</summary>
    [Fact]
    public void i_席の総和の増えは建った束をBで割った量から席の傷みを引いた量()
    {
        string dir = TmpDir();
        try
        {
            // ★(1614) c186vb ㊴（盤面の前提）：旗 BuildSeesVacancy 1 では望みが州の埋まり o で縮む＝この盤面（頭数を置いただけで産出のほぼ無い工場）は o≈0.003 で、建った束÷B が 2.6e-5＝前提〈1e-3 を超える〉を割った。
            //   盤面の B を小さく（席 1 つの束の年 1.5→0.01）して建った束を席の単位で大きく読む＝席の和の増え＝建った束÷B−傷み の検査は同じ。Assert の文と閾値は変えない。
            const double years = 0.01;
            var sim = Make(1, years); var w = sim.World; var r = Board(w);
            FactoryEquipment.PlaceSlots(r, w.Coef);
            Assert.True(r.SlotsPlaced, "席が置かれていない");
            Instruments.Configure(dir, "*"); Instruments.SelectTables("fslot_s");
            var fac = r.Producers.Where(FactoryEquipment.Eligible).ToList();
            Assert.True(fac.Count(p => p.Scale > 0) >= 4, "席のある工場の数（対照の件数）" + fac.Count(p => p.Scale > 0));
            var st = fac.First(p => p.Scale > 0); st.BuiltScale = 0.5 * st.Scale;   // (1625) c189sw ㉜：国営の席を 1 つ置く＝国営の席の傷みが式に入る盤面（旧の〈民間の分だけ〉と見分ける）
            double before = fac.Sum(p => p.Scale);
            double wear = fac.Sum(p => p.Scale > 0 ? p.Scale : 0.0) * 0.003;   // 傷みの率は試験が手で置くリテラル（設計の元の月 0.003）・(1625) c189sw ㉜：国営の席も傷む＝民間の分（Scale−BuiltScale）から席の全体へ書き換えた
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            double built = BuiltOf(w, r);
            Assert.True(built > 0, "この月に束が建っていない " + built);
            double after = fac.Sum(p => p.Scale);
            double add = built / ExpectedB(w.Coef, years);
            Assert.True(add > 1e-3 && wear > 1e-3, $"両方の項が許容より十分大きい盤面 add={add} wear={wear}");
            Assert.Equal(add - wear, after - before, 7);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    /// <summary>(1606) c184sb ①（(1602) の〈席は減価しない〉を ㉜ で新しい規則へ書き換えた）：1 か月で民間の席は 0.997 倍。旗 SlotWear 0 では減らない＝赤。
    /// (1625) c189sw ㉜（(1606) の〈国営の席は減らない・混ざった工場は民間の分だけ傷む〉を新しい規則へ書き換えた）：国営の席も 0.997 倍・混ざった工場は席も国営の席も 0.997 倍＝国営持分 1/3 は保つ。</summary>
    [Fact]
    public void ii_1か月で民間の席も国営の席も傷みの率で減り混ざった工場の国営持分は保つ()
    {
        var sim = Make(1, 1e12); var w = sim.World;   // B を桁違いに大きくして席の増えを 0 に近づける＝傷みだけを読む
        var r = Board(w);
        FactoryEquipment.PlaceSlots(r, w.Coef);
        Assert.True(r.SlotsPlaced);
        var fac = r.Producers.Where(p => Open(r, p)).ToList();
        var priv = fac[0]; var state = fac[1]; var mixed = fac[2];
        priv.Scale = 2.0; priv.BuiltScale = 0;
        state.Scale = 1.5; state.BuiltScale = 1.5;
        mixed.Scale = 3.0; mixed.BuiltScale = 1.0;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        Assert.Equal(2.0 * 0.997, priv.Scale, 9);
        Assert.Equal(1.5 * 0.997, state.Scale, 9); Assert.Equal(1.5 * 0.997, state.BuiltScale, 12);
        Assert.Equal(3.0 * 0.997, mixed.Scale, 9); Assert.Equal(1.0 * 0.997, mixed.BuiltScale, 12);
        Assert.Equal(1.0 / 3.0, World.StateProfitShare(mixed), 9);
    }

    /// <summary>(1606) c184sb (γ)：層が席より多い盤面（席＝工場の層の 1% を門の開いた工場に等分）で 1 か月回すと、工場の頭数（注入された人数）は席を超えず、産出は席の能力を超えない。
    /// 層を 2 倍にした同じ盤面でも、能力は同じで頭数は席を超えない（席が人を縛る）。旗 FactorySlots 0 では頭数＝層×割り当てで席を超え、能力は層に比例する＝赤。</summary>
    [Fact]
    public void γ_層が席より多い盤面で頭数は席を超えず産出は席の能力で止まり層を2倍にしても能力は同じ()
    {
        double[] Cap(double layerMul, out double heads, out double seats, out double layer, out int n)
        {
            var sim = Make(1); var w = sim.World;
            var r = Board(w);
            FactoryEquipment.PlaceSlots(r, w.Coef);
            var fac = r.Producers.Where(p => Open(r, p)).ToList();
            var lps = fac.Select(p => p.LaborPopIndex).Where(i => i >= 0 && i < r.Pops.Count).Distinct().ToList();
            foreach (int i in lps) r.Pops[i].Size *= layerMul;
            double lay = lps.Sum(i => r.Pops[i].Size);
            foreach (var p in fac) { p.Scale = 0.01 * lay / fac.Count / layerMul; p.BuiltScale = 0; }   // 席の和＝層の 1%（2 倍の盤面でも席は同じ量）
            double s0 = fac.Sum(p => p.Scale);
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            foreach (var p in fac)
                Assert.True(p.Output <= p.Capacity * (1 + 1e-9) + 1e-12, $"産出が能力を超えた {p.Output}＞{p.Capacity}");
            heads = fac.Sum(p => p.HeadsLastMonth); seats = s0; layer = lay; n = fac.Count;
            return fac.Select(p => p.Capacity).ToArray();
        }
        var c1 = Cap(1.0, out double h1, out double s1, out double l1, out int n1);
        var c2 = Cap(2.0, out double h2, out double s2, out double l2, out int n2);
        Assert.True(n1 >= 4 && n1 == n2, "門の開いた工場の数 " + n1 + "／" + n2);
        Assert.True(l1 > 50 * s1 && l2 > 100 * s2, $"層が席より十分多い盤面 層={l1}・{l2} 席={s1}・{s2}");
        Assert.True(h1 <= s1 * (1 + 1e-9) && h2 <= s2 * (1 + 1e-9), $"頭数が席を超えた {h1}／{s1}・{h2}／{s2}");
        Assert.True(c1.Sum() > 0, "能力が 0");
        for (int k = 0; k < c1.Length; k++) Assert.Equal(c1[k], c2[k], 9);   // 層を 2 倍にしても能力は同じ
    }

    /// <summary>(1602) ④ (γ)：置きで席 0 になった工場（頭数 0・取り分 0＝眠りの取り分×k が 0）も、利幅が正なら次の席の増えで席を得て能力が正になる（永久に 0 ではない）。
    /// 席の和の増え＝本体が建てた束（計器 fslot_s の builtUnits）÷B＝置き済みの州の規則（旧の規則の Distribute では和はこの量にならない）。</summary>
    [Fact]
    public void γ_頭数0で席0に置いた工場も利幅が正なら次の月に席を得て能力が正になる()
    {
        string dir = TmpDir();
        try
        {
            // ★(1614) c186vb ㊴（盤面の前提）：旗 BuildSeesVacancy 1 では望みが州の埋まり o で縮む＝錨が産出 0 の工場（鉄）だと o＝0 で束が建たず、前提〈この月に束が建つ〉を割った。
            //   錨を、同じ種の同じ盤面（Board＋PlaceSlots で 1 か月）で稼働（産出÷能力）が最も高い門の開いた工場に選ぶ＝席 0 の工場が席を得る検査は同じ。Assert の文と閾値は変えない。
            int ai = -1; double best = 0;
            {
                var tw = Make(1).World; var rt = Board(tw);
                FactoryEquipment.PlaceSlots(rt, tw.Coef);
                EconomyStep.Run(rt, tw.Coef, 1.0, tw.Bank, tw);
                for (int i = 0; i < rt.Producers.Count; i++)
                {
                    var q = rt.Producers[i];
                    if (!Open(rt, q) || !(q.Capacity > 0)) continue;
                    double u = q.Output / q.Capacity;
                    if (u > best) { best = u; ai = i; }
                }
            }
            Assert.True(ai >= 0 && best > 0, "同じ盤面で産出のある工場が無い（対照）");
            var sim = Make(1); var w = sim.World; var r = Board(w);
            var fac = r.Producers.Where(FactoryEquipment.Eligible).ToList();
            var anchor = r.Producers[ai];   // 頭数＞0 の工場を 1 つ（州を置くため・利幅 0＝席の増えを受けない）
            Assert.True(Open(r, anchor), "錨が門の開いた適格な工場でない");
            foreach (var p in fac) { p.HeadsLastMonth = 0; p.Scale = 0; }
            anchor.HeadsLastMonth = 10; anchor.Scale = 0.5; anchor.SmoothedMargin = 0;
            FactoryEquipment.PlaceSlots(r, w.Coef);
            Assert.True(r.SlotsPlaced, "頭数＞0 の工場のある州が置き済みにならない");
            var zero = fac.Where(p => p != anchor).ToList();
            Assert.All(zero, p => Assert.Equal(0.0, p.Scale));
            double before = fac.Sum(p => p.Scale);
            double wear = fac.Sum(p => Math.Max(0, p.Scale - p.BuiltScale)) * 0.003;   // (1606) ㉜ 民間の席の 1 か月の傷み（試験が置くリテラル）
            Instruments.Configure(dir, "*"); Instruments.SelectTables("fslot_s");
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            double built = BuiltOf(w, r);
            Assert.True(built > 0, "この月に束が建っていない " + built);
            double after = fac.Sum(p => p.Scale);
            Assert.Equal(built / ExpectedB(w.Coef, 1.5) - wear, after - before, 7);
            var got = zero.Where(p => p.Scale > 0).ToList();
            Assert.NotEmpty(got);
            Assert.All(got, p => Assert.True(FactoryEquipment.SlotCapacity(p, 1.0) > 0));
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            Assert.Contains(got, p => p.Capacity > 0);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); }
    }

    /// <summary>1 か月回した後の、工場と同じ労働の層を共有する工場でない非労働の生産者（役務の個体）の能力と、工場の能力。mod は置きの後・月の前に盤面を変える。</summary>
    private static (double[] others, double[] fac) Month(double slots, Action<Region, List<Producer>>? mod)
    {
        var sim = Make(slots); var w = sim.World; var r = Board(w);
        SecondService(r);   // (1789) c235el 盤面：層を共有する役務の個体を 2 本にする（下の注）
        FactoryEquipment.PlaceSlots(r, w.Coef);
        var fac = r.Producers.Where(FactoryEquipment.Eligible).ToList();
        mod?.Invoke(r, fac);
        var lps = fac.Select(p => p.LaborPopIndex).ToHashSet();
        var others = r.Producers.Where(p => !FactoryEquipment.Eligible(p) && !Catalog.IsLaborGood(p.GoodId) && lps.Contains(p.LaborPopIndex)).ToList();
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        return (others.Select(p => p.Capacity).ToArray(), fac.Select(p => p.Capacity).ToArray());
    }

    /// <summary>(1789) c235el：層を共有する役務の個体は〈水道局〉〈電灯網〉〈ガス灯〉の 3 本だったが、電化インフラを消して〈水道局〉1 本になった（台帳 A070）。
    /// 前提〈他の生産者が 2 本以上〉を閾値を下げずに保つため、同じ州に〈水道局〉と同じ作り方の 2 本目を試験の中で置く（Simulation の構築と同じ初期化子の欄だけ・軌道に依らない盤面）。</summary>
    private static void SecondService(Region r)
    {
        var src = r.Producers.Single(p => p.GoodId == Catalog.InfrastructureId && p.RecipeName == "水道局");
        r.Producers.Add(new Producer { GoodId = src.GoodId, RecipeName = src.RecipeName, Productivity = src.Productivity, Output = src.Output, Scale = src.Scale, MarginalCost = src.MarginalCost, LaborPopIndex = src.LaborPopIndex, Inputs = src.Inputs });
    }

    [Fact]
    public void iii_工場は割り当ての重みの輪の外_席や頭数で同じ層の他の生産者の能力は動かない()
    {
        var a = Month(1, null);
        Assert.True(a.others.Count(c => c > 0) >= 2, "工場と層を共有する他の生産者が足りない " + a.others.Length);
        // 工場の席を 5 倍にしても、同じ層の他の生産者の能力は変わらない（工場の prodW＝0）
        var big = Month(1, (r, fac) => { foreach (var p in fac) { p.Scale *= 5; p.BuiltScale *= 5; } });
        for (int i = 0; i < a.others.Length; i++) Assert.Equal(a.others[i], big.others[i], 12);
        Assert.True(big.fac.Zip(a.fac).Any(t => t.Second > 0 && t.First > 4.9 * t.Second), "席を 5 倍にした工場の能力が増えていない（探りが効いていない）");
        // 工場の層の人口を 2 倍にしても、工場の能力は変わらない（能力は席の労働＝頭数の式でない）
        var pop2 = Month(1, (r, fac) => { foreach (var i in fac.Select(p => p.LaborPopIndex).Distinct()) r.Pops[i].Size *= 2; });
        for (int i = 0; i < a.fac.Length; i++) Assert.Equal(a.fac[i], pop2.fac[i], 12);
        Assert.True(pop2.others.Zip(a.others).Any(t => t.Second > 0 && t.First > 1.5 * t.Second), "層の人口を 2 倍にした他の生産者の能力が増えていない（探りが効いていない）");
    }

    [Fact]
    public void iii_対照_旗0では工場が重みの輪の中にいて層の労働を占める_同じ盤面の他の生産者は労働を取れない()
    {
        // 旗 1（上の試験）では輪の外の工場が重み 0 なので、層を共有する役務の個体は労働を取れる（能力＞0）。旗 0 の同じ盤面では工場が輪を占めて 0＝探りが輪の有無を見分ける。
        var a = Month(0, null);
        Assert.True(a.others.Length >= 2, "層を共有する他の生産者が足りない " + a.others.Length);
        Assert.All(a.others, c => Assert.Equal(0.0, c));
        Assert.Contains(Month(1, null).others, c => c > 0);
    }
}
