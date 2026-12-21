import sys, subprocess, re
# 使い方: python -I -X utf8 mut.py <μ名> <新旧: new|old>  （エンジンかテストを当てて試験を回し、戻す）
R = 'D:/PoB_work/wt_c311bt/'
ES = R + 'PriceOfBread.SimCore/EconomyStep.cs'
TF = R + 'PriceOfBread.Tests/BuildingGoodBundleTests.cs'
mu, form = sys.argv[1], sys.argv[2]

def rd(p): return open(p, 'rb').read()
def wr(p, b): open(p, 'wb').write(b)

es0, tf0 = rd(ES), rd(TF)
es, tf = es0, tf0
if mu == 'mu1':
    k = 'private static void AccumulateFactoryBuild(Region region, Coefficients coef, ConsBundle bundle, double[] investDemand, ref double factoryBuildUnits, World? world)\r\n    {'.encode()
    if k not in es: k = k.replace(b'\r\n', b'\n')
    assert es.count(k) == 1
    es = es.replace(k, k + (b'\r\n' if b'\r\n' in k else b'\n') + b'        if (factoryBuildUnits >= 0) return;')
elif mu == 'mu2':
    k = b'if (cs.ConstructionLeft > 0)\r\n                {' if False else b'            if (cs.ConstructionLeft > 0)'
    assert es.count(k) == 1, es.count(k)
    es = es.replace(k, b'            if (false && cs.ConstructionLeft > 0)')
elif mu == 'mu3':
    nl = b'\r\n' if b'\r\n' in es else b'\n'
    k = b'if (cap && region.InvestorPopIndex >= 0)' + nl + b'        {' + nl + b'            bundle = BundleOf(region, coef);'
    assert es.count(k) == 1, es.count(k)
    es = es.replace(k, k.replace(b'BundleOf(region, coef)', b'ConsBundle.Steel(coef)'))
if form == 'old':
    k = 'b[0] > a[0], $"着工中'.encode()
    assert tf.count(k) == 1
    tf = tf.replace(k, 'b[0] > 0, $"着工中'.encode())
try:
    wr(ES, es); wr(TF, tf)
    out = subprocess.run(['dotnet', 'test', R + 'PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', 'D:/PoB_work/c311bt_art',
                          '--filter', 'FullyQualifiedName~BuildingGoodBundleTests.工場建設の材料は建造物の組'],
                         capture_output=True, text=True, encoding='utf-8', errors='replace', cwd=R).stdout
finally:
    wr(ES, es0); wr(TF, tf0)
last = [l for l in out.splitlines() if '合格:' in l or '失敗!' in l or '成功!' in l]
msg = [l.strip() for l in out.splitlines() if '増えない' in l or '立たない' in l][:1]
print(mu, form, last[-1:] , msg)
