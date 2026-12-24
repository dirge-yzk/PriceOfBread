using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>★保存量の番人（2026-09-03・キューD-36／出典 トリアージ 2-D 10-1e）。
///
/// ⚠**きっかけ**：保存量プローブ（`Simulation.ConservationProbe`＝leakhunt）は**Runner のコマンドでしか有効にならない**＝
/// フルスイートでは一度も走っていなかった。⚠貨幣の蒸発は「破綻」ではなく**静かに数字が痩せる**ので、
/// テストが緑でも起きる（実例＝汚職 Distribute の無言リターンで seed25/27 が落ちた 2026-07）。
///
/// ★D-36 の元の案は「leakhunt/savetest をバッチのゲートへ」だったが、savetest 側は既に A-06 で
/// **2段構え**（短距離を xUnit に常設・長距離300Qは受け入れで手動）に決着している。⇒ 保存量も同じ形に揃える。
///
/// ⚠**静的フラグ（ConservationProbe）は使わない**：xUnit はテストクラスを並列に走らせるので、
/// 静的フラグを立てると**他のテストの世界まで数え込んで偽陽性になる**。
/// ★代わりに**このテストが自分で不変量を計算する**＝並列安全・新しい状態を1つも増やさない。
/// ⚠プローブの細かい粒度（サブステップ単位で現場を特定する）は**診断の道具**であって検出には要らない
/// ＝四半期境界で D が動けばどこかで漏れている。現場の特定は leakhunt を手で走らせる。</summary>
public class ConservationTests
{
    /// <summary>保存量 D ＝ 基礎貨幣 − 累積台帳（貿易/鋳造/不換発行）。
    /// ★内部でいくら金が動いても、台帳に記帳されている限り D は動かない。動いたら**記帳漏れ**である。</summary>
    private static double D(World w)
        => w.BaseMoney.Value - w.CumulativeTradeFlow.Value - w.CumulativeGoldMinted.Value - w.CumulativeFiatIssued.Value;

    [Fact]
    public void 多国の走行で保存量Dが動かない()
    {
        var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new UtilityAgent());
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.Diplomacy.Log.Enabled = false;
        sim.StartWarmup();

        int n0 = sim.Nations.Count;
        var baseline = new double[n0];
        var money0 = new double[n0];
        for (int i = 0; i < n0; i++) { baseline[i] = D(sim.Nations[i].World); money0[i] = sim.Nations[i].World.BaseMoney.Value; }
        int moved = 0;   // ★下の生存確認用（この番人が眠っていないことを同じ走行で確かめる）

        const int Q = 12;
        for (int q = 0; q < Q; q++)
        {
            sim.StepQuarter();
            // ⚠国は増減しうる（建国・再統合）ので**開幕から居る国だけ**を見る＝新しい国の初期Dを違反と誤判定しない。
            //   参照同一性でなく添字で見るのは、Nations の並びが開幕の n0 件について安定だから（分離独立は末尾に足される）。
            int upto = System.Math.Min(n0, sim.Nations.Count);
            for (int i = 0; i < upto; i++)
            {
                var w = sim.Nations[i].World;
                double d = D(w);
                // ⚠割譲・併合・分離は**国をまたいで**貨幣を動かすので、当事国の D は正当に動く。
                //   ここは短距離（12四半期）＝領土移動がまだ起きない帯で見る＝偽陽性を作らずに記帳漏れだけを捕まえる。
                Assert.True(System.Math.Abs(d - baseline[i]) <= 1e-4,
                    $"{w.SelfPower?.Name}：保存量Dが動いた（{baseline[i]:F6} → {d:F6}／Δ={d - baseline[i]:F6}）"
                    + "＝どこかで台帳に記帳せずに貨幣を作った/消した。現場の特定は `leakhunt <seed> <四半期>` を手で走らせること。");
                baseline[i] = d;   // 次の四半期は今回値と比べる（累積でなく差分で見る＝1回の跳びを最初の四半期で捕まえる）
                if (System.Math.Abs(w.BaseMoney.Value - money0[i]) > 1e-4) moved++;
            }
        }
        // ★J-011（2026-09-03）：**輸出利潤経路が動いていること**もここで見る＝旧 `ExportRevenueTests` が
        //   単一国の世界市場（`Trade.cs`）で見ていた検査を、**実ゲームが通る二国間経路**へ移した。
        //   ⚠2026-09-29（段3-1）から輸出代金は全額が清算所（世界の外）から④の持分（持ち主・国庫・労働）へ（InternationalMarket.PaySales・旧＝係数 ExportRevenueToProducers の半分だけ持ち主へ直接）
        //   ＝**貨幣が国境をまたいで POP へ直接動く**経路。上のD不変が壊れやすい場所そのもの。
        double exported = 0;
        foreach (var n in sim.Nations)
            if (n.World.ExportsByGood is { } eg) foreach (var v in eg) if (v > 0) exported += v;
        Assert.True(exported > 0, "この走行では輸出が1件も起きていない＝輸出利潤経路が検証できていない（テストの前提が崩れている）");

        // ★生存確認（⚠恒真な番人を作らないための一行）：上の検査は「Dが動かない」なので、
        //   **貨幣がそもそも1円も動かない世界**でも緑になる。基礎貨幣が実際に動いていることを同じ走行で確かめる
        //   ＝Dが不変なのは「何も起きていないから」ではなく「台帳が閉じているから」だ、と言えるようにする。
        Assert.True(moved > 0,
            "この走行では基礎貨幣が一度も動いていない＝保存の検査が**何も検査していない**。"
            + "経済が止まっているか、テストの前提（助走後に12四半期回す）が壊れている。");
    }

    // ================================================================================================
    // ★世界の合計の番人（fis-21・2026-09-26・回0-4）。
    // ⚠国ごとの番人（上の D 不変・Invariants の貨幣保存/人口保存）は**片側記帳**を拾えない：
    //   A国が「外へ払った」と記帳して払った金が誰にも届かない（B国も記帳しない）と、A も B も自分の台帳は閉じている。
    //   世界全体の合計だけがそれを見つける。⇒ 世界の総人口と世界の基礎貨幣を、**正当な湧き口と消え口だけ**で説明できるかを見る。
    //   人口：Σ現存国の全州（分離した州を含む）の人口 −（出生 − 戦争以外の死亡 − 戦死）の累積（一度でも居た国の全部）＝一定。
    //   貨幣：Σ現存国の基礎貨幣 −（鋳造 + 不換発行）の累積（一度でも居た国の全部）＝一定。
    // ★回1-2（2026-09-27・国際移民を閉じる）：旧＝国際移民の世界プール（WorldMigrationPoolFrac＝ゲーム外から人と持参金が湧く既知の湧き口）を
    //   この番人の世界では係数で0にして合わせていた＝プールそのものを削除したので、既定の世界のまま締める（差し引きなし）。
    // ★人口には国を持たない勢力（抽象標的）の植民地の住民も数える（回1-2・作者裁定 2026-09-26「住民が消えるのは好ましくない」）
    //   ＝奪われて州になる（PromoteColonyToRegion）のも、J-006 の吸収で同名の州へ運ばれるのも、世界の中の移転。
    //   ⚠植民地（Colony オブジェクト）の蓄えは貨幣の台帳の外のまま（抽象標的の植民地は蓄えを積まない＝Colonial.Step は国の植民地だけ）。
    // ★状態は1つも増やさない（出生と死亡の累積 World.DiagBirths/DiagDeaths は popprobe の計器と共用の純記帳）。
    // ⚠静的フラグ（ConservationProbe）は使わない（上と同じ理由＝並列のテストを数え込む）＝このテストが自分で合計を取る。

    private sealed class WorldLedgerRun
    {
        public readonly List<string> PopBreaks = [], MoneyBreaks = [], DebtBreaks = [];
        public double PopMoved, MoneyMoved, PopUnexplained, MoneyUnexplained, DebtMax;
        /// <summary>人の居ない層に残った物。鍵＝欄と階級の組、値＝件数と最初の現場。</summary>
        public readonly SortedDictionary<string, (int Count, string First)> EmptyPopLeft = new(System.StringComparer.Ordinal);
        public int EmptyPopSeen;   // 人の居る州の、人の居ない層をのべ何回見たか（0＝番人が何も検査していない）
        public const int ShortQuarters = 40;   // 常設の長さ（約40秒）。全長（668四半期・約7分）は下の番人＝保存則に触る回でだけ回す（Category=FullLength）
        public readonly int Quarters;

        public WorldLedgerRun(int quarters)
        {
            Quarters = quarters;
            var sim = new MultiNationSim(WorldData.Nations(), 1789UL, _ => new UtilityAgent());   // ★既定の世界（回1-2 で世界プールの差し引きを外した）
            foreach (var n in sim.Nations) n.TelemetryEnabled = false;
            sim.Diplomacy.Log.Enabled = false;
            sim.StartWarmup();
            var seen = new List<Simulation>(sim.Nations);   // 一度でも居た国（再統合で消えた国の出生・死亡・鋳造の累積も数え続ける）
            var seenSet = new HashSet<Simulation>(sim.Nations);
            var t0 = Totals();
            double gPop = t0.Pop - t0.Created, gMoney = t0.Money - t0.Minted;
            HashSet<Pop> emptyBefore = [];   // 前の四半期の末に空だった層
            for (int q = 0; q < Quarters; q++)
            {
                var before = new Dictionary<Simulation, (double Pop, double Created, double Money, double Minted)>();
                foreach (var n in seen) before[n] = NationTotals(n);
                sim.StepQuarter();
                foreach (var n in sim.Nations) if (seenSet.Add(n)) seen.Add(n);
                var t = Totals();
                double nPop = t.Pop - t.Created, nMoney = t.Money - t.Minted;
                if (System.Math.Abs(nPop - gPop) > 1e-6 * System.Math.Max(1.0, t.Pop))
                {
                    PopBreaks.Add($"Q{q + 1}（{sim.Year}年）：出生・死亡・戦死で説明できない世界の総人口の増減 {nPop - gPop:+0.0;-0.0}（総人口 {t.Pop:F0}）"
                                  + Culprits(before, x => x.Pop - x.Created));
                    PopUnexplained += nPop - gPop;
                }
                if (System.Math.Abs(nMoney - gMoney) > 1e-6 * System.Math.Max(1.0, System.Math.Abs(t.Money)))
                {
                    MoneyBreaks.Add($"Q{q + 1}（{sim.Year}年）：鋳造・不換発行で説明できない世界の基礎貨幣の増減 {nMoney - gMoney:+0.0;-0.0}（世界の基礎貨幣 {t.Money:F0}）"
                                    + Culprits(before, x => x.Money - x.Minted));
                    MoneyUnexplained += nMoney - gMoney;
                }
                PopMoved += System.Math.Abs(t.Pop - t0.Pop); MoneyMoved += System.Math.Abs(t.Money - t0.Money);
                gPop = nPop; gMoney = nMoney;   // 差分で見る＝1回の跳びを最初の四半期で捕まえる（累積させない）
                // ★債務は債務者について行く（2026-09-29 S3b＝輸入の為替手形）：現存国ごとに 家計の与信＝その国の POP の債務の和（割譲・建国・再併合・越境移民の後も）
                foreach (var n in sim.Nations)
                {
                    var w = n.World; double debt = 0;
                    foreach (var r in w.Regions) foreach (var p in r.Pops) debt += p.Debt.Value;
                    double hh = (w.Bank!.HouseholdLoans).Value;
                    if (hh > DebtMax) DebtMax = hh;
                    if (System.Math.Abs(hh - debt) > 1e-6 * System.Math.Max(1.0, System.Math.Abs(hh) + debt))
                        DebtBreaks.Add($"Q{q + 1}（{sim.Year}年）：{w.SelfPower?.Name}：家計の与信 {hh:F3} ≠ POP の債務の和 {debt:F3}");
                }
                emptyBefore = LookAtEmptyPops(q, emptyBefore);
            }

            // 空の線（1e-12）と州に人が居る線（1e-9）は EmptyPopEstate と同じ
            HashSet<Pop> LookAtEmptyPops(int q, HashSet<Pop> before)
            {
                HashSet<Pop> now = [];
                foreach (var n in sim.Nations)
                    foreach (var r in n.World.Regions)
                    {
                        double live = 0;
                        foreach (var p in r.Pops) if (p.Size > 1e-12) live += p.Size;
                        foreach (var p in r.Pops)
                        {
                            if (p.Size > 1e-12) continue;
                            now.Add(p);
                            if (!(live > 1e-9)) continue;
                            EmptyPopSeen++;
                            foreach (var (f, name, flow) in PopMoney)
                            {
                                if (flow && !before.Contains(p)) continue;   // 月の途中で空いた層は先月の稼ぎを正しく持つ＝1 回目の空では月の欄を見ない
                                UnitValues.TryToDouble(f.GetValue(p), out double v);
                                if (System.Math.Abs(v) <= 1e-9) continue;   // 按分の引き算の端数（1e-15 の桁）は残りと数えない。数でない値は当たる
                                string key = $"{name}／{p.ClassName}";
                                EmptyPopLeft[key] = EmptyPopLeft.TryGetValue(key, out var e)
                                    ? (e.Count + 1, e.First)
                                    : (1, $"Q{q + 1}（{sim.Year}年）：{n.World.SelfPower?.Name}・{r.Name}・{p.ClassName}：{name} {v:G6}");
                            }
                        }
                    }
                return now;
            }

            (double Pop, double Created, double Money, double Minted) Totals()
            {
                double pop = 0, money = 0, created = 0, minted = 0;
                foreach (var n in seen)
                {
                    var (p, c, m, mi) = NationTotals(n);
                    pop += p; created += c; money += m; minted += mi;
                }
                foreach (var ap in sim.Diplomacy.Powers)   // 抽象標的（Nation の無い勢力）の植民地の住民
                    if (ap.Nation is null) foreach (var col in ap.ColonyList) pop += System.Math.Max(0, col.PopSize);
                minted += sim.Diplomacy.CumulativeFxResidual;   // ★段3-1（A7）：為替の換算で世界の名目の基礎貨幣が動く分（清算所の台帳）＝鋳造・不換発行と並ぶ正当な湧き口と消え口
                return (pop, created, money, minted);
            }
            // 国ごと：人口と基礎貨幣は現存国だけ（消えた国の州と金は親へ移っている）／出生・死亡・戦死・鋳造・不換発行の累積は一度でも居た国の全部
            (double Pop, double Created, double Money, double Minted) NationTotals(Simulation n)
            {
                var w = n.World;
                bool alive = sim.Nations.Contains(n);
                double p = 0;
                if (alive) foreach (var r in w.Regions) p += r.SumPopulation();   // ⚠分離した州（Seceded）も数える＝分離で人は消えない
                return (p, w.DiagBirths - w.DiagDeaths - w.WarDeadCumulative, alive ? w.BaseMoney.Value : 0, w.CumulativeGoldMinted.Value + w.CumulativeFiatIssued.Value);
            }
            // 現場の手掛かり＝国ごとの「説明できない増減」の上位3（国をまたぐ移転は両側に出る＝片側だけ大きい国が現場）
            string Culprits(Dictionary<Simulation, (double Pop, double Created, double Money, double Minted)> b,
                            System.Func<(double Pop, double Created, double Money, double Minted), double> g)
            {
                var d = new List<(string Name, double Delta)>();
                foreach (var n in seen)
                {
                    double v = g(NationTotals(n)) - (b.TryGetValue(n, out var bb) ? g(bb) : 0);
                    if (System.Math.Abs(v) > 1e-9) d.Add((n.World.SelfPower?.Name ?? n.World.Region.Name, v));
                }
                d.Sort((x, y) => System.Math.Abs(y.Delta).CompareTo(System.Math.Abs(x.Delta)));
                var top = new System.Text.StringBuilder("　国ごとの内訳の上位：");
                for (int i = 0; i < System.Math.Min(3, d.Count); i++) top.Append($"{d[i].Name} {d[i].Delta:+0.0;-0.0}　");
                return top.ToString();
            }
        }
    }
    private static readonly System.Lazy<WorldLedgerRun> WorldRun = new(() => new WorldLedgerRun(WorldLedgerRun.ShortQuarters));
    private static readonly System.Lazy<WorldLedgerRun> WorldRunFull = new(() => new WorldLedgerRun(Coefficients.GameQuarters));

    /// <summary>★家計の与信は国ごとに POP の債務の和（2026-09-29 S3b）＝輸入の為替手形の債務の記録（Pop.Debt）と貨幣（Bank.HouseholdLoans）は
    /// 同じ額で書き（Bank.Lend の1本）、POP が国をまたぐと与信も受け入れ国の銀行へ移る（Bank.Carry）。⚠突然変異「割譲で与信を移さない」で赤（全長）。</summary>
    [Fact]
    public void 家計の与信は国ごとにPOPの債務の和に等しい()
    {
        var run = WorldRun.Value;
        Assert.True(run.DebtMax > 0, "手形が一度も振り出されていない＝番人が何も検査していない");
        Assert.True(run.DebtBreaks.Count == 0, $"{run.DebtBreaks.Count} 件：\n" + string.Join("\n", run.DebtBreaks.Take(8)));
    }

    /// <summary>人の層（<see cref="Pop"/>）が持つ、お金の型の欄の全て。反射でたどる＝新しい欄は登録しなくても見る。Flow＝月の欄。</summary>
    private static readonly (System.Reflection.FieldInfo F, string Name, bool Flow)[] PopMoney = MoneyFieldsOfPop();
    private static (System.Reflection.FieldInfo, string, bool)[] MoneyFieldsOfPop()
    {
        System.Type[] money = [typeof(MoneyStock), typeof(MoneyPerMonth), typeof(MoneyPerYear)];
        var rows = new List<(System.Reflection.FieldInfo, string, bool)>();
        foreach (var f in typeof(Pop).GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic))
        {
            var t = System.Nullable.GetUnderlyingType(f.FieldType) ?? f.FieldType;
            if (money.Contains(t)) rows.Add((f, f.Name == "_savings" ? nameof(Pop.Savings) : f.Name, t != typeof(MoneyStock)));
            else Assert.False(money.Contains(t.GetElementType()) || t.GetGenericArguments().Any(money.Contains), $"Pop.{f.Name}：お金の型の入れ物をこの番人が読めない（読み方を足す）");
        }
        return [.. rows];
    }

    /// <summary>人の居ない層に物が残る、今ある違反の名簿（欄と階級の組→起票）。直す線が行を消す（残すと赤）。
    /// 名簿に在る種類は、件数や額が増えても、別の道から起きても見えない＝その種類を守るのは行を消した後。</summary>
    private static readonly Dictionary<string, string> EmptyPopKnown = new()
    {
        // 相続（EmptyPopEstate）が貯蓄だけを移す。貯蓄 0 の空の層は払い手に並ばず素通りする＝移す物を足す時は入口の条件も広げる
        ["Debt／商人"] = "0 の 264",
        // 国債も同じ。開幕の配り（Fiscal.SeedBondHoldings）が人の居ない投資家にも持たせる
        ["BondHoldings／商人"] = "起票待ち（国債）",
        ["BondHoldings／資本家"] = "起票待ち（国債）",
        // 流通のマージン・輸入品と作り手の居ない財の売上（EconomyStep）を、人が居るかを見ずに商人の口座へ入れる
        ["EarnedPerMonth／商人"] = "起票待ち（商人の稼ぎ）",
        ["LastEarnedPerMonth／商人"] = "起票待ち（商人の稼ぎ）",
        // 産地の地代などを、受け手（持ち主・聖職者・働き手・投資家）が居るかを見ずに口座へ入れる（EconomyStep）
        ["EarnedPerMonth／資本家"] = "起票待ち（資本家の稼ぎ）",
        ["LastEarnedPerMonth／資本家"] = "起票待ち（資本家の稼ぎ）",
        ["LandRentPerMonth／資本家"] = "起票待ち（資本家の稼ぎ）",
    };

    /// <summary>人数 0 の層にお金・借り・国債と、月の欄（稼ぎ・払い・地代など）が残らない。⚠突然変異「相続の段を止める」「空の商人へ手形を貸す」で赤。</summary>
    [Fact]
    public void 人の居ない層にお金と借りが残らない()
    {
        var run = WorldRun.Value;
        Assert.True(run.EmptyPopSeen > 0, "人の居ない層が一度も現れていない＝番人が何も検査していない");
        var bad = run.EmptyPopLeft.Where(e => !EmptyPopKnown.ContainsKey(e.Key)).Select(e => $"  名簿に無い種類［{e.Key}］{e.Value.Count} 件・最初＝{e.Value.First}")
            .Concat(EmptyPopKnown.Where(e => !run.EmptyPopLeft.ContainsKey(e.Key)).Select(e => $"  もう当たらない行（名簿から消す）［{e.Key}］{e.Value}")).ToList();
        Assert.True(bad.Count == 0,
            $"人の居ない層（のべ {run.EmptyPopSeen} 回見た）に残る物が名簿と違う：\n" + string.Join("\n", bad)
            + "\n稼ぎ・地代の新しい種類は、名簿に在る原因（人の居ない受け手へ払う EconomyStep の段）が別の階級で現れた物かもしれない＝触った覚えが無ければ、まず名簿の同じ欄の起票を見る。");
    }

    [Fact]
    [Trait("Category", "FullLength")]
    public void 家計の与信は全長でも国ごとにPOPの債務の和に等しい()
    {
        var run = WorldRunFull.Value;
        Assert.True(run.DebtMax > 0, "手形が一度も振り出されていない＝番人が何も検査していない");
        Assert.True(run.DebtBreaks.Count == 0, $"{run.DebtBreaks.Count} 件：\n" + string.Join("\n", run.DebtBreaks.Take(8)));
    }

    /// <summary>★輸送の容量は州と一緒に移る（2026-09-30 (118)）：割譲（Territory.TransferRegion）で、出ていく州の取り分（清算と同じ規則 Transport.RegionShare）の
    /// 鉄道と船が受け手へ移る＝両国の和は変わらない・送り手の残る州の容量は前と同じ（潜在量比例）・汽船の割合は容量で加重して混ざる。
    /// 建国（SpawnSecededNations）の新しい国は移った州の容量を持って生まれる（旧＝船腹0・鉄道0）。⚠突然変異「移さない」「建国で受け取らない」「汽船の割合を混ぜない」で赤。</summary>
    [Fact]
    public void 輸送の容量は割譲と建国で州と一緒に移る()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
        uk.ShipCapacity = 1000; uk.ShipSteamShare = new Share(0.5);
        fr.ShipCapacity = 200; fr.ShipSteamShare = new Share(0.0);
        int k = 0; foreach (var q in uk.Regions) q.LastTradePotential = ++k;   // 州ごとに違う潜在量（清算の配分の入力）
        // ★(1097) 鉄道は州の線路（準備の書き方・旗 RailByRegion は (1702) で焼き込み済み）。英の州の線路は潜在量の比と違う形（k²）で和 400＝旧の規則（送り手の容量×取り分）とは違う値が移る盤面
        double kk = 0; int k2 = 0; foreach (var q in uk.Regions) { ++k2; kk += k2 * k2; }
        k2 = 0; foreach (var q in uk.Regions) { ++k2; q.RailTrack = 400.0 * k2 * k2 / kk; }
        foreach (var q in fr.Regions) q.RailTrack = 0;
        var r = uk.Regions.Find(x => x.Id != 0)!;
        var b = Transport.ShareBasis(uk);
        double sh = Transport.RegionShare(b, r);
        Assert.True(sh > 0 && sh < 1, $"前提が崩れた：取り分が 0..1 の内側でない（{sh}）");
        var rest = new System.Collections.Generic.Dictionary<Region, double>();
        foreach (var q in uk.Regions) if (q != r) rest[q] = uk.ShipCapacity * Transport.RegionShare(b, q);
        double tr0 = r.RailTrack;   // ★(1097) 移る州の線路（移しの前）
        Assert.True(Math.Abs(tr0 - 400.0 * sh) > 1e-6, $"前提が崩れた：州の線路が送り手の容量×取り分と同じ（{tr0}）＝旧と新の規則を見分けられない");
        Territory.TransferRegion(uk, fr, r, Territory.Rehoming.Ceded);
        Assert.Equal(1200.0, uk.ShipCapacity + fr.ShipCapacity, 9);
        Assert.Equal(400.0, uk.RailCapacity + fr.RailCapacity, 9);
        Assert.Equal(1000.0 * (1 - sh), uk.ShipCapacity, 9);
        Assert.Equal(tr0, fr.RailCapacity, 9);   // ★(1097) 移った州の線路がそのまま移る（§0-2 ★(1096) ①で書き換えた・旧＝送り手の容量×取り分 400×sh〔(118) の推奨の規則〕）
        Assert.Equal(tr0, r.RailTrack);
        Assert.Equal(0.5 * 1000.0 * sh / (200.0 + 1000.0 * sh), fr.ShipSteamShare.Value, 12);
        var b2 = Transport.ShareBasis(uk);
        foreach (var (q, before) in rest) Assert.Equal(before, uk.ShipCapacity * Transport.RegionShare(b2, q), 9);   // 残る州の容量は前と同じ

        // 建国：新しい国は出ていく州の取り分の容量を持って生まれる
        double ship0 = uk.ShipCapacity, rail0 = uk.RailCapacity;
        var sec = uk.Regions.Find(x => x.Id != 0 && x != r)!;
        double secT0 = sec.RailTrack;   // ★(1097) 建国で出ていく州の線路
        double sh2 = Transport.RegionShare(Transport.ShareBasis(uk), sec);
        int n0 = sim.Nations.Count;
        uk.PendingSecessionWars = [sec];
        sim.SpawnSecededNations();
        Assert.Equal(n0 + 1, sim.Nations.Count);
        var nw = sim.Nations[^1].World;
        Assert.Contains(sec, nw.Regions);
        Assert.Equal(ship0 * sh2, nw.ShipCapacity, 9);
        Assert.Equal(secT0, nw.RailCapacity, 9);   // ★(1097) 出ていった州の線路がそのまま新しい国の線路（§0-2 ★(1096) ①で書き換えた・旧＝送り手の容量×取り分 rail0×sh2）
        Assert.Equal(rail0, uk.RailCapacity + nw.RailCapacity, 9);
        Assert.Equal(ship0, uk.ShipCapacity + nw.ShipCapacity, 9);
        Assert.Equal(0.5, nw.ShipSteamShare.Value, 12);
    }

    /// <summary>★債務は債務者について行く（2026-09-29 S3b）：州の割譲（Territory.TransferRegion）と越境移民（MoveMigrants）で、POP の債務の分の
    /// 家計の与信が受け入れ国の銀行へ移り、運ぶ基礎貨幣＝貯蓄−債務＝両国の D が閉じる。⚠突然変異「与信を移さない」で赤。</summary>
    [Fact]
    public void 債務は割譲と越境移民で債務者について行く()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
        var r = uk.Regions[1];
        Assert.True(r.MerchantPopIndex >= 0, "前提が崩れた：割譲する州に商人が居ない");
        var mer = r.Pops[r.MerchantPopIndex];
        Bank.Lend(uk, mer, 50);   // 手形の債務（貸しの1本）
        double dUk = D(uk), dFr = D(fr), hUk = uk.Bank.HouseholdLoans.Value, hFr = (fr.Bank!.HouseholdLoans).Value;
        double tol = 1e-9 * System.Math.Max(1.0, System.Math.Abs(uk.BaseMoney.Value) + System.Math.Abs(fr.BaseMoney.Value));
        Territory.TransferRegion(uk, fr, r, Territory.Rehoming.Ceded);
        Assert.Equal(hUk - 50, uk.Bank.HouseholdLoans.Value, 9); Assert.Equal(hFr + 50, fr.Bank.HouseholdLoans.Value, 9);
        Assert.True(System.Math.Abs(D(uk) - dUk) <= tol && System.Math.Abs(D(fr) - dFr) <= tol, "割譲で国ごとの D が閉じない");
        var sp = uk.Regions[0].Pops.Find(p => p.ClassId == PopClass.Worker && !p.IsSoldier)!;
        var dp = fr.Regions[0].Pops.Find(p => p.ClassId == PopClass.Worker && !p.IsSoldier)!;
        Bank.Lend(uk, sp, 30);
        double flow = 0.1 * sp.Size, carried = (sp.Debt * (flow / sp.Size)).Value;
        dUk = D(uk); dFr = D(fr); hUk = uk.Bank.HouseholdLoans.Value; hFr = fr.Bank.HouseholdLoans.Value;
        sim.MoveMigrants(uk, fr, uk.Regions[0], fr.Regions[0], PopClass.Worker, flow);
        Assert.True(carried > 0 && System.Math.Abs(uk.Bank.HouseholdLoans.Value - (hUk - carried)) <= 1e-9 && System.Math.Abs(fr.Bank.HouseholdLoans.Value - (hFr + carried)) <= 1e-9, "越境移民で家計の与信が債務について行かない");
        Assert.True(System.Math.Abs(D(uk) - dUk) <= tol && System.Math.Abs(D(fr) - dFr) <= tol, "越境移民で国ごとの D が閉じない");
    }

    [Fact]
    public void 世界の総人口は出生と死亡と戦死でしか動かない()
    {
        var run = WorldRun.Value;
        Assert.True(run.PopMoved > 0, "世界の総人口が一度も動いていない＝番人が何も検査していない");
        Assert.True(run.PopBreaks.Count == 0,
            $"{run.PopBreaks.Count}/{run.Quarters} 四半期で片側記帳（人が湧いた/消えた・累計 {run.PopUnexplained:+0.0;-0.0}）：\n" + string.Join("\n", run.PopBreaks.Take(8)));
    }

    [Fact]
    public void 世界の基礎貨幣は鋳造と不換発行でしか動かない()
    {
        var run = WorldRun.Value;
        Assert.True(run.MoneyMoved > 0, "世界の基礎貨幣が一度も動いていない＝番人が何も検査していない");
        Assert.True(run.MoneyBreaks.Count == 0,
            $"{run.MoneyBreaks.Count}/{run.Quarters} 四半期で片側記帳（金が湧いた/消えた・累計 {run.MoneyUnexplained:+0.0;-0.0}）：\n" + string.Join("\n", run.MoneyBreaks.Take(8)));
    }

    /// <summary>★全長（668四半期）の世界の総人口（回1-2・2026-09-27）。旧＝全長では人口を見ていなかった（抽象標的の植民地を奪うと住民が世界の外から湧き、
    /// J-006 の吸収では住民が消えた＝seed1789 で21四半期・計 +6,850）。抽象標的の植民地の住民を世界の合計に含め、吸収で住民を同名の州へ運んで閉じた。
    /// 走行は下の貨幣の番人と共有（同じ1本の全長）。印 Category=FullLength（保存則に触る回でだけ回す）。</summary>
    [Fact]
    [Trait("Category", "FullLength")]
    public void 世界の総人口は全長でも出生と死亡と戦死でしか動かない()
    {
        var run = WorldRunFull.Value;
        Assert.True(run.PopMoved > 0, "世界の総人口が一度も動いていない＝番人が何も検査していない");
        Assert.True(run.PopBreaks.Count == 0,
            $"{run.PopBreaks.Count}/{run.Quarters} 四半期で片側記帳（人が湧いた/消えた・累計 {run.PopUnexplained:+0.0;-0.0}）：\n" + string.Join("\n", run.PopBreaks.Take(8)));
    }

    /// <summary>★全長（668四半期）の世界の合計（2026-09-26 回0-4 で**漏れを見つけた**番人・約7分）。
    /// 見つけた漏れ＝講和の賠償の片側記帳（勝者が抽象標的＝Nation の無い勢力のとき、払った国だけが流出を記帳し金が世界から消えた＝
    /// seed1789 の Q317（1862年 カザフ草原←ポーランド −1009.0）・Q598（1932年 アチェ←マイソール −888.4）。逆向きの AbstractTargetReparations も同じ形）。
    /// ★回1-1（2026-09-26）で閉じた＝賠償は貨幣経済を持つ2国の間だけで動く（Diplomacy.ResolvePeace）→ Skip を外した。
    /// ★作者裁定（2026-09-26）：普段のフルスイートからは外し、**保存則に触る回でだけ回す**＝印 Category=FullLength
    /// （普段＝`--filter "Category!=FullLength"`・保存則の回＝`--filter "Category=FullLength"`・回し方は README の計測の節）。</summary>
    [Fact]
    [Trait("Category", "FullLength")]
    public void 世界の基礎貨幣は全長でも鋳造と不換発行でしか動かない()
    {
        var run = WorldRunFull.Value;
        Assert.True(run.MoneyMoved > 0, "世界の基礎貨幣が一度も動いていない＝番人が何も検査していない");
        Assert.True(run.MoneyBreaks.Count == 0,
            $"{run.MoneyBreaks.Count}/{run.Quarters} 四半期で片側記帳（金が湧いた/消えた・累計 {run.MoneyUnexplained:+0.0;-0.0}）：\n" + string.Join("\n", run.MoneyBreaks.Take(8)));
    }

    // ================================================================================================
    // ★国家間移民の番人（回1-2・2026-09-27＝国際移民を閉じる・外部レビューの検討 §10-3 Q3／項目3 の4）。
    //   段を単離して1回だけ呼ぶ（MultiNationSim.MigrateBetweenNations は internal）。6か国（英・仏・米・普・露・西）＝行き先が複数ある盤面。
    //   外交は止める（戦争で州が動くと移民の前後が比べられない）。1四半期だけ回して州の食料充足と機会を実体化してから測る。

    private static MultiNationSim MigrationBoard(Coefficients? coef = null)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("アメリカ"),
                                      WorldData.ByName("プロイセン"), WorldData.ByName("ロシア"), WorldData.ByName("スペイン")], seed: 1789, coef: coef) { DiplomacyFrozen = true };
        foreach (var n in sim.Nations) n.TelemetryEnabled = false;
        sim.Diplomacy.Log.Enabled = false;
        sim.StepQuarter();
        // (2198) c338md：越境の差を州の生産性で作る＝ロシアとスペインの全ての州を 0.2 倍（移住は不満度を読まない＝台帳 A138）。旧の盤面は (2008) から平民の参照点を充足 +1.0
        //   （不満度 0.8＝値打ちに ×0.2）で作っていた＝値打ちの落とし方は同じ大きさ。
        foreach (var n in sim.Nations.Skip(4)) foreach (var r in n.World.Regions) r.ProductivityBonus *= 0.2;
        return sim;
    }

    private static (double Pop, double Money) MigrationWorldTotals(MultiNationSim sim)
    {
        double pop = 0, money = 0;
        foreach (var n in sim.Nations) { foreach (var r in n.World.Regions) pop += r.SumPopulation(); money += n.World.BaseMoney.Value; }
        return (pop, money);
    }

    [Fact]
    public void 国家間移民の段の前後で世界の総人口と基礎貨幣は変わらない()
    {
        var sim = MigrationBoard();
        var (p0, m0) = MigrationWorldTotals(sim);
        sim.MigrateBetweenNations();
        var (p1, m1) = MigrationWorldTotals(sim);
        double moved = 0; foreach (var n in sim.Nations) moved += n.World.LastEmigration;
        Assert.True(moved > 0, "この盤面で1人も移っていない＝番人が何も検査していない");
        Assert.True(System.Math.Abs(p1 - p0) <= 1e-9 * p0, $"移民の段で世界の総人口が動いた（{p1 - p0:+0.000000;-0.000000}・移動 {moved:F1}）＝人が湧いた/消えた");
        Assert.True(System.Math.Abs(m1 - m0) <= 1e-9 * System.Math.Abs(m0), $"移民の段で世界の基礎貨幣が動いた（{m1 - m0:+0.000000;-0.000000}）＝持参金が湧いた/消えた");
    }

    /// <summary>流出の上限は送出州・階級ごとに1回だけ＝行き先がいくつあっても EmigrationMaxPerQuarter×(1＋飢え)×人数 を超えない。
    /// 受入の上限は外して（上限を巨大・受入能力の指数0）送出側の上限だけを見る。流出率を大きくして、正の差のある州は全て上限に張り付く盤面にする
    /// （1783年の既定では差が小さく上限に届く州が無い＝上限の掛け方を検査できない）。⚠突然変異「上限を行き先ごとに掛ける」で赤になる。</summary>
    [Fact]
    public void 国家間移民の流出は行き先の数によらず上限を1回だけ()
    {
        var sim = MigrationBoard(new Coefficients { ImmigrationReceiveCapPerQuarter = new RatePerQuarter(1e9), ImmigrationAbsorbExponent = 0, EmigrationRate = 1.0 });
        var c = sim.Coef;
        var bound = new List<(Pop Pop, double Size0, double Cap)>();
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            foreach (var r in w.Regions)
            {
                double effFill = w.FoodFill + (r.FoodFill - w.FoodFill);
                double maxFrac = c.EmigrationMaxPerQuarter.Value * (1.0 + System.Math.Max(0.0, 1.0 - effFill));
                foreach (var p in r.Pops)
                    if (!p.IsSoldier && (p.ClassId == PopClass.Peasant || p.ClassId == PopClass.Worker) && p.Size > 1e-9)
                        bound.Add((p, p.Size, maxFrac * p.Size));
            }
        }
        sim.MigrateBetweenNations();
        double worst = 0;
        foreach (var (p, s0, cap) in bound)
        {
            double outflow = s0 - p.Size;   // 受入州の POP は流入で相殺される＝差し引きの流出は上限以下のまま
            Assert.True(outflow <= cap * (1 + 1e-9) + 1e-12, $"1つの POP から上限を超えて流出した（{outflow:F4} > 上限 {cap:F4}・人数 {s0:F1}）＝上限が行き先ごとに掛かっている");
            if (cap > 0) worst = System.Math.Max(worst, outflow / cap);
        }
        Assert.True(worst > 0.99, $"上限に届いた POP が1つも無い（最大 {worst:P1}）＝上限の番人が何も検査していない");
    }

    /// <summary>受入国の流入の合計は上限 C_d（受入の上限率×人口×移民制限法×受入能力≦1）以下・閉鎖の国は同じ条件の開放の国の2割以下。
    /// 上限率を小さくして両方で上限が効く盤面にする（効いていない盤面では「2割以下」は言えない）。
    /// ★(141)：受入の上限が州ごと（行き先は受入国の全ての州）＝全ての行き先の州で上限が効くよう上限率を 1e-5→1e-7 へ（1e-5 では流れの小さな州が上限の下に残り、
    /// その州は法で縮まない＝閉鎖÷開放 0.39）。線（上限以下・2割以下）は変えていない。
    /// 受入国＝盤面の6か国のうち開放で最も多く受け入れる国（どの国が引き寄せるかは1四半期の軌道で決まる＝創発。番人は規則だけを見る・2026-09-27 (73)
    /// 旧＝米に固定。自己費用の単位の是正で1四半期目の州の費用が動き、米の機会が他国を下回って番人が空振りした）。</summary>
    [Fact]
    public void 国家間移民の受入は上限以下_閉鎖は開放の2割以下()
    {
        double Inflow(string name, ImmigrationLaw law, out double capNoAbsorb)
        {
            var sim = MigrationBoard(new Coefficients { ImmigrationReceiveCapPerQuarter = new RatePerQuarter(1e-8) });   // ★(537) 武器の並行で軌道が動き、1e-7 では開放の流入（0.0013）が上限に届かず閉鎖（0.0003）の上限が開放の流入の 2 割を超えた＝両方で上限が効くよう 1e-8（線は変えていない）。★(542) 合流（反証役 wp〔bv〕低）：この試験は盤面に敏感（上限に張り付かせると〈閉鎖は開放の 2 割以下〉が係数 ImmigrationClosedFrac の検算に近づく）＝元の失敗の数（開放 0.0013・閉鎖 0.0003）を記録に残した
            var dst = sim.Nations.First(n => n.World.SelfPower?.BaseName == name).World;
            dst.ImmigrationRestriction = law;
            // (1714) c211f2：上限は (1449) から州ごとの〈率×行き先の空き（Territory.ReceiveRoom）×法の率×(食×住居)^指数〉（Territory.CrossBorderRecvCap）＝人口ではない。
            //   旧の試験は〈率×人口×法の率〉で上限を書いていて、空き＞人口の州（米の空き 26,531 対 人口 4,402）でも (食×住居)^指数 が小さい間だけ通っていた。
            //   旗 StapleTwoTier＝1 で食の充足が上がり、露の流入 0.000321 が人口の式 0.000305 を超えた（今の上限の和 0.000359 の内）＝上限の式を今の規則の空きへ（(食×住居)^指数≦1 を外した上界）。事前登録 m1714 の追記 5。
            capNoAbsorb = 0;
            foreach (var r in dst.Regions) capNoAbsorb += sim.Coef.ImmigrationReceiveCapPerQuarter.Value * Territory.ReceiveRoom(r, sim.Coef) * (law == ImmigrationLaw.Closed ? sim.Coef.ImmigrationClosedFrac.Value : 1.0);
            sim.MigrateBetweenNations();
            return dst.LastImmigration;
        }
        string[] board = ["イギリス", "フランス", "アメリカ", "プロイセン", "ロシア", "スペイン"];   // MigrationBoard と同じ6か国
        string name = board.OrderByDescending(n => Inflow(n, ImmigrationLaw.Open, out _)).First();
        double open = Inflow(name, ImmigrationLaw.Open, out double capOpen);
        double closed = Inflow(name, ImmigrationLaw.Closed, out double capClosed);
        Assert.True(open > 0, $"開放の{name}（最も受け入れる国）に1人も来ていない＝番人が何も検査していない");
        Assert.True(open <= capOpen * (1 + 1e-9), $"受入の上限を超えた（{open:F4} > {capOpen:F4}）");
        Assert.True(closed <= capClosed * (1 + 1e-9), $"閉鎖の受入の上限を超えた（{closed:F4} > {capClosed:F4}）");
        Assert.True(closed <= 0.2 * open * (1 + 1e-9), $"閉鎖（{closed:F4}）が開放（{open:F4}）の2割を超えた");
    }

    [Fact]
    public void 国家間移民は差が0以下の国へは1人も行かない()
    {
        var sim = MigrationBoard(new Coefficients { CrossBorderOppGapThreshold = 1e9 });   // どの組も差＝機会の差−閾値≦0
        var (p0, _) = MigrationWorldTotals(sim);
        var sizes = new List<(Pop Pop, double Size)>();
        foreach (var n in sim.Nations) foreach (var p in n.World.AllPops()) sizes.Add((p, p.Size));
        sim.MigrateBetweenNations();
        foreach (var n in sim.Nations) { Assert.Equal(0.0, n.World.LastImmigration); Assert.Equal(0.0, n.World.LastEmigration); }
        foreach (var (p, s) in sizes) Assert.Equal(s, p.Size);
        Assert.Equal(p0, MigrationWorldTotals(sim).Pop);
    }

    /// <summary>★(141) 越境移民の行き先は受入国の全ての州（国内の移民と同じ規則）・受け入れの上限は州ごと（その州の人口×受入の上限率×移民制限法×その州の受入能力）。
    /// 米の全ての州の機会を盤面の全ての州より十分に高く揃える（生産性で合わせる）＝米の州は出ない（米の州の増分＝流入）・米の全ての州が行き先になる。
    /// 上限率を小さくして州の上限が効く盤面にする。⚠突然変異「国の最良の1州だけへ」で赤（受け入れた州が1つ）・「上限を国の人口で」で赤（州の上限を超える）。</summary>
    [Fact]
    public void 国家間移民は受入国の全ての州へ着き州ごとの上限を超えない()
    {
        var sim = MigrationBoard(new Coefficients { ImmigrationReceiveCapPerQuarter = new RatePerQuarter(1e-4) });
        var c = sim.Coef;
        var us = sim.Nations.First(n => n.World.SelfPower?.BaseName == "アメリカ").World;
        double oMax = 0;
        foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
            oMax = System.Math.Max(oMax, Territory.Opportunity(r, c));
        var usR = us.Regions.ToList();
        Assert.True(usR.Count >= 3, "前提が崩れた：米の稼働中の州が3つ未満");
        double target = 3 * oMax + 1;
        double Mass(Region r) { double m = 0; foreach (var p in r.Pops) if (!p.IsSoldier && (p.ClassId == PopClass.Peasant || p.ClassId == PopClass.Worker)) m += p.Size; return m; }
        var before = new Dictionary<Region, (double Mass, double Cap)>();
        foreach (var r in usR)
        {
            double o = Territory.Opportunity(r, c);
            Assert.True(o > 0, $"前提が崩れた：{r.Name} の機会が0");
            r.ProductivityBonus *= target / o;
            Assert.True(r.FoodFill >= 0.5, $"前提が崩れた：{r.Name} の食料充足 {r.FoodFill}（米の州が出ない条件）");
            before[r] = (Mass(r), c.ImmigrationReceiveCapPerQuarter.Value * Territory.ReceiveRoom(r, c) * Territory.AbsorbFoodHousing(r, c));   // 開放＝法の率1・(1443) 旗 CrossBorderCapByRoom 1＝州の上限は率×行き先の空き×(食×住居)^指数（旧＝率×人口×AbsorbCap）
        }
        Assert.Equal(ImmigrationLaw.Open, us.ImmigrationRestriction);
        sim.MigrateBetweenNations();
        Assert.Equal(0.0, us.LastEmigration);   // 前提：米の州は出ない＝州の増分は流入
        int got = 0; double sum = 0, capHit = 0;
        foreach (var r in usR)
        {
            double d = Mass(r) - before[r].Mass, cap = before[r].Cap;
            Assert.True(d >= 0, $"{r.Name} の大衆が減った（{d}）");
            Assert.True(d <= cap * (1 + 1e-9), $"{r.Name} の流入 {d:G6} が州の上限 {cap:G6} を超えた");
            if (d > 0) { got++; sum += d; capHit = System.Math.Max(capHit, d / cap); }
        }
        Assert.True(got >= 3, $"米で受け入れた州が {got}（国の最良の州だけに着いている）");
        Assert.True(capHit > 0.99, $"州の上限に届いた州が無い（最大 {capHit:P1}）＝上限の番人が何も検査していない");
        Assert.True(System.Math.Abs(sum - us.LastImmigration) <= 1e-9 * us.LastImmigration, "州の流入の和が国の流入と合わない");
    }

    /// <summary>★(141) 越境の出る側は送出の床（旧 EmigrationFloorSize＝送出 POP の規模の下限のクランプ・思想⑧）でなく、国内の移民と同じ
    /// 「残る人の持ち分」（Territory.Holding）で止まる。(1) 旧の床（50千人）より小さい POP の州からも差があれば出る。
    /// (2) 同じ州の耕地を広くする（残る人の持ち分が大きい＝残る値打ちが最良の行き先を超える）と1人も出ない。
    /// ⚠突然変異「床を戻す」で赤（(1)）・「出る側に持ち分を掛けない」で赤（(2)）。</summary>
    [Fact]
    public void 越境の出る側は残る人の持ち分で止まり規模の床を持たない()
    {
        (Region R, double Size0, double Size1) Run(bool wideLand)
        {
            var sim = MigrationBoard();
            var c = sim.Coef;
            // 送出州＝盤面で最も残る値打ちの低い州（農民の居る稼働中の州）
            Region? src = null; World? sw = null; double low = double.PositiveInfinity;
            foreach (var n in sim.Nations) foreach (var r in n.World.Regions)
            {
                if (r.PopOf(PopClass.Peasant) is null) continue;
                double v = Territory.Opportunity(r, c) * Territory.Holding(r, c) * r.FoodFill;
                if (v < low) { low = v; src = r; sw = n.World; }
            }
            Assert.NotNull(src);
            var sp = src!.PopOf(PopClass.Peasant)!;
            double ratio0 = src.ArableLand / System.Math.Max(1.0, src.SumRuralPopulation());
            sp.Size = 30;   // 旧の床（50千人）より小さい
            src.ArableLand = wideLand ? 1e7 : ratio0 * System.Math.Max(1.0, src.SumRuralPopulation());   // 狭い＝耕地÷農村を元の比のまま（持ち分は変わらない）・広い＝持ち分が巨大
            Assert.True(ratio0 < 1e3 && src.ArableLand < 1e8, "前提が崩れた：耕地が未設定");
            double v2 = Territory.Opportunity(src, c) * Territory.Holding(src, c) * src.FoodFill;
            double best = 0;
            foreach (var n in sim.Nations) if (!ReferenceEquals(n.World, sw)) foreach (var r in n.World.Regions)
                best = System.Math.Max(best, Territory.Opportunity(r, c));
            Assert.Equal(!wideLand, best - v2 - c.CrossBorderOppGapThreshold > 0);   // 前提：狭い土地では差が正・広い土地では負
            double s0 = sp.Size;
            sim.MigrateBetweenNations();
            return (src, s0, sp.Size);
        }
        var (r1, a0, a1) = Run(false);
        Assert.True(a1 < a0, $"{r1.Name} の農民（{a0} 千人＝旧の床の下）が出ない＝規模の床が残っている");
        var (r2, b0, b1) = Run(true);
        Assert.Equal(r1.Name, r2.Name);
        Assert.Equal(b0, b1);   // 残る人の持ち分が大きい州からは1人も出ない
    }

    /// <summary>持参金＝送出 POP の1人あたり貯蓄×動いた人数（外から湧かない）。受入 POP の貯蓄の増分・送出 POP の減分・両国の台帳の記帳が同じ額。</summary>
    [Fact]
    public void 国家間移民の持参金は送出POPの1人あたり貯蓄と人数の積()
    {
        var sim = MigrationBoard();
        var src = sim.Nations[0].World; var dst = sim.Nations[2].World;   // 英→米
        var sp = src.Regions[0].Pops.Find(p => p.ClassId == PopClass.Worker && !p.IsSoldier)!;
        var dp = dst.Regions[0].Pops.Find(p => p.ClassId == PopClass.Worker && !p.IsSoldier)!;
        double flow = 0.01 * sp.Size, perHead = sp.Savings.Value / sp.Size;
        double spSav0 = sp.Savings.Value, dpSav0 = dp.Savings.Value, srcFlow0 = src.CumulativeTradeFlow.Value, dstFlow0 = dst.CumulativeTradeFlow.Value;
        Assert.True(perHead > 0, "前提が崩れた：送出 POP に貯蓄が無い");
        sim.MoveMigrants(src, dst, src.Regions[0], dst.Regions[0], PopClass.Worker, flow);
        double dowry = perHead * flow, tol = 1e-9 * System.Math.Max(1.0, dowry);
        Assert.True(System.Math.Abs(dp.Savings.Value - dpSav0 - dowry) <= tol, $"受入 POP の貯蓄の増分 {dp.Savings.Value - dpSav0} ≠ 持参金 {dowry}");
        Assert.True(System.Math.Abs(spSav0 - sp.Savings.Value - dowry) <= tol, $"送出 POP の貯蓄の減分 {spSav0 - sp.Savings.Value} ≠ 持参金 {dowry}");
        Assert.True(System.Math.Abs(dst.CumulativeTradeFlow.Value - dstFlow0 - dowry) <= tol && System.Math.Abs(srcFlow0 - src.CumulativeTradeFlow.Value - dowry) <= tol, "両国の台帳の記帳が持参金と一致しない");
    }

    /// <summary>★J-006 の吸収（回1-2・作者裁定 2026-09-26「住民が消えるのは好ましくない」）：同名の州を既に持つ国へ渡った植民地は、
    /// Colony オブジェクトは消えるが住民（と蓄え）はその州へ入る。統制盤面＝日本（蝦夷地の州を持つ）が、盤面の中で作った同名の抽象標的を無血で侵略（屈服線0）。
    /// ★2026-09-28（作者裁定 E9）：既定の世界から抽象標的「蝦夷地」を消した＝同名の二重登録はデータに無い。規則（同名の州へ住民を運ぶ）は残るので、
    ///   抽象標的は既定の世界に依存せず盤面の中で作る（MultiNationSim の構築と同じ形＝住民は千人で直接置く）。
    /// ⚠突然変異「吸収で住民を捨てる」で赤になる。</summary>
    [Fact]
    public void J006の吸収で住民は同名の州へ入る()
    {
        var coef = new Coefficients { ColonizeSubmitRatio = 0 };   // 屈服線0＝必ず屈服（戦争にしない）
        var sim = new MultiNationSim([WorldData.ByName("日本")], seed: 1789, coef: coef);
        var jp = sim.Nations[0].World;
        var ezo = new Power { Id = sim.Diplomacy.Powers.Max(p => p.Id) + 1, Name = "蝦夷地", BaseName = "蝦夷地", Military = 0.2, GdpPerMonth = new RealGdpPerMonth(0), TradeWeight = 0.0 };
        var cc = Geo.ColonyCoord("蝦夷地");
        var col = new Colony { Name = "蝦夷地", Resources = [Catalog.FishId, Catalog.TimberId], Population = 25 / sim.Diplomacy.ColonyUnitPop, PopSize = 25, Latitude = cc.Lat, Longitude = cc.Lon };
        ezo.ColonyList.Add(col);
        sim.Diplomacy.Powers.Add(ezo);
        var region = jp.Regions.Find(r => r.Name == "蝦夷地")!;
        double people = System.Math.Max(0, col.PopSize);
        Assert.True(people > 0, "前提が崩れた：抽象標的の蝦夷地に住民がいない");
        double pop0 = region.SumPopulation(), delta0 = jp.PopulationDelta;
        int regions0 = jp.Regions.Count, absorbed0 = sim.Diplomacy.AbsorbedColonies;
        Assert.True(sim.Diplomacy.Subjugate(jp.SelfPower!, ezo, coef), "前提が崩れた：屈服しなかった（戻り値は屈服したか＝拒否は戦争になって false）");
        Assert.Equal(absorbed0 + 1, sim.Diplomacy.AbsorbedColonies);   // 保存検査の第4の出口（Colony オブジェクトは消える）
        Assert.Empty(ezo.ColonyList);
        Assert.Equal(regions0, jp.Regions.Count);   // 同名の州が在る＝新しい州は作らない
        double tol = 1e-9 * System.Math.Max(1.0, pop0 + people);
        Assert.True(System.Math.Abs(region.SumPopulation() - pop0 - people) <= tol, $"蝦夷地の州の人口 {pop0:F1}→{region.SumPopulation():F1}（住民 {people:F1} が入っていない）");
        Assert.True(System.Math.Abs(jp.PopulationDelta - delta0 - people) <= tol, "人口の台帳（PopulationDelta）に住民が記帳されていない");
    }

    // ── 支払いの一元化 段2-2・2-3 の番人（2026-09-29・計画 docs/202609/20260926/20260926_外部レビューの検討.md §10-12）──

    /// <summary>★按分の本体（Pop.Distribute＝2026-10-01 段4g に World から Pop へ移した）は**符号つき**で**微小な額も配り切る**（段2-3 E1）。旧＝1e-12 以下の額は配らずに0を返した（呼び手は配ったものとして扱い、その分が消えた）・
    /// 負の額（与信の回収・貿易の赤字）は同じ式の手書きの複製が配っていた。額が0か NaN なら何もしない。
    /// ⚠突然変異「旧の門 !(amount > 1e-12)」で赤（微小な額が消え、負の額が配られない）。</summary>
    [Fact]
    public void 按分の本体は符号つきで微小な額も配り切る()
    {
        var a = new Pop { Size = 1, Savings = new MoneyStock(0) }; var b = new Pop { Size = 3, Savings = new MoneyStock(0) };
        Assert.Equal(0.0, Pop.Distribute([a, b], 4e-13));
        Assert.True(System.Math.Abs(a.Savings.Value + b.Savings.Value - 4e-13) <= 1e-27 && a.Savings.Value > 0, $"微小な額が配られていない（{a.Savings}＋{b.Savings}）");
        var c = new Pop { Size = 1, Savings = new MoneyStock(10) }; var d = new Pop { Size = 1, Savings = new MoneyStock(30) };
        Assert.Equal(0.0, Pop.Distribute([c, d], -8.0, [10.0, 30.0]));   // 負の額＝重みの比で取る（与信の回収・貿易の赤字）
        Assert.Equal(8.0, c.Savings.Value); Assert.Equal(24.0, d.Savings.Value);
        Assert.Equal(0.0, Pop.Distribute([c, d], double.NaN)); Assert.Equal(8.0, c.Savings.Value);   // NaN は配らない
        Assert.Equal(-5.0, Pop.Distribute([], -5.0));                                        // 受け手不在＝配れなかった額を返す（符号つき）
    }

    /// <summary>★お金の移し方の1本（World.Transfer・段2-3 E2・A4＝旧 MultiNationSim.TransferToPops を移して一般化）：払い手（POP＝貯蓄の保有の比・貯蓄まで・負の貯蓄からは取らない）から
    /// 受け手へ**動いた額**を両側に書く。両側の国が違えば台帳（CumulativeTradeFlow）は払い手の国で減り受け手の国で同じ額だけ増える。受け手不在（空・重みの合計≈0）なら動かさない。
    /// ⚠突然変異「受け手不在でも取る」「台帳の片側だけ」「払い手の貯蓄で切らない」で赤。</summary>
    [Fact]
    public void 移し方の1本は動いた額を両側に書き受け手不在なら動かさない()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
        var payers = new List<Pop> { new() { Size = 1, Savings = new MoneyStock(70) }, new() { Size = 1, Savings = new MoneyStock(30) }, new() { Size = 1, Savings = new MoneyStock(-5) } };
        double t0 = fr.Treasury.Value, uf0 = uk.CumulativeTradeFlow.Value, ff0 = fr.CumulativeTradeFlow.Value;
        double moved = World.Transfer((uk, payers), (fr, null, null), 250, TreasuryCat.OtherIn);   // 請求（250）は払い手の保有（100）を超える
        Assert.Equal(100.0, moved);
        Assert.Equal(0.0, payers[0].Savings.Value); Assert.Equal(0.0, payers[1].Savings.Value); Assert.Equal(-5.0, payers[2].Savings.Value);
        double tol = 1e-9 * System.Math.Max(1.0, System.Math.Abs(t0) + System.Math.Abs(uf0) + System.Math.Abs(ff0));
        Assert.True(System.Math.Abs(fr.Treasury.Value - t0 - moved) <= tol, $"受け手の国庫の増分 {fr.Treasury.Value - t0} ≠ 動いた額 {moved}");
        Assert.True(System.Math.Abs(uf0 - uk.CumulativeTradeFlow.Value - moved) <= tol && System.Math.Abs(fr.CumulativeTradeFlow.Value - ff0 - moved) <= tol, "台帳が両側の国で動いた額と一致しない");
        var rich = new List<Pop> { new() { Size = 1, Savings = new MoneyStock(50) } };
        Assert.Equal(0.0, World.Transfer((uk, rich), (uk, [], null), 10));                                  // 受け手の集合が空
        Assert.Equal(0.0, World.Transfer((uk, rich), (uk, [new Pop { Size = 0 }], null), 10));              // 受け手の頭数≈0
        Assert.Equal(50.0, rich[0].Savings.Value);                                                               // 払い手に残る
        var poor = new Pop { Size = 2, Savings = new MoneyStock(0) };
        double uf1 = uk.CumulativeTradeFlow.Value;
        Assert.Equal(10.0, World.Transfer((uk, rich), (uk, [poor], null), 10));
        Assert.Equal(40.0, rich[0].Savings.Value); Assert.Equal(10.0, poor.Savings.Value);
        Assert.Equal(uf1, uk.CumulativeTradeFlow.Value);                                                         // 同じ国の中＝台帳は動かない
    }

    // ── 支払いの一元化 段4g の番人（2026-09-30・残る片側の記帳を移し方の1本へ・実装ログ (139)）──

    /// <summary>★払い手の重み＝自分の請求（作者裁定 Q4 の払い手の側の形＝払い手ごとの1本の率・窃盗と没収への拡張は推奨で広げたもの＝(144) 注記）：各払い手は 重み×(額÷Σ重み) を、自分の貯蓄（max(0,貯蓄)）まで払う。
    /// 額に Σ重みを渡せば請求そのもの（÷1 ちょうど）。払えない分は取らない（他人から埋めない）・動いた額は払い手ごとの額の和・<c>taken</c> は払い手ごとの動いた額。
    /// ⚠突然変異「貯蓄で切らない」「重みを使わず貯蓄の比で取る」で赤。</summary>
    [Fact]
    public void 払い手の重みは自分の請求で払い手ごとに自分の貯蓄まで()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World;
        var a = new Pop { Size = 1, Savings = new MoneyStock(100) }; var b = new Pop { Size = 1, Savings = new MoneyStock(5) }; var c = new Pop { Size = 1, Savings = new MoneyStock(-3) };
        var payers = new List<Pop> { a, b, c };
        var claims = new List<double> { 20, 10, 4 };   // b は 10 を払えない（5 まで）・c は負の貯蓄＝払えない
        var taken = new List<double>();
        double t0 = uk.Treasury.Value;
        double moved = World.Transfer((uk, payers), (uk, null, null), 34, TreasuryCat.Tax, fromWeights: claims, taken: taken);
        Assert.Equal(25.0, moved);
        Assert.Equal(new List<double> { 20, 5, 0 }, taken);
        Assert.Equal(80.0, a.Savings.Value); Assert.Equal(0.0, b.Savings.Value); Assert.Equal(-3.0, c.Savings.Value);
        Assert.True(System.Math.Abs(uk.Treasury.Value - t0 - 25.0) <= 1e-9 * System.Math.Max(1.0, System.Math.Abs(t0)), "国庫の増分 ≠ 動いた額");
        // 額が Σ重みの半分＝請求も半分（各自の率は同じ）
        var d = new Pop { Size = 1, Savings = new MoneyStock(100) }; var e = new Pop { Size = 1, Savings = new MoneyStock(100) };
        Assert.Equal(15.0, World.Transfer((uk, [d, e]), (uk, [new Pop { Size = 1 }], null), 15, fromWeights: [10.0, 20.0]));
        Assert.Equal(95.0, d.Savings.Value); Assert.Equal(90.0, e.Savings.Value);
    }

    /// <summary>★世界の外の側の台帳の種類（段4g）：銀行の与信（企業 Loans・家計 HouseholdLoans）・不換の発行者（CumulativeFiatIssued）・造幣局（CumulativeGoldMinted）は
    /// 移し方の1本が**動いた額**をそのまま書く＝貸しと発行で増え・返しと焼却で減る＝保存量 D（基礎貨幣−台帳）は動かない。返しは借り手の貯蓄まで。
    /// ⚠突然変異「与信の台帳を書かない」「不換の台帳の符号が逆」で赤。</summary>
    [Fact]
    public void 世界の外の側の台帳は与信と不換と鋳造へ動いた額を書く()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World; var bank = uk.Bank!;
        var p = uk.Regions[0].Pops.Find(x => x.ClassId == PopClass.Worker && !x.IsSoldier)!;
        double tol = 1e-9 * System.Math.Max(1.0, System.Math.Abs(uk.BaseMoney.Value) + bank.Loans.Value + bank.HouseholdLoans.Value + System.Math.Abs(uk.CumulativeFiatIssued.Value));
        double d0 = D(uk), L0 = bank.Loans.Value, s0 = p.Savings.Value;
        Assert.Equal(40.0, World.Transfer((null, null), (uk, [p], [1.0]), 40, outside: World.Outside.Credit));   // 貸し
        Assert.True(System.Math.Abs(bank.Loans.Value - L0 - 40) <= tol && System.Math.Abs(p.Savings.Value - s0 - 40) <= tol, "与信と預金が同じ額だけ増えていない");
        Assert.True(System.Math.Abs(D(uk) - d0) <= tol, "与信の貸しで保存量 D が動いた");
        double back = World.Transfer((uk, [p]), (null, null, null), 1e18, outside: World.Outside.Credit);            // 返し＝貯蓄まで
        Assert.True(System.Math.Abs(back - (s0 + 40)) <= tol && System.Math.Abs(p.Savings.Value) <= tol, $"返しが借り手の貯蓄までになっていない（{back}）");
        Assert.True(System.Math.Abs(bank.Loans.Value - (L0 + 40 - back)) <= tol && System.Math.Abs(D(uk) - d0) <= tol, "返しで与信が動いた額だけ減っていない（か D が動いた）");
        double h0 = bank.HouseholdLoans.Value, debt0 = p.Debt.Value;
        Bank.Lend(uk, p, 12);                                                                                         // 家計の与信の1本
        Assert.True(System.Math.Abs(bank.HouseholdLoans.Value - h0 - 12) <= tol && System.Math.Abs(p.Debt.Value - debt0 - 12) <= tol && System.Math.Abs(D(uk) - d0) <= tol, "家計の貸しの台帳が閉じない");
        Bank.Lend(uk, p, -12);
        Assert.True(System.Math.Abs(bank.HouseholdLoans.Value - h0) <= tol && System.Math.Abs(p.Debt.Value - debt0) <= tol, "家計の返しの台帳が閉じない");
        double f0 = uk.CumulativeFiatIssued.Value, t0 = uk.Treasury.Value;
        World.Transfer((null, null), (uk, null, null), 30, TreasuryCat.Devalue, outside: World.Outside.Fiat);     // 不換の発行（切り下げ）
        Assert.True(System.Math.Abs(uk.CumulativeFiatIssued.Value - f0 - 30) <= tol && System.Math.Abs(uk.Treasury.Value - t0 - 30) <= tol && System.Math.Abs(D(uk) - d0) <= tol, "不換の発行の台帳が閉じない");
        var q = uk.Regions[0].Pops.Find(x => x.ClassId == PopClass.Peasant && !x.IsSoldier)!;
        double burned = World.Transfer((uk, [q]), (null, null, null), 7, outside: World.Outside.Fiat);             // 焼却（通貨改革）＝不換の回収
        Assert.Equal(7.0, burned);
        Assert.True(System.Math.Abs(uk.CumulativeFiatIssued.Value - f0 - 23) <= tol && System.Math.Abs(D(uk) - d0) <= tol, "焼却で不換の台帳が回収の額だけ下がっていない");
        double g0 = uk.CumulativeGoldMinted.Value;
        World.Transfer((null, null), (uk, [q], [1.0]), 5, outside: World.Outside.Mint);                              // 鋳造の代金
        Assert.True(System.Math.Abs(uk.CumulativeGoldMinted.Value - g0 - 5) <= tol && System.Math.Abs(D(uk) - d0) <= tol, "鋳造の台帳が閉じない");
    }

    // ★(2214) c341lt：革命の後の手置きの没収（失脚した層の人口・貯蓄・国債の 0.25）を消した（台帳 A150・名簿 220）。旧の番人〈失脚した層から大衆へ同じ額で移る〉の代わり＝下の 3 本。
    /// <summary>盤＝フランス 1 国。閉鎖階級の全員と農民 1 層に国債の保有を手で正に置き、国の国債も同じ額だけ足す（帳は閉じたまま）。前提（人数・貯蓄・保有が正）が崩れたら赤。</summary>
    private static World RevolutionBoard()
    {
        var w = new MultiNationSim([WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true }.Nations[0].World;
        var old = w.AllPops().Where(p => p.Closed && !p.IsSoldier && p.Size > 0).ToList();
        Assert.True(old.Count > 0 && old.All(p => p.Savings.Value > 0), "前提：失脚する層の人数か貯蓄が正でない");
        var peasant = w.Regions[0].Pops.Find(x => x.ClassId == PopClass.Peasant && !x.IsSoldier)!;
        foreach (var p in old.Append(peasant)) { p.BondHoldings += new MoneyStock(1000); w.GovDebt += new MoneyStock(1000); }
        Assert.True(old.All(p => p.BondHoldings.Value >= 1000), "前提：失脚する層の国債の保有が正でない");
        return w;
    }

    /// <summary>政変の実行部の前後で、層ごとの人数・貯蓄・国債の保有のうちビットで違う物の名（失脚した層か大衆か）と、国の帳の違う物の名を返す。</summary>
    private static string RevolutionMoved(World w, Polity target)
    {
        var pops = w.AllPops().ToList();
        var before = pops.Select(p => (p.Size, Sav: p.Savings.Value, Bond: p.BondHoldings.Value)).ToList();
        (string Name, double V)[] Books() => [("国庫", w.Treasury.Value), ("保存量D", D(w)), ("人口の台帳", w.PopulationDelta), ("戦死の累計", w.WarDeadCumulative), ("国債の残高", w.GovDebt.Value)];
        var b0 = Books();
        Politics.ExecuteRegimeChange(w, w.Coef, target);
        Assert.Equal(target, w.Polity);
        Assert.Equal(pops.Count, w.AllPops().Count());
        var moved = new SortedSet<string>(System.StringComparer.Ordinal);
        for (int i = 0; i < pops.Count; i++)
        {
            string who = pops[i].Closed ? "旧支配層の" : "ほかの層の";
            if (pops[i].Size != before[i].Size) moved.Add(who + "人数");
            if (pops[i].Savings.Value != before[i].Sav) moved.Add(who + "貯蓄");
            if (pops[i].BondHoldings.Value != before[i].Bond) moved.Add(who + "保有");
        }
        foreach (var (x, y) in b0.Zip(Books())) if (x.V != y.V) moved.Add(x.Name);
        return string.Join(" ", moved);
    }

    /// <summary>L1 共和への政変は、全ての層の人数・貯蓄・国債の保有と、国庫・保存量 D・人口の台帳・国債の残高をビットで動かさない（替わるのは政体と法だけ）。
    /// ⚠突然変異「人口だけ・貯蓄だけ・国債だけの没収を戻す」でそれぞれ赤。着手前のコミットでも赤。</summary>
    [Fact]
    public void L1_共和への政変は全ての層の人数と貯蓄と国債を動かさない()
        => Assert.Equal("", RevolutionMoved(RevolutionBoard(), Polity.Republic));

    /// <summary>L2 プロレタリア独裁と無政府への政変は、人数と貯蓄と国庫を動かさず、国債だけを帳消しにする（保有も残高も 0＝残す規則）。
    /// ⚠突然変異「国債の帳消しを消す」「人口だけ・貯蓄だけの没収を戻す」で赤。</summary>
    [Theory]
    [InlineData(Polity.ProletarianDictatorship)]
    [InlineData(Polity.Anarchy)]
    public void L2_急進の独裁と無政府への政変は国債だけを帳消しにする(Polity target)
    {
        var w = RevolutionBoard();
        Assert.Equal(string.Join(" ", new[] { "ほかの層の保有", "国債の残高", "旧支配層の保有" }.OrderBy(x => x, System.StringComparer.Ordinal)), RevolutionMoved(w, target));
        Assert.Equal(0.0, w.GovDebt.Value);
        Assert.All(w.AllPops(), p => Assert.Equal(0.0, p.BondHoldings.Value));
    }

    /// <summary>L3 政変の後の土地改革の床は残る：共和＝制限・プロレタリア独裁＝全部・立憲王政＝動かない・すでに全部なら共和でも下がらない（法の目標も同じ）。
    /// ⚠突然変異「土地改革の床を消す」「床の表から共和を外す」で赤。</summary>
    [Theory]
    [InlineData(Polity.Republic, ReformLevel.None, ReformLevel.Limited)]
    [InlineData(Polity.ProletarianDictatorship, ReformLevel.None, ReformLevel.Full)]
    [InlineData(Polity.ConstitutionalMonarchy, ReformLevel.None, ReformLevel.None)]
    [InlineData(Polity.Republic, ReformLevel.Full, ReformLevel.Full)]
    public void L3_政変の後の土地改革の床は残る(Polity target, ReformLevel start, ReformLevel want)
    {
        var w = RevolutionBoard();
        w.LandReform = start; w.Policy.LandReform = start;
        Politics.ExecuteRegimeChange(w, w.Coef, target);
        Assert.Equal((target, want, want), (w.Polity, w.LandReform, w.Policy.LandReform));
    }

    /// <summary>★POP の側は国を名乗る（段4g・(126) の申し送り）：(国 null・POP の集合) の側は台帳に載らない（世界の外でも国の中でもない）＝例外で止める。
    /// ⚠突然変異「門を外す」で赤（黙って片側の国の台帳だけが動く）。</summary>
    [Fact]
    public void 国を名乗らないPOPの側は移し方の1本が止める()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World;
        var p = new Pop { Size = 1, Savings = new MoneyStock(10) };
        Assert.Throws<InvariantViolationException>(() => World.Transfer((uk, null), (null, [p], null), 5));
        Assert.Throws<InvariantViolationException>(() => World.Transfer((null, [p]), (uk, null, null), 5));
        Assert.Equal(10.0, p.Savings.Value);
    }

    /// <summary>★移民の負の持参金（段2-3 C17）：負の貯蓄（借越）は移民に付いて行く（持参金＝持っている貯蓄のまま）。
    /// 旧＝運賃 MigrationFarePerkKm があると max(0, 持参金−運賃) で負の持参金を送出 POP に残した（運賃は 2026-10-25 (551) で削除）。⚠突然変異「負の持参金を送出 POP に残す（max(0,…)）」で赤。</summary>
    [Fact]
    public void 移民の負の持参金は移民に付いて行く()
    {
        var sim = MigrationBoard(new Coefficients());
        var src = sim.Nations[0].World; var dst = sim.Nations[2].World;   // 英→米
        var sp = src.Regions[0].Pops.Find(p => p.ClassId == PopClass.Worker && !p.IsSoldier)!;
        var dp = dst.Regions[0].Pops.Find(p => p.ClassId == PopClass.Worker && !p.IsSoldier)!;
        sp.SetSavings(-0.5 * sp.Size);   // 借越
        double flow = 0.01 * sp.Size, carried = sp.Savings.Value * (flow / sp.Size), dp0 = dp.Savings.Value, sp0 = sp.Savings.Value;
        sim.MoveMigrants(src, dst, src.Regions[0], dst.Regions[0], PopClass.Worker, flow);
        double tol = 1e-9 * System.Math.Max(1.0, System.Math.Abs(dp0) + System.Math.Abs(sp0));
        Assert.True(System.Math.Abs(dp.Savings.Value - dp0 - carried) <= tol, $"受入 POP へ負の持参金 {carried} が運ばれていない（増分 {dp.Savings.Value - dp0}）");
        Assert.True(System.Math.Abs(sp.Savings.Value - sp0 + carried) <= tol, "送出 POP に負の持参金が残った");
    }

    /// <summary>★招聘の支度金（段2-3 C16）：受け手＝呼ばれた本人が入った受入州の POP へ人数の比（研究者の分は研究者へ）。
    /// 旧＝研究者の分も含めて受入州の技師 POP へ全額。盤面＝6か国を1四半期温め、両国の首都州に研究者の POP を置いて（研究者の居る世界＝ResearcherFrac＞0 の形・貯蓄0＝貨幣は動かない）
    /// MoveSpecialists を直接呼ぶ。⚠突然変異「技師へ全額」で赤。</summary>
    [Fact]
    public void 招聘の支度金は呼ばれた本人へ人数の比で渡る()
    {
        var sim = MigrationBoard();
        var src = sim.Nations[0].World; var dst = sim.Nations[1].World;   // 英→仏
        Region sR = src.Regions[0], dR = dst.Regions[0];
        Pop? Of(Region r, int cls) => r.Pops.Find(x => x.ClassId == cls && !x.IsSoldier);
        foreach (var r in new[] { sR, dR })
            if (Of(r, PopClass.Researcher) is null) r.Pops.Add(new Pop { ClassId = PopClass.Researcher, ClassName = "研究者", IsUrban = true, Size = 20, Savings = new MoneyStock(0), IsModernElite = true });
        Pop? se = Of(sR, PopClass.Engineer), sr = Of(sR, PopClass.Researcher), de = Of(dR, PopClass.Engineer), dr = Of(dR, PopClass.Researcher);
        Assert.True(se is { Size: > 0 } && sr is { Size: > 0 } && de is not null && dr is not null, "前提が崩れた：技師と研究者の POP が両方の州に居ない");
        double pool = se!.Size + sr!.Size, heads = 0.1 * pool, perHead = 7.0;
        dst.RecruitBudget = 1e12; dst.FiscalFundingRatio = new Share(1.0);
        double fE = System.Math.Min(heads * (se.Size / pool), se.Size), fR = System.Math.Min(heads * (sr.Size / pool), sr.Size);
        double dowE = se.Savings.Value * (fE / se.Size), dowR = sr.Savings.Value * (fR / sr.Size), cost = perHead * (fE + fR);
        double de0 = de!.Savings.Value, dr0 = dr!.Savings.Value, t0 = dst.Treasury.Value;
        typeof(MultiNationSim).GetMethod("MoveSpecialists", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(sim, [src, dst, sR, dR, heads, perHead]);
        double tol = 1e-9 * System.Math.Max(1.0, cost + System.Math.Abs(de0) + System.Math.Abs(dr0) + System.Math.Abs(dowE) + System.Math.Abs(dowR));
        Assert.True(System.Math.Abs(dr.Savings.Value - dr0 - dowR - cost * fR / (fE + fR)) <= tol, $"研究者の支度金 {dr.Savings.Value - dr0 - dowR} ≠ {cost * fR / (fE + fR)}");
        Assert.True(System.Math.Abs(de.Savings.Value - de0 - dowE - cost * fE / (fE + fR)) <= tol, $"技師の支度金 {de.Savings.Value - de0 - dowE} ≠ {cost * fE / (fE + fR)}");
        Assert.True(System.Math.Abs(t0 - dst.Treasury.Value - cost) <= 1e-9 * System.Math.Max(1.0, System.Math.Abs(t0) + cost), "国庫の減りが支度金と一致しない");
    }

    /// <summary>★お金の運搬の式は1つ（段2-3 E3）＝ストック×(運ぶ人数÷規模)（社会移動・徴兵・越境移民・招聘と同じ結合順）。
    /// 州間の移住（Territory.MoveBetweenRegions）で、貯蓄・債務・国債の保有が同じ式で運ばれる（旧＝(ストック÷規模)×人数＝浮動小数の端数が他の運搬と違った）。
    /// 値＝100÷7×3 と 100×(3÷7) が倍精度で違う組。⚠突然変異「旧の結合順」で赤。</summary>
    [Fact]
    public void 州間の移住のお金の運搬はストック掛ける人数の比()
    {
        var sp = new Pop { Size = 7, Savings = new MoneyStock(100), Debt = new MoneyStock(100), BondHoldings = new MoneyStock(100) };
        var dp = new Pop { Size = 1, Savings = new MoneyStock(0), Debt = new MoneyStock(0), BondHoldings = new MoneyStock(0) };
        Territory.MoveBetweenRegions(sp, dp, 3, new Coefficients());
        double want = 100.0 * (3.0 / 7.0);
        Assert.NotEqual(100.0 / 7.0 * 3.0, want);   // 盤面の前提＝2つの結合順が倍精度で違う
        Assert.Equal(want, dp.Savings.Value); Assert.Equal(want, dp.Debt.Value); Assert.Equal(want, dp.BondHoldings.Value);
    }

    /// <summary>★人と動くお金の運搬の1本（2026-09-30 段4f・作者裁定 Q13＝書き手を Pop の中へ）＝<c>Pop.Carry</c> は送り手と受け手を同じ額で書く
    /// （貯蓄・個人債務・国債の保有のどれも、送り手が減った額と受け手が増えた額が同じ＝湧かず消えない）。州の間の移住（Territory.MoveBetweenRegions）を通して見る＋
    /// 越境（国債の保有は発行国の対外債へ振り替える＝運ぶ額0）の形。⚠突然変異「送り手の貯蓄を減らさない」「受け手の債務を足さない」で赤。</summary>
    [Fact]
    public void 人と動くお金は送り手と受け手を同じ額で書く()
    {
        var sp = new Pop { Size = 7, Savings = new MoneyStock(100), Debt = new MoneyStock(50), BondHoldings = new MoneyStock(30) };
        var dp = new Pop { Size = 1, Savings = new MoneyStock(5), Debt = new MoneyStock(2), BondHoldings = new MoneyStock(1) };
        Territory.MoveBetweenRegions(sp, dp, 3, new Coefficients());
        double f = 3.0 / 7.0;
        Assert.Equal(100 - 100 * f, sp.Savings.Value); Assert.Equal(5 + 100 * f, dp.Savings.Value);
        Assert.Equal(50 - 50 * f, sp.Debt.Value); Assert.Equal(2 + 50 * f, dp.Debt.Value);
        Assert.Equal(30 - 30 * f, sp.BondHoldings.Value); Assert.Equal(1 + 30 * f, dp.BondHoldings.Value);
        var a = new Pop { Savings = new MoneyStock(10), Debt = new MoneyStock(4), BondHoldings = new MoneyStock(3) };
        var b = new Pop { Savings = new MoneyStock(1), Debt = new MoneyStock(0), BondHoldings = new MoneyStock(2) };
        Pop.Carry(a, b, new MoneyStock(6), new MoneyStock(4), new MoneyStock(0));   // 越境の形＝運賃を引いた持参金と債務を運び、保有は運ばない
        Assert.Equal(4.0, a.Savings.Value); Assert.Equal(7.0, b.Savings.Value);
        Assert.Equal(0.0, a.Debt.Value); Assert.Equal(4.0, b.Debt.Value);
        Assert.Equal(3.0, a.BondHoldings.Value); Assert.Equal(2.0, b.BondHoldings.Value);
    }

    // ── 支払いの一元化 段3-2 の番人（2026-09-30・C9）──

    /// <summary>★港と運河の建設の工賃は労働の④の持分（労働力の生産者の産出の比・賃金は労働者）へ＝旧は自国の全POP へ頭数（財を買わない）。
    /// 港＝港の州の労働・払い手は地元の投資家（資本家ルート）と国庫（国家ルート×r）・進捗は動いた額。運河＝自国の全ての活きた州の労働・払い手は投資家（貯蓄の比）・進捗は動いた額の金建て（(2194)）。
    /// 盤面＝英の1国の双子＝投資の割合だけが違う（港 PortInvestFrac・運河 CanalInvestFrac）＝双子の貯蓄の差が建設の流れそのもの（非公開の段を反射で1回だけ回す）。
    /// ⚠突然変異「全POP へ頭数で配る」で赤（労働者でない POP の貯蓄が動く）。</summary>
    [Fact]
    public void 港と運河の建設の工賃は労働の持分へ届く()
    {
        static MultiNationSim Uk()
        {
            var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
            foreach (var n in sim.Nations) n.TelemetryEnabled = false;
            sim.Diplomacy.Log.Enabled = false;
            sim.StepQuarter();
            return sim;
        }
        static (List<Pop> pops, double[] sav) Sav(World w) { var l = new List<Pop>(); foreach (var r in w.Regions) l.AddRange(r.Pops); return (l, l.ConvertAll(p => p.Savings.Value).ToArray()); }
        static void Invoke(MultiNationSim sim, string name) => typeof(MultiNationSim).GetMethod(name, System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(sim, null);
        static HashSet<Pop> Labor(IEnumerable<Region> regs) { var s = new HashSet<Pop>(); foreach (var r in regs) foreach (var pr in r.Producers) if (pr.GoodId == Catalog.LaborId && pr.Output > 0) s.Add(r.Pops[pr.LaborPopIndex]); return s; }

        // 港：最初の港の州を混雑させる（律速率0）・近代港湾の門（★(150)＝蒸気機関の発見）を開く
        (World w, Region port, List<Pop> pops, double[] sav, double treas, double cap) Port(double frac)
        {
            var sim = Uk(); var w = sim.Nations[0].World;
            sim.Coef.PortInvestFrac = new(frac); w.Discovered[Discovery.SteamRow] = true;
            var port = w.Regions.Find(r => r.IsPort && r.InvestorPopIndex >= 0)!;
            foreach (var r in w.Regions) r.LastTradeThrottle = 1.0;   // 他の港は混雑していない＝建設は1つの港だけ
            port.LastTradeThrottle = 0; w.FiscalFundingRatio = new Share(1.0);
            Invoke(sim, "StepPorts");
            var (pops, sav) = Sav(w);
            return (w, port, pops, sav, w.Treasury.Value, port.PortCapacity);
        }
        var p0 = Port(0); var p1 = Port(new Coefficients().PortInvestFrac.Value);
        var portLabor = Labor([p1.port]);
        var investor = p1.port.Pops[p1.port.InvestorPopIndex];
        Assert.NotEmpty(portLabor);
        double gotP = 0, paidP = p0.treas - p1.treas;
        for (int i = 0; i < p1.pops.Count; i++)
        {
            double d = p1.sav[i] - p0.sav[i];
            if (ReferenceEquals(p1.pops[i], investor)) paidP -= d;
            else if (portLabor.Contains(p1.pops[i])) gotP += d;
            else Assert.True(d == 0, $"港：労働者でも投資家でもない POP（階級 {p1.pops[i].ClassId}）の貯蓄が {d} 動いた");
        }
        Assert.True(gotP > 0, "前提が崩れた：港の建設が立っていない");
        Assert.True(Math.Abs(gotP - paidP) <= 1e-9 * Math.Max(1.0, Math.Abs(p1.treas)), $"港：労働者の受け取り {gotP} ≠ 投資家と国庫の払い {paidP}");
        Assert.True(Math.Abs((p1.cap - p0.cap) * new Coefficients().PortBuildCostPerUnit - gotP) <= 1e-9 * Math.Max(1.0, gotP), "港：容量の伸びが動いた額でない");

        // 運河：スエズの技術の門を開き・開通しない建設費にする
        (World w, List<Pop> pops, double[] sav, double progress) Canal(double frac)
        {
            var sim = Uk(); var w = sim.Nations[0].World;
            sim.Coef.CanalInvestFrac = new(frac);
            var cp = sim.Diplomacy.Chokepoints.Find(k => k.IsCanal && !k.IsOpen)!;
            cp.BuildCost = 1e18;
            { int rr = CanalGate.RequiresRowOf(cp.Id); if (rr >= 0) foreach (var n in sim.Nations) n.World.Discovered[rr] = true; }   // ★(613) 旗 TechGateByDiscovery（既定 1）＝拠出する国の発見の行 requires も開ける
            Invoke(sim, "StepCanals");
            var (pops, sav) = Sav(w);
            return (w, pops, sav, cp.BuildProgress);
        }
        var c0 = Canal(0); var c1 = Canal(new Coefficients().CanalInvestFrac.Value);
        var labor = Labor(c1.w.Regions);
        var investors = new HashSet<Pop>(CapitalMarket.Investors(c1.w));   // ★段3-3（C13・2026-09-30）：運河の出資者＝投資家の述語の1本（配当の受け手と同じ集合・旧＝各州の資本家1人）
        Assert.NotEmpty(labor);
        double gotC = 0, paidC = 0;
        for (int i = 0; i < c1.pops.Count; i++)
        {
            double d = c1.sav[i] - c0.sav[i];
            bool inv = investors.Contains(c1.pops[i]), lab = labor.Contains(c1.pops[i]);
            if (inv && !lab) paidC -= d;
            else if (lab && !inv) gotC += d;
            else if (!inv && !lab) Assert.True(d == 0, $"運河：労働者でも投資家でもない POP（階級 {c1.pops[i].ClassId}）の貯蓄が {d} 動いた");
        }
        double moved = (c1.progress - c0.progress) / c1.w.FxRate;   // (2194) c337cn 進みは金建て＝自国の通貨へ戻して比べる
        Assert.True(moved > 0 && gotC > 0, "前提が崩れた：運河の建設が立っていない");
        Assert.True(Math.Abs(gotC - moved) <= 1e-9 * moved && Math.Abs(paidC - moved) <= 1e-9 * moved, $"運河：労働者の受け取り {gotC}・投資家の払い {paidC}・進捗 {moved} が一致しない");
    }

    /// <summary>★(223) 国家の港建設は国家の予算の行（行政費スライダー×PortStateFrac×裁量余剰 FiscalCapacityPerMonth×3か月×取扱高の比）＝民間の貯蓄に比例して国庫を空にしない。
    /// 旧＝PortStateFrac(0.5)×資本家の投資（州の投資家の貯蓄の 4%）×r を月初の請求の外で払った＝英の開幕に国庫 2.1万 に対し 14.3万・r=1 のまま（国庫 −12.5万・翌四半期に切り下げ 9万）。
    /// 盤面＝英の1国・蒸気機関の発見を開き・1つの港だけ混雑させ・裁量余剰を小さく置く＝国庫の減りは予算の行の額ちょうど（r＝1）で、投資家の貯蓄の比（旧式）とは桁が違う（資本家ルートは投資家の貯蓄から払う＝国庫は動かない）。
    /// 払いは国家の支払い率 r を掛ける（r＝0.5 で半分）。⚠突然変異「PortStateFrac×資本家の投資の旧式」で赤。</summary>
    [Fact]
    public void 国家の港建設は裁量余剰の予算の額だけ払い支払い率を掛ける()
    {
        static (double spent, double want, double oldWay) Run(double r)
        {
            var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
            foreach (var n in sim.Nations) n.TelemetryEnabled = false;
            sim.Diplomacy.Log.Enabled = false;
            sim.StepQuarter();
            var w = sim.Nations[0].World;
            w.Discovered[Discovery.SteamRow] = true;
            foreach (var x in w.Regions) { x.LastTradeThrottle = 1.0; x.LastPortThroughput = 0; }
            var port = w.Regions.Find(x => x.IsPort && x.InvestorPopIndex >= 0)!;
            port.LastTradeThrottle = 0; port.LastPortThroughput = 1000;
            w.FiscalFundingRatio = new Share(r); w.FiscalCapacityPerMonth = new MoneyPerMonth(100);
            double invSav = port.Pops[port.InvestorPopIndex].Savings.Value;
            double want = w.AdminSpending * w.Coef.PortStateFrac.Value * 100 * Calendar.MonthsPerQuarter * r;   // 単独の混雑した港＝取扱高の比 1
            double oldWay = 0.5 * 0.04 * invSav * r;   // 旧式＝PortStateFrac(0.5)×資本家の投資(PortInvestFrac 0.04×投資家の貯蓄)×r
            double t0 = w.Treasury.Value;
            typeof(MultiNationSim).GetMethod("StepPorts", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(sim, null);
            return (t0 - w.Treasury.Value, want, oldWay);
        }
        var full = Run(1.0); var half = Run(0.5);
        Assert.True(full.want > 0 && full.oldWay > 100 * full.want, $"前提が崩れた：旧式 {full.oldWay} が予算の行 {full.want} の100倍に届かない");
        Assert.Equal(full.want, full.spent, 6);
        Assert.Equal(half.want, half.spent, 6);
        Assert.Equal(full.spent * 0.5, half.spent, 6);   // 支払い率の分だけ（量を減らす）
    }

    /// <summary>★(293) 港の州の混雑を解くのに要る建設費 <see cref="Instruments.PortCapitalNeed"/>（計器 port_s の needMoneyAtQuarterEnd・挙動は読まない）。
    /// 係数は明示（目標 0.9・容量→取扱高 2.0・建設費 40）・律速率 0.4・潜在量 1000・減耗で失った容量 4。
    /// **期待は手で打った数**（関数の式を写さない）：目標へ上げる不足 (0.9−0.4)×1000＝500 を容量 1 単位が 2 だけ足すので 250 単位＋減耗の補填 4＝254 単位×40＝10160。
    /// 混雑していない（律速率 0.95）なら不足は負で減耗の 4 を超える＝0・潜在量 0 なら減耗の補填だけ 4×40＝160・律速率 NaN と容量→取扱高 0 は 0。
    /// ⚠突然変異：容量→取扱高の割り算を落とす（504×40）・減耗の項を落とす（250×40）・NaN の否定形を外す で赤。</summary>
    [Fact]
    public void 港の混雑を解くのに要る建設費は手で打った数と一致する()
    {
        var c = new Coefficients { PortCongestionTarget = 0.9, PortCapToThroughput = 2.0, PortBuildCostPerUnit = 40.0 };
        static Region R(double throttle, double potential) => new Region { LastTradeThrottle = throttle, LastTradePotential = potential };
        Assert.Equal(10160.0, Instruments.PortCapitalNeed(R(0.4, 1000), c, 4), 9);
        Assert.Equal(0.0, Instruments.PortCapitalNeed(R(0.95, 1000), c, 4), 9);
        Assert.Equal(160.0, Instruments.PortCapitalNeed(R(0.4, 0), c, 4), 9);
        Assert.Equal(0.0, Instruments.PortCapitalNeed(R(double.NaN, 1000), c, 4), 9);
        Assert.Equal(0.0, Instruments.PortCapitalNeed(R(0.4, 1000), new Coefficients { PortCongestionTarget = 0.9, PortCapToThroughput = 0, PortBuildCostPerUnit = 40.0 }, 4), 9);
    }

    /// <summary>★(223) 国家の港建設の請求は四半期の締め月の請求（払える額と比べて国家の支払い率 r を決める）に入る＝貢納・招聘の支度金・外資の利回りと同じ位置。請求に入れないと
    /// （旧）r＝1 のまま国庫を超えて払う。盤面＝英の1国を次の四半期の最後の日の手前まで進め・締め月の直前に蒸気機関の発見・混雑した港・大きな裁量余剰を置き、PortStateFrac の有無だけを変える
    /// ＝請求が大きいほど締め月の払えない額が増え、借りられない英では切り下げの額（払える額を埋める＝Fiscal の月初）が増える（r は切り下げで埋まるので切り下げの額で読む）。⚠突然変異「港の請求を足さない」で赤。</summary>
    [Fact]
    public void 国家の港建設の請求は四半期の締め月の請求に入る()
    {
        static double Rate(double frac)  // 返り値＝締め月の切り下げの額
        {
            var sim = new MultiNationSim([WorldData.ByName("イギリス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
            foreach (var n in sim.Nations) n.TelemetryEnabled = false;
            sim.Diplomacy.Log.Enabled = false;
            sim.StepQuarter();
            var w = sim.Nations[0].World;
            for (int d = 0; d < Calendar.DaysPerQuarter - 4; d++) sim.StepDay();   // 次の四半期の最後の数日の手前
            double b0 = w.TreasuryLedger[(int)TreasuryCat.Devalue];
            for (int d = 0; d < 4; d++)   // 最後の4日（その中に締め月の月決算が1回）：毎日、盤面を置き直す（清算が混雑の旗と取扱高を書き換える）
            {
                w.Coef.PortStateFrac = new(frac); w.Discovered[Discovery.SteamRow] = true;
                foreach (var x in w.Regions) { x.LastTradeThrottle = 0; x.LastPortThroughput = x.IsPort ? 1000 : 0; }
                w.FiscalCapacityPerMonth = new MoneyPerMonth(1e6);
                sim.StepDay();
            }
            return w.TreasuryLedger[(int)TreasuryCat.Devalue] - b0;   // 払えない額（請求−払える額）は借りられない国（英は利払いが歳入を食う）では切り下げ（インフレ税）で払える額へ入れる＝請求が大きいほど切り下げが大きい
        }
        double without = Rate(0), with = Rate(0.15);
        Assert.True(without > 0, $"前提が崩れた：港の請求なしでも切り下げが立たない（請求が払える額を超えていない）devalue={without}");
        Assert.True(with > without + 1e4, $"港の請求が締め月の請求に入っていない：切り下げ（請求なし）={without:F0}・切り下げ（請求あり）={with:F0}");
    }

    /// <summary>★人と動くお金の換算（2026-09-30 処理の一元化 段4e＝(120) の残り）：越境移民の持参金と債務は受入国の通貨へ換算して運ぶ（移し方の1本と同じ規則
    /// ＝払い手の為替÷受け手の為替）。差は換算の台帳へ＝世界の名目の基礎貨幣の動き＝換算の台帳の動き・国ごとの D は各自の通貨で閉じる。
    /// 盤面＝英（為替1）→仏（為替0.5）＝仏は2倍の名目で受け取る（運賃0）。⚠突然変異「持参金を換算しない」「債務を換算しない」で赤。</summary>
    [Fact]
    public void 越境の持参金と債務は受入国の通貨へ換算され差は換算の台帳へ入る()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
        uk.ExchangeRate = 1.0; fr.ExchangeRate = 0.5;
        var sp = uk.Regions[0].PopOf(PopClass.Worker)!; var dp = fr.Regions[0].PopOf(PopClass.Worker)!;
        Bank.Lend(uk, sp, 30);
        double flow = 0.1 * sp.Size, sav = sp.Savings.Value * (flow / sp.Size), debt = (sp.Debt * (flow / sp.Size)).Value;
        Assert.True(sav > 0 && debt > 0, "前提が崩れた：持参金か債務が無い");
        double dUk = D(uk), dFr = D(fr), fx0 = sim.Diplomacy.CumulativeFxResidual, bm0 = (uk.BaseMoney + fr.BaseMoney).Value;
        double dpSav0 = dp.Savings.Value, dpDebt0 = dp.Debt.Value, hFr = (fr.Bank!.HouseholdLoans).Value, hUk = uk.Bank.HouseholdLoans.Value;
        sim.MoveMigrants(uk, fr, uk.Regions[0], fr.Regions[0], PopClass.Worker, flow);
        double tol = 1e-9 * System.Math.Max(1.0, System.Math.Abs(bm0));
        Assert.Equal(dpSav0 + 2 * sav, dp.Savings.Value, 6);
        Assert.Equal(dpDebt0 + 2 * debt, dp.Debt.Value, 6);
        Assert.Equal(hFr + 2 * debt, fr.Bank.HouseholdLoans.Value, 6);
        Assert.Equal(hUk - debt, uk.Bank.HouseholdLoans.Value, 6);
        double fxMoved = sim.Diplomacy.CumulativeFxResidual - fx0;
        Assert.Equal(sav - debt, fxMoved, 6);   // 換算の差＝運んだ基礎貨幣（持参金−債務）×(0.5 の国の名目 2倍 − 1)
        Assert.True(System.Math.Abs((uk.BaseMoney + fr.BaseMoney).Value - bm0 - fxMoved) <= tol, "世界の名目の動き ≠ 換算の台帳の動き");
        Assert.True(System.Math.Abs(D(uk) - dUk) <= tol && System.Math.Abs(D(fr) - dFr) <= tol, "国ごとの D が閉じない");
    }

    /// <summary>★人と動くお金の換算（段4e）：割譲で州ごと別の国へ移る POP の貯蓄と債務は受け手の通貨へ（換算の1本・差は換算の台帳へ）。
    /// 旧＝名目のまま＝為替 1 の国の州が為替 0.5 の国へ移ると貯蓄の金の値打ちが半分になった。⚠突然変異「割譲で換算しない」で赤。</summary>
    [Fact]
    public void 割譲の州の貯蓄と債務は受け手の通貨へ換算され差は換算の台帳へ入る()
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: 1789, coef: new Coefficients()) { DiplomacyFrozen = true };
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
        uk.ExchangeRate = 1.0; fr.ExchangeRate = 0.5;
        var r = uk.Regions[1];
        var mer = r.Pops[r.MerchantPopIndex];
        Bank.Lend(uk, mer, 50);
        double S = r.SumSavings().Value, Dr = 0; foreach (var p in r.Pops) Dr += p.Debt.Value;
        Assert.True(S > 0 && Dr > 0, "前提が崩れた");
        double dUk = D(uk), dFr = D(fr), fx0 = sim.Diplomacy.CumulativeFxResidual, bm0 = (uk.BaseMoney + fr.BaseMoney).Value, hFr = (fr.Bank!.HouseholdLoans).Value;
        Territory.TransferRegion(uk, fr, r, Territory.Rehoming.Ceded);
        double S1 = r.SumSavings().Value, D1 = 0; foreach (var p in r.Pops) D1 += p.Debt.Value;
        Assert.Equal(2 * S, S1, 6); Assert.Equal(2 * Dr, D1, 6);
        Assert.Equal(hFr + 2 * Dr, fr.Bank.HouseholdLoans.Value, 6);
        double fxMoved = sim.Diplomacy.CumulativeFxResidual - fx0;
        double tol = 1e-9 * System.Math.Max(1.0, System.Math.Abs(bm0));
        Assert.True(System.Math.Abs(fxMoved - (S - Dr)) <= tol, $"換算の台帳の動き {fxMoved} ≠ 州の基礎貨幣 {S - Dr}");
        Assert.True(System.Math.Abs((uk.BaseMoney + fr.BaseMoney).Value - bm0 - fxMoved) <= tol, "世界の名目の動き ≠ 換算の台帳の動き");
        Assert.True(System.Math.Abs(D(uk) - dUk) <= tol && System.Math.Abs(D(fr) - dFr) <= tol, "割譲で国ごとの D が閉じない");
    }
}

/// <summary>★盤面の道具（2026-09-30 段4g・作者裁定 Q13＝<see cref="Pop.Savings"/> は Pop の中だけが書く＝<c>init</c>）：テストの盤面を組むための貯蓄の代入の1本。
/// SimCore に口を増やさない（反射で Pop の欄へ直に書く＝盤面を作るだけ＝お金の移し方ではない）。お金を動かす番人は移し方の1本（World.Transfer）を使うこと。</summary>
internal static class Board
{
    private static readonly System.Reflection.FieldInfo SavingsField =
        typeof(Pop).GetField("_savings", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
        ?? throw new System.InvalidOperationException("Pop の貯蓄の欄（_savings）が見つからない");

    /// <summary>盤面の貯蓄を <paramref name="v"/> にする（複合代入は呼び手が <c>p.SetSavings(p.Savings + x)</c> と書く）。</summary>
    internal static void SetSavings(this Pop p, double v) => SavingsField.SetValue(p, new MoneyStock(v));
}
