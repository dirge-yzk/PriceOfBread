namespace PriceOfBread.SimCore;

// (1749) c223am armycmd_s：〈軍が予算と指揮を握る門〉PowerAffinity.ArmyHoldsCommand の 2 つの条件と、両方が立った国×四半期の表。
// 力学の値を書かない・乱数を引かない・新しい状態を足さない。値は PowerAffinity の関数から読む（式を写さない）。
public static partial class Instruments
{
    internal const string ArmyCmdHeaderText = "year\tq\tnation\tpolity\tciv\tcivilian\tregRec1\tcondA\tcondB\tboth\tbudgetArmy";

    /// <summary>1 国の列（見出しと同じ順・年と四半期と国の名の後ろ）。試験の口。</summary>
    internal static string[] ArmyCmdCols(World w)
    {
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string D(double v) => v.ToString("G17", System.Globalization.CultureInfo.InvariantCulture);
        var parts = PowerAffinity.ArmyHoldsCommandParts(w);
        bool both = PowerAffinity.ArmyHoldsCommand(w);
        bool budgetArmy = PowerAffinity.BudgetShares(w).Army >= 1.0;
        return [I((int)w.Polity), D(parts.Civ), D(parts.Civilian), D(w.RegimeTrackRecord[1]), parts.CondA ? "1" : "0", parts.CondB ? "1" : "0", both ? "1" : "0", budgetArmy ? "1" : "0"];
    }

    static void ArmyCmdFold(Sink sk, ulong seed, World w, int q)
    {
        if (!Tg.Armycmd) return;   // (1749) armycmd_s を選ばなければ行の文字を組まない
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        sk.ArmyCmd ??= Open("armycmd", seed);
        if (!sk.ArmyCmdHeader) { sk.ArmyCmd.WriteLine(ArmyCmdHeaderText); sk.ArmyCmdHeader = true; }
        sk.ArmyCmd.WriteLine(string.Join('\t', I(w.Year), I(q), NameOf(w), string.Join('\t', ArmyCmdCols(w))));
    }

    /// <summary>試験の口：1 国の折りを 1 回呼び、書き手を閉じる。行の置き場に触れたか（＝行の文字を組んだか）を返す。</summary>
    internal static bool ArmyCmdFoldForTest(World w, int q) { var sk = new Sink { Seed = 1 }; ArmyCmdFold(sk, 1, w, q); bool touched = sk.ArmyCmd is not null; sk.ArmyCmd?.Dispose(); sk.ArmyCmd = null; return touched; }
}
