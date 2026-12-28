using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (520) 交渉の取り分（旗 UnionBargaining）と (529) 産地の地代の取り分の番人（事前登録 measurements/sb520_20261024_prereg.txt [5]）。
/// 期待値は式の出所と別に手で作る（FranchiseVoice の値は参政権を Universal にして 1.0 と置く＝関数を呼び返さない）。
/// 双子シム（同シードの決定論で同一状態）で 1 か月だけ EconomyStep.Run を直接呼び、旗の有無で所得の分け方の差だけを見る。
/// </summary>
public class SbBargainTests
{
    private static Simulation Warm()
    {
        var cfg = NationConfig.Russia().ShallowClone(); cfg.LandOwnership = null;   // ★(978) 土地の持ち分のデータの有無に依らず同じ盤面（データ無し）にする（★(914) の型・露の 5 枠の国家の枠は地代の一部を国庫へ移す＝所得の合計の保存の前提が盤面で変わる）
        var sim = new Simulation(cfg.ToScenario(41), new NullAgent());
        Assert.DoesNotContain(sim.World.Regions.SelectMany(r => r.Producers), p => p.LandShares is not null);   // 対照：盤面に欄が無い
        sim.Run(20);
        return sim;
    }

    /// <summary>州の大衆の束の全員を結束した運動体 1 つに入れる（Size＝大衆の人口・結束 coh）＝κ＝coh。</summary>
    private static void Organize(Simulation sim, double coh, double militancy)
    {
        var w = sim.World; var r = w.Region;
        double mass = 0;
        foreach (var p in r.Pops) { if (PolicyPreferences.BlocOf(p) == 2) mass += p.Size; p.Militancy = militancy; p.UnemploymentRate = new Share(0); }
        w.Factions.Clear();
        w.Factions.Add(new FactionState { Region = r, Bloc = 2, Ideo = 0, Size = mass, AvgMilitancy = militancy, Cohesion = coh });
    }

    private static double[] Month(Simulation sim, LaborUnionLaw law, Suffrage suff)
    {
        var w = sim.World; var r = w.Region;
        w.LaborUnion = law; w.Suffrage = suff;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        var e = new double[r.Pops.Count * 2];
        for (int i = 0; i < r.Pops.Count; i++) { e[2 * i] = r.Pops[i].EarnedPerMonth.Value; e[2 * i + 1] = r.Pops[i].LandRentPerMonth.Value; }
        return e;
    }

    private static (double[] Off, double[] On) Twin(LaborUnionLaw law, Suffrage suff, double coh, double mil, Action<Simulation>? prep = null)
    {
        var off = Warm(); var on = Warm();
        // (1664) 旗 UnionBargaining を焼き込んだので、〈交渉の取り分が無い側〉は結束 0 の運動体（κ＝0＝取り分の対象が無い）で置く。罷業の力に効く militancy は両側で同じ。
        Organize(off, 0.0, mil); Organize(on, coh, mil);
        foreach (var s in new[] { off, on }) prep?.Invoke(s);
        var a = Month(off, law, suff);
        var b = Month(on, law, suff);
        return (a, b);
    }

    private static double Total(double[] e) { double t = 0; for (int i = 0; i < e.Length; i += 2) t += e[i]; return t; }

    [Fact]
    public void 禁止の国では運動体が強くても所得の分け方は運動体が無い場合と全く同じ()   // U1
    {
        var (off, on) = Twin(LaborUnionLaw.Illegal, Suffrage.Universal, 1.0, 0.5);
        Assert.Equal(off.Length, on.Length);
        for (int i = 0; i < off.Length; i++) Assert.Equal(BitConverter.DoubleToInt64Bits(off[i]), BitConverter.DoubleToInt64Bits(on[i]));
    }

    [Fact]
    public void 容認の国では持ち主の取り分が減って労働者へ移り所得の合計は変わらない()   // U2・U3
    {
        var (off, on) = Twin(LaborUnionLaw.Tolerated, Suffrage.Universal, 1.0, 0.5);
        var w = Warm().World;
        int lp = -1, op = -1;
        foreach (var p in w.Region.Producers) if (p.BuysLabor && !p.IsRgo) { lp = p.LaborPopIndex; op = p.OwnerPopIndex; break; }
        Assert.True(lp >= 0 && op >= 0 && lp != op, "前提が崩れた：工場の担い手と持ち主が見つからない");
        double gain = on[2 * lp] - off[2 * lp], loss = off[2 * op] - on[2 * op];
        Assert.True(gain > 0, $"門は緑だが働かない：容認の国で労働者の所得が増えない（{gain}）");
        Assert.True(loss > 0, $"持ち主の所得が減らない（{loss}）");
        Assert.Equal(Total(off), Total(on), 6);   // 保存：所得の合計は不変（相対 1e-9 に相当する桁）
        Assert.True(Math.Abs(gain - loss) <= 1e-9 * Math.Max(1.0, Math.Abs(gain)), $"労働者の増え {gain} と持ち主の減り {loss} が一致しない");
    }

    [Fact]
    public void 統制は罷業の力が無く票があるときだけ正で容認より小さい()   // U5
    {
        var (offC0, onC0) = Twin(LaborUnionLaw.Controlled, Suffrage.None, 1.0, 0.5);
        Assert.Equal(Total(offC0), Total(onC0), 6);
        // 票が無い統制の国：V_w＝0（罷業の力は容認だけ）→ β＝0 → 所得は運動体が無い場合と同じ
        for (int i = 0; i < offC0.Length; i++) Assert.Equal(BitConverter.DoubleToInt64Bits(offC0[i]), BitConverter.DoubleToInt64Bits(onC0[i]));
        var (offC, onC) = Twin(LaborUnionLaw.Controlled, Suffrage.Universal, 1.0, 0.5);
        var (offT, onT) = Twin(LaborUnionLaw.Tolerated, Suffrage.Universal, 1.0, 0.5);
        var w = Warm().World;
        int lp = -1;
        foreach (var p in w.Region.Producers) if (p.BuysLabor && !p.IsRgo) { lp = p.LaborPopIndex; break; }
        double gC = onC[2 * lp] - offC[2 * lp], gT = onT[2 * lp] - offT[2 * lp];
        Assert.True(gC > 0, $"票のある統制の国で上乗せが無い（{gC}）");
        Assert.True(gT > gC, $"容認の上乗せ {gT} が統制 {gC} より大きくない（罷業の力の差）");
    }

    [Fact]
    public void 組合の産出の乗数も罷業の乗数も無い()   // U6（(1849) 罷業の乗数を消した＝台帳 A079）
    {
        double[] Caps(LaborUnionLaw law, double? militancy = null)
        {
            var sim = Warm(); var w = sim.World; var r = w.Region;
            w.LaborUnion = law;
            if (militancy is { } m) foreach (var p in r.Pops) p.Militancy = m;
            EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
            return r.Producers.Where(p => p.GoodId == Catalog.LaborId || p.BuysLabor && !p.IsRgo).Select(p => p.Capacity).ToArray();
        }
        var ill = Caps(LaborUnionLaw.Illegal);
        Assert.True(ill.Count(x => x > 0) >= 3, "前提：能力の立つ行が少ない");
        Assert.Equal(ill, Caps(LaborUnionLaw.Tolerated));                       // 組合の産出の乗数は無い（(1664) で消した）
        Assert.Equal(ill, Caps(LaborUnionLaw.Controlled));
        Assert.Equal(ill, Caps(LaborUnionLaw.Tolerated, 0.8));                  // 罷業の乗数も無い（闘争度が高くても組合を認めた国の能力は同じ）
    }

    [Fact]
    public void ベータの式は手で作った値と一致し平均以下の工場には上乗せが無い()
    {
        var sim = Warm(); var w = sim.World; var r = w.Region;
        w.LaborUnion = LaborUnionLaw.Tolerated; w.Suffrage = Suffrage.Universal;   // 票の声は 1.0（Universal では女性比の欠けが無い）
        int lp = -1, op = -1;
        foreach (var p in r.Producers) if (p.BuysLabor && !p.IsRgo) { lp = p.LaborPopIndex; op = p.OwnerPopIndex; break; }
        r.Pops[lp].Militancy = 0.3; r.Pops[lp].UnemploymentRate = new Share(0.2);
        // 手計算：V_w＝1.0・V_o＝1.0（持ち主が近代エリートでも大衆でも旧支配層でも Universal では 1.0）・S票＝0.5・m＝0.3（容認）→ S＝1−(1−0.5)(1−0.3)＝0.65・κ＝0.5・U＝0.2
        double beta = 0.5 * (1 - 0.2) * 0.65;
        var f = new Producer { BuysLabor = true, IsRgo = false, LaborPopIndex = lp, OwnerPopIndex = op, HeadsLastMonth = 10 };
        var c = new UnionBargaining.Ctx { LastLp = -1, LastOp = -1, Kappa = 0.5, AvgVaPerHead = 4, Strike = true, Any = true };
        var o = UnionBargaining.Transfer(ref c, w, r, f, 0, 100, 1000);   // a＝10・ā＝4・超過＝6・頭数 10
        Assert.True(o.Eligible);
        Assert.Equal(beta, o.Beta, 12);
        Assert.Equal(beta * 6 * 10, o.Transfer, 9);
        // 平均以下の工場：上乗せ 0
        var o2 = UnionBargaining.Transfer(ref c, w, r, f, 0, 30, 1000);   // a＝3＜ā
        Assert.True(o2.Eligible); Assert.Equal(0.0, o2.Transfer);
        // 守り：取り分を超えない
        var o3 = UnionBargaining.Transfer(ref c, w, r, f, 0, 100, 1.0);
        Assert.Equal(1.0, o3.Transfer, 12); Assert.True(o3.Guarded);
        // 眠った工場・付加価値が負の工場・頭数が無い工場は適格でない
        Assert.False(UnionBargaining.Transfer(ref c, w, r, f, 1, 100, 1000).Eligible);
        Assert.False(UnionBargaining.Transfer(ref c, w, r, f, 0, -5, 1000).Eligible);
        f.HeadsLastMonth = 0;
        Assert.False(UnionBargaining.Transfer(ref c, w, r, f, 0, 100, 1000).Eligible);
    }

    [Fact]
    public void 前走査の平均は頭数加重で眠った生産者と赤字の工場を除く()
    {
        var sim = Warm(); var w = sim.World; var r = w.Region;
        int np = r.Producers.Count;
        var sleep = new byte[np]; Array.Fill(sleep, (byte)1);
        var produced = new double[Catalog.Goods.Length]; var revenue = new double[Catalog.Goods.Length]; var inCost = new double[np]; var made = new double[np];   // (2061) c303lb 作り手ごとのその月に作った量（Prepare の比の分子・計画と同じ 1.0）
        var picks = new List<int>(); var seen = new HashSet<int>();
        for (int i = 0; i < np && picks.Count < 4; i++)
        {
            var p = r.Producers[i];
            if (p.BuysLabor && !p.IsRgo && seen.Add(p.GoodId)) picks.Add(i);
        }
        Assert.True(picks.Count == 4, "前提が崩れた：財の違う工場が 4 つ無い");
        // 工場 0：売上 100・投入 20・頭数 4（付加価値 80）／工場 1：売上 60・投入 10・頭数 1（付加価値 50）／工場 2：赤字（付加価値 −5）／工場 3：眠っている（付加価値 900・頭数 9）
        double[] rev = [100, 60, 10, 1000], ic = [20, 10, 15, 100], hd = [4, 1, 2, 9];
        for (int k = 0; k < 4; k++)
        {
            var p = r.Producers[picks[k]]; int gi = p.GoodId;
            p.Output = 1.0; p.HeadsLastMonth = hd[k]; produced[gi] = 1.0; made[picks[k]] = 1.0; revenue[gi] = rev[k]; inCost[picks[k]] = ic[k];
            sleep[picks[k]] = (byte)(k == 3 ? 1 : 0);
        }
        var c = UnionBargaining.Prepare(w, r, np, sleep, made, produced, revenue, inCost);
        Assert.True(c.Any);
        Assert.Equal((80.0 + 50.0) / (4.0 + 1.0), c.AvgVaPerHead, 12);   // 頭数加重＝Σ付加価値÷Σ頭数（単純平均 (20+50)/2 = 35 ではない）
    }

    /// <summary>水道局は交渉に入らない：付加価値も頭数（州の工場労働者の全員）も大きい水道局を足しても、州の平均と工場の移りは 1 ビットも動かず、水道局の移りは無い。壊し方：Prepare と IsEligible を〈労働を買う・産地でない〉へ戻す。</summary>
    [Fact]
    public void 水道局が在っても無くても工場の州の平均と移りは同じ()
    {
        var sim = Warm(); var w = sim.World; var r = w.Region; w.LaborUnion = LaborUnionLaw.Tolerated; w.Suffrage = Suffrage.Universal; Organize(sim, 0.5, 0.5);
        int np = r.Producers.Count, water = r.Producers.FindIndex(p => p.GoodId == Catalog.InfrastructureId);
        Assert.True(water >= 0 && r.Producers[water].BuysLabor && !r.Producers[water].IsRgo, "前提が崩れた：労働を買う水道局が無い");
        var off = new byte[np]; Array.Fill(off, (byte)1);
        var made = new double[np]; var sum = new double[Catalog.Goods.Length]; var revenue = new double[Catalog.Goods.Length]; var cost = new double[np];
        var picks = new List<int>(); var seen = new HashSet<int>();
        for (int i = 0; i < np && picks.Count < 2; i++) if (r.Producers[i].BuysLabor && !r.Producers[i].IsRgo && i != water && seen.Add(r.Producers[i].GoodId)) picks.Add(i);
        void Put(int i, double rev, double inputs, double heads)
        {
            var p = r.Producers[i]; p.Output = 1; p.HeadsLastMonth = heads; p.SubsidyRate = new Share(0);
            made[i] = 1; sum[p.GoodId] = 1; revenue[p.GoodId] = rev; cost[i] = inputs; off[i] = 0;
        }
        (UnionBargaining.Ctx C, double Move) Read()
        {
            var c = UnionBargaining.Prepare(w, r, np, off, made, sum, revenue, cost);
            return (c, UnionBargaining.Transfer(ref c, w, r, r.Producers[picks[1]], 0, 50, 1e9).Transfer);
        }
        Put(picks[0], 100, 20, 4); Put(picks[1], 60, 10, 1);   // 付加価値 80・50、頭数 4・1 → 平均 26
        var without = Read();
        Put(water, 200, 30, 1000);   // 水道局を起こす：付加価値 170・頭数 1000（入れれば平均は 0.30）
        var with = Read();
        Assert.Equal(26.0, without.C.AvgVaPerHead, 12);
        Assert.True(without.Move > 0, "前提が崩れた：平均を超える工場から移りが無い");
        Assert.Equal(BitConverter.DoubleToInt64Bits(without.C.AvgVaPerHead), BitConverter.DoubleToInt64Bits(with.C.AvgVaPerHead));
        Assert.Equal(BitConverter.DoubleToInt64Bits(without.Move), BitConverter.DoubleToInt64Bits(with.Move));
        var x = with.C;
        Assert.False(UnionBargaining.Transfer(ref x, w, r, r.Producers[water], 0, 1e6, 1e9).Eligible);
    }

    [Fact]
    public void 作った量の和が0の財は分けが0で州の平均に入らず有限()   // (2158) c329ub
    {
        var sim = Warm(); var w = sim.World; var r = w.Region;
        int np = r.Producers.Count;
        var off = new byte[np]; Array.Fill(off, (byte)1);
        var produced = new double[Catalog.Goods.Length]; var revenue = new double[Catalog.Goods.Length]; var inCost = new double[np]; var made = new double[np];
        var picks = new List<int>(); var seen = new HashSet<int>();
        for (int i = 0; i < np && picks.Count < 3; i++)
        {
            var p = r.Producers[i];
            if (p.BuysLabor && !p.IsRgo && seen.Add(p.GoodId)) picks.Add(i);
        }
        Assert.True(picks.Count == 3, "前提が崩れた：財の違う工場が 3 つ無い");
        // 0＝普通の財（作った量 1・和 1・売上 100・投入 20・頭 4）／1＝和が 0 の財（作った量 1 だけ残る＝1÷0 の盤・売上 500・頭 1）／2＝和が 0 の財（作った量 0＝0÷0 の盤・売上 500・頭 1）
        double[] mk = [1.0, 1.0, 0.0], sm = [1.0, 0.0, 0.0], rev = [100, 500, 500], ic = [20, 0, 0], hd = [4, 1, 1];
        for (int k = 0; k < 3; k++)
        {
            var p = r.Producers[picks[k]]; int gi = p.GoodId;
            p.Output = 1.0; p.HeadsLastMonth = hd[k]; p.SubsidyRate = new Share(0.0);
            made[picks[k]] = mk[k]; produced[gi] = sm[k]; revenue[gi] = rev[k]; inCost[picks[k]] = ic[k]; off[picks[k]] = 0;
        }
        var c = UnionBargaining.Prepare(w, r, np, off, made, produced, revenue, inCost);
        // 手の期待（Prepare を呼ばない）：和が 0 の財の分けは 0＝売上 0・付加価値 0（適格でない）→ 平均は普通の財だけ (100−20)÷4
        double ShareOf(int k) => sm[k] > 0 ? mk[k] / sm[k] : 0.0;
        double sumVa = 0, sumH = 0;
        for (int k = 0; k < 3; k++) { double va = rev[k] * ShareOf(k) - ic[k]; if (va > 0) { sumVa += va; sumH += hd[k]; } }
        Assert.True(c.Any);
        Assert.True(double.IsFinite(c.AvgVaPerHead), $"平均が有限でない：{c.AvgVaPerHead}");
        Assert.Equal(80.0 / 4.0, sumVa / sumH, 12);   // 期待の側の自己点検
        Assert.Equal(BitConverter.DoubleToInt64Bits(sumVa / sumH), BitConverter.DoubleToInt64Bits(c.AvgVaPerHead));
    }

    [Fact]
    public void 大衆に票が付くとベータは上がる向き()   // U4（Census→AdultMale＝持ち主の声が既に 1 の段）
    {
        var sim = Warm(); var w = sim.World; var r = w.Region;
        w.LaborUnion = LaborUnionLaw.Controlled;   // 罷業の力を除いて票の声だけを見る
        int lp = -1, op = -1;
        foreach (var p in r.Producers) if (p.BuysLabor && !p.IsRgo) { lp = p.LaborPopIndex; op = p.OwnerPopIndex; break; }
        var f = new Producer { BuysLabor = true, IsRgo = false, LaborPopIndex = lp, OwnerPopIndex = op, HeadsLastMonth = 10 };
        w.Suffrage = Suffrage.Census;
        var c1 = new UnionBargaining.Ctx { LastLp = -1, LastOp = -1, Kappa = 0.5, AvgVaPerHead = 4, Strike = false, Any = true };
        double b1 = UnionBargaining.Transfer(ref c1, w, r, f, 0, 100, 1000).Beta;
        w.Suffrage = Suffrage.AdultMale;
        var c2 = new UnionBargaining.Ctx { LastLp = -1, LastOp = -1, Kappa = 0.5, AvgVaPerHead = 4, Strike = false, Any = true };
        double b2 = UnionBargaining.Transfer(ref c2, w, r, f, 0, 100, 1000).Beta;
        Assert.True(b2 > b1, $"大衆に票が付いても β が上がらない（{b1} → {b2}）");
    }

    [Fact]
    public void 男女の割合が同じなら参政権が上がってもSは下がらず票の無い容認ではSは闘争度そのもの()   // U4（追記 3 ⑴：和の形だと AdultMale→Universal で下がった）
    {
        var sim = Warm(); var w = sim.World; var r = w.Region;
        int lp = -1, op = -1;
        foreach (var p in r.Producers) if (p.BuysLabor && !p.IsRgo) { lp = p.LaborPopIndex; op = p.OwnerPopIndex; break; }
        Assert.True(lp >= 0 && op >= 0 && lp != op);
        // 前提を明示：2 つの層の大人の男女の割合は同じ。男子の普通選挙の票は男の人数なので、男の多い層（町へ出た工場労働者）は女にも票が付くと票の割合が下がる（0.507→0.5）＝段の効きでなく男女の偏りの分（下の試験〈男の多い労働者は…〉）。
        r.Pops[lp].SetAdultFemaleShare(0.5); r.Pops[op].SetAdultFemaleShare(0.5);
        foreach (double mil in new[] { 0.0, 0.3, 0.8 })
        {
            r.Pops[lp].Militancy = mil; r.Pops[lp].UnemploymentRate = new Share(0);
            var f = new Producer { BuysLabor = true, IsRgo = false, LaborPopIndex = lp, OwnerPopIndex = op, HeadsLastMonth = 10 };
            double prev = -1;
            foreach (var s in new[] { Suffrage.None, Suffrage.Census, Suffrage.AdultMale, Suffrage.Universal })
            {
                w.Suffrage = s;
                var c = new UnionBargaining.Ctx { LastLp = -1, LastOp = -1, Kappa = 0.5, AvgVaPerHead = 4, Strike = true, Any = true };
                double sNow = UnionBargaining.Transfer(ref c, w, r, f, 0, 100, 1000).S;
                Assert.True(sNow >= prev - 1e-12, $"闘争度 {mil}：参政権 {s} で S が下がった（{prev} → {sNow}）");
                if (s == Suffrage.None) Assert.Equal(mil, sNow, 12);   // 票の無い容認：S＝m（担い手に票が無く S票＝0）
                prev = sNow;
            }
        }
    }

    /// <summary>票は人数なので、労働者の側に男が多い町では、男子の普通選挙から男女の普通選挙へ進むと労働者の票の割合が下がり、S も下がる。女が多ければ逆（対照）。人数は 2 つの層とも 10・闘争度 0。</summary>
    [Theory]
    [InlineData(0.4, -1)] [InlineData(0.6, 1)] [InlineData(0.5, 0)]
    public void 男の多い労働者は女にも票が付くとSが下がる(double femaleOfWorkers, int sign)
    {
        var sim = Warm(); var w = sim.World; var r = w.Region;
        int lp = -1, op = -1;
        foreach (var p in r.Producers) if (p.BuysLabor && !p.IsRgo) { lp = p.LaborPopIndex; op = p.OwnerPopIndex; break; }
        r.Pops[lp].SetAdultFemaleShare(femaleOfWorkers); r.Pops[op].SetAdultFemaleShare(0.5);
        r.Pops[lp].Militancy = 0; r.Pops[lp].UnemploymentRate = new Share(0);
        var f = new Producer { BuysLabor = true, IsRgo = false, LaborPopIndex = lp, OwnerPopIndex = op, HeadsLastMonth = 10 };
        double S(Suffrage s)
        {
            w.Suffrage = s;
            var c = new UnionBargaining.Ctx { LastLp = -1, LastOp = -1, Kappa = 0.5, AvgVaPerHead = 4, Strike = true, Any = true };
            return UnionBargaining.Transfer(ref c, w, r, f, 0, 100, 1000).S;
        }
        double men = S(Suffrage.AdultMale), all = S(Suffrage.Universal);
        Assert.True(men > 0 && all > 0, $"盤：票の声が無い（{men}・{all}）");
        if (sign == 0) Assert.Equal(men, all, 12); else Assert.True(sign * (all - men) > 1e-4, $"女の割合 {femaleOfWorkers}：男だけ {men}・男女 {all}");
    }

    [Fact]
    public void 運動体が無い州は組織された割合が0でベータも0()
    {
        var sim = Warm(); var w = sim.World; var r = w.Region;
        w.Factions.Clear();
        Assert.Equal(0.0, UnionBargaining.Kappa(w, r));
        Organize(sim, 0.5, 0.3);
        double mass = 0; foreach (var p in r.Pops) if (PolicyPreferences.BlocOf(p) == 2) mass += p.Size;
        Assert.Equal(0.5, UnionBargaining.Kappa(w, r), 12);   // Size＝大衆の全員・結束 0.5
        // 別の束の運動体は数えない
        w.Factions[0].Bloc = 1;
        Assert.Equal(0.0, UnionBargaining.Kappa(w, r));
        Assert.True(mass > 0);
    }

    // ---------------------------------------------------------------- (529) 産地の取り分＝min(慣習のデータの取り分, 法の上限)
    // (520) の残りの道（旗 LandRentResidual＝取り分は法の上限そのもの）は (529) で撤回した。番人は撤回後の式そのものと、旧の形との差（上限が慣習より高い州）を手の値で守る。

    private static double[] MonthRent(Simulation sim)
    {
        var w = sim.World; var r = w.Region;
        w.LaborUnion = LaborUnionLaw.Illegal; w.Suffrage = Suffrage.None;
        EconomyStep.Run(r, w.Coef, 1.0, w.Bank, w);
        var e = new double[r.Pops.Count * 2];
        for (int i = 0; i < r.Pops.Count; i++) { e[2 * i] = r.Pops[i].EarnedPerMonth.Value; e[2 * i + 1] = r.Pops[i].LandRentPerMonth.Value; }
        return e;
    }

    /// <summary>双子：off は産地の取り分を shareOff（＝上限が慣習より高い州で (520) の残りの道が置いた取り分と同じ値）、on は shareOn（撤回後の慣習の取り分）に置く。</summary>
    private static (double[] Off, double[] On, int LaborIdx) TwinShare(double shareOff, double shareOn, double cap, bool landlord)
    {
        var off = Warm(); var on = Warm();
        foreach (var (s, share) in new[] { (off, shareOff), (on, shareOn) })
        {
            Organize(s, 0.0, 0.0);
            foreach (var p in s.World.Region.Producers) if (p.IsRgo) { p.RentShare = new Share(share); p.OwnerPopIndex = landlord ? 0 : p.LaborPopIndex; }
            s.World.Region.FarmRentCap = new Share(cap);
        }
        int laborIdx = -1; foreach (var p in on.World.Region.Producers) if (p.IsRgo) { laborIdx = p.LaborPopIndex; break; }
        Assert.True(on.World.Region.Producers.Count(p => p.IsRgo) >= 1, "対照：首都の州に産地が無い");   // ★(978) 対照の件数
        return (MonthRent(off), MonthRent(on), laborIdx);
    }

    [Fact]
    public void 産地の取り分は慣習の取り分と法の上限の小さい方で工場は上限に依らない()   // M1・M2
    {
        var sim = Warm(); var w = sim.World; var r = w.Region;
        Producer? rgo = null, fac = null;
        foreach (var p in r.Producers) { if (p.IsRgo && rgo is null) rgo = p; if (p.BuysLabor && !p.IsRgo && fac is null) fac = p; }
        Assert.True(rgo is not null && fac is not null);
        rgo!.RentShare = new Share(0.5);
        r.FarmRentCap = new Share(0.75);                                  // 農奴解放が限定的の国（日・墺・仏）：上限が慣習より高い
        Assert.Equal(0.5, EconomyStep.RentShareOf(rgo, r, w.Coef), 12);
        r.FarmRentCap = new Share(0.3);                                   // 土地改革が全面：上限が慣習より低い
        Assert.Equal(0.3, EconomyStep.RentShareOf(rgo, r, w.Coef), 12);
        rgo.RentShare = new Share(0.85);                                  // ロシア（農奴の現金の床 0.15 を引いた慣習）と未解放（上限 1.0）
        r.FarmRentCap = new Share(1.0);
        Assert.Equal(0.85, EconomyStep.RentShareOf(rgo, r, w.Coef), 12);
        double facShare = EconomyStep.RentShareOf(fac!, r, w.Coef);
        r.FarmRentCap = new Share(0.4);
        Assert.Equal(facShare, EconomyStep.RentShareOf(fac!, r, w.Coef), 12);   // 上限は産地だけを縛る
        // 土地が稀少でも取り分は動かない（弾力の項は (541) で消した）
        rgo.RentShare = new Share(0.5); r.FarmRentCap = new Share(0.6); r.ArableLand = 1.0;
        Assert.Equal(0.5, EconomyStep.RentShareOf(rgo, r, w.Coef), 12);
        // AI の土地改革の余地（SelfPlay）が読む生産者の RentShare は書き換わらない
        Assert.Equal(0.5, rgo.RentShare.Value, 12);
    }

    [Fact]
    public void 上限が慣習より高い領主と農民の州では耕す人の所得が増え領主の地代が減り合計は変わらない()   // M3
    {
        var (off, on, laborIdx) = TwinShare(1.0, 0.5, 1.0, landlord: true);
        Assert.Equal(Total(off), Total(on), 6);
        Assert.True(on[1] < off[1], $"領主の LandRent が減らない（{off[1]} → {on[1]}）");
        Assert.True(on[0] < off[0], "領主の所得が減らない");
        // 耕す人の POP（産地の LaborPopIndex）の所得の増え＝領主の地代の減り（rent+wages=付加価値の保存・(1.0−0.5)×付加価値が両方に出る）。他の階級の所得の増えに紛れない（反証役 pf2 低#6）
        Assert.True(laborIdx >= 0 && laborIdx < off.Length / 2, "産地の耕す人の POP が見つからない");
        double farmerGain = on[2 * laborIdx] - off[2 * laborIdx], landlordLoss = off[1] - on[1];
        Assert.True(farmerGain > 0, $"耕す人の所得が増えない（{off[2 * laborIdx]} → {on[2 * laborIdx]}）");
        Assert.True(Math.Abs(farmerGain - landlordLoss) <= 1e-6 * Math.Max(1.0, landlordLoss), $"耕す人の増え {farmerGain} が領主の地代の減り {landlordLoss} と合わない");
    }

    [Fact]
    public void 自作農の所得は取り分に依らず土地税の課税の元だけが慣習の取り分へ戻る()   // M3
    {
        var (off, on, _) = TwinShare(1.0, 0.3, 1.0, landlord: false);
        int n = off.Length / 2;
        double rentOff = 0, rentOn = 0;
        for (int i = 0; i < n; i++)
        {
            Assert.True(Math.Abs(off[2 * i] - on[2 * i]) <= 1e-9 * Math.Max(1.0, Math.Abs(off[2 * i])), $"自作農の州で POP {i} の所得が変わった（{off[2 * i]} → {on[2 * i]}）");
            rentOff += off[2 * i + 1]; rentOn += on[2 * i + 1];
        }
        Assert.True(rentOn < rentOff, $"自作農の自己地代（土地税の課税の元）が慣習へ戻らない（{rentOff} → {rentOn}）");
    }
}
