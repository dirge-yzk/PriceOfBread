# (1478) c160lw 突然変異（使い捨ての木に 1 本ずつ当てる）：python -X utf8 -I mut.py <木> <μ1|μ1b|μ2|μ3>
#   μ1  Tg.Refresh の Invfin の行を外す（true のまま＝入口の閉じが外れる）→ InstrumentHookClosureTests が赤
#   μ1b Tg.Refresh の Invfin を invfin_s だけにする → InstrumentHookClosureTests の Invfin/Invfinr の行が赤
#   μ2  Credit.cs の InvfinInterest の呼びに払い 0 を渡す → InvfinInstrumentTests の T4b が赤
#   μ3  world.json を清の都が上海だった版（f489e340f の親）へ戻す → CapitalMatchesReferenceTests が赤
import sys, subprocess
T, M = sys.argv[1], sys.argv[2]
def rep(p, a, b):
    p = T + '/' + p; t = open(p, 'rb').read(); a = a.encode('utf-8'); b = b.encode('utf-8')
    assert t.count(a) == 1, (p, t.count(a)); open(p, 'wb').write(t.replace(a, b))
G = 'PriceOfBread.SimCore/Instruments/InstrumentsTg.cs'
L = '        Invfin = Instruments.Wants("invfin_s") || Instruments.Wants("invfinr_s");   // (1478)\n'
if M == 'μ1':
    rep(G, L, '')
elif M == 'μ1b':
    rep(G, L, '        Invfin = Instruments.Wants("invfin_s");\n')
elif M == 'μ2':
    rep('PriceOfBread.SimCore/Credit.cs', 'Instruments.InvfinInterest(w, paid, capitalized);', 'Instruments.InvfinInterest(w, 0, capitalized);')
elif M == 'μ3':
    b = subprocess.run(['git', '-C', T, 'show', 'f489e340f^:PriceOfBread.SimCore/world.json'], check=True, capture_output=True).stdout
    open(T + '/PriceOfBread.SimCore/world.json', 'wb').write(b)
else: sys.exit(2)
print('applied', M)
