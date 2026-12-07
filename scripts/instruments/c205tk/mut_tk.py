# (1695) c205tk 突然変異：使い捨ての木 D:/PoB_work/c205tk_work/wt_mut で 3 本を 1 本ずつ当て、元に戻す。出力は measurements/m1695_20261207_mut_tk.txt へ。
import subprocess, sys, os, time
T = 'D:/PoB_work/c205tk_work/wt_mut/'
SC = 'PriceOfBread.SimCore/'
M = {
 'mu1': (SC+'Military.cs', 'WarSeat(desired, conscriptFrac * manpower,', 'WarSeat(desired, 0.9 * conscriptFrac * manpower,'),
 'mu2': (SC+'MarketFlow.cs', 'double stockSide = m.LastProduced + m.Stock;', 'double stockSide = flowIn + m.Stock;'),
 'mu3': (SC+'Military.cs', 'rate = c.ConscriptionRatePerMonth.Value; }', 'rate = 1.0; }'),
}
out = open('D:/PoB_work/c205tk_work/mut_tk_raw.txt', 'w', encoding='utf8')
for k, (f, a, b) in M.items():
    p = T + f
    orig = open(p, 'rb').read()
    s = orig.decode('utf8')
    assert s.count(a) == 1, (k, s.count(a))
    open(p, 'wb').write(s.replace(a, b).encode('utf8'))
    os.utime(p, (time.time(), time.time()))
    r = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', 'D:/PoB_work/c205tk_work/art_mut', '--filter',
        'FullyQualifiedName~ConscriptTargetByEnvelopeTests|FullyQualifiedName~PriceSupplyImportOnceImTests'], cwd=T[:-1], capture_output=True, text=True, encoding='utf8')
    open(p, 'wb').write(orig)
    os.utime(p, (time.time(), time.time()))
    lines = [l for l in r.stdout.splitlines() if '失敗' in l or 'error' in l]
    out.write(f'{k} {a} -> {b}\n' + '\n'.join(lines[:12]) + '\n'); out.flush()
