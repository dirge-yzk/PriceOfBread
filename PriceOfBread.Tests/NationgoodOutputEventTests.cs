using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1028) 線 c97ws：nationgood_s の末尾 2 列 outputSum（国×財の州の Producer.Output の和）と eventRegions（その四半期に RegionMoved を通った州か新しく現れた州の数）の番人。事前登録 measurements/m1028_20261111_prereg_ws.txt [3]。
/// 期待は試験が盤面から自分で歩いて置く（計器の関数を呼ばない）。E＝州を 1 つ移した四半期だけ受け手の国の eventRegions が 1。
/// (2057) c302tx：州が移る時に市場の月の帳を 0 に戻さないようにした（Territory.Rehome）＝outputSum の列を消し、G1G2 を〈producedQty（Σ LastProduced）は全ての行（移した四半期の受け手の行を含む）で試験が歩いた Σ Output と合う〉へ書き換えた。
///   旧の対照〈eventRegions＞0 の行には産出量と食い違う行が有る〉は旧の 0 戻しを固定する番人だった（事前登録 measurements/m2057_20261219_prereg_tx.txt [4]）。旧の 0 戻しに戻す突然変異で、移した州の財の行が producedQty＜歩き になり赤。
/// </summary>
[Collection("Instruments")]
public class NationgoodOutputEventTests
{
    private const ulong Seed = 1789UL;
    private static MultiNationSim Make() => new([NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain(), NationConfig.Austria()], Seed, _ => new UtilityAgent(), null);

    [Fact]
    public void G1G2_producedQtyは移した州を含め州の産出の和と合う()
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_ngo_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        int every0 = Instruments.NgEveryYears; Instruments.NgEveryYears = 1;
        var sim = Make();
        foreach (var n in sim.Nations) n.World.Coef.CivilWarLandslideRatio = 0;
        sim.DiplomacyFrozen = true;
        var want = new Dictionary<(int, string, string), double>();   // 試験が歩いた Σ Output（年・国・財）
        int fWalk = 0;   // (2104) c315ss 余り F を足した州×財の数（対照の件数）
        string recv = "", send = ""; int movedYear = -1;
        try
        {
            Instruments.Phase(sim, Seed, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, Seed, "warm");
            for (int q = 0; q < 8; q++)
            {
                sim.StepQuarter();
                if (q == 7)
                {
                    var from = sim.Nations[0].World; var to = sim.Nations[1].World;
                    var moved = from.Regions.First(x => x.Id != 0 && x.Tier != RegionTier.Colonial && x.Producers.Any(p => p.Output > 1e-9 && p.GoodId >= 0 && p.GoodId < x.Markets.Length));
                    Territory.TransferRegion(from, to, moved, Territory.Rehoming.Ceded);
                    recv = Instruments.NameOf(to); send = Instruments.NameOf(from); movedYear = to.Year;
                }
                if (q % 4 == 3)
                    foreach (var n in sim.Nations)
                    {
                        var w = n.World; string nm = Instruments.NameOf(w);
                        foreach (var r in w.Regions) foreach (var p in r.Producers)
                            if (p.GoodId >= 0 && p.GoodId < r.Markets.Length) { var k = (w.Year, nm, Catalog.Goods[p.GoodId].Name); want[k] = want.GetValueOrDefault(k) + Instruments.MadeOf(r, p); }   // (2065) c304lb2 歩きは作り手ごとにエンジンが渡した〈その月に作った量〉（線 B で計画 p.Output と違う）
                        foreach (var r in w.Regions)   // (2104) c315ss 自給を先に：作り手の行でない農家の層の豊作の余り F も〈その月に作った量〉＝計器の読む口 SurplusOf で州の財ごとに足す
                            for (int g = 0; g < r.Markets.Length && g < Catalog.Goods.Length; g++)
                            {
                                double f = Instruments.SurplusOf(r, g);
                                if (f != 0) { var k = (w.Year, nm, Catalog.Goods[g].Name); want[k] = want.GetValueOrDefault(k) + f; fWalk++; }
                            }
                    }
                Instruments.Quarter(sim, Seed, q);
            }
        }
        finally { Instruments.Close(sim); }
        try
        {
            var lines = File.ReadAllLines(Path.Combine(dir, $"nationgood_s{Seed}.tsv"));
            var h = lines[0].Split('\t'); int Ix(string s) => Array.IndexOf(h, s);
            Assert.True(Ix("outputSum") < 0 && Ix("eventRegions") == h.Length - 1, "末尾の列は eventRegions・outputSum の列は無い");
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            int rows = 0, posEv = 0, posEvProd = 0, zeroEvEq = 0; var evByNation = new Dictionary<(string, string), int>();
            foreach (var l in lines.Skip(1))
            {
                var f = l.Split('\t'); rows++;
                var key = (int.Parse(f[Ix("year")]), f[Ix("nation")], f[Ix("good")]);
                double pq = double.Parse(f[Ix("producedQty")], ci); int ev = int.Parse(f[Ix("eventRegions")]);
                double w0 = want.GetValueOrDefault(key);
                Assert.True(Math.Abs(pq - w0) <= 1e-9 * Math.Max(Math.Abs(w0), 1e-300) + 1e-12, $"G1 {key}（eventRegions {ev}）：producedQty {pq}・歩き {w0}");
                evByNation[(f[Ix("year")], f[Ix("nation")])] = ev;
                if (ev == 0) { if (pq > 1e-6) zeroEvEq++; }
                else { posEv++; if (w0 > 1e-6) posEvProd++; }
            }
            Assert.True(rows >= 4 * Catalog.Goods.Length * 2, $"行が少ない {rows}");
            Assert.True(fWalk >= 5, $"余り F を足した州×財が少ない {fWalk}（対照の件数＝余りを足す道を通った）");
            Assert.True(zeroEvEq >= 200, $"対照：eventRegions＝0 で産出が正の行が少ない {zeroEvEq}");
            Assert.True(posEv > 0 && posEvProd > 0, $"対照：州を移した四半期の受け手の行で、産出が正の行を調べた（posEv {posEv}・posEvProd {posEvProd}）");
            // E：受け手の国は移した年に 1・送り手と移さない年は 0
            Assert.Equal(1, evByNation[(movedYear.ToString(), recv)]);
            Assert.Equal(0, evByNation[(movedYear.ToString(), send)]);
            foreach (var kv in evByNation) if (kv.Key.Item1 != movedYear.ToString()) Assert.Equal(0, kv.Value);
        }
        finally { Instruments.NgEveryYears = every0; Instruments.Configure(null, null); try { Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>(1028) F：新しく作られた州（植民地の州化＝Adopt・RegionMoved を通らない）も eventRegions に数える。州の浅い複製（前の四半期の末に居なかった参照）を Territory.Adopt で 1 つ足した四半期だけ、足した国の eventRegions が 1（他の国と他の年は 0）。
    /// 新しい州の検出を外す変異（RegionMoved だけで数える）で 0 になり赤（M4 は G1G2 では緑だった＝穴を埋める試験）。</summary>
    [Fact]
    public void F_新しく作られた州もeventRegionsに数える()
    {
        string dir = Path.Combine(Path.GetTempPath(), "pob_ngf_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        int every0 = Instruments.NgEveryYears; Instruments.NgEveryYears = 1;
        var sim = Make();
        foreach (var n in sim.Nations) n.World.Coef.CivilWarLandslideRatio = 0;
        sim.DiplomacyFrozen = true;
        string recv = ""; int addYear = -1;
        try
        {
            Instruments.Phase(sim, Seed, "open");
            sim.StartWarmup();
            Instruments.Phase(sim, Seed, "warm");
            for (int q = 0; q < 8; q++)
            {
                sim.StepQuarter();
                if (q == 7)
                {
                    var to = sim.Nations[2].World;
                    var clone = (Region)typeof(object).GetMethod("MemberwiseClone", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.Invoke(to.Regions[0], null)!;
                    Territory.Adopt(to, clone);
                    recv = Instruments.NameOf(to); addYear = to.Year;
                }
                Instruments.Quarter(sim, Seed, q);
            }
        }
        finally { Instruments.Close(sim); }
        try
        {
            var lines = File.ReadAllLines(Path.Combine(dir, $"nationgood_s{Seed}.tsv"));
            var h = lines[0].Split('	'); int Ix(string s) => Array.IndexOf(h, s);
            var evBy = new Dictionary<(string, string), int>();
            foreach (var l in lines.Skip(1)) { var f = l.Split('	'); evBy[(f[Ix("year")], f[Ix("nation")])] = int.Parse(f[Ix("eventRegions")]); }
            Assert.True(evBy.Count >= 8, $"対照：(年,国) が少ない {evBy.Count}");
            foreach (var kv in evBy) Assert.Equal(kv.Key == (addYear.ToString(), recv) ? 1 : 0, kv.Value);
        }
        finally { Instruments.NgEveryYears = every0; Instruments.Configure(null, null); try { Directory.Delete(dir, true); } catch { } }
    }
}
