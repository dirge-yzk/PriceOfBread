# (1676) c201cd 突然変異：使い捨ての木（git worktree）の Military.cs をバイトで置き換える。事前登録 measurements/m1676_20261207_prereg_cd.txt [10]。
# 呼び方：python -I -X utf8 mutants.py <木> <μ>（μ0 は旧の Military.cs を git show で戻す＝run_mut.sh が行う）
import sys

M = 'PriceOfBread.SimCore/Military.cs'
HEAD = b'double conscriptFrac = c.ConscriptionFraction.Value;'
SEAT = b'desired = WarSeat(desired, conscriptFrac * manpower, natManpower > 1e-9 ? econNat * (manpower / natManpower) : 0, c);'
MOVE = b'atWar && lawConscripts ? conscriptFrac : double.NaN'
LAW = b'(w.ConscriptionLaw == ConscriptionLaw.Universal ? c.UniversalConscriptionFactor : 1.0)'
MUT = {
    # μ1 法の倍率 2.5 を戻す（徴募の目標と MoveToVacantSeats の席の両方）
    'm1': [(SEAT, SEAT.replace(b'conscriptFrac * manpower', b'conscriptFrac * ' + LAW + b' * manpower')),
           (MOVE, MOVE.replace(b'? conscriptFrac :', b'? conscriptFrac * ' + LAW + b' :'))],
    # μ2 FrontStep の項を戻す（深さ＝Clamp(FrontStep×(戦線−1))・床から割合へ）
    'm2': [(HEAD, HEAD + b' if (atWar && w.Diplomacy is { } dipM && w.SelfPower is { } selfM) { int frontsM = 0; foreach (var warM in dipM.Wars) if (warM.A == selfM || warM.B == selfM) frontsM++;'
                  b' conscriptFrac = c.ConscriptionFloorFraction.Value + (c.ConscriptionFraction.Value - c.ConscriptionFloorFraction.Value) * Math.Min(1.0, Math.Max(0, frontsM - 1) * c.ConscriptionFrontStep); }')],
    # μ3 WarSeat の min(器) を外す（徴募の目標＝max(席, 割合×母数)）
    'm3': [(SEAT, b'desired = Math.Max(desired, conscriptFrac * manpower);')],
    # μ4 厭戦の項を戻す（旗 WarExitFromCapacity 0 の時だけ厭戦を読む・深さ＝重み×厭戦）
    'm4': [(HEAD, HEAD + b' if (atWar && w.SelfPower is { } selfM && !(c.WarExitFromCapacity > 0))'
                  b' conscriptFrac = c.ConscriptionFloorFraction.Value + (c.ConscriptionFraction.Value - c.ConscriptionFloorFraction.Value) * PoliticalQuantities.Clamp01(c.ConscriptionExhaustionWeight * selfM.WarExhaustion);')],
}


def main():
    tree, mu = sys.argv[1], sys.argv[2]
    p = tree + '/' + M
    b = open(p, 'rb').read()
    for old, new in MUT[mu]:
        n = b.count(old)
        if n != 1:
            print('置き換えの元が %d 箇所：%s' % (n, old[:60]))
            sys.exit(2)
        b = b.replace(old, new)
    open(p, 'wb').write(b)
    print('%s を当てた' % mu)


if __name__ == '__main__':
    main()
