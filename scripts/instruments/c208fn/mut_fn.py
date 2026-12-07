# (1706) c208fn 突然変異（㉚）：使い捨ての木（git archive）に 1 か所ずつ変異を入れ、名指しの試験だけを回して赤と緑を書く（バイトで読み書き・隔離ビルド）。
# 使い方: python -I -X utf8 mut_fn.py <コミット> <作業フォルダ（D:/…）> <出力の表>
import sys, os, subprocess, shutil
commit, work, out = sys.argv[1], sys.argv[2], sys.argv[3]
REPO = 'D:/PoB_work/wt_c208fn'
SC = 'PriceOfBread.SimCore/'
MUT = [
 ('μ1_移す時の控え(RailMoveBegin)を外す', SC+'Transport.cs',
  'var mv = Instruments.On ? Instruments.RailMoveBegin(from, r) : null;', 'var mv = (Instruments.RailMove?)null;',
  'FullyQualifiedName~TransportInstrumentTests'),
 ('μ2_船の移し(Receive の ship)を壊す', SC+'Transport.cs',
  'to.ShipCapacity = tot;', 'to.ShipCapacity = to.ShipCapacity;',
  'FullyQualifiedName~ConservationTests|FullyQualifiedName~NavalCedeFleetReturnTests|FullyQualifiedName~CedeRuleToLocalTests'),
 ('μ3_召集の残差(Residual)の計算を壊す', SC+'Instruments/InstrumentsCrown.cs',
  'row.Residual = row.PcNow - end;', 'row.Residual = 0.0;',
  'FullyQualifiedName~CrownPcInstrumentTests'),
]
tree = work + '/mut_tree'; art = work + '/mut_art'
def run(*a, **k): return subprocess.run(a, capture_output=True, **k)
lines = ['(1706) c208fn 突然変異の結果（木＝%s・scripts/instruments/c208fn/mut_fn.py）' % commit]
for name, f, a, b, flt in MUT:
    shutil.rmtree(tree, ignore_errors=True); os.makedirs(tree)
    tar = work + '/t.tar'
    subprocess.run(['git', '-C', REPO, 'archive', '-o', tar, commit], check=True)
    subprocess.run(['tar', '-xf', tar, '-C', tree], check=True)
    p = tree + '/' + f
    if not os.path.exists(p):
        import glob
        g = [x for x in glob.glob(tree + '/' + SC + '**/*.cs', recursive=True) if a.encode() in open(x, 'rb').read()]
        assert len(g) == 1, (name, g); p = g[0]
    d = open(p, 'rb').read(); assert d.count(a.encode()) == 1, name
    open(p, 'wb').write(d.replace(a.encode(), b.encode()))
    r = run('dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '--filter', flt)
    t = r.stdout.decode('utf8', 'replace').strip().splitlines()
    res = [x for x in t if '失敗' in x or 'エラー' in x][-1:] 
    lines.append(f'{name}\t{" / ".join(res)}')
open(out, 'w', encoding='utf8').write(chr(10).join(lines) + chr(10))
