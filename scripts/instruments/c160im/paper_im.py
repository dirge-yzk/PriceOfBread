# (1479) c160im 紙の台本と門の集計（同じ台本を腕の前〔基線と N1〕と腕 B の後〔腕 B と基線〕に使う）。
#   使い方: python -X utf8 -I paper_im.py <基線の ins> <比べる ins> [名]
#   読む表: nationgood_s*.tsv・mongood_s*.tsv・satneeds_s*.tsv・nation_s*.tsv（種 1〜10）。
#   門 1：主な輸入の財（茶・コーヒー・香辛料・砂糖・米・綿花・硫黄・ゴム）の行で、基線の r＞1.2（式の上の供給の比）かつ基線の mongood の maxPxr＜20
#         （その国×財が一生で帯〔参照の 100 倍〕の 1/5 に届かない＝帯から遠い）の (種,国,年,財) を、比べる側の priceMeanGold÷基線の priceMeanGold で並べ、中央≧1.2。
#   門 4：補給崩壊（nation_s・人口 100 千人以上で supplyFillShare＜0.3 の国×四半期）と飢え（satneeds・popK≧100 で foodFillLastMonth＜0.5 の国×四半期）の 10 種の和がそれぞれ 1000 未満。
#   門 5：nationgood の〈越境の輸入＞需要の 5% かつ 不足＞需要の 2%〉の行（役務を除く・需要 1 以上）の 10 種の和が 基線の 0.95 倍以下。
#   門 5′（記録・反証の中 1）：門 5 の行÷輸入 5% 超の行（割合）を両側で出す。門 1′（反証の中 2・門 1 赤かつ門 5 緑の時だけ読む）：門 1 と同じ行で
#         比べる側÷基線の crossImportQty の比の中央≧1.2 かつ 不足の割合（Σ不足÷Σ需要）の比≦0.95。
#   r は国へまとめた越境だけの近似（州の中の輸入と国の中の州と州の輸入は入らない）。
#   記録：r の分布・財ごとの帯に触れる年（mongood の pxHiYears_ge20・pxHiB1Years_ge50 の和）・開幕 1790 年の茶・コーヒー・米の値（主要国・10 種の中央）。
import sys, os, csv, glob, statistics as st

MAIN = ['茶', 'コーヒー', '香辛料', '砂糖', '米', '綿花', '硫黄', 'ゴム']
BAND = ['ゴム', 'カカオ', '象牙', '金鶏樹皮', '硫黄', 'アヘン', 'コーヒー', '茶', '香辛料', '砂糖', '米', '綿花', 'キニーネ']
NAT9 = ['清', 'ロシア', 'オスマン', 'フランス', 'イギリス', 'プロイセン', 'オーストリア', '日本', 'アメリカ']


def f(x):
    try:
        v = float(x)
        return v if v == v else None
    except (TypeError, ValueError):
        return None


def rows(d, t, s):
    p = os.path.join(d, f'{t}_s{s}.tsv')
    if not os.path.exists(p):
        return None
    with open(p, encoding='utf-8', newline='') as fh:
        return list(csv.DictReader(fh, delimiter='\t'))


def ng(d, s):
    out = {}
    for r in rows(d, 'nationgood', s) or []:
        if r.get('tier') == 'Service':
            continue
        P, D, Sh, St, I, pg = (f(r[k]) for k in ('producedQty', 'demandQty', 'shortageQty', 'stockQty', 'crossImportQty', 'priceMeanGold'))
        if None in (P, D, Sh, St, I) or D < 1:
            continue
        now = max(P + I, min(P + I + St, D))
        fix = max(P + I, min(P + St, D))
        out[(r['nation'], r['year'], r['good'])] = dict(P=P, D=D, Sh=Sh, St=St, I=I, pg=pg, r=(now / fix if fix > 0 else None))
    return out


def mon(d, s):
    out = {}
    for r in rows(d, 'mongood', s) or []:
        out[(r['nation'], r['goodName'])] = r
    return out


def gate5_count(g):
    return sum(1 for v in g.values() if v['I'] > 0.05 * v['D'] and v['Sh'] > 0.02 * v['D'])


def hunger(d, s):
    n = 0
    for r in rows(d, 'satneeds', s) or []:
        pk, ff = f(r.get('popK')), f(r.get('foodFillLastMonth'))
        if pk is not None and ff is not None and pk >= 100 and ff < 0.5:
            n += 1
    return n


def supcol(d, s):
    n = 0
    for r in rows(d, 'nation', s) or []:
        pk, sf = f(r.get('populationK')), f(r.get('supplyFillShare'))
        if pk is not None and sf is not None and pk >= 100 and sf < 0.3:
            n += 1
    return n


def main():
    base, arm = sys.argv[1], sys.argv[2]
    name = sys.argv[3] if len(sys.argv) > 3 else 'arm'
    seeds = range(1, 11)
    ratios = []
    g5b = g5a = 0
    i5b = i5a = 0
    impr = []
    shb = [0.0, 0.0]; sha = [0.0, 0.0]
    hb = ha = cb = ca = 0
    rstat = dict(rows=0, imp5=0, r105=0, r12=0)
    rmain = {g: [] for g in MAIN}
    bandb = {g: [0, 0] for g in BAND}
    banda = {g: [0, 0] for g in BAND}
    open90 = {}
    ub = []
    for s in seeds:
        gb, ga = ng(base, s), ng(arm, s)
        mb, ma = mon(base, s), mon(arm, s)
        g5b += gate5_count(gb); g5a += gate5_count(ga)
        i5b += sum(1 for v in gb.values() if v['I'] > 0.05 * v['D']); i5a += sum(1 for v in ga.values() if v['I'] > 0.05 * v['D'])
        hb += hunger(base, s); ha += hunger(arm, s)
        cb += supcol(base, s); ca += supcol(arm, s)
        for k, v in gb.items():
            rstat['rows'] += 1
            if v['I'] > 0.05 * v['D']:
                rstat['imp5'] += 1
            if v['r'] is not None and v['r'] > 1.05:
                rstat['r105'] += 1
            if v['r'] is not None and v['r'] > 1.2:
                rstat['r12'] += 1
            nat, yr, good = k
            if good in MAIN and v['r'] is not None and v['r'] > 1.2:
                mr = mb.get((nat, good))
                mx = f(mr['maxPxr']) if mr else None
                a = ga.get(k)
                if mx is not None and mx < 20 and a and v['pg'] and a['pg'] and v['pg'] > 0:
                    ratios.append(a['pg'] / v['pg'])
                    rmain[good].append(a['pg'] / v['pg'])
                    ub.append(v['r'])
                    if v['I'] > 0:
                        impr.append(a['I'] / v['I'])
                    shb[0] += v['Sh']; shb[1] += v['D']; sha[0] += a['Sh']; sha[1] += a['D']
            if yr == '1790' and good in ('茶', 'コーヒー', '米') and nat in NAT9:
                open90.setdefault((nat, good), [[], []])[0].append(v['pg'])
        for k, v in ga.items():
            nat, yr, good = k
            if yr == '1790' and good in ('茶', 'コーヒー', '米') and nat in NAT9:
                open90.setdefault((nat, good), [[], []])[1].append(v['pg'])
        for (nat, good), r in mb.items():
            if good in bandb:
                bandb[good][0] += int(f(r['pxHiYears_ge20']) or 0); bandb[good][1] += int(f(r['pxHiB1Years_ge50']) or 0)
        for (nat, good), r in ma.items():
            if good in banda:
                banda[good][0] += int(f(r['pxHiYears_ge20']) or 0); banda[good][1] += int(f(r['pxHiB1Years_ge50']) or 0)
    print(f'# (1479) c160im paper_im.py 基線={base} 比べる側={arm}（{name}）・種 1〜10')
    print(f'r の分布（基線・nationgood・役務を除く・需要 1 以上）：行 {rstat["rows"]}・輸入 5% 超 {rstat["imp5"]}・r＞1.05 {rstat["r105"]}・r＞1.2 {rstat["r12"]}')
    med = st.median(ratios) if ratios else float('nan')
    print(f'門 1：行 {len(ratios)}・{name}÷基線 の priceMeanGold の中央 {med:.4f}（門＝1.2 以上）→ {"緑" if med >= 1.2 else "赤"}')
    print(f'  上界（静かな見積もり＝基線の r の中央・同じ行）：{st.median(ub) if ub else float("nan"):.4f}')
    for g in MAIN:
        v = rmain[g]
        print(f'  記録 {g}：行 {len(v)}・中央 {st.median(v) if v else float("nan"):.4f}')
    print(f'門 4：補給崩壊 基線 {cb}・{name} {ca}（門＝{name}＜1000）→ {"緑" if ca < 1000 else "赤"}／飢え 基線 {hb}・{name} {ha}（門＝{name}＜1000）→ {"緑" if ha < 1000 else "赤"}')
    print(f'門 5：輸入 5% 超かつ不足 2% 超の行 基線 {g5b}・{name} {g5a}・比 {g5a / g5b:.4f}（門＝0.95 以下）→ {"緑" if g5a <= 0.95 * g5b else "赤"}')
    fb, fa = g5b / i5b, g5a / i5a
    print(f'門 5′（記録）：輸入 5% 超の行 基線 {i5b}・{name} {i5a}／割合（門 5 の行÷輸入 5% 超の行）基線 {fb:.4f}・{name} {fa:.4f}・比 {fa / fb:.4f}')
    im = st.median(impr) if impr else float('nan')
    sr = (sha[0] / sha[1]) / (shb[0] / shb[1]) if shb[0] > 0 and sha[1] > 0 else float('nan')
    ok1p = im >= 1.2 and sr <= 0.95
    print(f'門 1′（門 1 赤かつ門 5 緑の時だけ読む）：門 1 の行で crossImportQty の比の中央 {im:.4f}（行 {len(impr)}・1.2 以上）・不足の割合 基線 {shb[0] / shb[1] if shb[1] else float("nan"):.4f}・{name} {sha[0] / sha[1] if sha[1] else float("nan"):.4f}・比 {sr:.4f}（0.95 以下）→ {"緑" if ok1p else "赤"}')
    print('記録：帯に触れる年（mongood・10 種の和）pxHiYears_ge20／pxHiB1Years_ge50 基線 → ' + name)
    for g in BAND:
        print(f'  {g}：{bandb[g][0]}／{bandb[g][1]} → {banda[g][0]}／{banda[g][1]}')
    print('記録：1790 年の priceMeanGold（10 種の中央）基線 → ' + name)
    for (nat, good) in sorted(open90):
        b, a = open90[(nat, good)]
        b = [x for x in b if x is not None]; a = [x for x in a if x is not None]
        print(f'  {nat}・{good}：{st.median(b) if b else float("nan"):.4f} → {st.median(a) if a else float("nan"):.4f}')


main()
