# (1606) c184sb 突然変異（(1602) c183fs の mut.py の型）：使い捨ての木で 1 つずつ置き換え→ビルド→絞った試験（trx）→戻す。
# 呼び方：python -I -X utf8 mut_sb.py <木> <出力の道> <隔離ビルドの道> [μ の名...]
import sys, subprocess, os, re
tree, out, art = sys.argv[1], sys.argv[2], sys.argv[3]
only = sys.argv[4:]
FE = 'PriceOfBread.SimCore/FactoryEquipment.cs'; ES = 'PriceOfBread.SimCore/EconomyStep.cs'; CO = 'PriceOfBread.SimCore/Coefficients.p04_trade.cs'
MUT = {
    'mu0_変えない': [],
    'mu1_傷みを戻す': [(ES, 'FactoryEquipment.WearSlots(region, dep, costL);', '{ }')],
    'mu2_1棟を旧の式へ': [(FE, 'double u = c.SlotWear > 0', 'double u = false && c.SlotWear > 0')],
    'mu3_既定を0へ': [(CO, 'public double SlotWear = 1;', 'public double SlotWear = 0;')],
    'mu4_国営の席も傷める': [(FE, 'if (pr > 0) s.Scale = s.BuiltScale + pr * (1.0 - dep);', 'if (pr > 0) { s.BuiltScale *= 1.0 - dep; s.Scale = s.BuiltScale + pr * (1.0 - dep); }')],
    'mu5_率を3倍': [(FE, 's.Scale = s.BuiltScale + pr * (1.0 - dep);', 's.Scale = s.BuiltScale + pr * (1.0 - 3 * dep);')],
    'mu6_能力を層の式へ': [(ES, 'if (slotsOn && FactoryEquipment.Eligible(s)) { s.Capacity', 'if (false && slotsOn && FactoryEquipment.Eligible(s)) { s.Capacity')],
    'mu7_盤面の前提の直しを外す': [('PriceOfBread.Tests/StateFactoryTests.cs', '&& extra < 20)', '&& extra < 0)')],
}
FILTER = ('FullyQualifiedName~FactorySlotTests|FullyQualifiedName~FactorySlotLinkTests|FullyQualifiedName~FactoryEquipmentTests|FullyQualifiedName~StateFactoryTests'
          '|FullyQualifiedName~FactoryCounterTests|FullyQualifiedName~InstrumentsFslotTests')
def sh(cmd):
    return subprocess.run(cmd, cwd=tree, capture_output=True, text=True, encoding='utf-8', errors='replace')
res = open(out, 'a', encoding='utf-8', newline='\n')
for name, reps in MUT.items():
    if only and name not in only: continue
    sh(['git', 'checkout', '--', '.'])
    ok = True
    for f, o, n in reps:
        p = os.path.join(tree, f); b = open(p, 'rb').read().decode('utf-8')
        if b.count(o) != 1: res.write(f'{name}\t置き換えの数 {b.count(o)}\t{f}\n'); ok = False; break
        open(p, 'wb').write(b.replace(o, n).encode('utf-8'))
    if not ok: continue
    trx = os.path.join(os.path.dirname(out), 'trx_mut'); os.makedirs(trx, exist_ok=True)
    r = sh(['dotnet', 'test', 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', art, '--filter', FILTER, '--logger', f'trx;LogFileName={name}.trx', '--results-directory', trx])
    fails = sorted(set(re.findall(r'^\s+失敗 PriceOfBread\.Tests\.(\S+)', r.stdout, re.M)))
    summ = [l.strip() for l in r.stdout.splitlines() if '合計' in l and ('失敗' in l or '成功' in l)]
    res.write(f'{name}\t{summ[-1] if summ else "要約なし rc=%d" % r.returncode}\n')
    for fl in fails: res.write(f'  赤 {fl}\n')
    res.flush()
sh(['git', 'checkout', '--', '.'])
res.close()
