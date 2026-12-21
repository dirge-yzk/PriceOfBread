// (2154) c328tg ソースの写しの突然変異（使い捨ての木だけ・コミットは台本だけ）：mkmut.py が旗を足した木へ写して回す（旗は静的＝--filter でこの 1 クラスだけを回す）。
//   MutNoPay→世界の盤 TaxChainCheck（前提の行）と環 1／MutNoTithe→環 1（査定の側）／MutNoBuyCap→環 2（買いの上限だけを外す・記帳は残す）／MutNoBudget→環 2（RemainingBudget を直に書く＝同語反復の写し・回帰）。
using PriceOfBread.SimCore;
using Xunit;
namespace PriceOfBread.Tests;

public class C328MutTree
{
    static void Rec(string tag, string res)
    {
        var Out = Environment.GetEnvironmentVariable("C136_OUT") ?? "D:/PoB_work/c328tg_work/out";
        Directory.CreateDirectory(Out); File.AppendAllText($"{Out}/c328tree.tsv", $"{tag}\t{res}\n");
    }
    static string Short(Exception e) => e.GetType().Name + " " + e.Message.Replace("\r", "").Replace("\n", " ").Substring(0, Math.Min(200, e.Message.Length));
    static string Ring1(Action? on = null) { try { var r = PolicyPoliticsTests.TaxPaymentRing(null, on); var v = PolicyPoliticsTests.Ring1Verdict(r); return (v is null ? "ring1=GREEN" : "ring1=RED\t" + v) + $"\tpaid={r.PaidHeavy:F2}/{r.PaidLight:F2} err={r.WorstErr:E2}"; } catch (Exception e) { return "EXC\t" + Short(e); } }
    static string Ring2(Action? on = null) { try { var r = PolicyPoliticsTests.TaxBudgetRing(null, on); var v = PolicyPoliticsTests.Ring2Verdict(r); return (v is null ? "ring2=GREEN" : "ring2=RED\t" + v) + $"\tS={r.S} bound={r.BoundHeavy} met={r.MetLight:F4}/{r.MetHeavy:F4}"; } catch (Exception e) { return "EXC\t" + Short(e); } }
    static string Follow(Action? on = null) { try { var r = PolicyPoliticsTests.TaxBudgetFollow(on); var v = PolicyPoliticsTests.BudgetFollowVerdict(r); return (v is null ? "follow=GREEN" : "follow=RED\t" + v) + $"\tS={r.S} budget={r.BudgetFull:F2}/{r.BudgetHalf:F2} paid={r.PaidFull:F2}/{r.PaidHalf:F2} met={r.MetFull:F3}/{r.MetHalf:F3}"; } catch (Exception e) { return "EXC\t" + Short(e); } }
    static string World() { try { PolicyPoliticsTests.TaxChainCheck(null, null); return "world=GREEN"; } catch (Xunit.Sdk.XunitException e) { return "world=RED\t" + Short(e); } }
    [Fact]
    public void Go()
    {
        Rec("None_follow", Follow());
        Rec("None", Ring1()); Rec("None_ring2", Ring2()); Rec("None_world", World());
        try { Rec("MutNoPay", Ring1(() => EconomyStep.MutNoPay = true)); EconomyStep.MutNoPay = true; Rec("MutNoPay_world", World()); } finally { EconomyStep.MutNoPay = false; }
        try { Rec("MutNoTithe", Ring1(() => EconomyStep.MutNoTithe = true)); } finally { EconomyStep.MutNoTithe = false; }
        try { Rec("MutNoBuyCap", Ring2(() => EconomyStep.MutNoBuyCap = true)); EconomyStep.MutNoBuyCap = false; Rec("MutNoBuyCap_follow", Follow(() => EconomyStep.MutNoBuyCap = true)); } finally { EconomyStep.MutNoBuyCap = false; }
        try { Rec("MutNoBudget", Ring2(() => EconomyStep.MutNoBudget = true)); EconomyStep.MutNoBudget = false; Rec("MutNoBudget_follow", Follow(() => EconomyStep.MutNoBudget = true)); } finally { EconomyStep.MutNoBudget = false; }
    }
}
