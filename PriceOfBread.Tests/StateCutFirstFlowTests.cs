using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2248) c348sc 機構の試験。①国が全部持つ工場だけの州の売上は、国の取り分として国庫へ入る（旧＝受け手の一覧が空の枝が国の取り分を 0 にし、全額が商人へ流れた）。
/// ②為替が読む貿易の収支は、基準を取る初回の四半期の分を次の四半期に持ち込まない（旧＝初回に前の値を書かず、次の四半期が 2 四半期分を読んだ）。
/// 盤は試験の中で置く・期待は手の数（エンジンの割りの関数を呼ばない）。事前登録 measurements/m2248_20261224_prereg_sc.txt の G1〜G8。突然変異 scripts/instruments/c348sc/mut_sc.py。</summary>
[Collection("Instruments")]   // 計器の静的な旗を立てる試験が在る
public class StateCutFirstFlowTests
{
    private const double Pay = 100.0;

    private sealed class Board
    {
        public World W = null!; public Region R = null!; public Producer P = null!;
        public Pop Merchant = null!, Owner = null!, Labor = null!;
        public int G;
        private double[] _sav = []; private double _tre, _led, _base, _flow, _mint;
        public void Mark()
        {
            _sav = [.. R.Pops.Select(p => p.Savings.Value)]; _tre = W.Treasury.Value; _led = W.TreasuryLedger[(int)TreasuryCat.StateFactory];
            _base = W.BaseMoney.Value; _flow = W.CumulativeTradeFlow.Value; _mint = W.CumulativeGoldMinted.Value;
        }
        public double Of(Pop p) => p.Savings.Value - _sav[R.Pops.IndexOf(p)];
        public double Others(params Pop[] named) => R.Pops.Where(p => !named.Contains(p)).Sum(p => Math.Abs(Of(p)));
        public double AllPops => R.Pops.Sum(Of);
        public double Tre => W.Treasury.Value - _tre;
        public double Led => W.TreasuryLedger[(int)TreasuryCat.StateFactory] - _led;
        public double Base => W.BaseMoney.Value - _base;
        public double Flow => W.CumulativeTradeFlow.Value - _flow;
        public double Mint => W.CumulativeGoldMinted.Value - _mint;
    }

    /// <summary>1 国の盤：商人・持ち主・働き手が別の層の州に、財 G を作る工場を 1 棟だけ動かす（ほかの作り手は産出 0）。
    /// <paramref name="state"/>＝国の持ち分・<paramref name="rent"/>＝代金のうち賃金でない分・<paramref name="made"/>＝作った量。</summary>
    private static Board Build(double state, double rent, double made = 1.0)
    {
        var s = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        s.Run(2);
        var w = s.World;
        foreach (var r in w.Regions)
        {
            if (r.MerchantPopIndex < 0 || !(r.Pops[r.MerchantPopIndex].Size > 1e-6)) continue;
            var p = r.Producers.FirstOrDefault(x => !x.IsRgo && x.LandShares is null && x.OwnerPopIndex >= 0 && x.LaborPopIndex >= 0 && x.OwnerPopIndex != x.LaborPopIndex
                && x.OwnerPopIndex != r.MerchantPopIndex && x.LaborPopIndex != r.MerchantPopIndex);
            if (p is null) continue;
            foreach (var q in r.Producers) if (q.GoodId == p.GoodId) q.Output = 0;
            var b = new Board { W = w, R = r, P = p, G = p.GoodId, Merchant = r.Pops[r.MerchantPopIndex], Owner = r.Pops[p.OwnerPopIndex], Labor = r.Pops[p.LaborPopIndex] };
            p.Output = made; p.LastInputFill = 1.0; p.RentShare = new Share(rent); p.Scale = 1.0; p.BuiltScale = state;
            foreach (var x in new[] { b.Owner, b.Labor }) if (!(x.Size > 0)) x.Size = 1.0;
            w.SetTreasuryRaw(1000.0);
            return b;
        }
        throw new Xunit.Sdk.XunitException("前提が崩れた：商人・持ち主・働き手が別の層の工場が無い");
    }

    private static double Sell(Board b, string payer)
    {
        switch (payer)
        {
            case "清算所": return InternationalMarket.PaySales((null, null), b.R, b.G, Pay, b.W);
            case "鋳造": return InternationalMarket.PaySales((null, null), b.R, b.G, Pay, b.W, minted: true);
            case "人": return InternationalMarket.PaySales((b.W, [b.Owner]), b.R, b.G, Pay, b.W);
            case "国庫": return InternationalMarket.PaySales((b.W, null), b.R, b.G, Pay, b.W, TreasuryCat.OtherOut);
            default: throw new ArgumentException(payer);
        }
    }

    [Theory]
    [InlineData("清算所", 1, 1)]
    [InlineData("鋳造", 1, 1)]
    [InlineData("人", 1, 1)]
    [InlineData("国庫", 1, 1)]
    [InlineData("清算所", 1, 0)]   // 商人の人数 0（旧＝州の全ての人へ）
    [InlineData("清算所", 3, 1)]   // 国営 3 棟（丸めの塵だけが残る盤）
    public void G1_国が全部持つ工場だけの州の代金は全額が国庫へ入る(string payer, int plants, int merchants)
    {
        var b = Build(1.0, 1.0);
        if (plants == 3)
        {
            b.P.Output = 0.1;
            foreach (double made in new[] { 0.2, 0.3 })
                b.R.Producers.Add(new Producer { GoodId = b.G, OwnerPopIndex = b.P.OwnerPopIndex, LaborPopIndex = b.P.LaborPopIndex, RentShare = new Share(1.0), Scale = 1.0, BuiltScale = 1.0, Output = made });
        }
        if (merchants == 0) b.Merchant.Size = 0;
        b.Owner.SetSavings(500.0);
        b.Mark();
        double moved = Sell(b, payer);
        Assert.Equal(100.0, moved, 9);
        Assert.Equal(0.0, b.Of(b.Merchant), 9);
        Assert.Equal(0.0, b.Others(b.Merchant, b.Owner), 9);
        Assert.Equal(payer == "人" ? -100.0 : 0.0, b.Of(b.Owner), 9);
        Assert.Equal(payer == "国庫" ? 0.0 : 100.0, b.Tre, 9);
        Assert.Equal(100.0, b.Led, 9);   // 区分〈国営工場〉
        Assert.Equal(payer == "鋳造" ? 100.0 : 0.0, b.Mint, 6);
        Assert.Equal(payer == "清算所" ? 100.0 : 0.0, b.Flow, 6);
    }

    [Theory]
    [InlineData(0.6, 1.0, 60.0, 40.0, 0.0)]    // 民間の持ち分が在る
    [InlineData(1.0, 0.5, 50.0, 0.0, 50.0)]    // 賃金の分が在る
    [InlineData(0.6, 0.5, 30.0, 20.0, 50.0)]   // 両方
    public void G2_民間の持ち分か賃金の分が在る州の分け方は変わらない(double state, double rent, double treasury, double owner, double labor)
    {
        var b = Build(state, rent);
        b.Mark();
        Assert.Equal(100.0, Sell(b, "清算所"), 9);
        Assert.Equal(treasury, b.Tre, 9);
        Assert.Equal(owner, b.Of(b.Owner), 9);
        Assert.Equal(labor, b.Of(b.Labor), 9);
        Assert.Equal(0.0, b.Others(b.Owner, b.Labor), 9);
    }

    [Fact]
    public void G3_誰も作らなかった財の代金は全額が商人へ入る()
    {
        var b = Build(1.0, 1.0, made: 0.0);
        b.Mark();
        Assert.Equal(100.0, Sell(b, "清算所"), 9);
        Assert.Equal(100.0, b.Of(b.Merchant), 9);
        Assert.Equal(0.0, b.Others(b.Merchant), 9);
        Assert.Equal(0.0, b.Tre, 9);
    }

    [Theory]
    [InlineData(1.0, 1.0, 1.0)]   // 国営だけ
    [InlineData(0.6, 0.5, 1.0)]   // 民間の持ち分と賃金
    [InlineData(1.0, 1.0, 0.0)]   // 作った量 0
    public void G4_払った額と受けた額の和が合う(double state, double rent, double made)
    {
        var b = Build(state, rent, made);
        b.Mark();
        Assert.Equal(100.0, Sell(b, "清算所"), 9);
        Assert.Equal(100.0, b.Tre + b.AllPops, 9);
        Assert.Equal(100.0, b.Base, 6);
        Assert.Equal(100.0, b.Flow, 6);
    }

    // ---- 貿易の収支の起点 ----

    /// <summary>不換の 1 国。物価は 1 に固定（感応度 0）・為替の速さ 0.2・収支の重み 3＝1 四半期の為替は 1＋0.2×b（b＝その四半期の収支÷名目 GDP×3・b は ±0.2 の内）。</summary>
    private static void Pin(World w)
    {
        Assert.True(w.MonetaryEnabled && w.MoTrendForInstruments <= 1e-9, "前提が崩れた：趨勢の基準がもう置かれている");
        w.Coef.MonetaryPriceSensitivity = 0.0; w.Coef.ExchangeRateSpeed = FractionPerQuarter.FromQuarter(0.2); w.Coef.ExchangeTradeAdjust = 3.0;
        w.OnGoldStandard = false; w.Convertibility = 0; w.FiatInflationPressure = 0;
        Assert.Equal(1.0, w.PriceLevel); Assert.Equal(1.0, w.ExchangeRate); Assert.Equal(0.0, w.CumulativeTradeFlow.Value);
        Assert.True(w.GdpPerMonth.Value > 1.0, "前提が崩れた：名目 GDP が 1 以下");
    }

    private static World FiatWorld()
    {
        var w = new Simulation(new Scenario { Kind = ScenarioKind.Nation, NationConfig = WorldData.ByName("イギリス"), Seed = 1 }, new NullAgent()).World;
        Pin(w);
        return w;
    }

    /// <summary>この四半期の対外の収支を、偏りが b になる額だけ置く（国庫と外の側の移し）。</summary>
    private static void Flow(World w, double b)
    {
        double amt = Math.Abs(b) * w.GdpPerMonth.Value / 3.0, f0 = w.CumulativeTradeFlow.Value;
        if (b > 0) World.Transfer((null, null), (w, null, null), amt, TreasuryCat.OtherIn, toCat: TreasuryCat.OtherIn);
        else if (b < 0) World.Transfer((w, null), (null, null, null), amt, TreasuryCat.OtherOut);
        Assert.Equal(Math.Sign(b) * amt, w.CumulativeTradeFlow.Value - f0, 6);
    }

    private static void Close(World w)
    {
        w.UpdatePriceLevel(w.Coef);
        Assert.Equal(1.0, w.PriceLevel); Assert.Equal(0.0, w.Convertibility);
    }

    [Theory]
    [InlineData(0.05, 0.02, 1.004)]
    [InlineData(-0.05, 0.02, 1.004)]
    [InlineData(0.05, -0.03, 0.994)]
    [InlineData(0.05, 0.0, 1.0)]
    [InlineData(0.15, 0.15, 1.03)]   // 2 四半期分なら 0.30＝±0.2 の留めに当たる盤
    public void G5_初回の次の四半期の為替は自分の四半期の収支だけを読む(double b1, double b2, double want) => TwoQuarters(b1, b2, want);

    [Theory]
    [InlineData(0.0, 0.02, 1.004)]
    [InlineData(0.0, -0.03, 0.994)]
    public void G6_初回の収支が0の盤は変わらない(double b1, double b2, double want) => TwoQuarters(b1, b2, want);

    private static void TwoQuarters(double b1, double b2, double want)
    {
        var w = FiatWorld();
        Flow(w, b1); Close(w);
        Assert.Equal(1.0, w.ExchangeRate);   // 初回は為替を動かさない
        Assert.True(w.MoTrendForInstruments > 1e-9);
        Flow(w, b2); Close(w);
        Assert.Equal(want, w.ExchangeRate, 9);
    }

    [Fact]
    public void G5b_実質GDPが0の四半期の後に基準を置いても次の四半期は自分の収支だけ()
    {
        var w = FiatWorld();
        var saved = w.Regions.SelectMany(r => r.Producers).Select(p => (P: p, p.Output)).ToList();
        foreach (var (p, _) in saved) p.Output = 0;
        Close(w);
        Assert.True(w.MoTrendForInstruments <= 1e-9, "前提が崩れた：実質 GDP 0 で基準が置かれた");
        w.ExchangeRate = 1.0;
        foreach (var (p, o) in saved) p.Output = o;
        Flow(w, 0.05); Close(w);
        Assert.True(w.MoTrendForInstruments > 1e-9); Assert.Equal(1.0, w.ExchangeRate);
        Flow(w, 0.02); Close(w);
        Assert.Equal(1.004, w.ExchangeRate, 9);
    }

    [Theory]
    [InlineData(true)]    // 開幕の国＝初回は助走の中
    [InlineData(false)]   // 途中で建国した国＝初回が試合の中
    public void G7_計器の為替の偏りはエンジンの為替の動きと合う(bool firstInWarmup)
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_scfx_" + Guid.NewGuid().ToString("N"));
        var sim = new MultiNationSim([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain()], 1789UL, _ => new NullAgent()) { DiplomacyFrozen = true };
        var w = sim.Nations[0].World;
        Pin(w);
        Instruments.Configure(dir, "*");
        try
        {
            Instruments.Phase(sim, 1789UL, "open");
            w.WarmupFrozen = firstInWarmup;
            Flow(w, 0.05); Close(w);
            w.WarmupFrozen = false;
            Flow(w, 0.02); Close(w);
            Instruments.Quarter(sim, 1789UL, 3);
        }
        finally { Instruments.Close(sim); Instruments.Configure(null, null); }
        try
        {
            var t = File.ReadAllLines(Path.Combine(dir, "s4cost_s1789.tsv")).Select(l => l.Split('\t')).ToArray();
            int C(string n) { int i = Array.IndexOf(t[0], n); Assert.True(i >= 0, "列が無い " + n); return i; }
            double V(string n) => double.Parse(t[1][C(n)], System.Globalization.CultureInfo.InvariantCulture);   // 先頭の国＝盤を置いた国
            Assert.Equal("フランス", t[1][C("nation")]);
            Assert.Equal(1.0, V("fxBiasObs"));
            Assert.Equal(0.02, V("fxBiasMeanRaw"), 9);
            Assert.Equal((w.ExchangeRate - 1.0) / 0.2, V("fxBiasMeanRaw"), 9);
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }

    [Theory]
    [InlineData(1.0, 0.0)]     // 国営が作った＝商人の側へ回る額は 0
    [InlineData(0.0, 100.0)]   // 誰も作らなかった＝全額が商人の側（人数 0 なので州の人）へ
    public void G8_計器pay_sは国の取り分を引いた額を数える(double made, double want)
    {
        bool saved = Instruments.On;
        var b = Build(1.0, 1.0, made);
        b.Merchant.Size = 0;
        Instruments.On = true;
        try
        {
            b.W.DiagPay = null;
            Sell(b, "清算所");
            Assert.Equal(1.0, b.W.DiagPay![PayDiag.FixHit]);
            Assert.Equal(want, b.W.DiagPay[PayDiag.FixHit + 1], 9);
            Assert.Equal(0.0, b.W.DiagPay[PayDiag.ClearUnmoved]);
        }
        finally { Instruments.On = saved; }
    }
}
