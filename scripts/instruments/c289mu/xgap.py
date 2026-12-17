# (2008) c289mu 紙の台本 3（フルスイートの越境の赤 5 件を受けて）：越境の差 g＝行き先の MoveValue − 送り元の StayValue − 閾値 が正の送り元の州を、
# 旧の機会（区分の表の opportunityIndex＝失業の率を掛けた値）と新の機会（÷employmentShare）で同じ盤面から数える（距離の減衰と受け入れの上限は数えない＝上限の見積もり）。
# 使い方: python -I -X utf8 xgap.py <生のフォルダ> <種の起点> <種の数> <閾値 0.5> [出力]
# 列：期（開幕 4 四半期・〜1800・〜1850・〜1900・〜1950）ごとの 旧と新の〈差が正の送り元の州×四半期〉と〈Σ 差×送り元の人口千人〉
import sys, collections
base, s0, n, thr = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), float(sys.argv[4])
out = open(sys.argv[5], 'w', encoding='utf-8', newline='\n') if len(sys.argv) > 5 else sys.stdout
def era(q, y):
    return 'q0-3' if q < 4 else ('-1800' if y <= 1800 else '-1850' if y <= 1850 else '-1900' if y <= 1900 else '-1950')
ERAS = ('q0-3', '-1800', '-1850', '-1900', '-1950')
print('seed\tera\tsrcOld\tsrcNew\tmassOld\tmassNew\tratioMass', file=out)
T = collections.Counter()
for s in range(s0, s0 + n):
    byq = collections.defaultdict(list)
    with open(f'{base}/region_s{s}.tsv', encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
        for ln in f:
            c = ln.rstrip('\n').split('\t')
            if c[ix['activeFlag']] != '1': continue
            o, e, hold, food, pk = (float(c[ix[k]]) for k in ('opportunityIndex', 'employmentShare', 'holdingFactor', 'foodFillShare', 'populationK'))
            if not (o == o) or e <= 0: continue
            byq[(int(c[ix['quarter']]), int(c[ix['year']]))].append((c[ix['nationIndex']], o, o / e, hold, food, pk))
    C = collections.Counter()
    for (q, y), rows in byq.items():
        ek = era(q, y)
        for k, oi in (('Old', 1), ('New', 2)):
            # 行き先の値の上位 2 つ（国が違う）
            best = {}
            for r in rows:
                mv = r[oi] * r[4]
                if r[0] not in best or mv > best[r[0]]: best[r[0]] = mv
            top = sorted(best.items(), key=lambda t: -t[1])[:2]
            for r in rows:
                dv = top[0][1] if top[0][0] != r[0] else (top[1][1] if len(top) > 1 else 0.0)
                g = dv - r[oi] * r[3] * r[4] - thr
                if g > 0: C[(ek, 'src' + k)] += 1; C[(ek, 'mass' + k)] += g * r[5]
    for ek in ERAS:
        mo, mn = C[(ek, 'massOld')], C[(ek, 'massNew')]
        print(f"{s}\t{ek}\t{C[(ek, 'srcOld')]}\t{C[(ek, 'srcNew')]}\t{mo:.1f}\t{mn:.1f}\t{(mn / mo if mo else float('nan')):.3f}", file=out)
    T.update(C)
for ek in ERAS:
    mo, mn = T[(ek, 'massOld')], T[(ek, 'massNew')]
    print(f"ALL\t{ek}\t{T[(ek, 'srcOld')]}\t{T[(ek, 'srcNew')]}\t{mo:.1f}\t{mn:.1f}\t{(mn / mo if mo else float('nan')):.3f}", file=out)
