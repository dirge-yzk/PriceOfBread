// (2151) c327tc ソースの写しの突然変異（使い捨ての木だけ・コミットは台本だけ）：mkmut.py が SimCore の 2 か所へ旗を足した木へ、この 1 本を写して回す。
//   旗 MutNoPay＝Fiscal.cs の税の Transfer を外す（払いが起きない・(524) の突然変異と同じ形）／旗 MutNoBudget＝EconomyStep.cs:730 の月初の予算 RemainingBudget を手元の貯蓄から外す（予算が縛らない）。
//   旗は税を入れた直後（afterTax）に点ける＝助走と集合 S の決め方は旗なしの軌道のまま。同じクラスの中で順に回す（旗は静的＝並列の別のクラスに混ざらないよう --filter でこの 1 クラスだけを回す）。
using PriceOfBread.SimCore;
using Xunit;
namespace PriceOfBread.Tests;

public class C327MutTree
{
    static void Rec(string tag, string res)
    {
        var Out = Environment.GetEnvironmentVariable("C136_OUT") ?? "D:/PoB_work/c327tc_work/out";
        Directory.CreateDirectory(Out); File.AppendAllText($"{Out}/muttree.tsv", $"{tag}\t{res}\n");
    }
    [Fact]
    public void Go()
    {
        try
        {
            string res1;
            try
            {
                var r1 = PolicyPoliticsTests.TaxPaymentRing(null, () => EconomyStep.MutNoPay = true);
                bool g1 = PolicyPoliticsTests.Ring1Verdict(r1) is null;
                res1 = $"ring1={(g1 ? "GREEN" : "RED")}\tpaid={r1.PaidHeavy:F2}/{r1.PaidLight:F2} err={r1.WorstErr:E2}";
            }
            catch (Exception e) { res1 = "EXC\t" + e.GetType().Name + " " + e.Message.Replace("\r", "").Replace("\n", " ").Substring(0, Math.Min(160, e.Message.Length)); }
            Rec("MutNoPay", res1);
            // 世界の盤の dSav が払いの突然変異でも負のままか（(524) の注の確認＝記録）
            string res1b; EconomyStep.MutNoPay = true;   // 世界の盤は税を入れる口が無いので旗を最初から点ける（記録だけ）
            try { PolicyPoliticsTests.TaxChainCheck(null, null); res1b = "GREEN"; } catch (Xunit.Sdk.XunitException e) { res1b = "RED\t" + e.Message.Replace("\r", "").Replace("\n", " ").Substring(0, Math.Min(200, e.Message.Length)); }
            Rec("MutNoPay_world", res1b);
        }
        finally { EconomyStep.MutNoPay = false; }
        try
        {
            string res2;
            try
            {
                var r = PolicyPoliticsTests.TaxBudgetRing(null, () => EconomyStep.MutNoBudget = true);
                bool g2 = PolicyPoliticsTests.Ring2Verdict(r) is null;
                res2 = $"ring2={(g2 ? "GREEN" : "RED")}\tS={r.S} bound={r.BoundHeavy} met={r.MetLight:F3}/{r.MetHeavy:F3}";
            }
            catch (Exception e) { res2 = "EXC\t" + e.GetType().Name + " " + e.Message.Replace("\r", "").Replace("\n", " ").Substring(0, Math.Min(160, e.Message.Length)); }
            Rec("MutNoBudget", res2);
        }
        finally { EconomyStep.MutNoBudget = false; }
    }
}
