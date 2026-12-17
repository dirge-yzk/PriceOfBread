# (2018) c291fa 突然変異の台本（使い捨ての木で 1 つずつ当て、ビルドして門の試験を回し、trx から赤の試験の名を集める）。
# 呼び方： python -I -X utf8 mut.py <使い捨ての木> <成果物のフォルダ> <出力のフォルダ> [突然変異の名…]（環境 MUT_FILTER で試験の絞りを差し替える＝追記 4 の番人だけを回す時）
import sys, os, subprocess, re, xml.etree.ElementTree as ET
tree, art, out = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(out, exist_ok=True)
SRC = os.path.join(tree, 'PriceOfBread.SimCore', 'MultiNationSim.cs')
MUTS = {
    'M1_戻しを外す': [(b'        ReturnSelfClaims(pw, selfGold);', b'        _ = selfGold;')],
    'M2_保有へ足す所を外す': [(b'p.BondHoldings += y * (', b'p.BondHoldings += 0 * y * (')],
    'M3_x2を外す': [(b'x2 = inherits ? cP * dR / sumD : 0;', b'x2 = 0.0 * (inherits ? cP * dR / sumD : 0);')],
    'M4_外債を下げない': [(b'pw.ForeignDebt -= y; pw.ForeignBondClaims -= y;', b'pw.ForeignBondClaims -= y;')],
    'M5_GovDebtも下げる': [(b'pw.ForeignDebt -= y; pw.ForeignBondClaims -= y;', b'pw.ForeignDebt -= y; pw.ForeignBondClaims -= y; pw.GovDebt -= y;')],
    'M6_合併の後の債権の和でx1': [(b'SelfClaimsGold(sumD, cR, cP,', b'SelfClaimsGold(sumD, cR + cP, cP,')],
    'M7_D_pを決着の前の値で': [(b'double cR = rw.ForeignBondClaims.Value * rw.FxRate,', b'double dP0 = pw.ForeignDebt.Value * pw.FxRate, cR = rw.ForeignBondClaims.Value * rw.FxRate,'),
                              (b'pw.ForeignDebt.Value * pw.FxRate, inherit is not null);', b'dP0, inherit is not null);')],
}
FILTER = os.environ.get('MUT_FILTER') or ('FullyQualifiedName~SelfClaimReturnTests|FullyQualifiedName~DissolveNationTests|FullyQualifiedName~FiscalTests.再併合_反乱国の与信と負の国庫'
          '|FullyQualifiedName~FiscalTests.内戦の国債は勝った反乱側')
orig = open(SRC, 'rb').read()
names = sys.argv[4:] or list(MUTS)
for name in names:
    b = orig
    for o, n in MUTS[name]:
        assert b.count(o) == 1, (name, o); b = b.replace(o, n)
    open(SRC, 'wb').write(b)
    try:
        r = subprocess.run(['dotnet', 'build', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art], cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace')
        if r.returncode != 0:
            open(os.path.join(out, name + '.txt'), 'w', encoding='utf-8', newline='\n').write('ビルド失敗\n' + r.stdout[-3000:]); continue
        trx = os.path.join(out, name + '.trx')
        if os.path.exists(trx): os.remove(trx)
        subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--no-build', '--artifacts-path', art, '--filter', FILTER,
                        '--logger', f'trx;LogFileName={trx}'], cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace')
        ns = {'t': 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
        root = ET.parse(trx).getroot(); res = root.findall('.//t:UnitTestResult', ns)
        red = sorted(x.get('testName') for x in res if x.get('outcome') != 'Passed')
        with open(os.path.join(out, name + '.txt'), 'w', encoding='utf-8', newline='\n') as f:
            f.write(f'{name}: 回した {len(res)}・赤 {len(red)}\n')
            for t in red: f.write(f'  赤 {t}\n')
    finally:
        open(SRC, 'wb').write(orig)
open(os.path.join(out, 'mut.done'), 'w').write('done\n')
