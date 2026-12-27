using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>国営工場カウンター（作者裁定2026-08-10）の番人。
/// 固定するのは4点＝
///   ① カウンターは**意志**＝目標を上げただけで工場は湧かない（既存のゲートが速度を決める）／完成すると現在＝目標になる
///   ② 払い下げは**1棟ずつ**（旧は全部売り）＝カウンターも一緒に下がる
///   ③ 新係数は**休眠既定**＝接収も買い手の不満ゲートも1命令も走らない（現行と厳密恒等）
///   ④ 点火すると「抑圧力＜抵抗なら進まない」「不満な資本家は買わない」「国有化法の対象は売れない」が効く
/// ⑤ 材別の供給率（生産タブの「供給:n%」）は Market.LastRation そのもの＝UI に第二の式を置かない、も併せて固定する。</summary>
public class StateFactoryTests
{
    // FranceTests の国営工場テストと同じ前提（国費で重工業を建てる絶対王政＝厚い国庫。重工業の建設費は素材相場依存）
    private static Scenario Fr(ulong s, double pollTax = 1.0, double treasury = 1_000_000) => new()
    {
        Seed = s,
        StartYear = 1789,
        Kind = ScenarioKind.France,
        PoliticsEnabled = true,
        InitialPolity = Polity.Absolutist,
        FiscalEnabled = true,
        TaxRate = 0.10,
        InitialPollTax = pollTax,
        InitialTreasury = treasury,
        BaseCoercion = 400,
        EducationLaw = EducationLaw.Religious,
    };

    /// <summary>その州で**実際に操業できる**鋼の生産者（技術ゲートが開いている方）。
    /// 鋼は「坩堝鋼（TechOnset=0＝1783年から）」と「高炉・転炉（TechOnset=0.55＝晩期）」の2本立て（Simulation :120-133）で、
    /// 素朴な <c>Find(GoodId==32)</c> は**晩期の方**を掴む。2026-08-11に 技術ゲート0の操業規模0を点火するまでは
    /// 未解禁の生産者にも幻の操業規模が立っていたため、その工場でも損益が出て**テストが幻の上に建っていた**。
    /// 国営工場の損益・補助金を測る以上、掴むべきは操業できる工場。</summary>
    /// ★エンジンの動詞（着工・補助金・売却・カウンター）と**同じ選択関数**を通す＝
    /// テストが別の生産者を掴んでいて、通っているように見えるだけ、を構造的に起こさない。
    private static Producer Steel(Region r)
        => World.FindFactory(r, Catalog.SteelId)
           ?? throw new Xunit.Sdk.XunitException($"{r.Name}に鋼の生産者がない（坩堝鋼の配線が動いた？）");

    private static Simulation Warm(ulong seed)
    {
        var sim = new Simulation(Fr(seed), new NullAgent());
        sim.World.BaseCoercion = 80; sim.World.Policy.CoercionTarget = 80;
        sim.World.Coef.InfraBudgetScale = 0;
        sim.Run(40);
        return sim;
    }

    [Fact]
    public void カウンターは意志であって実現ではない()
    {
        var sim = Warm(2025);
        var w = sim.World;
        // (1606) ㊴ 盤面の前提（軌道に依る）：州の建材の採算率が 0.15（試験の中の数）を上回る時点で目標を上げる。旗 SlotWear 1 では開幕の建材の値段の跳ねの戻りが遅く、
        // 40 四半期では 0.15 の下＝その時点まで四半期を進める（旗 0 では 40 四半期で 0.15 の上＝0 回）。規則の検査（意志は記録・同じ日に湧かない・着工・完成で追いつく）は変えない。
        int extra = 0;
        while (World.ConstructionAfford(w.Regions[0], w.Coef) < 0.15 && extra < 20) { sim.Run(1); extra++; }
        Assert.True(World.ConstructionAfford(w.Regions[0], w.Coef) >= 0.15, $"前提：建材の採算率が 0.15 の上に戻らない（{extra} 四半期）");
        var p = Steel(w.Regions[0]);
        Assert.Equal(0, p.StateTarget);
        Assert.Equal(0, World.StateUnits(p, w.Coef));

        w.SetStateTarget(0, Catalog.SteelId, 1);
        Assert.Equal(1, p.StateTarget);                       // 意志は必ず記録される
        Assert.Equal(0, World.StateUnits(p, w.Coef));         // ★同じ日に工場は湧かない（建設は日数で進む）
        Assert.True(p.ConstructionLeft > 0, "目標を上げても着工が始まらない＝カウンターが動詞に届いていない");

        sim.Run(60);
        Assert.Equal(1, World.StateUnits(p, w.Coef));         // 完成＝現在が目標に追いつく
        Assert.Equal(1, p.StateTarget);                       // 追いついた後は勝手に増えない
    }

    [Fact]
    public void 目標を下げると1棟ずつ払い下げられカウンターも下がる()
    {
        var sim = Warm(2025);
        var w = sim.World;
        var p = Steel(w.Regions[0]);
        // 2棟の国営持分を直に置く（建設の時間を待たずに「複数棟から1棟だけ売る」枝を単離する）
        // (1602) 盤面の前提（㉜・旧の単位 1 棟＝FactoryBuildScale に依る）：1 棟＝その州の 1 棟の席（旗 1 の置き済みの州では建設 1 回の席・旗 0 は FactoryBuildScale）
        p.BuiltScale = 2 * FactoryEquipment.UnitSeats(p, w.Coef, w.Regions[0].SlotsPlaced);
        p.StateTarget = 2;
        p.LastRevenue = 10_000; p.LastCost = 1_000; p.SmoothedMargin = 0.2;   // 黒字（売却の前提）
        w.Regions[0].Pops[w.Regions[0].InvestorPopIndex].SetSavings(1e9);        // 資本家は買える
        double treasury0 = w.Treasury.Value;

        Assert.True(w.SetStateTarget(0, Catalog.SteelId, 1), "目標を下げても払い下げが走らない");
        Assert.Equal(1, World.StateUnits(p, w.Coef));          // ★1棟だけ（旧は全部売り＝0棟になっていた）
        Assert.Equal(1, p.StateTarget);
        Assert.True(w.Treasury.Value > treasury0, "払い下げ代金が国庫へ入っていない");
        Assert.True(p.SubsidyRate.Value <= 0 || p.BuiltScale > 1e-9);   // 残る棟があるうちは補助金を外さない

        Assert.True(w.SetStateTarget(0, Catalog.SteelId, 0));
        Assert.Equal(0, World.StateUnits(p, w.Coef));
        Assert.Equal(0.0, p.BuiltScale);                       // 売り切ると完全民営化
        Assert.Equal(0.0, p.SubsidyRate.Value);
    }

    [Fact]
    // ⚠2026-09-21：旧名「接収は強権が抵抗を上回る時だけ進む」を N1 の一括置換が「政治資本」にしていたが、
    //   この番人が見ているのは World.Seize の suppress（＝抑圧力）であって MandateSpent ではない＝名前を真に戻した。
    public void 接収は抑圧力が抵抗を上回る時だけ進む()
    {
        var sim = Warm(2027);
        var w = sim.World;
        w.Coef.NationalizationSeizureRate = 0.25;               // 点火
        w.NationalizeMines = true;
        var r = w.Regions[0];
        r.NationalizedMask = w.NationalizedMask();
        var p = r.Producers.Find(x => x.GoodId == Catalog.CoalId)!;
        p.BuiltScale = 0;
        Assert.True(p.ConstructionLeft <= 0, "盤面の前提：工事中（建て足さないの番人が空振りする）");   // (1961) c280sz

        // ① 抵抗を抑圧力より大きくする＝1棟も奪えない
        w.Coef.SeizureResistanceWeight = 1e6;
        w.StepStateSales(); w.StepStateTargets();
        Assert.Equal(0.0, p.BuiltScale);

        // ② 抵抗を消す＝押し切れる（無補償＝国庫も資本家の貯蓄も動かない）
        w.Coef.SeizureResistanceWeight = 0.0;
        double treasury0 = w.Treasury.Value;
        double savings0 = r.Pops[r.InvestorPopIndex].Savings.Value;
        double mil0 = r.Pops[r.InvestorPopIndex].Militancy;
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.BuiltScale > 0, "抵抗ゼロでも接収が進まない＝接収が配線されていない");
        Assert.Equal(treasury0, w.Treasury.Value);                    // 補償を払わない＝金は動かない
        Assert.Equal(savings0, r.Pops[r.InvestorPopIndex].Savings.Value);
        Assert.Equal(mil0, r.Pops[r.InvestorPopIndex].Militancy);     // (384) 接収が資本家の闘争度に直に足す項（SeizureMilitancyCost）は削除した＝押し切っても闘争度は動かない（復活の番人）
        // (1957) c279fb 接収した持分をカウンターが売り戻さず、端数を建て足しもしない（(1953) の〈覆う棟〉で消えた元の性質に戻した）：目標＝持分の切り捨ての棟。
        // (1961) c280sz 下限 1 を外した＝1 棟に満たない接収も目標は切り捨て（0）＝建て足さず、国有化法の間は売りも拒まれる（1 棟未満の枝も同じ Assert で見る）。
        double uS = FactoryEquipment.UnitSeats(p, w.Coef, r.SlotsPlaced);
        int heldS = (int)Math.Floor(p.BuiltScale / uS + 1e-9);   // 試験の式（下限なし）
        Assert.True(p.ConstructionLeft <= 0, "接収の月に端数を建て足した");
        Assert.Equal(heldS, p.StateTarget);
        double bS = p.BuiltScale;
        w.Coef.NationalizationSeizureRate = 0;   // 接収を止めて翌月の駆動だけ
        w.StepStateSales(); w.StepStateTargets();
        Assert.True(p.BuiltScale >= bS, "接収した持分を翌月に売り戻した");
        Assert.Equal(bS, p.BuiltScale); Assert.True(p.ConstructionLeft <= 0, "接収の翌月に端数を建て足した");
    }

    [Fact]
    // ★(1140) 項2：接収の速さ 0 の盤面では Seize が走らない（旧名の番人〈係数0では接収が走らない〉を今の盤面で戻す）。
    //   国有化法の対象は売れない＝Seize が走らなければ意志（StateTarget 0）は持分（2棟）に触れず 0 のまま。
    //   Seize が走ると（take は 0 でも）StateTarget が持分へ引き上げられる＝0 のままであることが〈走っていない〉の観測量。
    public void 係数0では接収が走らない()
    {
        var sim = Warm(2030);   // (2007) c289dz ㊴ 軌道に依る前提：種 2029 は奪える持分の隙間が 1.0015 倍（旧）→0.9943 倍（案 B）で前提が崩れた＝規則の検査を変えずに前提が成り立つ種へ（2030 は旧 1.0515 倍・新 1.0557 倍）
        var w = sim.World;
        w.Coef.NationalizationSeizureRate = 0.0;
        w.Coef.SeizureResistanceWeight = 0.0;                    // 抵抗なし＝走れば押し切れる盤面
        w.NationalizeMines = true;
        var r = w.Regions[0];
        r.NationalizedMask = w.NationalizedMask();
        var p = r.Producers.Find(x => x.GoodId == Catalog.CoalId)!;
        p.BuiltScale = 2 * w.Coef.FactoryBuildScale;             // 2棟の国営持分を直に置く
        p.StateTarget = 0;
        double built0 = p.BuiltScale;
        Assert.True(w.Coef.NationalizationStateShare.Value * p.Scale > built0, "盤面の前提：奪える持分の隙間が無い（番人が空振りする）");
        Assert.True(Nationalization.IsNationalized(p.GoodId, r.NationalizedMask), "盤面の前提：石炭が国有化法の対象でない");

        w.StepStateSales(); w.StepStateTargets();
        Assert.Equal(0, p.StateTarget);                          // Seize が走ると持分の数へ引き上げられる
        Assert.Equal(built0, p.BuiltScale);
    }

    [Fact]
    public void 闘争度の高い資本家にも黒字の国営工場は売れる()
    {
        var sim = Warm(2028);
        var w = sim.World;
        var r = w.Regions[0];
        var p = Steel(r);
        p.BuiltScale = w.Coef.FactoryBuildScale;
        p.LastRevenue = 10_000; p.LastCost = 1_000; p.SmoothedMargin = 0.2;
        r.Pops[r.InvestorPopIndex].SetSavings(1e9);
        r.Pops[r.InvestorPopIndex].Militancy = 0.6;

        Assert.True(w.CanSellFactory(0, Catalog.SteelId).Ok);

        Assert.Equal(w.Coef.FactoryBuildScale, p.BuiltScale);   // 拒否は副作用を残さない
    }

    /// <summary>月の払い下げは、先月の売上に輸出の代金が載った後の損益を読む。盤面＝国内の売上だけでは赤字の国営の工場に、月の締めの前に輸出の代金を載せる（黒字）・目標 0。
    /// 払い下げが月の経済の後に走る形は、国内の売上だけで書き直した赤字を読んで売れない。</summary>
    [Fact]
    public void 輸出の代金を足すと黒字の国営の工場は月の駆動で売り切れる()
    {
        var sim = Warm(2030);
        var w = sim.World; var r = w.Regions[0];
        for (int d = 0; d < Calendar.DaysPerMonth - 1; d++) sim.StepDay();
        var p = Steel(r);
        p.BuiltScale = 0.3 * FactoryEquipment.UnitSeats(p, w.Coef, r.SlotsPlaced); p.Scale = Math.Max(p.Scale, p.BuiltScale); p.StateTarget = 0;
        p.LastCost = 100; p.LastRevenue = 100 + 50; p.SmoothedMargin = 0.2;   // 輸出の代金が載った後
        Assert.True(w.CanSellFactory(0, p.GoodId).Ok, "前提が崩れた：代金が載った盤で売れない");
        r.Markets[p.GoodId].Price = 1e-6;                                      // 国内だけでは赤字
        sim.StepDay();
        Assert.True(p.LastRevenue - p.LastCost <= 0, $"前提が崩れた：国内の売上だけで黒字（{p.LastRevenue}−{p.LastCost}）");
        Assert.Equal(0.0, p.BuiltScale);
    }

    /// <summary>国営の炭鉱の払い下げ：今までの持ち主の受けは変わらず、国の取り分が減った分の地代が全て投資家へ行く。欄なし・4 枠・王の枠つきの 3 通り。</summary>
    [Theory]
    [InlineData(null)]
    [InlineData(new[] { 0.6, 0.1, 0.2, 0.1 })]
    [InlineData(new[] { 0.5, 0.1, 0.1, 0.1, 0.2 })]
    public void 国営の炭鉱を売ると増えた地代が投資家へ行く(double[]? shares)
    {
        var sim = Warm(2033);
        var w = sim.World; var r = w.Regions[0];
        var p = r.Producers.Find(x => x.GoodId == Catalog.CoalId)!;
        Assert.NotEqual(r.InvestorPopIndex, p.OwnerPopIndex);
        p.LandShares = shares is null ? null : (double[])shares.Clone();
        double u = FactoryEquipment.UnitSeats(p, w.Coef, r.SlotsPlaced);
        p.BuiltScale = u; p.Scale = 2 * u; p.StateTarget = 0;   // 国営 0.5
        p.LastRevenue = 10_000; p.LastCost = 1_000; p.SmoothedMargin = 0.2;
        r.Pops[r.InvestorPopIndex].SetSavings(1e9);
        double[] Take(double rent)   // 地代 rent の月の POP ごとの受け（国の取り分を引いた後）
        {
            var got = new double[r.Pops.Count]; var to = new List<Pop>(); var wt = new List<double>();
            EconomyStep.AddRentRecipients(to, wt, w, r, p, rent * (1.0 - World.StateProfitShare(p)));
            for (int i = 0; i < to.Count; i++) got[r.Pops.IndexOf(to[i])] += wt[i];
            return got;
        }
        double state0 = World.StateProfitShare(p); var before = Take(1000);
        Assert.True(w.SellFactory(0, Catalog.CoalId));
        Assert.Equal(0.0, p.BuiltScale);
        double state1 = World.StateProfitShare(p); var after = Take(1000);
        Assert.True(Math.Abs(state0 - state1 - 0.5) < 1e-9, $"国の取り分の減りが売った席の割合 0.5 と違う（{state0}→{state1}）");
        for (int i = 0; i < before.Length; i++)
            Assert.Equal(before[i] + (i == r.InvestorPopIndex ? 1000 * (state0 - state1) : 0), after[i], 9);
        Assert.Equal(1.0, p.LandShares!.Sum(), 12);
    }

    [Fact]
    public void 国有化の部門の表は鉱物と発見の表の兵器を全て含む()
    {
        for (int g = 0; g < Catalog.Goods.Length; g++)
            if (Catalog.IsMineral(g)) Assert.Equal(g == Catalog.CrudeOilId ? NationalizedSector.Oil : NationalizedSector.Mines, Nationalization.SectorOf(g));
        var weapons = Catalog.Discoveries.Where(d => d.Field == DiscoveryField.Weapon).Select(d => d.Good).Distinct().ToList();
        Assert.True(weapons.Count >= 6);
        Assert.All(weapons, g => Assert.Equal(NationalizedSector.Military, Nationalization.SectorOf(g)));
    }

    [Fact]
    public void 国有化法の対象部門は払い下げられない()
    {
        var sim = Warm(2029);
        var w = sim.World;
        var r = w.Regions[0];
        var p = r.Producers.Find(x => x.GoodId == Catalog.CoalId)!;
        p.BuiltScale = w.Coef.FactoryBuildScale;
        p.LastRevenue = 10_000; p.LastCost = 1_000; p.SmoothedMargin = 0.2;
        r.Pops[r.InvestorPopIndex].SetSavings(1e9);
        Assert.True(w.CanSellFactory(0, Catalog.CoalId).Ok);    // 法がなければ売れる

        w.NationalizeMines = true;
        r.NationalizedMask = w.NationalizedMask();
        var no = w.CanSellFactory(0, Catalog.CoalId);
        Assert.False(no.Ok);
        Assert.Equal("国有化法の対象", no.Reason);
    }

    [Fact]
    public void 国営持分は補助金の対象外()
    {
        var sim = Warm(2031);
        var w = sim.World;
        var p = Steel(w.Regions[0]);

        // ① 民営100%＝従来どおり設定できる（厳密恒等）
        w.SetSubsidyRate(0, Catalog.SteelId, 1.0);
        Assert.Equal(1.0, p.SubsidyRate.Value);
        var all = w.CanSubsidize(0, Catalog.SteelId);
        Assert.True(all.Ok);
        Assert.Equal(1.0, all.PrivateShare, 9);

        // ② 半分だけ国営＝**崖を作らない**（1棟建てただけでボタンが死なない）。効くのは民営持分だけ
        p.Scale = 2.0; p.BuiltScale = 1.0;
        var half = w.CanSubsidize(0, Catalog.SteelId);
        Assert.True(half.Ok);
        Assert.Equal(0.5, half.PrivateShare, 9);

        // ③ 国営100%＝対象外。プレイヤーの動詞もAIの動詞（SelfPlay の SetSubsidy）も同じここを通る＝対称
        p.BuiltScale = p.Scale;
        var no = w.CanSubsidize(0, Catalog.SteelId);
        Assert.False(no.Ok);
        Assert.Equal("国営100%", no.Reason);
        w.SetSubsidyRate(0, Catalog.SteelId, 1.0);
        Assert.Equal(0.0, p.SubsidyRate.Value);
        w.SetSubsidy(0, Catalog.SteelId, true);
        Assert.Equal(0.0, p.SubsidyRate.Value);
    }

    [Fact]
    public void 国営100パーセントになった工場の補助金は月次で外れる()
    {
        var sim = Warm(2032);
        var w = sim.World;
        var p = Steel(w.Regions[0]);
        w.SetSubsidyRate(0, Catalog.SteelId, 1.0);
        Assert.Equal(1.0, p.SubsidyRate.Value);
        p.BuiltScale = p.Scale;                          // 建設が完成して国営100%になった
        p.StateTarget = World.StateUnits(p, w.Coef);     // カウンターは現在値＝払い下げも着工も走らせない
        w.StepStateSales(); w.StepStateTargets();
        Assert.Equal(0.0, p.SubsidyRate.Value);                // 効かない値を記録に残さない（払い下げた瞬間に復活しない）
    }

    /// <summary>全生産者の Scale・平滑採算・国庫の合計（2本の世界が同じ道を通ったかの物差し）。</summary>
    private static (double Scale, double Margin, double Treasury) Totals(Simulation s)
    {
        double sc = 0, mg = 0;
        foreach (var r in s.World.Regions)
            foreach (var p in r.Producers) { sc += p.Scale; mg += p.SmoothedMargin; }
        return (sc, mg, s.World.Treasury.Value);
    }

    [Fact]
    public void 補助金は国営持分の採算を底上げしない()
    {
        // ★作者裁定2026-08-10「国営工場は常に補助金を出しているようなもの＝補助金の対象外」。
        //   国営持分の赤字は既に国庫が全額負っている（stateFrac 経路）ので、そこへ補助金を重ねるのは同じ支援の二重計上。
        //   会計は元から民営持分にしか乗っていなかったが、**採算の底上げ**だけが持分を無視して全量に効いていた。
        // 国営持分を **ScaleMax** に置く＝Scale の上限＝下限なので操業規模がそこへ張り付き、走行中ずっと stateFrac=1 が保たれる
        //（Scale と同値に置くだけだと、黒字の生産者が Scale を伸ばした瞬間に民営持分が生まれて条件が崩れる）。
        static Simulation Make(ulong seed, double subsidy, bool stateOwned)
        {
            var s = Warm(seed);
            // (1602) 盤面の前提（㉜・旧の規則〈Scale は ScaleMax で上が止まる〉に依る）：旗 1 の置き済みの州の工場の Scale は席（人の単位・ScaleMax を超える）で、建設が席を足して伸びる。
            //   ＝その工場では国営持分を席そのものに置き、建設が席を足さない盤面（SlotCapitalYears 1e12）で走行中ずっと stateFrac=1 を保つ。旗 0 の道（ScaleMax）は今のまま。
            s.World.Coef.SlotCapitalYears = double.PositiveInfinity;   // (1927) 1e12 では DistributeSlots が built÷B の小さな席を足した＝無限大で席の増えを 0 にする（UnitSeats は 1e12 と同じく FactoryBuildScale へ戻る）
            foreach (var r in s.World.Regions)
                foreach (var p in r.Producers)
                {
                    if (stateOwned) { p.BuiltScale = FactoryEquipment.SeatUnits(p, s.World.Coef, r.SlotsPlaced) ? p.Scale : s.World.Coef.ScaleMax; p.StateTarget = World.StateUnits(p, s.World.Coef); }
                    p.SubsidyRate = new Share(subsidy);
                }
            // (1918) c269sb 盤面の前提の直し（㊴・軌道に依る前提）：補助が売上の上乗せになり、走行中に民間の持分が生まれた黒字の工場にも効く。
            //   旧の規則では黒字の工場に補助が効かず、民間の持分が生まれても世界が変わらなかった＝〈国営 100%〉の前提が旧の規則に依っていた。日ごとに国営持分を Scale に置き直す。
            // (1927) c271sm 盤面の前提の直し（㊴・軌道に依る前提）：SlotCapitalYears 1e12 の盤面でも日の中で作り手の環の前に DistributeSlots が建設の残りの席を Scale へ足し、
            //   BuiltScale÷Scale が 1−4e-14 に割れて民間の持分 ε に ε の上乗せが付いた（設計どおり）。盤面を無限大にして建設が席を足さない前提をそのとおりに置く。
            int pinned = 0, seatPinned = 0;
            for (int d = 0; d < 4 * Calendar.DaysPerQuarter; d++)
            {
                if (stateOwned)
                    foreach (var r in s.World.Regions)
                        foreach (var p in r.Producers)
                        {
                            bool seat = FactoryEquipment.SeatUnits(p, s.World.Coef, r.SlotsPlaced);
                            p.BuiltScale = seat ? p.Scale : s.World.Coef.ScaleMax; pinned++;
                            if (seat && p.Scale > 0) seatPinned++;
                        }
                s.StepDay();
            }
            if (stateOwned) Assert.True(pinned >= 4 * Calendar.DaysPerQuarter, $"対照：置き直した件数 {pinned}");
            if (stateOwned) Assert.True(seatPinned > 0, $"対照：席の道で置き直した作り手×日 {seatPinned}");
            return s;
        }
        // 国営100%＝補助金を満額にしても世界は1ミリも変わらない（国庫も操業も平滑採算も同じ道）
        var stOn = Totals(Make(2033, 1.0, stateOwned: true));
        var stOff = Totals(Make(2033, 0.0, stateOwned: true));
        Assert.True(double.IsFinite(stOn.Treasury) && double.IsFinite(stOff.Treasury), $"対照：国庫が有限（無限大の盤面で一致が空に通らない）{stOn.Treasury} {stOff.Treasury}");
        Assert.Equal(stOff.Treasury, stOn.Treasury, 6);
        Assert.Equal(stOff.Scale, stOn.Scale, 9);
        Assert.Equal(stOff.Margin, stOn.Margin, 9);
        // 対照＝民営100%なら補助金はちゃんと効く（この番人が空洞でないことの証拠）
        var prOn = Totals(Make(2033, 1.0, stateOwned: false));
        var prOff = Totals(Make(2033, 0.0, stateOwned: false));
        Assert.True(System.Math.Abs(prOn.Treasury - prOff.Treasury) > 1e-6,
            $"民営100%でも補助金が国庫を動かさない＝対照が空（{prOn.Treasury:F3} vs {prOff.Treasury:F3}）");
    }

    /// <summary>RGO（農園・鉱山・牧場）の国営持分・能力・産出の合計。</summary>
    private static (double Built, double Scale, double Output) Rgo(Simulation s)
    {
        double b = 0, sc = 0, op = 0;
        foreach (var r in s.World.Regions)
            foreach (var p in r.Producers) if (p.IsRgo) { b += p.BuiltScale; sc += p.Scale; op += p.Output; }
        return (b, sc, op);
    }

    [Fact]
    public void 自動拡張は止まりRGOの能力は痩せない()
    {
        // ★作者裁定2026-08-10「国営工場に自動的な拡張なし」。⚠是正2026-08-30：この裁定の点火は実際には2026-08-30まで行われていなかった（帰還構造調査§1-3）＝現在は既定1.0で点火済み。
        //   止めた経路＝資本家の建設予算が最も採算の良いRGOの BuiltScale（＝Scaleの下限であり、同時に国営持分）を押し上げていたもの。
        //   ⚠副作用の番人＝止めたせいでRGOの能力（Scale）と産出が痩せないこと。能力は採算駆動（scaleTarget=1+margin）で決まり、
        //     BuiltScale はラチェットを与えていただけ、という読みをここで固定する。
        // 【2026-10-18・恒等の削除】旧経路（RgoCapitalShare・StateShareCounterOnly=0 の対照の腕）は枝ごと削除した＝対照が無いので、能力の比べは消し、国営持分が湧かないことと能力が立っていることだけを見る。
        //   名前の復活は DormantIdentityTests.RetiredFields が禁じる。
        Assert.Null(typeof(Coefficients).GetField("RgoCapitalShare"));
        Assert.Null(typeof(Coefficients).GetField("StateShareCounterOnly"));
        var sim = new Simulation(Fr(2034), new NullAgent());
        sim.Run(120);
        var on = Rgo(sim);
        Assert.Equal(0.0, on.Built);             // ★誰も建てていないのに国営持分が湧かない
        Assert.True(on.Scale > 0 && on.Output > 0, $"RGOの能力と産出が立っていない（能力 {on.Scale:F1}・産出 {on.Output:F0}）");
    }

    [Fact]
    public void 国営持分の損益は国庫が受け取り国庫が負う()
    {
        // 作者裁定2026-08-10の1行目「利益・損失は国庫に」＝EconomyStep の stateFrac 経路が現物でそうなっているかの確認。
        // 同じ世界を「国営あり／なし」で比べる＝国営持分の損益だけが国庫の差になる（支えているのは補助金ではない）。
        var withState = Warm(2035);
        {
            var p = Steel(withState.World.Regions[0]);
            p.BuiltScale = p.Scale;
            p.StateTarget = World.StateUnits(p, withState.World.Coef);
        }
        var without = Warm(2035);
        double t0w = withState.World.Treasury.Value, t0n = without.World.Treasury.Value;
        withState.Run(4); without.Run(4);
        Assert.NotEqual(withState.World.Treasury.Value - t0w, without.World.Treasury.Value - t0n);   // 損益が国庫を通っている（同額なら経路が死んでいる）
        Assert.Equal(0.0, Steel(withState.World.Regions[0]).SubsidyRate.Value);   // 支えているのは補助金ではない
    }

    [Fact]
    public void 材別の供給率は市場の配給率そのもの()
    {
        var sim = Warm(2030);
        var w = sim.World;
        var r = w.Region;
        var c = ProductionDiag.ExplainCost(w, r, 32);            // 鋼＝素材と労働の両方を投入する工場
        Assert.NotEmpty(c.Items);
        foreach (var it in c.Items)
        {
            double expected = System.Math.Clamp(r.Markets[it.GoodId].LastRation.Value, 0, 1);
            Assert.Equal(expected, it.Fill);                     // UI が読む値＝エンジンの記帳そのもの（第二の式を置かない）
            Assert.InRange(it.Fill, 0.0, 1.0);
        }
    }

    // ===== 全国工場目標（作者要望2026-09-07 (1)）＝財カードの分母。満たすまで最も効率の良い州へ月に1棟ずつ =====

    /// <summary>その財の全州の国営目標が全て0か（展開の前提と、他州が動いていないことの検査に使う）。</summary>
    private static void 全州の意志は0(World w, int goodId)
    {
        foreach (var r in w.Regions)
            if (World.FindFactory(r, goodId) is { } p)
                Assert.Equal(0, p.StateTarget);
    }

    [Fact]
    public void 全国工場目標は既定では1命令も走らない()
    {
        var sim = Warm(2040);
        var w = sim.World;
        Assert.Empty(w.GoodFactoryTarget);        // 既定＝配列そのものが無い
        w.SetFactoryTarget(Catalog.SteelId, 0);                // 0 を置いても確保しない＝厳密恒等
        Assert.Empty(w.GoodFactoryTarget);
        全州の意志は0(w, 32);
        w.StepStateSales(); w.StepStateTargets();
        全州の意志は0(w, 32);
    }

    [Fact]
    public void 全国工場目標は最も効率の良い州に意志を立てる()
    {
        var sim = Warm(2041);
        var w = sim.World;
        全州の意志は0(w, 32);
        var (st0, pv0) = w.NationFactoryUnits(Catalog.SteelId);
        w.SetFactoryTarget(Catalog.SteelId, st0 + pv0 + 1);
        // 期待する州は**エンジンと同じ物差し**（AIの着工判断が使う1本）で決める＝テストが第二の式を持たない
        int expect = -1; double best = double.NegativeInfinity;
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri];
            var p = World.FindFactory(r, Catalog.SteelId);
            if (p is null || p.ConstructionLeft > 0 || p.Bankrupt) continue;
            double sc = UtilityAgent.FacilityBuildScore(w, r, p).Score;
            if (sc > best) { best = sc; expect = ri; }
        }
        Assert.True(expect >= 0, "鋼を作れる州が1つも無い＝ハーネスが空回りしている");
        w.StepStateSales(); w.StepStateTargets();
        var pe = World.FindFactory(w.Regions[expect], Catalog.SteelId)!;
        Assert.True(pe.StateTarget > World.StateUnits(pe, w.Coef), $"{w.Regions[expect].Name}に意志が立っていない");
        for (int ri = 0; ri < w.Regions.Count; ri++)   // 1財1か月1歩＝他州は動かない
            if (ri != expect && World.FindFactory(w.Regions[ri], Catalog.SteelId) is { } q)
                Assert.Equal(0, q.StateTarget);
    }

    [Fact]
    public void 全国工場目標に達したら意志を立てない()
    {
        var sim = Warm(2042);
        var w = sim.World;
        全州の意志は0(w, 32);
        var (st, pv) = w.NationFactoryUnits(Catalog.SteelId);
        w.SetFactoryTarget(Catalog.SteelId, st + pv);   // 現在＝目標
        w.StepStateSales(); w.StepStateTargets();
        全州の意志は0(w, 32);
    }

    [Fact]
    public void 全国工場目標を下げても既存の棟は壊れない()
    {
        var sim = Warm(2043);
        var w = sim.World;
        var p = Steel(w.Regions[0]);
        p.BuiltScale = FactoryEquipment.UnitSeats(p, w.Coef, w.Regions[0].SlotsPlaced) * 2;          // 国営2棟が既に建っている（(1602) 1 棟＝その州の 1 棟の席・㉜）
        p.StateTarget = World.StateUnits(p, w.Coef);
        w.SetFactoryTarget(Catalog.SteelId, 1);                            // 全国目標を現在より下へ
        w.StepStateSales(); w.StepStateTargets();
        Assert.Equal(2, World.StateUnits(p, w.Coef));         // 取り壊さない（払い下げは州別カウンターだけの動詞）
        Assert.Equal(2, p.StateTarget);
    }

    [Fact]
    public void 未達の意志が残る間は全国目標を広げない()
    {
        var sim = Warm(2044);
        var w = sim.World;
        全州の意志は0(w, 32);
        var p0 = Steel(w.Regions[0]);
        p0.StateTarget = World.StateUnits(p0, w.Coef) + 1;    // 前に立てた意志が未実現
        var (st, pv) = w.NationFactoryUnits(Catalog.SteelId);
        w.SetFactoryTarget(Catalog.SteelId, st + pv + 5);
        w.StepStateSales(); w.StepStateTargets();
        for (int ri = 1; ri < w.Regions.Count; ri++)          // 意志は溜めない＝他州へ広がらない
            if (World.FindFactory(w.Regions[ri], Catalog.SteelId) is { } q)
                Assert.Equal(0, q.StateTarget);
    }

    [Fact]
    public void 全国の棟数は州ごとの棟数の和()
    {
        var sim = Warm(2045);
        var w = sim.World;
        int st = 0, pv = 0;
        foreach (var r in w.Regions)
        {
            foreach (var p in r.Producers)
            {
                if (p.GoodId != Catalog.SteelId) continue;
                if (!(Discovery.Gate(r, p) > ProductionDiag.TechGateClosed)) continue;
                st += World.StateUnits(p, w.Coef);
                if (!p.Bankrupt) pv += World.PrivateUnits(p, w.Coef);
            }
        }
        Assert.Equal((st, pv), w.NationFactoryUnits(Catalog.SteelId));   // カードの分子＝全国工場目標の分子（式は1本）
    }

    // ★国営持分の対称（2026-09-27・線2）：赤字の側（EconomyStep の「国営持分の赤字は国庫が負う」）と同じ持分（World.StateProfitShare＝唯一の定義）で、
    //   市場の外で生産者へ直接払われる代金（輸出代金の分配・造幣局の買い）も国庫へ入る。旧＝費用だけが国庫・代金は所有者POPへ（s4 の英の国有の銀山）。

    [Fact]
    public void 輸出の代金は付加価値の持分で分けられ所得を通る()
    {
        var w = Warm(2055).World;
        var r = w.Regions[0];
        var p = Steel(r);
        foreach (var q in r.Producers) if (q.GoodId == Catalog.SteelId) q.Output = 0;   // 按分を1本に閉じる（この生産者が全額の取り分）
        p.Output = 1.0;
        if (!(p.Scale > 1e-6)) p.Scale = 1.0;
        p.BuiltScale = 0.5 * p.Scale;                                         // 国営持分 1/2
        double f = World.StateProfitShare(p);
        Assert.True(Math.Abs(f - 0.5) < 1e-12, $"前提が崩れた：国営持分が 1/2 でない（{f}）");
        double amount = 1000.0;
        // ★段3-1（2026-09-29・C4）：輸出代金は④の持分（地代のうち国営持分→国庫・残りの地代→持ち主・賃金→労働）で分け、所得（Earned）も同じ額で書く
        //   （旧 PayExportToProducers＝持ち主へ地代と賃金の区別なく全額・国営持分は代金の全額に掛けた）。
        double rs = EconomyStep.RentShareOf(p, r, w.Coef);   // 工場は労働を投入として買う＝付加価値は全て持ち主の側（rs＝1）
        var own = r.Pops[p.OwnerPopIndex];
        double t0 = w.Treasury.Value, led0 = w.TreasuryLedger[(int)TreasuryCat.StateFactory], own0 = own.Savings.Value, ownE0 = own.EarnedPerMonth.Value, base0 = w.BaseMoney.Value, tf0 = w.CumulativeTradeFlow.Value;
        double paid = InternationalMarket.PaySales((null, null), r, Catalog.SteelId, amount, w);   // 払い手＝清算所（世界の外）
        Assert.Equal(amount, paid, 9);
        Assert.Equal(amount * rs * f, w.Treasury.Value - t0, 9);                                    // 地代の国営持分だけ国庫へ
        Assert.Equal(amount * rs * f, w.TreasuryLedger[(int)TreasuryCat.StateFactory] - led0, 9);   // 区分＝国営工場
        Assert.True(own.Savings.Value - own0 >= amount * rs * (1 - f) - 1e-9, "残りの地代が持ち主へ届いていない");
        Assert.Equal(own.Savings.Value - own0, own.EarnedPerMonth.Value - ownE0, 9);                              // 所得にも同じ額（課税の基数）
        Assert.Equal(amount, w.BaseMoney.Value - base0, 6);                                         // 世界の外から＝この国の基礎貨幣が同額増え
        Assert.Equal(amount, w.CumulativeTradeFlow.Value - tf0, 6);                                 //   同じ額が世界の台帳に入る（保存量 D は動かない）

        // 賃金の側（RGO＝地代の取り分が 0〜1）：地代→持ち主・賃金→労働（旧 PayExportToProducers＝全額を持ち主へ・賃金0）。
        Producer? rg = null;
        foreach (var q in r.Producers)
        {
            if (!q.IsRgo || q.OwnerPopIndex < 0 || q.LaborPopIndex < 0 || q.OwnerPopIndex == q.LaborPopIndex || q.OwnerPopIndex >= r.Pops.Count || q.LaborPopIndex >= r.Pops.Count) continue;
            double rq = EconomyStep.RentShareOf(q, r, w.Coef);
            if (rq > 0.01 && rq < 0.99 && World.StateProfitShare(q) == 0) { rg = q; break; }
        }
        Assert.True(rg is not null, "前提が崩れた：地代の取り分が 0〜1 の民営の RGO が無い");
        foreach (var q in r.Producers) if (q.GoodId == rg!.GoodId) q.Output = 0;
        rg!.Output = 1.0;
        double rs2 = EconomyStep.RentShareOf(rg, r, w.Coef);
        var own2 = r.Pops[rg.OwnerPopIndex]; var lab2 = r.Pops[rg.LaborPopIndex];
        double rent2 = amount * rs2, wages2 = amount * (1 - rs2);
        var expect = new System.Collections.Generic.Dictionary<Pop, double>(ReferenceEqualityComparer.Instance);
        void Add(Pop q, double v) => expect[q] = (expect.TryGetValue(q, out var o) ? o : 0) + v;
        if (rg.LandShares is not { } lsr) Add(own2, rent2);   // 地代→持ち主
        else   // ★(930) 土地の持ち分の 4 枠（造幣の試験と同じ形）：割合が正の枠ごとに受け手へ 地代×割合（受け手は試験が州の添字から組む＝0 持ち主・1 聖職者・2 担い手・3 投資家・範囲の外は持ち主）
            for (int k = 0; k < lsr.Length; k++)
            {
                if (!(lsr[k] > 0)) continue;
                int ix = k == 0 ? rg.OwnerPopIndex : k == 1 ? r.ClergyPopIndex : k == 2 ? rg.LaborPopIndex : k == 3 ? r.InvestorPopIndex : -1;
                Add(r.Pops[ix >= 0 && ix < r.Pops.Count ? ix : rg.OwnerPopIndex], rent2 * lsr[k]);
            }
        Add(lab2, wages2);                                                // 賃金→労働
        double o20 = own2.Savings.Value, l20 = lab2.Savings.Value, l2e = lab2.EarnedPerMonth.Value;
        InternationalMarket.PaySales((null, null), r, rg.GoodId, amount, w);
        Assert.Equal(expect.TryGetValue(own2, out var eo) ? eo : 0, own2.Savings.Value - o20, 9);   // 地代→持ち主（4 枠なら貴族の枠）
        Assert.Equal(expect[lab2], lab2.Savings.Value - l20, 9);          // 賃金→労働（4 枠なら農民の自作の枠の地代も）
        Assert.Equal(expect[lab2], lab2.EarnedPerMonth.Value - l2e, 9);   // 賃金も所得（課税の基数）
    }

    /// <summary>★段3-5（2026-09-30・C8＝処理の一元化 段4d）：鋳造の代金は④の持分（InternationalMarket.PaySales＝国内の売上・輸出代金と同じ分け方）＝
    /// 地代のうち国営持分は国庫（区分 StateFactory）・残りの地代は土地の持ち分の 4 枠の受け手（欄が null なら持ち主）・賃金は労働（所得 Earned も同じ額）。在庫のうち輸入の分
    /// （前の月＋この月の輸入の、この月の産出との比）は輸入の捌き手（州の商人）へ。旧＝代金は産出の比で持ち主へ・労働は係数 MintWageShare（④と別の規則）で・
    /// 輸入の在庫も国内の鉱山へ払った。盤面＝密閉1国の仏・銀の生産者1人（国営持分 1/2）・平価の下の銀の在庫を造幣局が平価で引き取る。
    /// ⚠突然変異「代金を持ち主へ全額（④を通さない）」「輸入の分も鉱山へ」で赤。</summary>
    [Theory]
    [InlineData(0.0)]
    [InlineData(3.0)]
    public void 国営持分の造幣の代金は持分の割合だけ国庫へ(double imported)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(1), new NullAgent());   // MoneyThemeTests の造幣局の盤面と同じ（密閉1国）
        var w = sim.World;
        w.Coef.GoldCoverMin = new Share(0.0001); w.Coef.MintParitySells = 0;   // 隔離＝平価の持ち込み（床）だけ（準備の被覆が足りる盤面＝市場買いの予算 0・(1168) で旗 MintBuysAtMarket を焼き込み旗 0 の隔離をこの盤面へ移した）（器 MintFloorRespectsReserve は 2026-10-09 (210) に削除）
        w.MonetaryLaw = MonetaryStandardLaw.Silver;
        int ag = Catalog.SilverId;
        Region? r = null; Producer? p = null;
        foreach (var rr in w.Regions)
            if (r is null && rr.GoodOf(ag) is not null && rr.MerchantPopIndex >= 0 && rr.MerchantPopIndex < rr.Pops.Count)
                foreach (var q in rr.Producers)
                    if (q.GoodId == ag && q.OwnerPopIndex >= 0 && q.OwnerPopIndex < rr.Pops.Count && q.LaborPopIndex >= 0 && q.LaborPopIndex < rr.Pops.Count) { r = rr; p = q; break; }
        Assert.True(r is not null && p is not null, "前提が崩れた：銀の生産者と商人のいる州が無い");
        foreach (var other in w.Regions)   // 首都州以外の銀在庫を0＝州ループが1州に閉じる
            if (!ReferenceEquals(other, r) && other.GoodOf(ag) is not null) other.Markets[ag].Stock = 0;
        foreach (var q in r!.Producers) if (q.GoodId == ag) q.Output = 0;
        p!.Output = 1.0;
        if (!(p.Scale > 1e-6)) p.Scale = 1.0;
        p.BuiltScale = 0.5 * p.Scale;
        double f = World.StateProfitShare(p);
        Assert.True(Math.Abs(f - 0.5) < 1e-12, $"前提が崩れた：国営持分が 1/2 でない（{f}）");
        var m = r.Markets[ag];
        double parity = Catalog.RefPrices[ag];
        m.Price = parity * 0.5; m.Stock = 10.0;   // 平価の下＝造幣局が平価で引き取る
        m.MerchantShare = new Share(imported / (imported + 1.0));   // 在庫の持ち主＝商人（輸入）imported：作り手 1
        double value = m.Stock * Math.Clamp(w.Coef.MintFloorBuyRatePerMonth.Value, 0, 1) * parity;
        double impPart = value * imported / (imported + 1.0), domestic = value - impPart;
        double rs = EconomyStep.RentShareOf(p, r, w.Coef);
        double rent = domestic * rs, wages = domestic - rent;
        var expect = new System.Collections.Generic.Dictionary<Pop, double>(ReferenceEqualityComparer.Instance);
        void Add(Pop q, double v) => expect[q] = (expect.TryGetValue(q, out var o) ? o : 0) + v;
        if (p.LandShares is not { } lsm) Add(r.Pops[p.OwnerPopIndex], rent * (1 - f));   // 残りの地代→持ち主
        else   // ★(923) 土地の持ち分の 4 枠：割合が正の枠ごとに受け手へ 残りの地代×割合（受け手は試験が州の添字から組む＝0 持ち主・1 聖職者・2 担い手・3 投資家・範囲の外は持ち主）
            for (int k = 0; k < lsm.Length; k++)
            {
                if (!(lsm[k] > 0)) continue;
                int ix = k == 0 ? p.OwnerPopIndex : k == 1 ? r.ClergyPopIndex : k == 2 ? p.LaborPopIndex : k == 3 ? r.InvestorPopIndex : -1;
                Add(r.Pops[ix >= 0 && ix < r.Pops.Count ? ix : p.OwnerPopIndex], rent * (1 - f) * lsm[k]);
            }
        Add(r.Pops[p.LaborPopIndex], wages);             // 賃金→労働
        Add(r.Pops[r.MerchantPopIndex], impPart);        // 輸入の分→捌き手の商人
        var s0 = new System.Collections.Generic.Dictionary<Pop, (double S, double E)>(ReferenceEqualityComparer.Instance);
        foreach (var q in r.Pops) s0[q] = (q.Savings.Value, q.EarnedPerMonth.Value);
        double t0 = w.Treasury.Value, led0 = w.TreasuryLedger[(int)TreasuryCat.StateFactory];
        double D(World x) => x.BaseMoney.Value - x.CumulativeTradeFlow.Value - x.CumulativeGoldMinted.Value - x.CumulativeFiatIssued.Value;
        double d0 = D(w), minted0 = w.CumulativeGoldMinted.Value;
        var mint = typeof(Simulation).GetMethod("MintGold", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        Assert.NotNull(mint);
        mint!.Invoke(sim, null);
        Assert.Equal(value, w.CumulativeGoldMinted.Value - minted0, 9);                        // 前提：造幣が1回だけ平価で立った
        Assert.Equal(rent * f, w.Treasury.Value - t0, 9);                                       // 地代のうち国営持分の割合だけ国庫へ
        Assert.Equal(rent * f, w.TreasuryLedger[(int)TreasuryCat.StateFactory] - led0, 9);
        foreach (var q in r.Pops)
        {
            double want = expect.TryGetValue(q, out var v) ? v : 0;
            Assert.Equal(want, q.Savings.Value - s0[q].S, 9);   // ④の持分と輸入の捌き手だけが受け取る（ほかの POP は動かない）
            Assert.Equal(want, q.EarnedPerMonth.Value - s0[q].E, 9);    // 受け取りは所得（課税の基数）を通す
        }
        Assert.True(Math.Abs(D(w) - d0) <= 1e-9 * Math.Max(1.0, Math.Abs(d0)), $"保存量Dが動いた {d0}→{D(w)}");   // 受け手が変わるだけ＝鋳造の台帳と基礎貨幣は対
    }
    // ===== (260) 線E：発見の門が閉じた生産者には国営の棟が建たない =====
    // 門が閉じた個体に着工すると完成の月に技術ゲート0の操業規模0が操業規模を0に置く＝不活性の設備になる（英 1903-22 国営 513・門 431）。
    // 期待値は「着工も意志も起きない」「別の開いた個体に付く」で書く（Discovery.Gate の値を期待値にしない＝同語反復にしない）。

    /// <summary>門が閉じた生産者（発見の表の行を持ち未解禁・同じ財に門が開いた個体が無い）を持つ州と個体。</summary>
    private static (int ri, Region r, Producer p) 門が閉じた生産者(World w)
    {
        for (int ri = 0; ri < w.Regions.Count; ri++)
        {
            var r = w.Regions[ri];
            foreach (var p in r.Producers)
            {
                if (p.DiscoveryRow < 0 || p.GoodId < 0 || Catalog.Goods[p.GoodId].Tier == GoodTier.Service) continue;
                if (r.Producers.Any(q => q.GoodId == p.GoodId && Discovery.Gate(r, q) > 0)) continue;
                return (ri, r, p);
            }
        }
        throw new Xunit.Sdk.XunitException("門が閉じた生産者が1つも無い＝ハーネスが空回りしている");
    }

    [Fact]
    public void 門が閉じた生産者には着工も意志も立たない()
    {
        var w = Warm(2060).World;
        var (ri, r, p) = 門が閉じた生産者(w);
        var t = World.FindFactory(r, p.GoodId)!;             // 動詞が掴む個体（同じ財の他の個体も全て閉じている）
        Assert.True(double.IsNaN(UtilityAgent.FacilityBuildScore(w, r, t).Score), "門が閉じた個体が着工の候補に上がる");
        Assert.False(w.CanBuildFactory(ri, p.GoodId).Ok);
        Assert.False(w.BuildFactory(ri, p.GoodId));
        Assert.False(w.SetStateTarget(ri, p.GoodId, 1));
        Assert.Equal(0, t.StateTarget);                       // 着工できない意志を残さない（残ると未達の意志が州を止め続ける）
        Assert.True(t.ConstructionLeft <= 0, "門が閉じた個体に工事が立った");
        w.SetFactoryTarget(p.GoodId, 5);                      // 全国目標の展開も閉じた州には意志を置かない（最初の州の代用も）
        w.StepStateSales(); w.StepStateTargets();
        Assert.Equal(0, t.StateTarget);
        Assert.True(t.ConstructionLeft <= 0);
    }

    [Fact]
    public void 閉じた旧レシピの持分があっても着工と意志は開いた後継に付く()
    {
        var w = Warm(2061).World;
        Region? rr = null; int ri = -1; Producer? old = null, succ = null;
        for (int i = 0; i < w.Regions.Count && old is null; i++)
        {
            var r = w.Regions[i];
            if (r.Discovered is null) continue;
            foreach (var a in r.Producers)
            {
                if (a.RetiredByRow < 0 || a.RetiredByRow >= r.Discovered.Length) continue;
                var s = r.Producers.FirstOrDefault(q => q != a && q.GoodId == a.GoodId && q.RetiredByRow < 0 && q.DiscoveryRow < 0);   // 常に開いている後継
                if (s is null) continue;
                rr = r; ri = i; old = a; succ = s; break;
            }
        }
        Assert.NotNull(old);                                  // 対照＝退場するレシピと後継が並ぶ州がある
        rr!.Discovered![old!.RetiredByRow] = true;            // 後継の発見＝旧レシピの門が閉じる
        Assert.False(Discovery.Gate(rr, old) > 0);
        old.BuiltScale = w.Coef.FactoryBuildScale;            // 旧レシピに国営の持分が残っている
        old.StateTarget = World.StateUnits(old, w.Coef);
        Assert.Same(succ, World.FindFactory(rr, old.GoodId)); // 閉じた持分に引かれない
        int before = old.StateTarget;
        w.SetStateTarget(ri, old.GoodId, 1);
        Assert.Equal(before, old.StateTarget);                // 旧レシピに意志も工事も立たない
        Assert.True(old.ConstructionLeft <= 0);
        Assert.Equal(1, succ!.StateTarget);                   // 意志は後継に立つ
    }

    /// <summary>(1497) 役務の財（学校・病院・労働ほか）は工場として建てられない＝国営の意志の入口も同じ式で弾く。
    /// 手で意志 2 を置いてから 1 を頼む＝門が無い実装は発見の門が開いていれば 1、閉じていれば 0 に書き換えるので、どちらでも赤になる。</summary>
    [Fact]
    public void 役務の財には国営の意志が立たない()
    {
        var w = Warm(2025).World;
        var r = w.Regions[0];
        int checkedGoods = 0;
        foreach (var g in Catalog.Goods)
        {
            if (g.Tier != GoodTier.Service) continue;
            var p = World.FindFactory(r, g.Id);
            if (p is null) continue;
            checkedGoods++;
            p.StateTarget = 2;
            Assert.False(w.SetStateTarget(0, g.Id, 1), $"{g.Name}：役務の財に国営の意志の入口が開いている");
            Assert.Equal(2, p.StateTarget);                   // 意志は呼ぶ前のまま
            Assert.True(p.ConstructionLeft <= 0, $"{g.Name}：役務の財に工事が立った");
            Assert.False(w.BuildFactory(0, g.Id));
        }
        Assert.True(checkedGoods >= 1, "対照：州 0 に役務の生産者が無い＝ハーネスが空回りしている");
        Assert.True(w.SetStateTarget(0, Catalog.SteelId, 1) || Steel(r).StateTarget == 1, "役務でない財（鋼）まで弾いている");
    }

    /// <summary>全産業の国有化でも、農家の手仕事（家内工業）の行は接収しない（工場の選びと同じ述語）。旧は接収し、カウンターが指さない行なので売り戻せなかった。</summary>
    [Fact]
    public void 全産業の国有化は家内工業を接収しない()
    {
        var sim = Warm(2027);
        var w = sim.World;
        w.Coef.NationalizationSeizureRate = 0.25; w.Coef.SeizureResistanceWeight = 0.0;
        w.NationalizeAll = true;
        int homes = 0, seized = 0;
        foreach (var r in w.Regions) r.NationalizedMask = w.NationalizedMask();
        var home = w.Regions.SelectMany(r => r.Producers).Where(p => p.RecipeName == Simulation.HouseholdRecipeName).ToList();
        foreach (var p in home) if (p.Scale > 1e-6) homes++;
        Assert.True(homes > 0, "前提：操業している家内工業が無い");
        w.StepStateTargets();
        foreach (var p in home) { Assert.Equal(0.0, p.BuiltScale); Assert.Equal(0, p.StateTarget); }
        foreach (var r in w.Regions) foreach (var p in r.Producers) if (p.RecipeName != Simulation.HouseholdRecipeName && p.BuiltScale > 0) seized++;
        Assert.True(seized > 0, "対照：工場の接収が走っていない");
    }

    /// <summary>州の上限（StateTargetMax）に達した州は、全国の目標の置き先に選ばない（旧は点の高い州が上限でも選び続け、ほかの州へ進まなかった）。</summary>
    [Fact]
    public void 全国工場目標は上限に達した州を飛ばす()
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.France()], seed: 1789);
        for (int q = 0; q < 4; q++) sim.StepQuarter();   // 州ごとに値段と人が分かれ、点に差が付く
        var w = sim.Nations[0].World;
        w.Coef.StateTargetMax = 2;
        void Fill(Region r, Producer p) { p.ConstructionLeft = 0; p.StateTarget = 2; p.BuiltScale = 2 * FactoryEquipment.UnitSeats(p, w.Coef, r.SlotsPlaced); }
        double Score((Region R, Producer P) s) => UtilityAgent.FacilityBuildScore(w, s.R, s.P).Score;
        foreach (var good in Catalog.Goods)
        {
            int g = good.Id;
            if (good.Tier == GoodTier.Service) continue;
            var sites = new List<(Region R, Producer P)>();
            foreach (var r in w.Regions) if (World.FindFactory(r, g) is { Bankrupt: false } p && Discovery.Gate(r, p) > 0) sites.Add((r, p));
            if (sites.Count < 2) continue;
            foreach (var s in sites) Fill(s.R, s.P);
            if (sites.Any(s => !double.IsFinite(Score(s)))) continue;
            var open = sites.OrderBy(Score).First();   // 上限に達していないのは点の一番低い州だけ
            open.P.StateTarget = 0; open.P.BuiltScale = 0;
            if (!sites.Any(s => s.P != open.P && Score(s) > Score(open))) continue;   // 盤の前提：上限の州の方が点が高い
            w.SetFactoryTarget(g, 1); w.GoodFactoryTarget[g] = 1000;
            w.StepStateTargets();
            Assert.Equal(1, open.P.StateTarget);
            foreach (var s in sites) if (s.P != open.P) Assert.Equal(2, s.P.StateTarget);
            Fill(open.R, open.P);   // 全ての州が上限＝何もしない
            w.StepStateTargets();
            foreach (var s in sites) Assert.Equal(2, s.P.StateTarget);
            return;
        }
        Assert.Fail("前提：上限の州の方が点の高い盤を作れる財が無い");
    }
}
