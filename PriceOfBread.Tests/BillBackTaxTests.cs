using System;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(2401) 借りの返しの式（Pop.BillBack）：翌月の食と〈返した後の稼ぎに掛かる税〉の両方が残る、一番大きい額。手の数は設計の紙の盤（root1221_taxtiming.md V-6 の試験 8）。</summary>
public class BillBackTaxTests
{
    /// <summary>手持ち・食 45・借り・稼ぎ・稼ぎに掛かる率・人頭税など稼ぎによらない税 → 返す額。返した後に残る手持ちは、食と、返した後の稼ぎの税を払ってもちょうど足りる（借りで頭打ちの行と返さない行を除く）。
    /// ⚠突然変異：残す額から税を外す→ア〜ウ・キが 105／返す前の稼ぎで税を数える→ア 90／b−K が 0 以下の時の 0 を外す→キが手持ちより多く返す。</summary>
    [Theory]
    [InlineData("ア", 150, 500, 150, 0.10, 0, 100, true)]
    [InlineData("イ", 150, 500, 150, 0.10, 9, 90, true)]
    [InlineData("ウ", 150, 500, 40, 0.10, 5, 100, true)]
    [InlineData("エ", 150, 60, 150, 0.10, 0, 60, false)]
    [InlineData("オ", 40, 500, 150, 0.10, 0, 0, false)]
    [InlineData("キ", 150, 500, 150, 1.15, 0, 0, false)]
    public void 返す額は翌月の食と返した後の稼ぎの税を残す(string name, double sav, double debt, double earned, double rate, double head, double back, bool exact)
    {
        var p = new Pop { Size = 10, Savings = new MoneyStock(sav), Debt = new MoneyStock(debt), EarnedPerMonth = new MoneyPerMonth(earned) };
        double got = p.BillBack(45, new Fiscal.TaxAhead(head, rate * earned));
        Assert.True(Math.Abs(got - back) <= 1e-9, $"{name}：手の数 {back}・実際 {got}");
        double left = sav - got - head - rate * Math.Max(0, earned - got);
        if (exact) Assert.True(Math.Abs(left - 45) <= 1e-9, $"{name}：税の後に残る {left}（食 45）");
    }

    /// <summary>4 つの税と十分の一税を同時に立て、州の支配の配り 0.5／0.4・領主の居る州で、層ごとの〈次の税〉を手で組む。
    /// 届き＝0.5×(0.7＋0.3×f)＋0.4×0.7・取り分＝(0.4＋0.5×(1−f))×0.3（f＝行政の足り）。普通の層は届き＋取り分・領主の層は届きだけが掛かる。固定の分＝(人頭税＋土地税)×その和、稼ぎの分＝(所得税＋累進税)×その和＋十分の一税。
    /// 期待は手の数と、同じ盤の TaxBook.Of の請求（固定の分＋稼ぎの分）の両方。
    /// ⚠突然変異：固定の分を 0 に／和から取り分を落とす／十分の一税を落とす／累進税を落とす／人頭税を稼ぎの分へ入れる（和は同じ）→赤。</summary>
    [Theory]
    [InlineData(0.0, 0.63, 0.27)]
    [InlineData(0.5, 0.705, 0.195)]
    [InlineData(1.0, 0.78, 0.12)]
    public void 次の税は4つの税と十分の一税と領主の取り分を手の数で組む(double fill, double mul, double cut)
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent()); sim.Run(1);
        var w = sim.World; var c = w.Coef;
        c.TaxConsentWeight = 0; w.Polity = Polity.Republic;
        w.TaxRate = new Share(0.10); w.ProgressiveTax = 0.20; w.PollTax = 0.5; w.LandTax = 0.30;
        double tithe = c.TitheRate.Value * Privileges.TitheDegree(w, c); Assert.True(tithe > 0 && Fiscal.TitheNow(w, c).Rate == tithe, $"前提が崩れた：十分の一税の率 {tithe}");
        double pollHead = c.PollTaxRate * w.CostPriceLevel; Assert.True(pollHead > 0);
        Region? reg = null; Pop? lord = null, mass = null, elite = null;
        foreach (var r in w.Regions)
        {
            var l = r.Pops.FirstOrDefault(p => p.ClassId == PopClass.Noble && !p.IsSoldier && p.Size > 1e-9); if (l is null) continue;
            var o = r.Pops.Where(p => p != l && p.ClassId != PopClass.Noble && !p.IsSoldier && !p.IsCriminal && p.Size > 1e-9).Take(2).ToArray(); if (o.Length < 2) continue;
            reg = r; lord = l; mass = o[0]; elite = o[1]; break;
        }
        Assert.True(reg is not null, "前提が崩れた：領主と 2 つの層の居る州が無い");
        reg!.Rule = [0.5, 0.4, 0.0, 0.0]; reg.AdminFill = fill;
        lord!.Closed = true; lord.IsModernElite = false; mass!.Closed = false; mass.IsModernElite = false; elite!.Closed = false; elite.IsModernElite = true;
        lord.EarnedPerMonth = new MoneyPerMonth(300); mass.EarnedPerMonth = new MoneyPerMonth(40); elite.EarnedPerMonth = new MoneyPerMonth(120);
        lord.LandRentPerMonth = new MoneyPerMonth(200); lord.LandTaxBasisAdjPerMonth = new MoneyPerMonth(-20);
        mass.LandRentPerMonth = new MoneyPerMonth(15); mass.LandTaxBasisAdjPerMonth = new MoneyPerMonth(5);
        elite.LandRentPerMonth = new MoneyPerMonth(60); elite.LandTaxBasisAdjPerMonth = new MoneyPerMonth(0);
        var keep = Fiscal.BillKeep.Of(w, reg, tithe);
        Assert.True(Math.Abs(keep.Mul - mul) <= 1e-12 && Math.Abs(keep.CutFrac - cut) <= 1e-12, $"配り：届き {keep.Mul:R}（手 {mul}）・取り分 {keep.CutFrac:R}（手 {cut}）");
        Assert.Same(lord, keep.Lord);
        var book = Fiscal.TaxBook.Of(w, c); int seenInc = 0, seenProg = 0, seenPoll = 0, seenLand = 0, seenTithe = 0, seenCut = 0;
        foreach (var p in new[] { lord, mass, elite })
        {
            double share = mul + (p == lord ? 0 : cut), e = p.EarnedPerMonth.Value;
            double inc = 0.10 * e, prog = (p.IsModernElite || p.Closed) ? 0.20 * e : 0, poll = p.IsCommoner ? 0.5 * pollHead * p.Size : 0, land = 0.30 * (p.LandRentPerMonth.Value + p.LandTaxBasisAdjPerMonth.Value);
            double th = !p.Closed && !p.IsModernElite ? tithe * e : 0;
            double wantFixed = (poll + land) * share, wantEarned = (inc + prog) * share + th;
            var got = keep.Tax(w, reg, reg.Pops.IndexOf(p));
            Assert.True(Math.Abs(got.Fixed - wantFixed) <= 1e-9 * (1 + wantFixed) && Math.Abs(got.OnEarned - wantEarned) <= 1e-9 * (1 + wantEarned), $"{p.ClassId}：固定 {got.Fixed:R}（手 {wantFixed:R}）・稼ぎ {got.OnEarned:R}（手 {wantEarned:R}）");
            double claim = book.Claims[book.Scan.Pops.IndexOf(p)].Claims;
            Assert.True(Math.Abs(claim - (wantFixed + wantEarned)) <= 1e-9 * (1 + claim), $"{p.ClassId}：請求の表 {claim:R}（手の和 {wantFixed + wantEarned:R}）");
            Assert.True(Math.Abs(got.Fixed + got.OnEarned - claim) <= 1e-9 * (1 + claim), $"{p.ClassId}：次の税 {got.Fixed + got.OnEarned:R} が請求の表 {claim:R} と違う");
            if (inc > 0) seenInc++; if (prog > 0) seenProg++; if (poll > 0) seenPoll++; if (land > 0) seenLand++; if (th > 0) seenTithe++; if (p != lord && cut > 0) seenCut++;
        }
        Assert.True(seenInc > 0 && seenProg > 0 && seenPoll > 0 && seenLand > 0 && seenTithe > 0 && seenCut > 0, $"前提が崩れた：税ごとに 0 でない層（所得 {seenInc}・累進 {seenProg}・人頭 {seenPoll}・土地 {seenLand}・十分の一 {seenTithe}・取り分 {seenCut}）");
        Assert.True(seenProg >= 2 && seenCut >= 2, "前提が崩れた：層が足りない");
    }

    /// <summary>領主の居ない州（取り分 0・届きだけ）・財政の閉じた国・犯罪者の層：領主の居ない州は届き .705 だけが掛かり、閉じた国と犯罪者の層は次の税 0。
    /// ⚠突然変異：FiscalEnabled の門を外す／犯罪者の門を外す→赤。</summary>
    [Fact]
    public void 次の税は領主の居ない州では届きだけで閉じた国と犯罪者の層は0()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent()); sim.Run(1);
        var w = sim.World; var c = w.Coef;
        c.TaxConsentWeight = 0; w.Polity = Polity.Republic; w.TaxRate = new Share(0.10); w.ProgressiveTax = 0; w.PollTax = 0; w.LandTax = 0;
        var reg = w.Regions.First(r => r.Pops.Count(p => !p.IsSoldier && !p.IsCriminal && p.Size > 1e-9) >= 2);
        foreach (var p in reg.Pops) if (p.ClassId == PopClass.Noble) p.Size = 0;
        reg.Rule = [0.5, 0.4, 0.0, 0.0]; reg.AdminFill = 0.5;
        var m = reg.Pops.First(p => !p.IsSoldier && !p.IsCriminal && p.Size > 1e-9); m.Closed = false; m.IsModernElite = false; m.EarnedPerMonth = new MoneyPerMonth(100);
        int mi = reg.Pops.IndexOf(m);
        var keep = Fiscal.BillKeep.Of(w, reg, 0);
        Assert.Null(keep.Lord); Assert.Equal(0.0, keep.CutFrac);
        var got = keep.Tax(w, reg, mi);
        Assert.True(Math.Abs(got.OnEarned - 0.10 * 100 * 0.705) <= 1e-9 && got.Fixed == 0, $"領主なし：稼ぎ {got.OnEarned:R}（手 7.05）・固定 {got.Fixed:R}");
        var crim = reg.Pops.First(p => p != m && !p.IsSoldier); int ci = reg.Pops.IndexOf(crim); int was = crim.ClassId;
        crim.ClassId = PopClass.Criminal; crim.EarnedPerMonth = new MoneyPerMonth(100);
        Assert.Equal(default, keep.Tax(w, reg, ci)); crim.ClassId = was;
        w.FiscalEnabled = false; Assert.Equal(default, keep.Tax(w, reg, mi));
    }

    /// <summary>課税への同意の重みを既定の 0.35 のまま置いた盤（(2411) 0 の 506 の残り）：同意＝1−0.35×(1−声)・声＝選挙権の声×算入率。所得税と累進税にだけ掛かり、人頭税・土地税・十分の一税には掛からない。
    /// 選挙権は None：領主の層（閉じている・女を 0 に置いた）は声 1・普通の層（門 0）は声 0＝同意 .65・近代エリート（門 .3・女を 0 に置いた・算入率 .5）は声 .15＝同意 .7025。
    /// 期待は手の数（支配の配り mul .705・取り分 .195）で、BillKeep.Tax と TaxBook の請求の両方と比べる。
    /// ⚠突然変異：同意を 1 に固定／声から算入率を落とす／人頭税にも同意を掛ける→赤。</summary>
    [Fact]
    public void 課税への同意は既定の重みで所得税と累進税にだけ声に応じて掛かる()
    {
        var sim = new Simulation(NationConfig.France().ToScenario(17), new NullAgent()); sim.Run(1);
        var w = sim.World; var c = w.Coef;
        Assert.Equal(0.35, c.TaxConsentWeight);
        w.Polity = Polity.Republic; w.Suffrage = Suffrage.None;
        w.TaxRate = new Share(0.10); w.ProgressiveTax = 0.20; w.PollTax = 0.5; w.LandTax = 0.30;
        double tithe = c.TitheRate.Value * Privileges.TitheDegree(w, c); Assert.True(tithe > 0, $"前提が崩れた：十分の一税の率 {tithe}");
        double pollHead = c.PollTaxRate * w.CostPriceLevel; Assert.True(pollHead > 0);
        Assert.Equal(MigrantNativeSuffrageLaw.None, w.MigrantNativeSuffrage);
        Region? reg = null; Pop? lord = null, mass = null, elite = null;
        foreach (var r in w.Regions)
        {
            if (r.Tier == RegionTier.Colonial) continue;
            var l = r.Pops.FirstOrDefault(p => p.ClassId == PopClass.Noble && !p.IsSoldier && p.Size > 1e-9); if (l is null) continue;
            var o = r.Pops.Where(p => p != l && p.ClassId != PopClass.Noble && !p.IsSoldier && !p.IsCriminal && p.Size > 1e-9).Take(2).ToArray(); if (o.Length < 2) continue;
            reg = r; lord = l; mass = o[0]; elite = o[1]; break;
        }
        Assert.True(reg is not null, "前提が崩れた：領主と 2 つの層の居る州が無い");
        reg!.Rule = [0.5, 0.4, 0.0, 0.0]; reg.AdminFill = 0.5;
        lord!.Closed = true; lord.IsModernElite = false; mass!.Closed = false; mass.IsModernElite = false; elite!.Closed = false; elite.IsModernElite = true;
        foreach (var p in new[] { lord, elite }) for (int b = 0; 2 * b + 1 < p.Ages.Length; b++) { p.Ages[2 * b] = 1; p.Ages[2 * b + 1] = 0; }   // 21 歳以上に女が 0＝声の女の分が 1
        lord.CoreEthnicShare = new Share(1.0); mass.CoreEthnicShare = new Share(1.0); elite.CoreEthnicShare = new Share(0.5);
        lord.EarnedPerMonth = new MoneyPerMonth(300); mass.EarnedPerMonth = new MoneyPerMonth(40); elite.EarnedPerMonth = new MoneyPerMonth(120);
        lord.LandRentPerMonth = new MoneyPerMonth(200); lord.LandTaxBasisAdjPerMonth = new MoneyPerMonth(-20);
        mass.LandRentPerMonth = new MoneyPerMonth(15); mass.LandTaxBasisAdjPerMonth = new MoneyPerMonth(5);
        elite.LandRentPerMonth = new MoneyPerMonth(60); elite.LandTaxBasisAdjPerMonth = new MoneyPerMonth(0);
        double mul = 0.705, cut = 0.195;
        var keep = Fiscal.BillKeep.Of(w, reg, tithe);
        Assert.True(Math.Abs(keep.Mul - mul) <= 1e-12 && Math.Abs(keep.CutFrac - cut) <= 1e-12, $"配り：届き {keep.Mul:R}（手 {mul}）・取り分 {keep.CutFrac:R}（手 {cut}）");
        var book = Fiscal.TaxBook.Of(w, c);
        double sub = c.ModernEliteSubCensusVoice;
        var voice = new System.Collections.Generic.Dictionary<Pop, double> { [lord] = 1.0, [mass] = 0.0, [elite] = sub * 0.5 };
        int seenLow = 0;
        foreach (var p in new[] { lord, mass, elite })
        {
            double consent = 1.0 - 0.35 * (1.0 - voice[p]); if (consent < 1.0) seenLow++;
            double share = mul + (p == lord ? 0 : cut), e = p.EarnedPerMonth.Value;
            double inc = 0.10 * e * consent, prog = (p.IsModernElite || p.Closed) ? 0.20 * e * consent : 0, poll = p.IsCommoner ? 0.5 * pollHead * p.Size : 0, land = 0.30 * (p.LandRentPerMonth.Value + p.LandTaxBasisAdjPerMonth.Value);
            double th = !p.Closed && !p.IsModernElite ? tithe * e : 0;
            double wantFixed = (poll + land) * share, wantEarned = (inc + prog) * share + th;
            var got = keep.Tax(w, reg, reg.Pops.IndexOf(p));
            Assert.True(Math.Abs(got.Fixed - wantFixed) <= 1e-9 * (1 + wantFixed) && Math.Abs(got.OnEarned - wantEarned) <= 1e-9 * (1 + wantEarned), $"{p.ClassId}（同意 {consent}）：固定 {got.Fixed:R}（手 {wantFixed:R}）・稼ぎ {got.OnEarned:R}（手 {wantEarned:R}）");
            double claim = book.Claims[book.Scan.Pops.IndexOf(p)].Claims;
            Assert.True(Math.Abs(claim - (wantFixed + wantEarned)) <= 1e-9 * (1 + claim), $"{p.ClassId}：請求の表 {claim:R}（手の和 {wantFixed + wantEarned:R}）");
        }
        Assert.True(seenLow == 2 && mass.IsCommoner, $"前提が崩れた：同意が 1 未満の層 {seenLow}（手の数では 2 つ）");
    }
}
