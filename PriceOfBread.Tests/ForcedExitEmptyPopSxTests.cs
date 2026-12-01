using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1480) 線 c160sx：住民 0 の州で兵の出口に行き先が無い片方向の錠（旗 ForcedExitToEmptyRecruitPop・Meritocracy.RouteViaPool の forced の段）の機構の試験。
/// 事前登録 measurements/m1480_20261130_prereg_sx.txt の T6〜T11。盤面＝英仏の英（1 四半期の後）の首都。兵以外の POP を手で大きさ 0 に置き、兵の POP を手で置く。
/// Meritocracy.Step を 1 回。期待の流れ 2.5（千人）は手で書いた数＝職探しの率 0.025／四半期×失業の比 1×兵 100（率の既定は前提として確かめる）。
/// </summary>
public class ForcedExitEmptyPopSxTests
{
    const ulong Seed = 1789UL;
    const double Flow = 2.5;   // 0.025×1×100（手で書いた数）

    sealed record Board(MultiNationSim Sim, World W, Region R, Coefficients C, Pop Soldier, Pop A, Pop B);

    /// <summary>首都：兵以外の POP は全て大きさ 0（所得 0・失業 0）。兵は soldierSize・所得 0・失業の比（瞬間と EMA）u。war＝英仏を戦時に置く（:61〜:68 の平時の解隊を足さない）。</summary>
    static Board Make(double flag, double soldierSize, double u, bool war)
    {
        var sim = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス")], seed: Seed, coef: new Coefficients()) { DiplomacyFrozen = true };
        sim.StepQuarter();
        var w = sim.Nations[0].World; var r = w.Region; var c = w.Coef;
        c.ForcedExitToEmptyRecruitPop = flag;
        c.SerfGateCoversPool = 0;   // 農奴の移動の門を外す（送った人数＝流れ）
        if (war) sim.Diplomacy.Wars.Add(new War { A = w.SelfPower!, B = sim.Nations[1].World.SelfPower! });
        Pop? s = null, a = null, b = null;
        foreach (var p in r.Pops)
        {
            if (p.IsSoldier) { s ??= p; continue; }
            p.Size = 0; p.EarnedPerMonth = new MoneyPerMonth(0); p.UnemploymentRate = new Share(0); p.UnemploymentEma = new Share(0);
            if (p.ClassId == c.SoldierRecruitClassA) a ??= p;
            else if (p.ClassId == c.SoldierRecruitClassB) b ??= p;
        }
        Assert.True(s is not null && a is not null && b is not null, "前提：首都に兵・徴募の階級 A・B の POP");
        s!.Size = soldierSize; s.EarnedPerMonth = new MoneyPerMonth(0);
        s.UnemploymentRate = new Share(u); s.UnemploymentEma = new Share(u);
        Assert.Equal(war, w.AtWarNow);
        return new Board(sim, w, r, c, s, a!, b!);
    }

    static double PopSum(Region r) { double t = 0; foreach (var p in r.Pops) t += p.Size; return t; }
    static double SavSum(Region r) { double t = 0; foreach (var p in r.Pops) t += p.Savings.Value; return t; }

    /// <summary>Step を 1 回。戻り値＝兵の減り・州の人口の差・貯蓄の差。</summary>
    static (double Lost, double PopDiff, double SavDiff) Step(Board b)
    {
        double s0 = b.Soldier.Size, pop0 = PopSum(b.R), sav0 = SavSum(b.R);
        Meritocracy.Step(b.W, b.C);
        return (s0 - b.Soldier.Size, PopSum(b.R) - pop0, SavSum(b.R) - sav0);
    }

    static void AssertConserved(Board b, (double Lost, double PopDiff, double SavDiff) x)
    {
        Assert.True(Math.Abs(x.PopDiff) <= 1e-9, $"州の人口が保存されない（差 {x.PopDiff:R}）");
        Assert.True(Math.Abs(x.SavDiff) <= 1e-9 * Math.Max(1.0, Math.Abs(SavSum(b.R))), $"州の貯蓄が保存されない（差 {x.SavDiff:R}）");
    }

    [Fact]
    public void T6_住民0の州で兵の出口が徴募の階級Aの大きさ0のPOPへ開き人と貯蓄は保存()
    {
        var b = Make(1, 100, 1, war: true);
        Assert.Equal(0.025, b.C.JobSearchRatePerQuarter.Value);   // 前提：手で書いた流れ 2.5 の率
        var x = Step(b);
        Assert.True(Math.Abs(x.Lost - Flow) <= 1e-9, $"兵の減り {x.Lost:R} が手の流れ {Flow} と違う");
        Assert.True(Math.Abs(b.A.Size - x.Lost) <= 1e-9, $"徴募の階級 A の POP の増え {b.A.Size:R} が兵の減り {x.Lost:R} と違う");
        Assert.Equal(0.0, b.B.Size);
        AssertConserved(b, x);
    }

    [Fact]
    public void T7_候補がある州は今と同じで大きさ0のAへ流れない()
    {
        var b = Make(1, 100, 1, war: true);
        b.B.Size = 50;                                          // 大きさ＞0 の候補（所得 0・失業 0）
        b.A.EarnedPerMonth = new MoneyPerMonth(1.0);            // 効かない仕掛け（反証の低 1）：源が兵なので JobIncome は perWorker 枝＝大きさ 0 の A は inc 0。大きさ 0 を輪で競わせる形（μ10）が赤になるのは、inc がどれも 0 の時に添字の順で A が先に選ばれるため
        var x = Step(b);
        Assert.True(Math.Abs(x.Lost - Flow) <= 1e-9, $"兵の減り {x.Lost:R} が手の流れ {Flow} と違う");
        Assert.True(b.A.Size <= 1e-12, $"候補がある州で大きさ 0 の A へ流れた（{b.A.Size:R}）");
        AssertConserved(b, x);
    }

    [Fact]
    public void T8_旗0ではT6の盤面で兵は動かない()
    {
        var b = Make(0, 100, 1, war: true);
        var x = Step(b);
        Assert.Equal(0.0, x.Lost);
        Assert.Equal(0.0, b.A.Size);
        Assert.Equal(0.0, b.B.Size);
    }

    [Theory]
    [InlineData(1.0)]
    [InlineData(0.0)]
    public void T9_平時の解隊の源でも旗1でAへ旗0で動かない(double flag)
    {
        var b = Make(flag, 1000, 0, war: false);
        double seatsNat = Military.EstablishmentOf(b.W, b.C, out double natMan);
        double seatsR = natMan > 1e-9 ? seatsNat * (Military.RegionManpower(b.R, b.C) / natMan) : 0;
        Assert.True(b.Soldier.Size > seatsR + 1, $"前提：兵 {b.Soldier.Size} が州の席 {seatsR:R} を超える");
        var x = Step(b);
        if (flag > 0)
        {
            Assert.True(x.Lost > 1e-6, $"平時の解隊が出ない（兵の減り {x.Lost:R}）");
            Assert.True(x.Lost <= 1000 - seatsR + 1e-9, $"席を超えた分より多く出た（{x.Lost:R}・席 {seatsR:R}）");
            Assert.True(Math.Abs(b.A.Size - x.Lost) <= 1e-9, $"A の増え {b.A.Size:R} が兵の減り {x.Lost:R} と違う");
            Assert.Equal(0.0, b.B.Size);
            AssertConserved(b, x);
        }
        else
        {
            Assert.Equal(0.0, x.Lost);
            Assert.Equal(0.0, b.A.Size);
        }
    }

    [Fact]
    public void T10_Aが無くBだけの州はBへ()
    {
        var b = Make(1, 100, 1, war: true);
        b.C.SoldierRecruitClassA = 999;                         // 州に無い階級＝A が無い
        var x = Step(b);
        Assert.True(Math.Abs(x.Lost - Flow) <= 1e-9, $"兵の減り {x.Lost:R} が手の流れ {Flow} と違う");
        Assert.True(Math.Abs(b.B.Size - x.Lost) <= 1e-9, $"B の増え {b.B.Size:R} が兵の減り {x.Lost:R} と違う");
        Assert.Equal(0.0, b.A.Size);
        AssertConserved(b, x);
    }

    [Fact]
    public void T11_閉じたAは行き先にならずBへ()
    {
        var b = Make(1, 100, 1, war: true);
        b.A.Closed = true;
        var x = Step(b);
        Assert.True(Math.Abs(x.Lost - Flow) <= 1e-9, $"兵の減り {x.Lost:R} が手の流れ {Flow} と違う");
        Assert.True(Math.Abs(b.B.Size - x.Lost) <= 1e-9, $"B の増え {b.B.Size:R} が兵の減り {x.Lost:R} と違う");
        Assert.Equal(0.0, b.A.Size);
        AssertConserved(b, x);
    }

    /// <summary>(1490) c162sx 項 1b：B の側（T10・T11 の盤面）の旗 0 の対照。焼き込みの前に両側を確かめるための行＝旗の焼き込みのコミットで消す。</summary>
    [Theory]
    [InlineData(false)]   // T10 の盤面（A が無い）
    [InlineData(true)]    // T11 の盤面（A が閉じた）
    public void T12_旗0ではT10とT11の盤面で兵は動かない(bool closedA)
    {
        var b = Make(0, 100, 1, war: true);
        if (closedA) b.A.Closed = true; else b.C.SoldierRecruitClassA = 999;
        var x = Step(b);
        Assert.Equal(0.0, x.Lost);
        Assert.Equal(0.0, b.A.Size);
        Assert.Equal(0.0, b.B.Size);
    }
}
