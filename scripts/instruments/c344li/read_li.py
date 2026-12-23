"""(2228) c344li 報道と教育の法を投資の望みから外す線の読み手（記録だけ・門でない）。
使い方：python -I -X utf8 read_li.py <基線の生> [<腕の生>]
計器つきの種 1〜10 の生を読む。1 つなら種ごとの値・平均・標準偏差・最小の変化（10 対 10・両側 5%・力 80%＝1.325×標準偏差）。2 つなら平均の比と並べ替えの両側 p も出す（種は対にしない）。
量の定義：
 計画・建設＝nation_s の constructionPlannedUnitsPerMonth・constructionBuiltUnitsPerMonth の期間の平均（束／月）。〈計〉は全ての国の和
 外資＝invfin_s の fciNewFlowStockDelta（この四半期に新しく入った外資）×fxRate の期間の和（四半期×国の最後の 1 行だけ・助走の行は〈助走〉へ分ける）。割り＝全ての国の和に占める％。〈印〉はインドの国（マラータ同盟・マイソール・ハイデラバード・シク連邦・デリー・アワド）
 値段＝nationgood_s の priceMeanGold を産出で重みづけた世界の平均（表の年の平均）
 輸入＝nation_s の importsPerClearing の全ての国・1851〜1913 年の和（四半期ごとの値の和）
 政体＝nation_s の polityCode が前の四半期と違う国×四半期の数
 工場・倒産＝factory_s の factoryActiveCount・factoryBankruptCount の期間の平均（全ての国の和）"""
import sys, collections, itertools, random
ROOT = sys.argv[1:3]
BIG = ['イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', '清', '日本', 'オスマン', 'アメリカ']
IND = {'マラータ同盟', 'マイソール', 'ハイデラバード', 'シク連邦', 'デリー', 'アワド'}
PER = [(1783, 1799), (1800, 1849), (1850, 1913)]
def per(y): return next((i for i, (a, b) in enumerate(PER) if a <= y <= b), None)
def rd(p, cols):
    with open(p, encoding='utf-8-sig') as f:
        h = f.readline().rstrip('\r\n').split('\t'); ix = [h.index(c) for c in cols]
        for l in f:
            v = l.rstrip('\r\n').split('\t'); yield [v[i] for i in ix]
def fl(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if v == v else 0.0
def load(d, s):
    z = collections.OrderedDict(); A = collections.defaultdict(float); Q = collections.defaultdict(set); pol = {}; ch = collections.defaultdict(int); imp = 0.0
    for q, y, n, pl, bu, im, pc in rd(f'{d}/nation_s{s}.tsv', ['quarter', 'year', 'nation', 'constructionPlannedUnitsPerMonth', 'constructionBuiltUnitsPerMonth', 'importsPerClearing', 'polityCode']):
        y = int(y); p = per(y)
        if 1851 <= y <= 1913: imp += fl(im)
        if n in pol and pol[n] != pc and p is not None: ch[p] += 1
        pol[n] = pc
        if p is None: continue
        Q[p].add(q)
        for g in (('計', n) if n in BIG else ('計',)): A['計画', g, p] += fl(pl); A['建設', g, p] += fl(bu)
    for p, (a, b) in enumerate(PER):
        for k in ('計画', '建設'):
            for g in ['計'] + (BIG if k == '計画' else []): z[f'{k} {g} {a}-{b}'] = A[k, g, p] / max(1, len(Q[p]))
    F = collections.defaultdict(float)
    # (2231) 四半期 0 には助走の 20 行と本番の 1 行が同じ鍵で入る＝四半期×国の最後の 1 行だけを足し、助走の分は別の行（期 9）で出す
    last = {}; lead = []
    for q, y, n, e, d1 in rd(f'{d}/invfin_s{s}.tsv', ['quarter', 'year', 'nation', 'fxRate', 'fciNewFlowStockDelta']):
        if (q, n) in last: lead.append((9, n, last[q, n][2]))
        last[q, n] = (per(int(y)), n, fl(d1) * fl(e))
    for p, n, v in itertools.chain(last.values(), lead):
        if p is None: continue
        F['計', p] += v
        g = '清' if n == '清' else '印' if n in IND else '仏普墺' if n in ('フランス', 'プロイセン', 'オーストリア') else None
        if g: F[g, p] += v
    z['外資 計 助走'] = F['計', 9]
    for g in ('清', '印', '仏普墺'): z[f'外資の割り％ {g} 助走'] = 100 * F[g, 9] / F['計', 9] if F['計', 9] else 0.0
    for p, (a, b) in enumerate(PER):
        z[f'外資 計 {a}-{b}'] = F['計', p]
        for g in ('清', '印', '仏普墺'): z[f'外資の割り％ {g} {a}-{b}'] = 100 * F[g, p] / F['計', p] if F['計', p] else 0.0
    N = collections.defaultdict(lambda: [0.0, 0.0])
    for y, g, o, px in rd(f'{d}/nationgood_s{s}.tsv', ['year', 'good', 'producedQty', 'priceMeanGold']):
        p = per(int(y))
        if p is None or g not in ('鋼', '製材', '機械', '建造物', 'セメント'): continue
        c = N[g, p]; c[0] += fl(o) * fl(px); c[1] += fl(o)
    for g in ('鋼', '製材', '機械', '建造物', 'セメント'):
        for p, (a, b) in enumerate(PER): c = N[g, p]; z[f'値段 {g} {a}-{b}'] = c[0] / c[1] if c[1] else 0.0
    z['輸入 1851-1913'] = imp
    for p, (a, b) in enumerate(PER): z[f'政体の入れ替え {a}-{b}'] = ch[p]
    H = collections.defaultdict(float); HQ = collections.defaultdict(set)
    for q, y, a1, b1 in rd(f'{d}/factory_s{s}.tsv', ['quarter', 'year', 'factoryActiveCount', 'factoryBankruptCount']):
        p = per(int(y))
        if p is None: continue
        H['a', p] += fl(a1); H['b', p] += fl(b1); HQ[p].add(q)
    for p, (a, b) in enumerate(PER): z[f'工場 {a}-{b}'] = H['a', p] / max(1, len(HQ[p])); z[f'倒産 {a}-{b}'] = H['b', p] / max(1, len(HQ[p]))
    return z
def stat(v): m = sum(v) / len(v); return m, (sum((x - m) ** 2 for x in v) / (len(v) - 1)) ** .5
def perm(a, b):
    o = abs(sum(a) / len(a) - sum(b) / len(b)); pool = a + b; t = sum(pool); n = len(a); hit = tot = 0
    for c in itertools.combinations(range(len(pool)), n):
        x = sum(pool[i] for i in c); tot += 1; hit += abs(x / n - (t - x) / (len(pool) - n)) >= o - 1e-12 * max(1, o)
    return hit / tot
D = [[load(d, s) for s in range(1, 11)] for d in ROOT]
print('量\t平均\t標準偏差\t最小の変化\tその割合' + ('\t腕の平均\t比\tp' if len(D) > 1 else '') + '\t種ごと（1〜10）')
for k in D[0][0]:
    v = [z[k] for z in D[0]]; m, sd = stat(v); mc = 1.325 * sd
    row = [k, f'{m:.4g}', f'{sd:.3g}', f'{mc:.3g}', f'{mc / m:.3f}' if m else '-']
    if len(D) > 1: w = [z[k] for z in D[1]]; mw = sum(w) / 10; row += [f'{mw:.4g}', f'{mw / m:.3f}' if m else '-', f'{perm(v, w):.4f}']; v = v + w
    print('\t'.join(row) + '\t' + ' '.join(f'{x:.4g}' for x in v))
