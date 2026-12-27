# (2347) 紙の台本 2（反証役の点検の中と低の数）：基線の戦時の行へ採った形を当て、〈納入÷平時の必要〉と〈必要までの納入÷平時の必要〉を 2 つの端で出す
# 使い方：python -I -X utf8 fill_mh.py <(2347) より前の生> <種の始> <種の終>   ★ rifleAffordShare を基本段の 1 つの割りとして読む＝(2347) より前の生だけに使う
# 端 1＝配り率を基線のまま・端 2＝国だけが買い手（配り率<0.999 の財の納入＝min(新しい注文, 基線の納入)）。跳ね返り（産出・値段）は入らない
import csv, sys
B, a, z = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
f = lambda s: float(s) if s not in ('nan', '') else float('nan')
REF = dict(rifle=1.9834, ammo=1.486, artillery=4.077345, horse=0.894); N = list(REF); DUR = {'rifle', 'artillery'}
S = {g: [0.0] * 7 for g in N}
for s in range(a, z + 1):
    W = {(r['quarter'], r['nation']): f(r['warMultRatio']) for r in csv.DictReader(open(f'{B}/equipden_s{s}.tsv', encoding='utf-8'), delimiter='\t')}
    for r in csv.DictReader(open(f'{B}/armsfill_s{s}.tsv', encoding='utf-8'), delimiter='\t'):
        w = W.get((r['quarter'], r['nation']))
        if not w: continue
        need = {n: f(r[n + 'WantQty']) / w for n in N}; P = {n: f(r[n + 'CapitalPriceOverRefLevelRatio']) * REF[n] for n in N}
        NC = sum(need[n] * P[n] for n in N); X = sum((w - 1) * need[n] * P[n] for n in DUR); af = f(r['rifleAffordShare'])
        if not NC > 0: continue
        Bu = w * NC * af if af < 1 else float('inf')
        f1 = min(1, Bu / NC); f2 = min(1, max(0, Bu - NC) / X) if X > 0 else 0
        for g in N:
            q0, ga, ra = f(r[g + 'GotQty']), f(r[g + 'PriceGateShare']), f(r[g + 'RationShare'])
            o = (need[g] * f1 + ((w - 1) * need[g] * f2 if g in DUR else 0)) * ga; lo = o * ra; hi = o if ra >= .999 else min(o, q0)
            for i, x in enumerate((need[g], q0, min(q0, need[g]), lo, min(lo, need[g]), hi, min(hi, need[g]))): S[g][i] += x
print('財\t納入÷必要 旧\t採る形 端1\t端2\t必要までの納入÷必要 旧\t採る形 端1\t端2\t消える量のうち必要の内だった分 端1\t端2')
for g, v in S.items():
    n = v[0]; lost = [(v[2] - v[i + 1]) / (v[1] - v[i]) if g not in DUR else float('nan') for i in (3, 5)]
    print(g, *['%.3f' % (x / n) for x in (v[1], v[3], v[5], v[2], v[4], v[6])], *['%.3f' % x for x in lost], sep='\t')
