# (1681) c202uw 突然変異：使い捨ての木（git worktree）の Formations.cs・World.cs をバイトで置き換える。事前登録 measurements/m1681_20261207_prereg_uw.txt [9]。
# 呼び方：python -I -X utf8 mutants.py <木> <μ>
import sys

F = 'PriceOfBread.SimCore/Formations.cs'
W = 'PriceOfBread.SimCore/World.cs'
GATE = b'if (c.UnificationWarOutlook > 0 && !(win > 0.5 && worth == 1)) b = UnificationBlock.Hopeless;'
BYP = b'using (new Diplomacy.ProjectionBypass(d)) { win = '
CASE = b' Formations.UnificationBlock.Hopeless => "\xe5\x8b\x9d\xe3\x81\xa1\xe7\x9b\xae\xe3\x81\xaa\xe3\x81\x97",'   # 〈勝ち目なし〉
MUT = {
    # μ0 何もしない実装（勝ち目の判定の行を外す＝旗 0 と同じ門）
    'm0': [(F, GATE, b'')],
    # μ1 WinShare の比べを外す（WorthFighting だけ）
    'm1': [(F, GATE, GATE.replace(b'!(win > 0.5 && worth == 1)', b'!(worth == 1)'))],
    # μ2 WorthFighting を外す（WinShare だけ）
    'm2': [(F, GATE, GATE.replace(b'!(win > 0.5 && worth == 1)', b'!(win > 0.5)'))],
    # μ3 World.cs の理由の case を外す（既定の _ => "" へ落ちる）
    'm3': [(W, CASE, b'')],
    # μ4 プレイヤーの道だけ判定を飛ばす
    'm4': [(F, GATE, GATE.replace(b'c.UnificationWarOutlook > 0 &&', b'c.UnificationWarOutlook > 0 && !p.IsPlayer &&'))],
    # μ5 Projection の歩の表を通す（ProjectionBypass を外す）
    'm5': [(F, BYP, b'{ win = ')],
}


def main():
    tree, mu = sys.argv[1], sys.argv[2]
    for rel, old, new in MUT[mu]:
        p = tree + '/' + rel
        b = open(p, 'rb').read()
        n = b.count(old)
        if n != 1:
            print('置き換えの元が %d 箇所：%s %r' % (n, rel, old[:60]))
            sys.exit(2)
        open(p, 'wb').write(b.replace(old, new))
    print('%s を当てた' % mu)


if __name__ == '__main__':
    main()
