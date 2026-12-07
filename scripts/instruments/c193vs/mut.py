# (1699) c206fk：旗 VassalAcceptByForce は焼き込み済み（定義を消した）＝この台本の旗の書き換えは今の木では当たらない。古い突然変異の記録として残す。
# -*- coding: utf-8 -*-
# (1642) c193vs 突然変異の台本：使い捨ての木で旗を 1 にし、突然変異を 1 本ずつ当てて VassalAcceptByForceTests の赤と緑を数える。
# 使い方: python -I -X utf8 mut.py <使い捨ての木> <ビルドの置き場> <出力の txt>
# 木は事前登録の後の試験のコミット（既定 0）を指す detached の worktree。各突然変異の前に SimCore を git checkout で戻す。
import sys, os, subprocess, re

TREE, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
DIP = os.path.join(TREE, 'PriceOfBread.SimCore', 'Diplomacy.cs')
CO5 = os.path.join(TREE, 'PriceOfBread.SimCore', 'Coefficients.p05_port_insurance.cs')

FLAG1 = (CO5, 'public double VassalAcceptByForce = 0;', 'public double VassalAcceptByForce = 1;')
MUTS = [
    ('ctl 旗 1・突然変異なし', [FLAG1]),
    ('μ1 比べの向きを逆', [FLAG1, (DIP, 'ColonizeForce(winner, target, c) >= SubmitLine(target, c)', 'ColonizeForce(winner, target, c) <= SubmitLine(target, c)')]),
    ('μ2 Projection を外す', [FLAG1, (DIP, 'ColonizeForce(winner, target, c) >= SubmitLine(target, c)', 'winner.LandPower >= SubmitLine(target, c)')]),
    ('μ3a 属国化の席だけ旧へ', [FLAG1, (DIP, 'if (vAcc) SetDependency(winner, loser);   // (1642) 受け入れない時は上の境界の割譲だけ', 'SetDependency(winner, loser);   // (1642) 受け入れない時は上の境界の割譲だけ'),
                                 (DIP, 'if (vAcc) Log.On?.Add(EventForm.Vassalized', 'Log.On?.Add(EventForm.Vassalized')]),
    ('μ3b 保護国の席だけ旧へ', [FLAG1, (DIP, 'if (vAcc) SetDependency(winner, loser);   // (1642) 受け入れない時は何も得ない', 'SetDependency(winner, loser);   // (1642) 受け入れない時は何も得ない'),
                                 (DIP, 'if (vAcc) Log.On?.Add(EventForm.Protectorate', 'Log.On?.Add(EventForm.Protectorate')]),
    ('μ3c 宗主の交代だけ旧へ', [FLAG1, (DIP, 'if (take is not null && VassalAcceptByForce(winner, take, c))', 'if (take is not null)')]),
    ('μ4 SubmitLine の相手を勝者に', [FLAG1, (DIP, 'ColonizeForce(winner, target, c) >= SubmitLine(target, c);', 'ColonizeForce(winner, target, c) >= SubmitLine(winner, c);')]),
]

def apply(path, old, new):
    b = open(path, 'rb').read()
    o, n = old.encode('utf-8'), new.encode('utf-8')
    assert b.count(o) == 1, (path, old, b.count(o))
    open(path, 'wb').write(b.replace(o, n))

def run(cmd):
    return subprocess.run(cmd, cwd=TREE, capture_output=True, text=True, encoding='utf-8', errors='replace')

lines = []
for name, edits in MUTS:
    run(['git', 'checkout', '--', 'PriceOfBread.SimCore'])
    for e in edits:
        apply(*e)
    b = run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '-v', 'q', '-nologo'])
    if b.returncode != 0:
        lines.append('%s\tビルド失敗' % name); continue
    trx = os.path.join(ART, 'mut_%d.trx' % len(lines))
    run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', ART, '--no-build',
         '--filter', 'FullyQualifiedName~VassalAcceptByForceTests', '--logger', 'trx;LogFileName=' + trx])
    t = open(trx, encoding='utf-8').read() if os.path.exists(trx) else ''
    res = sorted((re.sub(r'^.*VassalAcceptByForceTests\.', '', m.group(1)), m.group(2))
                 for m in re.finditer(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="(\w+)"', t))
    red = [k for k, v in res if v != 'Passed']; green = [k for k, v in res if v == 'Passed']
    lines.append('%s\t件数 %d\t赤 %d：%s\t緑 %d：%s' % (name, len(res), len(red), '・'.join(red), len(green), '・'.join(green)))
run(['git', 'checkout', '--', 'PriceOfBread.SimCore'])
with open(OUT, 'wb') as f:
    f.write(('\n'.join(lines) + '\n').encode('utf-8'))
