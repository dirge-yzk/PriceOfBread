# (1725) c215te 突然変異（使い捨ての木で 1 本ずつ当てて、名指した試験だけを回す）。c212ts/mut.py を直して作った。
#   python -X utf8 -I mut.py <使い捨ての木> <成果物のフォルダ> <出力の txt> [試験のクラス=OpeningTransportTests] [変異の名をカンマで=全て]
#   変異ごとに：ファイルをバイトで書き換え → 隔離ビルド → dotnet test --filter OpeningTransportTests（trx）→ 元に戻す。変異なしの回を最初に置く。
#   予言（事前登録 measurements/m1725_20261209_prereg_te.txt の表）：μ1→TE1・μ2→TE2・μ3→TE3 と T5・μ4→TE1x と T3・μ5→TE2・μ6→T3。
import sys, os, subprocess, re, glob
TREE, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
CLS = sys.argv[4] if len(sys.argv) > 4 else 'OpeningTransportTests'
ONLY = set(sys.argv[5].split(',')) if len(sys.argv) > 5 else None
SIM = 'PriceOfBread.SimCore/Simulation.cs'; MNS = 'PriceOfBread.SimCore/MultiNationSim.cs'
CALL = b'if (q == quarters - 1) foreach (var n in Nations) n.SolveOpeningTransport();'
SET = b'                m.PrevStock += t - m.Stock;\n                m.Stock = t;\n'
GATE = b'        if (c.OpeningTransportSolved > 0 && c.OpeningTransportAtWarmupEnd > 0)\n        {\n            double cap = Transport.ShipFixedPoint(World, c);'
OS = b'if (c.OpeningTransportSolved > 0 && !(c.OpeningTransportAtWarmupEnd > 0)) World.ShipCapacity = Transport.ShipFixedPoint(World, c);'
MUTS = [
    ('none', '変異なし', []),
    ('mu1', '新しい口を q＝0 で呼ぶ', [(MNS, CALL, b'if (q == 0) foreach (var n in Nations) n.SolveOpeningTransport();')]),
    ('mu2', '在庫を解かない', [(SIM, SET, b'')]),
    ('mu3', '前在庫を動かさない', [(SIM, SET, b'                m.Stock = t;\n')]),
    ('mu4', '新しい口の旗の読みを外す（常に解く）', [(SIM, GATE, b'        if (true)\n        {\n            double cap = Transport.ShipFixedPoint(World, c);')]),
    ('mu5', '保ちの買いに減耗の前の容量を渡す', [(SIM, b'Transport.ShipAfterDecay(cap, c)', b'cap')]),
    ('mu6', '旗 1 でも os が q＝0 の後に容量を解く', [(SIM, OS, b'if (c.OpeningTransportSolved > 0) World.ShipCapacity = Transport.ShipFixedPoint(World, c);')]),
    ('mu7', '新しい口が OpeningTransportSolved を読まない（反証役の低 1・TE6 の下の半分）', [(SIM, GATE, b'        if (c.OpeningTransportAtWarmupEnd > 0)\n        {\n            double cap = Transport.ShipFixedPoint(World, c);')]),
]
log = open(OUT, 'w', encoding='utf-8', newline='\n')
for key, desc, edits in MUTS:
    if ONLY is not None and key not in ONLY:
        continue
    saved = {}
    for f, a, b in edits:
        p = os.path.join(TREE, f); src = open(p, 'rb').read()
        assert src.count(a) == 1, (key, f)
        saved[p] = src; open(p, 'wb').write(src.replace(a, b))
    try:
        rd = os.path.join(ART, 'trx_' + CLS + '_' + key)
        cmd = ['dotnet', 'test', os.path.join(TREE, 'PriceOfBread.Tests/PriceOfBread.Tests.csproj'), '-c', 'Release', '--artifacts-path', ART,
               '--filter', 'FullyQualifiedName~' + CLS, '--logger', 'trx', '--results-directory', rd]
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
