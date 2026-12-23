using PriceOfBread.SimCore;
using Xunit;
using Demand = PriceOfBread.SimCore.FactionSnapshot.Demand;

namespace PriceOfBread.Tests;

/// <summary>(2238) c346ag 総選挙の公示の議題：同じ族の思想（自由と共和など）が同じ要求を掲げない。盤は手で置き、期待は手の数。
/// 突然変異は measurements/m2238_20261224_mutants.txt。</summary>
public class ElectionAgendaTests
{
    private const int Trad = (int)Ideology.Traditionalism, Lib = (int)Ideology.Liberalism, Rep = (int)Ideology.Republicanism, Soc = (int)Ideology.Socialism;
    private const int Con = 0, Fre = 1;   // 族：保守・自由

    private static List<Demand> Liberal() =>
        [new(PolicyAxis.MonetaryStandard, false, 0.9), new(PolicyAxis.ChildLabor, true, 0.6), new(PolicyAxis.Nationalization, false, 0.3)];
    private static List<Demand> Conservative(bool moneyUp = false) =>
        [new(PolicyAxis.MonetaryStandard, moneyUp, 0.8), new(PolicyAxis.LandTax, false, 0.5), new(PolicyAxis.Tariff, true, 0.4)];

    [Fact]
    public void A1_自由と共和と伝統は通貨の下げと児童労働の解禁と土地税の下げを掲げる()
    {
        List<Demand>?[] board = [Conservative(), Liberal(), null];
        Assert.Equal([0, 1, 1], Parliament.PickAgenda(board, [Fre, Fre, Con]));
        var ev = Parliament.ComposeAgenda([Lib, Rep, Trad], board);
        Assert.Equal([Lib, Rep, Trad], ev.AgendaIdeologies);
        Assert.Equal([PolicyAxis.MonetaryStandard, PolicyAxis.ChildLabor, PolicyAxis.LandTax], ev.AgendaAxes);
        Assert.Equal([false, true, false], ev.AgendaIncrease);
        Assert.Equal(3, ev.AgendaLabels.Distinct().Count());
        Assert.StartsWith(FactionSnapshot.IdeologyJa(Ideology.Republicanism) + "：", ev.AgendaLabels[1]);
        Assert.EndsWith(FactionSnapshot.DemandJa(PolicyAxis.ChildLabor, true), ev.AgendaLabels[1]);
    }

    [Fact]
    public void A2_同じ族が3つなら1番目と2番目と3番目()
        => Assert.Equal([0, 1, 2], Parliament.PickAgenda([Conservative(), Liberal(), null], [Fre, Fre, Fre]));

    [Fact]
    public void A3_同じ軸でも向きが逆なら残る()
        => Assert.Equal([0, 1, 0], Parliament.PickAgenda([Conservative(moneyUp: true), Liberal(), null], [Fre, Fre, Con]));

    [Fact]
    public void A4_要求が足りない族は1番目へ戻る()
    {
        List<Demand>[] one = [[], [new(PolicyAxis.Tariff, true, 0.5)], []];
        Assert.Equal([0, 0], Parliament.PickAgenda(one, [Fre, Fre]));
        List<Demand>[] two = [[], [new(PolicyAxis.Tariff, true, 0.5), new(PolicyAxis.LandTax, false, 0.4)], []];
        Assert.Equal([0, 1, 0], Parliament.PickAgenda(two, [Fre, Fre, Fre]));
    }

    [Fact]
    public void A5_要求が無い族は思想の名だけを掲げ隣の思想は自分の1番目を取る()
    {
        List<Demand>?[] board = [Conservative(), Liberal(), []];
        Assert.Equal([-1, 0], Parliament.PickAgenda(board, [2, Fre]));
        var ev = Parliament.ComposeAgenda([Soc, Lib], board);
        Assert.Equal([default(PolicyAxis), PolicyAxis.MonetaryStandard], ev.AgendaAxes);
        Assert.Equal([true, false], ev.AgendaIncrease);
        Assert.Equal(FactionSnapshot.IdeologyJa(Ideology.Socialism), ev.AgendaLabels[0]);
        Assert.Empty(Parliament.PickAgenda(board, []));
    }
}
