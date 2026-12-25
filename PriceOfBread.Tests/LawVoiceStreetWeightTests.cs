using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>議会のある国の街頭の重み（議席と二重に数えない半分）を、賛成の側（純支持・内訳）と反対の側（反対の力）が同じ値で読む。
/// 期待は 3 ブロックの力と議席から試験が手で書く（街頭 0.5・議席 1.2）。⚠突然変異「反対の力の和から街頭の重みを外す」で赤。</summary>
[Collection("Instruments")]
public class LawVoiceStreetWeightTests
{
    private static World Board(Polity polity, bool parliament)
    {
        var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia()], seed: 1789, _ => new NullAgent());
        var w = sim.Nations[1].World;
        w.Polity = polity; w.ParliamentEnabled = parliament; w.Suffrage = Suffrage.AdultMale;   // 大衆にも声がある盤
        w.PartySeats[0] = 0.5; w.PartySeats[1] = 0.3; w.PartySeats[2] = 0.2;
        return w;
    }

    [Theory]
    [InlineData(Polity.ConstitutionalMonarchy, true, 0.5, 1.2)]
    [InlineData(Polity.Republic, true, 0.5, 1.2)]
    [InlineData(Polity.Absolutist, true, 1.0, 0.0)]
    [InlineData(Polity.ConstitutionalMonarchy, false, 1.0, 0.0)]
    public void 反対の力は議会の国でだけ街頭を半分に読む(Polity polity, bool parliament, double street, double seat)
    {
        var w = Board(polity, parliament);
        var (trad, modern, mass) = InterestGroups.Blocs(w);
        Assert.True(trad > 0 && modern > 0 && mass > 0, "盤の前提：3 ブロックとも力がある");
        var e = PolicyPreferences.Build(w);
        // 検閲を緩める＝旧支配層だけが 1 の強さで反対・締める＝近代エリートと大衆が 1 の強さで反対
        double loosen = street * trad + seat * 0.5, tighten = street * (modern + mass) + seat * (0.3 + 0.2);
        Assert.Equal(loosen, PolicyPreferences.OpposingPower(w, PolicyAxis.Censorship, true, e), 12);
        Assert.Equal(tighten, PolicyPreferences.OpposingPower(w, PolicyAxis.Censorship, false, e), 12);
        Assert.Equal(tighten - loosen, PolicyPreferences.NetSupport(w, PolicyAxis.Censorship, true, e), 12);
    }

    [Fact]
    public void 反対の力は全ての軸で内訳の反対の行の和と一致する()
    {
        foreach (var polity in new[] { Polity.ConstitutionalMonarchy, Polity.Absolutist })
        {
            var w = Board(polity, true);
            var e = PolicyPreferences.Build(w);
            foreach (var a in Enum.GetValues<PolicyAxis>())
                foreach (bool inc in new[] { true, false })
                {
                    double rows = 0;
                    foreach (var (who, weight) in PolicyPreferences.SupportBreakdown(w, a, inc)) if (who != "国庫" && weight < 0) rows -= weight;   // 国庫は反対の力に入らない（税の望みは純支持だけ）
                    double op = PolicyPreferences.OpposingPower(w, a, inc, e);
                    Assert.True(Math.Abs(rows - op) <= 1e-12 * Math.Max(1, op), $"{polity} {a} inc={inc}：内訳の反対 {rows:R}・反対の力 {op:R}");
                }
        }
    }

    /// <summary>議会の無い国は、街頭の重みを足す前の式（力×反対の強さの和＋軍）とビットで同じ。⚠突然変異「街頭の重みから政体の条件を外す」で赤。</summary>
    [Fact]
    public void 議会の無い国の反対の力は街頭の重みを足す前とビットで同じ()
    {
        int opposed = 0;
        foreach (var (polity, parliament) in new[] { (Polity.Absolutist, true), (Polity.ConstitutionalMonarchy, false) })
        {
            var w = Board(polity, parliament);
            var e = PolicyPreferences.Build(w);
            foreach (var a in Enum.GetValues<PolicyAxis>())
                foreach (bool inc in new[] { true, false })
                {
                    double sign = inc ? 1 : -1, old = 0;
                    for (int b = 0; b < PolicyPreferences.BlocCount; b++) { double pr = PolicyPreferences.Pref(a, b, e, w, inc) * sign; if (pr < 0) old += e.Power[b] * -pr; }
                    double army = PolicyPreferences.ArmyStake(a) * sign;
                    if (army < 0) old += PolicyPreferences.ArmyPower(w) * -army;
                    if (old > 0) opposed++;
                    Assert.Equal(BitConverter.DoubleToInt64Bits(old), BitConverter.DoubleToInt64Bits(PolicyPreferences.OpposingPower(w, a, inc, e)));
                }
        }
        Assert.True(opposed > 40, $"盤の前提：反対のある軸と向きが少ない（{opposed}）");
    }
}
