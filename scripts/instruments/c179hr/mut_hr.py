# (1581) c179hr 突然変異：使い捨ての木（git worktree）に 1 つずつ当て、門の試験を回して赤と緑を表にする。
# 使い方：python -I -X utf8 mut_hr.py <使い捨ての木> <出力の表> [μ の名...]
# 木は呼び手が用意する（枝 c179hr の器のコミット＋旗 1 のコミット）。μ ごとに元へ戻してから次へ進む。
import sys, os, subprocess

TREE, OUT = sys.argv[1], sys.argv[2]
ART = TREE.rstrip('/\\') + '_art'
FILTER = "FullyQualifiedName~CapitalHeadroomReturnTests|FullyQualifiedName~IndustrializationReaderTests.外資の余地"

MUTS = {
    # μ0 試験の旗の置き 1→0（G1・G2 の頭の行だけ）
    'mu0': [('PriceOfBread.Tests/CapitalHeadroomReturnTests.cs',
             '        var w = Britain().World; var c = w.Coef; var r = w.Region;\n        c.CapitalHeadroomFromReturn = 1;\n',
             '        var w = Britain().World; var c = w.Coef; var r = w.Region;\n        c.CapitalHeadroomFromReturn = 0;\n', 2)],
    # μ1 Headroom の旗 1 の枝を旧の式へ戻す
    'mu1': [('PriceOfBread.SimCore/CapitalMarket.cs',
             '=> c.CapitalHeadroomFromReturn > 0 ? c.CapitalIndTarget * w.ModernizeReturnShare()',
             '=> c.CapitalHeadroomFromReturn > 0 ? System.Math.Max(0, c.CapitalIndTarget - w.MeanIndustrialization)', 1)],
    # μ2 ModernizeReturnShare の代わりに 1.0
    'mu2': [('PriceOfBread.SimCore/CapitalMarket.cs',
             '=> c.CapitalHeadroomFromReturn > 0 ? c.CapitalIndTarget * w.ModernizeReturnShare()',
             '=> c.CapitalHeadroomFromReturn > 0 ? c.CapitalIndTarget * 1.0', 1)],
    # μ3 hdroom_s の新の列に旧の値を書く（計器の数えの返りの新の欄）
    'mu3': [('PriceOfBread.SimCore/Instruments/InstrumentsHdroom.cs',
             'return new HdroomRow(mean, old, shareW, n, wsum, target * shareW);',
             'return new HdroomRow(mean, old, shareW, n, wsum, old);', 1)],
}

def apply(edits, undo=False):
    for p, a, b, cnt in edits:
        fp = os.path.join(TREE, p)
        s = open(fp, 'rb').read()
        o, n = (b, a) if undo else (a, b)
        o, n = o.encode('utf-8'), n.encode('utf-8')
        assert s.count(o) == cnt, (p, s.count(o), cnt)
        open(fp, 'wb').write(s.replace(o, n))

def run(name):
    trx = f"{name}.trx"
    b = subprocess.run(['dotnet', 'build', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--artifacts-path', ART, '-v', 'q', '-nologo'],
                       cwd=TREE, capture_output=True, text=True, encoding='utf-8', errors='replace')
    if b.returncode != 0: return 'ビルド失敗', ''
    t = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests/PriceOfBread.Tests.csproj', '-c', 'Release', '--artifacts-path', ART, '--no-build',
                        '--filter', FILTER], cwd=TREE, capture_output=True, text=True, encoding='utf-8', errors='replace')
    failed = sorted({l.split('失敗 ', 1)[1].split(' [')[0].split('.')[-1] for l in t.stdout.splitlines() if l.strip().startswith('失敗 PriceOfBread')})
    summ = [l.strip() for l in t.stdout.splitlines() if '合計:' in l]
    return ('赤' if failed else '緑'), ' / '.join(failed) + ('  ｜' + summ[-1] if summ else '')

names = sys.argv[3:] or ['none'] + list(MUTS)
with open(OUT, 'ab') as f:
    for nm in names:
        edits = MUTS.get(nm, [])
        apply(edits)
        try:
            res, detail = run(nm)
        finally:
            apply(edits, undo=True)
        line = f"{nm}\t{res}\t{detail}\n"
        f.write(line.encode('utf-8')); f.flush()
        print(line, end='')
