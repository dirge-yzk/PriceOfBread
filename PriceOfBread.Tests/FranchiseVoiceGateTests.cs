using System;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1875) FranchiseVoice の門が 0 の時に年齢の走査を飛ばす高速化＝旧の式（走査つき）とビットで一致する。</summary>
public class FranchiseVoiceGateTests
{
    /// <summary>旧の式：門を取り、s が Universal 未満なら 21 歳以上の走査で fem を作り、gate×fem を返す（試験の中で独立に組んだ）。</summary>
    private static double Old(Pop p, Suffrage s, Coefficients c)
    {
        double gate = p.Closed ? 1.0 : InterestGroups.SuffrageGate(s, p.IsModernElite, c);
        double a21 = 0, f21 = 0;
        if (s < Suffrage.Universal)
        {
            var ages = p.Ages;
            var lay = AgeLayout.OfLength(ages.Length);
            for (int b = 0; b < lay.Bands; b++)
            {
                double ov = lay.Overlap(b, 21, double.PositiveInfinity);
                if (ov > 0) { a21 += ov * (ages[2 * b] + ages[2 * b + 1]); f21 += ov * ages[2 * b + 1]; }
            }
        }
        double fem = s >= Suffrage.Universal ? 1.0 : a21 > 1e-300 ? 1.0 - f21 / a21 : 0.5;
        return gate * fem;
    }

    [Fact]
    public void T1_新の値が旧の式とビットで一致する()
    {
        var c = new Coefficients();
        int zeroGate = 0, checkedCount = 0;
        foreach (Suffrage s in Enum.GetValues<Suffrage>())
        foreach (bool elite in new[] { false, true })
        foreach (bool closed in new[] { false, true })
        foreach (int shape in new[] { 0, 1, 2 })
        {
            var p = new Pop { IsModernElite = elite, Closed = closed };
            if (shape == 1) for (int i = 1; i < p.Ages.Length; i += 2) p.Ages[i] = 0.0;       // 女がいない
            if (shape == 2) for (int i = 0; i < p.Ages.Length; i++) p.Ages[i] = 0.0;           // 21 歳以上がいない
            double gate = closed ? 1.0 : InterestGroups.SuffrageGate(s, elite, c);
            if (gate == 0.0) zeroGate++;
            double nw = InterestGroups.FranchiseVoice(p, s, c), od = Old(p, s, c);
            Assert.Equal(BitConverter.DoubleToInt64Bits(od), BitConverter.DoubleToInt64Bits(nw));
            checkedCount++;
        }
        Assert.Equal(4 * 2 * 2 * 3, checkedCount);
        Assert.True(zeroGate > 0, "前提：門が 0 の組が含まれる");
        Assert.True(checkedCount - zeroGate > 0, "前提：門が 0 でない組も含まれる");
        // 近代エリートの Census 未満は 0.3 の声＝門が 0 でないので走査が残る（早い return を gate<0.5 にすると赤になる組）
        var el = new Pop { IsModernElite = true };
        Assert.True(InterestGroups.FranchiseVoice(el, Suffrage.None, c) > 0.0);
    }
}
