using System.Linq;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1905) c266fm 名乗りの候補と戻り（台帳 B043・作者 12-14「足してよい。戻るのは条件を満たせなくなった場合」）の機構の試験。
/// 盤面は試験の中で置く（国・属国・政体・文化）。期待値は盤面の州と規則の字から書く（エンジンの Qualifies を呼んで作らない）。
/// 突然変異の表は measurements/m1905_20261215_mut_fm.txt（M1 戻りの枝を消す→新2・新3 が赤／M2 政体の条件を外す→新1・新3 が赤／M3 別名の表を外す→新4 が赤）。</summary>
public class FormationRevertTests
{
    private static NationConfig[] Pick(params string[] names)
        => [.. WorldData.Nations().Where(c => names.Contains(c.Name))];

    private static Power Of(MultiNationSim sim, string baseName) => sim.Diplomacy.Powers.First(p => p.BaseName == baseName);

    private static bool HasRegion(Power p, string name) => p.Nation!.Regions.Any(r => r.Name == name);

    [Fact]
    public void 新1_開幕の盤面ではどの国も名と段を変えない()
    {
        var sim = new MultiNationSim(WorldData.Nations().ToArray(), 1UL, _ => new NullAgent());
        var live = sim.Diplomacy.Powers.Where(p => p.Nation is not null).ToList();
        Assert.True(live.Count >= 40, $"対照：国が少ない（{live.Count}）");
        var austria = Of(sim, "オーストリア");
        foreach (var r in new[] { "ウィーン", "ブダペスト", "プレスブルク", "クラウゼンブルク", "ザグレブ", "ブリュッセル" })
            Assert.True(HasRegion(austria, r), $"前提：オーストリアが {r} を持つ");
        Assert.Equal(Polity.Absolutist, austria.Nation!.Polity);   // 前提：1783 年は立憲でない
        Assert.True(HasRegion(Of(sim, "オスマン"), "カイロ"), "前提：オスマンがカイロを持つ");
        var before = live.Select(p => (p.Name, p.FormationTier)).ToList();
        Formations.Check(sim.Diplomacy, sim.Coef);
        var after = live.Select(p => (p.Name, p.FormationTier)).ToList();
        Assert.Equal(before, after);
        Assert.DoesNotContain(live, p => p.Name is "オーストリア＝ハンガリー" or "エジプト" or "ベルギー" && p.BaseName != p.Name);
    }

    [Fact]
    public void 新2_必須の州を失うと満たす一番上の規則か元の名へ戻り_都は動かない_満たしたままなら保つ()
    {
        var sim = new MultiNationSim(Pick("プロイセン", "ライン諸邦", "ザクセン", "ハノーファー", "バイエルン", "ヴュルテンベルク"), 13UL, _ => new NullAgent());
        var d = sim.Diplomacy;
        var prussia = Of(sim, "プロイセン");
        prussia.Culture = "";   // 盤面：文化の表の規則（ドイツ帝国）を外し、本表の規則だけで段を読む
        string capital = prussia.Nation!.Region.Name;
        foreach (var n in new[] { "ライン諸邦", "ザクセン", "ハノーファー" }) d.SetDependency(prussia, Of(sim, n));
        Formations.Check(d, sim.Coef);
        Assert.Equal("北ドイツ連邦", prussia.Name);   // ベルリン・シュテッティン・ケーニヒスベルク・ブレスラウ＋ケルン・ドレスデン・ハノーファー（属国）
        Assert.Equal(1, prussia.FormationTier);
        Formations.Check(d, sim.Coef);   // 満たしたまま＝保つ
        Assert.Equal("北ドイツ連邦", prussia.Name);
        Assert.Equal(1, prussia.FormationTier);

        foreach (var n in new[] { "バイエルン", "ヴュルテンベルク" }) d.SetDependency(prussia, Of(sim, n));
        Formations.Check(d, sim.Coef);
        Assert.Equal("ドイツ", prussia.Name);   // ミュンヘン・シュトゥットガルトが加わり段 2 へ進む
        Assert.Equal(2, prussia.FormationTier);

        d.RemoveDependency(prussia, Of(sim, "バイエルン"));   // ミュンヘンを失う＝ドイツを満たさない・北ドイツ連邦は満たす
        Formations.Check(d, sim.Coef);
        Assert.Equal("北ドイツ連邦", prussia.Name);   // 段が下がる
        Assert.Equal(1, prussia.FormationTier);

        d.RemoveDependency(prussia, Of(sim, "ハノーファー"));   // ハノーファーを失う＝どの規則も満たさない
        Formations.Check(d, sim.Coef);
        Assert.Equal("プロイセン", prussia.Name);
        Assert.Equal(0, prussia.FormationTier);
        Assert.Equal(capital, prussia.Nation!.Region.Name);   // 都は戻さない・動かない
        Formations.Check(d, sim.Coef);   // 戻った後も満たさない間は元の名のまま
        Assert.Equal("プロイセン", prussia.Name);

        d.SetDependency(prussia, Of(sim, "ハノーファー"));   // 満たせば再び名乗る（新しい状態なし＝同じ式を読む）
        Formations.Check(d, sim.Coef);
        Assert.Equal("北ドイツ連邦", prussia.Name);
        Assert.Equal(1, prussia.FormationTier);
    }

    [Fact]
    public void 新3_立憲のオーストリアは二重帝国を名乗り_政体を外すと戻る()
    {
        var sim = new MultiNationSim(Pick("オーストリア"), 17UL, _ => new NullAgent());
        var austria = Of(sim, "オーストリア");
        var w = austria.Nation!;
        Formations.Check(sim.Diplomacy, sim.Coef);
        Assert.Equal("オーストリア", austria.Name);   // Absolutist の間は名乗らない
        w.Polity = Polity.ConstitutionalMonarchy;
        Formations.Check(sim.Diplomacy, sim.Coef);
        Assert.Equal("オーストリア＝ハンガリー", austria.Name);
        Assert.Equal(2, austria.FormationTier);
        Assert.Equal("ウィーン", w.Region.Name);
        Formations.Check(sim.Diplomacy, sim.Coef);   // 満たしたまま
        Assert.Equal("オーストリア＝ハンガリー", austria.Name);
        w.Polity = Polity.Absolutist;
        Formations.Check(sim.Diplomacy, sim.Coef);
        Assert.Equal("オーストリア", austria.Name);
        Assert.Equal(0, austria.FormationTier);
    }

    [Fact]
    public void 新4_政体の表示の別名は元の名の国だけに当たる()
    {
        var sim = new MultiNationSim(Pick("ロシア", "清", "オスマン"), 19UL, _ => new NullAgent());
        var russia = Of(sim, "ロシア");
        Assert.Equal("ソ連", SecessionNames.DisplayName(russia, Polity.ProletarianDictatorship, []));
        Assert.Equal("ロシア帝国", SecessionNames.DisplayName(russia, Polity.Despotic, []));   // 政体を戻すと元の名（国号つき）
        Assert.Equal("中華民国", SecessionNames.DisplayName(Of(sim, "清"), Polity.Republic, []));
        Assert.Equal("清帝国", SecessionNames.DisplayName(Of(sim, "清"), Polity.Despotic, []));
        Assert.Equal("トルコ共和国", SecessionNames.DisplayName(Of(sim, "オスマン"), Polity.Republic, []));
        Assert.Equal("オスマン王国", SecessionNames.DisplayName(Of(sim, "オスマン"), Polity.Absolutist, []));
        Assert.True(sim.Diplomacy.RenameNation(russia, "スラヴ連邦"));   // 名乗った国（名≠元の名）には当てない
        Assert.Equal("スラヴ連邦人民共和国", SecessionNames.DisplayName(russia, Polity.ProletarianDictatorship, []));
        Assert.Equal("ロシア", russia.BaseName);
    }
}
