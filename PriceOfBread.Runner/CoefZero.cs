using System.Collections.Generic;
using PriceOfBread.SimCore;

namespace PriceOfBread.Runner;

/// <summary>調べ物の道具（年代記の --zero・政治アブレーション）が係数を 0 にする 1 本。国ごとの係数だけでなく、外交・市場・貿易が読む世界の段の係数（<see cref="MultiNationSim.Coef"/>＝国とは別の個体）にも書く。
/// 同じ個体は 1 度だけ書く。構築の間に読まれた値（植民地の州への昇格など）は、構築の後に書くので変わらない。</summary>
internal static class CoefZero
{
    internal static List<(Coefficients C, object Old)> Apply(MultiNationSim sim, string name)
    {
        var fi = Field(name);
        var saved = new List<(Coefficients C, object Old)>();
        void Zero(Coefficients? co)
        {
            if (co is null || saved.Exists(x => ReferenceEquals(x.C, co))) return;
            saved.Add((co, fi.GetValue(co)!));
            fi.SetValue(co, UnitValues.FromDouble(fi.FieldType, 0.0));
        }
        foreach (var n in sim.Nations) Zero(n.World.Coef);
        Zero(sim.Coef);
        return saved;
    }

    internal static void Restore(string name, List<(Coefficients C, object Old)> saved)
    {
        var fi = Field(name);
        foreach (var (co, v) in saved) fi.SetValue(co, v);
    }

    private static System.Reflection.FieldInfo Field(string name) => typeof(Coefficients).GetField(name) ?? throw new System.InvalidOperationException($"係数 {name} が見つからない");
}
