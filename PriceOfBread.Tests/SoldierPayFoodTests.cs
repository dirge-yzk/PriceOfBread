using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2199) c338sp 兵の基本の給与の単価＝募集の 2 階級の〈代金の分〉（売れた労働の代金÷働き盛り・徴兵は÷頭数）＋〈食の分〉（買わずに食べた分の値の和÷頭数）。
/// 幹部の給与は代金の分だけ（同じ食を 2 回払わない）。請求・定員・空席の所得・計器の 4 か所が同じ単価で揃う。
/// 事前登録 measurements/m2199_20261222_prereg_sp.txt [3] の T1〜T9 と追記 2 の T10。期待は試験の手の式（エンジンの単価の関数を呼ばない）。自給の値（SubsistenceValuePerMonth）は試験が手で置く。
/// 着手前の木（3df69aa19 の SimCore）でも同じファイルがビルドでき、全部赤（突然変異の表 measurements/m2199_20261222_mutants.txt の μold）。</summary>
public class SoldierPayFoodTests
{
    static readonly System.Reflection.MethodInfo EmptySeatIncomeM =
        typeof(Meritocracy).GetMethod("EmptySeatIncome", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;

    static Simulation France() { var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent()); sim.Run(1); return sim; }

    static bool Recruit(Pop p, Coefficients c) => !p.IsSoldier && (p.ClassId == c.SoldierRecruitClassA || p.ClassId == c.SoldierRecruitClassB);

    /// <summary>州ごとに違う食の値を置く：i 番目の州の農民＝0.4＋0.9×i、都市労働者＝その 0.25 倍（1 人あたり）。</summary>
    static void PlaceFood(World w, Coefficients c, double scale = 1.0)
    {
        for (int i = 0; i < w.Regions.Count; i++)
            foreach (var p in w.Regions[i].Pops)
                if (Recruit(p, c)) p.SubsistenceValuePerMonth = new MoneyPerMonth(scale * (0.4 + 0.9 * i) * (p.ClassId == c.SoldierRecruitClassA ? 1.0 : 0.25) * p.Size);
    }

    static double Food(Region r, Coefficients c) { double f = 0; foreach (var p in r.Pops) if (Recruit(p, c)) f += p.SubsistenceValuePerMonth.Value; return f; }

    /// <summary>手の単価：代金の分（働き盛り 1 人）・基本の給与（志願＝働き盛り割り、徴兵＝頭数割り、どちらも＋食の値÷頭数）。</summary>
    static (double Cash, double Base) Hand(Region r, Coefficients c, bool keep)
    {
        double bill = RecruitWageLaborPriceTests.HandBill(r, c); var (a, h) = RecruitWageLaborPriceTests.HandPool(r, c);
        double cash = a > 0 ? bill / a : 0;
        return (cash, h > 0 ? (keep ? bill / h : cash) + Food(r, c) / h : 0);
    }

    static double Equip(World w, Coefficients c)
    {
        double e = 0;
        for (int b = 0; b < c.MilitaryGoods.Length; b++) if (c.MilitaryGoods[b] < Catalog.RefPrices.Length) e += c.MilitaryUpkeepScale * c.MilitaryRates[b] * Catalog.RefPrices[c.MilitaryGoods[b]];
        return e * w.CostPriceLevel;
    }

    static void Law(World w, ConscriptionLaw law) { w.ConscriptionLaw = law; w.Policy.ConscriptionLaw = law; }

    static void Near(double expect, double got, double rel, string what)
        => Assert.True(System.Math.Abs(got - expect) <= rel * System.Math.Abs(expect), $"{what}：{got:R} ≠ 手の式 {expect:R}");

    sealed record Settled(double Claim, double Base, double Cash, double Full, double Train, double Rate, double[] Got, double[] BaseUnit, double[] CashUnit, double Gear);

    /// <summary>月の決算 1 回：30 日目の日次の後に食の値を置き（scale 倍）、手の満額を数えてから締める。envelope＝(基本の満額, 代金の分の満額) から器を決める式（null＝器は十分に大きい）・cadre＝幹部の割合。</summary>
    static Settled Settle(ConscriptionLaw law, double scale, double cadre, System.Func<double, double, double>? envelope = null, bool equip = false)
    {
        var sim = France(); var w = sim.World; var c = w.Coef; bool keep = law >= ConscriptionLaw.Selective;
        Law(w, law);
        c.MilitaryCadrePayRatio = cadre; c.MaxSoldierFraction = new Share(1e-12);   // 席をほぼ 0＝この月に兵が増えない
        c.MilitaryEnvelopeShare = new Share(1e9);
        for (int d = 0; d < Calendar.DaysPerMonth - 1; d++) sim.StepDay();
        sim.StepDayOpen(); sim.StepDayDaily();
        PlaceFood(w, c, scale);
        double b = 0, g = 0; int n = w.Regions.Count; var bu = new double[n]; var cu = new double[n]; var size = new double[n]; int with = 0;
        for (int i = 0; i < n; i++)
        {
            var r = w.Regions[i]; if (r.SoldierPopIndex < 0) continue;
            size[i] = r.Pops[r.SoldierPopIndex].Size; (cu[i], bu[i]) = Hand(r, c, keep);
            b += size[i] * bu[i]; g += size[i] * cu[i]; if (size[i] > 0) with++;
        }
        Assert.True(with >= 3 && b > 0 && g > 0, $"前提が崩れた：兵の居る州 {with}・基本の満額 {b}・代金の分の満額 {g}");
        if (envelope is not null)
        {
            if (!equip) c.MilitaryUpkeepScale = 0;   // 装備の請求を立てない＝基本の残りが幹部へ行く
            c.MilitaryEnvelopeShare = new Share(1.0);
            double one = Military.EnvelopeOf(w, c); Assert.True(one > 0, "前提が崩れた：器が 0");
            c.MilitaryEnvelopeShare = new Share(envelope(b, g) / one);
        }
        double full = Military.SoldierPayFull(w, c);
        sim.StepDayClose(); w.FlushLog();
        var got = new double[n];
        for (int i = 0; i < n; i++) if (size[i] > 0) got[i] = w.Regions[i].Pops[w.Regions[i].SoldierPopIndex].EarnedPerMonth.Value / size[i];
        return new Settled(w.LastSoldierPayPerMonth.Value, b, g, full, w.MilitaryTrainingFill, w.FiscalFundingRatio.Value, got, bu, cu, w.LastMilitaryClaimPerMonth.Value);
    }

    [Fact]
    public void T1_自給の値を2倍にすると単価の増えは足した値を頭数で割った分()
    {
        var w = France().World; var c = w.Coef; var r = w.Region;
        PlaceFood(w, c, 2.0);
        double f = Food(r, c); var (_, h) = RecruitWageLaborPriceTests.HandPool(r, c);
        double u0 = Military.RecruitWage(r, c), k0 = Military.RecruitWage(r, c, keep: true);
        Assert.True(f > 0 && u0 > 0 && k0 > 0, $"前提が崩れた：食の値 {f}・単価 {u0}・手当 {k0}");
        PlaceFood(w, c, 4.0);
        Near(f / h, Military.RecruitWage(r, c) - u0, 1e-12, "志願の単価の増え");
        Near(f / h, Military.RecruitWage(r, c, keep: true) - k0, 1e-12, "徴兵の手当の増え");
    }

    [Fact]
    public void T2_子を足して頭数と自給の値が2倍なら食の分は同じ()
    {
        var w = France().World; var c = w.Coef; var r = w.Region;
        (double U, double K) FoodPart()
        {
            double u = Military.RecruitWage(r, c), k = Military.RecruitWage(r, c, keep: true);
            var keepV = new System.Collections.Generic.Dictionary<Pop, MoneyPerMonth>();
            foreach (var p in r.Pops) if (Recruit(p, c)) { keepV[p] = p.SubsistenceValuePerMonth; p.SubsistenceValuePerMonth = new MoneyPerMonth(0); }
            var d = (u - Military.RecruitWage(r, c), k - Military.RecruitWage(r, c, keep: true));
            foreach (var kv in keepV) kv.Key.SubsistenceValuePerMonth = kv.Value;
            return d;
        }
        PlaceFood(w, c, 3.0);
        var a = FoodPart(); double expect = Food(r, c) / RecruitWageLaborPriceTests.HandPool(r, c).Heads;
        foreach (var p in r.Pops)
            if (Recruit(p, c) && p.Size > 0)
            {
                var ages = (double[])p.Ages.Clone();
                for (int k = 0; k < ages.Length; k++) ages[k] *= 0.5;
                ages[0] += 0.25; ages[1] += 0.25;   // 0〜9 歳の男女
                p.Ages = ages; p.Size *= 2; p.SubsistenceValuePerMonth = new MoneyPerMonth(2 * p.SubsistenceValuePerMonth.Value);
            }
        var b = FoodPart();
        Near(expect, a.U, 1e-12, "志願の食の分"); Near(expect, a.K, 1e-12, "徴兵の食の分");
        Near(expect, b.U, 1e-12, "子を足した後の志願の食の分"); Near(expect, b.K, 1e-12, "子を足した後の徴兵の食の分");
    }

    [Fact]
    public void T3_幹部の給与は自給の値で動かず基本の給与だけが食の分だけ増える()
    {
        foreach (var law in new[] { ConscriptionLaw.Volunteer, ConscriptionLaw.Selective })
        {
            var z0 = Settle(law, 0.0, 0.0); var z1 = Settle(law, 0.0, 1.0);
            var f0 = Settle(law, 2.0, 0.0); var f1 = Settle(law, 2.0, 1.0);
            Assert.Equal(1.0, z1.Train); Assert.Equal(1.0, f1.Train);
            Near(z1.Cash, z1.Claim - z0.Claim, 1e-9, $"{law}：自給 0 の幹部の給与");
            Near(f1.Cash, f1.Claim - f0.Claim, 1e-9, $"{law}：自給のある盤の幹部の給与");
            Near(z1.Claim - z0.Claim, f1.Claim - f0.Claim, 1e-9, $"{law}：幹部の給与が自給の値で動いた");
            Assert.True(f0.Base > z0.Base * 1.01, $"前提が崩れた：食の分が見えない（{z0.Base} → {f0.Base}）");
            Near(f0.Base - z0.Base, f0.Claim - z0.Claim, 1e-9, $"{law}：基本の給与の増え");
        }
    }

    [Fact]
    public void T4a_州ごとに食の値が違う国で請求の和と受け取りが手の式と一致する()
    {
        foreach (var law in new[] { ConscriptionLaw.Volunteer, ConscriptionLaw.Selective })
        {
            var plain = Settle(law, 1.0, 0.0);
            Near(plain.Base, plain.Full, 1e-9, $"{law}：SoldierPayFull");
            Near(plain.Base, plain.Claim, 1e-9, $"{law}：幹部なしの請求");
            var half = Settle(law, 1.0, 0.7, (b, g) => b + 0.6 * g); var full = Settle(law, 1.0, 0.7);
            Assert.True(half.Train > 0.05 && half.Train < 0.95, $"前提が崩れた：幹部の充足 {half.Train}（途中でない）");
            Assert.Equal(1.0, full.Train);
            foreach (var s in new[] { half, full })
            {
                Near(s.Base + s.Train * 0.7 * s.Cash, s.Claim, 1e-9, $"{law}：幹部の充足 {s.Train} の請求");
                for (int i = 0; i < s.Got.Length; i++)
                    if (s.Got[i] > 0) Near(s.Rate * (s.BaseUnit[i] + s.Train * 0.7 * s.CashUnit[i]), s.Got[i], 1e-9, $"{law}：州 {i} の兵 1 人の受け取り");
            }
        }
    }

    [Fact]
    public void T4b_定員から逆算した1人の給与は手で組んだ国の和と一致する()
    {
        void Check(World w, bool single)
        {
            var c = w.Coef; c.MaxSoldierFraction = new Share(1e9);   // 人口の側を外す
            PlaceFood(w, c, 2.0);
            double bill = 0, wa = 0, heads = 0, food = 0;
            foreach (var r in w.Regions)
            {
                if (!(Military.RegionManpower(r, c) > 0)) continue;
                var (a, h) = RecruitWageLaborPriceTests.HandPool(r, c); bill += RecruitWageLaborPriceTests.HandBill(r, c); wa += a; heads += h; food += Food(r, c);
            }
            double env = Military.EnvelopeOf(w, c);
            Assert.True(env > 0 && food > 0 && bill > 0 && heads > wa, $"前提が崩れた：器 {env}・食 {food}・代金 {bill}");
            foreach (var law in new[] { ConscriptionLaw.Volunteer, ConscriptionLaw.Selective })
            {
                Law(w, law);
                bool keep = law >= ConscriptionLaw.Selective;
                double unit = Military.EnvelopeOf(w, c) / Military.EstablishmentOf(w, c, out _) - Equip(w, c);
                Near(bill / (keep ? heads : wa) + food / heads, unit, 1e-9, $"{law}：定員の 1 人の給与");
                if (single) Near(Military.RecruitWage(w.Region, c, keep), unit, 1e-9, $"{law}：州が 1 つの国の請求の単価");
            }
        }
        var many = France().World; Assert.True(many.Regions.Count >= 3, $"前提が崩れた：州の数 {many.Regions.Count}");
        Check(many, single: false);
        var sim = new MultiNationSim([WorldData.ByName("ハワイ王国"), WorldData.ByName("フランス")], seed: 1789UL, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var one = sim.Nations[0].World; Assert.Single(one.Regions);
        Check(one, single: true);
    }

    [Fact]
    public void T5_自給の値が0の州は代金の分だけの単価とビットで同じ()
    {
        var w = France().World; var c = w.Coef; var r = w.Region;
        double bill = 0;   // エンジンと同じ結合の順で組んだ代金（ビットの比べのため）
        foreach (var s in r.Producers)
        {
            if ((s.GoodId != Catalog.LaborId && s.GoodId != Catalog.FarmLaborId) || s.Bankrupt || s.RecipeName != "" || s.Inputs.Count > 0) continue;
            if (s.LaborPopIndex < 0 || s.LaborPopIndex >= r.Pops.Count || !Recruit(r.Pops[s.LaborPopIndex], c)) continue;
            var m = r.Markets[s.GoodId]; double q = m.LastProduced > 1e-12 ? s.Output * (m.LastSold / m.LastProduced) : 0;
            if (q > 0 && m.Price > 0) bill += q * m.Price;
        }
        var (a, h) = RecruitWageLaborPriceTests.HandPool(r, c);
        foreach (double v in new[] { 0.0, -3.0, double.NaN })
        {
            foreach (var p in r.Pops) if (Recruit(p, c)) p.SubsistenceValuePerMonth = new MoneyPerMonth(v);
            Assert.Equal(System.BitConverter.DoubleToInt64Bits(bill / a), System.BitConverter.DoubleToInt64Bits(Military.RecruitWage(r, c)));
            Assert.Equal(System.BitConverter.DoubleToInt64Bits(bill / h), System.BitConverter.DoubleToInt64Bits(Military.RecruitWage(r, c, keep: true)));
        }
        PlaceFood(w, c, 1.0);   // 対照：同じ盤で値を置くと動く
        Assert.True(Military.RecruitWage(r, c) > bill / a + 0.1 && Military.RecruitWage(r, c, keep: true) > bill / h + 0.1, "対照：自給の値を置いても単価が動かない");
    }

    [Fact]
    public void T6_募集の2階級でない層の自給の値は単価にも定員にも入らない()
    {
        var w = France().World; var c = w.Coef; var r = w.Region;
        c.MaxSoldierFraction = new Share(1e9);
        PlaceFood(w, c, 1.0);
        (double, double, double) Read() => (Military.RecruitWage(r, c), Military.RecruitWage(r, c, keep: true), Military.EstablishmentOf(w, c, out _));
        var before = Read(); int soldiers = 0, others = 0;
        foreach (var x in w.Regions) foreach (var p in x.Pops)
            if (!Recruit(p, c)) { if (p.IsSoldier) soldiers++; else others++; p.SubsistenceValuePerMonth = new MoneyPerMonth(50.0 * (p.Size + 1)); }
        Assert.True(soldiers > 0 && others > 0, "前提が崩れた：兵とほかの層");
        Assert.Equal(before, Read());
        PlaceFood(w, c, 2.0);   // 対照：募集の層に置くと動く
        var after = Read();
        Assert.True(after.Item1 > before.Item1 && after.Item2 > before.Item2 && after.Item3 < before.Item3, $"対照：募集の層の自給の値で動かない（{before} → {after}）");
    }

    [Fact]
    public void T7_食の値が違う州で空席の所得は兵が1人入った後の受け取りと一致する()
    {
        var w = France().World; var c = w.Coef; var cap = w.Region;
        PlaceFood(w, c, 1.5); c.MilitaryCadrePayRatio = 0.7;
        foreach (var p in cap.Pops) if (Recruit(p, c)) p.SubsistenceValuePerMonth = new MoneyPerMonth(4.2 * p.Size);   // 首都はほかの州と違う食の値
        Pop seat = cap.Pops[cap.SoldierPopIndex], farm = null!;
        foreach (var p in cap.Pops) if (!p.IsSoldier && p.ClassId == c.SoldierRecruitClassA && p.Size > 1) { farm = p; break; }
        seat.Size = 0; seat.EarnedPerMonth = new MoneyPerMonth(0);
        const double Paid = 0.8;   // 国の支払い率
        foreach (var law in new[] { ConscriptionLaw.Volunteer, ConscriptionLaw.Selective })
            foreach (double fill in new[] { 0.0, 0.5, 1.0 })
            {
                Law(w, law); bool keep = law >= ConscriptionLaw.Selective; w.MilitaryTrainingFill = fill;
                double One(Region r) { var u = Hand(r, c, keep); return Paid * (u.Base + fill * 0.7 * u.Cash); }
                int n = 0;
                foreach (var r in w.Regions)
                    if (r.SoldierPopIndex >= 0 && r.Pops[r.SoldierPopIndex] is { Size: > 0 } s) { s.EarnedPerMonth = new MoneyPerMonth(s.Size * One(r)); n++; }
                Assert.True(n >= 2, $"前提が崩れた：ほかの州の兵 {n}");
                double got = (double)EmptySeatIncomeM.Invoke(null, [w, cap, seat, farm, c])!;
                Near(One(cap) * farm.AgeShare(16, 60), got, 1e-12, $"{law}・幹部の充足 {fill}");
            }
    }

    [Fact]
    public void T8_計器conscripttgt_sの1人の費用と席は食の分を足した手の式と一致する()
    {
        var w = France().World; var c = w.Coef; c.MaxSoldierFraction = new Share(1e9); PlaceFood(w, c, 2.0);
        foreach (var law in new[] { ConscriptionLaw.Volunteer, ConscriptionLaw.Selective })
        {
            Law(w, law); bool keep = law >= ConscriptionLaw.Selective;
            double bill = 0, size = 0, heads = 0, food = 0;
            foreach (var r in w.Regions)
            {
                if (!(Military.RegionManpower(r, c) > 0)) continue;
                var (a, h) = RecruitWageLaborPriceTests.HandPool(r, c); bill += RecruitWageLaborPriceTests.HandBill(r, c); size += keep ? h : a; heads += h; food += Food(r, c);
            }
            double per = bill / size + food / heads + Equip(w, c);
            var head = Instruments.ConscriptTgtHeaderText.Split('\t'); string? row = Instruments.ConscriptTgtRow(w, 0);
            Assert.NotNull(row);
            double Col(string n) => double.Parse(row!.Split('\t')[System.Array.IndexOf(head, n)], System.Globalization.CultureInfo.InvariantCulture);
            Near(per, Col("perSoldierCostPerMonth"), 1e-8, $"{law}：1 人の費用");
            Near(Military.EnvelopeOf(w, c) / per, Col("seatsK"), 1e-8, $"{law}：席");
        }
    }

    [Fact]
    public void T9_器が基本の給与に足りない月は幹部の給与が0で受け取りは全州で同じ比になる()
    {
        foreach (var law in new[] { ConscriptionLaw.Volunteer, ConscriptionLaw.Selective })
        {
            var s = Settle(law, 1.0, 1.0, (b, _) => 0.6 * b);
            Assert.True(s.Train >= 0 && s.Train <= 1e-9, $"{law}：幹部の充足 {s.Train}");
            Near(0.6 * s.Base, s.Claim, 1e-9, $"{law}：請求");
            for (int i = 0; i < s.Got.Length; i++)
                if (s.Got[i] > 0) Near(s.Rate * 0.6 * s.BaseUnit[i], s.Got[i], 1e-9, $"{law}：州 {i} の兵 1 人の受け取り");
        }
    }

    /// <summary>止める線 L2 の読み（fiscal_s の陸と艦の請求の和が兵の給与の請求の 1e-6 倍以下の月）が、器が基本の給与に足りない月に当たり、足りる月に当たらない。</summary>
    [Fact]
    public void T10_器が基本の給与に足りない月は装備の請求が0で足りる月は装備の請求が立つ()
    {
        foreach (var law in new[] { ConscriptionLaw.Volunteer, ConscriptionLaw.Selective })
        {
            var s = Settle(law, 1.0, 1.0, (b, _) => 0.9 * b, equip: true);
            Near(0.9 * s.Base, s.Claim, 1e-9, $"{law}：足りない月の給与の請求");
            Assert.True(s.Gear <= 1e-6 * s.Claim, $"{law}：足りない月の装備の請求 {s.Gear}（給与 {s.Claim}）");
            var t = Settle(law, 1.0, 1.0, (b, _) => 1.1 * b, equip: true);
            Assert.True(t.Gear > 1e-6 * t.Claim, $"{law}：足りる月の装備の請求 {t.Gear}（給与 {t.Claim}）");
        }
    }
}
