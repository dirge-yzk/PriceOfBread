"""(2368) c373bp 突然変異の台本。python -I -X utf8 mut_bp.py <使い捨ての木（この枝の写し）> <出力の表>
1 つずつ入れて FiscalTests と CreditTests を回し、赤になった門を事前登録 [6] の予定と比べ、元へ戻す。① は着手前の木の式そのもの。"""
import re, subprocess, sys
T, OUT = sys.argv[1:3]
W, C = 'PriceOfBread.SimCore/World.cs', 'PriceOfBread.SimCore/Credit.cs'
P = '1e-9 ? GovAvgCouponPerYear / GovBondRatePerYear : 1.0;'
MUT = [
 ('m0 壊さない（対照）', '', []),
 ('m1 分子を基礎金利へ戻す（着手前の式＝何もしない実装）', 'G1a G1c G1d G1f G2 G3a G3b G3d G3e G3f', [(W, P, '1e-9 ? Coef.BondBaseRatePerYear / GovBondRatePerYear : 1.0;')]),
 ('m2 分子と分母を入れ替える', 'G1b G1c G1d G1f G2 G3b G3c G3d G3f', [(W, P, '1e-9 ? GovBondRatePerYear / GovAvgCouponPerYear : 1.0;')]),
 ('m3 分母をクーポンにする（いつも 1）', 'G1b G1c G1d G1f G2 G3b G3c G3f', [(W, P, '1e-9 ? GovAvgCouponPerYear / GovAvgCouponPerYear : 1.0;')]),
 ('m4 評価損の max(0, ·) を外す', 'G3d', [(C, 'Math.Max(0, 1.0 - w.BondPrice)', '(1.0 - w.BondPrice)')]),
]
G1 = {(.048, .048): 'a', (.024, .048): 'b', (.03, .06): 'c', (.06, .04): 'd', (.03, 0.): 'e', (0., .048): 'f'}
G3 = {(.048, .048, 3., 0.): 'a', (.03, .06, 3., 0.): 'b', (.024, .048, 3., 0.): 'c', (.06, .03, 3., 1.3): 'd', (.048, .048, 3., 1.3): 'e', (.03, .06, .5, 0.): 'f', (.03, .06, 0., 0.): 'g'}
def gate(name, args):
    v = tuple(round(float(x), 9) for x in re.findall(r': (-?[\d.]+(?:[eE]-?\d+)?)', args))
    if name.startswith('国債の価格_平均クーポン'): return 'G1' + G1[v[:2]]
    if name.startswith('国債の価格_市場の金利が高いまま'): return 'G2'
    if name.startswith('国債の評価損はクーポンより'): return 'G3' + G3[v[:4]]
    return '〔前からの試験〕' + name
F = 'FullyQualifiedName~PriceOfBread.Tests.FiscalTests|FullyQualifiedName~PriceOfBread.Tests.CreditTests'
R = ['# (2368) 突然変異の表（使い捨ての写し・FiscalTests と CreditTests。門の番は事前登録 measurements/m2368_20261228_prereg_bp.txt の [5]）']
for name, want, ed in MUT:
    keep = {}
    for f, o, n in ed:
        p = f'{T}/{f}'; b = open(p, 'rb').read(); keep.setdefault(p, b); assert b.count(o.encode()) == 1, (name, b.count(o.encode())); open(p, 'wb').write(b.replace(o.encode(), n.encode()))
    try: r = subprocess.run(['dotnet', 'test', f'{T}/PriceOfBread.Tests', '-c', 'Release', '--filter', F], capture_output=True)
    finally:
        for p, b in keep.items(): open(p, 'wb').write(b)
    s = r.stdout.decode('utf-8', 'replace')
    red = sorted({gate(m.group(1), m.group(2)) for l in s.splitlines() if (m := re.match(r'\s*(?:失敗|Failed) PriceOfBread\.Tests\.\w+\.(\w+)(.*)', l))})
    tail = [l.strip() for l in s.splitlines() if '合計:' in l or 'error CS' in l][-1:]
    new = {x for x in red if x.startswith('G')}; w = set(want.split())
    verdict = '一致' if new == w and tail and 'error' not in tail[0] else f'違う（予定が緑 {" ".join(sorted(w - new)) or "無し"}・予定の外の赤 {" ".join(sorted(new - w)) or "無し"}）'
    R.append(f'{name}\t予定 {want or "無し"}\t赤 {" ".join(red) or "無し"}\t{verdict}\t{tail[0] if tail else "?"}')
    open(OUT, 'w', encoding='utf-8', newline='\n').write('\n'.join(R) + '\n')
