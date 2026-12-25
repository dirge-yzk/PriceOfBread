// (1310) c136tc 突然変異の実の走り（使い捨ての木で回す・コミットは台本だけ）：実の試験の本体 PolicyPoliticsTests.TaxChainCheck に、試験の中の w.Coef の突然変異を渡して赤か緑かを書き出す。
using PriceOfBread.SimCore;
using Xunit;
namespace PriceOfBread.Tests;

static class C136M
{
    static readonly string Out = Environment.GetEnvironmentVariable("C136_OUT") ?? "D:/PoB_work/c136tc_work/out";
    static readonly object Lock = new();
    public static void Go(string tag, double? iew, Action<Coefficients> mut)
    {
        string res;
        try { PolicyPoliticsTests.TaxChainCheck(c => { if (iew is double x) c.InvestExtrapolationWeight = x; mut(c); }); res = "GREEN"; }
        catch (Xunit.Sdk.XunitException e) { res = "RED\t" + e.Message.Replace("\r", "").Replace("\n", " ").Substring(0, Math.Min(160, e.Message.Length)); }
        lock (Lock) { Directory.CreateDirectory(Out); File.AppendAllText($"{Out}/mutreal.tsv", $"{tag}\t{(iew is double d ? d.ToString() : "0.3")}\t{res}\n"); }
    }
}
public class C136M_M0a { [Fact] public void Go() => C136M.Go("M0", null, c => { }); }
public class C136M_M0b { [Fact] public void Go() => C136M.Go("M0", 0.0, c => { }); }
public class C136M_M1a { [Fact] public void Go() => C136M.Go("M1_WantWeight0", null, c => c.WantWeight = 0); }
public class C136M_M1b { [Fact] public void Go() => C136M.Go("M1_WantWeight0", 0.0, c => c.WantWeight = 0); }
public class C136M_M2a { [Fact] public void Go() => C136M.Go("M2_FamineGain0", null, c => c.FamineDriveGain = 0); }
public class C136M_M2b { [Fact] public void Go() => C136M.Go("M2_FamineGain0", 0.0, c => c.FamineDriveGain = 0); }
public class C136M_M3a { [Fact] public void Go() => C136M.Go("M3_LivingRefSpeed1", null, c => c.LivingRefSpeed = 1.0); }
public class C136M_M3b { [Fact] public void Go() => C136M.Go("M3_LivingRefSpeed1", 0.0, c => c.LivingRefSpeed = 1.0); }
public class C136M_M4a { [Fact] public void Go() => C136M.Go("M4_WantWeight_neg", null, c => c.WantWeight = -0.8); }
public class C136M_M4b { [Fact] public void Go() => C136M.Go("M4_WantWeight_neg", 0.0, c => c.WantWeight = -0.8); }

// (2151) c327tc 環 1・2・3 の突然変異の走り（係数の突然変異・使い捨ての木で回す）：実の試験の本体 TaxPaymentRing・TaxBudgetRing の結果を、試験の Assert と同じ門で読んで GREEN／RED を書き出す。
static class C327M
{
    public static void GoRing(string tag, Action<Coefficients> mut)
    {
        string res;
        try
        {
            var r1 = PolicyPoliticsTests.TaxPaymentRing(mut);
            bool g1 = PolicyPoliticsTests.Ring1Verdict(r1) is null;
            var r = PolicyPoliticsTests.TaxBudgetRing(mut);
            bool g2 = PolicyPoliticsTests.Ring2Verdict(r) is null;
            var r3 = PolicyPoliticsTests.TaxDiscontentRing(mut);
            bool g3 = PolicyPoliticsTests.Ring3Verdict(r3) is null;
            res = $"ring1={(g1 ? "GREEN" : "RED")} ring2={(g2 ? "GREEN" : "RED")} ring3={(g3 ? "GREEN" : "RED")}\tlayers={r1.Layers} drained={r1.Drained} paid={r1.PaidHeavy:F2}/{r1.PaidLight:F2} err={r1.WorstErr:E2} S={r.S} bound={r.BoundHeavy} met={r.MetLight:F3}/{r.MetHeavy:F3} layers3={r3.Layers} fill={r3.FillLight:F3}/{r3.FillLow:F3} disc/size={(r3.SizeS > 0 ? (r3.DiscLow - r3.DiscLight) / r3.SizeS : 0):E3}";
        }
        catch (Exception e) { res = "EXC\t" + e.GetType().Name + " " + e.Message.Replace("\r", "").Replace("\n", " ").Substring(0, Math.Min(160, e.Message.Length)); }
        var Out = Environment.GetEnvironmentVariable("C136_OUT") ?? "D:/PoB_work/c327tc_work/out";
        lock (typeof(C327M)) { Directory.CreateDirectory(Out); File.AppendAllText($"{Out}/mutrings.tsv", $"{tag}\t{res}\n"); }
    }
}
public class C327M_M0 { [Fact] public void Go() => C327M.GoRing("M0", c => { }); }
public class C327M_M1 { [Fact] public void Go() => C327M.GoRing("M1_WantWeight0", c => c.WantWeight = 0); }
public class C327M_M3 { [Fact] public void Go() => C327M.GoRing("M3_LivingRefSpeed1", c => c.LivingRefSpeed = 1.0); }
public class C327M_M4 { [Fact] public void Go() => C327M.GoRing("M4_WantWeight_neg", c => c.WantWeight = -0.8); }
public class C327M_PollTaxRate0 { [Fact] public void Go() => C327M.GoRing("PollTaxRate0", c => c.PollTaxRate = 0); }
