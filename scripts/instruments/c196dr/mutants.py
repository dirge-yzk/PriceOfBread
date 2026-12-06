# (1654) c196dr 突然変異を使い捨ての木に 1 本当てる（バイトで読み書き＝改行と BOM を保つ）。
# 使い方：python -I -X utf8 scripts/instruments/c196dr/mutants.py <木> <μ の名>
# 事前登録 measurements/m1654_20261206_prereg_dr.txt [10] の表と同じ並び。
import sys

T = 'PriceOfBread.SimCore/Territory.cs'
I = 'PriceOfBread.SimCore/Instruments/InstrumentsDiscStale.cs'
W = 'PriceOfBread.SimCore/World.cs'
MUT = {
    'm1': [(T, b' if (to.Coef.DiscoveredFollowsOwner > 0) r.Discovered = to.Discovered;', b'')],   # Adopt の向け直しを外す
    'm2': [(T, b'            Adopt(to, r);\n', b'            Adopt(to, r); r.Discovered = from.Discovered;\n')],   # from の配列へ向ける
    'm3': [(T, b'if (to.Coef.DiscoveredFollowsOwner > 0) r.Discovered', b'if (to.Coef.DiscoveredFollowsOwner > 0 && r.Discovered is not null) r.Discovered')],   # 植民の道だけ外す
    'm4': [(I, b'staleNations.ToString(inv), staleRegions', b'"0", staleRegions')],   # 計器が印を数えない
    'm5': [(T, b'r.Discovered = to.Discovered;', b'r.Discovered = (bool[])to.Discovered.Clone();')],   # 写しで向ける
    'm6': [(W, b'Regions.Remove(capital); Regions.Insert(0, capital);', b'Regions.Remove(capital); Regions.Insert(0, capital); if (Regions.Count < 0) Regions.Add(capital);')],   # 持ち主の口を足す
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
