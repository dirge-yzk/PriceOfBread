# (1917) c269mt の紙の門：基線の生の 1900 年の比に、候補ごとの基本の値段の倍（紙の台本 refprice_paper_mt.py の値）を掛けて、GD2・GD3 を腕の前に当てる。
# 市場の値段が基本の値段の倍だけ動くと置いた静的な見込み〈推〉。GD4（量）は静的には当てられない＝書かない。
# 使い方: python -I -X utf8 gate_paper_mt.py <基線の ins> [種の起点=1] [種の数=10]
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import gate_mt as G

BASE_PM, BASE_DF = 0.958846, 0.812000
# 候補：(加工肉の倍, 干物の倍)。家内工業の行が安ければ、その費用を値段の上限と見る〈推〉。
CAND = {
    '旗 0（何もしない）': (1.0, 1.0),
    '案ロ': (2.227246 / BASE_PM, 2.022000 / BASE_DF),
    'MD1 goods.json の直し忘れ（走る歩留まりが肉 0.6・漁獲 0.7 へ戻る）': (1.708846 / BASE_PM, 1.212000 / BASE_DF),   # 追記 3：干物 0.06＋1.3×0.5＋0.02×0.8＋0.7×0.54＋0.2×0.54＝1.212
    'MD2 農の口を戻す': (2.227246 * 0.6067 / BASE_PM, 2.022000 * 0.7399 / BASE_DF),
    'MD3 肉の歩留まりを戻す': (1.708846 / BASE_PM, 2.022000 / BASE_DF),
    'MD4 工場の口を戻す': ((2.227246 - 0.75) / BASE_PM, (2.022000 - 0.4) / BASE_DF),
    'MD5 缶詰の栄養を 0.5（データの外）': (2.227246 / BASE_PM, 2.022000 / BASE_DF),
}

def main():
    bd = sys.argv[1]
    s0 = int(sys.argv[2]) if len(sys.argv) > 2 else 1
    ns = int(sys.argv[3]) if len(sys.argv) > 3 else 10
    base = {s: G.ratios(G.nationgood(bd, s)) for s in range(s0, s0 + ns)}
    print('候補\t加工肉の倍\t干物の倍\tGD2 種（7/8 以上）\tGD3 種（6/8 以上）\tGD3 の種ごとの帯の内の組')
    for c, (mp, mf) in CAND.items():
        g2 = g3 = 0; per = []
        for s, rb in base.items():
            up = band = 0
            for k, v in rb.items():
                m = mp if k[1] == '加工肉' else mf
                a = v * m
                up += a > v
                band += 1.5 <= a <= 4.0
            g2 += up >= 7; g3 += band >= 6; per.append(str(band))
        print(f'{c}\t{mp:.3f}\t{mf:.3f}\t{g2}/{ns}\t{g3}/{ns}\t{"/".join(per)}')

if __name__ == '__main__':
    main()
