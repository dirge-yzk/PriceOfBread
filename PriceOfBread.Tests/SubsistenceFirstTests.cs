using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2104) c315ss 自給を先に（台帳 A114・設計 D:/PoB_work/spare_1205/root1218_t3_bread3.md §4-1 の試験 1〜12 と添え書き 1・2・6）の単体の機構の試験。
/// 事前登録 measurements/m2104_20261220_prereg_ss.txt §3-1（S1〜S13）。盤面は英国の開幕の単一の州を試験の中で置く（在庫と貯蓄は十分・値段は参照価格）。
/// 期待は製法の表を手のリテラルで組む（パン＝麦 1.25〔(2161) c330r2 の 0.25 刻み・旧 1.3〕×農の口 0.4＋パン焼き 0.25＋粉ひき 0.05×1.0・米 0.88・他 0.4・主食の必要 0.55・0.20・0.25・0.06・0.04）＝エンジンの関数を呼ばない。
/// 観測：取った量 T＝能力の後×(人数÷頭数の控え−1)（農業労働の行は頭数の配りが 1・能力と頭数を同じ比で減らす）・余り F＝作物の市場の作った量−作り手の行の産出の和・
/// 農家の市場の必要＝計器 FdDiag の市場の必要−農家以外の層の必要の和。突然変異の表は measurements/m2104_20261220_mut_ss.tsv。</summary>
[Collection("Instruments")]
public class SubsistenceFirstTests
{
    static readonly int[] St = [Catalog.BreadId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
    static readonly int[] Crop = [Catalog.WheatId, Catalog.RiceId, Catalog.VegetableId, Catalog.PotatoId, Catalog.MaizeId];
    static readonly double[] Need = [0.55, 0.20, 0.25, 0.06, 0.04];
    static readonly double[] Q = [1.25 * 0.4, 0.88, 0.4, 0.4, 0.4];
    static readonly double[] Cv = [0.25 + 0.05 * 1.0, 0, 0, 0, 0];
    static readonly double[] Y = [1.25, 1, 1, 1, 1];

    sealed class Res
    {
        public World W = null!; public Region R = null!; public int Fi = -1;
        public double T, Alpha, Eaten, FarmerM, Lstar, H, HHat, Size, N, Fill;
        public double[] F = new double[5], Np = new double[5], E = new double[5]; public bool[] K = new bool[5];
    }

    static bool HumanFarm(Producer s) => s.GoodId == Catalog.FarmLaborId && s.RecipeName.Length == 0 && s.Inputs.Count == 0;
    static int Farmer(Region r) { foreach (var s in r.Producers) if (HumanFarm(s) && !s.Bankrupt) return s.LaborPopIndex; return -1; }
    static bool Live(Region r, Producer s)
        => !(s.Scale == 0 && s.Output == 0 && !s.Bankrupt && s.BuiltScale <= 1e-9 && s.ConstructionLeft <= 0 && s.SiteRow < 0 && Discovery.Gate(r, s) == 0);

    static (World W, Region R) Board(double harvest, double land, Action<Region>? setup)
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        var r = w.Region;
        r.HarvestFactor = harvest; r.WeatherBandFactor = 1.0;
        double rural = r.Pops.Where(p => !p.IsUrban).Sum(p => p.Size);
        r.ArableLand = land >= 1.0 ? 1e9 : rural * Math.Pow(land, 1.0 / w.Coef.LandDiminishExponent);
        foreach (var p in r.Pops) p.SetSavings(1e12);
        foreach (var g in St) { r.Markets[g].Price = Catalog.RefPrices[g]; r.Markets[g].Stock = 1e9; }
        setup?.Invoke(r);
        return (w, r);
    }

    /// <summary>1 か月だけ回し、手の式と観測を組む。</summary>
    static Res Month(double harvest = 1.0, double land = 1.0, Action<Region>? setup = null, Bank? bank = null, bool useBank = true, Func<World, Region, double>? before = null)
    {
        bool saved = Instruments.On;
        Instruments.On = true;
        try
        {
            var (w, r) = Board(harvest, land, setup);
            var x = new Res { W = w, R = r };
            int ng = r.Markets.Length;
            var gate = new double[ng];
            Discovery.GoodGates(r, gate, ng, w.WorldDiscovered ?? r.Discovered);
            double rural = r.Pops.Where(p => !p.IsUrban).Sum(p => p.Size);
            double lf = Territory.LandFactor(r, rural, w.Coef);
            if (land < 1.0) Assert.True(Math.Abs(lf - land) <= 1e-12, $"前提：土地の逓減 {lf}");
            x.H = harvest * lf; x.HHat = Math.Min(x.H, 1.0);
            x.Fi = Farmer(r);
            Assert.True(x.Fi >= 0, "前提：農家の層が無い");
            x.Size = r.Pops[x.Fi].Size;
            double eAll = 0, eK = 0;
            for (int j = 0; j < 5; j++)
            {
                x.E[j] = Need[j] * gate[St[j]];
                x.K[j] = r.Producers.Any(s => s.GoodId == Crop[j] && Live(r, s));
                eAll += x.E[j]; if (x.K[j]) eK += x.E[j];
            }
            x.Fill = eK > 0 ? eAll / eK : 0;
            x.N = eAll * x.Size;
            for (int j = 0; j < 5; j++) { x.Np[j] = x.K[j] ? x.E[j] * x.Fill * x.Size : 0; x.Lstar += x.Np[j] * (Q[j] + Cv[j] * x.HHat); }
            before?.Invoke(w, r);
            EconomyStep.Run(r, w.Coef, 1.0, useBank ? (bank ?? w.Bank) : null, w);
            var f = r.Pops[x.Fi];
            x.Alpha = f.SubsistenceShare;
            x.Eaten = r.LastSubsistenceOutput;
            foreach (var s in r.Producers)
                if (HumanFarm(s) && !s.Bankrupt && s.LaborPopIndex == x.Fi && s.HeadsLastMonth > 0) x.T += s.Capacity * (f.Size / s.HeadsLastMonth - 1.0);
            for (int j = 0; j < 5; j++)
            {
                if (j > 0 && Crop[j] == Crop[0]) continue;
                // 作り手の行の作った量＝投入なしは産出・投入ありは産出×その月の届いた比（MadeOutput）
                x.F[j] = r.Markets[Crop[j]].LastProduced - r.Producers.Where(s => s.GoodId == Crop[j]).Sum(s => s.Inputs.Count == 0 ? s.Output : s.MadeOutput);
            }
            var d = Instruments.FdDiagOf(r)!;
            double others = 0;
            for (int i = 0; i < r.Pops.Count; i++) if (i != x.Fi) for (int j = 0; j < 5; j++) others += x.E[j] * r.Pops[i].Size;
            x.FarmerM = d.MarketNeed - others;
            return x;
        }
        finally { Instruments.On = saved; }
    }

    /// <summary>作業の欄（スレッドの Scratch）の食の 2 段の頭の層ごとの市場の必要 M（読むだけ・同じスレッドで直前に回した Run の値）。</summary>
    static double[] F2M()
    {
        const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance;
        var sc = typeof(EconomyStep).GetField("_scratch", all)!.GetValue(null)!;
        return (double[])sc.GetType().GetField("F2M", all)!.GetValue(sc)!;
    }

    static void Rel(double expect, double got, double tol, string what)
        => Assert.True(Math.Abs(got - expect) <= tol * Math.Max(1.0, Math.Abs(expect)), $"{what}：期待 {expect:R}・実際 {got:R}");

    [Fact]
    public void S1_平年は取った量が要る労働で割合1_余り0_市場の必要0()
    {
        var x = Month(1.0);
        Assert.True(x.Lstar > 0 && x.K[0], "前提：麦の行のある州");
        Assert.Equal(1.0, x.Alpha);
        Rel(x.Lstar, x.T, 1e-9, "取った量");
        Rel(x.N, x.Eaten, 1e-12, "食べた量");
        for (int j = 0; j < 5; j++) Rel(0.0, x.F[j], 1e-9, $"余り {j}");
        Rel(0.0, x.FarmerM, 1e-9, "農家の市場の必要");
    }

    [Fact]
    public void S2_米の行の無い州は作れる主食で籠を埋め_食べた量は必要に等しい()
    {
        var x = Month(1.0, setup: r => r.Producers.RemoveAll(s => s.GoodId == Catalog.RiceId));
        Assert.False(x.K[1]);
        Assert.True(x.Fill > 1.0, "前提：作れない主食がある");
        Rel(x.N, x.Eaten, 1e-12, "食べた量の和");
        Rel(0.0, x.FarmerM, 1e-9, "農家の市場の必要");
        Rel(x.Lstar, x.T, 1e-9, "取った量");
        Rel(0.0, F2M()[x.Fi], 1e-9, "食の 2 段の頭の市場の必要 M（層の和の 1 行）");
    }

    [Fact]
    public void S3_不作は畑の時間が平年のまま_変換は食べる分だけ_足りない分を市場で買う()
    {
        var x = Month(0.5);
        double t = 0; for (int j = 0; j < 5; j++) t += x.Np[j] * (Q[j] + 0.5 * Cv[j]);
        Rel(t, x.T, 1e-9, "取った量");
        Assert.Equal(1.0, x.Alpha);
        Rel(0.5 * x.N, x.Eaten, 1e-12, "食べた量");
        Rel(0.5 * x.N, x.FarmerM, 1e-9, "農家の市場の必要");
        for (int j = 0; j < 5; j++) Rel(0.0, x.F[j], 1e-9, $"余り {j}");
    }

    [Fact]
    public void S4_土地の逓減だけでも不作と同じ形()
    {
        var x = Month(1.0, land: 0.6);
        double t = 0; for (int j = 0; j < 5; j++) t += x.Np[j] * (Q[j] + 0.6 * Cv[j]);
        Rel(t, x.T, 1e-9, "取った量");
        Rel(0.6 * x.N, x.Eaten, 1e-12, "食べた量");
        Rel(0.4 * x.N, x.FarmerM, 1e-9, "農家の市場の必要");
    }

    [Fact]
    public void S5_豊作は平年と同じ時間で必要を食べ_余りを市場へ出す()
    {
        var n = Month(1.0);
        var x = Month(1.3);
        Rel(n.T, x.T, 1e-12, "取った量（平年と同じ）");
        Rel(x.N, x.Eaten, 1e-12, "食べた量");
        Rel(0.0, x.FarmerM, 1e-9, "農家の市場の必要");
        Rel(1.25 * 0.3 * x.Np[0], x.F[0], 1e-9, "麦の余り");
        for (int j = 1; j < 5; j++) Rel(0.3 * x.Np[j], x.F[j], 1e-9, $"余り {j}");
        Assert.True(x.F[0] > 0, "前提：麦の余りが出る");
    }

    static double TotalMoney(World w) { double m = w.Treasury.Value; foreach (var p in w.AllPops()) m += p.Savings.Value; return m; }

    [Fact]
    public void S6_余りの代金は作り手の行と農家の層で分けて和が売上_お金は湧かず消えない()
    {
        Assert.Equal(1.0, EconomyStep.SalesShare(3.0, 3.0));
        double q = 7.0, f = 3.0, rev = 11.0;
        Rel(rev, rev * (q / (q + f)) + rev * EconomyStep.SalesShare(f, q + f), 1e-15, "行と農家の和");
        Assert.Equal(1.0, EconomyStep.SalesShare(1e-12, 1e-12));   // (2133) c322sd 和が正なら塵でも F÷和（旧の 1e-9 の崖を消した・旧は 0）
        Assert.Equal(0.0, EconomyStep.SalesShare(0.0, 0.0));   // 和が 0 は 0（売上は商人へ・旧の性質のうち新しい規則でも成り立つ物）
        double m0 = 0, m1 = 0;
        var x = Month(1.3, useBank: false, before: (w, r) => { m0 = TotalMoney(w); return 0; });
        m1 = TotalMoney(x.W);
        Assert.True(x.F[0] > 0, "前提：余りが出る");
        Rel(m0, m1, 1e-12, "国のお金の和");
    }

    /// <summary>(2307) c360mr 商人の荷と、作り手の行と、豊作の余りが同じ月に混ざる盤：麦の在庫の 4 分の 1 が商人の物の月と、全て作り手の物の月を比べる（分けは月の終わりなので、売れた量と値段は同じ）。
    /// 商人＝売り上げ×商人の量÷(在庫＋作った量)、残りを行と余りが作った量の比で受ける。全ての層と国庫の受け取りの和は同じ＝買い手の払い。</summary>
    [Fact]
    public void S6c_商人の荷と余りが混ざる月_商人と行と余りの和が買い手の払い()
    {
        static double All(World w, Region r) { double s = 0; foreach (var p in r.Pops) s += p.EarnedPerMonth.Value; foreach (double v in r.StateSpent) s -= v; return s; }
        const int wheat = Catalog.WheatId;
        Res Run(double share) => Month(1.3, before: (w, r) => { r.Markets[wheat].Stock = 1e5; r.Markets[wheat].MerchantShare = new Share(share); return 0; });
        var a = Run(0); var b = Run(0.25); var m = b.R.Markets[wheat];
        double made = m.LastProduced, f = b.F[0], rev = m.LastSold * m.Price, cut = rev * (0.25 * m.PrevStock / (m.PrevStock + made));
        Assert.True(f > 0.01 * made && f < made && cut > 0.01 * rev, $"前提：余り {f}・作った量 {made}・商人の分 {cut}・売り上げ {rev}");
        Assert.Equal(a.R.Markets[wheat].LastSold, m.LastSold); Assert.Equal(a.R.Markets[wheat].Price, m.Price);
        double Rows(Res x) => x.R.Producers.Where(s => s.GoodId == wheat).Sum(s => s.LastRevenue);
        Rel(rev * (made - f) / made, Rows(a), 1e-9, "割合 0：作り手の行"); Rel((rev - cut) * (made - f) / made, Rows(b), 1e-9, "割合 1/4：作り手の行");
        double Mer(Res x) => x.R.MerchantPop!.EarnedPerMonth.Value;
        Assert.True(Math.Abs(Mer(b) - Mer(a) - cut) <= 1e-9 * Mer(b), $"商人 {Mer(b) - Mer(a):R}（{cut:R}）");
        Assert.True(Math.Abs(All(b.W, b.R) - All(a.W, a.R)) <= 1e-9 * cut, $"受け取りの和 {All(b.W, b.R):R}（{All(a.W, a.R):R}）");
    }

    [Fact]
    public void S6b_眠りの麦の行しか無い州ではパンは自給に入らず余りも出ない()
    {
        var x = Month(1.3, setup: r =>
        {
            int row = r.Discovered is null ? 0 : Array.IndexOf(r.Discovered, false);   // 発見の表が無い州は全ての行が未発見（Discovery.Known）
            Assert.True(row >= 0, "前提：未発見の行がある");
            foreach (var s in r.Producers.Where(s => s.GoodId == Catalog.WheatId)) { s.Scale = 0; s.Output = 0; s.BuiltScale = 0; s.ConstructionLeft = 0; s.OpenedByRow = row; }
        });
        Assert.False(x.K[0], "前提：麦の行が眠り");
        Rel(0.0, x.F[0], 1e-9, "麦の余り");
        Rel(x.Lstar, x.T, 1e-9, "取った量（パンを除いた籠）");
        Rel(x.N, x.Eaten, 1e-12, "食べた量（作れる主食で埋める）");
    }

    [Fact]
    public void S7_豊作かつ労働不足は割合が能力の分だけ()
    {
        var a = Month(1.3);
        double c0 = a.R.Producers.Where(s => HumanFarm(s) && s.LaborPopIndex == a.Fi).Sum(s => s.Capacity) + a.T;   // 取る前の能力
        double m = 1.0 - a.Lstar / (2.0 * c0);
        var x = Month(1.3, setup: r => r.Pops[Farmer(r)].MilitiaShare = new Share(m));
        Rel(0.5, x.Alpha, 1e-9, "割合");
        Rel(0.5 * x.N, x.Eaten, 1e-9, "食べた量");
        Rel(0.5 * x.N, x.FarmerM, 1e-9, "農家の市場の必要");
        Rel(0.5 * 0.3 * x.Np[0] * 1.25, x.F[0], 1e-9, "麦の余り");
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(1.0)]
    [InlineData(1.3)]
    public void S8_帳の一致_取れた作物と食べた量から組んだ労働が取った量に等しい(double h)
    {
        var x = Month(h);
        double lab = 0;
        for (int j = 0; j < 5; j++)
        {
            if (!x.K[j]) continue;
            double eaten = x.Alpha * x.Np[j] * x.HHat;              // 食べた量（主食の単位）
            double crop = eaten * Y[j] + x.F[j];                     // 取れた作物（作物の単位）＝食べた分の作物＋市場へ出た余り
            lab += crop / x.H * Q[j] / Y[j] + eaten * Cv[j];        // 畑＝取れた作物÷h×作物 1 単位の労働・変換＝食べたパン×変換の労働
        }
        Rel(lab, x.T, 1e-9, "帳");
    }

    [Fact]
    public void S9_食べた量を4か所が同じに読む_値の記帳に財ごとの切りが無い()
    {
        var x = Month(1.3, setup: r => r.Producers.RemoveAll(s => s.GoodId == Catalog.RiceId));
        Assert.True(x.Fill > 1.0, "前提：作れる主食の食べた量が必要を超える財がある");
        Rel(x.N - x.FarmerM, x.Eaten, 1e-9, "LastSubsistenceOutput＝N−M");
        // 単価は州の安い食の単価＝在庫が十分な盤面では主食の最も安い買い値（店の取り分込み）
        double v = 0, unit = St.Min(g => x.R.Markets[g].Price) * (x.R.MerchantPopIndex >= 0 ? 1.0 + x.W.Coef.MerchantMargin : 1.0);
        for (int j = 0; j < 5; j++) v += x.Alpha * x.Np[j] * x.HHat * unit;
        Rel(v, x.R.Pops[x.Fi].SubsistenceValuePerMonth.Value, 1e-9, "自給の値");
    }

    [Fact]
    public void S10_農業労働の失業は作った量と取った量を分母にする()
    {
        var x = Month(1.0);
        var m = x.R.Markets[Catalog.FarmLaborId];
        double u = (m.LastProduced - m.LastSold) / (m.LastProduced + x.T);
        Assert.True(x.T > 0 && m.LastProduced > 0, "前提");
        Rel(Math.Clamp(u, 0.0, 1.0), x.R.Pops[x.Fi].UnemploymentRate.Value, 1e-12, "失業");
    }

    [Theory]
    [InlineData("size0")]
    [InlineData("cap0")]
    [InlineData("h0")]
    [InlineData("ek0")]
    public void S11_端の盤面で数でない値が出ない(string kind)
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        var r = w.Region;
        r.ArableLand = 1e9; r.WeatherBandFactor = 1.0; r.HarvestFactor = kind == "h0" ? 0.0 : 1.0;
        int fi = Farmer(r);
        if (kind == "size0") r.Pops[fi].Size = 0;
        if (kind == "cap0") r.Pops[fi].MilitiaShare = new Share(1.0);
        if (kind == "ek0") r.Producers.RemoveAll(s => Crop.Contains(s.GoodId));
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        var f = r.Pops[fi];
        foreach (var v in new[] { f.SubsistenceShare, r.LastSubsistenceOutput, f.UnemploymentRate.Value, f.FoodMet, f.FoodNeed, f.EarnedPerMonth.Value, f.LastEarnedPerMonth.Value, f.SubsistenceValuePerMonth.Value })
            Assert.True(double.IsFinite(v), $"{kind}：数でない値 {v}");
        foreach (var s in r.Producers) Assert.True(double.IsFinite(s.Capacity) && double.IsFinite(s.Output) && double.IsFinite(s.HeadsLastMonth), $"{kind}：作り手の値が数でない");
        Assert.InRange(f.SubsistenceShare, 0.0, 1.0);
        if (kind is "ek0" or "size0") Assert.Equal(0.0, f.SubsistenceShare);   // L*＝0 なら α＝0
    }

    static (long, long, long) Print(MultiNationSim s)
        => (BitConverter.DoubleToInt64Bits(s.Nations.Sum(n => n.World.TotalPopulation)), BitConverter.DoubleToInt64Bits(s.Nations.Sum(n => n.World.TotalMoney.Value)),
            BitConverter.DoubleToInt64Bits(s.Nations.Sum(n => n.World.Regions.Sum(rg => rg.LastSubsistenceOutput))));

    [Fact]
    public void S12_同じ種でビット単位で同じ_セーブして読み直した次の四半期も同じ()
    {
        MultiNationSim Mk() => new([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789UL) { DiplomacyFrozen = true };
        var a = Mk(); a.StepQuarter(); a.StepQuarter();
        var b = Mk(); b.StepQuarter(); b.StepQuarter();
        Assert.Equal(Print(a), Print(b));
        var c = Mk(); c.StepQuarter();
        using var ms = new System.IO.MemoryStream();
        SaveGame.Save(c, ms); ms.Position = 0;
        var d = SaveGame.Load(ms); d.StepQuarter();
        Assert.Equal(Print(a), Print(d));
    }

    /// <summary>添え書き 1：民兵の割合を 1 段上げた月に、農業労働の行の産出が能力（取った後）を超える量（重なり）は 0.85×Δ（寄せの速さ 0.15）＝自給の無い作り（親）と同じ量。
    /// 取る量 L* は民兵の割合を読まない（2 か月で同じ）ので、取った後の能力の落ち Δ は取る前の能力の落ちに等しい。前の月の産出を能力（取った後）に置き、農業労働の値段を十分に高く（採算 1）置く。
    /// 突然変異 M16（前の月の産出も同じ比で直す＝第 2 版の寄せ）で赤。</summary>
    [Fact]
    public void S13_重なりは自給の無い作りと同じ085Δ()
    {
        var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;
        var r = w.Region;
        r.ArableLand = 1e9; r.WeatherBandFactor = 1.0; r.HarvestFactor = 1.0;
        foreach (var p in r.Pops) p.SetSavings(1e12);
        int fi = Farmer(r);
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        var rows = r.Producers.Where(s => HumanFarm(s) && s.LaborPopIndex == fi).ToList();
        Assert.Single(rows);
        var row = rows[0];
        double c1 = row.Capacity, t1 = c1 * (r.Pops[fi].Size / row.HeadsLastMonth - 1.0);
        row.Output = c1;
        var m = r.Markets[Catalog.FarmLaborId];
        m.Price = 1e9;
        r.Pops[fi].MilitiaShare = new Share(0.1);
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        double c2 = row.Capacity, t2 = c2 * (r.Pops[fi].Size / row.HeadsLastMonth - 1.0);
        Assert.True(t1 > 0 && c1 - c2 > 0, $"前提：取った量 {t1}・能力の落ち {c1 - c2}");
        Rel(t1, t2, 1e-9, "取った量は民兵の割合を読まない");
        Rel(0.85 * (c1 - c2), row.Output - c2, 1e-9, "重なり＝0.85×Δ");
    }
}
