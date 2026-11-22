using System;
using System.Collections.Generic;
using System.Linq;
using PriceOfBread.SimCore.Display;

namespace PriceOfBread.App.Controls;

/// <summary>共通の表が描く列の仕様（本体の目録の列に、描き方の幅を足した物）。
/// 幅は単位から既定の最小幅を決める（金額 7 文字分・割合 4 文字分など）。固定の幅でなく最小幅＝値を黙って切らない。</summary>
public sealed record ColumnSpec(string Key, string Name, ColumnKind Kind, Unit? Unit, double MinWidth, double MaxWidth);

/// <summary>セル 1 つ。<see cref="Text"/>＝画面の文字／<see cref="Sort"/>＝並べ替えの値（数の列は数・文字の列は NaN）／<see cref="Extra"/>＝段・動詞・半円の列の中身（<see cref="StageCell"/> ほか）。</summary>
public sealed record CellView(string Text, double Sort, object? Extra = null, string? Tip = null, string? Color = null, string? Swatch = null, string? BadgeFill = null);

/// <summary>行 1 本。<see cref="Key"/> は据え置き同期の鍵（値だけ流す）。<see cref="GroupTip"/>＝群の見出しにカーソルを合わせた時の文。</summary>
public sealed record RowView(string Key, string Name, string? Group, IReadOnlyList<CellView> Cells, string? Tip = null, bool Emphasis = false, string? GroupTip = null);

/// <summary>共通の表へ渡す物（本体が渡した <see cref="TableData"/> を、単位から決まる書式で文字にした結果）。
/// Avalonia に依らない＝xUnit で読める。表を作り直さず、鍵で値だけ流す（SyncRows の規律）。</summary>
public sealed record TableSnapshot(string Key, string Name, IReadOnlyList<ColumnSpec> Columns, IReadOnlyList<RowView> Rows, Page? Page = null)
{
    public static TableSnapshot Empty { get; } = new("", "", [], []);

    /// <summary>ある列の全ての行に同じ吹き出しの文を付けた写し（本体の目録が持たない App の側の文を載せる口。既に文を持つセルは置き換えない）。</summary>
    public TableSnapshot WithColumnTip(string columnKey, string? tip)
    {
        int ci = -1;
        for (int i = 0; i < Columns.Count; i++) if (Columns[i].Key == columnKey) { ci = i; break; }
        if (ci < 0 || string.IsNullOrEmpty(tip)) return this;
        var rows = Rows.Select(r => r with { Cells = r.Cells.Select((c, i) => i == ci && c.Tip is null ? c with { Tip = tip } : c).ToList() }).ToList();
        return this with { Rows = rows };
    }

    /// <summary>行の順のまま、群（<see cref="RowView.Group"/>）を割らずに、見た目の高さ（行 1・群の見出し 約 1.7 行）が左右でなるべく等しくなる所で 2 つの表に分ける（左右は同じ列）。
    /// 群が 1 つだけなら右は空。キーは左に ".left"・右に ".right" を付ける。</summary>
    public (TableSnapshot Left, TableSnapshot Right) SplitByGroup()
    {
        const double headerRows = 1.7;
        // 同じ群が続く行をひと塊にする
        var runs = new List<(int Start, int Count, double Height)>();
        for (int i = 0; i < Rows.Count;)
        {
            int j = i + 1;
            while (j < Rows.Count && Rows[j].Group == Rows[i].Group) j++;
            runs.Add((i, j - i, (j - i) + (Rows[i].Group is { Length: > 0 } ? headerRows : 0)));
            i = j;
        }
        double total = runs.Sum(r => r.Height), acc = 0, best = double.MaxValue;
        int cut = Rows.Count;   // 左へ入れる行の数
        for (int k = 0; k < runs.Count; k++)
        {
            acc += runs[k].Height;
            double worst = Math.Max(acc, total - acc);
            if (k < runs.Count - 1 && worst < best) { best = worst; cut = runs[k].Start + runs[k].Count; }
        }
        if (runs.Count <= 1) cut = Rows.Count;
        return (this with { Key = Key + ".left", Rows = Rows.Take(cut).ToList() }, this with { Key = Key + ".right", Rows = Rows.Skip(cut).ToList() });
    }

    /// <summary>2 段組に割った表の鍵（末尾の ".left"・".right"）を外した元の表の鍵。</summary>
    public static string BaseKey(string key) => key.EndsWith(".left", StringComparison.Ordinal) ? key[..^5] : key.EndsWith(".right", StringComparison.Ordinal) ? key[..^6] : key;

    /// <summary>2 つ目以降の文字の列の最大の幅（これを超える長い文字は末尾を省略記号にする。最後の列で「身分制免税 …」のように切れすぎない幅）。</summary>
    public const double LaterTextMaxWidth = 180;

    /// <summary>単位から決まる最小幅（FontSmall=12px で半角の数字 約 6.65px・全角 12px）。</summary>
    public static double MinWidthOf(Unit unit) => unit switch
    {
        Unit.MoneyStock or Unit.MoneyPerMonth or Unit.MoneyPerMonthSmall or Unit.MoneyPerYear or Unit.RealGdpPerMonth => 48,   // 「£1.2k/月」7 文字分
        Unit.Share or Unit.RatePerMonth => 28,                                                   // 「100%」4 文字分
        Unit.RatePerYear or Unit.RatePerQuarter => 46,
        Unit.RatioToGdpYear => 70,
        Unit.People or Unit.Quantity => 40,
        Unit.Count => 24,
        Unit.PricePerUnit => 40,                                                                 // 「£12.34」6 文字分
        Unit.Multiple => 36,                                                                     // 「×12.34」6 文字分
        _ => 24,
    };

    /// <summary>本体の表の値を文字にする。数の列は <see cref="Fmt.Of"/>（単位から）・文字の列はそのまま・その他の列は <see cref="CellView.Extra"/> に中身を持つ。</summary>
    public static TableSnapshot From(TableData data)
    {
        var cols = new List<ColumnSpec>(data.Columns.Count);
        bool firstText = true;
        foreach (var c in data.Columns)
        {
            double min = c.Kind switch
            {
                ColumnKind.Number => MinWidthOf(c.Unit ?? Unit.Count),
                ColumnKind.Text => firstText ? 110 : 24,   // 最初の文字の列（名前）は潰さない（2026-11-11 作者指摘「国名がつぶれている」）
                _ => 24,
            };
            // 最初の文字の列（名前）は残りの幅を取らない（数の列を直後に寄せる・A8）。長い名前は MaxTextWidth で省略記号。2 つ目以降の文字の列は長い名前で他を圧迫しない（末尾を省略記号）。
            double max = c.Kind == ColumnKind.Text ? (firstText ? TableView.MaxTextWidth : LaterTextMaxWidth) : double.PositiveInfinity;
            if (c.Kind == ColumnKind.Text) firstText = false;
            cols.Add(new ColumnSpec(c.Key, c.Name, c.Kind, c.Unit, min, max));
        }
        var rows = new List<RowView>(data.Rows.Count);
        foreach (var r in data.Rows)
        {
            var cells = new CellView[cols.Count];
            for (int i = 0; i < cells.Length; i++)
            {
                object? v = i < r.Cells.Count ? r.Cells[i] : null;
                cells[i] = v switch
                {
                    NumberCell { Blank: true } => new CellView("", double.NaN),
                    NumberCell n => new CellView(Fmt.Of(cols[i].Unit ?? Unit.Count, n.Value), n.Value, null, n.Tip, n.Ink),
                    TextCell tc => new CellView(tc.Text, double.NaN, null, tc.Tip, null, tc.Swatch, tc.BadgeFill),
                    string s => new CellView(s, double.NaN),
                    StageCell st => new CellView(st.Current - st.LevelBase >= 0 && st.Current - st.LevelBase < st.Labels.Count ? st.Labels[st.Current - st.LevelBase] : "", st.Current, st),
                    VerbCell vb => new CellView(vb.Name, double.NaN, vb),
                    BarCell bc => new CellView("", bc.Parts.Sum(p => double.IsFinite(p.Value) ? p.Value : 0), bc),
                    ShareCell sh => new CellView(string.Join(" ", sh.Parts.Select(p => $"{p.Name} {Fmt.Of(Unit.Share, p.Share)}")), sh.Parts.Count > 0 ? sh.Parts[0].Share : double.NaN, sh),
                    _ => new CellView("", double.NaN),
                };
            }
            rows.Add(new RowView(r.Key, r.Name, r.Group, cells, r.Tip, r.Emphasis, r.GroupTip));
        }
        return new TableSnapshot(data.Key, data.Name, cols, rows, data.Page);
    }

    /// <summary>並べ替えを掛けた行（表の描き方が使う）。<paramref name="sortColumn"/> が負なら本体の並びのまま。数の列は数で・他は文字で、同値は元の並びのまま。</summary>
    public IReadOnlyList<RowView> View(int sortColumn, bool descending)
    {
        if (sortColumn >= 0 && sortColumn < Columns.Count)
        {
            int ci = sortColumn;
            bool numeric = Columns[ci].Kind is ColumnKind.Number or ColumnKind.Stage;
            var rows = Rows.ToList();
            var groupOrder = new Dictionary<string, int>();   // 群は本体の並び（最初に現れた順）のまま・群の中だけ並べ替える
            foreach (var r in rows) groupOrder.TryAdd(r.Group ?? "", groupOrder.Count);
            var list = rows.Select((r, i) => (r, i)).ToList();
            list.Sort((a, b) =>
            {
                int byGroup = groupOrder[a.r.Group ?? ""].CompareTo(groupOrder[b.r.Group ?? ""]);
                if (byGroup != 0) return byGroup;
                int c = numeric ? CompareNum(a.r.Cells[ci].Sort, b.r.Cells[ci].Sort, descending) : (descending ? -1 : 1) * string.CompareOrdinal(a.r.Cells[ci].Text, b.r.Cells[ci].Text);
                return c != 0 ? c : a.i.CompareTo(b.i);
            });
            return list.Select(t => t.r).ToList();
        }
        return Rows.ToList();
    }

    // 数でない値（NaN）は昇順でも降順でも常に末尾。比べは否定形で書く（NaN は大小の比べがすべて偽）。
    private static int CompareNum(double x, double y, bool descending)
    {
        bool nx = !(x > double.MinValue && x < double.MaxValue), ny = !(y > double.MinValue && y < double.MaxValue);
        if (nx || ny) return nx == ny ? 0 : nx ? 1 : -1;
        int c = x < y ? -1 : x > y ? 1 : 0;
        return descending ? -c : c;
    }
}
