namespace PriceOfBread.SimCore;

// (2238) c346ag 計器 agenda_s：総選挙の公示ごとに 1 行。旧の規則の重なりは first の列（族の要求の 1 番目）、新の規則の重なりは pick の列（掲げた議題）から、同じ試合で数える。
// 力学の値を書かない・乱数を引かない。公示の側（AgendaCall）が行を組み、四半期の末（AgendaFold）が加担の思想を足して書く。
public static partial class Instruments
{
    internal static readonly string AgendaHeaderText = "quarter\tyear\tnationUid\tnation\tprevManifestoIdeo\tprevManifestoDone\tbackedIdeo\t"
        + string.Join('\t', Enumerable.Range(0, 3).Select(k => $"ideo{k}\tfam{k}\tdemands{k}\tfirstAxis{k}\tfirstInc{k}\tpickAxis{k}\tpickInc{k}\tpickNo{k}"));

    /// <summary>公示を組んだ直後（Instruments.On の時だけ）。pickNo は要求の並びの中で掲げた議題の場所（計器が自分で探す・無ければ −1）。</summary>
    internal static void AgendaCall(World w, int[] ideos, List<FactionSnapshot.Demand>?[] demandsByFamily, ElectionEvent ev)
    {
        if (!Wants("agenda_s")) return;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var cells = new List<string> { I(w.ManifestoIdeology), w.ManifestoIdeology >= 0 && w.ManifestoDone ? "1" : "0", "" };
        for (int k = 0; k < 3; k++)
        {
            if (k >= ideos.Length) { cells.AddRange(["-1", "", "", "", "", "", "", ""]); continue; }
            int fam = PoliticalQuantities.FamilyOf(ideos[k]);
            var ds = demandsByFamily[fam] ?? [];
            cells.AddRange([I(ideos[k]), I(fam), I(ds.Count)]);
            if (ds.Count == 0) { cells.AddRange(["", "", "", "", "-1"]); continue; }
            var (axis, inc) = (ev.AgendaAxes[k], ev.AgendaIncrease[k]);
            cells.AddRange([ds[0].Axis.ToString(), ds[0].Increase ? "1" : "0", axis.ToString(), inc ? "1" : "0",
                I(ds.FindIndex(d => d.Axis == axis && d.Increase == inc))]);
        }
        S(w).AgendaRow = string.Join('\t', cells);
    }

    static void AgendaFold(Sink sk, ulong seed, World w, WState st, int q)
    {
        if (st.AgendaRow is not { } row) return;
        st.AgendaRow = null;
        string I(int v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        if (sk.Agenda is null) { sk.Agenda = Open("agenda", seed); sk.Agenda.WriteLine(AgendaHeaderText); }
        var cells = row.Split('\t');
        cells[2] = I(w.ElectionPushIdeology);   // 加担が成立した思想（無ければ −1）。AI は公示と同じ四半期に答える
        sk.Agenda.WriteLine(string.Join('\t', I(q), I(w.Year), I(st.Uid), NameOf(w), string.Join('\t', cells)));
    }

    /// <summary>試験の口：組んだまま書かれていない行があるか。</summary>
    internal static bool AgendaRowPending(World w) => S(w).AgendaRow is not null;
}
