# (2355) c370pw の突然変異：使い捨ての写し（git archive で出した木）で 1 つずつ字を変え、予言の試験のクラスだけを回す（形は c368mh/mut_mh.py と同じ）
# python -I -X utf8 mut_pw.py <使い捨ての写し> <線の木> <出力> [番号…]
# 盤の指紋（門でない）：写しの試験へ 1 本足し、着手前の木（m10）と新しい木（m0）で、清算の後の〈全ての州の値段・在庫・成約・不足・潜在量・貯蓄〉のハッシュを並べる
import subprocess, sys, re, os
T, G, OUT = sys.argv[1:4]; ONLY = sys.argv[4:]; BASE = 'f39ea7ee1'
B, I, S, X = 'PriceOfBread.SimCore/BilateralMarket.cs', 'PriceOfBread.SimCore/InternationalMarket.cs', 'PriceOfBread.SimCore/MultiNationSim.cs', 'PriceOfBread.Tests/WorldPriceByQuantityTests.cs'
W = 'double w0 = mk0.LastDemand + mk0.LastProduced;'; P = 'if (qty > 0) _price[g] = sum / qty;'
def old(f): return subprocess.run(['git', '-C', G, 'show', f'{BASE}:{f}'], capture_output=True, check=True).stdout
M = [('m0 対照（字を変えない）', '無し', []),
('m1 重みを 1 に戻す', 'G1・G2・G4・G7', [(B, W, 'double w0 = 1.0;')]),
('m2 切り（0.1〜10 倍）を戻す', 'G2・G3・G6', [(B, P, 'if (qty > 0) _price[g] = Math.Clamp(sum / qty, gd.RefPrice * 0.1, gd.RefPrice * 10.0);')]),
('m3 重みから産出を外す', 'G1', [(B, W, 'double w0 = mk0.LastDemand;')]),
('m4 重みから需要を外す', 'G1', [(B, W, 'double w0 = mk0.LastProduced;')]),
('m5 重みの和が 0 の時に 0 を書く', 'G4', [(B, P, '_price[g] = qty > 0 ? sum / qty : 0.0;')]),
('m6 国の値段のまま足す', 'G7', [(B, 'sum += lp0 * w0;', 'sum += mk0.Price * w0;')]),
('m7 重みの和が 0 の財で清算を飛ばす', 'G5b', [(B, 'if (!anyPrice) continue;', 'if (!anyPrice || !(qty > 0)) continue;')]),
('m8 清算が世界の値段を読む', 'G5', [(B, 'sellers.Add(new Seller(t, lp, availS));', 'sellers.Add(new Seller(t, Math.Min(lp, _price[g]), availS));')]),
('m9 配る表へ参照の値段を書く', 'G6', [(S, 'wgp[gi] = Market.Price[gi];', 'wgp[gi] = Catalog.RefPrices[gi];')]),
('m10 着手前の木の 2 ファイル', 'G1・G2・G3・G4・G6・G7・G8', [(B, None, None), (I, None, None)]),
]
PROBE = r'''
    [Fact]
    public void Z_盤の指紋()
    {
        var o = new System.Text.StringBuilder();
        void Row(string nm, Bd b)
        {
            for (int k = 0; k < 3; k++) b.Sim.Market.Step(b.Sim.Nations, b.Sim.Coef, firstClearingOfQuarter: k == 0);
            ulong h = 14695981039346656037UL; double tr = 0;
            void H(double v) { h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(v)) * 1099511628211UL; }
            foreach (var n in b.Sim.Nations) foreach (var r in n.World.Regions)
            {
                H(r.LastTradePotential); foreach (var p in r.Pops) { H(p.Savings.Value); H(p.Debt.Value); }
                foreach (var m in r.Markets) { H(m.Price); H(m.Stock); H(m.LastImport); H(m.LastExport); H(m.LastShortage); H(m.ClearFailLp); tr += m.LastImport; }
            }
            o.Append(nm).Append(" 指紋 ").Append(h.ToString("x16")).Append(" 成約 ").Append(tr.ToString("R")).Append('\n');
        }
        Row("G1の盤", ThreeStates());
        var t = Board(); t.Put(t.A[0], 20, 10, 0); t.Put(t.A[1], 20, 0, 30); t.Put(t.A[2], 20, 40, 20); Row("G3の盤", t);
        var s = Board(); s.Put(s.A[0], 0.5, 10, 1e5); s.A[0].Markets[s.G].Stock = 1e6; s.Put(s.B, 0.7, 10, 1e5); s.B.Markets[s.G].Stock = 1e6;
        foreach (var r in s.A[1..]) { s.Put(r, 8, 500, 0); r.Markets[s.G].TargetStock = 50; } Row("取引の盤", s);
        var w = new MultiNationSim([WorldData.ByName("イギリス"), WorldData.ByName("フランス"), WorldData.ByName("オスマン")], seed: 1789) { DiplomacyFrozen = true };
        w.Run(2); Row("動いた世界の盤（全ての財）", new Bd { Sim = w, G = 0, Ref = 1, A = [], B = w.Nations[0].World.Region });
        System.IO.File.WriteAllText(Environment.GetEnvironmentVariable("PW_PROBE")!, o.ToString());
    }
'''
out = open(OUT, 'w', encoding='utf-8', newline='\n'); det = []; pr = []
def w(s): out.write(s + '\n'); out.flush(); print(s, flush=True)
t0 = open(T + '/' + X, 'rb').read()
if b'Z_\xe7\x9b\xa4' not in t0:
    k = t0.rstrip().rfind(b'}'); open(T + '/' + X, 'wb').write(t0[:k] + PROBE.encode('utf-8') + b'}\n')
w('木 ' + subprocess.run(['git', '-C', G, 'rev-parse', 'HEAD'], capture_output=True).stdout.decode().strip() + '・門の字＝試験の名の頭の字')
w('突然変異\t予言の門\t見た門\t判定\t赤の数\t件数の行')
for n, exp, ed in M:
    if ONLY and n.split()[0] not in ONLY: continue
    keep = {f: open(T + '/' + f, 'rb').read() for f, *_ in ed}; pf = OUT + '.probe'
    if os.path.exists(pf): os.remove(pf)
    try:
        for f, o, r in ed:
            if o is None: open(T + '/' + f, 'wb').write(old(f)); continue
            x = open(T + '/' + f, 'rb').read().decode('utf-8'); assert x.count(o) == 1, (n, f, o, x.count(o)); open(T + '/' + f, 'wb').write(x.replace(o, r).encode('utf-8'))
        L = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--logger', 'console;verbosity=normal', '--filter', 'FullyQualifiedName~WorldPriceByQuantityTests'], capture_output=True, env=dict(os.environ, PW_PROBE=pf)).stdout.decode('utf-8', 'replace').splitlines()
        red = [l.strip()[len('失敗 '):] for l in L if re.match(r'\s+失敗 ', l)]
        seen = sorted({re.search(r'Tests\.([GZ]\w*?)_', x)[1] for x in red}); want = set() if exp == '無し' else set(exp.split('・'))
        err = [l for l in L if ' error ' in l][:2]; cnt = ' '.join(l.strip() for l in L if re.search(r'^\s*(テストの合計数|成功|失敗|スキップ)\s*:', l))
        ok = 'ビルドか走りの誤り ' + ' '.join(err) if err or not cnt else '対照は緑' if not ed and not red else '★対照が赤' if not ed else '★緑' if not red else '赤・予言どおり' if set(seen) == want else '赤・予言の門は全て赤（ほかも赤）' if want <= set(seen) else '赤・★予言の門の一部が緑 ' + '・'.join(sorted(want - set(seen)))
        w(f'{n}\t{exp}\t{"・".join(seen) or "無し"}\t{ok}\t{len(red)}\t{cnt}')
        if n.split()[0] in ('m0', 'm10') and os.path.exists(pf): pr += [n.split()[0] + ' ' + l for l in open(pf, encoding='utf-8').read().splitlines()]
        for i, l in enumerate(L):
            if 'エラー メッセージ' in l: det.append(n.split()[0] + ' ' + ' '.join(x.strip() for x in L[i - 1:i + 5])[:300])
    finally:
        for f, b in keep.items(): open(T + '/' + f, 'wb').write(b)
w('\n盤の指紋（m0＝新しい木・m10＝着手前の木。同じ盤の行を比べる）'); [w(p) for p in pr]
w('\n赤の文'); [w(d) for d in det]
