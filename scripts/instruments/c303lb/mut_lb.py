# (2061) c303lb 突然変異の台本（使い捨ての木で 1 本ずつ当てて戻す）。
# 使い方：python -I -X utf8 mut_lb.py apply <木> <名>  ／  python -I -X utf8 mut_lb.py list
# 名ごとに（ファイル, 元の文, 変えた文）を 1 つ以上。元の文が木の中にちょうど 1 回あることを確かめてから書き換える（バイトで読み書き）。
import sys, os
E = 'PriceOfBread.SimCore/EconomyStep.cs'
U = 'PriceOfBread.SimCore/UnionBargaining.cs'
MUT = {
    'MB2': [(E, 'double act = s.Output * f;', 'double act = s.Output;')],   # 作る量を計画に戻す
    'MB1a': [(E, 'if (lag) lagN++;', 'if (lag) lagN++; f = s.LastInputFill;')],   # 充足を前の月の充足に戻す
    'MB3': [(E, 'if (got - use > 0)\n', 'if (false && got - use > 0)\n')],   # 戻しを 0 にする
    'MD': [(E, 'double den = tot - Math.Min(mach, tot - cycOrd);', 'double den = tot;')],   # 分母を全ての注文に戻す
    'MU': [(U, 'double share = madeSum[gi] > Eps ? madeOut[pi] / madeSum[gi]', 'double share = madeSum[gi] > Eps ? s.Output / madeSum[gi]')],   # 組合の比を計画の比に戻す
    'MC': [(E, 'bool r1 = sc.R1On && j == L && sc.CycProd[pi];', 'bool r1 = false;')],   # 輪の切りを前の月の配り率に戻す
    'MR': [(E, 'bool resOn = !needless && !p2 && ReserveFor(', 'bool resOn = false && ReserveFor(')],   # 取り置きを外す
    'MW': [(E, ' * (1.0 - RegionWearRate(region, goodId, coef));', ';')],   # 望む在庫の傷みを外す
    'ML': [(E, 'm.LastProduced = scratch.Made[gi];', 'm.LastProduced = produced[gi];')],   # LastProduced を計画の和に戻す
    'MK': [(E, 'double domesticValue = scratch.Made[gi] * clearPrice[gi];', 'double domesticValue = produced[gi] * clearPrice[gi];')],   # 商人の国内の値を計画の値に戻す
    'MS': [(E, 'double share = scratch.ActSum[gi] > Eps ? scratch.ActOut[pi] / scratch.ActSum[gi]', 'double share = produced[gi] > Eps ? s.Output / produced[gi]')],   # 売上の分けを計画の比に戻す
    'MA': [(E, 'double available = p2 ? m.Stock : m.Stock + scratch.Made[gi];', 'double available = p2 ? m.Stock : m.Stock + produced[gi];')],   # 在庫＋計画の和で売る形に戻す
}
if sys.argv[1] == 'list':
    print(' '.join(MUT)); sys.exit(0)
tree, name = sys.argv[2], sys.argv[3]
for f, a, b in MUT[name]:
    p = os.path.join(tree, f)
    s = open(p, 'rb').read()
    ab, bb = a.encode('utf-8'), b.encode('utf-8')
    n = s.count(ab)
    if n != 1: sys.exit('元の文が %d 回: %s %s' % (n, name, a))
    open(p, 'wb').write(s.replace(ab, bb))
print('applied', name)
