# (2247) c348al 記録の読み手（門にしない・合流の M と S11 で読む）。エンジンを呼ばない。
# 使い方: python -I -X utf8 rec_al.py <生> <種 例 1-10> <束の参照の費用（基線 3.8279363・この線 4.2474363）> <goods.json> > 出力
#   基線と腕で 1 回ずつ回し、同じ名の行を並べる。飢えの死・兌換の停止は scripts/instruments/c347lx/read_lx.py の行（飢え・兌換停止）で読む。
# 量（種ごと）：木炭の割合 <財> <国> <年>＝recipeout_s の木炭の作り方の産出÷その財の全ての作り方の産出｜産出 <組> <年>＝Σ nationgood_s の作った量×旧の手間の参照の値段（両方の木で同じ重み。
#   世界・清・清のほか・建造物・機械）｜スロット 建った 1784-1803＝Σ fslot_s builtUnits×束の参照の費用÷旧の束の参照の費用（束の数 B は束の参照の費用に反比例＝スロットの数に比例する量）｜
#   スロットの値段の中央 <年>＝fslot_s bundleCostMean の州の中央×(旧の束の参照の費用÷束の参照の費用)（建てた州と月の無い州も含む・値段＞0）｜国債の残高 <年>＝Σ nation_s govDebtStock（年の終わりの四半期）
import sys, os, math, json, importlib.util
from collections import defaultdict
D, SR, BR, GJ = sys.argv[1], sys.argv[2], float(sys.argv[3]), sys.argv[4]
OLD = 3.8279363
sp = importlib.util.spec_from_file_location('rp', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'refprice_paper_al.py')); rp = importlib.util.module_from_spec(sp); sp.loader.exec_module(rp)
G = json.load(open(GJ, encoding='utf-8-sig')); W = rp.build(G, 'now'); W = {g['name']: W[g['id']] for g in G}
CH = {'鉄': '木炭製鉄', '銅': '木炭製銅', '鉛': '木炭製鉛'}
NAT = ('イギリス', 'フランス', '清', '日本', 'スウェーデン')
def rows(t, s, cols, last=9999):
    with open(os.path.join(D, f'{t}_s{s}.tsv'), encoding='utf-8') as f:
        h = f.readline().rstrip('\n').split('\t'); ix = [h.index(c) for c in cols]; iy = h.index('year')
        for l in f:
            v = l.rstrip('\n').split('\t')
            if int(v[iy]) > last: break
            yield [v[i] for i in ix]
def q(x):
    try: v = float(x)
    except ValueError: return 0.0
    return v if math.isfinite(v) else 0.0
def one(s):
    z = defaultdict(float); o = {}
    for y, n, g, r, out in rows('recipeout', s, ('year', 'nation', 'good', 'recipe', 'outputSum'), 1850):
        if g not in CH or int(y) not in (1790, 1800, 1850): continue
        for k in ('世界', n): z['a', g, k, y] += q(out); z['c', g, k, y] += q(out) * (r == CH[g])
    for g in CH:
        for y in ('1790', '1800', '1850'):
            for k in ('世界',) + (NAT if g == '鉄' else ()): a = z['a', g, k, y]; o[f'木炭の割合 {g} {k} {y}'] = z['c', g, k, y] / a if a > 0 else float('nan')
    for y, n, g, tier, mk in rows('nationgood', s, ('year', 'nation', 'good', 'tier', 'producedQty')):
        if y not in ('1790', '1800', '1830', '1850', '1880', '1913') or tier == 'Service': continue
        v = q(mk) * W.get(g, 0.0)
        for k in ('世界', '清' if n == '清' else '清のほか') + ((g,) if g in ('建造物', '機械') else ()): z['p', k, y] += v
    for y in ('1790', '1800', '1830', '1850', '1880', '1913'):
        for k in ('世界', '清', '清のほか', '建造物', '機械'): o[f'産出 {k} {y}'] = z['p', k, y]
    b = 0.0; px = defaultdict(list)
    for y, u, c in rows('fslot', s, ('year', 'builtUnits', 'bundleCostMean'), 1850):
        if 1784 <= int(y) <= 1803: b += q(u)
        if y in ('1784', '1800', '1850') and q(c) > 0: px[y].append(q(c))
    o['スロット 建った 1784-1803'] = b * BR / OLD
    for y in ('1784', '1800', '1850'): v = sorted(px[y]); o[f'スロットの値段の中央 {y}'] = v[len(v) // 2] * OLD / BR if v else float('nan')
    for y, qt, g in rows('nation', s, ('year', 'quarter', 'govDebtStock')):
        if y in ('1850', '1913', '1949') and int(qt) % 4 == 3: z['debt', y] += q(g)
    for y in ('1850', '1913', '1949'): o[f'国債の残高 {y}'] = z['debt', y]
    return o
if __name__ == '__main__':
    from concurrent.futures import ProcessPoolExecutor
    a, _, b = SR.partition('-'); S = list(range(int(a), int(b or a) + 1))
    with ProcessPoolExecutor(min(5, len(S))) as ex: R = list(ex.map(one, S))
    print('量\t平均\t標準偏差\t' + '\t'.join(f's{s}' for s in S))
    for k in R[0]:
        v = [r[k] for r in R]; m = sum(v) / len(v); sd = math.sqrt(sum((i - m) ** 2 for i in v) / max(1, len(v) - 1))
        print(f'{k}\t{m:.6g}\t{sd:.3g}\t' + '\t'.join(f'{i:.6g}' for i in v))
