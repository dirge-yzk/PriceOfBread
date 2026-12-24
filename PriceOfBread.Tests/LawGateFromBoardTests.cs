using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (423) 線 lt の番人（事前登録 measurements/lt_20261019_prereg.txt [8]）。工業化度を読む AI の法の門（金本位・反トラスト・同業組合）を盤面の実物へ置き換えた。★(599) 旗 AiLawGateFromBoard と旧の式〔*Old〕は削除した＝旧の旗の段 0〜2 の対照の試験は消し、新しい側だけを見る。
/// 期待値は線の数値のリテラル（識字 0.75・都市 1/3 と 1/2）で書く（実装の定数から作らない＝同語反復にしない）。
/// </summary>
public class LawGateFromBoardTests
{
    private static MultiNationSim Four()
        => new([NationConfig.France(), NationConfig.Japan(), NationConfig.Britain(), NationConfig.America()], seed: 1789);

    private static IEnumerable<Pop> AllPops(World w) => w.Regions.SelectMany(r => r.Pops);

    private static void SetLiteracy(World w, double v) { foreach (var p in AllPops(w)) p.Literacy = v; }

    private static void SetIndustrialization(World w, double v)
    {
        foreach (var r in w.Regions) { r.Industrialization = v; r.OldVintageCapital = 0; r.StrandedVintage = 0; }
    }

    /// <summary>本国（植民地格を除く活きている州）の POP を全て同じ大きさにし、先頭から k 個を都市にする。返り値＝実際の都市の割合（k/N）。</summary>
    private static double SetHomeUrban(World w, double want)
    {
        var pops = w.Regions.Where(r => r.Tier != RegionTier.Colonial).SelectMany(r => r.Pops).ToList();
        int k = (int)Math.Round(want * pops.Count);
        for (int i = 0; i < pops.Count; i++) { pops[i].Size = 100; pops[i].IsUrban = i < k; }
        return (double)k / pops.Count;
    }

    // ================= L1 金の門 =================

    [Fact]
    public void 金の願いは本国の識字0_75を読む()
    {
        var w = Four().Nations[0].World;   // フランス＝銀で始まる
        Assert.Equal(MonetaryStandardLaw.Silver, w.MonetaryLaw);
        SetLiteracy(w, 0.74); Assert.False(UtilityAgent.GoldWishFromBoard(w));
        SetLiteracy(w, 0.76); Assert.True(UtilityAgent.GoldWishFromBoard(w));
        // 配線：DecideQuarter が MonetaryTarget に写す（金 2・銀 1）
        SetLiteracy(w, 0.74); new UtilityAgent().DecideQuarter(w); Assert.Equal(1, w.Policy.MonetaryTarget);
        SetLiteracy(w, 0.76); new UtilityAgent().DecideQuarter(w); Assert.Equal(2, w.Policy.MonetaryTarget);
    }

    [Fact]
    public void 金の願いは工業化度を読まない()
    {
        var w = Four().Nations[0].World;
        SetLiteracy(w, 0.3);
        SetIndustrialization(w, 5.0);   // 州の上限＝旧の閾 3.5 を大きく越える
        new UtilityAgent().DecideQuarter(w); Assert.Equal(1, w.Policy.MonetaryTarget);   // 識字 0.3＜0.75＝工業化度が 5 でも望まない
        SetIndustrialization(w, 0.0);
        SetLiteracy(w, 0.9);
        new UtilityAgent().DecideQuarter(w); Assert.Equal(2, w.Policy.MonetaryTarget);   // 識字 0.9＞0.75＝工業化度が 0 でも望む
    }

    [Fact]
    public void 金の法の国は識字がなくても降りない()
    {
        var w = Four().Nations[0].World;
        w.MonetaryLaw = MonetaryStandardLaw.Gold;
        SetLiteracy(w, 0.0);
        Assert.True(UtilityAgent.GoldWishFromBoard(w));
    }

    [Fact]
    public void 金の願いは本国の識字だけを数える_植民地の識字は数えない()
    {
        var w = Four().Nations[0].World;
        var home = w.Regions.First(r => r.Tier != RegionTier.Colonial);
        // 先頭の本国の州だけを本国に残し、他の州は植民地格にして識字 0.9 を置く
        foreach (var r in w.Regions) { r.Tier = r == home ? RegionTier.Core : RegionTier.Colonial; foreach (var p in r.Pops) p.Literacy = r == home ? 0.8 : 0.9; }
        Assert.True(UtilityAgent.GoldWishFromBoard(w));   // 本国 0.8＞0.75
        foreach (var p in home.Pops) p.Literacy = 0.2;
        Assert.False(UtilityAgent.GoldWishFromBoard(w));  // 植民地が 0.9 でも本国 0.2＜0.75（植民地を数えると 0.9 に近く真になる）
    }

    // ================= L2 反トラストの門 =================

    [Fact]
    public void 反トラストの願いは本国の都市の割合の3分の1と2分の1を読む()
    {
        var w = Four().Nations[0].World;
        double u1 = SetHomeUrban(w, 0.25); Assert.InRange(u1, 0.2, 0.3);
        Assert.Null(UtilityAgent.AntitrustTargetFromBoard(w));
        double u2 = SetHomeUrban(w, 0.42); Assert.InRange(u2, 0.38, 0.46);
        Assert.Equal(AntitrustLaw.CartelBan, UtilityAgent.AntitrustTargetFromBoard(w));
        double u3 = SetHomeUrban(w, 0.7); Assert.InRange(u3, 0.65, 0.75);
        Assert.Equal(AntitrustLaw.Trustbust, UtilityAgent.AntitrustTargetFromBoard(w));
    }

    [Fact]
    public void 反トラストの新しい目標は下げる向きに書かない()
    {
        // 帯（1/3〜1/2）：現行の法がすでに談合禁止以上なら書かない（独占の解体を談合禁止へ引き下げる目標を立てない）。1/2 超は常に上の段。
        var w = Four().Nations[0].World;
        SetHomeUrban(w, 0.42);
        w.Antitrust = AntitrustLaw.None;      Assert.Equal(AntitrustLaw.CartelBan, UtilityAgent.AntitrustTargetFromBoard(w));
        w.Antitrust = AntitrustLaw.CartelBan; Assert.Null(UtilityAgent.AntitrustTargetFromBoard(w));
        w.Antitrust = AntitrustLaw.Trustbust; Assert.Null(UtilityAgent.AntitrustTargetFromBoard(w));   // 引き下げの CartelBan を書かない
        SetHomeUrban(w, 0.7);
        w.Antitrust = AntitrustLaw.CartelBan; Assert.Equal(AntitrustLaw.Trustbust, UtilityAgent.AntitrustTargetFromBoard(w));   // 1/2 超は上の段へ
        SetHomeUrban(w, 0.2);
        w.Antitrust = AntitrustLaw.Trustbust; Assert.Null(UtilityAgent.AntitrustTargetFromBoard(w));   // 1/3 を割っても書かない（現行を保つ）
    }

    [Fact]
    public void 反トラストの配線は都市の割合を読み_工業化度を読まない()
    {
        AntitrustLaw Target(double ind, double urban)
        {
            var w = Four().Nations[0].World;
            SetIndustrialization(w, ind); SetHomeUrban(w, urban);
            var p = new NationPolicy();
            UtilityAgent.DecideModernLaws(w, p);
            return p.Antitrust;
        }
        // 都市の割合を読む
        Assert.Equal(AntitrustLaw.None, Target(5.0, 0.2));
        Assert.Equal(AntitrustLaw.CartelBan, Target(0.0, 0.42));
        Assert.Equal(AntitrustLaw.Trustbust, Target(0.0, 0.7));
        // 工業化度は読まない（旧の式なら 0.6 で談合禁止・0.8 で独占の解体を目標に置いた）
        Assert.Equal(AntitrustLaw.None, Target(0.6, 0.0));
        Assert.Equal(AntitrustLaw.None, Target(0.8, 0.0));
    }

    [Fact]
    public void 与党が社会主義でなくなると国有化の目標が1つずつ戻る()
    {
        var w = Four().Nations[0].World; var p = w.Policy;
        w.PoliticalLockEnabled = false; w.Polity = Polity.ConstitutionalMonarchy;
        w.NationalizeRailways = p.NationalizeRailways = w.NationalizeElectricity = p.NationalizeElectricity = true;
        Assert.True(PolicyPreferences.NetSupport(w, PolicyAxis.Nationalization, false) > 0, "前提が崩れた：国有化を戻す側の支持が負");
        w.GoverningParty = (int)Parliament.Party.Socialist;
        UtilityAgent.DecideModernLaws(w, p);
        Assert.True(p.NationalizeRailways && p.NationalizeElectricity);   // 社会主義の与党の間は残る
        w.GoverningParty = (int)Parliament.Party.Conservative;
        UtilityAgent.DecideModernLaws(w, p); UtilityAgent.GateAllLawTargets(w, p);
        Assert.False(p.NationalizeElectricity); Assert.True(p.NationalizeRailways);
        w.NationalizeElectricity = false;
        UtilityAgent.DecideModernLaws(w, p); UtilityAgent.GateAllLawTargets(w, p);
        Assert.False(p.NationalizeRailways);
        w.NationalizeRailways = false; w.NationalizeAll = p.NationalizeAll = true;   // 独裁が倒れた後に残った全産業の国有化も戻せる
        UtilityAgent.DecideModernLaws(w, p); UtilityAgent.GateAllLawTargets(w, p);
        Assert.False(p.NationalizeAll);
        Assert.False(Government.LawPrereq(w, PolicyAxis.NationalizationAll, 1, w.Coef).Ok);   // 新しく敷くのは今どおりプロレタリア独裁だけ
    }

    [Fact]
    public void 施行の前の国有化の目標も与党が替わると1つずつ消える()
    {
        foreach (var n in Four().Nations)
        {
            var w = n.World; var p = w.Policy;
            w.PoliticalLockEnabled = true; w.Bureaucracy = p.Bureaucracy = BureaucracyLaw.MeritExam;   // 資格任用より前の国では、前提を欠く目標を GateLaw が既に消す
            w.Polity = Polity.ConstitutionalMonarchy; w.GoverningParty = (int)Parliament.Party.Conservative;
            Assert.Equal(0, w.NationalizedMask());
            p.NationalizeRailways = p.NationalizeElectricity = true;   // 社会主義の与党の時に置き、施行の前に与党が替わった
            Assert.True(PolicyPreferences.NetSupport(w, PolicyAxis.Nationalization, false) > 0, "前提が崩れた：国有化を戻す側の支持が負");
            UtilityAgent.DecideModernLaws(w, p); UtilityAgent.GateAllLawTargets(w, p);
            Assert.False(p.NationalizeElectricity); Assert.True(p.NationalizeRailways);
            UtilityAgent.DecideModernLaws(w, p); UtilityAgent.GateAllLawTargets(w, p);
            Assert.False(p.NationalizeRailways);
        }
    }

    [Fact]
    public void 都市の割合は植民地格の州を数えない()
    {
        var w = Four().Nations[0].World;
        var home = w.Regions.First(r => r.Tier != RegionTier.Colonial);
        foreach (var r in w.Regions) { r.Tier = r == home ? RegionTier.Core : RegionTier.Colonial; foreach (var p in r.Pops) { p.Size = 100; p.IsUrban = r != home; } }
        Assert.Equal(0.0, UtilityAgent.HomeUrbanShare(w));   // 本国は全て農村・植民地は全て都市＝植民地を数えれば 1 に近い
        foreach (var p in home.Pops) p.IsUrban = true;
        Assert.Equal(1.0, UtilityAgent.HomeUrbanShare(w));
    }

    // ================= 対称 =================

    [Fact]
    public void 願いの新しい式は世界前線と他国の特例を読まない()
    {
        var sim = Four();
        var w = sim.Nations[0].World;
        SetLiteracy(w, 0.5); SetHomeUrban(w, 0.42); SetIndustrialization(w, 0.1);
        bool g0 = UtilityAgent.GoldWishFromBoard(w); var a0 = UtilityAgent.AntitrustTargetFromBoard(w);
        // 他国の世界も同じ式（国別の特例なし）：同じ盤面の値を日本に置いても同じ答え
        var j = sim.Nations[1].World;
        SetLiteracy(j, 0.5); SetHomeUrban(j, 0.42);
        Assert.Equal(g0, UtilityAgent.GoldWishFromBoard(j)); Assert.Equal(a0, UtilityAgent.AntitrustTargetFromBoard(j));
    }
}
