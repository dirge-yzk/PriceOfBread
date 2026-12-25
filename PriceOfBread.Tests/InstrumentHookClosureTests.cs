using System.Collections;
using System.Reflection;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

/// <summary>
/// (1256) 計器のフックを表ごとに閉じる：選んだ表だけを出す走りの表のバイトが、全表の走りの同じ表とバイトで一致する（共有する状態を持つ組は 1 つの bool に束ねてある）。
/// 〈選ばない表の計器の状態が空のまま〉も数える（入口の閉じを外すと、選ばない走りの累積が全表の走りと同じ件数まで増えて赤になる）。
/// 期待値（全表の走り）は閉じを通らない同じ盤面の別の走りから作る＝同語反復にしない。
/// </summary>
[Collection("Instruments")]
public class InstrumentHookClosureTests
{
    private const int Quarters = 10;

    /// <summary>(1610) c185s2 ㊴ 種の選び直し：全表の走りと選んだ表の走り（Run）の盤面の種 1789→1791（表の名の印 s1789 はそのまま）。前提〈この 10 四半期で疫病が 1 度は当たり epi_s が出る〉は軌道に依る＝S2a のデータの木の種 1789 は当たらない・種 1791 は基線の木とデータの木の両方でクラスの全てが緑（measurements/m1610_20261204/seed_probe.txt）。</summary>
    // (1820) c244sd ㊴ 種の選び直し 1791→1792：前提〈10 四半期で講和の値踏み（peaceva_s・PvStates）が 1 度は起きる〉は軌道に依る＝補助の依存の倍を消した木で種 1791 は起きない。種 1792 は旧 b59aa718e と新の両方でクラスの全てが緑（measurements/m1820_20261212/seed_probe.txt）。
    private const ulong RunSeed = 1796UL;   // (2114) c317hj ㊴ 種の選び直し 1794→1796（追記 4 (d)：1794 から 1 ずつ・旧の木 3519f13a3 と線の木の両方でクラスの全て〔93 本〕が緑の最小の種＝1795 は両方の木で疫病の表 epi_s が出ない・1794 は線の木で講和の値踏みが 10 四半期に起きない）／前の注：(2102) c314lb ㊴ 種の選び直し 1792→1794（事前登録 8.：1792 から 1 ずつ・M 58e86224b と線の木の両方でクラスの全て〔93 本〕が緑の最小の種＝1792・1793 は線の木で講和の値踏みが 10 四半期に起きない・measurements/m2102_20261220_hc_seed.txt）

    private static MultiNationSim Make(ulong seed = 1789UL)
    {
        var uk = NationConfig.Britain().ShallowClone(); uk.OpeningStateMonopolyTier = 0;
        NationConfig[] cfgs = [NationConfig.France(), NationConfig.Prussia(), uk, NationConfig.Austria()];
        return new MultiNationSim(cfgs, seed, _ => new UtilityAgent());
    }

    /// <summary>計器の static 欄のうち、辞書・ConditionalWeakTable・リストの合計の件数（選ばない表の累積が溜まっていないかの数え）。</summary>
    internal static Dictionary<string, int> FieldCounts()
    {
        var d = new Dictionary<string, int>();
        foreach (var f in typeof(Instruments).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
        {
            if (f.IsLiteral) continue;
            var v = f.GetValue(null);
            if (v is null || v is string) continue;
            int n = 0;
            var t = v.GetType();
            if (t.IsGenericType && t.GetGenericTypeDefinition() == typeof(System.Runtime.CompilerServices.ConditionalWeakTable<,>)) continue;   // (1322) ConditionalWeakTable は件数の増えでなく〈基準に無かった鍵の数〉で数える（CwtKeys）
            if (v is ICollection c) n = c.Count;
            if (n > 0) d[f.Name] = n;
        }
        return d;
    }

    /// <summary>(1322) ConditionalWeakTable の欄ごとの今ある鍵の集合（参照で比べる）。前の走りの州・国が走りの途中で回収されて件数の増えが 0 に見える（試験の順に依る誤りの赤）を避けるため、走りの前の鍵の集合を控え、走りの後に〈控えに無かった鍵の数〉を数える。</summary>
    private static Dictionary<string, HashSet<object>> CwtKeys()
    {
        var d = new Dictionary<string, HashSet<object>>();
        foreach (var f in typeof(Instruments).GetFields(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
        {
            if (f.IsLiteral) continue;
            var v = f.GetValue(null);
            if (v is null) continue;
            var t = v.GetType();
            if (!(t.IsGenericType && t.GetGenericTypeDefinition() == typeof(System.Runtime.CompilerServices.ConditionalWeakTable<,>))) continue;
            var set = new HashSet<object>(ReferenceEqualityComparer.Instance);
            foreach (var kv in (IEnumerable)v) { var k = kv.GetType().GetProperty("Key")!.GetValue(kv); if (k is not null) set.Add(k); }
            d[f.Name] = set;
        }
        return d;
    }

    internal sealed record RunOut(string Dir, int State, Dictionary<string, int> Fields);

    internal static RunOut Run(string? tablesCsv, Action<MultiNationSim>? prep = null)
    {
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_ih_" + Guid.NewGuid().ToString("N"));
        Instruments.SelectTables(tablesCsv);
        Instruments.Configure(dir, "*");
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
        var baseFields = FieldCounts(); var baseKeys = CwtKeys();
        var sim = Make(RunSeed);
        try
        {
            Instruments.Phase(sim, 1789UL, "open");
            sim.StartWarmup();
            prep?.Invoke(sim);   // (2273) 盤面は助走の後に置く＝助走の四半期ごとの RebaseOpeningFiscal が、国債のある国のクーポンを市場の金利へ置き直すため
            Instruments.Phase(sim, 1789UL, "warm");
            for (int q = 0; q < Quarters; q++)
            {
                if (q == 2)
                {
                    var d = sim.Diplomacy;
                    var fr = d.Powers.Find(p => p.BaseName == "フランス"); var pr = d.Powers.Find(p => p.BaseName == "プロイセン");
                    Assert.True(fr is not null && pr is not null, "前提が崩れた：仏かプロイセンの力が無い");
                    d.DeclareWar(fr!, pr!, sim.Coef);
                }
                // (2117) c318tc ㊴ 前提を軌道に依らない盤で置く：講和の値踏み（peaceva_s）と疫病（epi_s）は軌道に依って当たらない種があった（種の選び直しが (1610)(1820)(2102)(2114) と続いた）。
                //   実の口を直に呼ぶ＝講和は Diplomacy.ResolvePeace（War を直に渡す・CessionInstrumentTests と同じ作法・仏の勝ち）、疫病は World.TriggerEpidemic（乱数を引かない）。どちらも計器の口（PvPeaceBegin・EpidemicHit）の呼び先。
                if (q == 3) foreach (var nn in sim.Nations) nn.World.TriggerEpidemic(sim.Coef, 1.0);
                if (q == 5)
                {
                    var d5 = sim.Diplomacy;
                    var fr5 = d5.Powers.Find(p => p.BaseName == "フランス"); var pr5 = d5.Powers.Find(p => p.BaseName == "プロイセン");
                    Assert.True(fr5 is not null && pr5 is not null, "前提が崩れた：仏かプロイセンの力が無い");
                    d5.ResolvePeace(sim.Coef, new War { A = fr5!, B = pr5!, Score = 1.0 });
                }
                sim.StepQuarter();
                Instruments.Quarter(sim, 1789UL, q);
            }
            var fields = FieldCounts().Where(kv => kv.Value > baseFields.GetValueOrDefault(kv.Key)).ToDictionary(kv => kv.Key, kv => kv.Value - baseFields.GetValueOrDefault(kv.Key));
            foreach (var kv in CwtKeys())
            {
                int added = kv.Value.Count(k => !baseKeys.GetValueOrDefault(kv.Key, new HashSet<object>()).Contains(k));
                if (added > 0) fields[kv.Key] = added;
            }
            int state = fields.Values.Sum();
            Instruments.Close(sim);
            return new RunOut(dir, state, fields);
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); }
    }

    private static readonly Lazy<RunOut> Full = new(() => Run(null));

    /// <summary>(1673) 0 の㊻：滞納が必ず出る盤面＝利払いの上限（MaxInterestShareOfRevenue）を各国の係数へ直に 0 にし（借入の上限の内の月が無い）、既往債の平均クーポンを 300％/年に差す（利払い＞歳入＝払いの率＜1・助走の後に置く＝(2273)）＝不履行の導火線の述語が真になる月ができる。
    /// 既定の盤面は払いの率が 1 のまま（全ての国で r＝1・利払いは歳入の 3 割以下）＝上限の係数だけでは滞納が出ない（プローブで確かめた）。
    /// 種は RunSeed に固定（この盤面の既定の上限 0.67 では種 1791〜1796 のどれでも滞納が出ない＝measurements/m1668_20261206/seed_probe.txt）。</summary>
    private static void ArrearsBoard(MultiNationSim sim)
    {
        foreach (var n in sim.Nations)
        {
            n.World.Coef.MaxInterestShareOfRevenue = new Share(0.0);
            n.World.GovAvgCouponPerYear = new RatePerYear(3.0);   // 既往債の平均クーポンを 300％/年に（利払い＞歳入＝払いの率＜1）
        }
    }

    private static readonly Lazy<RunOut> ArrearsFull = new(() => Run(null, ArrearsBoard));

    private static byte[] Bytes(string p)
    {
        using var fs = new System.IO.FileStream(p, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.ReadWrite);
        using var ms = new System.IO.MemoryStream(); fs.CopyTo(ms); return ms.ToArray();
    }

    private static string FirstDiff(string a, string b)
    {
        var la = System.Text.Encoding.UTF8.GetString(Bytes(a)).Split((char)10); var lb = System.Text.Encoding.UTF8.GetString(Bytes(b)).Split((char)10);
        for (int i = 0; i < Math.Min(la.Length, lb.Length); i++)
            if (la[i] != lb[i])
            {
                var h = la[0].Split((char)9); var x = la[i].Split((char)9); var y = lb[i].Split((char)9);
                var cols = new List<string>();
                for (int c = 0; c < Math.Min(x.Length, y.Length) && cols.Count < 6; c++) if (x[c] != y[c]) cols.Add($"{(c < h.Length ? h[c] : c.ToString())}:{x[c]}→{y[c]}");
                return $"最初の違い={i}行目 列[{string.Join(" ", cols)}]";
            }
        return $"行数 全表={la.Length} 選び={lb.Length}";
    }

    private static string Path(RunOut r, string table) => System.IO.Path.Combine(r.Dir, table + "1789.tsv");

    [Fact]
    public void FullRunWritesManyTables()
    {
        int n = System.IO.Directory.GetFiles(Full.Value.Dir, "*_s1789.tsv").Length;
        Assert.True(n >= 90, $"対照：全表の走りが出した表が {n} 本（90 未満）＝比べる母集合が痩せている");
        Assert.True(Full.Value.State > 0, "対照：全表の走りの計器の状態が空");
        // (2117) c318tc 前提の Assert：講和の値踏みと疫病の表が出ない＝前提が起きない（閉じの赤とは別の文言）。
        //   行の中身まで見る＝軌道の本物の講和・疫病が出ただけでは通らない（呼びを外す突然変異で赤）。講和は q=5 の頭の呼び（外交の歩が渡した直前の月＝14）の仏の勝ち・プロイセンの負け、疫病は q=3 の頭に 4 国が揃って当たる。
        string pv = Path(Full.Value, "peaceva_s"), ep = Path(Full.Value, "epi_s");
        Assert.True(System.IO.File.Exists(pv) && System.IO.File.ReadAllLines(pv).Any(l => { var f = l.Split((char)9); return f.Length > 4 && f[0] == "peace" && f[2] == "14" && f[3] == "フランス" && f[4] == "プロイセン"; }),
            "前提が起きない：全表の走りで講和の値踏みの行（月 14・仏の勝ち）が出ない（ResolvePeace の呼びを確かめる）");
        Assert.True(System.IO.File.Exists(ep) && System.IO.File.ReadAllLines(ep).Skip(1).Select(l => l.Split((char)9)).Where(f => f.Length > 2 && f[0] == "3").Select(f => f[2]).Distinct().Count() >= 4,
            "前提が起きない：全表の走りで疫病の行が q=3 に 4 国そろって出ない（TriggerEpidemic の呼びを確かめる）");
    }

    // 組＝共有する状態を持つ file の束（束ごとに 1 つの bool）。表の名は書く表（Open の鍵）。
    private static readonly HashSet<string> NoOutputInThisRun = ["BuyShadow/Nationgood", "BuyShadow/Recipeout", "BuyShadow/Tradeskip", "BuyShadow/Sellr", "Cede/Impose"];   // (1673) Arrears は名簿から外した＝滞納が必ず出る盤面（ArrearsBoard）で比べる（(1668) c199rp は既定の盤面で滞納が出ず名簿に入れていた）。arrears_s の行の算術は ArrearsOnePredicateTests.T6・選ばない時の入口は CoupRndArrearsEntriesBuildNothingWhenTheirTableIsNotSelected が見る

    [Theory]
        [InlineData("Basisx/Landsale", "landsale_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Basisx/Landshare", "landshare_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("BuyShadow/BuyShadow", "s4cost_s,t1buy_s,tb_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("BuyShadow/MineCap", "minecap_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("BuyShadow/Nationgood", "nationgood_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("BuyShadow/Prodcap", "prodcap_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("BuyShadow/Recipeout", "recipeout_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("BuyShadow/Sellr", "sellr_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("BuyShadow/Tradeskip", "tradeskip_s,tskshadow_s,tsreg_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Cede/Cede", "cederule_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Cede/Crownpc", "crownpc_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Cede/Cpeace", "cpeace_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Cede/Wexit", "wexit_s")]   // (1399) 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Cede/Dep", "dep_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Cede/Impose", "imp_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Cede/Rule", "rule_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Cede/Unif", "formation2_s,tensionwhy_s,unifwar_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Lwk/Lwk", "lwk_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("PopClose/PopClose", "popclose_s")]   // (1261) 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Mintcap/Mintcap", "mintcap_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Mintcap/Mintreg", "mintreg_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Portch/Portch", "portch_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Pxstep/Pxstep", "pxstep_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Rk/Rponset", "rponset_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Rk/RulePower", "rponset_s,rulepeace_s,rulepower_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Rk/Score", "score_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("Silverst/Silverst", "silverst_s")]   // 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("War/Wars", "wars_s")]   // (1268) 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("War/Invade", "invade_s")]   // (1268) 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("War/Warpair", "warpair_s")]   // (1268) 束の中の 1 file だけを選ぶ（共有する状態を持つ組）
        [InlineData("SMALL", "nation_s,stock_s,wars_s,casualty_s,region_s,migration_s,pxmonth_s,scalars_s,aib_s,canal_s,class_s,disc_s,engineer_s,epi_s,goods_s,ideology_s,idn_s,invade_s,labor_s,monai_s,mongood_s,monlaw_s,pclamp_s,pxgoods_s,lawgate_s,reform_s,sbu_s,sf_s,fiscal_s")]   // ident.cfg の SMALL（計器つき 10 種の標準の読み手が読む 29 表）
        [InlineData("Admin", "admrule_s")]
        [InlineData("AiBuild", "aib_s")]
        [InlineData("Anchor", "anchor_s")]
        [InlineData("Arms", "armsfill_s")]
        [InlineData("Basisx", "cearn_s,cpop_s,landsale_s,landshare_s")]
        [InlineData("BuyShadow", "minecap_s,nationgood_s,prodcap_s,recipeout_s,s4cost_s,sellr_s,t1buy_s,tb_s,tradeskip_s,trnation_s,trrail_s,trroute_s,trstat_s,tskshadow_s,tsreg_s")]
        [InlineData("Cede", "cederule_s,cpeace_s,crownpc_s,dep_s,formation2_s,ideology_s,imp_s,monai_s,mongood_s,monlaw_s,parlseat_s,rule_s,tensionwhy_s,unifwar_s,warband_s,warentry_s,warpair_s,wexit_s")]
        [InlineData("Cess", "cess_s,cessp_s")]
        [InlineData("Clock", "clock_s")]
        [InlineData("Dipcool", "dipcool_s")]
        [InlineData("Discontent", "dcont_s")]
        [InlineData("Divhost", "divhost_s")]
        [InlineData("Fd", "fd_s")]
        [InlineData("Idn", "idn_s")]
        [InlineData("LawGate", "lawgate_s")]
        [InlineData("Lw", "labor_s")]
        [InlineData("Lwk", "lwk_s,pop_s,urxpd_s,urxrt_s")]
        [InlineData("Mintcap", "mintcap_s,mintreg_s")]
        [InlineData("PopClose", "popclose_s")]
        [InlineData("Paysale", "paysale2_s")]
        [InlineData("Capvan", "capvan_s")]   // (1736) 束（Tg.Capvan）
        [InlineData("Portch", "portch_s")]
        [InlineData("Facfloor2", "facfloor2_s")]   // (1435)
        [InlineData("Hdroom", "hdroom_s")]   // (1581)
        [InlineData("Marryin", "marryin_s")]   // (2196) 束（Tg.Marryin）
        [InlineData("Farmslot", "farmslot_s")]   // (2224) 束（Tg.Farmslot）
        [InlineData("Pe", "priceelas_s,pebudget_s")]   // (2254) 束（Tg.Pe）
        [InlineData("Rk", "nation_s,rponset_s,rulepeace_s,rulepower_s,score_s")]
        [InlineData("SatNeeds", "satneeds_s")]
        [InlineData("Sb", "sbu_s")]
        [InlineData("Scalars", "scalars_s")]
        [InlineData("Sf", "sf_s")]
        [InlineData("Silverst", "silverst_s")]
        [InlineData("SoldierVac", "soldiervac_s")]
        [InlineData("Subst", "subst_s")]
        [InlineData("U4", "consf_s")]
        [InlineData("War", "invade_s,warband_s,warentry_s,warpair_s,warpolity_s,wars_s")]   // (1268) 束
        [InlineData("Capskip", "capskip_s")]   // (1337) 束（(1329) c139sm で足した Tg.Capskip の群）
        [InlineData("Pc", "pband_s,pclear_s,pcost_s,ppower_s,pstaple_s")]   // (1483) 束（Tg.Pc の群＝月と清算の置き場を分け合う 5 表）
        [InlineData("Invfin", "invfin_s,invfinr_s")]   // (1478) 束（Tg.Invfin の群）
        [InlineData("Invfin/Invfin", "invfin_s")]   // (1478) 束の中の 1 表だけを選ぶ（入口の真偽を共有する組）
        [InlineData("Invfin/Invfinr", "invfinr_s")]   // (1478) 束の中の 1 表だけを選ぶ（入口の真偽を共有する組）
        [InlineData("Armycmd", "armycmd_s")]   // (1749) 束（Tg.Armycmd）
        [InlineData("Coup", "coupgate_s")]   // (1599) 束（Tg.Coup）
        [InlineData("Rnd", "rnd_s")]   // (1599) 束（Tg.Rnd）
        [InlineData("Arrears", "arrears_s")]   // (1599) 束（Tg.Arrears）
        [InlineData("Lrlock", "lrlock_s")]   // (1603) 束（Tg.Lrlock）
        [InlineData("Epi", "epi_s")]   // (1603) 束（Tg.Epi）
        [InlineData("Burscan", "burscan_s")]   // (1603) 束（Tg.Burscan）
        [InlineData("Class", "class_s")]   // (1603) 束（Tg.Class）
        [InlineData("Stock", "stock_s")]   // (1603) 束（Tg.Stock）
        [InlineData("Fiscal", "fiscal_s")]   // (1603) 束（Tg.Fiscal）
        [InlineData("Slotcmp", "slotcmp_s")]   // (1607) 束（Tg.Slotcmp）
        [InlineData("PeaceVa", "peaceva_s")]   // (1651) 束（PvMonths の閉じ＝Tg に依らない通しの月の置き場）
        [InlineData("DiscStale", "discstale_s")]   // (1654) c196dr 束（DiscStaleAccs＝発見の判定の段の頭の数え）
    public void SelectedGroupIsByteIdenticalToFullRun(string group, string csv)
    {
        bool arrears = group == "Arrears";   // (1673) 0 の㊻：Arrears は滞納が必ず出る盤面（ArrearsBoard）で全表の走りと比べる
        var full = arrears ? ArrearsFull.Value : Full.Value;
        var sel = Run(csv, arrears ? ArrearsBoard : null);
        int compared = 0;
        foreach (var t in csv.Split(','))
        {
            string a = Path(full, t), b = Path(sel, t);
            Assert.True(System.IO.File.Exists(a) == System.IO.File.Exists(b), $"{group}/{t}：出力の有無が全表の走りと違う");
            if (!System.IO.File.Exists(a)) continue;
            if (t is "clock_s" or "burscan_s") { compared++; continue; }   // 走査の時計（Stopwatch の刻み）を書く表（clock_s・burscan_s）＝バイトは走るたびに揺れる（出力の有無だけ比べる）
            Assert.True(Bytes(a).AsSpan().SequenceEqual(Bytes(b)), $"{group}/{t}：選んだ表のバイトが全表の走りと一致しない {FirstDiff(a, b)}");
            compared++;
        }
        // 出力が両方とも無いまま緑になる群＝この走り（4 国・種 1789）では表が出ない群（(1262) c129sb で数えた 6 群）。ここに無い群で比べた表が 0 本なら赤＝新しい空振りを見逃さない。
        if (!NoOutputInThisRun.Contains(group)) Assert.True(compared > 0, $"{group}：対照＝比べた表が 0 本（出力が両方とも無いまま緑になる）");
        else Assert.True(compared == 0, $"{group}：表が出るようになった＝NoOutputInThisRun の名簿から外す");
        Assert.True(sel.State <= full.State, $"{group}：選ばない表の積算が全表の走りより多い");
        try { System.IO.Directory.Delete(sel.Dir, true); } catch { }
    }

    // 閉じた file の累積の置き場（辞書・ConditionalWeakTable）。nation_s だけを選ぶ走りで空のまま、全表の走りでは溜まる。
    /// <summary>(2284) 0 の 341 表ごとの門 Tg.Inherit（inheritintent_s・inheritpar_s）で閉じた置き場。全表の走りで溜まるかは軌道に依る（短い走りで州の移りが起きるとは限らない＝(2193)・(2276) の件）ので ClosedAccs の〈全表の走りで溜まる〉対照には入れず、選ばない走りで溜まっていない事だけを見る（溜まる事の対照と閉じの直の確かめは InstrumentFixes2284Tests.T2）。</summary>
    private static readonly string[] ClosedWhenPresent = ["InheritAccs", "InheritRegs", "InheritOwnStarts"];
    private static readonly string[] ClosedAccs = ["PeRegs", "PeClears", "PeSinks", "SlotcmpAccs", "PcMonthAccs","PcClearAccs", "PrcSinks", "AibAccs", "LwSteps", "SbAccs", "NgAccs", "PxAccs", "PopCloseAccs", "SoldierVacAccs", "MintregAccs", "MintcapAccs", "SatNeedsAccs", "UnifStates", "RpStates", "SubstSinks", "DivhostAccs", "WarSts", "CpIterFlags", "CpStates", "NgEvs", "PxSinks", "CkSinks", "CkWorlds", "CrownPrevs", "CrownSinks", "CrownSrcs", "FdDiags", "InvfinNats", "InvfinRegs", "InvfinSinks", "PvMonths", "PvStates", "DiscStaleAccs"];   // (1322) 後ろの 5 つは (1268) で入口を閉じたのに置き場の名簿が無かった物（CpIter・CpMonth・HabitLgStep・NgRegionMoved・PxstepTable の閉じを外すと赤になる）。(1329) CpStates は CpMonth に加えて CpBefore・CmBefore の入口も閉じた（Cpmed・Dep・Impose・War の読み口は各自の Tg の門の内）＝擬似の欄 CpStates.Month をやめて本物の置き場で数える

    [Fact]
    public void UnselectedTablesAccumulateNothing()
    {
        var full = Full.Value;
        var sel = Run("nation_s");
        var missing = ClosedAccs.Where(f => full.Fields.GetValueOrDefault(f) == 0).ToList();
        Assert.True(missing.Count == 0, "対照：全表の走りで溜まらない置き場がある " + string.Join(",", missing));
        var leaked = ClosedAccs.Concat(ClosedWhenPresent).Where(f => sel.Fields.GetValueOrDefault(f) > 0).ToList();
        Assert.True(leaked.Count == 0, "選ばない表の積算が溜まっている（入口の閉じが効いていない）：" + string.Join(",", leaked));
        try { System.IO.Directory.Delete(sel.Dir, true); } catch { }
    }

    /// <summary>(1322) 置き場を数える：nation_s だけを選ぶ走りでも溜まる置き場は、名簿（OpenStores＝入口を閉じていない置き場）か ClosedAccs に入っていなければ赤。
    /// 新しい置き場が閉じられないまま足されたら赤＝閉じる（ClosedAccs へ）か、閉じない理由を書いて名簿へ足す（走る試験の順で現れる置き場もあるため、名簿の物が現れないことは赤にしない）。</summary>
    // (2193) c337we RationRows（侵略の糧食・入口は Instruments.On だけで閉じていない）と SpWorlds（stproc_s の国家の購入・同じ）を名簿へ足した：開幕から陸の余りの門で侵略と戦時の購入がこの走りの短い期間に起き、置き場に入った（入口は元から開いている＝旧の軌道で起きなかっただけ・★(764) 軌道の件数の写し）
    // (2276) 合流が InheritAccs（州の移りの前に国営の注文を控える・Territory.TransferRegion から・入口は Instruments.On だけで閉じていない＝同じ入口の InheritRegs は元から名簿）を名簿へ足した：助走の天候の線と受けた教育の線を合わせた軌道で、この走りの短い期間に州の移りが起きて置き場に入った（どちらの線だけの木でも起きない・計器と Territory.cs の字は着手前と同じ・★(764) 軌道の件数の写し・(2193) と同じ扱い）。表ごとの門で閉じる直しは起票する
    private static readonly string[] OpenStores = ["RationRows", "SpWorlds", "ConAccs", "Dips", "Flows", "InheritBorns", "InheritSinks", "MerchBufs", "MerchSinks", "MerchSteps", "MonSinks", "MonWs", "PopOwner", "PortAccs", "RailAccs", "TgtMonth", "Sinks", "StartGates", "States", "TrAccs", "UrxPpStates", "UrxRtStates", "UrxStates", "WarPushes", "AreaCache", "_monLawNames"];   // (1881) c260tt TgtMonth を足した（RailAccs と同じ月の輸送の段の頭で溜まる＝trnation_s の targetMonthMinMaxShare）。(1329) 今ある 25 の置き場（(1322) の 44 から CpStates・CmStates・BxNats・BxRegs・CkSinks・CkWorlds・CrownPrevs・CrownSinks・CrownSrcs・FdDiags・HabitlgSinks の 11 本を閉じた）＝入口を閉じていない置き場の名簿。新しい置き場が足されると赤・閉じたら名簿から外す。
    // 閉じていない理由（1 行）：Sinks・States・PopOwner・Flows・StartGates・Dips・ConAccs・PortAccs・RailAccs・TgtMonth・TrAccs＝nation_s ほか全ての表が共有する土台の置き場（閉じる＝計器の土台の作り直し）／InheritBorns・InheritSinks＝inheritintent_s は Instruments.Open を通らず選びに依らず Q の行を書く表（BYPASS）で、置き場は表の関数の中＝閉じると Q の行の字が変わる（(2284) で InheritAccs・InheritRegs・InheritOwnStarts は閉じた）／Merch*・Mon*・Urx*・WarPushes＝表ごとの入口の門（Tg）がまだ無い（00一覧 0 の① に残す）／AreaCache・_monLawNames＝この走りでは現れない（走る試験の順で現れる）

    [Fact]
    public void OpenStoresAreExactlyTheNamedOnes()
    {
        var sel = Run("nation_s");
        var unnamed = sel.Fields.Keys.Where(f => !ClosedAccs.Contains(f) && !OpenStores.Contains(f)).OrderBy(f => f, StringComparer.Ordinal).ToList();
        Assert.True(unnamed.Count == 0, "nation_s だけの走りで溜まる置き場が名簿に無い（閉じるか名簿へ足す）：" + string.Join(",", unnamed));
        try { System.IO.Directory.Delete(sel.Dir, true); } catch { }
    }

    /// <summary>(1322) 入口を直に呼ぶ番人：NgRegionMoved（nationgood_s）は〔(1849) HabitLgStep（habitlg_s）は表ごと消した〕、走りでは置き場が四半期の末に空になる・州の移りが無い、のため件数では閉じの外れを拾えない
    /// （突然変異で外しても全表の走りの比べが緑だった）。表を選ばないで呼んだ州の鍵が置き場に残らないことを見る（対照：選ぶと鍵が入る）。</summary>
    [Fact]
    public void DirectEntriesLeaveNoKeyWhenTheirTableIsNotSelected()
    {
        var sim = Make(); var w = sim.Nations[0].World; var r = w.Regions[0];
        Assert.NotNull(w.Diplomacy);
        bool Has(string field, object key)
        {
            var v = typeof(Instruments).GetField(field, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(null)!;
            foreach (var kv in (IEnumerable)v) if (ReferenceEquals(kv.GetType().GetProperty("Key")!.GetValue(kv), key)) return true;
            return false;
        }
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_ihd_" + Guid.NewGuid().ToString("N"));
        try
        {
            Instruments.SelectTables("nation_s"); Instruments.Configure(dir, "*");
            Instruments.NgRegionMoved(w, r);
            Assert.False(Has("NgEvs", w.Diplomacy!), "nationgood_s を選ばないのに NgRegionMoved が置き場へ積んだ（入口の閉じが外れている）");
            Instruments.Configure(null, null);
            Instruments.SelectTables("nationgood_s"); Instruments.Configure(dir, "*");
            Instruments.NgRegionMoved(w, r);
            Assert.True(Has("NgEvs", w.Diplomacy!), "対照：nationgood_s を選ぶと NgRegionMoved が積まない（試験の前提が崩れた）");
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>(1337) c140nt 入口を直に呼ぶ番人：Tg.Capskip の 3 つの門（CapSkip・CapSkipDedup・CapskipTable）は、4 国・種 1789 の走りでは容量で飛ばした売り手が出ず、件数では外れを拾えない
    /// （(1329) の突然変異 M5 は CapSkip と CapSkipDedup の門を一緒に外しただけで、Dedup だけ・CapskipTable だけは未確認だった）。表を選ばないで呼んだ国・シムの鍵が置き場に残らないことを見る（対照：選ぶと鍵が入る）。</summary>
    [Fact]
    public void CapskipDirectEntriesLeaveNoKeyWhenTheirTableIsNotSelected()
    {
        var sim = Make(); var w = sim.Nations[0].World; var r = w.Regions[0];
        var table = typeof(Instruments).GetMethod("CapskipTable", BindingFlags.Static | BindingFlags.NonPublic)!;
        bool Has(string field, object key)
        {
            var v = typeof(Instruments).GetField(field, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)!.GetValue(null)!;
            foreach (var kv in (IEnumerable)v) if (ReferenceEquals(kv.GetType().GetProperty("Key")!.GetValue(kv), key)) return true;
            return false;
        }
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_ihc_" + Guid.NewGuid().ToString("N"));
        try
        {
            // 1) CapSkipDedup だけ：CkWorlds に国の鍵が入るか
            Instruments.SelectTables("nation_s"); Instruments.Configure(dir, "*");
            Instruments.CapSkipDedup(w, 0, 1.0, 1.0);
            Assert.False(Has("CkWorlds", w), "capskip_s を選ばないのに CapSkipDedup が置き場へ積んだ（Dedup の入口の閉じが外れている）");
            Instruments.Configure(null, null);
            Instruments.SelectTables("capskip_s"); Instruments.Configure(dir, "*");
            Instruments.CapSkipDedup(w, 0, 1.0, 1.0);
            Assert.True(Has("CkWorlds", w), "対照：capskip_s を選ぶと CapSkipDedup が積まない（試験の前提が崩れた）");
            Instruments.Configure(null, null);
            // 2) CapSkip だけ（別の国で）：Dedup の門を通らない入口
            var w2 = sim.Nations[1].World; var r2 = w2.Regions[0];
            Instruments.SelectTables("nation_s"); Instruments.Configure(dir, "*");
            Instruments.CapSkip(w2, 0, r2.Markets[0], r2.Markets[0], r2, 1.0, true, 0.0);
            Assert.False(Has("CkWorlds", w2), "capskip_s を選ばないのに CapSkip が置き場へ積んだ（CapSkip の入口の閉じが外れている）");
            Instruments.Configure(null, null);
            // 3) CapskipTable だけ：CkSinks にシムの鍵が入るか
            Instruments.SelectTables("nation_s"); Instruments.Configure(dir, "*");
            table.Invoke(null, [sim, 1789UL, 0]);
            Assert.False(Has("CkSinks", sim), "capskip_s を選ばないのに CapskipTable が置き場へ積んだ（Table の入口の閉じが外れている）");
            Instruments.Configure(null, null);
            Instruments.SelectTables("capskip_s"); Instruments.Configure(dir, "*");
            table.Invoke(null, [sim, 1789UL, 0]);
            Assert.True(Has("CkSinks", sim), "対照：capskip_s を選ぶと CapskipTable が積まない（試験の前提が崩れた）");
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>(1322) Nationgood 群（nationgood_s）は 4 国・種 1789 の走りでは年の間隔（NgEveryYears＝10）のため出力が無い＝NoOutputInThisRun で比べられなかった。間隔を 1 年にして、出力が出る走りで全表の走りと選んだ表のバイトを比べる。</summary>
    [Fact]
    public void NationgoodGroupWithOutputIsByteIdenticalToFullRun()
    {
        int saved = Instruments.NgEveryYears;
        Instruments.NgEveryYears = 1;
        try
        {
            var full = Run(null); var sel = Run("nationgood_s");
            string a = Path(full, "nationgood_s"), b = Path(sel, "nationgood_s");
            Assert.True(System.IO.File.Exists(a) && System.IO.File.Exists(b), "対照：nationgood_s が出ない走り（間隔を 1 年にしても出力が無い）");
            Assert.True(new System.IO.FileInfo(a).Length > 200, "対照：nationgood_s が見出しだけ");
            Assert.True(Bytes(a).AsSpan().SequenceEqual(Bytes(b)), "nationgood_s：選んだ表のバイトが全表の走りと一致しない " + FirstDiff(a, b));
            Assert.True(sel.State <= full.State, "選ばない表の積算が全表の走りより多い");
            try { System.IO.Directory.Delete(full.Dir, true); System.IO.Directory.Delete(sel.Dir, true); } catch { }
        }
        finally { Instruments.NgEveryYears = saved; }
    }

    /// <summary>(1599) c182ip 入口を直に呼ぶ番人：coupgate_s・rnd_s・arrears_s を選ばなければ、CoupGate は行を組まず、RndFold は表を開かず、ArrearsMonth は置き場を作らない
    /// （選ぶと組む・開く・作る＝対照）。期待値は同じ入口を表を選んだ設定で呼んだ結果＝門を外すと選ばない側が赤になる。</summary>
    [Fact]
    public void CoupRndArrearsEntriesBuildNothingWhenTheirTableIsNotSelected()
    {
        var sim = Make(); var w = sim.Nations[0].World;
        var bf = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        var sinkOf = typeof(Instruments).GetMethod("SinkOf", bf)!; var rndFold = typeof(Instruments).GetMethod("RndFold", bf)!;
        object RndSink(string csv, string dir)
        {
            Instruments.SelectTables(csv); Instruments.Configure(dir, "*");
            var sk = sinkOf.Invoke(null, [sim, 1789UL])!;
            rndFold.Invoke(null, [sk, 1789UL, w, 0]);
            return sk;
        }
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_ihp_" + Guid.NewGuid().ToString("N"));
        try
        {
            // coupgate_s
            Instruments.SelectTables("nation_s"); Instruments.Configure(dir, "*");
            Instruments.CoupGate(w, Polity.Republic, 0.1, 0.2, 0.5, 0.3, 1.0, 1.0);
            Assert.False(Instruments.CoupRowPending(w), "coupgate_s を選ばないのに CoupGate が行を組んだ（入口の閉じが外れている）");
            Instruments.Configure(null, null);
            Instruments.SelectTables("coupgate_s"); Instruments.Configure(dir, "*");
            Instruments.CoupGate(w, Polity.Republic, 0.1, 0.2, 0.5, 0.3, 1.0, 1.0);
            Assert.True(Instruments.CoupRowPending(w), "対照：coupgate_s を選ぶと CoupGate が行を組まない（試験の前提が崩れた）");
            Instruments.Configure(null, null);
            // arrears_s（On の読みは入口の中の 1 回）
            var w2 = sim.Nations[1].World;
            Instruments.SelectTables("nation_s"); Instruments.Configure(dir, "*");
            Instruments.ArrearsMonth(w2, w2.Coef, 0.0, 0.0);
            Assert.Null(Instruments.ArrearsPeek(w2));
            Instruments.Configure(null, null);
            Instruments.SelectTables("arrears_s"); Instruments.Configure(dir, "*");
            Instruments.ArrearsMonth(w2, w2.Coef, 0.0, 0.0);
            Assert.NotNull(Instruments.ArrearsPeek(w2));   // 対照：選ぶと置き場ができる
            Instruments.Configure(null, null);
            // rnd_s
            var f = sinkOf.ReturnType.GetField("Rnd")!;
            Assert.Null(f.GetValue(RndSink("nation_s", dir)));
            Instruments.Configure(null, null);
            Assert.NotNull(f.GetValue(RndSink("rnd_s", dir)));   // 対照：選ぶと表を開く
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>(1599) wexit_s の入口：cederule_s だけを選ぶ（Tg.Cede は真・Tg.Wexit は偽）走りで WexitRow が行の置き場（WxStates）を作らない。対照：全表の走りでは作る。</summary>
    [Fact]
    public void WexitRowKeepsNoStateWhenOnlyAnotherCedeTableIsSelected()
    {
        var full = Full.Value; var sel = Run("cederule_s");
        Assert.True(full.Fields.GetValueOrDefault("WxStates") > 0, "対照：全表の走りで WxStates が空（戦争が起きない・前提が崩れた）");
        Assert.True(sel.Fields.GetValueOrDefault("WxStates") == 0, "wexit_s を選ばないのに WexitRow が置き場を作った（Tg.Wexit の閉じが外れている）");
        try { System.IO.Directory.Delete(sel.Dir, true); } catch { }
    }

    /// <summary>(1603) c183ig 入口を直に呼ぶ番人：lrlock_s・class_s・stock_s を選ばなければ LrlockFold・ClassRows・StockRow は書き手を開かない（選ぶと開く＝対照）。
    /// epi_s・burscan_s を選ばなければ EpidemicHit は行を溜めず BurTime は積算しない。fiscal_s を選ばなければ月の財政の行を組まない。突然変異（Tg の門を外す）で選ばない側が赤になる。</summary>
    [Fact]
    public void LrlockClassStockEpiBurscanFiscalBuildNothingWhenTheirTableIsNotSelected()
    {
        var sim = Make(); var w = sim.Nations[0].World;
        var bf = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        var I = typeof(Instruments);
        var sinkOf = I.GetMethod("SinkOf", bf)!; var sOf = I.GetMethod("S", bf)!;
        var lrFold = I.GetMethod("LrlockFold", bf)!; var classRows = I.GetMethod("ClassRows", bf)!; var stockRow = I.GetMethod("StockRow", bf)!;
        var skType = sinkOf.ReturnType;
        object? Sink(string csv, string dir, Action<object> call, string field)
        {
            Instruments.SelectTables(csv); Instruments.Configure(dir, "*");
            var sk = sinkOf.Invoke(null, [sim, 1789UL])!;
            call(sk);
            var v = skType.GetField(field)!.GetValue(sk);
            Instruments.Configure(null, null);
            return v;
        }
        string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_ihq_" + Guid.NewGuid().ToString("N"));
        try
        {
            void Lr(object sk) => lrFold.Invoke(null, [sk, 1789UL, w, 0]);
            void Cl(object sk) => classRows.Invoke(null, [sk, 1789UL, "open", w, sOf.Invoke(null, [w])!, false]);
            void St(object sk) => stockRow.Invoke(null, [sk, 1789UL, "open", w, false]);
            Assert.Null(Sink("nation_s", dir, Lr, "Lrlock")); Assert.NotNull(Sink("lrlock_s", dir, Lr, "Lrlock"));
            Assert.Null(Sink("nation_s", dir, Cl, "Class")); Assert.NotNull(Sink("class_s", dir, Cl, "Class"));
            Assert.Null(Sink("nation_s", dir, St, "Stock")); Assert.NotNull(Sink("stock_s", dir, St, "Stock"));
            // epi_s・burscan_s：入口を直に呼ぶ
            var reg = w.Regions[0];
            Instruments.SelectTables("nation_s"); Instruments.Configure(dir, "*");
            Instruments.EpidemicHit(w, reg, 0, 0.1, 0.2, 0.1, 100.0, 1.0); Instruments.BurTime(w, 5);
            Assert.False(Instruments.EpiRowsPending(w), "epi_s を選ばないのに EpidemicHit が行を溜めた（Tg.Epi の閉じが外れている）");
            Assert.Equal(0, Instruments.BurCallsOf(w));
            Instruments.Configure(null, null);
            Instruments.SelectTables("epi_s,burscan_s"); Instruments.Configure(dir, "*");
            Instruments.EpidemicHit(w, reg, 0, 0.1, 0.2, 0.1, 100.0, 1.0); Instruments.BurTime(w, 5);
            Assert.True(Instruments.EpiRowsPending(w), "対照：epi_s を選ぶと EpidemicHit が行を溜めない");
            Assert.Equal(1, Instruments.BurCallsOf(w));
        }
        finally { Instruments.Configure(null, null); Instruments.SelectTables(null); try { System.IO.Directory.Delete(dir, true); } catch { } }
    }

    /// <summary>(1603) fiscal_s の入口：nation_s だけを選ぶ走りで 1 四半期進めても月の財政の行（st.Rows）は溜まらない。対照：fiscal_s を選ぶと溜まる。</summary>
    [Fact]
    public void FiscalMonthRowsAreNotBuiltWhenNotSelected()
    {
        int Pending(string csv)
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pob_ihf_" + Guid.NewGuid().ToString("N"));
            Instruments.SelectTables(csv); Instruments.Configure(dir, "*");
            try
            {
                var sim = Make();
                Instruments.Phase(sim, 1789UL, "open"); sim.StartWarmup(); Instruments.Phase(sim, 1789UL, "warm");
                sim.StepQuarter();
                int n = 0; foreach (var nat in sim.Nations) n += Instruments.FiscalRowsPending(nat.World);
                return n;
            }
            finally { Instruments.Configure(null, null); Instruments.SelectTables(null); try { System.IO.Directory.Delete(dir, true); } catch { } }
        }
        Assert.True(Pending("fiscal_s") > 0, "対照：fiscal_s を選んでも月の行が溜まらない（試験の前提が崩れた）");
        Assert.Equal(0, Pending("nation_s"));
    }

    /// <summary>全ての表を 1 本ずつ単独で選ぶ（環境変数 POB_IH_EXHAUSTIVE=1 のときだけ・約 5 分）。束に入れ損ねた共有する状態をここで拾う。</summary>
    /// <summary>環境変数 POB_IH_EXHAUSTIVE=1 が無いときは Skip（(1262) c129sb：以前は黙って return して緑に数えていた＝走っていないのに通ったと読めた）。</summary>
    private sealed class FactIfExhaustiveAttribute : FactAttribute
    {
        public FactIfExhaustiveAttribute()
        {
            if (System.Environment.GetEnvironmentVariable("POB_IH_EXHAUSTIVE") != "1") Skip = "POB_IH_EXHAUSTIVE=1 のときだけ走る（約 5 分）";
        }
    }

    [FactIfExhaustive]
    public void EveryTableAloneIsByteIdenticalToFullRun()
    {
        var full = Full.Value;
        var names = System.IO.Directory.GetFiles(full.Dir, "*_s1789.tsv").Select(f => System.IO.Path.GetFileName(f)[..^"1789.tsv".Length]).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var bad = new List<string>();
        foreach (var t in names)
        {
            if (t is "clock_s" or "burscan_s") continue;
            var sel = Run(t);
            string a = Path(full, t), b = Path(sel, t);
            if (!System.IO.File.Exists(b) || !Bytes(a).AsSpan().SequenceEqual(Bytes(b))) bad.Add(t + " " + (System.IO.File.Exists(b) ? FirstDiff(a, b) : "出力なし"));
            try { System.IO.Directory.Delete(sel.Dir, true); } catch { }
        }
        Assert.True(bad.Count == 0, "単独で選ぶと全表の走りと違う表：" + string.Join(" | ", bad));
    }
}
