using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;

namespace PriceOfBread.App.Controls;

/// <summary>
/// 長い表を横に何段も並べる入れ物（新聞の段組み）。幅に入る段の数（<see cref="BlockMinWidth"/> から決まる）だけ、
/// 表を群を割らずに高さがなるべく等しくなる所で分け（<see cref="TableSnapshot.SplitInto"/>）、同じ列の表を左から順に置く。
/// 幅が広いほど低くなる＝窓の層が「盤の高さに入る最小の幅」を選ぶと、表は流れない（作者の指示 2026-11-29「メニューは必ずスクロールが出ないようにする」）。
/// 並べ替えは表全体で 1 つ（どの段の見出しを押しても、表全体を並べ替えてから段に割り直す＝左の段の上から右の段の下へ順に続く）。
/// </summary>
public sealed class FlowTable : Panel
{
    public static readonly StyledProperty<TableSnapshot?> SnapshotProperty = AvaloniaProperty.Register<FlowTable, TableSnapshot?>(nameof(Snapshot));
    public static readonly StyledProperty<double> BlockMinWidthProperty = AvaloniaProperty.Register<FlowTable, double>(nameof(BlockMinWidth), 360);
    public static readonly StyledProperty<int> MaxBlocksProperty = AvaloniaProperty.Register<FlowTable, int>(nameof(MaxBlocks), 6);

    public TableSnapshot? Snapshot { get => GetValue(SnapshotProperty); set => SetValue(SnapshotProperty, value); }
    /// <summary>段 1 つの最小の幅（表の自然な幅＝名前と数の列が切れない幅）。</summary>
    public double BlockMinWidth { get => GetValue(BlockMinWidthProperty); set => SetValue(BlockMinWidthProperty, value); }
    public int MaxBlocks { get => GetValue(MaxBlocksProperty); set => SetValue(MaxBlocksProperty, value); }

    /// <summary>段の間の隙間。</summary>
    public const double Gap = 8;

    private int _blocks;               // いま割っている段の数（幅から決まる）
    private TableSnapshot? _split;     // 割った元の表（同じ表・同じ段の数なら割り直さない）
    private int _sortColumn = -1;      // 表全体の並べ替え（−1＝本体の並び）
    private bool _sortDescending;

    private void OnSortClicked(int column)
    {
        var cols = (Snapshot ?? TableSnapshot.Empty).Columns;
        if (column < 0 || column >= cols.Count) return;
        if (_sortColumn == column) _sortDescending = !_sortDescending;
        else { _sortColumn = column; _sortDescending = cols[column].Kind == PriceOfBread.SimCore.Display.ColumnKind.Number; }   // 数の列は大きい順から（TableView と同じ）
        _split = null;   // 割り直す
        InvalidateMeasure();
    }

    static FlowTable() => AffectsMeasure<FlowTable>(SnapshotProperty, BlockMinWidthProperty, MaxBlocksProperty);

    /// <summary>幅 <paramref name="width"/> に入る段の数。</summary>
    public int BlocksFor(double width)
    {
        if (!double.IsFinite(width)) return 1;
        int n = (int)Math.Floor((width + Gap) / (Math.Max(1, BlockMinWidth) + Gap));
        return Math.Clamp(n, 1, Math.Max(1, MaxBlocks));
    }

    private void Split(int blocks)
    {
        var snap = Snapshot ?? TableSnapshot.Empty;
        if (blocks == _blocks && ReferenceEquals(snap, _split)) return;
        _blocks = blocks; _split = snap;
        if (_sortColumn >= snap.Columns.Count) _sortColumn = -1;
        var sorted = _sortColumn >= 0 ? snap with { Rows = snap.View(_sortColumn, _sortDescending) } : snap;   // 表全体を並べ替えてから割る（群の中だけで並ぶ）
        var parts = sorted.SplitInto(blocks);
        // 段の部品は使い回す（行の部品を毎月作り直さない）
        while (Children.Count < parts.Count) Children.Add(new TableView { InnerScroll = true, SortClicked = OnSortClicked });
        while (Children.Count > parts.Count) Children.RemoveAt(Children.Count - 1);
        for (int i = 0; i < parts.Count; i++)
        {
            var tv = (TableView)Children[i];
            tv.HoldSort(_sortColumn, _sortDescending);   // 見出しの印（段の中の並びは割る前の並びと同じ）
            tv.Snapshot = parts[i];
        }
    }

    private double BlockWidth(double width) => Math.Max(0, (width - Gap * (_blocks - 1)) / Math.Max(1, _blocks));

    protected override Size MeasureOverride(Size available)
    {
        Split(BlocksFor(available.Width));
        double w = double.IsFinite(available.Width) ? available.Width : _blocks * BlockMinWidth + Gap * (_blocks - 1);
        double bw = BlockWidth(w), h = 0;
        foreach (var c in Children) { c.Measure(new Size(bw, available.Height)); h = Math.Max(h, c.DesiredSize.Height); }
        return new Size(double.IsFinite(available.Width) ? available.Width : w, h);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double bw = BlockWidth(finalSize.Width);
        for (int i = 0; i < Children.Count; i++) Children[i].Arrange(new Rect(i * (bw + Gap), 0, bw, finalSize.Height));
        return finalSize;
    }
}
