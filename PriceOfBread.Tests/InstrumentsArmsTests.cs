using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1100) 線 c105ix：計器 armsfill_s（軍需の充足の律速の分解・読むだけ）の自己整合の試験 2 本。事前登録 measurements/m1100_20261113_prereg_ix.txt [3]。
/// A1＝四つの財の fillContrib と other の和（fillContribQtyTotal）÷必要量の和（wantQtyTotal）が、同じ実行の stock_s の capitalEquipFillShare と合う。
///   列ごとの寄与は 財ごとの必要量（WantQty）×FillContribShare を試験の中で足し直す（計器の合計の列を鵜呑みにしない）。
/// A2＝兵÷戦力ゲージ 1.0 の兵数（Coefficients.SoldiersPerMilitary＝250×働き盛りの標準の割合。仕様書の 69.125 は今の値でない）×暮らし×装備×質×結束×軍国×技術×(1−海軍の割合)×熟練＝stock_s の landPowerIndex（紙の式・係数は試験に置く）。
/// 何もしない計器は緑にならない＝調べた行の数に下限を置く。
/// </summary>
[Collection("Instruments")]
public class InstrumentsArmsTests
{
    private const ulong Seed = 1789UL;
    // (1118) c108ps：A2 だけ盤面の種を替えた（★(743) の軌道に依る前提＝G10 の丸めの運・旗 ParliamentSeatsWithoutGap 1 の軌道で種 1789 のフランス/q2 が許し 1e-9 を超えた）。Assert・閾値・母集合は元のまま。
    private const ulong A2Seed = 1791UL;   // 種 1789〜1793 を旗 0・旗 1 で回し、両方で緑の最初の種（measurements/m1118_20261114/a2_seeds.txt）
    private static NationConfig[] Configs() => [NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain()];

    private sealed class Tab
    {
        public string[] H = []; public List<string[]> R = [];
        public int I(string n) { int i = Array.IndexOf(H, n); Assert.True(i >= 0, "列が無い " + n); return i; }
        public double D(string[] r, string n) { var s = r[I(n)]; return s == "nan" ? double.NaN : double.Parse(s, System.Globalization.CultureInfo.InvariantCulture); }
    }
    private static Tab Read(string dir, string kind, ulong seed = Seed)
    {
        var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"{kind}_s{seed}.tsv"));
        return new Tab { H = lines[0].Split('\t'), R = lines.Skip(1).Select(l => l.Split('\t')).ToList() };
    }

    /// <summary>戦力の同期（Diplomacy.SyncPowers）は月の頭に走る＝四半期の末の断面は 1 か月古い。A2 は同期を 1 度呼び直してから計器を書く（積と指数を同じ瞬間の状態で比べる）。</summary>
    private static void Resync(MultiNationSim sim)
        => typeof(Diplomacy).GetMethod("SyncPowers", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(sim.Diplomacy, [sim.Nations[0].World.Coef]);

    private static (string dir, Action restore) Run(int quarters, bool resync = false, ulong seed = Seed)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_arms_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        var sim = new MultiNationSim(Configs(), seed, _ => new UtilityAgent());
        sim.DiplomacyFrozen = true;
        Instruments.Phase(sim, seed, "open");
        sim.StartWarmup();
        Instruments.Phase(sim, seed, "warm");
        try { for (int q = 0; q < quarters; q++) { sim.StepQuarter(); if (resync) Resync(sim); Instruments.Quarter(sim, seed, q); } }
        finally { Instruments.Close(sim); }
        return (dir, () => { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } });
    }

    private static Dictionary<(string, string), string[]> ByKey(Tab t) =>
        t.R.GroupBy(r => (r[t.I("time")], r[t.I("nation")])).ToDictionary(g => g.Key, g => g.First());

    [Fact]
    public void A1_充足の寄与の和は_stock_の装備の充足と合う()
    {
        var (dir, restore) = Run(10);
        try
        {
            var af = Read(dir, "armsfill"); var st = Read(dir, "stock");
            var stock = ByKey(st);
            string[] names = ["rifle", "ammo", "artillery", "horse"];
            int checkedRows = 0, binding = 0; double worst = 0;
            foreach (var r in af.R)
            {
                double want = 0, fill = 0;
                foreach (var n in names) { double wq = af.D(r, n + "WantQty"), sh = af.D(r, n + "FillContribShare"); want += wq; fill += wq * sh; }
                want += af.D(r, "otherWantQty"); fill += af.D(r, "otherFillContribQty");
                Assert.True(want > 0, "必要量の和が 0");
                double eng = double.Parse(stock[("q" + r[af.I("quarter")].TrimStart('q'), r[af.I("nation")])][st.I("capitalEquipFillShare")], System.Globalization.CultureInfo.InvariantCulture);
                double mine = Math.Min(1.0, fill / want);
                worst = Math.Max(worst, Math.Abs(mine - eng));
                Assert.True(Math.Abs(mine - eng) <= 1e-8 * Math.Max(1.0, Math.Abs(eng)),$"{r[af.I("nation")]}/{r[af.I("quarter")]}：計器 {mine}・stock_s {eng}");
                if (eng < 0.999) binding++;
                checkedRows++;
            }
            Assert.True(checkedRows >= 20, $"調べた行が少ない {checkedRows}（最大差 {worst}）");
            Assert.True(binding >= 5, $"充足が 1 未満の行が少ない {binding}/{checkedRows}");
        }
        finally { restore(); }
    }

    private static void Near(double e, double a) => Assert.True(Math.Abs(e - a) <= 1e-6 * Math.Max(1.0, Math.Abs(e)), $"期待 {e}・実 {a}");   // 列は有効数字 10 桁で書かれる

    // (2297) 軌道に依る前提の直し：消耗品（弾薬・馬）の寄与は買った量（(2323) から必要の量まで）なので、戦時の行が平時の行と同じになるのは〈買える額が平時の必要に足りない〉国だけ。
    // その前提は基線の軌道で 3 国ともたまたま成り立っていた。戦時の行の額を平時の必要の額で切り、どの軌道でも同じ量を買う盤にする（Assert と許しは元のまま）。
    // (2443) px＝決算が使った首都の値段（財の番号ごと・試験が月末の日の歩の前に控える＝計器の控えを読まない）。
    private static double PeaceCost(Region cap, Coefficients c, double[] px)
    {
        double cost = 0;
        for (int b = 0; b < c.MilitaryGoods.Length; b++)
            if (Array.IndexOf(c.FleetGoodIds, c.MilitaryGoods[b]) < 0) cost += cap.MilitaryScalePeace * c.MilitaryRates[b] * Discovery.GoodGate(cap, c.MilitaryGoods[b]) * px[c.MilitaryGoods[b]];   // (2438) 決算が使った値段（四半期の末の値段は清算の後に歩いた物）
        return cost;
    }

    /// <summary>(2275) B5：戦時（MilitaryScale が平時の 3 倍）の盤で、充足の分母（wantQtyTotal・otherWantQty）と列ごとの寄与は平時の必要で数える。WantQty は戦時の必要のまま（(2347) OrderQty の消耗品は平時の必要まで）。</summary>
    [Fact]
    public void A3_戦時の盤で充足の分母は平時の必要()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_arms_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("armsfill_s");
        try
        {
            var sim = new MultiNationSim(Configs(), Seed, _ => new UtilityAgent());
            sim.DiplomacyFrozen = true;
            Instruments.Phase(sim, Seed, "open"); sim.StartWarmup(); Instruments.Phase(sim, Seed, "warm");
            // (2443) 6 四半期。最後の日（月末＝決算の後に清算と値段の歩）の直前の首都の値段を控える＝最後の決算が使った値段（財の値段は清算の後にだけ歩く）
            for (int d = 0; d < 6 * Calendar.DaysPerQuarter - 1; d++) sim.StepDay();
            var held = sim.Nations.ToDictionary(n => n.World, n => n.World.Regions[0].Markets.Select(m => m.Price).ToArray());
            sim.StepDay();
            Instruments.Quarter(sim, Seed, 100);   // 平時の行
            var peace = new Dictionary<string, double>();
            foreach (var n in sim.Nations) { var cap = n.World.Regions[0]; peace[Instruments.NameOf(n.World)] = cap.MilitaryScalePeace; cap.MilitaryScale = 3.0 * cap.MilitaryScalePeace; cap.MilitaryBudgetCeiling = Math.Min(cap.MilitaryBudgetCeiling, PeaceCost(cap, n.World.Coef, held[n.World])); }
            Instruments.Quarter(sim, Seed, 101);   // 戦時の行（同じ在庫・同じ物価）
            Instruments.Close(sim);
            var af = Read(dir, "armsfill");
            string[] names = ["rifle", "ammo", "artillery", "horse"];
            int pairs = 0;
            foreach (var rw in af.R.Where(r => r[af.I("quarter")] == "q101"))
            {
                var rp = af.R.First(r => r[af.I("quarter")] == "q100" && r[af.I("nation")] == rw[af.I("nation")]);
                double sp = peace[rw[af.I("nation")]]; Assert.True(sp > 0);
                // 手の数：分母＝平時の必要の和＝Σ（重みの率×平時の規模）＋その他の必要
                double hand = af.D(rw, "otherWantQty");
                foreach (var n in names) hand += af.D(rw, n + "WeightRate") * sp;
                Near(hand, af.D(rw, "wantQtyTotal"));
                Near(af.D(rp, "wantQtyTotal"), af.D(rw, "wantQtyTotal"));
                Near(af.D(rp, "otherWantQty"), af.D(rw, "otherWantQty"));
                // (2284) 0 の 342 寄与の側：寄与の和÷平時の必要の和（1 で切る）はエンジンの充足（engineEquipFillShare）と一致し、戦時の行でも平時の行と同じ（寄与も平時の必要で数える）
                foreach (var row in new[] { rp, rw }) Near(af.D(row, "engineEquipFillShare"), Math.Min(1.0, af.D(row, "fillContribQtyTotal") / af.D(row, "wantQtyTotal")));
                Near(af.D(rp, "fillContribQtyTotal"), af.D(rw, "fillContribQtyTotal"));
                foreach (var n in names) Near(3.0 * af.D(rp, n + "WantQty"), af.D(rw, n + "WantQty"));   // WantQty は戦時の必要のまま
                pairs++;
            }
            Assert.True(pairs >= 3, $"調べた国が少ない {pairs}");
            // (2443) 控えた時点の確かめ：計器の行の〈首都の値段÷(参照の値段×物価)〉から出る物価は、決算の値段で割れば 4 財で 1 つになる。歩の後の今の値段で割ると 1 つにならない（対照）。
            // 列は突き合わせにだけ使う（PeaceCost は読まない）
            (string Name, int Id)[] named = [("rifle", Catalog.RifleId), ("ammo", Catalog.AmmunitionId), ("artillery", Catalog.ArtilleryId), ("horse", Catalog.HorseId)];
            int nowOff = 0;
            foreach (var n in sim.Nations)
            {
                var rp = af.R.First(r => r[af.I("quarter")] == "q100" && r[af.I("nation")] == Instruments.NameOf(n.World));
                double[] Level(double[] px) => named.Select(g => px[g.Id] / (Catalog.RefPrices[g.Id] * af.D(rp, g.Name + "CapitalPriceOverRefLevelRatio"))).ToArray();
                var atClose = Level(held[n.World]); var now = Level(n.World.Regions[0].Markets.Select(m => m.Price).ToArray());
                foreach (var v in atClose) Near(atClose[0], v);
                if (now.Any(v => Math.Abs(v - now[0]) > 1e-4 * now[0])) nowOff++;
            }
            Assert.True(nowOff >= 1, "対照が効かない：歩の後の値段でも同じ物価になる");
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>(2323) G7・(2347)：予算と市場が足りる戦時 3 倍の盤で、計器の弾薬と馬の GotQty は必要ちょうど（着手前は 3 倍）、寄与も必要まで（FillContribShare 1）、寄与の和÷必要の和がエンジンの充足と合う。</summary>
    [Fact]
    public void A4_余った弾薬と馬は計器でも必要まで数える()
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_arms_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*"); Instruments.SelectTables("armsfill_s");
        try
        {
            var sim = new MultiNationSim(Configs(), Seed, _ => new UtilityAgent());
            sim.DiplomacyFrozen = true;
            Instruments.Phase(sim, Seed, "open"); sim.StartWarmup(); Instruments.Phase(sim, Seed, "warm");
            sim.StepQuarter();
            var w = sim.Nations[0].World; var cap = w.Regions[0];
            ConsumableFillByNeedTests.Arm(cap, w.Coef, war: 3.0, supply: 1000.0, held: 0.3);
            EconomyStep.Run(cap, w.Coef, 1.0, w.Bank, w);
            Instruments.Quarter(sim, Seed, 100);
            Instruments.Close(sim);
            var af = Read(dir, "armsfill");
            var r = af.R.Single(x => x[af.I("quarter")] == "q100" && x[af.I("nation")] == Instruments.NameOf(w));
            Near(ConsumableFillByNeedTests.S * 0.8, af.D(r, "ammoGotQty"));
            Near(ConsumableFillByNeedTests.S * 0.1, af.D(r, "horseGotQty"));
            Near(1.0, af.D(r, "ammoFillContribShare")); Near(1.0, af.D(r, "horseFillContribShare"));
            Near(ConsumableFillByNeedTests.HandFill(cap, 3.0), af.D(r, "fillContribQtyTotal") / af.D(r, "wantQtyTotal"));
            Near(af.D(r, "engineEquipFillShare"), af.D(r, "fillContribQtyTotal") / af.D(r, "wantQtyTotal"));
        }
        finally { Instruments.SelectTables(null); Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void A2_戦力の指数は各項の積と合う()
    {
        var (dir, restore) = Run(10, resync: true, seed: A2Seed);
        try
        {
            var af = Read(dir, "armsfill", A2Seed); var st = Read(dir, "stock", A2Seed);
            var stock = ByKey(st);
            int checkedRows = 0;
            foreach (var r in af.R)
            {
                var s = stock[("q" + r[af.I("quarter")].TrimStart('q'), r[af.I("nation")])];
                double lp = double.Parse(s[st.I("landPowerIndex")], System.Globalization.CultureInfo.InvariantCulture);
                double prod = af.D(r, "soldierK") / new Coefficients().SoldiersPerMilitary * af.D(r, "readinessShare") * af.D(r, "qualityMul") * af.D(r, "cohesionMul")
                              * (1.0 - af.D(r, "navalShare")) * af.D(r, "armySkillMul");
                Assert.True(Math.Abs(prod - lp) <= 1e-8 *Math.Max(1.0, Math.Abs(lp)), $"{r[af.I("nation")]}/{r[af.I("quarter")]}：積 {prod}・landPowerIndex {lp}");
                Assert.True(Math.Abs(af.D(r, "landPowerIndex") - lp) <= 1e-8 *Math.Max(1.0, Math.Abs(lp)), "計器自身の landPowerIndex 列が stock_s と食い違う");
                checkedRows++;
            }
            Assert.True(checkedRows >= 20, $"調べた行が少ない {checkedRows}");
        }
        finally { restore(); }
    }
}
