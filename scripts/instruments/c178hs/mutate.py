# (1575) c178hs の突然変異 μ1〜μ11 を使い捨ての木に 1 本ずつ当てる（バイトで読み書き＝改行を保つ）。
# 使い方: python -I -X utf8 mutate.py <木の根> <μ の名>   （μ1..μ11・元に戻すのは git checkout）
import sys

root, mu = sys.argv[1], sys.argv[2]
M = {
    "mu1": ("PriceOfBread.SimCore/Diplomacy.cs", [
        ("d._projStep = new Dictionary<long, double>(); }\n        public void Dispose() => _d._projStep = _prev;",
         "d._projStep ??= new Dictionary<long, double>(); }\n        public void Dispose() { _ = _prev; }"),   # (1575) 後半：ProjectionBypass にも同じ Dispose があるので器の作りと 1 つに束ねる
    ]),
    "mu2": ("PriceOfBread.SimCore/CapitalMarket.cs", [
        ("[System.ThreadStatic] private static Dictionary<World, List<Pop>>? _stageInvestors;",
         "[System.ThreadStatic] private static Dictionary<World, List<Pop>>? _stageInvestors;\n    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, List<Pop>> _keepInv = new();"),
        ("foreach (var w in worlds) d[w] = BuildInvestors(w);", "foreach (var w in worlds) d[w] = _keepInv.GetValue(w, BuildInvestors);"),
    ]),
    "mu3": ("PriceOfBread.SimCore/SeaGraph.cs", [
        ("return SourceTreeCache.GetOrAdd((s, cfg), _ =>", "return SourceTreeCache.GetOrAdd((s, 0), _ =>"),
    ]),
    "mu4": ("PriceOfBread.SimCore/Territory.cs", [
        ("        if (!same)\n", "        if (t.Regs.Length == 0)\n"),
    ]),
    "mu5": ("PriceOfBread.SimCore/Government.cs", [
        ("internal static PolicyPreferences.Profile PrefFor(World w, PrefShare? share) => share is null ? PolicyPreferences.Build(w) : share.Profile ??= PolicyPreferences.Build(w);",
         "private static PolicyPreferences.Profile? _carry;\n    internal static PolicyPreferences.Profile PrefFor(World w, PrefShare? share) => share is null ? PolicyPreferences.Build(w) : share.Profile ??= _carry ??= PolicyPreferences.Build(w);"),
    ]),
    # (1575) 後半：反証役の指摘の直しに当てる突然変異（μ6〜μ11）
    "mu6": ("PriceOfBread.SimCore/Diplomacy.cs", [
        ("        _suzOf = null;   // (1575) S05-074 宗主の表を作り直す\n", ""),
    ]),
    "mu7": ("PriceOfBread.SimCore/Instruments/InstrumentsWar.cs", [
        ("    internal static void WarEval(Diplomacy d, Coefficients c, Power great, Power target, string reason)\n    {\n        using var projBypass = new Diplomacy.ProjectionBypass(d);",
         "    internal static void WarEval(Diplomacy d, Coefficients c, Power great, Power target, string reason)\n    {\n        "),
    ]),
    "mu8": ("PriceOfBread.SimCore/Diplomacy.cs", [
        ("internal ProjectionBypass(Diplomacy d) { _d = d; _prev = d._projStep; d._projStep = null; }",
         "internal ProjectionBypass(Diplomacy d) { _d = d; _prev = d._projStep; }"),
    ]),
    "mu9": ("PriceOfBread.SimCore/Diplomacy.cs", [
        ("        finally { _regPopStep = null; }\n", "        finally { }\n"),
    ]),
    "mu10": ("PriceOfBread.SimCore/Military.cs", [
        ("if (manByRegion is not null) manByRegion[ri] = m;", "if (manByRegion is not null) manByRegion[ri] = m * 0.5;"),
    ]),
    "mu11": ("PriceOfBread.SimCore/InternationalMarket.cs", [
        ("if (idx is null || idx.Length != ng || rr.SellerIdxCount != ps.Count || rr.SellerIdxStamp != stamp)",
         "if (idx is null || idx.Length != ng || rr.SellerIdxStamp != stamp)"),
    ]),
}
path, reps = M[mu]
p = root + "/" + path
b = open(p, "rb").read()
crlf = b.count(b"\r\n") > 0
s = b.decode("utf-8")
for old, new in reps:
    if crlf:
        old = old.replace("\n", "\r\n"); new = new.replace("\n", "\r\n")
    assert s.count(old) == 1, (mu, old, s.count(old))
    s = s.replace(old, new)
open(p, "wb").write(s.encode("utf-8"))
print(mu, "applied", path)
