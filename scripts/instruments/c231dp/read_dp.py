# (1778) c231dp：鉱物の埋蔵の年数の線の読み手（記録だけ・採否の門ではない）。
# 使い方：python -I -X utf8 read_dp.py <基線の生> [<腕の生>] [種の起点 1] [種の数 10]
#   M＝種 1〜10（INSRAW）・S11＝種 11〜20（a11・minecap_s は無いので品位の行は nan）。
# 出すもの（国×年 1790・1850・1913・種の中央値。腕を渡せば 腕÷基線 も）：
#   gC/gI＝石炭・鉄鉱石の品位（minecap_s の gradeOutW を outputSum で重み）・b0C/b0I＝depBin0（同じ重み）
#   capC＝石炭の能力×充足（pcost_s の capFillSum）・pC＝石炭の値÷参照（priceDemW÷refTimesPlDemW）
#   wc＝賃金÷石炭（労働力と石炭の 値÷参照 の比・需要の重み＝この読みの chk.py の数え方）
#   stL＝労働力の蒸気機関のレシピの産出（recipeout_s の outputSum）
#   世界：金銀の産出 prodAu・prodAg（mintreg_s の年の平均の和）・qtyAu＋qtyAg
#   gradeAuAg＝世界の金・銀の品位（minecap_s の 金・銀 の行の gradeOutW を outputSum で重み・M だけ・S11 は minecap_s が無いので nan）（§11 で直した）
#   gradeMint＝mintreg_s の grade の列の産出の重み（記録だけ：基線は州 1 本の品位・腕は金と銀の席の産出の重み＝同じ物ではない）
import csv, os, sys, statistics as st
args = sys.argv[1:]
B = args[0]; A = args[1] if len(args) > 1 and not args[1].isdigit() else None
rest = [x for x in args[1:] if x.isdigit()]
S0 = int(rest[0]) if rest else 1; NS = int(rest[1]) if len(rest) > 1 else 10
YEARS = (1790, 1850, 1913)
NAT = {'イギリス': '英', 'フランス': '仏', 'プロイセン': '普', 'ドイツ': '普', 'アメリカ': '米', 'ロシア': '露', '立憲王政ロシア': '露', '清': '清', '日本': '日'}
NS7 = ['英', '仏', '普', '米', '露', '清', '日']
def f(x):
    try: return float(x)
    except: return float('nan')
def rows(D, t, s):
    p = os.path.join(D, f'{t}_s{s}.tsv')
    if not os.path.exists(p): return
    with open(p, encoding='utf-8') as fh:
        yield from csv.DictReader(fh, delimiter='\t')
def one(D):
    res = {}
    def put(k, v): res.setdefault(k, []).append(v)
    for s in range(S0, S0 + NS):
        acc = {}; gacc = {}
        for r in rows(D, 'minecap', s):
            y = int(r['year']); n = NAT.get(r['nation'])
            if r['good'] in ('金', '銀') and y in YEARS:
                w = f(r['outputSum'])
                if w > 0:
                    ga = gacc.setdefault(y, [0.0, 0.0]); ga[0] += w; ga[1] += w * f(r['gradeOutW'])
                continue
            if y not in YEARS or not n or r['good'] not in ('石炭', '鉄鉱石'): continue
            w = f(r['outputSum'])
            if not (w > 0): continue
            a = acc.setdefault((n, y, r['good']), [0.0, 0.0, 0.0]); a[0] += w; a[1] += w * f(r['gradeOutW']); a[2] += w * f(r['depBin0'])
        for (n, y, g), a in acc.items():
            k = 'C' if g == '石炭' else 'I'
            put(('g' + k, n, y), a[1] / a[0]); put(('b0' + k, n, y), a[2] / a[0])
        P = {}
        for r in rows(D, 'pcost', s):
            y = int(r['year']); n = NAT.get(r['nation'])
            if y in YEARS and n and r['good'] in ('労働力', '石炭') and (n, y, r['good']) not in P:
                P[(n, y, r['good'])] = (f(r['priceDemW']), f(r['refTimesPlDemW']), f(r['capFillSum']))
        for n in NS7:
            for y in YEARS:
                L = P.get((n, y, '労働力')); C = P.get((n, y, '石炭'))
                if C: put(('capC', n, y), C[2]); put(('pC', n, y), C[0] / C[1] if C[1] else float('nan'))
                if L and C and L[1] and C[1] and C[0]: put(('wc', n, y), (L[0] / L[1]) / (C[0] / C[1]))
        so = {}
        for r in rows(D, 'recipeout', s):
            y = int(r['year']); n = NAT.get(r['nation'])
            if y in YEARS and n and r['good'] == '労働力' and r['recipe'] == '蒸気機関':
                so[(n, y)] = so.get((n, y), 0.0) + f(r['outputSum'])
        for n in NS7:
            for y in YEARS: put(('stL', n, y), so.get((n, y), 0.0))
        mt = {}
        for r in rows(D, 'mintreg', s):
            y = int(r['year'])
            if y not in YEARS: continue
            a = mt.setdefault(y, {'q': set(), 'au': 0.0, 'ag': 0.0, 'gw': 0.0, 'w': 0.0, 'mint': 0.0})
            a['q'].add(r['q']); pa, pg = f(r['prodAu']), f(r['prodAg'])
            pa = pa if pa == pa else 0.0; pg = pg if pg == pg else 0.0
            a['au'] += pa; a['ag'] += pg; gr = f(r['grade'])
            if gr == gr and pa + pg > 0: a['gw'] += gr * (pa + pg); a['w'] += pa + pg
            qa, qg = f(r['qtyAu']), f(r['qtyAg']); a['mint'] += (qa if qa == qa else 0.0) + (qg if qg == qg else 0.0)
        for y, a in mt.items():
            nq = max(1, len(a['q']))
            put(('prodAu', 'W', y), a['au'] / nq); put(('prodAg', 'W', y), a['ag'] / nq)
            put(('gradeMint', 'W', y), a['gw'] / a['w'] if a['w'] else float('nan')); put(('mintQty', 'W', y), a['mint'] / nq)
        for y in YEARS:
            ga = gacc.get(y); put(('gradeAuAg', 'W', y), ga[1] / ga[0] if ga and ga[0] > 0 else float('nan'))
    return {k: st.median([x for x in v if x == x] or [float('nan')]) for k, v in res.items()}
b = one(B); a = one(A) if A else None
keys = sorted(set(b) | set(a or {}), key=lambda k: (k[0], k[1], k[2]))
print(f'# 基線 {B}' + (f'・腕 {A}' if A else '') + f'・種 {S0}〜{S0 + NS - 1}')
for k in keys:
    bv = b.get(k, float('nan'))
    if a is None: print(f'{k[0]}\t{k[1]}\t{k[2]}\t{bv:.4g}')
    else:
        av = a.get(k, float('nan')); print(f'{k[0]}\t{k[1]}\t{k[2]}\t{bv:.4g}\t{av:.4g}\t{(av / bv if bv else float("nan")):.3g}')
