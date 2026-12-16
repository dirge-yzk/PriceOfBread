# (1944) c275ff 突然変異の台本（2 回目・追記 3 で MU5〔挙動の側〕を足した）：使い捨ての木で 1 本ずつ当て、名指しの試験のクラスだけを回して赤と緑を表にする（c273ff/mut_ff.py の写し・突然変異の表だけ替えた）。
# 使い方：python -I -X utf8 mut_ff3.py <使い捨ての木（git worktree・この線の頭）> <隔離ビルドの置き場> <出力の表>
import sys, subprocess, os, re
tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
ONLY = set(sys.argv[4].split(',')) if len(sys.argv) > 4 else None   # 名指しの突然変異だけ（直した後の回し直し）
E = 'PriceOfBread.SimCore/EconomyStep.cs'
MUTS = [
    ('MU1', '2 回目の縛りの直しを外す（必要が Eps 以下の層の買いを R から引かない）', [(E, 'else if (staple) scratch.F2R[fdI] -= qty;', 'else { }')], 'FoodMixTests|FullyQualifiedName~PriceFactorFloorRemovalTests'),
    ('MU2', '配りの割合 F2W を 1 にする', [(E, 'sc.F2W[j] = !(rc > 0) ? 0 : q / rc;', 'sc.F2W[j] = !(rc > 0) ? 0 : 1.0;')], 'FoodMixTests|FullyQualifiedName~PriceFactorFloorRemovalTests'),
    ('MU3', '買い占めの分を許しから外す', [(E, 'sc.F2Q1[off + j] = q * pan[j]; mTot += q * pan[j] - q; }', 'sc.F2Q1[off + j] = q * pan[j]; }')], 'FoodMixTests|FullyQualifiedName~PriceFactorFloorRemovalTests'),
    ('MU4', '食の財に値段の冪を掛ける', [(E, 'double elasEff = food ? 0.0 : good.Elasticity;', 'double elasEff = good.Elasticity;'),
                                     (E, 'priceFactor = food ? 1.0 : Math.Min(selfFactor, elasMax);', 'priceFactor = Math.Min(selfFactor, elasMax);'),
                                     (E, 'double desired = food ? scratch.F2Q1[pIdx * f2N + scratch.F2Pos[gi] - 1] : marketNeed * priceFactor;', 'double desired = food ? scratch.F2Q1[pIdx * f2N + scratch.F2Pos[gi] - 1] * priceFactor : marketNeed * priceFactor;')], 'FoodMixTests|FullyQualifiedName~PriceFactorFloorRemovalTests'),
    ('MU5', '買い占めの倍を式の 2 倍にする（挙動の側・追記 3）', [(E, 'if (scarcity > 0.75) pan[j] = 1.0 + coef.PanicBuyWeight * (scarcity - 0.75) * 4.0;', 'if (scarcity > 0.75) pan[j] = 1.0 + coef.PanicBuyWeight * (scarcity - 0.75) * 8.0;')], 'FoodMixTests|FullyQualifiedName~PriceFactorFloorRemovalTests'),
]


def sh(cmd):
    r = subprocess.run(cmd, cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace')
    return r.returncode, r.stdout + r.stderr


lines = []
for name, what, edits, filt in MUTS:
    if ONLY and name not in ONLY:
        continue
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
    red = sorted(set(re.findall(r'失敗 PriceOfBread\.Tests\.([A-Za-z0-9_]+\.[^\s\[(]+)', o)))
    tot = re.findall(r'失敗:\s+(\d+)、合格:\s+(\d+)', o)
    lines.append(f'{name}\t{what}\t赤 {len(red)}（{tot[-1] if tot else "?"}）\t' + '・'.join(red))
    with open(out, 'wb') as fo:
        fo.write(('\n'.join(lines) + '\n').encode('utf-8'))
sh(['git', 'checkout', '--', E])
with open(out, 'wb') as fo:
    fo.write(('\n'.join(lines) + '\n').encode('utf-8'))
