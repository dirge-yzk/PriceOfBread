# (1662) c198rm 突然変異を使い捨ての木に 1 本当てる（バイトで読み書き＝改行と BOM を保つ）。
# 使い方：python -I -X utf8 scripts/instruments/c198rm/mutants.py <木> <μ の名>
# 事前登録 measurements/m1662_20261206_prereg_rm.txt [7] の表と同じ並び。
import sys

M = 'PriceOfBread.SimCore/Meritocracy.cs'
OLD = b'(fallReform ? totalAsset / total : avgPerCap)'
MUT = {
    'none': [],   # 当てない（元の木で全て緑の対照）
    # μ0 旗を読まない（fallAvg は常に今の式＝何もしない実装）
    'm0': [(M, b'bool commonerMean = c.FallAnchorCommonerMean > 0;', b'bool commonerMean = false;')],
    # μ1 昇格（:178・:188）だけ今の平均に戻す
    'm1': [(M, b'if (AssetPerCap(t) > c.CapitalRiseThreshold * FallAnchor(t, fallAvg, c))\n                        Move(t, capitalist,',
            b'if (AssetPerCap(t) > c.CapitalRiseThreshold * FallAnchor(t, ' + OLD + b', c))\n                        Move(t, capitalist,'),
           (M, b'if (AssetPerCap(t) > c.CapitalRiseThreshold * FallAnchor(t, fallAvg, c))\n                        {',
            b'if (AssetPerCap(t) > c.CapitalRiseThreshold * FallAnchor(t, ' + OLD + b', c))\n                        {')],
    # μ2 転落（:216・:243・:257・:274）だけ今の平均に戻す
    'm2': [(M, b'double anchor = FallAnchor(p, fallAvg, c);', b'double anchor = FallAnchor(p, ' + OLD + b', c);'),
           (M, b'double thr5 = c.MiddleFallThreshold * FallAnchor(t, fallAvg, c);', b'double thr5 = c.MiddleFallThreshold * FallAnchor(t, ' + OLD + b', c);'),
           (M, b'double thrM = c.MiddleFallThreshold * FallAnchor(mt, fallAvg, c);', b'double thrM = c.MiddleFallThreshold * FallAnchor(mt, ' + OLD + b', c);'),
           (M, b'double anc6 = FallAnchor(artisan, fallAvg, c);', b'double anc6 = FallAnchor(artisan, ' + OLD + b', c);')],
    # μ3 Closed でなく資本家を外して平均を取る（貴族は残る）
    'm3': [(M, b'if (commonerMean && !p.Closed) {', b'if (commonerMean && !(r.InvestorPopIndex >= 0 && ReferenceEquals(p, r.Pops[r.InvestorPopIndex]))) {')],
    # μ4 平民 0 の州の退避を外す（0÷0＝NaN）
    'm4': [(M, b'double fallAvg = commonerMean && openPop > Eps ? openAsset / openPop :', b'double fallAvg = commonerMean ? openAsset / openPop :')],
    # μ5 旗 1 で fallAvg＝0（腕の前の反証役の中 (a)）
    'm5': [(M, b'double fallAvg = commonerMean && openPop > Eps ? openAsset / openPop :', b'double fallAvg = commonerMean && openPop > Eps ? 0.0 :')],
    # μ6 分母を全体の頭数へ（openAsset÷total＝反証役の中 (b)）
    'm6': [(M, b'double fallAvg = commonerMean && openPop > Eps ? openAsset / openPop :', b'double fallAvg = commonerMean && openPop > Eps ? openAsset / total :')],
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
