# (1512) c167sm 突然変異の台本（使い捨ての木で、触れた試験のクラスだけを回す）。前例 scripts/instruments/c166fb/mut.py。
#   python -I -X utf8 scripts/instruments/c167sm/mut.py <使い捨ての木> <artifacts> <出力フォルダ> <結果の txt>
# 木は線のコミットから作った worktree。突然変異ごとにファイルをバイトで書き換え、試験を回し、trx の名ごとの結果を写して元へ戻す。
# 予言は measurements/m1512_20261202_prereg_sm.txt の [3]。結果の行にクラスごとの赤の名を書く（判定は担当が読む）。
import os, re, subprocess, sys

tree, art, out, res = sys.argv[1:5]
P = 'PriceOfBread.SimCore/PopDecision.cs'
M = 'PriceOfBread.SimCore/Meritocracy.cs'
U = 'PriceOfBread.SimCore/Instruments/InstrumentsUrx.cs'
os.makedirs(out, exist_ok=True)
ALL = ['UrxInstrumentTests', 'UrbanFlowRealTests', 'RdhInstrumentTests', 'EmptyUrbanValueTests', 'SerfGatePoolTests']

MUTS = [
    ('mu0', '突然変異なし（対照）', []),
    ('mu1', 'PopDecision の農奴の門の掛け算を外す', [(P, '            flow *= serfFree;', '            flow *= 1.0;')]),
    ('mu2', '計器の写し UrxPdDrive だけ門を外す（旧の G＝0）', [(U, 'double f = serfFree;', 'double f = 1.0;')]),
    ('mu3', '計器の写し UrxMkt の FlowOf だけ門を外す', [(U, 'if (f > 0) f *= serfFree;', 'if (f > 0) f *= 1.0;')]),
    ('mu4', 'Meritocracy のプールの門の掛け算を外す', [(M, 'flow *= serfFreePool;', 'flow *= 1.0;')]),
    ('mu5', 'プールの門から SerfGateCoversPool の項を外す（常に掛ける）', [(M, 'if (c.SerfGateCoversPool > 0 && !src.IsUrban)', 'if (!src.IsUrban)')]),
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


lines = ['# (1512) c167sm 突然変異の結果（台本 scripts/instruments/c167sm/mut.py・木 ' + tree + '）', '# 突然変異\t回した数\t赤の数\t赤の名（; 区切り）']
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
