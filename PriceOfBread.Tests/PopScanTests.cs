using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// 州×POP の走査のまとめ（2026-10-15 (351)・案 A・結果を変えない）の番人。期待値は各試験の中の素の入れ子の <c>foreach</c>・旧の式の写しから作る（実装の列挙・窓を通さない）。
/// ・名前のある集合（国家会計の集合）が旧の入れ子の走査と同じ列を返す。
/// ・窓（<see cref="PopWindow"/>）の中は使い回し・外は求め直し。使い回す和は求め直しと 1 ビットも違わない。
/// ・課税の走査（<see cref="Fiscal.TaxScan"/>）の並行の列は POP の一覧と同じ並びで対になる（添字合わせが構造で消えた）。
/// ・州の価格水準の 1 周の求め方は旧の 2 周の式とビット一致。払い手の保有の合計を渡す移し方は、渡さない移し方とビット一致。
/// </summary>
public class PopScanTests
{
    private static World Britain() => new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World;

    [Fact]
    public void 国家会計の走査は絞らず全ての州の全てのPOPを並びのまま返す()
    {
        var w = Britain();
        Assert.True(w.Regions.Count >= 3, "前提が崩れた：州が足りない");
        var all = new List<(Region, Pop)>();
        foreach (var r in w.Regions)
            foreach (var p in r.Pops) all.Add((r, p));   // 期待値＝素の入れ子の走査
        Assert.True(all.Count > 0);
        var gotAll = new List<(Region, Pop)>(); foreach (var (r, p) in w.AllPopsWithRegion()) gotAll.Add((r, p));
        Assert.Equal(all.Count, gotAll.Count);
        for (int i = 0; i < all.Count; i++) { Assert.Same(all[i].Item1, gotAll[i].Item1); Assert.Same(all[i].Item2, gotAll[i].Item2); }
        Assert.Equal(all.Select(x => x.Item2), w.AllPops());   // 旧の入口 AllPops も同じ列
    }

    /// <summary>建国時の州の数（<see cref="World.FoundingActiveProvinces"/>＝残余国判定の分母）は、建国の時点の植民地でない州の数に等しい。
    /// ((559) gc2 は州の稼働の判定を外す前提として、全 61 国の州が全て稼働中であることもここで見ていた。(568) gc3 で稼働の状態の読み手が 0 になったので、その前提の側は消えた。)
    /// ⚠突然変異「建国時の数を 1 つ減らす」で赤。</summary>
    [Fact]
    public void 全61国の建国時の州の数は植民地でない州の数()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789, _ => new UtilityAgent());
        Assert.True(sim.Nations.Count >= 50, "前提が崩れた：国が少ない");
        foreach (var n in sim.Nations)
            Assert.Equal(n.World.Regions.Count(r => r.Tier != RegionTier.Colonial), n.World.FoundingActiveProvinces);   // 建国時の州＝植民地の州は後から足される
    }

    [Fact]
    public void 窓の外は毎回求め直し窓の中は使い回す()
    {
        var w = Britain();
        var pop = w.Regions[0].Pops[0];
        double t0 = w.TotalPopulation, s0 = w.SoldierSizeK();
        bool old = PopWindow.Verify; PopWindow.Verify = false;   // この試験は窓の前提（窓の中で POP を書かない）をわざと破って使い回しを見る＝番人（環境変数で既定が真になる）を切る
        w.PopSums = new PopWindow();
        try
        {
            Assert.Equal(t0, w.TotalPopulation);   // 窓の初回＝求めた値
            pop.Size += 5;
            Assert.Equal(t0, w.TotalPopulation);   // 窓の中＝使い回し（窓の中で POP を書かないのが前提）
            Assert.Equal(s0, w.SoldierSizeK());
        }
        finally { w.PopSums = null; PopWindow.Verify = old; }
        double expect = 0; foreach (var r in w.Regions) { double s = 0; foreach (var p in r.Pops) s += p.Size; expect += s; }   // 素の入れ子（州ごとの和を州の並びで）
        Assert.Equal(expect, w.TotalPopulation);   // 窓の外＝求め直し（書き換えた分が入る）
        Assert.Equal(t0 + 5, w.TotalPopulation, 9);
    }

    [Fact]
    public void 窓の中の和は求め直しと一致し立場の土台の写しは使い回しを壊さない()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            var freshBlocs = InterestGroups.Blocs(w);
            var freshBuild = PolicyPreferences.Build(w);
            w.PopSums = new PopWindow();
            try
            {
                for (int k = 0; k < 3; k++)   // 2 回目以降は使い回し。立場の土台は呼び手が正規化で書き換える＝写しを渡さないと 2 回目が割れる
                {
                    var blocs = InterestGroups.Blocs(w);
                    Assert.Equal(freshBlocs.Traditional, blocs.Traditional); Assert.Equal(freshBlocs.Modern, blocs.Modern); Assert.Equal(freshBlocs.Mass, blocs.Mass);
                    var e = PolicyPreferences.Build(w);
                    Assert.Equal(freshBuild.Wealth, e.Wealth); Assert.Equal(freshBuild.Rent, e.Rent); Assert.Equal(freshBuild.Income, e.Income);
                    Assert.Equal(freshBuild.Poll, e.Poll); Assert.Equal(freshBuild.Old, e.Old); Assert.Equal(freshBuild.Power, e.Power);
                    Assert.Equal(freshBuild.StateRevenue, e.StateRevenue);
                }
            }
            finally { w.PopSums = null; }
        }
    }

    [Fact]
    public void 番人は使い回しが求め直しと1ビットでも違えば止める()
    {
        PopWindow.Check("同じ", 1.5, 1.5);
        PopWindow.Check("同じ(NaN)", double.NaN, double.NaN);
        Assert.Throws<InvalidOperationException>(() => PopWindow.Check("違う", 1.0, System.BitConverter.Int64BitsToDouble(System.BitConverter.DoubleToInt64Bits(1.0) + 1)));
        var w = Britain();
        bool old = PopWindow.Verify; PopWindow.Verify = true;
        w.PopSums = new PopWindow();
        try
        {
            _ = w.TotalPopulation;                                 // 初回
            w.Regions[0].Pops[0].Size += 1;                        // 窓の中で POP が動いた（してはならない書き込み）
            Assert.Throws<InvalidOperationException>(() => w.TotalPopulation);
        }
        finally { w.PopSums = null; PopWindow.Verify = old; }
    }

    /// <summary>四半期首の窓は QuarterStart の中だけ。番人を立てて数四半期回しても使い回しは求め直しと一致し（窓の中で POP を書く段が無い）、窓は閉じて出てくる。</summary>
    [Fact]
    public void 四半期首の窓の中でPOPは動かず窓は閉じて出てくる()
    {
        bool old = PopWindow.Verify; PopWindow.Verify = true;
        try
        {
            // 総選挙の公示への AI の答え（議会の段の中の World.ResolveElection＝国庫→有権者の貯蓄）が窓の中に入ると、この番人が止まる（窓の位置の回帰の番人・2026-10-15 (351) の canary で実際に踏んだ）
            var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("プロイセン")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
            int calls0 = sim.Nations.Sum(n => n.World.ElectionCalls);
            for (int q = 0; q < 12; q++)
            {
                foreach (var n in sim.Nations) n.World.QuartersSinceElection = n.World.Coef.ElectionIntervalQuarters - 2;   // 毎四半期、次の議会の段（QuartersSinceElection++ の直後に ＝間隔−1 を見る）で総選挙の公示が立つ（AI の答えが国庫→有権者の貯蓄を動かす）
                sim.StepQuarter();
                foreach (var n in sim.Nations) Assert.Null(n.World.PopSums);
            }
            Assert.True(sim.Nations.Sum(n => n.World.ElectionCalls) > calls0, "前提が崩れた：公示が立っていない");
        }
        finally { PopWindow.Verify = old; }
    }

    /// <summary>★(352) 反証役〔pu v〕低：走査の途中で州または POP の一覧の数が変わったら、黙って飛ばさず落ちる（旧の入れ子の foreach は List の版の検査で落ちた）。
    /// 期待＝例外（手で 1 件を消して作る）。</summary>
    [Fact]
    public void 走査の途中で一覧の数が変わると落ちる()
    {
        var w = Britain();
        Assert.True(w.Regions[0].Pops.Count >= 2, "前提が崩れた：州の POP が足りない");
        Assert.Throws<InvalidOperationException>(() => { foreach (var (r, _) in w.AllPopsWithRegion()) r.Pops.RemoveAt(r.Pops.Count - 1); });
        var w2 = Britain();
        Assert.True(w2.Regions.Count >= 2, "前提が崩れた：州が足りない");
        Assert.Throws<InvalidOperationException>(() => { foreach (var _ in w2.AllPopsWithRegion()) w2.Regions.RemoveAt(w2.Regions.Count - 1); });
    }

    /// <summary>★(352) 反証役〔pu v〕低：取り立ての番人は動かす額が決まった後＝窓の中でも 0 しか動かさない呼びは止めない（他の書き込み口と同じ形）。</summary>
    [Fact]
    public void 番人は窓の中でも何も動かさない取り立てを止めない()
    {
        var w = Britain();
        var pops = w.Regions[0].Pops;
        bool old = PopWindow.Verify; PopWindow.Verify = true;
        try
        {
            w.PopSums = new PopWindow();
            Assert.Equal(0.0, Pop.Take(pops, 0.0));
            Assert.Equal(0.0, Pop.Take(pops, 1.0, new List<double>(new double[pops.Count])));
            Assert.Throws<InvalidOperationException>(() => Pop.Take(pops, 1.0));
        }
        finally { w.PopSums = null; PopWindow.Verify = old; }
    }

    /// <summary>番人（POB_POPSCAN_VERIFY）は窓の中の POP への書き込みを、読みの照合を待たずに**書いた段で**止める。窓の外では書ける・窓を閉じれば開いた数は元に戻る。
    /// （議会の段の総選挙の公示への AI の答え〔国庫→有権者の貯蓄〕を窓に入れた最初の木を、canary が軌道の変化で見つけた＝同じ形の書き込みを窓の中で見つける番人。）</summary>
    [Fact]
    public void 番人は窓の中のPOPへの書き込みを書いた段で止める()
    {
        var w = Britain();
        var pops = w.Regions[0].Pops;
        bool old = PopWindow.Verify; PopWindow.Verify = true;
        int open0 = PopWindow.Open;
        try
        {
            Assert.Equal(0.0, Pop.Distribute(pops, 1.0));                 // 窓の外は書ける
            w.PopSums = new PopWindow();
            Assert.Equal(open0 + 1, PopWindow.Open);
            Assert.Throws<InvalidOperationException>(() => Pop.Distribute(pops, 1.0));
            Assert.Throws<InvalidOperationException>(() => Pop.Take(pops, 1.0));
            Assert.Throws<InvalidOperationException>(() => w.KillPops(pops, null, 1.0, violent: true));
            Assert.Throws<InvalidOperationException>(() => pops[0].SettleMonth());
            Assert.Throws<InvalidOperationException>(() => World.Transfer((w, null), (w, pops, null), 1.0, TreasuryCat.OtherOut));
            w.PopSums = new PopWindow();                                  // 開き直しても数は増えない（開いている窓は 1 つ）
            Assert.Equal(open0 + 1, PopWindow.Open);
            w.PopSums = null;
            Assert.Equal(open0, PopWindow.Open);
            Assert.Equal(0.0, Pop.Distribute(pops, 1.0));                 // 閉じれば書ける
        }
        finally { w.PopSums = null; PopWindow.Verify = old; }
    }

    [Fact]
    public void 課税の走査の並行の列はPOPの一覧と同じ並びで対になる()
    {
        var w = Britain();
        var c = w.Coef;
        c.PrivilegeTaxDiscount = new Share(0.5);
        c.TaxConsentWeight = 0.5;
        w.ColonialSuffrage = ColonialSuffrageLaw.OwnNationals; w.MigrantNativeSuffrage = MigrantNativeSuffrageLaw.None;
        Assert.True(w.Regions.Count >= 3);
        for (int i = 0; i < w.Regions.Count; i++) { w.Regions[i].Rule = [0.1 + 0.1 * i, 0.3 + 0.05 * i, 0.2, 0.0]; w.Regions[i].AdminFill = 1.0; }   // 州ごとに届き方が違う（官僚の役務は満額＝★(408) 旗 1 の項は 1 で旧と同じ式）
        w.Regions[1].Tier = RegionTier.Colonial;                                          // 州ごとに算入率も違う
        foreach (var p in w.Regions[1].Pops) p.CoreEthnicShare = new Share(0.25);
        foreach (var p in w.Regions[0].Pops) if (p.ClassId == PopClass.Noble) p.Size = 0;   // 州 0 には領主が居ない（居る州と居ない州が混ざる）
        Assert.Contains(w.Regions.Skip(1), r => r.Pops.Any(p => p.ClassId == PopClass.Noble && !p.IsSoldier && p.Size > 1e-9));

        var scan = Fiscal.TaxScan.Of(w, c);
        int n = w.Regions.Sum(r => r.Pops.Count);
        Assert.Equal(n, scan.Pops.Count);
        Assert.Equal(n, scan.ScopeInc!.Count); Assert.Equal(n, scan.RuleMul!.Count); Assert.Equal(n, scan.RuleCut!.Count); Assert.Equal(n, scan.RuleLord!.Count);
        int idx = 0; bool sawNoLord = false, sawLord = false;
        foreach (var r in w.Regions)
        {
            Pop? lord = null;   // 期待値＝その州の領主（最初の貴族・兵士でなく規模あり）を素の走査で探す
            foreach (var lp in r.Pops) if (lp.ClassId == PopClass.Noble && !lp.IsSoldier && lp.Size > 1e-9) { lord = lp; break; }
            double mul = Math.Clamp(r.Rule[0], 0, 1) + Math.Clamp(r.Rule[1], 0, 1) * (1.0 - 0.5);   // RuleDelivery の式を手で
            double cut = Math.Clamp(r.Rule[1], 0, 1) * (1.0 - (1.0 - 0.5));
            foreach (var p in r.Pops)
            {
                Assert.Same(p, scan.Pops[idx]);
                Assert.Equal(mul, scan.RuleMul[idx], 12);
                Assert.Equal(lord is not null ? cut : 0.0, scan.RuleCut[idx], 12);
                Assert.Same(lord, scan.RuleLord[idx]);
                Assert.Equal(InterestGroups.SuffrageInclusion(w, r, p), scan.ScopeInc[idx]);
                if (lord is null) sawNoLord = true; else sawLord = true;
                idx++;
            }
        }
        Assert.True(sawLord && sawNoLord, "前提が崩れた：領主の居る州と居ない州が揃っていない");
        Assert.True(scan.ScopeInc.Distinct().Count() > 1, "前提が崩れた：算入率が州で違わない");
        // 課税への同意の門が閉じていれば算入率の列は作らない（支配度の区分の列は常に作る）
        c.TaxConsentWeight = 0;
        var off = Fiscal.TaxScan.Of(w, c);
        Assert.Equal(n, off.Pops.Count); Assert.Null(off.ScopeInc); Assert.Equal(n, off.RuleMul.Count); Assert.Equal(n, off.RuleCut.Count); Assert.Equal(n, off.RuleLord.Count);
    }

    /// <summary>州の価格水準の 1 周の求め方＝旧の 2 周の式（この試験に写した）とビット一致。州ごとに貯蓄と所得の厚みを変える。</summary>
    [Fact]
    public void 州の価格水準の1周の求め方は旧の2周とビット一致()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(2);
        var w = sim.World;
        w.Coef.RegionalPriceLevelWeight = 0.3;
        Assert.True(w.Regions.Count >= 4);
        for (int i = 0; i < w.Regions.Count; i++)
            foreach (var p in w.Regions[i].Pops) { p.SetSavings(p.Savings.Value * (1.0 + 0.37 * i) + 0.1 * i); p.EarnedPerMonth = new MoneyPerMonth(p.EarnedPerMonth.Value * (1.0 + 0.21 * i) + 0.3); }
        var c = w.Coef;
        var prevPrem = w.Regions.Select(r => r.WagePremium).ToArray();
        // ── 旧の 2 周の式（写し） ──
        double natSav = 0, natEarn = 0, natPop = 0, mainSav = 0, mainEarn = 0, mainPop = 0;
        foreach (var r in w.Regions)
        {
            double rs = 0, re = 0, rz = 0;
            foreach (var p in r.Pops) { natSav += p.Savings.Value; natEarn += p.EarnedPerMonth.Value; natPop += p.Size; rs += p.Savings.Value; re += p.EarnedPerMonth.Value; rz += p.Size; }
            if (r.Tier != RegionTier.Colonial) { mainSav += rs; mainEarn += re; mainPop += rz; }
        }
        if (mainPop > 1e-9) { natSav = mainSav; natEarn = mainEarn; natPop = mainPop; }   // ★(811) 国平均は植民地の格の州を除く（旗 RegionalPriceBaseExcludesColonies の焼き込み・IvfInitialValuesTests が手の式で見る）
        double natPerCap = natPop > 1e-9 ? natSav / natPop : 0, natEarnPerCap = natPop > 1e-9 ? natEarn / natPop : 0;
        var expMult = new double[w.Regions.Count]; var expPrem = new double[w.Regions.Count];
        for (int i = 0; i < w.Regions.Count; i++)
        {
            var r = w.Regions[i];
            double rSav = 0, rEarn = 0, rPop = 0;
            foreach (var p in r.Pops) { rSav += p.Savings.Value; rEarn += p.EarnedPerMonth.Value; rPop += p.Size; }
            double mult = 1.0;
            if (c.RegionalPriceLevelWeight > 0 && natPerCap > 1e-9 && rPop > 1e-9)
            {
                double rPerCap = rSav / rPop;
                mult = !(rPerCap > 0) ? c.RegionalPriceLevelMin : Math.Clamp(Math.Pow(rPerCap / natPerCap, c.RegionalPriceLevelWeight), c.RegionalPriceLevelMin, c.RegionalPriceLevelMax);
            }
            expMult[i] = mult;
            double prem = natEarnPerCap > 1e-9 && rPop > 1e-9 ? Math.Clamp(rEarn / rPop / natEarnPerCap, 0.25, 4.0) : 1.0;
            expPrem[i] = 0.75 * prevPrem[i] + 0.25 * prem;
        }
        sim.UpdateRegionalPriceLevels();
        for (int i = 0; i < w.Regions.Count; i++)
        {
            Assert.Equal(System.BitConverter.DoubleToInt64Bits(expMult[i]), System.BitConverter.DoubleToInt64Bits(w.Regions[i].LocalPriceMultiplier));
            Assert.Equal(System.BitConverter.DoubleToInt64Bits(expPrem[i]), System.BitConverter.DoubleToInt64Bits(w.Regions[i].WagePremium));
        }
        Assert.True(expMult.Distinct().Count() > 1, "前提が崩れた：州の乗数が全部同じ");
    }

    /// <summary>(817) c14id 全ての州が植民地格の国は、国平均（1 人あたりの貯蓄と所得）を全ての州で取る＝本土の州が無い（人口 0）ときの退避の枝（Simulation.UpdateRegionalPriceLevels の mainPop≦1e-9）。
    /// (811) で旗 RegionalPriceBaseExcludesColonies を焼き込んだ後、上の旧の 2 周の式との一致の試験は英国の盤面（本土の州がある）だけになり、この退避の枝のビット一致の番人が消えた。
    /// 期待値は手の式（全ての州の全ての POP から国平均・州の乗数 Clamp(Pow(比, 重み))・賃金のプレミアムの 0.75／0.25 の混ぜ）。退避の枝を外すと国平均が 0 になり全ての州の乗数が 1 になる＝赤。</summary>
    [Fact]
    public void 全ての州が植民地格の国は国平均を全ての州で取る()
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        sim.Run(2);
        var w = sim.World;
        w.Coef.RegionalPriceLevelWeight = 0.3;
        Assert.True(w.Regions.Count >= 4);
        foreach (var r in w.Regions) r.Tier = RegionTier.Colonial;   // 本土の州が 1 つも無い国
        for (int i = 0; i < w.Regions.Count; i++)
            foreach (var p in w.Regions[i].Pops) { p.SetSavings(p.Savings.Value * (1.0 + 0.37 * i) + 0.1 * i); p.EarnedPerMonth = new MoneyPerMonth(p.EarnedPerMonth.Value * (1.0 + 0.21 * i) + 0.3); }
        var c = w.Coef;
        var prevPrem = w.Regions.Select(r => r.WagePremium).ToArray();
        double natSav = 0, natEarn = 0, natPop = 0;   // 全ての州の全ての POP
        foreach (var r in w.Regions) foreach (var p in r.Pops) { natSav += p.Savings.Value; natEarn += p.EarnedPerMonth.Value; natPop += p.Size; }
        Assert.True(natPop > 1e-9 && natSav > 0, "前提が崩れた：国に人口か貯蓄が無い");
        double natPerCap = natSav / natPop, natEarnPerCap = natEarn / natPop;
        var expMult = new double[w.Regions.Count]; var expPrem = new double[w.Regions.Count];
        for (int i = 0; i < w.Regions.Count; i++)
        {
            double rSav = 0, rEarn = 0, rPop = 0;
            foreach (var p in w.Regions[i].Pops) { rSav += p.Savings.Value; rEarn += p.EarnedPerMonth.Value; rPop += p.Size; }
            double mult = 1.0;
            if (natPerCap > 1e-9 && rPop > 1e-9)
                mult = !(rSav / rPop > 0) ? c.RegionalPriceLevelMin : Math.Clamp(Math.Pow(rSav / rPop / natPerCap, c.RegionalPriceLevelWeight), c.RegionalPriceLevelMin, c.RegionalPriceLevelMax);
            expMult[i] = mult;
            double prem = natEarnPerCap > 1e-9 && rPop > 1e-9 ? Math.Clamp(rEarn / rPop / natEarnPerCap, 0.25, 4.0) : 1.0;
            expPrem[i] = 0.75 * prevPrem[i] + 0.25 * prem;
        }
        Assert.True(expMult.Distinct().Count() > 1, "前提が崩れた：州の乗数が全部同じ");
        sim.UpdateRegionalPriceLevels();
        for (int i = 0; i < w.Regions.Count; i++)
        {
            Assert.Equal(System.BitConverter.DoubleToInt64Bits(expMult[i]), System.BitConverter.DoubleToInt64Bits(w.Regions[i].LocalPriceMultiplier));
            Assert.Equal(System.BitConverter.DoubleToInt64Bits(expPrem[i]), System.BitConverter.DoubleToInt64Bits(w.Regions[i].WagePremium));
        }
    }

    /// <summary>払い手の保有の合計を渡す移し方は、渡さない移し方（Take が自分で数える）とビット一致。保有の合計は試験の素のループで求める（同じ順・同じ max(0,·)）。</summary>
    [Fact]
    public void 払い手の保有の合計を渡す移し方は渡さない移し方とビット一致()
    {
        var a = Britain(); var b = Britain();
        var pa = new List<Pop>(); foreach (var r in a.Regions) pa.AddRange(r.Pops);
        var pb = new List<Pop>(); foreach (var r in b.Regions) pb.AddRange(r.Pops);
        for (int i = 0; i < pa.Count; i++) { double s = (i % 5 == 0) ? -3.0 : 10.0 + 7.3 * i; pa[i].SetSavings(s); pb[i].SetSavings(s); }
        double held = 0; foreach (var p in pa) held += Math.Max(0, p.Savings.Value);
        double movedA = Pop.Take(pa, held * 0.37, heldKnown: held);
        double movedB = Pop.Take(pb, held * 0.37);
        Assert.Equal(System.BitConverter.DoubleToInt64Bits(movedB), System.BitConverter.DoubleToInt64Bits(movedA));
        Assert.True(movedA > 0);
        for (int i = 0; i < pa.Count; i++) Assert.Equal(System.BitConverter.DoubleToInt64Bits(pb[i].Savings.Value), System.BitConverter.DoubleToInt64Bits(pa[i].Savings.Value));
        // 番人を立てると、間違った合計を渡した呼び手は止まる
        bool old = PopWindow.Verify; PopWindow.Verify = true;
        try { Assert.Throws<InvalidOperationException>(() => Pop.Take(pa, 1.0, heldKnown: held * 1.5)); }
        finally { PopWindow.Verify = old; }
    }

    /// <summary>(1604) S04-048：Profile の大衆の闘争度は、素の走査の式（期待値は試験の中の入れ子の foreach）とビットで同じ。同じ Profile は何度読んでも同じ値、Build し直せば新しい盤面の値。
    /// 軸の好み（労働組合・短い労働時間・参政権）も旧の式の写しとビット一致。⚠突然変異「Build をまたいで値を持ち越す（作り直しを外す）」で赤。</summary>
    [Fact]
    public void Profileの闘争度は素の走査とビット一致しBuildごとに作り直す()
    {
        var w = Britain();
        var pops = new List<Pop>(); foreach (var r in w.Regions) foreach (var p in r.Pops) pops.Add(p);
        Assert.True(pops.Count > 3, "前提が崩れた：POP が足りない");
        double Expect()
        {
            double mil = 0, size = 0;
            foreach (var r in w.Regions) foreach (var p in r.Pops) if (p.IsCommoner && !p.IsModernElite) { mil += p.Militancy * p.Size; size += p.Size; }
            return !(size > 1e-9) ? 0 : mil / size;
        }
        int k = 0; foreach (var p in pops) { p.Militancy = 0.1 + 0.07 * (k % 9); k++; }
        long Bits(double v) => System.BitConverter.DoubleToInt64Bits(v);
        var e1 = PolicyPreferences.Build(w);
        Assert.True(Expect() > 0, "前提が崩れた：闘争度が 0");
        Assert.Equal(Bits(Expect()), Bits(e1.MassMilitancy(w)));
        Assert.Equal(Bits(Expect()), Bits(e1.MassMilitancy(w)));   // 2 回目も同じ
        double thr = w.Coef.RiotMilitancyThreshold;
        double oldUnion = w.Coef.LaborMilitancyConcession * Math.Max(0, Expect() - thr);
        Assert.Equal(Bits(-0.5 + oldUnion), Bits(PolicyPreferences.Pref(PolicyAxis.LaborUnion, 0, e1, w)));
        Assert.Equal(Bits(1.0 - oldUnion), Bits(PolicyPreferences.Pref(PolicyAxis.ShorterHours, 1, e1, w)));
        double oldThreat = Expect() * w.Coef.SuffrageConcession;
        Assert.Equal(Bits(-1.0 + oldThreat), Bits(PolicyPreferences.Pref(PolicyAxis.Suffrage, 0, e1, w)));
        foreach (var p in pops) p.Militancy = Math.Min(1, p.Militancy + 0.2);   // 盤面を変える
        var e2 = PolicyPreferences.Build(w);
        Assert.NotEqual(Bits(e1.MassMilitancy(w)), Bits(e2.MassMilitancy(w)));
        Assert.Equal(Bits(Expect()), Bits(e2.MassMilitancy(w)));
    }
}
