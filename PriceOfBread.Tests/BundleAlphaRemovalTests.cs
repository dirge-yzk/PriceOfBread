using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1849) 線 c252al 削除の束 α の門（単体の機構の試験・盤面は試験の中で置く）。事前登録 measurements/m1849_20261213_prereg_al.txt。
/// 台帳 A079（作者 2026-12-12 の答え）：阿片の専用の仕組み・罷業による減産・窃盗の流れを消す。阿片は普通の奢侈品の財として残す。
/// G1＝阿片の需要が他の奢侈品と同じ式（稼ぎの残りの割り当ての道に入る・困窮の門が無い。(2242) で所得の弾力から替わった）。G2＝犯罪の段は貯蓄を動かさない（秩序と犯罪率は書く）。
/// G3＝組合を認めた国で闘争度が高くても工場と工場の労働力の能力は変わらない。G4＝消した名が型に残っていない。
/// 期待値は手の算術か別の量から作る（エンジンの関数を呼んで期待値を作らない）。</summary>
public class BundleAlphaRemovalTests
{
    // ---- G1 阿片の需要は普通の奢侈品の式 ------------------------------------------------------------------------------

    /// <summary>1 か国（イギリス 41）の盤面で EconomyStep.Run を 1 回。各 POP の先月の稼ぎ＝r×20×人数（<paramref name="byClass"/> が真なら貴族 r 0.25・農民 r 4・他 1、偽なら全員 1）。税・建設・先月の必需の払いは無い＝残りは稼ぎの全部。
    /// 予算が拘束しないよう貯蓄を大きくする。前の月の補給の充足（食と必要の満たし）は <paramref name="fill"/> に置く。</summary>
    private static Region OneMonth(bool byClass, double fill)
    {
        var sim = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent());
        var w = sim.World;
        w.Region.CapitalEnabled = false;   // 建設なし（資本の区画の無い州＝建てたい額も立たない）
        foreach (var p in w.AllPops())
        {
            p.SetSavings(1e12);
            double r = !byClass ? 1.0 : p.ClassId == PopClass.Noble ? 0.25 : p.ClassId == PopClass.Peasant ? 4.0 : 1.0;
            p.EarnedPerMonth = new MoneyPerMonth(r * 20.0 * p.Size);   // Run の頭が先月の稼ぎへ写す
            p.FoodNeed = 1.0; p.FoodMet = fill; p.NeedTotal = 0.0; p.NeedMet = 0.0;   // 前の月の補給の充足＝fill（困窮の門があればここを読む）
        }
        EconomyStep.Run(w.Region, w.Coef, 1.0, w.Bank, w);
        return w.Region;
    }

    /// <summary>手の算術の期待倍率＝Σ(人数×r)÷Σ人数（同じ費用の財を稼ぎの全部で買う＝1 人の量は稼ぎに比例）。</summary>
    private static double ExpectedMultiplier(Region region)
    {
        double s = 0, sf = 0;
        foreach (var p in region.Pops)
        {
            double r = p.ClassId == PopClass.Noble ? 0.25 : p.ClassId == PopClass.Peasant ? 4.0 : 1.0;
            s += p.Size; sf += p.Size * r;
        }
        return sf / s;
    }

    [Fact]
    public void G1_阿片の需要は他の奢侈品と同じ割り当ての式を通り困窮の門が無い()
    {
        int op = Catalog.OpiumId;
        Assert.Equal(GoodTier.Luxury, Catalog.Goods[op].Tier);
        Assert.DoesNotContain(Catalog.Goods, g => g.Inputs.Any(i => i.GoodId == op));   // 前提：阿片は他の財の材料にならない（需要は家計だけ）
        var a = OneMonth(false, 1.0);   // 全員の 1 人の稼ぎが同じ・補給は満ち足りている
        var b = OneMonth(true, 1.0);   // 階級で 1 人の稼ぎが違う
        double expected = ExpectedMultiplier(a);
        Assert.True(Math.Abs(expected - 1.0) > 0.01, $"前提が崩れた：期待倍率 {expected} が 1 に近い");
        // 対照：材料にならない他の奢侈品（新聞・ラジオを除く）が同じ倍率で動く（式の対照）
        var used = new HashSet<int>(); foreach (var g in Catalog.Goods) foreach (var inp in g.Inputs) used.Add(inp.GoodId);
        int ctrl = 0;
        foreach (var g in a.Goods)
        {
            if (g.Tier != GoodTier.Luxury || g.Id == op || g.Id == Catalog.NewspaperId || g.Id == Catalog.RadioId || used.Contains(g.Id) || !(a.Markets[g.Id].LastDemand > 0)) continue;
            Assert.Equal(expected * a.Markets[g.Id].LastDemand, b.Markets[g.Id].LastDemand, 9);
            ctrl++;
        }
        Assert.True(ctrl >= 2, $"前提が崩れた：対照の奢侈品が {ctrl} 本");
        // 本体：補給が満ち足りていても阿片の需要は立つ（困窮の門が無い）・割り当ての倍率が同じに掛かる
        Assert.True(a.Markets[op].LastDemand > 0, "補給が満ち足りた盤面で阿片の需要が 0（困窮の門が残っている）");
        Assert.Equal(expected * a.Markets[op].LastDemand, b.Markets[op].LastDemand, 9);
        // 本体：前の月の補給の充足を半分にしても阿片の需要は変わらない（困窮で必要が立つ道が無い）
        var c = OneMonth(false, 0.5);
        Assert.Equal(a.Markets[op].LastDemand, c.Markets[op].LastDemand, 9);
    }

    // ---- G2 犯罪の段は貯蓄を動かさない ---------------------------------------------------------------------------------

    [Fact]
    public void G2_秩序が崩れ闘争度がある盤面でも犯罪の段の前後で全てのPOPの貯蓄が変わらず秩序と犯罪率は書かれる()
    {
        var w = new Simulation(NationConfig.France().ToScenario(1789), new NullAgent()).World;
        Assert.True(w.PoliticsEnabled, "前提：政治のある世界（犯罪の段が走る）");
        w.Coef.CrimeOrderPerPop = 1e12;   // 秩序をほぼ 0 へ
        int i = 0;
        foreach (var p in w.AllPops())
        {
            p.Militancy = 0.3 + 0.1 * (i++ % 3);
            p.SetSavings(1000.0 + i);
            p.LastEarnedPerMonth = new MoneyPerMonth(1000.0);
        }
        var before = w.AllPops().Select(p => p.Savings.Value).ToArray();
        Crime.Step(w, w.Coef);
        var after = w.AllPops().Select(p => p.Savings.Value).ToArray();
        Assert.True(before.Length >= 10, $"前提：POP が少ない（{before.Length}）");
        for (int k = 0; k < before.Length; k++)
            Assert.Equal(BitConverter.DoubleToInt64Bits(before[k]), BitConverter.DoubleToInt64Bits(after[k]));   // 盗みの移しは無い
        Assert.True(w.PublicOrder < 1.0, $"秩序が書かれていない（{w.PublicOrder}）");
        int crimeRegions = w.Regions.Count(r => r.CrimeRate > 0);
        Assert.True(crimeRegions >= 3, $"犯罪率の立つ州が少ない（{crimeRegions}）＝治安の悪さの量が書かれていない");
        Assert.True(w.CrimeRate > 0, "国の犯罪率が書かれていない");
    }

    // ---- G3 罷業の乗数は無い ----------------------------------------------------------------------------------------------

    [Fact]
    public void G3_組合を認めた国で闘争度が高くても工場と工場の労働力の能力は変わらない()
    {
        long[] Caps(LaborUnionLaw law, double militancy)
        {
            var w = new Simulation(NationConfig.Britain().ToScenario(41), new NullAgent()).World; var r = w.Region;
            foreach (var p in r.Pops) p.Militancy = militancy;
            w.LaborUnion = law;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            var got = r.Producers.Where(p => p.GoodId == Catalog.LaborId || FactoryEquipment.Eligible(p)).ToList();
            Assert.True(got.Count(p => p.Capacity > 0) >= 5, "前提：能力の立つ行が少ない");
            return got.Select(p => BitConverter.DoubleToInt64Bits(p.Capacity)).ToArray();
        }
        var calm = Caps(LaborUnionLaw.Illegal, 0.0);
        foreach (var law in new[] { LaborUnionLaw.Illegal, LaborUnionLaw.Controlled, LaborUnionLaw.Tolerated })
            Assert.Equal(calm, Caps(law, 0.9));
    }

    // ---- G4 消した名が型に残っていない -----------------------------------------------------------------------------------

    internal static readonly string[] RemovedMembers =
    [
        "OpiumPossession", "OpiumExportBan", "OpiumAddiction", "ContrabandProductionFactor",
        "OpiumGoodId", "OpiumAddictionGrowth", "OpiumAddictionCap", "OpiumAddictionDecay", "OpiumMiseryScale", "OpiumLaborPenalty",
        "OpiumBanTensionPerMonth", "OpiumBanThreshold", "OpiumExportPressureTension", "OpiumExportPressureThreshold", "OpiumBanPrefScale", "OpiumTradePrefScale",
        "StrikeProductionHit", "StrikeMilitancyThreshold",
    ];

    private static HashSet<string> MemberNames(Type t) =>
        t.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static).Select(m => m.Name).ToHashSet();

    [Fact]
    public void G4_消した名が世界と方針と法の軸と緊張の理由と係数と州に無い()
    {
        var types = new[] { typeof(World), typeof(NationPolicy), typeof(Coefficients), typeof(Region) };
        foreach (var t in types)
        {
            var names = MemberNames(t);
            foreach (var n in RemovedMembers) Assert.DoesNotContain(n, names);
        }
        // 対照：残る名は見える（反射が空を返していない）
        Assert.Contains("PublicOrder", MemberNames(typeof(World)));
        Assert.Contains("LaborUnion", MemberNames(typeof(NationPolicy)));
        Assert.Contains("CrimeBase", MemberNames(typeof(Coefficients)));
        Assert.Contains("CrimeRate", MemberNames(typeof(Region)));
        var axes = Enum.GetNames<PolicyAxis>();
        Assert.DoesNotContain("OpiumPossession", axes); Assert.DoesNotContain("OpiumExport", axes);
        Assert.Contains("LaborUnion", axes);
        var why = Enum.GetNames<TensionReason>();
        Assert.DoesNotContain("Opium", why);
        Assert.Contains("Colonial", why);
        var asm = typeof(World).Assembly;
        Assert.Null(asm.GetType("PriceOfBread.SimCore.Habit"));
        Assert.Null(asm.GetType("PriceOfBread.SimCore.HabitProfile"));
        Assert.NotNull(asm.GetType("PriceOfBread.SimCore.Crime"));
    }
}
