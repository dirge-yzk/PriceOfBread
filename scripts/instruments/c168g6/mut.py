# (1517) c168g6 突然変異の台本（使い捨ての木で、触れた試験のクラスだけを回す）。前例 scripts/instruments/c167sm/mut.py。
#   python -I -X utf8 scripts/instruments/c168g6/mut.py <使い捨ての木> <artifacts> <出力フォルダ> <結果の txt> [回す名（, 区切り・省けば全部）]
# 木は線のコミットから作った worktree。突然変異ごとにファイルをバイトで書き換え、試験を回し、trx の名ごとの結果を写して元へ戻す。
# 予言は measurements/m1517_20261202_prereg_g6.txt の [3]。結果の行に赤の名を書く（判定は担当が読む）。
import os, re, subprocess, sys

tree, art, out, res = sys.argv[1:5]
only = sys.argv[5].split(',') if len(sys.argv) > 5 else None
S = 'PriceOfBread.SimCore/'
CM = S + 'CapitalMarket.cs'
os.makedirs(out, exist_ok=True)
ALL = ['CapitalCouponWriteDownTests', 'FiscalTests', 'HabitLogisticTests', 'HabitTests', 'TakeDustFloorTests', 'LandsaleInstrumentTests',
       'EmptyPopEstateTests', 'EmptyPopDebtFirstTests', 'BillBlockedColumnsTests', 'PopScanTests', 'DormantIdentityTests', 'OnDoubleReadScanTests', 'CpwdftInstrumentTests']

MUTS = [
    ('mu0', '突然変異なし（対照）', []),
    ('mu1', 'CapitalMarket の利札の書き落としを外す（外資の負債を落とさない）', [(CM, 'w[i].ForeignCapitalIn -= new MoneyStock(divWo);', '')]),
    ('mu2', 'CapitalMarket の逃避の額の取り直し（台帳の差）を外す', [(CM, 'if (flight > 1e-9) flightTotal = ftPreFlight + (fciPreFlight - w[i].ForeignCapitalIn.Value) * e[i];', '')]),
    ('mu2b', 'CapitalMarket の利札の足す額を台帳の差から落とした額へ戻す', [(CM, 'flightTotal += (fciPreWo - w[i].ForeignCapitalIn.Value) * e[i];', 'flightTotal += (divWo) * e[i];')]),
    ('mu3', 'Habit.NextStock を旧の線形の式へ戻す', [(S + 'Habit.cs', 'stock + h.Growth * perCapita * (1 - stock / h.Cap) - h.Decay * stock,', 'stock + h.Growth * perCapita - h.Decay * stock,')]),
    ('mu4', 'Pop.Take の額の床を 1e-12 へ戻す', [(S + 'Model.cs', 'if (!(take > 0) || !(held > 1e-9)) return 0;', 'if (!(take > 1e-12) || !(held > 1e-9)) return 0;')]),
    ('mu4b', '計器の写し InstrumentsLandsale だけ床を 1e-12 へ戻す', [(S + 'Instruments/InstrumentsLandsale.cs', 'double floor = 0;', 'double floor = 1e-12;')]),
    ('mu5', 'EmptyPopEstate.Core を頭で return させる', [(S + 'EmptyPopEstate.cs', '        // 人の居ない POP の在庫は常に相続へ回す（旗は焼き込み）\n', '        if (w.Regions.Count >= 0) return;\n')]),
    ('mu6', '計器の写し InstrumentsCpwd の旧の落としの額を 0 に固定する', [(S + 'Instruments/InstrumentsCpwd.cs', '{ woOld = System.Math.Min(f1 * c.CapitalDividendRatePerQuarter.Value - paid, f1); if (!(woOld > 1e-9)) woOld = 0; }', '{ woOld = 0; }')]),
    ('mu7', '計器の列 logisticFlag の字を 0 にする', [(S + 'Instruments/InstrumentsHabitlg.cs', 'a.Months.ToString(inv), "1",', 'a.Months.ToString(inv), "0",')]),
]


def run(name):
    env = dict(os.environ, AVALONIA_TELEMETRY_OPTOUT='1', TEMP=os.path.join(out, 'tmp'), TMP=os.path.join(out, 'tmp'))
    os.makedirs(env['TEMP'], exist_ok=True)
    bl = subprocess.run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], cwd=tree, env=env, capture_output=True)
    if bl.returncode != 0:
        open(os.path.join(out, name + '_build.txt'), 'wb').write(bl.stdout + bl.stderr)
        return None
    flt = '|'.join('FullyQualifiedName~PriceOfBread.Tests.' + c + '.' for c in ALL)
    trx = os.path.join(out, name + '.trx')
    if os.path.exists(trx):
        os.remove(trx)
    t = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '--no-build', '--filter', flt,
                        '--logger', 'trx;LogFileName=' + name + '.trx', '--results-directory', out], cwd=tree, env=env, capture_output=True)
    open(os.path.join(out, name + '_test.txt'), 'wb').write(t.stdout + t.stderr)
    x = open(trx, 'r', encoding='utf-8').read()
    rows = re.findall(r'<UnitTestResult [^>]*testName="([^"]*)"[^>]*outcome="([A-Za-z]*)"', x)
    return sorted((n.replace('PriceOfBread.Tests.', ''), o) for n, o in rows)


lines = ['# (1517) c168g6 突然変異の結果（台本 scripts/instruments/c168g6/mut.py・木 ' + tree + '）', '# 突然変異\t回した数\t赤の数\t赤の名（; 区切り）']
if only and os.path.exists(res):
    lines = open(res, 'r', encoding='utf-8').read().rstrip('\n').split('\n')
for name, desc, edits in MUTS:
    if only and name not in only:
        continue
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
