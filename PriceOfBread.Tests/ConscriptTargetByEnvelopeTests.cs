using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1658) c197rc 旗 ConscriptTargetByEnvelope：戦時の徴募の州の目標＝max(席, min(器, 割合×法の倍率×母数))（Military.WarSeat）。
/// 器＝EnvelopeOf÷1 人の費用（賃金＋装備×CostPriceLevel）を州の母数の比で按分した数。事前登録 measurements/m1658_20261206_prereg_rc.txt [7]。
/// 盤面は試験の中で置く（仏英・仏日の MultiNationSim に戦争を足し、先頭の国を皆兵・総動員に置く）。期待の器は試験が自分で組む（EstablishmentOf を呼ばない）。
/// 突然変異の表＝事前登録 [10]（μ0 旗を読まない→T1・T3・T5／μ1 :159 だけ旧→T1・T5／μ2 :192 だけ旧→T3／μ3 器から借入の段を外す→T5／μ4 皆兵の倍率を落とす→T2／μ5 計器の装備の項を落とす→I1）。</summary>
public class ConscriptTargetByEnvelopeTests
{
    private sealed record Board(MultiNationSim Sim, World W, Coefficients C);

    private static Board War(NationConfig a, NationConfig b, double spending)
    {
        var sim = new MultiNationSim([a, b], seed: 1789);
        sim.StepQuarter();   // 開幕の直後は歳入が無い＝器 0（1 四半期を進めて器と賃金を立てる）
        sim.Diplomacy.Wars.Clear();
        var w = sim.Nations[0].World; var c = w.Coef;
        w.ConscriptionLaw = ConscriptionLaw.Universal;
        w.Mobilized = true;
        sim.Diplomacy.Wars.Add(new War { A = w.SelfPower!, B = sim.Nations[1].World.SelfPower! });
        if (spending >= 0) w.SetMilitarySpending(new Share(spending), w.NavalSpendShare);
        return new Board(sim, w, c);
    }

    private static Pop? SoldierOf(Region r) { foreach (var p in r.Pops) if (p.IsSoldier) return p; return null; }

    private static double[] Sizes(World w)
    {
        var s = new double[w.Regions.Count];
        for (int i = 0; i < s.Length; i++) s[i] = SoldierOf(w.Regions[i])?.Size ?? double.NaN;
        return s;
    }

    /// <summary>試験が自分で組む 1 人の費用（徴募の母数の賃金の和〔(1826) c246rw 人力の労働の売れた量×州の値段〕÷大きさの和＋装備の参照の値段×CostPriceLevel）。</summary>
    private static double PerSoldier(World w, Coefficients c)
    {
        bool keep = w.ConscriptionLaw >= ConscriptionLaw.Selective;
        double earn = 0, size = 0, heads = 0, food = 0;
        foreach (var r in w.Regions)
        {
            if (!(Military.RegionManpower(r, c) > 0)) continue;
            earn += RecruitWageLaborPriceTests.HandBill(r, c);   // (1826) c246rw 新しい規則の手の和（人力の労働の売れた量×州の値段）
            var pool = RecruitWageLaborPriceTests.HandPool(r, c); size += keep ? pool.Heads : pool.Adults; heads += pool.Heads; food += RecruitWageLaborPriceTests.HandFoodSum(r, c);   // (2199) 食の分
        }
        double equip = 0;
        for (int b = 0; b < c.MilitaryGoods.Length; b++)
            if (c.MilitaryGoods[b] < Catalog.RefPrices.Length) equip += c.MilitaryUpkeepScale * c.MilitaryRates[b] * Catalog.RefPrices[c.MilitaryGoods[b]];
        return (size > 1e-9 ? earn / size : 0) + (heads > 1e-9 ? food / heads : 0) + equip * w.CostPriceLevel;
    }

    /// <summary>州ごとの母数と器（envelope÷1 人の費用を母数の比で按分）。</summary>
    private static (double[] Man, double[] Econ, double NatMan, double EconNat) Shares(World w, Coefficients c, double envelope)
    {
        int n = w.Regions.Count;
        var man = new double[n]; double nat = 0;
        for (int i = 0; i < n; i++) { double m = Military.RegionManpower(w.Regions[i], c); man[i] = m > 0 ? m : 0; nat += man[i]; }
        double per = PerSoldier(w, c);
        double econNat = per > 1e-9 ? envelope / per : 0;
        var econ = new double[n];
        for (int i = 0; i < n; i++) econ[i] = nat > 1e-9 ? econNat * man[i] / nat : 0;
        return (man, econ, nat, econNat);
    }

    private static void SetSoldiers(World w, System.Func<int, double> size)
    {
        for (int i = 0; i < w.Regions.Count; i++) if (SoldierOf(w.Regions[i]) is { } s) s.Size = size(i);
    }

    private const double WarFracLow = 0.22;   // 総動員の割合の項の下界（MobilizationConscriptFrac・(1676) c201cd で法の倍率 2.5 と深さを消した＝0.22×2.5 から 0.22 へ）

    [Fact]
    public void T1_器が小さい国は戦時でも器を超えて兵を取らない()
    {
        var b = War(NationConfig.France(), NationConfig.Britain(), 0.2);
        Assert.True(b.C.MobilizationConscriptFrac.Value >= WarFracLow - 1e-12, "前提が崩れた：総動員の割合が 0.22 未満");
        SetSoldiers(b.W, _ => 0.01);
        var sh = Shares(b.W, b.C, Military.EnvelopeOf(b.W, b.C));
        double rate = b.C.ConscriptionRatePerMonth.Value;
        var before = Sizes(b.W);
        int oldOver = 0, room = 0;
        for (int i = 0; i < before.Length; i++)
        {
            if (double.IsNaN(before[i]) || !(sh.Man[i] > 0)) continue;
            if (before[i] < sh.Econ[i]) room++;
            if (before[i] + rate * (WarFracLow * sh.Man[i] - before[i]) > sh.Econ[i] * 1.01) oldOver++;
        }
        Assert.True(room > 0 && oldOver > 0, $"前提が崩れた：器の下に兵がいる州 {room}・旧の規則なら器を超える州 {oldOver}（器の国の和 {sh.EconNat:G6}・母数 {sh.NatMan:G6}）");
        Military.Step(b.W, b.C, atWar: true);
        var after = Sizes(b.W);
        int grew = 0;
        for (int i = 0; i < after.Length; i++)
        {
            if (double.IsNaN(before[i])) continue;
            double cap = System.Math.Max(before[i], sh.Econ[i]);
            Assert.True(after[i] <= cap * (1 + 1e-9) + 1e-12, $"州 {b.W.Regions[i].Name}：兵 {before[i]:G6}→{after[i]:G6} が器 {sh.Econ[i]:G6} を超えた");
            if (after[i] > before[i] + 1e-12) grew++;
        }
        Assert.True(grew > 0, "器の下の州で兵が 1 つも増えない（徴募が止まった）");
    }

    /// <summary>(1658) T6：器が小さい盤面では総動員でも器を超えて兵を取らない（選抜と皆兵の両方）。MilitaryTests の総動員の深さの番人（器が大きい盤面）の対。
    /// 事前登録 measurements/m1658_20261206_prereg_rc.txt [19]。旗 0（μ0）で赤。</summary>
    [Theory]
    [InlineData(ConscriptionLaw.Selective)]
    [InlineData(ConscriptionLaw.Universal)]
    public void T6_器が小さい国は総動員でも器を超えない(ConscriptionLaw law)
    {
        var b = War(NationConfig.France(), NationConfig.Britain(), 0.2);
        b.W.ConscriptionLaw = law;
        SetSoldiers(b.W, _ => 0.01);
        var sh = Shares(b.W, b.C, Military.EnvelopeOf(b.W, b.C));
        double frac = b.C.MobilizationConscriptFrac.Value;   // 総動員の割合の項（(1676) 法の倍率を消した＝選抜と皆兵で同じ）
        double rate = b.C.ConscriptionRatePerMonth.Value;
        var before = Sizes(b.W);
        int oldOver = 0;
        for (int i = 0; i < before.Length; i++)
            if (!double.IsNaN(before[i]) && sh.Man[i] > 0 && before[i] + rate * (frac * sh.Man[i] - before[i]) > sh.Econ[i] * 1.01) oldOver++;
        Assert.True(oldOver > 0, $"前提が崩れた：旧の規則でも器を超える州が無い（器の国の和 {sh.EconNat:G6}・母数 {sh.NatMan:G6}）");
        Military.Step(b.W, b.C, atWar: true);
        var after = Sizes(b.W);
        int grew = 0;
        for (int i = 0; i < after.Length; i++)
        {
            if (double.IsNaN(before[i])) continue;
            double cap = System.Math.Max(before[i], sh.Econ[i]);
            Assert.True(after[i] <= cap * (1 + 1e-9) + 1e-12, $"{law} 州 {b.W.Regions[i].Name}：兵 {before[i]:G6}→{after[i]:G6} が器 {sh.Econ[i]:G6} を超えた");
            if (after[i] > before[i] + 1e-12) grew++;
        }
        Assert.True(grew > 0, $"{law}：器の下の州で兵が 1 つも増えない（徴募が止まった）");
    }

    [Fact]
    public void T2_器が大きい国は今と同じ割合の目標に届く()
    {
        var b1 = War(NationConfig.France(), NationConfig.Britain(), -1);
        b1.C.MilitaryEnvelopeShare = new Share(b1.C.MilitaryEnvelopeShare.Value * 1e4);   // 器の割合を 1e4 倍＝1 人の費用を 1e-4 倍にした時と同じ席の数（装備の単価は触らない）＝器が割合の項を押さえない盤面（(1933)）
        SetSoldiers(b1.W, _ => 0.01);
        var sh = Shares(b1.W, b1.C, Military.EnvelopeOf(b1.W, b1.C));
        double top = System.Math.Max(b1.C.ConscriptionFraction.Value, b1.C.MobilizationConscriptFrac.Value);   // (1676) 法の倍率を消した
        Assert.True(sh.EconNat > top * sh.NatMan * 1.01, $"前提が崩れた：器 {sh.EconNat:G6} が割合の項の頂 {top * sh.NatMan:G6} を超えない");
        // (1695) c205tk 1 か月目：兵のいる州ごとに 期待＝前＋率×(割合×母数−前)。席は平時の上限（MaxSoldierFraction）×母数 以下＝割合×母数より小さく、器は上の前提で割合×母数に当たらない。
        var before = Sizes(b1.W);
        double rate = b1.C.ConscriptionRatePerMonth.Value;
        var poolHalf = new double[before.Length];
        for (int i = 0; i < poolHalf.Length; i++)
            foreach (var p in b1.W.Regions[i].Pops)
                if (!p.IsSoldier && (p.ClassId == b1.C.SoldierRecruitClassA || p.ClassId == b1.C.SoldierRecruitClassB)) poolHalf[i] += 0.5 * p.Size;   // 1 か月に引ける上限（pool×0.5）
        Military.Step(b1.W, b1.C, atWar: true);
        var s0 = Sizes(b1.W);
        int matched = 0;
        for (int i = 0; i < s0.Length; i++)
        {
            if (double.IsNaN(before[i]) || !(sh.Man[i] > 0)) continue;
            double delta = rate * (top * sh.Man[i] - before[i]);
            if (!(delta > 0) || delta > poolHalf[i] * 0.99) continue;   // 引き出しの上限に当たる州は式の外
            matched++;
            double expect = before[i] + delta;
            Assert.True(System.Math.Abs(s0[i] / expect - 1) <= 1e-9, $"州 {b1.W.Regions[i].Name}：1 か月後の兵 {s0[i]:R} が 前＋率×(割合×母数−前)＝{expect:R} と違う");
        }
        Assert.True(matched >= 3, $"前提が崩れた：式で当てた州が {matched}（3 未満）");
        Military.Step(b1.W, b1.C, atWar: true);   // (1676) 2 か月＝法の倍率を消した後の割合 0.22 で席を超える（事前登録 m1676 [18]）
        var s1 = Sizes(b1.W);
        int overSeat = 0;
        for (int i = 0; i < s1.Length; i++)
        {
            if (!double.IsNaN(s1[i]) && s1[i] > b1.C.MaxSoldierFraction.Value * sh.Man[i] * 1.01) overSeat++;
        }
        Assert.True(overSeat > 0, "戦時の割合の項が席を超えて取っていない（戦時の道を通っていない）");
    }

    [Fact]
    public void T3_州の席も同じ口で器から決まり器を超える州から兵が動く()
    {
        var b = War(NationConfig.France(), NationConfig.Britain(), 0.2);
        SetSoldiers(b.W, _ => 0.01);
        var sh0 = Shares(b.W, b.C, Military.EnvelopeOf(b.W, b.C));
        int a = -1;
        for (int i = 0; i < sh0.Man.Length; i++) if (SoldierOf(b.W.Regions[i]) is not null && (a < 0 || sh0.Man[i] > sh0.Man[a])) a = i;
        Assert.True(a >= 0, "前提が崩れた：兵の POP のある州が無い");
        SetSoldiers(b.W, i => i == a ? 2.0 * sh0.Econ[i] : 0.5 * sh0.Econ[i]);
        var sh = Shares(b.W, b.C, Military.EnvelopeOf(b.W, b.C));
        var before = Sizes(b.W);
        Assert.True(before[a] > sh.Econ[a] * 1.2 && before[a] < WarFracLow * sh.Man[a] * 0.9,
            $"前提が崩れた：州 A の兵 {before[a]:G6} が新の席（器 {sh.Econ[a]:G6}）の上かつ旧の席（{WarFracLow * sh.Man[a]:G6}）の下に無い");
        int vacant = 0;
        for (int i = 0; i < before.Length; i++) if (i != a && !double.IsNaN(before[i]) && sh.Man[i] > 0 && before[i] < sh.Econ[i]) vacant++;
        Assert.True(vacant > 0, "前提が崩れた：空席の州が無い");
        Military.Step(b.W, b.C, atWar: true);
        var after = Sizes(b.W);
        Assert.True(after[a] < before[a] - 1e-9, $"州 A の兵が器の席を超えても動かない（{before[a]:G6}→{after[a]:G6}）＝州の席が旧の割合の項のまま");
    }

    [Theory]
    [InlineData(false, ConscriptionLaw.Universal)]
    [InlineData(true, ConscriptionLaw.Volunteer)]
    public void T4_平時と志願の法の戦時は兵が席を超えない(bool atWar, ConscriptionLaw law)
    {
        var b1 = War(NationConfig.France(), NationConfig.Britain(), 0.2);
        b1.W.ConscriptionLaw = law;
        if (!atWar) { b1.Sim.Diplomacy.Wars.Clear(); b1.W.Mobilized = false; }
        double e1 = Military.EstablishmentOf(b1.W, b1.C, out double m1);
        Assert.True(e1 > 0, "前提が崩れた：席が 0");
        SetSoldiers(b1.W, _ => 0.01);
        var sh = Shares(b1.W, b1.C, Military.EnvelopeOf(b1.W, b1.C));
        var before = Sizes(b1.W);
        Military.Step(b1.W, b1.C, atWar);
        var after = Sizes(b1.W);
        int checkedStates = 0;
        for (int i = 0; i < after.Length; i++)
        {
            if (double.IsNaN(before[i]) || !(sh.Man[i] > 0)) continue;
            checkedStates++;
            double seat = b1.C.MaxSoldierFraction.Value * sh.Man[i];
            Assert.True(after[i] <= System.Math.Max(before[i], seat) * (1 + 1e-9) + 1e-12, $"州 {b1.W.Regions[i].Name}：兵 {before[i]:G6}→{after[i]:G6} が平時の席 {seat:G6} を超えた（戦時の徴募の割合の項は志願・平時で働かない）");
        }
        Assert.True(checkedStates > 0, "前提が崩れた：調べた州が 0");
    }

    [Fact]
    public void T5_器は戦時の借入の段を含む()
    {
        var b = War(NationConfig.Japan(), NationConfig.Britain(), -1);
        b.C.MilitaryEnvelopeShare = new Share(b.C.MilitaryEnvelopeShare.Value * 0.5); b.C.BorrowFractionOfGdp = new Share(b.C.BorrowFractionOfGdp.Value * 0.5);   // (1676) 器（割合の項と借入の項の両方）を 0.5 倍＝1 人の費用を 2 倍にした時と同じ席の数（装備の単価は触らない）＝器が割合の項 0.22×母数の下にある盤面（事前登録 m1676 [18]・(1933)）
        b.W.Policy.MilitarySpendingTarget = 1.0;
        b.W.SetMilitarySpending(new Share(1.0), b.W.NavalSpendShare);
        Assert.True(Fiscal.BorrowGateOpen(b.W, b.C), "前提が崩れた：借入の門が閉じている");
        SetSoldiers(b.W, _ => 0.01);
        double with = Military.EnvelopeOf(b.W, b.C);
        double without = 1.0 * b.C.MilitaryEnvelopeShare.Value * System.Math.Max(0, b.W.SpendableRevenue());
        var sw = Shares(b.W, b.C, with); var sn = Shares(b.W, b.C, without);
        Assert.True(sw.EconNat > sn.EconNat * 1.05 && sw.EconNat < WarFracLow * sw.NatMan,
            $"前提が崩れた：器（借入あり {sw.EconNat:G6}・なし {sn.EconNat:G6}）が割合の項の下界 {WarFracLow * sw.NatMan:G6} の下で借入の段の差を持たない");
        double rate = b.C.ConscriptionRatePerMonth.Value;
        var before = Sizes(b.W);
        double gainWith = 0, gainMid = 0, sum0 = 0;
        for (int i = 0; i < before.Length; i++)
        {
            if (double.IsNaN(before[i]) || !(sw.Man[i] > 0)) continue;
            double tW = sw.Econ[i], tN = sn.Econ[i];   // 器＜割合の項（前提）＝目標 max(min(器, 0.04×母数), min(器, 割合の項)) は器そのもの
            gainWith += rate * System.Math.Max(0, tW - before[i]);
            gainMid += rate * System.Math.Max(0, 0.5 * (tW + tN) - before[i]);
            sum0 += before[i];
        }
        Military.Step(b.W, b.C, atWar: true);
        double sum1 = 0; foreach (var v in Sizes(b.W)) if (!double.IsNaN(v)) sum1 += v;
        double gain = sum1 - sum0;
        Assert.True(gain > gainMid, $"兵の増え {gain:G6} が借入なしの器と借入ありの器の中点までの増え {gainMid:G6} に届かない＝器が借入の段を読まない");
        Assert.True(gain <= gainWith * (1 + 1e-9) + 1e-12, $"兵の増え {gain:G6} が借入ありの器までの増え {gainWith:G6} を超えた＝器を超えて取った");
    }

    [Fact]
    public void I1_計器conscripttgtはエンジンの器と席と母数に一致し旧と新の目標を分けて持つ()
    {
        var b = War(NationConfig.France(), NationConfig.Britain(), 0.2);
        double seats = Military.EstablishmentOf(b.W, b.C, out double nat, null, out double econ);
        string? row = Instruments.ConscriptTgtRow(b.W, 7);
        Assert.NotNull(row);
        string[] hdr = Instruments.ConscriptTgtHeaderText.Split('\t');
        string[] f = row!.Split('\t');
        Assert.Equal(hdr.Length, f.Length);
        double Col(string name) => double.Parse(f[System.Array.IndexOf(hdr, name)], System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal(7.0, Col("quarter"));
        Assert.True(econ > 0 && seats > 0 && nat > 0, $"前提が崩れた：器 {econ}・席 {seats}・母数 {nat}");
        Assert.Equal(nat, Col("natManpowerK"), nat * 1e-8);
        Assert.Equal(seats, Col("seatsK"), seats * 1e-8);
        Assert.Equal(econ, Col("econLimitK"), econ * 1e-8);
        Assert.Equal(1.0, Col("atWarFlag")); Assert.Equal(1.0, Col("targetByEnvelopeFlag"));
        Assert.True(Col("oldWarTargetK") > Col("newWarTargetK") * 1.01, $"器が小さい盤面で旧の目標 {Col("oldWarTargetK")} が新の目標 {Col("newWarTargetK")} を超えない");
        Assert.Equal(System.Math.Max(seats, econ), Col("newWarTargetK"), econ * 1e-8);
    }
}
