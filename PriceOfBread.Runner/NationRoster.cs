using System.Collections.Generic;
using PriceOfBread.SimCore;

namespace PriceOfBread.Runner;

/// <summary>(2215) 道具が国を引く口。国は併合で <see cref="MultiNationSim.Nations"/> から消え、後ろの国の添字が 1 つずつ前へずれる＝開始時の添字を前回の値の鍵にすると、
/// 消えた国より後ろでは隣の国と比べて偽の政変・法律の行が出る。ここは開始時の国を個体（参照）で持ち、前回の値の配列は〈この並びの序数〉で引く。
/// 消えた国は比べない。建国した国は並びの末尾へ足すが、比べの対象（<see cref="StartCount"/>）には入れない（今の規約＝開始時の集合の外は数えない）。</summary>
internal sealed class NationRoster
{
    private readonly List<Simulation> _all;
    public int StartCount { get; }
    public NationRoster(IEnumerable<Simulation> start) { _all = new List<Simulation>(start); StartCount = _all.Count; }
    public Simulation At(int i) => _all[i];
    public int Count => _all.Count;
    public void AddBorn(Simulation n) { if (!_all.Contains(n)) _all.Add(n); }
    public int IndexOf(Simulation n) => _all.IndexOf(n);
    public bool Alive(int i, List<Simulation> now) => now.Contains(_all[i]);
    public string Name(int i) { var w = _all[i].World; return w.SelfPower?.Name ?? w.Region.Name; }

    /// <summary>開始時の国のうち今も居る国だけ、前回の政体と比べて変わった数を返し、前回の値を更新する（politics-ablation の数え方）。</summary>
    public int CountPolityChanges(List<Simulation> now, Polity[] prev)
    {
        int coups = 0;
        for (int i = 0; i < StartCount; i++)
        {
            if (!Alive(i, now)) continue;
            var p = _all[i].World.Polity;
            if (p != prev[i]) { coups++; prev[i] = p; }
        }
        return coups;
    }
}
