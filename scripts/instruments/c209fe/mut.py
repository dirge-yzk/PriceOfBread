# (1710) c209fe 突然変異（㉚）：使い捨ての木（git archive）に 1 か所ずつ変異を入れ、名指しの試験だけを回して赤と緑を書く（バイトで読み書き・隔離ビルド）。
# 使い方: python -I -X utf8 mut.py <コミット> <作業フォルダ（D:/…）> <出力の表>
import sys, os, subprocess, shutil, tarfile
commit, work, out = sys.argv[1], sys.argv[2], sys.argv[3]
REPO = 'D:/PoB_work/wt_c209fe'
F = 'PriceOfBread.Runner/PlayFacts.cs'
MUT = [
 ('μ1_値段を参照価格へ戻す', F,
  'double P(int id) => id >= 0 && id < cap0.Markets.Length ? cap0.Markets[id].Price : 0;',
  'double P(int id) => id >= 0 && id < Catalog.RefPrices.Length ? Catalog.RefPrices[id] : 0;',
  'FullyQualifiedName~工場の見積り'),
 ('μ2_首都州でない州の値段を読む', F,
  'var cap0 = w.Regions[0];', 'var cap0 = w.Regions[1];',
  'FullyQualifiedName~工場の見積り'),
 ('μ3_束の2枠目を外す', F,
  'double sum = bun.Q0 * units * P(bun.G0) + bun.Q1 * units * P(bun.G1);', 'double sum = bun.Q0 * units * P(bun.G0);',
  'FullyQualifiedName~工場の見積り'),
 ('μ4_世俗の取り分を外す', F,
  'if (p.LaborPopIndex >= 0 && p.LaborPopIndex == r.TeacherPopIndex) secular += p.Output;', '',
  'FullyQualifiedName~エリートの内訳'),
]
tree = work + '/mut_tree'; art = work + '/mut_art'
lines = ['(1710) c209fe 突然変異の結果（木＝%s・scripts/instruments/c209fe/mut.py）' % commit]
def test(flt):
    r = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests.Ui', '-c', 'Release', '--artifacts-path', art, '--filter', flt], capture_output=True)
    t = r.stdout.decode('utf8', 'replace').strip().splitlines()
    return ' / '.join([x for x in t if '失敗' in x or 'エラー' in x][-1:])
shutil.rmtree(tree, ignore_errors=True); os.makedirs(tree, exist_ok=True)
tar = work + '/t.tar'
subprocess.run(['git', '-C', REPO, 'archive', '-o', tar, commit, 'PriceOfBread.SimCore', 'PriceOfBread.Display', 'PriceOfBread.Runner', 'PriceOfBread.App', 'PriceOfBread.Tests', 'PriceOfBread.Tests.Ui', 'PriceOfBread.slnx', 'scripts/play'], check=True)
tarfile.open(tar).extractall(tree, filter='data')
p = tree + '/' + F
orig = open(p, 'rb').read()
for name, f, a, b, flt in MUT + [('復元後 緑確認', F, None, None, 'FullyQualifiedName~PlayHarnessTests')]:
    open(p, 'wb').write(orig)
    if a is not None:
        assert orig.count(a.encode()) == 1, name
        open(p, 'wb').write(orig.replace(a.encode(), b.encode()))
    lines.append(f'{name}	{flt}	{test(flt)}')
open(p, 'wb').write(orig)
open(out, 'w', encoding='utf8').write(chr(10).join(lines) + chr(10))
