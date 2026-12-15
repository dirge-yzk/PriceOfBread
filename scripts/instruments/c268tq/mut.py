# (1914) c268tq 突然変異：1 本ずつ木を壊し、名指しの試験が赤になることを確かめて元へ戻す。使い方：python -I -X utf8 mut.py <木> <出力>
import subprocess, sys, io
T, OUT = sys.argv[1], sys.argv[2]
M = [
 ('Ma 名簿の番人：非コメントの行に廃止した名を書き足す', 'PriceOfBread.SimCore/Diplomacy.cs', '    private void ExecuteMediation(Power greatPower, War war, Coefficients c)\n    {\n', '    private void ExecuteMediation(Power greatPower, War war, Coefficients c)\n    {\n        bool WantsUnifWar = false;\n', 'RetiredNameRosterTests'),
 ('Mb 勝ち手の厭戦を 0.5 に置く（崩壊の講和）', 'PriceOfBread.SimCore/Diplomacy.cs', '(fullWeary ??= []).Add(collapseLoser);   // (1685)', '{ (fullWeary ??= []).Add(collapseLoser); (war.A == collapseLoser ? war.B : war.A).WarExhaustion = 0.5; }   // (1685)', 'CollapseLoserFullWearyTests.C2|FullyQualifiedName~CollapseLoserFullWearyTests.C5'),
 ('Mc 崩壊でない講和で負け手の厭戦を 0.55 に置く', 'PriceOfBread.SimCore/Diplomacy.cs', '                else ConcludeWar(c, war, i, null, 1.0);\n            }\n            if (cpFlushAt', '                else { ConcludeWar(c, war, i, null, 1.0); (war.Score > 0 ? war.B : war.A).WarExhaustion = 0.55; }\n            }\n            if (cpFlushAt', 'CollapseLoserFullWearyTests.C3'),
 ('Me 供給の流れに届いた輸入を戻す', 'PriceOfBread.SimCore/MarketFlow.cs', 'double flowIn = m.LastProduced;', 'double flowIn = m.LastProduced + m.LastImport;', 'PriceRoundTripTests.新7'),
]
log = io.open(OUT, 'a' if len(sys.argv) > 3 else 'w', encoding='utf-8')
ONLY = sys.argv[3].split(',') if len(sys.argv) > 3 else None
for name, f, a, b, cls in M:
    if ONLY and name[:2] not in ONLY: continue
    p = T + '/' + f
    s = open(p, 'rb').read().decode('utf-8')
    if '\r\n' in s: a = a.replace('\n', '\r\n'); b = b.replace('\n', '\r\n')
    assert s.count(a) == 1, (name, s.count(a))
    open(p, 'wb').write(s.replace(a, b).encode('utf-8'))
    try:
        r = subprocess.run(['dotnet', 'test', T + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', 'D:/PoB_work/c268tq_art', '--filter', 'FullyQualifiedName~' + cls], capture_output=True, text=True, encoding='utf-8', errors='replace')
        tail = [l for l in r.stdout.splitlines() if ('失敗!' in l or '成功!' in l or 'error' in l.lower() or l.strip().startswith('失敗 '))][-6:]
        log.write(name + ' | ' + cls + ' | rc=' + str(r.returncode) + ' | ' + ' / '.join(x.strip()[:150] for x in tail) + '\n'); log.flush()
    finally:
        open(p, 'wb').write(s.encode('utf-8'))
log.write('done\n'); log.close()
