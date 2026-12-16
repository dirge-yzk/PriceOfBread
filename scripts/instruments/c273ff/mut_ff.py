# (1935) c273ff 突然変異の台本：使い捨ての木で 1 本ずつ当て、名指しの試験のクラスだけを回して赤と緑を表にする。
# 使い方：python -I -X utf8 mut_ff.py <使い捨ての木（git worktree・この線の頭）> <隔離ビルドの置き場> <出力の表>
import sys, subprocess, os, re
tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
E = 'PriceOfBread.SimCore/EconomyStep.cs'
MUTS = [
    ('M1', '作者 12-14 の (P−p) の正の部分', [(E, 'sc.F2E[id] * DetMath.Exp(-(bp - pMin) * t)', 'sc.F2E[id] * Math.Max(0.0, 1.0 / t - bp)')], 'FoodMixTests'),
    ('M2', 'P を b÷M（手元の額の全額）', [(E, 'double pUnit = (StapleLamBudget(p, b) + (nNeed - mNeed) * cUnit) / nNeed;', 'double pUnit = b / mNeed;')], 'FoodMixTests'),
    ('M3', 'X を最も安い 1 財に記す', [(E, 'if (mn > 0) for (int j = 0; j < n; j++) sc.F2W[j] += rest * (sc.F2Rj[sc.F2Order[j].Id] / mn) / rc;', 'if (mn > 0) sc.F2W[0] += rest / rc;')], 'FoodMixTests'),
    ('M4', 'X を混ざりの重み（e）の比で記す', [(E, 'for (int j = 0; j < n; j++) mn += sc.F2Rj[sc.F2Order[j].Id];', 'for (int j = 0; j < n; j++) mn += sc.F2E[sc.F2Order[j].Id] + 1e-300;'),
                                           (E, 'sc.F2W[j] += rest * (sc.F2Rj[sc.F2Order[j].Id] / mn) / rc;', 'sc.F2W[j] += rest * ((sc.F2E[sc.F2Order[j].Id] + 1e-300 / n) / mn) / rc;')], 'FoodMixTests'),
    ('M5', '1 回目に家計の全量を記す（2 度記し）', [(E, 'food ? coreDemand - popDemand * (1 - rationNow) + effDemand[gi] : coreDemand + effDemand[gi]', 'coreDemand + effDemand[gi]'),
                                                (E, 'scratch.F2HhRec += p2 ? popDemand : popDemand * rationNow;', 'scratch.F2HhRec += popDemand;')], 'FoodMixTests'),
    ('M6', '空の棚の判定を段差に戻す（ρ̂＝1）', [(E, 'sc.F2Rho[k] = rho;', 'sc.F2Rho[k] = 1.0;')], 'FoodMixTests|FullyQualifiedName~StapleTwoSidedTests|FullyQualifiedName~StapleBudgetBindTests'),
    ('M7', '重み e を外す', [(E, 'sc.F2E[id] * DetMath.Exp(-(bp - pMin) * t)', 'DetMath.Exp(-(bp - pMin) * t)')], 'FoodMixTests'),
    ('M8', 'p_min を引かない', [(E, 'sc.F2E[id] * DetMath.Exp(-(bp - pMin) * t)', 'sc.F2E[id] * DetMath.Exp(-bp * t)')], 'FoodMixTests'),
    ('M9', 'P′ を解かず比例で縮めるだけ', [(E, 'for (int it = 0; it < 4; it++)', 'for (int it = 0; it < 0; it++)')], 'FoodMixTests'),
    ('M10', 'P から自給の値を外す', [(E, 'double pUnit = (StapleLamBudget(p, b) + (nNeed - mNeed) * cUnit) / nNeed;', 'double pUnit = StapleLamBudget(p, b) / mNeed;')], 'FoodMixTests'),
    ('M11', 'P′ を解かず消費の並びの順に切る（頭で縮めない）', [(E, 'if (qty == mNeed && mNeed * c > b)', 'if (false)')], 'FoodMixTests'),
    ('M12', '肉 3 財に買い占めを掛ける', [(E, 'if (coef.PanicBuyWeight > 0 && g.Tier == GoodTier.Staple)', 'if (coef.PanicBuyWeight > 0 && g.Nutrition > 0)')], 'FoodMixTests'),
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
