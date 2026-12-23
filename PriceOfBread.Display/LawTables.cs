namespace PriceOfBread.SimCore.Display;

/// <summary>法の表の 1 行（法 1 本と、読み書きする世界）。群は画面の見出し。</summary>
public sealed record LawLine(LawDef Def, World W, string Group);

/// <summary>政治と法のページの表（設計 §3-3・§6-2）。法の表は <see cref="LawCatalog"/> を回して並べる＝法を足すとき画面は直さない。</summary>
public static class PoliticsTables
{
    /// <summary>群に載らない法の見出し。</summary>
    public const string OtherGroup = "その他";

    /// <summary>国有化の群の見出し（国有化の門が閉じている間は行ごと出さない）。</summary>
    public const string NationalizationGroup = "国有化";

    private static StageCell StageOf(LawLine l) => StageGate.Of(l.W, l.Def);   // 段の可否とホバーの文は StageGate の 1 本（財政の項と同じ）

    private static IReadOnlyList<LawLine> LawLines(MultiNationSim sim, World w)
    {
        var rows = new List<LawLine>();
        foreach (var d in LawCatalog.In(LawSlot.Law))
            if (d.IsVisible(w)) rows.Add(new LawLine(d, w, d.Group.Length > 0 ? d.Group : OtherGroup));
        foreach (var d in LawCatalog.In(LawSlot.Nationalization))
            if (d.IsVisible(w)) rows.Add(new LawLine(d, w, NationalizationGroup));
        return rows;
    }

    /// <summary>法の表（群ごと＝政治参加・教育と労働・身分と土地・国家と軍・統治機構・国境管理・その他・国有化）。段の押し釦は議会の門を通る（AI と同じ口）。</summary>
    public static Table<LawLine> Laws { get; } = new("politics.laws", "法の表", Page.PoliticsLaw, LawLines,
        l => l.Def.Key, l => l.Def.Name,
        [
            Col.Text<LawLine>("name", "名前", l => l.Def.Name),
            new StageColumn<LawLine>("stage", "段階", StageOf),
        ],
        l => l.Group);
}
