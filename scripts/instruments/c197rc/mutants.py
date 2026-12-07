# (1690) c204fj 注：旗 ConscriptTargetByEnvelope は (1690) で焼き込んだ（定義と旗 0 の道は消えた）＝この台本は過去の記録で、今の木では当てる字が無い。字は変えていない。
# (1658) c197rc 突然変異を使い捨ての木に 1 本当てる（バイトで読み書き＝改行と BOM を保つ）。
# 使い方：python -I -X utf8 scripts/instruments/c197rc/mutants.py <木> <μ の名>
# 事前登録 measurements/m1658_20261206_prereg_rc.txt [10] の表と同じ並び。
import sys

M = 'PriceOfBread.SimCore/Military.cs'
I = 'PriceOfBread.SimCore/Instruments/InstrumentsConscriptTgt.cs'
MUT = {
    'none': [],   # 当てない（元の木で全て緑の対照）
    # μ0 旗を読まない（WarSeat が常に今の式＝何もしない実装）
    'm0': [(M, b'        if (!(c.ConscriptTargetByEnvelope > 0)) return Math.Max(seat, warMan);\n', b'        return Math.Max(seat, warMan);\n')],
    # μ1 :159 だけを今の式に戻す
    'm1': [(M, b'desired = WarSeat(desired, conscriptFrac * lawFrac * manpower, natManpower > 1e-9 ? econNat * (manpower / natManpower) : 0, c);',
            b'desired = Math.Max(desired, conscriptFrac * lawFrac * manpower);')],
    # μ2 :192 だけを今の式に戻す（2 か所の食い違い）
    'm2': [(M, b'seat = WarSeat(seat, warFrac * manpower, econNat * (manpower / natManpower), c);', b'seat = Math.Max(seat, warFrac * manpower);')],
    # μ3 器から戦時の借入の段を外す（EstablishmentOf の econLimit だけ）
    'm3': [(M, b'econLimit = perSoldier > 1e-9 ? EnvelopeOf(w, c) / perSoldier : 0;',
            b'econLimit = perSoldier > 1e-9 ? Math.Max(0, w.MilitarySpending.Value * c.MilitaryEnvelopeShare.Value * Math.Max(0, w.SpendableRevenue())) / perSoldier : 0;')],
    # μ4 国民皆兵の倍率を落とす（旗 1 の割合の項に lawFrac を掛けない・:159）
    'm4': [(M, b'desired = WarSeat(desired, conscriptFrac * lawFrac * manpower,', b'desired = WarSeat(desired, (c.ConscriptTargetByEnvelope > 0 ? conscriptFrac : conscriptFrac * lawFrac) * manpower,')],
    # μ5 計器の 1 人の費用から装備の項を落とす
    'm5': [(I, b'double perSoldier = wage * c.SoldierPayMult + equip * w.CostPriceLevel;', b'double perSoldier = wage * c.SoldierPayMult;')],
}


def main():
    tree, name = sys.argv[1], sys.argv[2]
    for rel, old, new in MUT[name]:
        p = tree + '/' + rel
        with open(p, 'rb') as f:
            b = f.read()
        n = b.count(old)
        if n != 1:
            print(f'{name}: {rel} の旧の字が {n} 箇所（1 でない）')
            sys.exit(3)
        with open(p, 'wb') as f:
            f.write(b.replace(old, new))
        print(f'{name}: {rel} を置き換えた')


if __name__ == '__main__':
    main()
