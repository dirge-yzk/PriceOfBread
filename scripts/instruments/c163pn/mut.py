# (1493) c163pn 突然変異の台本（使い捨ての木で、触れた試験のクラスだけを回す）。
#   python -I -X utf8 scripts/instruments/c163pn/mut.py <使い捨ての木> <artifacts> <出力フォルダ> <結果の txt>
# 木は線の最後のコミットから作った worktree。突然変異ごとにファイルをバイトで書き換え、試験を回し、trx の名ごとの結果を写して元へ戻す。
# 予言は measurements/m1493_20261201_prereg_pn.txt の [3]。結果の行にクラスごとの赤の名を書く（判定は担当が読む）。
import os, re, subprocess, sys

tree, art, out, res = sys.argv[1:5]
TP = 'PriceOfBread.SimCore/Transport.cs'
MP = 'PriceOfBread.SimCore/MultiNationSim.cs'
CT = 'PriceOfBread.Tests/ConservationTests.cs'
RT = 'PriceOfBread.Tests/RailProcureNationalTests.cs'
os.makedirs(out, exist_ok=True)

RAIL = ['RailProcureNationalTests', 'RailPairedBuyTests']
SAV = ['ClearingFillInstrumentTests', 'SecessionTreasuryShareTests', 'MerchInstrumentTests', 'ColonyPettyEntryTests', 'InvfinInstrumentTests',
       'RefactorBundle1Tests', 'InheritanceLawTests', 'Rs2LordOppositionTests', 'Rs3LordReverseGainTests', 'TreasLedgerInstrumentTests']

MUTS = [
    ('mu0', '突然変異なし（対照）', [], RAIL + SAV),
    ('mu1', 'BuyPaired の国の中の買いを外す', [(TP, 'if (q - buy > 1e-9) { rm?.NatPre(', 'if (q - buy > 1e300) { rm?.NatPre(')], RAIL),
    ('mu1b', 'ProcureNationalFrom の買いの後で売り手の在庫を戻す', [(TP, 'double got = InternationalMarket.Procure(w, src, gi, take, investor);',
                                                   'double got = InternationalMarket.Procure(w, src, gi, take, investor); src.Markets[gi].Stock += got > 1e-9 ? got : 0.0;')], RAIL),
    ('mu2', 'NationalSource の運賃つきの値段の比べを逆に', [(TP, 'if (src is null || unit < bestUnit) { src = b;', 'if (src is null || unit > bestUnit) { src = b;')], RAIL),
    ('mu3', '同じ国の条件を外す（候補の輪を全ての国の州へ）', [
        (TP, 'foreach (var b in w.Regions)\n        {\n            if (ReferenceEquals(b, r) || gi >= b.Markets.Length) continue;',
             'foreach (var b in MutAll ?? w.Regions)\n        {\n            if (ReferenceEquals(b, r) || gi >= b.Markets.Length) continue;'),
        (TP, '    internal static (double K, double RailK) LandMul(', '    internal static List<Region>? MutAll;\n    internal static (double K, double RailK) LandMul('),
        (MP, 'public void StepQuarter() { for (int d = 0; d < Calendar.DaysPerQuarter; d++) StepDay(); }',
             'public void StepQuarter() { var all = new List<Region>(); foreach (var n0 in Nations) all.AddRange(n0.World.Regions); Transport.MutAll = all; for (int d = 0; d < Calendar.DaysPerQuarter; d++) StepDay(); }')], RAIL),
    ('mu4', '試験の側で Board.SetSavings を何もしない形に', [(CT, 'internal static void SetSavings(this Pop p, double v) => SavingsField.SetValue(p, new MoneyStock(v));',
                                               'internal static void SetSavings(this Pop p, double v) { }')], SAV),
    ('mu5', '試験の側で T1 の盤面の A に線路の財の在庫を置く', [(RT, '        double bStock0 = b.Markets[c.RailGoodId].Stock;\n        // (1493)',
                                                 '        a.Markets[c.RailGoodId].Stock = 5.0;\n        double bStock0 = b.Markets[c.RailGoodId].Stock;\n        // (1493)')], RAIL),
]


def run(name, classes):
    env = dict(os.environ, AVALONIA_TELEMETRY_OPTOUT='1', TEMP=os.path.join(out, 'tmp'), TMP=os.path.join(out, 'tmp'))
    os.makedirs(env['TEMP'], exist_ok=True)
    bl = subprocess.run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '-v', 'q', '-nologo'], cwd=tree, env=env, capture_output=True)
    if bl.returncode != 0:
        open(os.path.join(out, name + '_build.txt'), 'wb').write(bl.stdout + bl.stderr)
        return None
    flt = '|'.join('FullyQualifiedName~' + c for c in classes)
    trx = os.path.join(out, name + '.trx')
    if os.path.exists(trx):
        os.remove(trx)
    t = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '--no-build', '--filter', flt,
                        '--logger', 'trx;LogFileName=' + name + '.trx', '--results-directory', out], cwd=tree, env=env, capture_output=True)
    open(os.path.join(out, name + '_test.txt'), 'wb').write(t.stdout + t.stderr)
    x = open(trx, 'r', encoding='utf-8').read()
    rows = re.findall(r'<UnitTestResult [^>]*testName="([^"]*)"[^>]*outcome="([A-Za-z]*)"', x)
    return sorted((n.replace('PriceOfBread.Tests.', ''), o) for n, o in rows)


lines = ['# (1493) c163pn 突然変異の結果（台本 scripts/instruments/c163pn/mut.py・木 ' + tree + '）', '# 突然変異\t回した数\t赤の数\t赤の名（; 区切り）']
for name, desc, edits, classes in MUTS:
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
        r = run(name, classes)
    finally:
        for fp, b in saved.items():
            open(fp, 'wb').write(b)
    if r is None:
        lines.append(name + '（' + desc + '）\tビルドの失敗')
    else:
        red = [n for n, o in r if o != 'Passed']
        lines.append(name + '（' + desc + '）\t' + str(len(r)) + '\t' + str(len(red)) + '\t' + ('; '.join(red) if red else 'なし'))
    open(res, 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
print('MUTDONE')
