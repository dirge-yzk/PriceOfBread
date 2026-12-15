# (1906) c266be 突然変異：1 本ずつ木を壊し、名指しの試験が赤になることを確かめて元へ戻す。使い方：python -I -X utf8 mut.py <木> <出力>
import subprocess, sys, io
T, OUT = sys.argv[1], sys.argv[2]
M = [
 ('M1 割譲で国家の分を在地へ移す行を外す', 'PriceOfBread.SimCore/Territory.cs', 'if (r.Rule.Length == 4) { r.Rule[1] += r.Rule[0]; r.Rule[0] = 0; }', 'if (r.Rule.Length == 4) { }', 'CedeRuleToLocalTests'),
 ('M2 労働力の頭数の配りを 1 にする', 'PriceOfBread.SimCore/EconomyStep.cs', '(s.GoodId == Catalog.LaborId ? headsShare : 1.0)', '(1.0)', 'LaborRecipeHeadsShareTests'),
 ('M3 助走の終わりの解きが容量を置かない', 'PriceOfBread.SimCore/Simulation.cs', '        World.ShipCapacity = cap;\n', '', 'OpeningTransportTests'),
 ('M4 主食の量を λ でなく削りの係数で決める', 'PriceOfBread.SimCore/EconomyStep.cs', '(staple ? scratch.F2Lam[pIdx] : priceFactor)', '(priceFactor)', 'StapleTwoTierTests'),
 ('M5 在庫の解きが在庫を置かない', 'PriceOfBread.SimCore/Simulation.cs', 'm.Stock = t; m.TargetStock = t;', 'm.TargetStock = t;', 'OpeningSolveTests'),
]
log = io.open(OUT, 'a' if len(sys.argv) > 3 else 'w', encoding='utf-8')
ONLY = sys.argv[3].split(',') if len(sys.argv) > 3 else None
for name, f, a, b, cls in M:
    if ONLY and name[:2] not in ONLY: continue
    p = T + '/' + f
    s = open(p, 'rb').read().decode('utf-8'); assert s.count(a) == 1, (name, s.count(a))
    open(p, 'wb').write(s.replace(a, b).encode('utf-8'))
    try:
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', 'D:/PoB_work/c266be_art', '--filter', 'FullyQualifiedName~' + cls], capture_output=True, text=True, encoding='utf-8', errors='replace')
        tail = [l for l in r.stdout.splitlines() if ('失敗!' in l or '成功!' in l or 'error' in l.lower())][-2:]
        log.write(name + ' | ' + cls + ' | rc=' + str(r.returncode) + ' | ' + ' / '.join(tail) + '\n'); log.flush()
    finally:
        open(p, 'wb').write(s.encode('utf-8'))
log.write('done\n'); log.close()
