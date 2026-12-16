# (1944) c275ff 食の線 F の 2 回目の止める線の紙の台本（合流が M と S11 にそのまま掛ける）。事前登録 measurements/m1944_20261216_prereg_ff.txt §6。
# 使い方：python -I -X utf8 gate_ff2.py <基線の計器の出力> <腕の計器の出力> <種の起点> [種の数 10]
#   M  ＝ gate_ff2.py D:/PoB_work/keep_1943/base_ins <M の ins> 1
#   S11＝ gate_ff2.py E:/PoB_work/keep_1943/a11 <S11 の ins> 11
# 世界の門 G2〜G8 と 1 回目の止める線は scripts/instruments/c273ff/gate_ff.py をそのまま掛ける（記録）。この台本は 2 回目の止める線 S1〜S5 だけを数える。
# 数は全て基線の同じ台本の値から腕の前に決めた（事前登録 §6・追記 3〔腕の前の反証役の指摘：①を全ての線に同じに当てた＝止める線は桁の線と S1 だけ・幅の線と S3 国・S4 は記録〕）。結果は〈止める線〉〈記録〉の 2 段で出す。
import sys, os, math, csv, statistics
from collections import defaultdict

base, arm = sys.argv[1], sys.argv[2]
s0 = int(sys.argv[3]); ns = int(sys.argv[4]) if len(sys.argv) > 4 else 10
SEEDS = list(range(s0, s0 + ns)); NEED = math.ceil(0.8 * ns)
STAPLE = ['パン', '米', '野菜', 'ジャガイモ', 'トウモロコシ']
POWERS = ['フランス', 'イギリス', 'ロシア', '清', 'プロイセン', 'オーストリア']


def rows(path):
    if not os.path.exists(path):
        return
    with open(path, encoding='utf-8') as f:
        r = csv.reader(f, delimiter='\t')
        h = next(r)
        for x in r:
            yield dict(zip(h, x))


def fl(x, d=None):
    try:
        v = float(x)
        return v if math.isfinite(v) else d
    except (ValueError, TypeError):
        return d


def dbl(d, s):
    """S1：f2_s の二重計上。列 dblRealN が無い木（基線・1 回目の生）は dblCountN の件数だけ（出所を返す）。"""
    real = 0.0; exc = 0.0; rel = 0.0; cnt = 0.0; nat = defaultdict(float); src = None
    for x in rows(os.path.join(d, f'f2_s{s}.tsv')):
        if 'dblRealN' in x:
            src = 'dblRealN'
            v = fl(x['dblRealN'], 0.0); real += v; exc += fl(x['dblExcessQty'], 0.0); rel = max(rel, fl(x['dblRelMax'], 0.0))
            if v > 0:
                nat[x['nation']] += v
        elif 'dblCountN' in x:
            src = 'dblCountN'
        cnt += fl(x.get('dblCountN'), 0.0)
    return src, real, exc, rel, cnt, nat


def foodfill(d, s):
    acc = defaultdict(lambda: [0.0, 0.0])
    for x in rows(os.path.join(d, f'satneeds_s{s}.tsv')):
        if x['year'] in ('1850', '1900'):
            k = fl(x['popK'], 0.0); f = fl(x['foodFillLastMonth'])
            if f is not None:
                acc[x['year']][0] += k * f; acc[x['year']][1] += k
    return {y: a[0] / a[1] for y, a in acc.items() if a[1] > 0}


def famine(d, s):
    """S3：飢えの死‰（1 年あたり・1790〜1949）。世界＝Σ飢えの死÷Σ(四半期の人口÷4)×1000。国ごと＝同じ式を国で。"""
    dk = defaultdict(float); pk = defaultdict(float)
    for x in rows(os.path.join(d, f'pop_s{s}.tsv')):
        if x['scope'] != 'N':
            continue
        y = int(x['year'])
        if y < 1790 or y > 1949:
            continue
        n = x['nation']
        dk[n] += fl(x['deathsFamineK'], 0.0); pk[n] += fl(x['popK'], 0.0) / 4.0
    tw = sum(pk.values())
    world = sum(dk.values()) / tw * 1000.0 if tw > 0 else None
    nat = {n: (dk[n] / pk[n] * 1000.0, pk[n] / 160.0) for n in pk if pk[n] > 0}
    return world, nat


def imports(d, s, by_nation=False):
    """S4：1900 年の主食 5 財の世界の国をまたぐ輸入の量（nationgood の crossImportQty）。by_nation＝国ごとの量（記録の内訳）。"""
    t = 0.0; seen = False; nat = defaultdict(float)
    for x in rows(os.path.join(d, f'nationgood_s{s}.tsv')):
        if x['year'] == '1900' and x['good'] in STAPLE:
            v = fl(x['crossImportQty'], 0.0); t += v; nat[x['nation']] += v; seen = True
    if by_nation:
        return nat
    return t if seen else None


def gdp1784(d, s):
    """S5：1784 年の名目 GDP（nation_s の nominalGdpPerYear の 4 四半期の平均）の大国 6 国。"""
    acc = defaultdict(list)
    for x in rows(os.path.join(d, f'nation_s{s}.tsv')):
        if x['year'] == '1784' and x['nation'] in POWERS:
            v = fl(x['nominalGdpPerYear'])
            if v is not None:
                acc[x['nation']].append(v)
    return {n: sum(v) / len(v) for n, v in acc.items() if v}


stops = defaultdict(list); rec = []
B = {s: dict(ff=foodfill(base, s), fam=famine(base, s), imp=imports(base, s), gdp=gdp1784(base, s)) for s in SEEDS}
A = {s: dict(ff=foodfill(arm, s), fam=famine(arm, s), imp=imports(arm, s), gdp=gdp1784(arm, s), dbl=dbl(arm, s)) for s in SEEDS}

# S1 二重計上（本物＝相対 1e−9 を超えた州×月）：1 件・1 国でも当たる（設計の原則）。
srcs = {A[s]['dbl'][0] for s in SEEDS}
real = sum(A[s]['dbl'][1] for s in SEEDS); natall = defaultdict(float)
for s in SEEDS:
    for n, v in A[s]['dbl'][5].items():
        natall[n] += v
if 'dblRealN' in srcs:
    if real > 0:
        stops['S1 二重計上（相対 1e−9 を超えた州×月）'] = [(s, A[s]['dbl'][1], round(A[s]['dbl'][3], 12)) for s in SEEDS if A[s]['dbl'][1] > 0]
    rec.append(f'S1 本物の件数={real:g}・国={len(natall)} {dict(sorted(natall.items(), key=lambda t: -t[1])[:6])}・超えた量の和={sum(A[s]["dbl"][2] for s in SEEDS):.6g}・相対の最大={max(A[s]["dbl"][3] for s in SEEDS):.3g}・dblCountN の和={sum(A[s]["dbl"][4] for s in SEEDS):g}')
else:
    stops['S1 腕に dblRealN の列なし（止める線は読めない＝合流は止める・§6）'] = [sorted(x for x in srcs if x)]
    rec.append(f'S1 腕に dblRealN の列なし（出所={sorted(x for x in srcs if x)}）＝dblCountN の和={sum(A[s]["dbl"][4] for s in SEEDS):g}')

# S2 食の充足（追記 3）：止める線＝腕の 10 種の中央値の不足（1−充足）が 基線の中央値の不足の 10 倍を超える（桁の線・1850・1900 のどちらか）。
#   基線の最小−幅を下回るか（幅の線）は記録＝作者 2026-11-16 ①。
for y in ('1850', '1900'):
    bv = [B[s]['ff'].get(y) for s in SEEDS if B[s]['ff'].get(y) is not None]
    av = [A[s]['ff'].get(y) for s in SEEDS if A[s]['ff'].get(y) is not None]
    if len(bv) < NEED or len(av) < NEED:
        rec.append(f'S2 {y} 読めない（基線 {len(bv)}・腕 {len(av)} 種）'); continue
    w = max(bv) - min(bv); lo = min(bv) - w; am = statistics.median(av)
    bm = statistics.median(bv); lim = 1.0 - 10.0 * (1.0 - bm)
    rec.append(f'S2 {y} FoodFill 基線 最小={min(bv):.4f} 最大={max(bv):.4f} 中央値={bm:.4f} 幅={w:.4f} 幅の線={lo:.4f}・腕の中央値={am:.4f}・桁の線（不足 10 倍）={lim:.4f}' + ('・幅の線の外（記録・当たり）' if am < lo else ''))
    if 1.0 - am > 10.0 * (1.0 - bm):
        stops[f'S2 食の不足 {y} 10 倍'].append((round(am, 4), round(lim, 4)))

# S3 飢えの死‰（追記 3）：止める線＝世界の腕の中央値＞基線の中央値の 10 倍（桁の線）。幅の線（基線の最大＋幅 かつ 中央値の 2 倍超）は記録。
#   国＝腕＞基線の同じ種の 3 倍 かつ 差＞1‰（平均人口 1,000 千人以上）・5 件以上 かつ 3 国以上で〈当たり〉＝記録（§6）。
bw = [B[s]['fam'][0] for s in SEEDS if B[s]['fam'][0] is not None]; aw = [A[s]['fam'][0] for s in SEEDS if A[s]['fam'][0] is not None]
if len(bw) >= NEED and len(aw) >= NEED:
    w = max(bw) - min(bw); hi = max(bw) + w; am = statistics.median(aw)
    bm = statistics.median(bw)
    rec.append(f'S3 世界の飢えの死‰ 基線 最小={min(bw):.4f} 最大={max(bw):.4f} 中央値={bm:.4f} 幅の線={hi:.4f}・腕の中央値={am:.4f}・桁の線（10 倍）={10 * bm:.4f}' + ('・幅の線の外（記録・当たり）' if am > hi and am > 2 * bm else ''))
    if am > 10.0 * bm:
        stops['S3 世界の飢えの死‰ 10 倍'].append((round(am, 4), round(10 * bm, 4)))
case = []
for s in SEEDS:
    bn = B[s]['fam'][1]; an = A[s]['fam'][1]
    for n, (v, popk) in an.items():
        if n in bn and popk >= 1000 and v > 3 * bn[n][0] and v - bn[n][0] > 1.0:
            case.append((s, n, round(bn[n][0], 3), round(v, 3)))
cn = defaultdict(int)
for c in case:
    cn[c[1]] += 1
rec.append(f'S3 国の件（腕＞基線×3 かつ差＞1‰）={len(case)} 件・{len(cn)} 国 {dict(sorted(cn.items(), key=lambda t: -t[1])[:8])}')
if len(case) >= 5 and len(cn) >= 3:
    rec.append(f'S3 国の飢えの死‰ 当たり（記録・§6）＝{case[:8]}')

# S4 主食の輸入（1900 年・世界）：腕÷基線が [min(1/3, 基線の種の最小÷最大), max(3, 最大÷最小)] の外の種が 8/10 以上で〈当たり〉＝記録（§6）。絶対の量と国の内訳も記録（追記 3・作者の判定の材料）。
bi = [B[s]['imp'] for s in SEEDS if B[s]['imp']]
if len(bi) >= NEED:
    lo = min(1 / 3, min(bi) / max(bi)); hi = max(3.0, max(bi) / min(bi))
    out = [(s, round(A[s]['imp'] / B[s]['imp'], 3)) for s in SEEDS if A[s]['imp'] is not None and B[s]['imp'] and not (lo <= A[s]['imp'] / B[s]['imp'] <= hi)]
    rr = [round(A[s]['imp'] / B[s]['imp'], 3) for s in SEEDS if A[s]['imp'] is not None and B[s]['imp']]
    rec.append(f'S4 主食の輸入 1900 基線の種の 最小÷最大={min(bi) / max(bi):.3f}・帯=[{lo:.3f}, {hi:.3f}]・腕÷基線={rr}')
    if len(out) >= NEED:
        rec.append(f'S4 主食の輸入 1/3〜3 倍の外 当たり（記録・§6）＝{len(out)} 種 {out[:10]}')
    ai = [A[s]['imp'] for s in SEEDS if A[s]['imp'] is not None]
    rec.append(f'S4 主食の輸入 1900 の絶対の量（主食 5 財・世界の和）基線の中央値={statistics.median(bi):.6g}・腕の中央値={statistics.median(ai) if ai else float("nan"):.6g}')
    bn = defaultdict(list); an = defaultdict(list)
    for s in SEEDS:
        for n, v in imports(base, s, True).items(): bn[n].append(v)
        for n, v in imports(arm, s, True).items(): an[n].append(v)
    top = sorted(bn, key=lambda n: -statistics.median(bn[n]))[:8]
    rec.append('S4 主な輸入国（基線の中央値の多い順・基線の中央値→腕の中央値）＝' + '・'.join(f'{n} {statistics.median(bn[n]):.4g}→{statistics.median(an[n]) if an.get(n) else 0:.4g}' for n in top))

# S5 開幕の名目 GDP（1784 年・大国 6 国の 腕÷基線 の中央値）：[1/10, 10] の外の種が 8/10 以上（史実の桁・落ちはこの線の効きと名乗る＝記録）。
g5 = []
for s in SEEDS:
    r = [A[s]['gdp'][n] / B[s]['gdp'][n] for n in POWERS if n in A[s]['gdp'] and B[s]['gdp'].get(n)]
    if r:
        g5.append((s, round(statistics.median(r), 3)))
bspread = [statistics.median([B[s]['gdp'][n] / B[SEEDS[0]]['gdp'][n] for n in POWERS if n in B[s]['gdp'] and B[SEEDS[0]]['gdp'].get(n)]) for s in SEEDS if B[s]['gdp']]
rec.append(f'S5 1784 名目 GDP 腕÷基線（大国 6 国の中央値）={[v for _, v in g5]}・基線の種どうし（種 {SEEDS[0]} との比の中央値）={[round(v, 3) for v in bspread]}')
out5 = [(s, v) for s, v in g5 if not (0.1 <= v <= 10)]
if len(out5) >= NEED:
    stops['S5 開幕の名目 GDP 10 倍の外'] = out5

print(f'種={SEEDS[0]}〜{SEEDS[-1]}・8/10＝{NEED} 種・腕の f2_s の二重計上の出所={sorted(x for x in srcs if x)}')
print('== 止める線（当たった件）')
if not stops:
    print('なし')
for k, v in stops.items():
    print(f'{k}\t{len(v)} 件\t{v[:8]}')
print('== 記録')
for r in rec:
    print(r)
