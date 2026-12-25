using System.Reflection;
using PriceOfBread.SimCore;
using Xunit.Abstractions;
using Xunit.Sdk;

[assembly: Xunit.TestFramework("PriceOfBread.Tests.SharedRunGuardFramework", "PriceOfBread.Tests")]

namespace PriceOfBread.Tests;

/// <summary>(1579) c178zh：試験どうしで共有している走行（Lazy の静的な走行）を、どの試験も書き換えていないことの番人。
/// 共有の走行は作った直後に 1 度だけ指紋（主な量のハッシュ）を取り、全ての試験が終わった後（アセンブリの終わりの直前）にもう一度取って比べる。
/// 食い違えば「共有した走行を書き換えた試験がある」＝アセンブリの後始末の失敗として赤で出る（個々の試験の緑には隠れない）。
/// 指紋は計算が軽い量だけ（日数・各国の貨幣・国庫・層ごとの人口・外交のログの長さ・世界価格）＝StateDigest の全木たどりは使わない（61 カ国で重い）。</summary>
internal static class SharedRunGuard
{
    private static readonly System.Collections.Generic.List<(string Name, MultiNationSim Sim, ulong Fp)> Runs = new();
    internal static int Registered { get { lock (Runs) return Runs.Count; } }

    private static ulong Mix(ulong h, ulong v) { h ^= v + 0x9E3779B97F4A7C15UL + (h << 6) + (h >> 2); h *= 0xFF51AFD7ED558CCDUL; return h ^ (h >> 33); }
    private static ulong D(double x) => (ulong)System.BitConverter.DoubleToInt64Bits(x);

    internal static ulong Fingerprint(MultiNationSim sim)
    {
        ulong h = 1469598103934665603UL;
        h = Mix(h, (ulong)sim.Nations.Count);
        foreach (var n in sim.Nations)
        {
            var w = n.World;
            h = Mix(h, (ulong)w.Tick); h = Mix(h, D(w.TotalMoney.Value)); h = Mix(h, D(w.Treasury.Value)); h = Mix(h, D(w.BaseMoney.Value));
            foreach (var r in w.Regions) foreach (var p in r.Pops) h = Mix(h, D(p.Size));   // 人口は層ごと＝国の和では、層の端数のずれと層の間の移し替えが消える
            h = Mix(h, D(w.Legitimacy)); h = Mix(h, (ulong)w.Regions.Count);
        }
        h = Mix(h, (ulong)sim.Diplomacy.Log.Count); h = Mix(h, (ulong)sim.Diplomacy.Wars.Count);
        for (int g = 0; g < sim.Market.Price.Count; g++) h = Mix(h, D(sim.Market.Price[g]));
        return h;
    }

    /// <summary>走行を作った直後に呼ぶ。同じ走行を 2 度登録しない。戻り値は走行そのもの（呼び手が続けて書ける）。</summary>
    internal static MultiNationSim Register(string name, MultiNationSim sim)
    {
        ulong fp = Fingerprint(sim);
        lock (Runs) { if (!Runs.Exists(r => ReferenceEquals(r.Sim, sim))) Runs.Add((name, sim, fp)); }
        return sim;
    }

    /// <summary>登録した走行のうち指紋が変わった物の名を返す（全て同じなら空）。</summary>
    internal static System.Collections.Generic.List<string> Changed()
    {
        var bad = new System.Collections.Generic.List<string>();
        lock (Runs) foreach (var r in Runs) if (Fingerprint(r.Sim) != r.Fp) bad.Add(r.Name);
        return bad;
    }

    /// <summary>突然変異の確かめ用：指紋を全ての走行について取り直し、名と一致の可否を返す（試験の後始末の判定と同じ式）。</summary>
    internal static void ThrowIfChanged()
    {
        var bad = Changed();
        if (bad.Count > 0) throw new System.InvalidOperationException("共有した走行を書き換えた試験がある：" + string.Join("・", bad));
    }
}

/// <summary>全ての試験が終わった後にだけ <see cref="SharedRunGuard.ThrowIfChanged"/> を呼ぶ（xunit の組み立ての走らせ手の終わりの直前＝後始末の失敗として赤）。</summary>
public sealed class SharedRunGuardFramework : XunitTestFramework
{
    public SharedRunGuardFramework(IMessageSink diagnosticMessageSink) : base(diagnosticMessageSink) { }
    protected override ITestFrameworkExecutor CreateExecutor(AssemblyName assemblyName) => new Executor(assemblyName, SourceInformationProvider, DiagnosticMessageSink);

    private sealed class Executor : XunitTestFrameworkExecutor
    {
        public Executor(AssemblyName assemblyName, ISourceInformationProvider sourceInformationProvider, IMessageSink diagnosticMessageSink)
            : base(assemblyName, sourceInformationProvider, diagnosticMessageSink) { }
        protected override async void RunTestCases(System.Collections.Generic.IEnumerable<IXunitTestCase> testCases, IMessageSink executionMessageSink, ITestFrameworkExecutionOptions executionOptions)
        {
            using var runner = new GuardRunner(TestAssembly, testCases, DiagnosticMessageSink, executionMessageSink, executionOptions);
            await runner.RunAsync();
        }
    }

    private sealed class GuardRunner : XunitTestAssemblyRunner
    {
        public GuardRunner(ITestAssembly testAssembly, System.Collections.Generic.IEnumerable<IXunitTestCase> testCases, IMessageSink diagnosticMessageSink, IMessageSink executionMessageSink, ITestFrameworkExecutionOptions executionOptions)
            : base(testAssembly, testCases, diagnosticMessageSink, executionMessageSink, executionOptions) { }
        protected override System.Threading.Tasks.Task BeforeTestAssemblyFinishedAsync()
        {
            try { SharedRunGuard.ThrowIfChanged(); } catch (System.Exception e) { Aggregator.Add(e); }
            return base.BeforeTestAssemblyFinishedAsync();
        }
    }
}
