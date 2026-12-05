# (1646) c194va 突然変異の台本（事前登録 [§0-7]）：使い捨ての木（git worktree --detach）に 1 本ずつ当て、機構の試験を回して赤と緑を表にする。
#   python -I -X utf8 mutants.py <使い捨ての木> <成果物の道> <出力の表>
#   木は旗の既定 1 のコミット。1 本ごとに git checkout -- . で戻す。
import subprocess, sys, re, os
tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
NL, CRNL = chr(10), chr(13) + chr(10)
D = 'PriceOfBread.SimCore/Diplomacy.cs'
M = {
 'μ0 対照（変えない）': [],
 'μ1 比べの向きを逆（VassalAcceptByForce の ≧ を ＜）': [(D, 'ColonizeForce(winner, target, c) >= SubmitLine(target, c);', 'ColonizeForce(winner, target, c) < SubmitLine(target, c);')],
 'μ2 読む量を旧へ（新しい枝が Military）': [(D, 'tw.SoldierSizeK() / c.SoldiersPerMilitary : target.Military', 'target.Military : target.Military')],
 'μ3 Subjugate だけ旧の線': [(D, 'bool submit = force >= SubmitLine(target, c);', 'bool submit = force >= c.ColonizeSubmitRatio * Math.Max(c.ColonizeSubmitFloorMilitary, target.Military);')],
 'μ3b VassalAcceptByForce だけ旧の線': [(D, 'ColonizeForce(winner, target, c) >= SubmitLine(target, c);', 'ColonizeForce(winner, target, c) >= c.ColonizeSubmitRatio * Math.Max(c.ColonizeSubmitFloorMilitary, target.Military);')],
 'μ4 宗主の交代で取る属国でなく敗者を渡す': [(D, 'VassalAcceptByForce(winner, take, c)', 'VassalAcceptByForce(winner, loser, c)')],
 'μ5 抽象標的も兵を読む（兵 0＝床）': [(D, 'c.SubmitLineReadsSoldiers > 0 && target.Nation is { } tw ? tw.SoldierSizeK() / c.SoldiersPerMilitary : target.Military', 'c.SubmitLineReadsSoldiers > 0 ? (target.Nation is { } tw ? tw.SoldierSizeK() : 0.0) / c.SoldiersPerMilitary : target.Military')],
 'μT ㉜ の書き換えを外す（VassalAcceptByForceTests を e046b3a77 へ）': 'GITSHOW',
}
def run(cmd): return subprocess.run(cmd, cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace')
res = []
for name, ops in M.items():
    run(['git', 'checkout', '--', '.'])
    if ops == 'GITSHOW':
        b = subprocess.run(['git', 'show', 'e046b3a77:PriceOfBread.Tests/VassalAcceptByForceTests.cs'], cwd=tree, capture_output=True).stdout
        open(os.path.join(tree, 'PriceOfBread.Tests/VassalAcceptByForceTests.cs'), 'wb').write(b)
    else:
        for path, o, n in ops:
            p = os.path.join(tree, path); b = open(p, 'rb').read()
            assert b.count(o.encode()) == 1, (name, o, b.count(o.encode()))
            open(p, 'wb').write(b.replace(o.encode(), n.encode()))
    r = run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '--filter',
             'FullyQualifiedName~SubmitLineReadsSoldiersTests|FullyQualifiedName~VassalAcceptByForceTests|FullyQualifiedName~InstrumentsPeaceVaTests'])
    txt = r.stdout + r.stderr
    fails = sorted(set(m.group(1) for m in re.finditer(r'失敗 PriceOfBread\.Tests\.([^\s\[]+(?:\([^)]*\))?)', txt)))
    summ = [l.strip() for l in txt.splitlines() if '合計:' in l or 'error CS' in l]
    res.append((name, fails, summ[-1] if summ else '（集計の行なし）'))
    print(name, len(fails), flush=True)
run(['git', 'checkout', '--', '.'])
with open(out, 'w', encoding='utf-8', newline='\n') as f:
    f.write('(1646) c194va 突然変異の表（使い捨ての木・旗の既定 1 のコミット 788680448・試験 SubmitLineReadsSoldiersTests・VassalAcceptByForceTests・InstrumentsPeaceVaTests）\n')
    for name, fails, summ in res:
        f.write('%s\t赤 %d 本\t%s\n' % (name, len(fails), summ))
        for x in fails: f.write('  赤\t%s\n' % x)
print('done')
