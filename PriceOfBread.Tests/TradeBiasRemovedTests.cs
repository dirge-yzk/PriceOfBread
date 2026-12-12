using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>(1823) c245tb 売買方針〈高く買う〉〈安く売る〉の SimCore の効きを消した線の番人（台帳 A076・作者 12-12「廃止でよい」）。
/// 事前登録 measurements/m1823_20261212_prereg_tb.txt の G1〜G4。World の口（GoodTradeBias・TradeBiasOf・SetTradeBias）は画面と Runner の口として残る＝
/// 口に値を置いても清算・請求・AI が何も変わらないことを盤面で確かめる。期待値は〈口に 0 を置いた同じ盤面〉と手の算術（関税 0 の国の請求の項は 0）から作り、エンジンの式を呼ばない。
/// 突然変異（measurements/m1823_20261212/）：μ1 楔を戻す→G1 赤・μ2 請求の行を戻す→G2 赤・μ3 AI が +1 を置く→G3 赤。</summary>
[Collection("Instruments")]
public class TradeBiasRemovedTests
{
    private const ulong Seed = 1789UL;

    /// <summary>英→仏の越境（売り手＝英の港 1 つ・買い手＝仏の州）。売り手の価格 m×wp・仏の買い手 wp。英の自国の買い手は価格を 0.2wp に下げて売買しない（SmallFixes471 の CheapBoard から旗の行を除いて移した）。</summary>
    private static (MultiNationSim sim, int g, List<Region> frBuyers) Board(double m, Action<MultiNationSim, int> bias)
    {
        var (sim, g, sellers, buyers) = ClearingScopeTests.Board(1);
        double wp = sim.Market.Price[g];
        var uk = sim.Nations[0].World; var fr = sim.Nations[1].World;
        uk.Tariff = 0; fr.Tariff = 0;
        var frBuyers = new List<Region>();
        sellers[0].Markets[g].Price = m * wp;
        foreach (var r in buyers)
        {
            bool isFr = fr.Regions.Contains(r);
            r.Markets[g].Price = (isFr ? 1.0 : 0.2) * wp;
            if (isFr) frBuyers.Add(r);
        }
        bias(sim, g);
        ClearingScopeTests.SetCalendar(sim, 1800, 1);
        return (sim, g, frBuyers);
    }

    /// <summary>清算 1 回の後の観測：仏の買い手の輸入量・全ての州のその財の値段・両国の国庫・両国の POP の貯蓄の和・換算の台帳。</summary>
    private static (double[] obs, double imported, bool conserved) Clear(double m, Action<MultiNationSim, int> bias)
    {
        var (sim, g, frBuyers) = Board(m, bias);
        var ws = sim.Nations.Select(n => n.World).ToArray();
        var bm0 = ws.Select(w => w.BaseMoney.Value).ToArray(); var tf0 = ws.Select(w => w.CumulativeTradeFlow.Value).ToArray();
        sim.Market.Step(sim.Nations, sim.Coef, firstClearingOfQuarter: true);
        var obs = new List<double>();
        foreach (var r in frBuyers) obs.Add(r.Markets[g].LastImport);
        foreach (var w in ws)
        {
            foreach (var r in w.Regions) { obs.Add(r.Markets[g].Price); obs.Add(r.Markets[g].Stock); }
            obs.Add(w.Treasury.Value);
            double sav = 0; foreach (var p in w.AllPops()) sav += p.Savings.Value;
            obs.Add(sav);
        }
        obs.Add(sim.Diplomacy.CumulativeFxResidual);
        bool cons = true;
        for (int i = 0; i < ws.Length; i++)
            cons &= Math.Abs((ws[i].BaseMoney.Value - bm0[i]) - (ws[i].CumulativeTradeFlow.Value - tf0[i])) <= 1e-6 * Math.Max(1.0, Math.Abs(ws[i].BaseMoney.Value));
        return (obs.ToArray(), frBuyers.Sum(r => r.Markets[g].LastImport), cons);
    }

    private static void SameBits(double[] a, double[] b, string what)
    {
        Assert.Equal(a.Length, b.Length);
        for (int i = 0; i < a.Length; i++)
            Assert.True(BitConverter.DoubleToInt64Bits(a[i]) == BitConverter.DoubleToInt64Bits(b[i]), $"{what}：観測 {i} が口 0 の盤面と違う（{a[i]} ≠ {b[i]}）＝売買方針の口が清算に効いている");
    }

    [Fact]
    public void G1_口にプラス1やマイナス1を置いても清算は口0とビットで同じ()
    {
        var cases = new (string Name, Action<MultiNationSim, int> Set)[]
        {
            ("仏 +1", (s, g) => s.Nations[1].World.SetTradeBias(g, 1)),
            ("英 −1", (s, g) => s.Nations[0].World.SetTradeBias(g, -1)),
            ("仏 +1・英 −1", (s, g) => { s.Nations[1].World.SetTradeBias(g, 1); s.Nations[0].World.SetTradeBias(g, -1); }),
            ("全ての国の全ての財 +1", (s, g) => { foreach (var n in s.Nations) for (int k = 0; k < Catalog.Goods.Length; k++) n.World.SetTradeBias(k, 1); }),
        };
        int checkedM = 0, tradedM = 0;
        for (double m = 0.80; m <= 1.40001; m += 0.04)
        {
            var (o0, imp0, c0) = Clear(m, (_, _) => { });
            Assert.True(c0, $"m={m:F2}：口 0 の盤面で国ごとの基礎貨幣の差が交易の流れの差と合わない");
            if (imp0 > 1e-9) tradedM++;
            foreach (var (name, set) in cases)
            {
                var (o1, _, c1) = Clear(m, set);
                Assert.True(c1, $"m={m:F2} {name}：国ごとの基礎貨幣の差が交易の流れの差と合わない");
                SameBits(o0, o1, $"m={m:F2} {name}");
            }
            checkedM++;
        }
        Assert.True(checkedM >= 10, "調べた値段の比が少ない " + checkedM);
        Assert.True(tradedM >= 1, "どの値段の比でも越境の輸入が立たない（盤面の前提の破れ）");
    }

    private static NationConfig[] Configs() => [NationConfig.France(), NationConfig.Prussia(), NationConfig.Britain()];

    /// <summary>3 国・NullAgent・計器つきで 2 四半期。毎四半期の頭で関税（仏 −0.1・他 0）と口（bias）を置く。fiscal_s の (国, 月, claimTradePolicyPerMonth) と輸入の和を返す。</summary>
    private static (List<(string Nation, string Month, string Claim)> rows, double imports, string fr) ClaimRun(int bias)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_tb_" + Guid.NewGuid().ToString("N"));
        Instruments.Configure(dir, "*");
        try
        {
            var sim = new MultiNationSim(Configs(), Seed, _ => new NullAgent()) { DiplomacyFrozen = true };
            Instruments.Phase(sim, Seed, "open");
            double imports = 0; string fr = Instruments.NameOf(sim.Nations[0].World);
            try
            {
                for (int q = 0; q < 2; q++)
                {
                    foreach (var n in sim.Nations)
                    {
                        n.World.Tariff = ReferenceEquals(n, sim.Nations[0]) ? -0.1 : 0.0;
                        for (int g = 0; g < Catalog.Goods.Length; g++) n.World.SetTradeBias(g, bias);
                    }
                    sim.StepQuarter(); Instruments.Quarter(sim, Seed, q);
                }
                foreach (var n in sim.Nations) if (n.World.ImportsByGood is { } ib) imports += ib.Sum();
            }
            finally { Instruments.Close(sim); }
            var lines = System.IO.File.ReadAllLines(System.IO.Path.Combine(dir, $"fiscal_s{Seed}.tsv"));
            var h = lines[0].Split('\t');
            int iN = Array.IndexOf(h, "nation"), iM = Array.IndexOf(h, "monthIndex"), iC = Array.IndexOf(h, "claimTradePolicyPerMonth");
            Assert.True(iN >= 0 && iM >= 0 && iC >= 0, "fiscal_s の列が無い");
            return (lines.Skip(1).Select(l => l.Split('\t')).Select(c => (c[iN], c[iM], c[iC])).ToList(), imports, fr);
        }
        finally { Instruments.Configure(null, null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    [Fact]
    public void G2_請求の売買方針の項は負の関税の分だけ_口にプラス1を置いても変わらない()
    {
        var (a, impA, fr) = ClaimRun(0);
        var (b, impB, _) = ClaimRun(1);
        Assert.True(a.Count >= 6, "fiscal_s の行が少ない " + a.Count);
        Assert.True(impB > 1e-9, "越境の輸入が立たない（盤面の前提の破れ）");
        Assert.Equal(a.Count, b.Count);
        for (int i = 0; i < a.Count; i++) Assert.Equal(a[i], b[i]);   // 文字の列でビットの一致（計器の書式は往復できる最短の形）
        Assert.Equal(impA, impB);
        int frPos = 0;
        foreach (var (nation, month, claim) in b)
        {
            double v = double.Parse(claim, System.Globalization.CultureInfo.InvariantCulture);
            if (nation == fr) { if (v > 0) frPos++; }
            else Assert.True(v == 0, $"{nation} 月 {month}：関税 0 の国の請求の売買方針の項が {v}（0 のはず＝負の関税の輸出補助だけが残る）");
        }
        Assert.True(frPos >= 1, "負の関税の仏で請求の項が正の月が無い（盤面の前提の破れ）");
    }

    [Fact]
    public void G3_AIは売買方針を置かない_12か月()
    {
        var sim = new MultiNationSim(Configs(), Seed, _ => new UtilityAgent()) { DiplomacyFrozen = true };
        for (int q = 0; q < 4; q++) sim.StepQuarter();
        Assert.Equal(3, sim.Nations.Count);
        Assert.True(Catalog.Goods.Length > 10);
        foreach (var n in sim.Nations)
        {
            int set = 0;
            for (int g = 0; g < Catalog.Goods.Length; g++) if (n.World.TradeBiasOf(g) != 0) set++;
            Assert.True(set == 0, $"{Instruments.NameOf(n.World)}：AI が {set} 財に売買方針を置いた");
        }
    }

    [Fact]
    public void G4_係数2本とAIの判断は無い()
    {
        const BindingFlags all = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        Assert.Null(typeof(Coefficients).GetField("TradeBiasStrength", all));
        Assert.Null(typeof(Coefficients).GetField("TradeCheapSellSubsidy", all));
        Assert.Null(typeof(Coefficients).GetProperty("TradeBiasStrength", all));
        Assert.Null(typeof(Coefficients).GetProperty("TradeCheapSellSubsidy", all));
        Assert.Null(typeof(UtilityAgent).GetMethod("TryTradeBias", all));
        Assert.NotNull(typeof(World).GetMethod("SetTradeBias", all));   // 画面と Runner の口は残る
        // 反証役の低 2：口の読み手が World.cs の外の SimCore に戻らない（ソースの走査）
        string simCore = System.IO.Path.Combine(GoodIdGuardTests.RepoRoot(), "PriceOfBread.SimCore");
        var re = new System.Text.RegularExpressions.Regex(@"\b(TradeBiasOf|GoodTradeBias|SetTradeBias)\b");
        int scanned = 0;
        var hits = new System.Collections.Generic.List<string>();
        foreach (var f in System.IO.Directory.EnumerateFiles(simCore, "*.cs", System.IO.SearchOption.AllDirectories))
        {
            if (f.Contains(System.IO.Path.DirectorySeparatorChar + "obj" + System.IO.Path.DirectorySeparatorChar) || f.Contains(System.IO.Path.DirectorySeparatorChar + "bin" + System.IO.Path.DirectorySeparatorChar)) continue;
            scanned++;
            if (System.IO.Path.GetFileName(f) == "World.cs") continue;
            if (re.IsMatch(System.IO.File.ReadAllText(f))) hits.Add(System.IO.Path.GetFileName(f));
        }
        Assert.True(scanned > 100, $"走査した SimCore の .cs が {scanned} 本しかない");
        Assert.True(hits.Count == 0, "World.cs の外の SimCore に売買方針の口の読み手：" + string.Join(",", hits));
    }
}
