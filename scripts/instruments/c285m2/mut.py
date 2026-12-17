# (1984) c285m2 突然変異（使い捨ての木に 1 つずつ当てる）: python -I -X utf8 mut.py <木> <m1..m5>
import sys, os
T, K = sys.argv[1], sys.argv[2]
M = {
    "m1": ("PriceOfBread.SimCore/Politics.cs",   # 法の隔たりの項を喪失へ戻す（意識×識字×(1−声 0)×距離 0.5 の形）
           "double loss = minorityMil + c.ForeignRuleLossWeight * foreignRule",
           "double loss = minorityMil + 0.25 * Math.Min(p.Consciousness, p.Literacy) * 0.5 + c.ForeignRuleLossWeight * foreignRule"),
    "m2": ("PriceOfBread.SimCore/Politics.cs",   # Rule[2] の項を外す
           "double loss = minorityMil + c.ForeignRuleLossWeight * foreignRule",
           "double loss = minorityMil + 0.0 * foreignRule"),
    "m3": ("PriceOfBread.SimCore/Politics.cs",   # 戦時を見ない
           "        if (!atWar) return 0;\n", ""),
    "m4": ("PriceOfBread.SimCore/Territory.cs",  # 移りの押しを闘争度へ戻す
           "double unrest = Politics.AvgRegionDiscontent(r, c);",
           "double unrest = 0.5 * Politics.AvgRegionMilitancy(r);"),
    "m5": ("PriceOfBread.SimCore/Diplomacy.cs",  # 割譲の足しを戻す
           "        // 0〔履歴 Diplomacy.cs#341〕",
           "        foreach (var p in cede.Pops) p.Militancy = Math.Min(1, p.Militancy + 0.3);   // 被征服の不満\n        // 0〔履歴 Diplomacy.cs#341〕"),
}
f, old, new = M[K]
p = os.path.join(T, f)
b = open(p, 'rb').read(); crlf = b.count(b'\r\n') > 0; s = b.decode('utf-8')
if crlf: old = old.replace('\n', '\r\n'); new = new.replace('\n', '\r\n')
assert s.count(old) == 1, (K, s.count(old))
open(p, 'wb').write(s.replace(old, new).encode('utf-8'))
print("MUT", K, f)
