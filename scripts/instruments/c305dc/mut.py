# (2070) c305dc 突然変異の台本：使い捨ての木に 1 つずつ変異を入れ、名指しの門の赤を確かめる（終わると元へ戻す）。
# 使い方: python -I -X utf8 mut.py <木> <出力ファイル> <mu1|mu2|mu3>
#   mu1 StockClockOn を常に偽にする → DiscoveryClockStockTests が赤
#   mu2 消した係数 DiscoveryClockWorldPerMonth を 1 か所に戻す → 名簿の番人（RetiredNameRosterTests）が赤
#   mu3 WorldAdvAndLabor の足す量を 2 倍にする → 世界の合計 W の一致の試験（DiscoveryClockTests）が赤
import sys, subprocess
tree, out, mu = sys.argv[1:4]
M = {
 'mu1': ('PriceOfBread.SimCore/Discovery.cs', '=> c.DiscoveryEngineerHalfPerMonth > 0 && c.DiscoveryClockRefShare', '=> false && c.DiscoveryEngineerHalfPerMonth > 0 && c.DiscoveryClockRefShare', 'FullyQualifiedName~DiscoveryClockStockTests'),
 'mu2': ('PriceOfBread.SimCore/Coefficients.p06_rank_discovery.cs', '    public double DiscoveryClockRampWidth = 0.1;', '    public double DiscoveryClockWorldPerMonth = 0;\n    public double DiscoveryClockRampWidth = 0.1;', 'FullyQualifiedName~RetiredNameRosterTests'),
 'mu3': ('PriceOfBread.SimCore/Discovery.cs', '                    if (u > 0) total += u;', '                    if (u > 0) total += 2 * u;', 'FullyQualifiedName~DiscoveryClockTests'),
}
f, a, b, flt = M[mu]
p = tree + '/' + f
s = open(p, 'rb').read().decode('utf-8'); assert s.count(a) == 1, (mu, s.count(a)); open(p, 'wb').write(s.replace(a, b).encode('utf-8'))
try:
    r = subprocess.run(['dotnet', 'test', tree + '/PriceOfBread.Tests', '-c', 'Release', '--artifacts-path', tree + '_art', '--filter', flt], capture_output=True, text=True)
    lines = (r.stdout + r.stderr).split('\n')
    keep = [l for l in lines if l.startswith('  Failed ') or '失敗!' in l or '成功!' in l or 'error' in l]
    open(out, 'w', encoding='utf-8', newline='\n').write(mu + ' ' + flt + '\n' + '\n'.join(keep[:30]) + '\n')
finally:
    open(p, 'wb').write(s.encode('utf-8'))
