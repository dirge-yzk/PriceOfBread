# (1513) c167pt 突然変異の台本（使い捨ての木で、足した試験のクラスだけを回す）。前例 scripts/instruments/c166fb/mut.py（run と書き戻しは同じ）。
#   python -I -X utf8 scripts/instruments/c167pt/mut.py <使い捨ての木> <artifacts> <出力フォルダ> <結果の txt>
# 木は線のコミットから作った worktree。突然変異ごとにファイルをバイトで書き換え、試験を回し、trx の名ごとの結果を写して元へ戻す。
# 予言は measurements/m1513_20261202_prereg_pt.txt の [3]。結果の行に赤の名を書く（判定は担当が読む）。
import os, re, subprocess, sys

tree, art, out, res = sys.argv[1:5]
E = 'PriceOfBread.SimCore/EconomyStep.cs'
os.makedirs(out, exist_ok=True)
ALL = ['ServicePriorityOrderTests']
COND = 'if (isService[gi] && (good.BaseNeed > 0 || gi == Catalog.HigherEducationId) && !(gi == Catalog.DomesticServiceId))   //'

MUTS = [
    ('mu0', '突然変異なし（対照）', []),
    ('mu1', '順位のループを逆順にする（2 → 0）', [(E, 'for (int rank = 0; rank < ServiceRankCount && remaining > 1e-12; rank++)', 'for (int rank = ServiceRankCount - 1; rank >= 0 && remaining > 1e-12; rank--)')]),
    ('mu2', '優先配分の条件を教育と高等教育だけにする（医療が外れる）', [(E, COND, 'if (isService[gi] && (gi == Catalog.EducationId || gi == Catalog.HigherEducationId) && !(gi == Catalog.DomesticServiceId))   //')]),
    ('mu3', '家事奉仕を優先配分へ戻す', [(E, COND, 'if (isService[gi] && (good.BaseNeed > 0 || gi == Catalog.HigherEducationId))   //')]),
]


def run(name):
    env = dict(os.environ, AVALONIA_TELEMETRY_OPTOUT='1', TEMP=os.path.join(out, 'tmp'), TMP=os.path.join(out, 'tmp'))
    os.makedirs(env['TEMP'], exist_ok=True)
    bl = subprocess.run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], cwd=tree, env=env, capture_output=True)
    if bl.returncode != 0:
        open(os.path.join(out, name + '_build.txt'), 'wb').write(bl.stdout + bl.stderr)
        return None
    flt = '|'.join('FullyQualifiedName~' + c for c in ALL)
    trx = os.path.join(out, name + '.trx')
    if os.path.exists(trx):
        os.remove(trx)
    t = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '--no-build', '--filter', flt,
                        '--logger', 'trx;LogFileName=' + name + '.trx', '--results-directory', out], cwd=tree, env=env, capture_output=True)
    open(os.path.join(out, name + '_test.txt'), 'wb').write(t.stdout + t.stderr)
    x = open(trx, 'r', encoding='utf-8').read()
    rows = re.findall(r'<UnitTestResult [^>]*testName="([^"]*)"[^>]*outcome="([A-Za-z]*)"', x)
    return sorted((n.replace('PriceOfBread.Tests.', ''), o) for n, o in rows)


lines = ['# (1513) c167pt 突然変異の結果（台本 scripts/instruments/c167pt/mut.py・木 ' + tree + '）', '# 突然変異\t回した数\t赤の数\t赤の名（; 区切り）']
for name, desc, edits in MUTS:
    saved = {}
    try:
        for p, o, n in edits:
            fp = os.path.join(tree, p)
            b = open(fp, 'rb').read()
            saved.setdefault(fp, b)
            ob, nb = o.encode('utf-8'), n.encode('utf-8')
            if b.count(ob) != 1:
                raise SystemExit('突然変異の当て先が 1 本でない：' + name + ' ' + p + '（' + str(b.count(ob)) + '）')
            open(fp, 'wb').write(b.replace(ob, nb))
        r = run(name)
    finally:
        for fp, b in saved.items():
            open(fp, 'wb').write(b)
    if r is None:
        lines.append(name + '（' + desc + '）\tビルドの失敗')
    else:
        red = [n for n, o in r if o != 'Passed']
        lines.append(name + '（' + desc + '）\t' + str(len(r)) + '\t' + str(len(red)) + '\t' + ('; '.join(red) if red else 'なし'))
    open(res, 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
print('done')
