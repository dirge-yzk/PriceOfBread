# (1558) c175fi 紙の台本：出生の工業化の項（FertilityIncomeSlope×avgInd）を消した時の出生率の上がりと粗出生の上がり。
# 使い方：python paper.py <生のフォルダ> <種の起点> <種の終わり> [名乗り]
#   生のフォルダ＝計器つきの腕の出力（factory_s*.tsv・pop_s*.tsv・reform_s*.tsv・femp_s*.tsv）。合流は M と S11 の生にそのまま掛けられる。
# 読み：国×四半期で、旧の出生率 old＝clamp(1 − 0.55×max(0, 女性識字 − 0.1) − 0.15×工業化度, 0.5, 1)、
#       新の出生率 new＝clamp(1 − 0.55×max(0, 女性識字 − 0.1), 0.5, 1)。粗出生の上がり＝birthsK×(new÷old − 1)。
# 名乗る欠け：
#   工業化度は factory_s の industrializationMean（州の TotalIndustrialization の人口加重＝World.MeanIndustrialization）。
#     エンジンの avgInd は同じ加重だが、月の人口の段の中で集計する（計器は四半期の書き出しの時点）＝時点と足し算の順のずれがある。
#   女性識字は reform_s の literacyShare（兵士を除く）×MotherLiteracyRatio（0.6＋0.4×femp_s の retention）。
#     エンジンの litSum は兵士を含む。女子教育法の割増（WomenEduLitBonus）と空き土地の出生の上げ（landRoom）は生に列が無い＝0 と置く
#     （どちらも旧の出生率を床から遠ざける側／上限を上げる側で、上がりの絶対量 0.15×工業化度は床に当たらない限り変わらない）。
# エンジンの式を呼ばない（係数は事前登録の値をここに書いた＝エンジンの局所変数を受け取らない）。
import sys, os, collections

BASE, LIT_SLOPE, LIT_ONSET, IND_SLOPE, FLOOR, FEM_FLOOR = 1.0, 0.55, 0.1, 0.15, 0.5, 0.6

def rows(p):
    with open(p, 'rb') as f:
        hdr = None
        for line in f:
            t = line.decode('utf-8').rstrip('\r\n').split('\t')
            if hdr is None:
                hdr = {k: i for i, k in enumerate(t)}
                continue
            yield hdr, t

def clamp(x):
    return min(BASE, max(FLOOR, x))

def seed(d, s):
    ind, lit, ret = {}, {}, {}
    for h, t in rows(os.path.join(d, 'factory_s%d.tsv' % s)):
        ind[(int(t[h['quarter']]), t[h['nation']])] = float(t[h['industrializationMean']])
    for h, t in rows(os.path.join(d, 'reform_s%d.tsv' % s)):
        lit[(int(t[h['quarter']]), t[h['nation']])] = float(t[h['literacyShare']])
    for h, t in rows(os.path.join(d, 'femp_s%d.tsv' % s)):
        ret[(int(t[h['quarter']]), t[h['nation']])] = float(t[h['retention']])   # 同じ四半期に複数行なら最後
    out = []
    for h, t in rows(os.path.join(d, 'pop_s%d.tsv' % s)):
        if t[h['scope']] != 'N':
            continue
        k = (int(t[h['quarter']]), t[h['nation']])
        if k not in ind or k not in lit:
            continue
        fl = lit[k] * (FEM_FLOOR + (1 - FEM_FLOOR) * ret.get(k, 0.0))
        litterm = LIT_SLOPE * max(0.0, fl - LIT_ONSET)
        old = clamp(BASE - litterm - IND_SLOPE * ind[k])
        new = clamp(BASE - litterm)
        out.append((k[0], int(t[h['year']]), k[1], ind[k], fl, old, new, float(t[h['birthsK']]), float(t[h['popK']])))
    return out

def main():
    d, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    name = sys.argv[4] if len(sys.argv) > 4 else d
    print('== 紙の台本 c175fi：%s 種 %d〜%d ==' % (name, s0, s1))
    indw = collections.defaultdict(lambda: [0.0, 0.0])     # 30 年区切り → [出生で重みを付けた工業化度の和, 出生の和]
    per = collections.defaultdict(lambda: [0.0, 0.0])      # 30 年区切り → [旧の出生 K, 新の出生 K の見込み]
    nat = collections.defaultdict(lambda: [0.0, 0.0])      # (国, 区切り) → 同じ
    nq = nfloor_old = nfloor_new = nfloor_both = nzero = nneg = 0
    maxratio = (0, None)
    for s in range(s0, s1 + 1):
        for q, y, n, ind, fl, old, new, b, popk in seed(d, s):
            nq += 1
            if old <= FLOOR: nfloor_old += 1
            if new <= FLOOR: nfloor_new += 1
            if old <= FLOOR and new <= FLOOR: nfloor_both += 1
            if ind <= 0: nzero += 1
            if ind < 0: nneg += 1
            r = new / old
            if r > maxratio[0]: maxratio = (r, (s, y, n, ind, old, new))
            band = 1783 + 30 * ((y - 1783) // 30)
            per[band][0] += b; per[band][1] += b * r
            indw[band][0] += b * ind; indw[band][1] += b
            nat[(n, band)][0] += b; nat[(n, band)][1] += b * r
    print('国×四半期 %d 行・工業化度 0 以下 %d（負 %d）・旧が床 0.5 %d・新が床 %d・両方床（上がり 0）%d' % (nq, nzero, nneg, nfloor_old, nfloor_new, nfloor_both))
    print('新÷旧の最大 %.4f（種・年・国・工業化度・旧・新）%s' % maxratio)
    print('30 年区切り：世界の粗出生（全種の和・千人）旧 → 新の見込み・比')
    for band in sorted(per):
        o, nw = per[band]
        print('  %d〜 旧 %.0f → 新 %.0f ・ ×%.4f ・ 出生の重みの工業化度 %.3f' % (band, o, nw, nw / o if o > 0 else 1.0, indw[band][0] / indw[band][1]))
    print('国×区切りで比の大きい順（上位 15・粗出生が全種で 100 千人以上の行）：')
    top = sorted(((v[1] / v[0], k, v[0]) for k, v in nat.items() if v[0] >= 100), reverse=True)[:15]
    for r, (n, band), o in top:
        print('  %s %d〜 ×%.4f（旧の出生 %.0f 千人）' % (n, band, r, o))

if __name__ == '__main__':
    main()
