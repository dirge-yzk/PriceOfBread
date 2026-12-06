# (1667) c199ce 突然変異を使い捨ての木に 1 本当てる（バイトで読み書き＝改行と BOM を保つ）。
# 使い方：python -I -X utf8 scripts/instruments/c199ce/mutants.py <木> <μ の名>
# 事前登録 measurements/m1667_20261206_prereg_ce.txt [6] の表と同じ並び。
import sys

D = 'PriceOfBread.SimCore/Diplomacy.cs'
TERM = b'(c.CollapseEndsWar > 0 && (aCollapse || bCollapse))'
MUT = {
    'none': [],   # 当てない（元の木で全て緑の対照）
    # μ0 旗を読まない（足した項を false＝何もしない実装）
    'm0': [(D, TERM, b'(false)')],
    # μ1 条件を aCollapse だけにする
    'm1': [(D, TERM, b'(c.CollapseEndsWar > 0 && aCollapse)')],
    # μ2 上書きの前の戦勝点で講和する（新しく終わる戦争だけ・|| の短絡で前の項が偽の時だけ書き戻す）
    'm2': [(D, TERM, b'(c.CollapseEndsWar > 0 && (aCollapse || bCollapse) && ((war.Score = wxScoreBefore) == war.Score))')],
    # μ3 noContactBlank の cpLoser=null を外す
    'm3': [(D, b'if (noContactBlank) cpLoser = null;', b'if (false) cpLoser = null;')],
    # μ4 歩の同点の決め手を逆にする（前走査はそのまま＝負け手が食い違う）
    'm4': [(D, b'? (war.A.WarExhaustion != war.B.WarExhaustion ? war.A.WarExhaustion > war.B.WarExhaustion : aPush < bPush)',
            b'? (war.A.WarExhaustion != war.B.WarExhaustion ? war.A.WarExhaustion > war.B.WarExhaustion : aPush > bPush)')],
}


def main():
    tree, name = sys.argv[1], sys.argv[2]
    for rel, old, new in MUT[name]:
        p = tree + '/' + rel
        with open(p, 'rb') as f:
            b = f.read()
        n = b.count(old)
        if n != 1:
            print(f'{name}: {rel} の当て所が {n} 個', file=sys.stderr)
            sys.exit(1)
        with open(p, 'wb') as f:
            f.write(b.replace(old, new))
    print(f'{name}: applied {len(MUT[name])}')


if __name__ == '__main__':
    main()
