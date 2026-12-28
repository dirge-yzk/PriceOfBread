# (2367) c373ao 画面だけを壊す突然変異（事前登録 [10] の p1〜p4）。使い方：python -I -X utf8 mut_ui.py <コミット> <使い捨ての写し> <出力> [木]
import subprocess, sys, os, re, io, tarfile
rev, M, OUT = sys.argv[1:4]; T = sys.argv[4] if len(sys.argv) > 4 else os.path.dirname(os.path.abspath(__file__)) + '/../../..'
PO = 'PriceOfBread.App/ViewModels/GameViewModel.Politics.cs'
os.makedirs(M, exist_ok=False)
tarfile.open(fileobj=io.BytesIO(subprocess.run(['git', '-C', T, 'archive', rev, 'PriceOfBread.SimCore', 'PriceOfBread.Display', 'PriceOfBread.App', 'PriceOfBread.Runner', 'PriceOfBread.Tests', 'PriceOfBread.Tests.Ui', 'PriceOfBread.slnx', *[f for f in subprocess.run(['git', '-C', T, 'ls-tree', '--name-only', rev], capture_output=True, text=True, encoding='utf-8').stdout.split('\n') if f.endswith(('.props', '.targets', '.json', '.config'))]], capture_output=True, check=True).stdout)).extractall(M, filter='data')
base = open(f'{M}/{PO}', 'rb').read()
MUT = {'p0': [], 'p1': [('c.MilitaryQualityGoods, qRates, true, true)', 'c.MilitaryQualityGoods, qRates, true)')], 'p2': [('c.MilitaryTier3Goods, t3Rates, true, true)', 'c.MilitaryTier3Goods, t3Rates, true)')],
       'p3': [('c.MilitaryAirGoods, airRates, false, true)', 'c.MilitaryAirGoods, airRates, false)')], 'p4': [('aCost += airFuelNeed * PriceAfford(Catalog.CrudeOilId) * ', 'aCost += airFuelNeed * ')]}
out = open(OUT, 'w', encoding='utf-8', newline='\n'); out.write(f'# 画面だけの突然変異（{rev}・WarConsumableScreenTests）\n')
for n, ed in MUT.items():
    d = base
    for a, b in ed: assert d.count(a.encode()) == 1, (n, d.count(a.encode())); d = d.replace(a.encode(), b.encode())
    open(f'{M}/{PO}', 'wb').write(d)
    b = subprocess.run(['dotnet', 'build', 'PriceOfBread.Tests.Ui', '-c', 'Release', '-v', 'q', '-nologo'], cwd=M, capture_output=True)
    if b.returncode: out.write(f'== {n} BUILDFAIL\n' + b.stdout.decode('utf-8', 'replace')[-1500:] + '\n'); out.flush(); continue
    p = subprocess.run(['dotnet', 'test', 'PriceOfBread.Tests.Ui', '-c', 'Release', '--no-build', '--filter', 'FullyQualifiedName~WarConsumableScreenTests'], cwd=M, capture_output=True)
    t = p.stdout.decode('utf-8', 'replace')
    out.write(f'== {n} rc={p.returncode}\n' + '\n'.join(re.sub(r' \[.*?(ms|s)\]|、期間.*', '', l) for l in t.split('\n') if re.match(r'\s+失敗 |.*合計: ', l)) + '\n'); out.flush()
