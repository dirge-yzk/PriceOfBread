# (1647) c194pd の突然変異（使い捨ての木に当てる）。呼び方：python -I -X utf8 mut.py <木> <μ の名>
# 木は git checkout で元に戻してから当てる（mut.sh が戻す）。置き換えはバイトで読み書きし、1 か所だけ当たることを確かめる。
import sys

T = sys.argv[1]; M = sys.argv[2]
MNS = 'PriceOfBread.SimCore/MultiNationSim.cs'
IDN = 'PriceOfBread.SimCore/Instruments/InstrumentsIdn.cs'

STEP = 'ForEachDiscoveryStep(i => Discovery.Step(Nations[i].World, new Discovery.WorldView(contacts[i], null, market, worldAdv, scoreNow?[i]), _coef));'
PRICE = 'ForEachDiscoveryPrice(i => obs[i] = Discovery.AdvancePrice(worlds[i], _coef));'

MUTS = {
    # μ1 WorldPrices をループの中へ（本体が自分の obs を書いた直後に作り、最後に作った物を使う）
    'mu1': [(MNS, PRICE, 'Discovery.WorldMarket? mk = null; ForEachDiscoveryPrice(i => { obs[i] = Discovery.AdvancePrice(worlds[i], _coef); mk = Discovery.WorldPrices(worlds, obs); });'),
            (MNS, '        return Discovery.WorldPrices(worlds, obs);', '        return mk!;')],
    # μ2 計器の行を終わった順に書く（その四半期に最初に呼んだ世界の 1 本の溜めへ lock つきで足す）
    'mu2': [(IDN, "        IdnPending.GetOrCreateValue(w).Add(string.Join('\\t', cols));",
             "        lock (IdnPending) { if (_mu2W is null || _mu2Tick != w.Tick) { _mu2W = w; _mu2Tick = w.Tick; } IdnPending.GetOrCreateValue(_mu2W).Add(string.Join('\\t', cols)); }"),
            (IDN, '    internal static void IdnObserve(', '    static World? _mu2W; static long _mu2Tick;\n    internal static void IdnObserve(')],
    # μ3 ShareWorldDiscovered をループの中で国ごとに回す（ループの後の呼びは残す）
    'mu3': [(MNS, STEP, 'ForEachDiscoveryStep(i => { Discovery.Step(Nations[i].World, new Discovery.WorldView(contacts[i], null, market, worldAdv, scoreNow?[i]), _coef); ShareWorldDiscovered(); });')],
    # μ3′ 同じ＋ループの後の呼びを消す
    'mu3b': [(MNS, STEP, 'ForEachDiscoveryStep(i => { Discovery.Step(Nations[i].World, new Discovery.WorldView(contacts[i], null, market, worldAdv, scoreNow?[i]), _coef); ShareWorldDiscovered(); });'),
             (MNS, '            ShareWorldDiscovered();\n        }\n        foreach (var sim in Nations) { sim.World.DiscoveryImportQ', '        }\n        foreach (var sim in Nations) { sim.World.DiscoveryImportQ')],
    # μ4 obs を共有の 1 つにする
    'mu4': [(MNS, PRICE, '(double[] Inst, double[] Sold) one = default; ForEachDiscoveryPrice(i => one = Discovery.AdvancePrice(worlds[i], _coef)); for (int i = 0; i < obs.Length; i++) obs[i] = one;')],
    # μ5 印を付けない
    'mu5': [(MNS, '        var owner = new Dictionary<bool[], int>(n, ReferenceEqualityComparer.Instance);', '        if (n >= 0) return null;\n        var owner = new Dictionary<bool[], int>(n, ReferenceEqualityComparer.Instance);')],
    # μ6 読む国にだけ印を付ける（州の走査の側）
    'mu6': [(MNS, '                flag ??= new bool[n]; flag[j] = true; flag[i0] = true;', '                flag ??= new bool[n]; flag[j] = true;')],
    # μ7 印の付いた国を回さない
    'mu7': [(MNS, '        for (int i = 0; i < n; i++) if (stale[i]) { body(i); DiscStaleNations++; }', '')],
}

for rel, old, new in MUTS[M]:
    p = f'{T}/{rel}'
    b = open(p, 'rb').read()
    o = old.encode('utf-8'); nw = new.encode('utf-8')
    c = b.count(o)
    if c != 1:
        print(f'{M}: {rel} の当たりが {c} 件（1 でない）'); sys.exit(2)
    open(p, 'wb').write(b.replace(o, nw))
print(f'{M}: 当てた {len(MUTS[M])} か所')
