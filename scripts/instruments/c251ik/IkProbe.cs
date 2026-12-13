// (1845) c251ik の使い捨ての台本（事前登録の測り直し）：休眠の探しの順番の札の鍵の 3 つの形
// (a) 今の互換 (b) 番号 g（互換なし） (c) 財の名の FNV-1a を、同じ木・同じ種で並べる。
// 出力は IK_OUT（既定 D:/PoB_work/c251ik_work/probe_out）へ。InternationalMarket.IkMode は使い捨ての木だけの切り替え。
using System.Reflection;
using System.Text;
using PriceOfBread.SimCore;
using Xunit;

namespace PriceOfBread.Tests;

public class IkProbe
{
    static readonly string Out = Environment.GetEnvironmentVariable("IK_OUT") ?? "D:/PoB_work/c251ik_work/probe_out";
    static readonly string[] ModeName = ["a_compat", "b_index", "c_name"];

    static readonly FieldInfo[] MktF = typeof(Market).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => f.FieldType == typeof(double)).ToArray();
    static readonly FieldInfo[] PopF = typeof(Pop).GetFields(BindingFlags.Public | BindingFlags.Instance).Where(f => f.FieldType == typeof(double)).ToArray();

    static ulong Mix(ulong h, double x) { h ^= (ulong)BitConverter.DoubleToInt64Bits(x); h *= 1099511628211UL; return h; }

    static (ulong mk, ulong pp) Fingerprint(MultiNationSim sim)
    {
        ulong mk = 14695981039346656037UL, pp = 14695981039346656037UL;
        foreach (var s in sim.Nations)
            foreach (var r in s.World.Regions)
            {
                foreach (var m in r.Markets) foreach (var f in MktF) mk = Mix(mk, (double)f.GetValue(m)!);
                foreach (var p in r.Pops) foreach (var f in PopF) pp = Mix(pp, (double)f.GetValue(p)!);
            }
        return (mk, pp);
    }

    [Fact]
    public void Probe()
    {
        Directory.CreateDirectory(Out);
        for (int mode = 0; mode < 3; mode++)
        {
            InternationalMarket.IkMode = mode;
            // 3 国（英・普・仏・種 1789）の日ごとの指紋（市場と POP の double の欄の全て）
            var sb = new StringBuilder("day\tmarketHash\tpopHash\n");
            var sim = new MultiNationSim([NationConfig.Britain(), NationConfig.Prussia(), NationConfig.France()], seed: 1789);
            for (int d = 1; d <= 720; d++)
            {
                sim.StepDay();
                var (mk, pp) = Fingerprint(sim);
                sb.Append(d).Append('\t').Append(mk.ToString("x16")).Append('\t').Append(pp.ToString("x16")).Append('\n');
            }
            File.WriteAllBytes(Path.Combine(Out, $"daily3_{ModeName[mode]}.tsv"), Encoding.UTF8.GetBytes(sb.ToString()));

            // 40 四半期の全国の道（WriterRatchetTests の Cost40 と同じ助走を含む道）
            InternationalMarket.CntIdleSkips = 0;
            var res = SelfPlayMatch.Run(1, 40, null, lean: true);
            var cost = res.Cost ?? new long[CostLedger.Count];
            var sc = new StringBuilder("name\tcount\n");
            sc.Append("CntIdleSkips\t").Append(InternationalMarket.CntIdleSkips).Append('\n');
            for (int i = 0; i < cost.Length; i++) sc.Append(CostLedger.Names[i]).Append('\t').Append(cost[i]).Append('\n');
            File.WriteAllBytes(Path.Combine(Out, $"cost40_{ModeName[mode]}.tsv"), Encoding.UTF8.GetBytes(sc.ToString()));
        }
        InternationalMarket.IkMode = 0;
    }
}
