# (1716) c212ts 突然変異（使い捨ての木で 1 本ずつ当てて、名指した試験だけを回す）。
#   python -X utf8 -I mut.py <使い捨ての木> <成果物のフォルダ> <出力の txt>
#   変異ごとに：ファイルをバイトで書き換え → 隔離ビルド → dotnet test --filter OpeningTransportTests（trx）→ 元に戻す。変異なしの回を最初に置く。
import sys, os, subprocess, re, glob
TREE, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
SIM = 'PriceOfBread.SimCore/Simulation.cs'; TR = 'PriceOfBread.SimCore/Transport.cs'
SOLVE = b'if (c.OpeningTransportSolved > 0) World.ShipCapacity = Transport.ShipFixedPoint(World, c);'
MUTS = [
    ('none', '変異なし', []),
    ('mu1', '解きの 1 行を外す', [(SIM, SOLVE, b'if (c.OpeningTransportSolved > 0) { }')]),
    ('mu2', '不動点の代わりに目標 T そのもの', [(TR, b'return den > 0 ? rate * Target(w, c) / den : w.ShipCapacity;', b'return den > 0 ? Target(w, c) : w.ShipCapacity;')]),
    ('mu3', '減耗と買いの順を逆にした式', [(TR, b'return den > 0 ? rate * Target(w, c) / den : w.ShipCapacity;', b'return den > 0 ? (1.0 - c.TransportDecay) * rate * Target(w, c) / den : w.ShipCapacity;')]),
    ('mu4', '旗の読みを外す（常に解く）', [(SIM, SOLVE, b'if (true) World.ShipCapacity = Transport.ShipFixedPoint(World, c);')]),
    ('mu5', '買い手の無い国でも r を使う', [(TR, b'        double rate = 0.0;\n        foreach (var r in w.Regions) if (r.InvestorPopIndex >= 0)', b'        double rate = c.TransportBuildRate;\n        foreach (var r in w.Regions) if (r.InvestorPopIndex >= 0)')]),
]
log = open(OUT, 'w', encoding='utf-8', newline='\n')
for key, desc, edits in MUTS:
    saved = {}
    for f, a, b in edits:
        p = os.path.join(TREE, f); src = open(p, 'rb').read()
        assert src.count(a) == 1, (key, f)
        saved[p] = src; open(p, 'wb').write(src.replace(a, b))
    try:
        rd = os.path.join(ART, 'trx_' + key)
        cmd = ['dotnet', 'test', os.path.join(TREE, 'PriceOfBread.Tests/PriceOfBread.Tests.csproj'), '-c', 'Release', '--artifacts-path', ART,
               '--filter', 'FullyQualifiedName~OpeningTransportTests', '--logger', 'trx', '--results-directory', rd]
        r = subprocess.run(cmd, capture_output=True)
        txt = r.stdout.decode('utf-8', 'replace')
        trx = glob.glob(os.path.join(rd, '*.trx'))
        res = {}
        if trx:
            x = open(trx[0], 'rb').read().decode('utf-8', 'replace')
            for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="([^"]+)"', x):
                res[m.group(1).split('.')[-1]] = m.group(2)
        red = sorted(k for k, v in res.items() if v != 'Passed')
        log.write(f'{key}\t{desc}\trc={r.returncode}\t件 {len(res)}\t赤 {len(red)}: {"・".join(red) if red else "無し"}\n'); log.flush()
        if not res:
            log.write(txt[-1500:] + '\n')
    finally:
        for p, src in saved.items(): open(p, 'wb').write(src)
log.write('MUT_DONE\n'); log.close()
