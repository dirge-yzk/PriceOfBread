# (1492) c163rb2 突然変異：使い捨ての木に 1 本ずつ当てる。使い方：python mut.py <μ名> <木>（戻すのは呼び手が git checkout -- でする）
import sys, os
def edit(tree, rel, pairs):
    p = os.path.join(tree, rel); b = open(p, 'rb').read()
    for old, new in pairs:
        o = old.encode('utf-8'); k = b.count(o)
        if k != 1: raise SystemExit(f'{rel}: {k} hits for {old[:60]!r}')
        b = b.replace(o, new.encode('utf-8'))
    open(p, 'wb').write(b)
M = {
 # μ1 合流の条件から Bloc を外す → FactionResidualTests.F1 が赤
 'mu1': ('PriceOfBread.SimCore/Factions.cs',
   [("if (a.Bloc != b.Bloc || a.Ideo != b.Ideo || ReferenceEquals", "if (a.Ideo != b.Ideo || ReferenceEquals")]),
 # μ2 郷勇を ×2（消した増しの項を真の側に畳んだ形）→ FactionResidualTests.F2 が赤
 'mu2': ('PriceOfBread.SimCore/Politics.cs',
   [(" * Math.Max(0, dist - c.LoyalistDistanceFloor);", " * Math.Max(0, dist - c.LoyalistDistanceFloor) * 2.0;")]),
 # μ3 勢力の段の述語を常に偽（Step が走らない）→ T3 の前提・DiscontentReaderTests・FactionFloorRegionTests・F1 が赤
 'mu3': ('PriceOfBread.SimCore/Factions.cs',
   [("        if (!w.ParliamentEnabled) return;", "        if (!w.ParliamentEnabled || w.Tick >= 0) return;")]),
 # μ4 勢力の表に呼ぶたびに変わる量を足す（T3 の表の比べを外すと緑になる形）→ T3 が赤
 'mu4': ('PriceOfBread.SimCore/Factions.cs',
   [("            st.Cohesion = PoliticalQuantities.Clamp01(PoliticalQuantities.Toward(st.Cohesion, 1.0, growth));",
     "            st.Cohesion = PoliticalQuantities.Clamp01(PoliticalQuantities.Toward(st.Cohesion, 1.0, growth)); st.Size += System.Threading.Interlocked.Increment(ref Mu4Counter.N);"),
    ("public static class Factions\n", "public static class Mu4Counter { public static int N; }\npublic static class Factions\n")]),
 # μ5 World に乱数の系列の欄を戻す → T3 の欄の Assert が赤
 'mu5': ('PriceOfBread.SimCore/World.cs',
   [("    public List<FactionState> Factions { get; } = [];", "    public DeterministicRng? FactionRng { get; internal set; }\n    public List<FactionState> Factions { get; } = [];")]),
}
rel, pairs = M[sys.argv[1]]
edit(sys.argv[2], rel, pairs)
print('applied', sys.argv[1], rel)
