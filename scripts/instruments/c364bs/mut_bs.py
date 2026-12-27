# (2327) c364bs 当て直しの継ぎ目の突然変異 2 本（m1・m2）と使用人の職探しの端 2 本（m3・m4・後半で足した）。python -I -X utf8 mut_bs.py <使い捨ての木> <出力> [名の頭…]：1 つずつ本体を壊し、main の試験の組だけを回して赤の名を書く。
import re, subprocess, sys
R, OUT = sys.argv[1].rstrip('/') + '/', sys.argv[2]; S = R + 'PriceOfBread.SimCore/'
F = 'FullyQualifiedName~ConsumableFillByNeedTests|FullyQualifiedName~InstrumentsArmsTests|FullyQualifiedName~NewMapCarryOverTests|FullyQualifiedName~RegionPriceLevelOwnerTests|FullyQualifiedName~ServantJobSearchTests'
M = [('m0 対照（何も変えない）', None, '', ''),
     ('m1 弾薬と馬の寄与の Math.Min を外す', S + 'EconomyStep.cs', 'if (stock is null || !(wear < 1.0)) return Math.Min(want, got);', 'if (stock is null || !(wear < 1.0)) return got;'),
     ('m2 建国の国の物価を継がず 1.0 に置く', S + 'World.cs', 'PriceLevel = parent.PriceLevel; CostPriceLevel = parent.CostPriceLevel;', 'PriceLevel = 1.0; CostPriceLevel = 1.0;'),
     ('m3 使用人の職探しの比べを ≧ にする（0÷0）', S + 'Meritocracy.cs', 'return best > min ? 1.0 - min / best : 0.0;', 'return best >= min ? 1.0 - min / best : 0.0;'),
     ('m4 使用人の職探しの比べを外す', S + 'Meritocracy.cs', 'return best > min ? 1.0 - min / best : 0.0;', 'return 1.0 - min / best;')]
if sys.argv[3:]: M = [m for m in M if m[0].split()[0] in sys.argv[3:]]
L = []
for name, f, a, b in M:
    if f:
        o = open(f, 'rb').read(); x = o.decode('utf-8'); assert x.count(a) == 1, (name, x.count(a)); open(f, 'wb').write(x.replace(a, b).encode('utf-8'))
    try:
        r = subprocess.run(['dotnet', 'test', R + 'PriceOfBread.Tests', '-c', 'Release', '--nologo', '--filter', F], capture_output=True, cwd=R); t = r.stdout.decode('utf-8', 'replace')
        red = sorted({q for q in re.findall(r'^\s+(?:失敗|Failed) (.+?) \[', t, re.M)}); tail = [l.strip() for l in t.split('\n') if re.search(r'合計|Total', l)]
        L.append(f'{name}\t赤 {len(red)}\t{"｜".join(q.replace("PriceOfBread.Tests.", "") for q in red) or "無し"}\t{" ".join(tail)[:200]}\trc={r.returncode}'); print(L[-1], flush=True)
        if not tail: print(t[-2000:])
    finally:
        if f: open(f, 'wb').write(o)
open(OUT, 'wb').write(('\n'.join(L) + '\n').encode('utf-8'))
