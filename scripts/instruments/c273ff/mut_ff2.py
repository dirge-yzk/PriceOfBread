# (1935) c273ff 後半の突然変異の台本：書き換えた番人（㉜ の改め）と U6 が、新しい規則を外す突然変異で赤になることを確かめる。
# 使い方：python -I -X utf8 mut_ff2.py <使い捨ての木（git worktree・この線の頭）> <隔離ビルドの置き場> <出力の表>
import sys, subprocess, os, re
tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
E = 'PriceOfBread.SimCore/EconomyStep.cs'
F = 'StapleLambdaFlowTests|FullyQualifiedName~StapleTwoTierTests|FullyQualifiedName~StapleSpreadTests|FullyQualifiedName~StapleBudgetBindTests'
MUTS = [
    ('MG', '飢饉の守りの留めを籠の最後の財（最も高い肉）の買い値に戻す',
     [(E, 'double hold = unfilled * scratch.F2HoldBp;', 'double hold = unfilled * m.Price * (1 + stateMonop + distM + monRent) - unfilled * insureBase * insure;')], F),
    ('M1', '作者 12-14 の (P−p) の正の部分', [(E, 'sc.F2E[id] * DetMath.Exp(-(bp - pMin) * t)', 'sc.F2E[id] * Math.Max(0.0, 1.0 / t - bp)')], F),
    ('M2', 'P を b÷M（手元の額の全額）', [(E, 'double pUnit = (StapleLamBudget(p, b) + (nNeed - mNeed) * cUnit) / nNeed;', 'double pUnit = b / mNeed;')], F),
    ('M4', 'X を混ざりの重み（e）の比で記す', [(E, 'for (int j = 0; j < n; j++) mn += sc.F2Rj[sc.F2Order[j].Id];', 'for (int j = 0; j < n; j++) mn += sc.F2E[sc.F2Order[j].Id] + 1e-300;'),
                                           (E, 'sc.F2W[j] += rest * (sc.F2Rj[sc.F2Order[j].Id] / mn) / rc;', 'sc.F2W[j] += rest * ((sc.F2E[sc.F2Order[j].Id] + 1e-300 / n) / mn) / rc;')], F),
    ('M5', '1 回目に家計の全量を記す（2 度記し）', [(E, 'food ? coreDemand - popDemand * (1 - rationNow) + effDemand[gi] : coreDemand + effDemand[gi]', 'coreDemand + effDemand[gi]'),
                                                (E, 'scratch.F2HhRec += p2 ? popDemand : popDemand * rationNow;', 'scratch.F2HhRec += popDemand;')], F),
]


def sh(cmd):
    r = subprocess.run(cmd, cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace')
    return r.returncode, r.stdout + r.stderr


lines = []
for name, what, edits, filt in MUTS:
    sh(['git', 'checkout', '--', E])
    ok = True
    for f, old, new in edits:
        p = os.path.join(tree, f)
        s = open(p, 'rb').read().decode('utf-8')
        if s.count(old) != 1:
            ok = False; lines.append(f'{name}\t{what}\t当て損ない（一致 {s.count(old)}）'); break
        open(p, 'wb').write(s.replace(old, new).encode('utf-8'))
    if not ok:
        continue
    rc, o = sh(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q'])
    if rc != 0:
        lines.append(f'{name}\t{what}\tビルドの失敗'); continue
    rc, o = sh(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '--no-build', '--filter', 'FullyQualifiedName~' + filt])
    red = sorted(set(re.findall(r'失敗 PriceOfBread\.Tests\.([A-Za-z0-9_]+\.[A-Za-z0-9]+)', o)))
    tot = re.findall(r'失敗:\s+(\d+)、合格:\s+(\d+)', o)
    lines.append(f'{name}\t{what}\t赤 {len(red)}（{tot[-1] if tot else "?"}）\t' + '・'.join(red))
    with open(out, 'wb') as fo:
        fo.write(('\n'.join(lines) + '\n').encode('utf-8'))
sh(['git', 'checkout', '--', E])
with open(out, 'wb') as fo:
    fo.write(('\n'.join(lines) + '\n').encode('utf-8'))
