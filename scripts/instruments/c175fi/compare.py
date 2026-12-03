# (1558) c175fi 観測の読み手：同じ種の 2 つの生（基線と腕）で、国×30 年区切りの粗出生（ΣbirthsK÷ΣpopMeanK）を比べる。
# 使い方：python compare.py <基線の生> <腕の生> <種の起点> <種の終わり> [名乗り]
#   生＝計器つきの腕の出力（pop_s*.tsv・factory_s*.tsv・reform_s*.tsv・femp_s*.tsv）。合流は基線 keep_1556/base_ins と M の生に掛ける。
# 読み：
#   帯＝基線の factory_s の industrializationMean（同じ種・国・四半期）で分ける（腕の工業化度で分けない＝帯が腕で動かない）。
#   比＝腕の（ΣbirthsK÷ΣpopMeanK）÷基線の同じ量（国×四半期を両方にある行だけで足す）。死（通常・飢饉・他・戦死の和）と popMeanK の比も並べる。
#   隣の〈紙〉＝paper.py の予言（基線の生の birthsK×新÷旧）を同じ帯で足した比＝比べ先（門ではない・landRoom 0 で上振れ側）。
#   英国と独の諸邦の 1841〜1850 年の粗出生（‰・年率）を記録に出す（史実の分母は事前登録の追記）。
# 門ではない（採否は止める線と T1・T2）。〈配線の確認〉＝工業化度の高い帯で比が 1 より上か・0 付近の帯で 1 に近いかを読む。
import sys, os, collections, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import paper

BANDS = [(-1e9, 0.25, '<0.25'), (0.25, 1.0, '0.25-1'), (1.0, 2.0, '1-2'), (2.0, 1e9, '>=2')]
BAD = [0]   # 非有限の値で外した国×四半期（基線と腕の和）・工業化度が非有限の行も
DE = ('プロイセン', 'バイエルン', 'ザクセン', 'ヴュルテンベルク', 'ハノーファー', 'ライン諸邦')

def band_of(x):
    for lo, hi, nm in BANDS:
        if lo <= x < hi:
            return nm
    return '?'

def popn(d, s):
    out = {}
    for h, t in paper.rows(os.path.join(d, 'pop_s%d.tsv' % s)):
        if t[h['scope']] != 'N':
            continue
        k = (int(t[h['quarter']]), t[h['nation']])
        dth = sum(float(t[h[c]]) for c in ('deathsNormalK', 'deathsFamineK', 'deathsOtherK', 'warDeadK'))
        v = (int(t[h['year']]), float(t[h['birthsK']]), float(t[h['popMeanK']]), dth)
        if not all(math.isfinite(x) for x in v[1:]):
            BAD[0] += 1
            continue
        out[k] = v
    return out

def indmap(d, s):
    m = {}
    for h, t in paper.rows(os.path.join(d, 'factory_s%d.tsv' % s)):
        x = float(t[h['industrializationMean']])
        if not math.isfinite(x):
            BAD[0] += 1
            continue
        m[(int(t[h['quarter']]), t[h['nation']])] = x
    return m

def main():
    bd, ad, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
    name = sys.argv[5] if len(sys.argv) > 5 else ad
    print('== c175fi 観測の読み手：%s・基線 %s・腕 %s・種 %d〜%d ==' % (name, bd, ad, s0, s1))
    acc = collections.defaultdict(lambda: [0.0] * 6)   # (区切り, 帯) → 基線の出生・人口・死、腕の出生・人口・死
    pap = collections.defaultdict(lambda: [0.0, 0.0])  # (区切り, 帯) → 紙：基線の出生、出生×新÷旧
    rec = collections.defaultdict(lambda: [0.0] * 4)   # (国の組, 側) 1841〜1850 の 出生・人口
    nb = na = nboth = 0
    for s in range(s0, s1 + 1):
        ind = indmap(bd, s)
        pb, pa = popn(bd, s), popn(ad, s)
        nb += len(pb); na += len(pa)
        for k, (y, bb, mb, db) in pb.items():
            if k not in pa or k not in ind:
                continue
            nboth += 1
            ya, ba, ma, da = pa[k]
            per = 1783 + 30 * ((y - 1783) // 30)
            c = acc[(per, band_of(ind[k]))]
            c[0] += bb; c[1] += mb; c[2] += db; c[3] += ba; c[4] += ma; c[5] += da
            if 1841 <= y <= 1850:
                grp = 'イギリス' if k[1] == 'イギリス' else ('独の諸邦' if k[1] in DE else None)
                if grp:
                    r = rec[grp]; r[0] += bb; r[1] += mb; r[2] += ba; r[3] += ma
        for q, y, n, x, fl, old, new, b, popk in paper.seed(bd, s):
            per = 1783 + 30 * ((y - 1783) // 30)
            p = pap[(per, band_of(x))]
            p[0] += b; p[1] += b * new / old
    print('国×四半期：基線 %d・腕 %d・両方（帯あり）%d・非有限で外した %d' % (nb, na, nboth, BAD[0]))
    print('区切り 帯（基線の工業化度）  基線の粗出生‰ 腕の粗出生‰ 出生の比 ・紙の比 ・死の比 ・人口の比 ・基線の出生K')
    for key in sorted(acc, key=lambda k: (k[0], [b[2] for b in BANDS].index(k[1]) if k[1] in [b[2] for b in BANDS] else 9)):
        c = acc[key]
        if c[1] <= 0 or c[4] <= 0 or c[0] <= 0:
            continue
        cb, ca = 4000 * c[0] / c[1], 4000 * c[3] / c[4]
        p = pap.get(key, [0, 0])
        pr = p[1] / p[0] if p[0] > 0 else float('nan')
        dr = (c[5] / c[4]) / (c[2] / c[1]) if c[2] > 0 else float('nan')
        print('  %d〜 %-7s %8.2f %8.2f  ×%.4f ・×%.4f ・×%.4f ・×%.4f ・%.0f' % (key[0], key[1], cb, ca, ca / cb, pr, dr, c[4] / c[1], c[0]))
    print('記録：1841〜1850 年の粗出生（‰・年率・popMeanK で割る）')
    for g in ('イギリス', '独の諸邦'):
        r = rec.get(g)
        if r and r[1] > 0 and r[3] > 0:
            print('  %s 基線 %.1f‰ ・腕 %.1f‰' % (g, 4000 * r[0] / r[1], 4000 * r[2] / r[3]))

if __name__ == '__main__':
    main()
