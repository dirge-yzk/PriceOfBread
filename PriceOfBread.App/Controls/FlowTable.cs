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
/// 段は 1 つずつ並べ替えられる（見出しを押すとその段の中だけで並ぶ）。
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
        var parts = snap.SplitInto(blocks);
        // 段の部品は使い回す（並べ替えの状態と行の部品を毎月作り直さない）
        while (Children.Count < parts.Count) Children.Add(new TableView { InnerScroll = true });
        while (Children.Count > parts.Count) Children.RemoveAt(Children.Count - 1);
        for (int i = 0; i < parts.Count; i++) ((TableView)Children[i]).Snapshot = parts[i];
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
