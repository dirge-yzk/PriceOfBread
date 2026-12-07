# (1690) c204fj 注：旗 TargetStockByDemand は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1510) c167tf 突然変異（使い捨ての木で・足した試験のクラスと計器の写しの番人だけ）。
# 使い方：python -I -X utf8 mut_tf.py <使い捨ての木> <出力のフォルダ> <artifacts のパス>
#   木の上で、旗の既定を 1 にした形（Coefficients.cs）を μ の土台にする（μ4 は既定の旗で回る BuyShadowInstrumentTests が読む）。
#   μ0 なにもしない／μ1 MarketFlow の max を戻す／μ2 InventoryAdjust だけ旧／μ3 旗 0（3 か所とも旧）／μ4 計器の写し（InstrumentsBuyShadow）だけ旧。
#   〈旧に戻す〉＝その行の旗の条件 `TargetStockByDemand > 0` を `TargetStockByDemand > 9` に替える（既定 1 では偽＝max(床, …) の枝）。
import os, subprocess, sys, re
T, OUT, ART = sys.argv[1], sys.argv[2], sys.argv[3]
os.makedirs(OUT, exist_ok=True)
F = {
    'MF': 'PriceOfBread.SimCore/MarketFlow.cs',
    'ES': 'PriceOfBread.SimCore/EconomyStep.cs',
    'BS': 'PriceOfBread.SimCore/Instruments/InstrumentsBuyShadow.cs',
}
CO = 'PriceOfBread.SimCore/Coefficients.cs'
def rb(p): return open(os.path.join(T, p), 'rb').read()
def wb(p, b): open(os.path.join(T, p), 'wb').write(b)
orig = {k: rb(v) for k, v in F.items()}
co = rb(CO)
k0 = b'public double TargetStockByDemand = 0.0;'
if co.count(k0) == 1: wb(CO, co.replace(k0, b'public double TargetStockByDemand = 1.0;'))
assert rb(CO).count(b'public double TargetStockByDemand = 1.0;') == 1
OLD = {'MF': b'coef.TargetStockByDemand > 0', 'ES': b'coef.TargetStockByDemand > 0', 'BS': b'c.TargetStockByDemand > 0'}
MUT = [('mu0', []), ('mu1', ['MF']), ('mu2', ['ES']), ('mu3', ['MF', 'ES', 'BS']), ('mu4', ['BS'])]
FILTER = 'FullyQualifiedName~TargetStockByDemandTests|FullyQualifiedName~BuyShadowInstrumentTests'
res = []
for name, keys in MUT:
    for k in F: wb(F[k], orig[k])
    for k in keys:
        b = orig[k]; assert b.count(OLD[k]) == 1, (name, k)
        wb(F[k], b.replace(OLD[k], OLD[k][:-1] + b'9'))
    log = os.path.join(OUT, f'{name}.log')
    with open(log, 'wb') as lf:
        rc = subprocess.call(['dotnet', 'test', os.path.join(T, 'PriceOfBread.Tests/PriceOfBread.Tests.csproj'), '-c', 'Release', '--artifacts-path', ART,
                              '--filter', FILTER, '--logger', 'console;verbosity=normal'], stdout=lf, stderr=subprocess.STDOUT, cwd=T)
    txt = open(log, 'rb').read().decode('utf-8', 'replace')
    st = {}
    for m in re.finditer(r'^\s*(成功|失敗|Passed|Failed)\s+PriceOfBread\.Tests\.(\w+)\.(\S+)', txt, re.M):
        st[f'{m.group(2)}.{m.group(3)}'] = '緑' if m.group(1) in ('成功', 'Passed') else '赤'
    res.append((name, keys, rc, st))
for k in F: wb(F[k], orig[k])
wb(CO, co)
names = sorted({n for _, _, _, st in res for n in st})
lines = ['# (1510) c167tf 突然変異の結果（mut_tf.py・使い捨ての木 ' + T + '・既定の旗 1 の上）', 'μ\t替えた所\trc\t' + '\t'.join(n.split('.')[-1] if n.startswith('TargetStock') else n for n in names)]
for name, keys, rc, st in res:
    lines.append(f'{name}\t{"+".join(keys) or "-"}\t{rc}\t' + '\t'.join(st.get(n, '無') for n in names))
open(os.path.join(OUT, 'mutation.txt'), 'wb').write(('\n'.join(lines) + '\n').encode('utf-8'))
print('\n'.join(lines))
