using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (700) 線 prd1：組合の合法度の関数化（<see cref="Politics.UnionLegality"/>）と影の列 <c>prds_s</c>（<see cref="Instruments.PrdsShadow"/>・社会主義の重みの一部を抑圧×闘争度で共産主義へ移す式の影）の番人。
/// 恒等の線＝世界の思想の重みには何も書かない。式は設計書 docs/202610/20261030/20261030_社会主義と共産主義の重み_設計.md の 2-1（t＝eraComm·repress·mil·r[5]）。
/// ①合法度の表（容認 1・統制 0.5・非合法 0）が旧の switch と全ビットで合い、動員の測定（MeasureMobilization）が表の値に比例して動く。
/// ②影の式の性質（設計書 2-2・3-3 の G0）：eraComm＝0・組合容認・mil＝NaN で t＝0・t ≦ mil·r[5]・r を書かない（(702) 合流：〈和の保存〉はテストが自分で作った複製の和で本体を見ていない＝主張から外した）・主軸が変わるのは社会主義→共産主義の移し替えの向きだけ。
/// ③短い走行で、影の列を出しても IdeologyShares が全ビットで変わらず、行の形（見出し・抑圧が組合法の表と合う・今の式の共産主義の主軸が世界の POP の数え直しに合う・影は今以上）が正しい。
/// ④(708) prd2：影の N（運動体のセルの足切り 1% を写した列）。セルの数え方 <see cref="Instruments.PrdsCount"/> を手計算の表で確かめ、走行の行の「今の主軸」の列（…Real）が
/// 本体の <see cref="FactionSnapshot.ComputeClusters"/>（別の経路）の数え直しと一致し、影は今以上（共産主義のセルの数・最大の規模）であることを見る。
/// 期待値は本体と別の出所（手計算の表・設計書の数値例・世界の POP の数え直し）で作る。
/// </summary>
[Collection("Instruments")]
public class PrdsShadowTests
{
    [Fact]
    public void 組合の合法度は旧の表と全ビットで合い_抑圧は補数()
    {
        // 旧の switch（Politics.MeasureMobilization の組合の動員にあった式）を手で写した期待値
        double Old(LaborUnionLaw l) => l switch { LaborUnionLaw.Tolerated => 1.0, LaborUnionLaw.Controlled => 0.5, _ => 0.0 };
        foreach (var l in new[] { LaborUnionLaw.Illegal, LaborUnionLaw.Controlled, LaborUnionLaw.Tolerated, (LaborUnionLaw)7 })
        {
            Assert.Equal(BitConverter.DoubleToInt64Bits(Old(l)), BitConverter.DoubleToInt64Bits(Politics.UnionLegality(l)));
            Assert.Equal(1.0 - Old(l), 1.0 - Politics.UnionLegality(l));
        }
        Assert.Equal(1.0, Politics.UnionLegality(LaborUnionLaw.Tolerated));
        Assert.Equal(0.5, Politics.UnionLegality(LaborUnionLaw.Controlled));
        Assert.Equal(0.0, Politics.UnionLegality(LaborUnionLaw.Illegal));
    }

    [Fact]
    public void 動員の測定の組合の項は合法度に比例する()
    {
        var sim = MakeSim(1789UL); sim.StartWarmup(); sim.StepQuarter();   // 意識のある大衆 POP が居る世界（単国の盤面は意識 0 で組合の項が空振りする）
        var w = sim.Nations[0].World;
        var c = w.Coef;
        Assert.True(c.UnionMobilization > 0, "前提：組合の動員の係数が正");
        double Reformist(LaborUnionLaw l) { w.LaborUnion = l; Politics.MeasureMobilization(w, c); return w.ReformistPower; }
        double ill = Reformist(LaborUnionLaw.Illegal), ctl = Reformist(LaborUnionLaw.Controlled), tol = Reformist(LaborUnionLaw.Tolerated);
        Assert.True(tol > ill, "容認の動員が非合法より大きくない＝組合の項が働いていない（対照）");
        // 差は合法度に比例する（統制 0.5・容認 1.0）。期待値は表から作らず、容認の差の半分が統制の差に合うかで見る
        Assert.True(Math.Abs((ctl - ill) * 2 - (tol - ill)) <= 1e-9 * Math.Max(1.0, Math.Abs(tol - ill)), $"統制の差 {(ctl - ill)} が容認の差 {(tol - ill)} の半分でない");
    }

    private static MultiNationSim MakeSim(ulong seed)
        => new([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria()], seed, _ => new UtilityAgent());


}
