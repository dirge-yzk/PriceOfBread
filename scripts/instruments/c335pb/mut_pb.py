# (2184) c335pb 突然変異の台本：木に 3 本の変異を同時に入れる（使い捨ての木で回し、終わったら git checkout で戻す）。
#   M1 消した名を本体に 1 つ残す（World.cs）→ RetiredNameRosterTests.廃止した名を読む行の数は名簿の許可表のとおり が赤
#   M2 移した試験 305 の読む量を 0 に置き換える（RevoltIgnitionTests の Held）→ 武器購入 (b)(c) が赤
#   M3 移した試験 371 の読む量を 0 に置き換える（RailInfraTransportTests・InstrumentsTests）→ T1a と 私的な建設の工業化度… が赤
import sys
root = sys.argv[1]
def rw(p, old, new):
    b = open(root + '/' + p, 'rb').read().decode('utf-8'); assert b.count(old) == 1, (p, old[:40]); open(root + '/' + p, 'wb').write(b.replace(old, new).encode('utf-8'))
rw('PriceOfBread.SimCore/World.cs', '    public FactionState? RevoltingFaction { get; internal set; }', '    public double RebelArmsSpent { get; internal set; }\n    public FactionState? RevoltingFaction { get; internal set; }')
rw('PriceOfBread.Tests/RevoltIgnitionTests.cs', 'if (f.ArmsStock is { } h) foreach (var v in h.Values) t += v; return t;', 'return 0.0 * t;')
rw('PriceOfBread.Tests/RailInfraTransportTests.cs', 'if (w.Regions[i].Industrialization > before[i] + 1e-12) built++;', 'if (0.0 > before[i] + 1e-12) built++;')
rw('PriceOfBread.Tests/InstrumentsTests.cs', 'double cum = r.Industrialization, ipc =', 'double cum = 0.0 * r.Industrialization, ipc =')
print('mutated', root)
