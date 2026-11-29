using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1465) c158et 旗 EducationTargetByRoom の機構の番人（事前登録 measurements/m1465_20261130_prereg_et.txt）。
/// AI の教育法の目標は構えに依らず〈国庫−FiscalBufferOf ＞ FiscalStressBufferMonths×就学の不足を国が買う月額〉なら義務教育・他は公教育。
/// 盤面は試験の中で置き、本番の UtilityAgent.Apply（と T3 は Government.Step）を通る。旗は試験が明示する。
/// 境目の G は試験が POP から自分で数える（教育の need＝EduPerChild×学齢の割合×人数・未就学＝1−EducationFill・州の教育の値段）。
/// 突然変異（measurements/m1465_20261130/mut_*.txt）：M1 比の向き・M2 国庫の項・M3 構えの条件・M4 法の門・M5 月数・M6 バッファ・M0 旗を読まない。</summary>
public class EducationTargetByRoomTests
{
    private const int Industrialize = 1, Militarize = 4, Modernize = 0;

    /// <summary>政治の隔離弁を切った日本 1853（教育法の段を政治の支持が塞がない盤面＝StanceEduHoldsLawTests と同じ置き方）。</summary>
    private static World Board(EducationLaw current, double flag = 1.0)
    {
        var w = new Simulation(NationConfig.Japan().ToScenario(53), new NullAgent()).World;
        foreach (var pp in w.AllPops()) if (!pp.Closed) pp.Militancy = 0;
        w.PoliticalLockEnabled = false;
        w.EducationLaw = current;
        w.Policy.EducationLaw = current;
        w.Coef.EducationTargetByRoom = flag;
        return w;
    }

    /// <summary>試験の側で数える就学の不足の月額（エンジンの関数を呼ばない）。</summary>
    private static double GapOf(World w)
    {
        double g = 0;
        foreach (var r in w.Regions)
        {
            double price = r.Markets[Catalog.EducationId].Price;
            foreach (var pp in r.Pops)
            {
                if (pp.IsSoldier || pp.Size <= 0) continue;
                double need = w.Coef.EduPerChild * pp.AgeShareSpan(AgeSpan.School5To15) * pp.Size;
                g += need * (1.0 - pp.EducationFill) * price;
            }
            g += r.StateSpent[(int)TreasuryCat.Education];   // EducationFill は国の買いの後＝国が買った額を戻すと家計の不足（法の段に依らない）
        }
        return g;
    }

    /// <summary>国が先月に不足の全てを買い与えた盤面：未就学 0・各州の国の教育の買い＝need×値段×share。</summary>
    private static void SetStateBought(World w, double share)
    {
        foreach (var r in w.Regions)
        {
            double price = r.Markets[Catalog.EducationId].Price, need = 0;
            foreach (var pp in r.Pops)
            {
                if (pp.IsSoldier || pp.Size <= 0) continue;
                need += w.Coef.EduPerChild * pp.AgeShareSpan(AgeSpan.School5To15) * pp.Size;
                pp.EducationFill = 1.0;
            }
            r.StateSpent[(int)TreasuryCat.Education] = need * share * price;
        }
    }

    private static void SetFill(World w, double fill) { foreach (var pp in w.AllPops()) pp.EducationFill = fill; }

    private static EducationLaw Target(World w, int stance, double treasury)
    {
        w.SetTreasuryRaw(treasury);
        UtilityAgent.Apply(w, (UtilityAgent.Stance)stance);
        return w.Policy.EducationLaw;
    }

    // T1 構えが Industrialize・Militarize でも、余裕が不足の額を超える盤面で目標は義務教育（旗 0 は公教育）。
    [Theory]
    [InlineData(Industrialize)]
    [InlineData(Militarize)]
    public void T1_構えに依らず余裕があれば義務教育を目標にする(int stance)
    {
        var w = Board(EducationLaw.Public);
        Assert.Equal(EducationLaw.Compulsory, Target(w, stance, 1e15));
    }

    // T2 国庫がバッファちょうど（R＝0）・不足が正の盤面では公教育。
    [Theory]
    [InlineData(Modernize)]
    [InlineData(Industrialize)]
    public void T2_余裕が不足の額に届かなければ公教育(int stance)
    {
        var w = Board(EducationLaw.Public);
        SetFill(w, 0.0);
        Assert.True(GapOf(w) > 0, "テスト前提が崩れた：就学の不足が 0");
        Assert.Equal(EducationLaw.Public, Target(w, stance, UtilityAgent.FiscalBufferOf(w)));
    }

    // T3 法の門が閉じる盤面では、目標は義務教育でも Government.Step の後の段は公教育のまま。
    [Fact]
    public void T3_法の門が閉じれば段は公教育のまま()
    {
        var w = Board(EducationLaw.Public);
        w.PoliticalLockEnabled = true;
        w.WarmupFrozen = false;
        w.Coef.MandateOverStockLegitPower = 0;   // 正統性の道を閉じる
        w.MandateSpent = 1e12;                    // 政治資本を使い切る
        Assert.False(Government.GateInfo(w, PolicyAxis.EducationLaw, increasing: true, (int)EducationLaw.Compulsory).Ok,
            "テスト前提が崩れた：義務教育への 1 段が門を通る盤面");
        w.SetTreasuryRaw(1e15);
        UtilityAgent.Apply(w, (UtilityAgent.Stance)Industrialize);
        Assert.Equal(EducationLaw.Compulsory, w.Policy.EducationLaw);   // 障り（前提・不可逆）でない閉じ＝目標は次の段のまま残る
        Government.Step(w, w.Coef);
        Assert.Equal(EducationLaw.Public, w.EducationLaw);
    }

    // T4 義務教育の国：余裕がある間は義務教育・国庫が尽きると目標は公教育へ戻る（旗 0 の産業の構えは義務教育のまま）。
    [Fact]
    public void T4_余裕が消えると目標は公教育へ戻る()
    {
        var w = Board(EducationLaw.Compulsory);
        Assert.Equal(EducationLaw.Compulsory, Target(w, Industrialize, 1e15));
        Assert.Equal(EducationLaw.Public, Target(w, Industrialize, 0));
    }

    // T5 境目：国庫＝バッファ＋月数×G×(1±1%)。G は試験が数える（未就学 0.75 の盤面）。
    [Fact]
    public void T5_境目は国庫がバッファと月数分の不足の額の和を超えるか()
    {
        var w = Board(EducationLaw.Public);
        SetFill(w, 0.25);
        double g = GapOf(w);
        Assert.True(g > 0, "テスト前提が崩れた：就学の不足が 0");
        w.LastAdminClaimPerMonth = new MoneyPerMonth(g);   // 開幕の盤面は月の請求が 0＝バッファが床の 1 に張り付く→行政の請求を置いてバッファを G と同じ桁にする
        double buffer = UtilityAgent.FiscalBufferOf(w);
        double months = w.Coef.FiscalStressBufferMonths;
        Assert.True(buffer > 1.0 && months * g > 0.05 * buffer && buffer > 0.02 * months * g,$"テスト前提が崩れた：境目がバッファに埋もれる（バッファ {buffer}・月数×G {months * g}）");
        Assert.Equal(EducationLaw.Compulsory, Target(w, Industrialize, buffer + months * g * 1.01));
        Assert.Equal(EducationLaw.Public, Target(w, Industrialize, buffer + months * g * 0.99));
        Assert.Equal(EducationLaw.Public, Target(w, Industrialize, months * g * 1.01));   // バッファを引かないと義務教育になる額
        Assert.Equal(EducationLaw.Public, Target(w, Industrialize, buffer + g * 1.01));     // 月数を掛けないと義務教育になる額
    }

    // T6 続ける側の境目：義務教育の国・国が不足の全てを買って未就学 0（買いの後の値）・国庫はバッファとバッファ＋月数×不足の間。
    // 国の買いの後の EducationFill だけを読むと不足 0 に見えて義務教育のまま残る（入る時と続ける時で段差＝片方向の錠）。
    [Fact]
    public void T6_義務教育を続ける判定も国が買っている分を不足に数える()
    {
        var w = Board(EducationLaw.Compulsory);
        SetStateBought(w, 0.75);
        double g = GapOf(w);
        double bought = 0;
        foreach (var r in w.Regions) bought += r.StateSpent[(int)TreasuryCat.Education];
        Assert.True(g > 0 && bought == g, $"テスト前提が崩れた：未就学が残るか国の買いが 0（G {g}・国の買い {bought}）");
        w.LastAdminClaimPerMonth = new MoneyPerMonth(g);
        double buffer = UtilityAgent.FiscalBufferOf(w);
        double months = w.Coef.FiscalStressBufferMonths;
        Assert.True(buffer > 1.0 && months * g > 0.05 * buffer, $"テスト前提が崩れた：境目がバッファに埋もれる（バッファ {buffer}・月数×G {months * g}）");
        Assert.Equal(EducationLaw.Public, Target(w, Industrialize, buffer + months * g * 0.5));
        Assert.Equal(EducationLaw.Public, Target(w, Industrialize, buffer + months * g * 0.99));
        Assert.Equal(EducationLaw.Compulsory, Target(w, Industrialize, buffer + months * g * 1.01));
    }
}
