# (1762) c226ck 突然変異の台本：使い捨ての木に 1 つずつ変異を入れ、名指しの門（DiscoveryClockStockTests）を回して門ごとの赤と緑を表にする。
#   python -I -X utf8 mut_ck.py <使い捨ての木> <成果物のフォルダ> <出力のフォルダ>
import sys, os, subprocess, glob, xml.etree.ElementTree as ET
TREE, ART, OUT = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(OUT, exist_ok=True)
F = 'PriceOfBread.SimCore/Discovery.cs'
MUT = {
    # (1762) 後半：03a316bd3 で KnowledgeGainMonths を Calendar.PerMonthToPerQuarter へ替えた＝mu1・mu3 の置き換え元をその字に合わせた（前半の表は 05afc2ef6 の字で取った）。
    'mu1': ('? Calendar.PerMonthToPerQuarter(worldAdv / labor) : 0;', '? Calendar.PerMonthToPerQuarter(worldAdv / 7854.08) : 0;'),
    'mu2': ('double s = (dk / d - 1.0) / width + 0.5;', 'double s = (dk / 1.0 - 1.0) / width + 0.5;'),
    'mu3': ('? Calendar.PerMonthToPerQuarter(worldAdv / labor) : 0;', '? Calendar.PerMonthToPerQuarter(labor / worldAdv) : 0;'),
    'mu4': ('=> c.DiscoveryClockStock > 0 && c.DiscoveryEngineerHalfPerMonth > 0', '=> false && c.DiscoveryClockStock > 0 && c.DiscoveryEngineerHalfPerMonth > 0'),
    'mu5': ('double x = a / labN;', 'double x = a;'),   # 自国の項を絶対量へ戻す（反証役の所見 3）
}
FILTER = sys.argv[5] if len(sys.argv) > 5 else 'FullyQualifiedName~DiscoveryClockStockTests'   # (1762) 後半：書き換えた試験の束を名指しする口
names = list(MUT) if len(sys.argv) < 5 else sys.argv[4].split(',')
p = os.path.join(TREE, F)
orig = open(p, 'rb').read()
lines = []
try:
    for k in names:
        a, b = MUT[k]
        s = orig.decode('utf-8')
        assert s.count(a) == 1, (k, 'の置き換え元が 1 つでない')
        open(p, 'wb').write(s.replace(a, b).encode('utf-8'))
        trx = os.path.join(OUT, f'{k}.trx')
        if os.path.exists(trx): os.remove(trx)
        r = subprocess.run(['dotnet', 'test', os.path.join(TREE, 'PriceOfBread.Tests', 'PriceOfBread.Tests.csproj'), '-c', 'Release', '--artifacts-path', ART,
                            '--filter', FILTER, '--logger', f'trx;LogFileName={trx}', '-nologo'],
                           capture_output=True, text=True, encoding='utf-8', errors='replace')
        open(os.path.join(OUT, f'{k}.log'), 'w', encoding='utf-8', newline='\n').write(r.stdout[-4000:] + r.stderr[-2000:])
        res = {}
        if os.path.exists(trx):
            ns = {'t': 'http://microsoft.com/schemas/VisualStudio/TeamTest/2010'}
            for u in ET.parse(trx).getroot().iter('{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}UnitTestResult'):
                nm = u.get('testName').split('.')[-1]
                res[nm[:2]] = '赤' if u.get('outcome') != 'Passed' else '緑'
                if u.get('outcome') != 'Passed': res.setdefault('赤の名', []).append(u.get('testName').split('PriceOfBread.Tests.')[-1])
        reds = res.get('赤の名', [])
        row = f"{k}\t{a} → {b}\t" + '\t'.join(f"{t}:{res.get(t, '無')}" for t in ('T1', 'T2', 'T3', 'T4')) + f"\trc={r.returncode}\t赤 {len(reds)} 本：" + '／'.join(reds)
        print(row, flush=True); lines.append(row)
finally:
    open(p, 'wb').write(orig)
open(os.path.join(OUT, 'table.txt'), 'w', encoding='utf-8', newline='\n').write('\n'.join(lines) + '\n')
