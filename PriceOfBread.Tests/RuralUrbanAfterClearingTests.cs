using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 農村と町の毎月の移り（<see cref="Simulation.RuralUrbanStep"/>）は、月の清算の後に走る＝州の外へ売った代金まで入った今月の手取りで比べる。
/// 本物の月の歩を回し、速さ 0 の双子（同じ月の頭まで同じ世界）との人数の差を、手の算術（エンジンの式を呼ばない）と突き合わせる。
/// 四半期の末は、運河と港の工事の賃金（1 度に払う額）より前に走る＝その月も翌月も、移りはそれを読まない。
/// </summary>
public class RuralUrbanAfterClearingTests
{
    static MultiNationSim World4(int quarters)
    {
        var s = new MultiNationSim([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria()], 1UL, _ => new UtilityAgent()) { DiplomacyFrozen = true };
        for (int q = 0; q < quarters; q++) s.StepQuarter();
        return s;
    }
    static void Days(MultiNationSim s, int days) { for (int d = 0; d < days; d++) s.StepDay(); }
    static List<(World W, Region R)> Regions(MultiNationSim s) => [.. s.Nations.SelectMany(n => n.World.Regions.Select(r => (n.World, r)))];
    static (Pop? Rural, Pop? Urban) Pair(Region r) => (r.Pops.Find(p => !p.Closed && !p.IsCriminal && !p.IsUrban), r.Pops.Find(p => !p.Closed && !p.IsCriminal && p.IsUrban));
    static double Bits(double v) => BitConverter.DoubleToInt64Bits(v);

    /// <summary>手の算術：1 人あたりの手取りの差÷0.15 の S 字の目標へ月 0.02。町へ向く流れだけ農奴の縛りを掛ける。</summary>
    static double Hand(double rural, double urban, double earnedR, double earnedU, double serfFree)
    {
        double n = rural + urban, z = (earnedU / urban - earnedR / rural) / 0.15;
        double f = 0.02 * (1.0 / (1.0 + Math.Exp(-z)) - urban / n) * n;
        return f > 0 ? f * serfFree : f;
    }

    // 2 か月目の末（四半期の途中の清算）と、3 か月目の末（四半期の末の清算）。助走の凍結で移民と港を止めた盤＝清算の後に人を動かすのは移りだけ
    [Theory]
    [InlineData(60)]
    [InlineData(90)]
    public void 移りは清算の後の手取りで決まる_手の算術(int day)
    {
        var a = World4(1); var twin = World4(1); var before = World4(1);
        foreach (var s in new[] { a, twin, before }) { typeof(MultiNationSim).GetField("_calendarFrozen", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(s, true); Days(s, day - 1); }
        foreach (var n in twin.Nations) n.World.Coef.Mobility = 0;
        a.StepDay(); twin.StepDay();
        foreach (var n in before.Nations) n.StepDayOpen();
        foreach (var n in before.Nations) n.StepDayDaily();
        foreach (var n in before.Nations) n.StepDayClose();   // 清算の前で止めた写し＝旧の読みが見ていた手取り
        var (ra, rt, rb) = (Regions(a), Regions(twin), Regions(before));
        int seen = 0, told = 0; double gap = 0;
        for (int i = 0; i < ra.Count; i++)
        {
            var (ru, ur) = Pair(ra[i].R); var (ru0, ur0) = Pair(rt[i].R); var (ruB, urB) = Pair(rb[i].R);
            if (ru is null || ur is null || !(ru0!.Size > 1) || !(ur0!.Size > 1)) continue;
            if (ur0.FoodFill < 0.8 && ur0.FoodFill < ru0.FoodFill) continue;   // 飢えの門の州は別の枝
            Assert.Equal(Bits(ru.EarnedPerMonth.Value), Bits(ru0.EarnedPerMonth.Value));   // 双子は清算まで同じ世界＝手取りは移りで変わらない
            double serf = 1.0 - Privileges.SeigneurialDegree(rt[i].W);
            double want = Hand(ru0.Size, ur0.Size, ru0.EarnedPerMonth.Value, ur0.EarnedPerMonth.Value, serf), got = ur.Size - ur0.Size;
            Assert.True(Math.Abs(got - want) <= 1e-9 * (ru0.Size + ur0.Size), $"{ra[i].R.Name}：動いた人 {got:R} ≠ 手の算術 {want:R}");
            Assert.True(Math.Abs(ru.Size + ur.Size - ru0.Size - ur0.Size) <= 1e-9 * (ru0.Size + ur0.Size), "人が湧いたか消えた");
            seen++;
            gap = Math.Max(gap, Math.Abs(ruB!.EarnedPerMonth.Value / ru0.EarnedPerMonth.Value - 1));
            double old = Hand(ru0.Size, ur0.Size, ruB.EarnedPerMonth.Value, urB!.EarnedPerMonth.Value, serf);
            if (Math.Abs(old - want) > 1e-6 * (ru0.Size + ur0.Size)) told++;   // 清算の前の手取りなら別の人数になった州
        }
        Assert.True(seen >= 5, $"前提：比べた州が {seen}");
        Assert.True(told >= 1, $"前提：州の外への売りで答えが変わる州が無い＝この盤では見分けられない（農民の手取りの差の最大 {gap:R}）");
    }

    /// <summary>港の門を開けたまま（運河は着工できるまま）、投資家の払いだけが違う双子を回す：四半期の末に工員の手取りは増えるが、その月の移りは 1 ビットも変わらない。翌月の頭で先月の欄へ移る＝翌月の移りの元にも入らない。</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void 港と運河の工事の賃金は移りを動かさない(bool canal)
    {
        MultiNationSim Run(double frac)
        {
            var s = World4(1);
            foreach (var n in s.Nations) { Assert.NotSame(s.Coef, n.World.Coef); n.World.Discovered[Discovery.SteamRow] = true; }   // 国の側の係数（贅沢の割り当てが読む港の月割）は双子で同じまま＝違うのは四半期の末の払いだけ
            s.Coef.PortCongestionTarget = 2; s.Coef.PortInvestFrac = new(canal ? 0 : frac); s.Coef.PortStateFrac = new Share(0); s.Coef.CanalInvestFrac = new(canal ? frac : 0);
            var cp = s.Diplomacy.Chokepoints.Find(k => k.IsCanal && !k.IsOpen)!; cp.BuildCost = 1e18;
            if (CanalGate.RequiresRowOf(cp.Id) is >= 0 and var row) foreach (var n in s.Nations) n.World.Discovered[row] = true;
            Days(s, 90); return s;
        }
        var a = Regions(Run(0.04)); var b = Regions(Run(0.0)); int paid = 0;
        for (int i = 0; i < a.Count; i++)
        {
            var (ru, ur) = Pair(a[i].R); var (ru0, ur0) = Pair(b[i].R); if (ru is null || ur is null) continue;
            if (ur.EarnedPerMonth.Value > ur0!.EarnedPerMonth.Value * 1.5) paid++;
            Assert.Equal(Bits(ru0!.Size), Bits(ru.Size)); Assert.Equal(Bits(ur0.Size), Bits(ur.Size));
        }
        Assert.True(paid >= 1, "前提：工事の賃金が立っていない");
    }

    /// <summary>清算の無い 1 国だけの世界でも、移りは月の締めの中で 1 度走る。</summary>
    [Fact]
    public void 一国だけの世界でも移りは月に1度走る()
    {
        static Simulation One(double speed) { var s = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()); s.World.Coef.Mobility = speed; for (int d = 0; d < 29; d++) s.StepDay(); return s; }
        var a = One(0.02); var b = One(0.0);
        Assert.True(a.World.StepsDiplomacy);
        a.StepDay(); b.StepDay(); double gap = 0;
        for (int i = 0; i < a.World.Regions.Count; i++) { var (_, u) = Pair(a.World.Regions[i]); var (_, u0) = Pair(b.World.Regions[i]); if (u is not null) gap += Math.Abs(u.Size - u0!.Size); }
        Assert.True(gap > 1e-6, "1 国だけの世界で移りが走っていない");
    }

    /// <summary>州が国を替えた月：今月の稼ぎの帳も新しい国の通貨へ直る（貯蓄と同じ比）＝移りが違う通貨の額を混ぜて比べない。換算の台帳はお金の残高だけを積む。</summary>
    [Fact]
    public void 州が国を替えたら今月の稼ぎも新しい通貨へ直る()
    {
        var s = World4(1); var (fr, uk) = (s.Nations[0].World, s.Nations[2].World);
        fr.ExchangeRate = 1.0; uk.ExchangeRate = 4.0;
        double k = fr.FxRate / uk.FxRate; Assert.True(Math.Abs(k - 1) > 0.1, "前提：為替に差が無い");
        var r = fr.Regions.Last(); var (ru, ur) = Pair(r);
        var e = r.Pops.ConvertAll(p => (p.EarnedPerMonth.Value, p.Savings.Value)); Assert.Contains(e, x => x.Item1 > 0);
        double fx0 = s.Diplomacy.CumulativeFxResidual, booked = 0;
        Territory.TransferRegion(fr, uk, r, Territory.Rehoming.Ceded);
        for (int i = 0; i < r.Pops.Count; i++)
        {
            Assert.Equal(e[i].Item1 * k, r.Pops[i].EarnedPerMonth.Value, 9);
            booked += r.Pops[i].Savings.Value - e[i].Item2;
        }
        Assert.True(Math.Abs(s.Diplomacy.CumulativeFxResidual - fx0 - booked) <= 1e-6 * Math.Max(1, Math.Abs(booked)) + r.Pops.Sum(p => p.Debt.Value) * Math.Abs(1 / k - 1) + 1e-6, "稼ぎの帳の換算まで残高の台帳に積まれている");
    }
}
