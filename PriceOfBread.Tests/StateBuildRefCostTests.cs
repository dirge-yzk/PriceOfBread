using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>計器 aib_s の始めた国営の工事の額 4 列（rebuildProfitRefCost・rebuildLossRefCost・newProfitRefCost・newLossRefCost）の番人。
/// 盤面は <see cref="StateBuildFundsTests.Board"/>（a＝1 棟不足・b＝半棟不足・c＝工事中）。期待は 1 棟の費用（参照の値段）×建てる棟の割合を、試験が手で割った数。計器の静的な切り替えを触るので Instruments の収集で直列に回す。</summary>
[Collection("Instruments")]
public class StateBuildRefCostTests
{
    private static double Cost(Producer p) => Catalog.FactorySpec(p.GoodId).Cost;
    private static void Result(Producer p, bool profit) { p.LastRevenue = profit ? 2 : 1; p.LastCost = profit ? 1 : 2; }

    private static void Rows(World w, double rebuildProfit, double rebuildLoss, double newProfit, double newLoss)
    {
        double[] want = [rebuildProfit, rebuildLoss, newProfit, newLoss], got = Instruments.AibStartedOf(w);
        for (int i = 0; i < 4; i++) Assert.True(Math.Abs(got[i] - want[i]) <= 1e-9 * want.Sum(), $"{i} 列目：{got[i]} は {want[i]} のはず");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void 始めた工事の額は前に届いた席までが建て直しで超えた分が新しい棟に載る(bool aProfit)
    {
        var (w, _, a, _, b, _, _) = StateBuildFundsTests.Board();
        w.SetTreasuryRaw(1e12); Result(a, aProfit); Result(b, !aProfit);
        double u = FactoryEquipment.UnitSeats(a, w.Coef, true);
        bool on0 = Instruments.On;
        try
        {
            Instruments.Configure(System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_refcost_" + Guid.NewGuid().ToString("N")), "*"); Instruments.SelectTables("aib_s");
            w.StepStateTargets();
            Assert.True(a.ConstructionLeft > 0 && b.ConstructionLeft > 0, "前提：2 件とも始まる");
            double na = Cost(a), rb = 0.5 * Cost(b);   // a は初めての 1 棟＝新しい棟・b は 1 棟に満たない傷みの補修＝建て直し
            Rows(w, aProfit ? 0 : rb, aProfit ? rb : 0, aProfit ? na : 0, aProfit ? 0 : na);
            // a が 1 棟まで建ち、半分まで傷んだ後に目標が 2 棟へ上がる：次の 1 棟分の工事は、前に届いた 1 棟までの半分が建て直し・残りの半分が新しい棟
            a.ConstructionLeft = 0; a.BuiltScale = 0.5 * u; a.Scale = Math.Max(a.Scale, a.BuiltScale); a.StateTarget = 2;
            w.StepStateTargets();
            Assert.True(a.ConstructionLeft > 0, "前提：次の工事が始まる");
            double h = 0.5 * na;
            Rows(w, aProfit ? h : rb, aProfit ? rb : h, aProfit ? na + h : 0, aProfit ? 0 : na + h);
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); Instruments.On = on0; }
    }
}
