# (1783) c233dh 突然変異（使い捨ての木で SimCore を書き換える・バイトで読み書き）。
# 使い方：python -I -X utf8 mut_dh.py <木> <μ の名＝mu1..mu6>
import sys
tree, mu = sys.argv[1], sys.argv[2]
D = 'PriceOfBread.SimCore/Discovery.cs'; M_ = 'PriceOfBread.SimCore/MultiNationSim.cs'
HALF = "        double ownHalf = view?.NationCount is int nc && nc > 0 ? 1.0 / nc : 0.0;"
M = {
    'mu1': [(D, HALF, "        double ownHalf = 0.005;")],                       # h を 0.005 に戻す
    'mu2': [(D, HALF, "        double ownHalf = 1.0 / 61;")],                    # 国の数の代わりに定数
    'mu3': [(D, "        return PoliticalQuantities.Clamp01(sh / (sh + am));", "        return PoliticalQuantities.Clamp01(am / (am + sh));")],   # s と h を入れ替える
    'mu4': [(D, "                if (engineerOut is not null) labN += LaborUse(p);", "                labN += LaborUse(p);"),
            (D, "OwnWorldShare(row, aRow, aWorldRow, ownHalf)", "OwnWorldShare(row, aRow, labN, ownHalf)")],   # Σa の代わりに自国の全ての労働
    'mu5': [(D, HALF, "        double ownHalf = 0.0;")],                         # 見え方の国の数を読まない
    'mu6': [(M_, "know, engWorld, Nations.Count)", "know, engWorld)")],         # MultiNationSim が国の数を渡さない
}
for f, old, new in M[mu]:
    p = f'{tree}/{f}'
    s = open(p, 'rb').read().decode('utf-8')
    n = s.count(old)
    if n != 1: sys.exit(f'{mu}: 置き換える文が {n} 件（1 件のはず）: {old[:50]}')
    open(p, 'wb').write(s.replace(old, new).encode('utf-8'))
print(f'{mu}: 書き換えた')
