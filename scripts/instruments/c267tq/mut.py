# (1911) c267tq 突然変異：1 本ずつ木を壊し、名指しの試験が赤になることを確かめて元へ戻す。使い方：python -I -X utf8 mut.py <木> <出力>
import subprocess, sys, io
T, OUT = sys.argv[1], sys.argv[2]
M = [
 ('Ma 割譲で受け手の鍵でない持分も 0 にする', 'PriceOfBread.SimCore/Territory.cs', 'if (r.ForeignRulers[k] == key) r.ForeignShares[k] = 0;', 'if (true) r.ForeignShares[k] = 0;', 'CedeRuleInstrumentTests'),
 ('Mb 配りを労働力でない作り手の割り当てにも掛ける', 'PriceOfBread.SimCore/EconomyStep.cs', '? prodW[pi] / laborTotalW[lp]   //', '? prodW[pi] / laborTotalW[lp] * headsShare   //', 'LaborRecipeHeadsShareTests.T3'),
 ('Mc 能力の式で労働力の作り手の配りを 1 にする（頭数の控えだけ配る）', 'PriceOfBread.SimCore/EconomyStep.cs', 's.Capacity = region.Pops[lp].Size * fraction * s.Productivity', 's.Capacity = region.Pops[lp].Size * (s.GoodId == Catalog.LaborId ? 1.0 : fraction) * s.Productivity', 'LaborRecipeHeadsShareTests'),
 ('Md os が容量も解く旧の形', 'PriceOfBread.SimCore/Simulation.cs', '        if (ins) Instruments.OsolveAfter(World);\n', '        World.ShipCapacity = Transport.ShipFixedPoint(World, c);\n        if (ins) Instruments.OsolveAfter(World);\n', 'OpeningTransportTests.T3'),
 ('Me 供給の流れに届いた輸入を戻す', 'PriceOfBread.SimCore/MarketFlow.cs', 'double flowIn = m.LastProduced;', 'double flowIn = m.LastProduced + m.LastImport;', 'PriceRoundTripTests'),
]
log = io.open(OUT, 'a' if len(sys.argv) > 3 else 'w', encoding='utf-8')
ONLY = sys.argv[3].split(',') if len(sys.argv) > 3 else None
for name, f, a, b, cls in M:
    if ONLY and name[:2] not in ONLY: continue
    p = T + '/' + f
    s = open(p, 'rb').read().decode('utf-8'); assert s.count(a) == 1, (name, s.count(a))
    open(p, 'wb').write(s.replace(a, b).encode('utf-8'))
    try:
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', 'D:/PoB_work/c267tq_art', '--filter', 'FullyQualifiedName~' + cls], capture_output=True, text=True, encoding='utf-8', errors='replace')
        tail = [l for l in r.stdout.splitlines() if ('失敗!' in l or '成功!' in l or 'error' in l.lower() or l.strip().startswith('失敗 '))][-6:]
        log.write(name + ' | ' + cls + ' | rc=' + str(r.returncode) + ' | ' + ' / '.join(x.strip()[:150] for x in tail) + '\n'); log.flush()
    finally:
        open(p, 'wb').write(s.encode('utf-8'))
log.write('done\n'); log.close()
