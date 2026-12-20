# (2144) c324rs 作り方の量を 0.25 刻みへそろえる線 1〈素材・燃料・化学・建材〉の紙の台本と門の台本（SimCore を呼ばない）。
# 設計 D:/PoB_work/spare_1205/root1221_recipestep.md（版 2）の 3-1・3-11・3-12・3-13。
# 使い方（python -I -X utf8）：
#   paper <木>                    … <木> の goods.json と Simulation.cs と係数を読み、下の表 PATCH を当てた前と後の参照の値段・製法の順・電力の境を書く
#   check <旧の木> <新の木>        … 新の木の量が〈旧の木に PATCH を当てた物〉と全て一致するか（実装と事前登録の一致）＋ 線 1 の作り手の刻みの走査
#   use <木> <基線の生> [年...]     … 基線の recipeout の作った量×作り方の量で、使い÷作ったの今と PATCH の後（静的・値段の応えなし）
#   gate <木> <基線の生> <腕の生>   … 3-8 の止める線（使い÷作った・作り方の割合の向き）を基線と腕の recipeout で読む（M と S11 にそのまま掛ける）
import json, re, sys, glob, os, importlib.util, statistics
from collections import defaultdict

HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location('rp', os.path.join(HERE, '..', 'c185s2', 'refprice_paper.py'))
rpmod = importlib.util.module_from_spec(spec); spec.loader.exec_module(rpmod)

LABORS = {'労働力', '高度労働力', '農業労働力'}
# 線 1 の財の集合（試験の写しの元）＝設計 3-3 の財の表 18 財 ＋ 線 1 の代わりの作り方だけが刻みの外だった 5 財（線路・ソーダ灰・染料・絹織物・原油）
LINE1 = ['鉄','鋼','銅','鉛','セメント','ガラス','硫酸','火薬','ゴム','紙','電力','ガス','機械','蒸気機関','内燃機関','肥料','建造物','住居',
         '線路','ソーダ灰','染料','絹織物','原油']
# PATCH：(財, 作り方〔''＝財の表の既定〕, 投入, 旧, 新〔None＝外す〕)
PATCH = [
 ('鉄','','石炭',0.824,0.75), ('鋼','','石炭',0.659,0.75), ('銅','','石炭',0.659,0.75), ('鉛','','石炭',0.659,0.75),
 ('セメント','','石灰石',0.8,0.75), ('セメント','','粘土',0.2,0.25), ('セメント','','石炭',0.4,0.5),
 ('ガラス','','珪砂',0.7,0.75), ('ガラス','','石灰石',0.2028,0.25), ('ガラス','','ソーダ灰',0.15,0.25),
 ('硫酸','','硫黄',0.8,0.75), ('硫酸','','硝石',0.1,0.25), ('硫酸','','石炭',0.6,0.5),
 ('火薬','','硫黄',0.1,0.25), ('火薬','','木',0.15,0.25), ('ゴム','','硫黄',0.2,0.25),
 ('機械','','鋼',1.514,1.5), ('機械','','銅',0.57,0.5), ('蒸気機関','','機械',0.726,0.75), ('蒸気機関','','石炭',0.4,0.5),
 ('紙','','木',1.404,1.25), ('紙','','硫酸',0.05,0.125), ('紙','','ソーダ灰',0.0406,0.125),
 ('電力','','機械',0.149,0.125), ('電力','','石炭',0.42,0.5),
 ('肥料','','硫酸',0.2336,0.25), ('肥料','','畜産',0.45,0.5), ('ガス','','石炭',0.6,0.5),
 ('建造物','','石灰石',0.15,0.25), ('内燃機関','','機械',0.5616,0.5), ('住居','','石灰石',0.2,0.25),
 ('鋼','坩堝鋼','鉄',2.2,2.25), ('鋼','坩堝鋼','石炭',1.978,2.0), ('線路','錬鉄レール','鉄',1.3,1.25),
 ('蒸気機関','鋳鉄の機関','鉄',1.832,2.0), ('蒸気機関','鋳鉄の機関','銅',0.414,0.5), ('蒸気機関','鋳鉄の機関','石炭',0.4,0.5),
 ('機械','鋳鉄の機械','鉄',2.52,2.5), ('機械','鋳鉄の機械','銅',0.57,0.5),
 ('建造物','煉瓦造','粘土',0.8,0.75), ('建造物','煉瓦造','石炭',0.4,0.5), ('建造物','煉瓦造','製材',0.35,0.5),
 ('建造物','鋳鉄の骨組み','粘土',0.6,0.75), ('建造物','鋳鉄の骨組み','石炭',0.3,0.25),
 ('建造物','鋼の骨組み','鋼',0.2,0.25), ('建造物','鋼の骨組み','粘土',0.45,0.5), ('建造物','鋼の骨組み','石炭',0.2,0.125),
 ('建造物','鉄筋コンクリート造','セメント',0.4,0.25), ('建造物','鉄筋コンクリート造','鋼',0.07,0.125),
 ('硫酸','黄鉄鉱法','銅鉱',1.4,1.5), ('硫酸','黄鉄鉱法','石炭',0.4,0.5),
 ('ソーダ灰','ルブラン法','石炭',0.3,0.25), ('ソーダ灰','ソルベー法','石灰石',0.4,0.25), ('ソーダ灰','電解','電力',0.3,0.25),
 ('電力','石油火力','機械',0.498,0.5), ('電力','石油火力','原油',0.28,0.25), ('電力','水力発電','機械',0.302,0.375),
 ('電力','蒸気タービン','機械',0.199,0.25), ('電力','蒸気タービン','石炭',0.28,0.25),
 ('肥料','ハーバーボッシュ','硫酸',0.15,0.125),
 ('染料','合成染料','硫酸',0.35,0.25), ('染料','合成染料','ソーダ灰',0.2084,0.25), ('染料','合成染料','石炭',0.2,0.25),
 ('肥料','グアノ肥料','グアノ',0.6,0.5), ('肥料','グアノ肥料','硫酸',0.1,0.125), ('肥料','堆肥','畜産',1.0,1.25),
 ('鉄','木炭製鉄','木',0.8,0.75), ('銅','木炭製銅','木',0.7,0.75), ('鉛','木炭製鉛','木',0.7,0.75),
 ('火薬','ダイナマイト','硫酸',0.4,0.5), ('火薬','ダイナマイト','硝石',0.1,0.125),
 ('火薬','無煙火薬','硫酸',0.3,0.25), ('火薬','無煙火薬','硝石',0.2,0.25), ('火薬','無煙火薬','綿花',0.05,0.25),
 ('絹織物','人絹','木',0.6415,0.75), ('絹織物','人絹','ソーダ灰',0.2028,0.25),
 ('住居','鉄筋コンクリート','セメント',0.3,0.25), ('住居','鉄筋コンクリート','鋼',0.2,0.25),
 ('ゴム','合成ゴム','石炭',0.3,0.25), ('ゴム','合成ゴム','石灰石',0.3,0.5), ('ゴム','合成ゴム','電力',0.2661,0.25),
 ('原油','採油','機械',0.05,None),
]
# 名指しの 0.125 刻みの値（試験の名指しの表の元）：(財, 作り方, 投入, 値, 必要性)
NAMED = [
 ('紙','','硫酸',0.125,'0.25 だと硫酸の使い÷作ったが約 1.26（新しい使いすぎ・3-8）'),
 ('紙','','ソーダ灰',0.125,'0.25 だと木材パルプの紙が家内工業の紙より高い（順の逆転）'),
 ('電力','','機械',0.125,'0.25 だと水力が石炭火力より常に安い（順の逆転）'),
 ('電力','水力発電','機械',0.375,'0.25 だと水力とタービンの機械が同じでタービンが常に負ける（順の逆転）'),
 ('建造物','鋼の骨組み','石炭',0.125,'0.25 だと鋼の骨組みが鋳鉄の骨組みより高い（順の逆転）'),
 ('建造物','鉄筋コンクリート造','鋼',0.125,'0.25 だと鉄筋コンクリート造が最も高い（順の逆転）'),
 ('肥料','ハーバーボッシュ','硫酸',0.125,'0.25 だとハーバーボッシュが最も高い（順の逆転）'),
 ('肥料','グアノ肥料','硫酸',0.125,'0.25 だとグアノが既定と同点以上（順の逆転）'),
 ('火薬','ダイナマイト','硝石',0.125,'0.25 だとダイナマイトが既定より高い（順の逆転）'),
]

def on_grid(q, good, recipe, inp):
    if q <= 0: return False
    if abs(q / 0.25 - round(q / 0.25)) < 1e-9: return True
    return any(n[0] == good and n[1] == recipe and n[2] == inp and abs(n[3] - q) < 1e-12 for n in NAMED)

def load_tree(tree):
    sc = os.path.join(tree, 'PriceOfBread.SimCore')
    goods = json.load(open(os.path.join(sc, 'goods.json'), encoding='utf-8-sig'))
    names = {g['id']: g['name'] for g in goods}
    cat = open(os.path.join(sc, 'Catalog.cs'), encoding='utf-8-sig').read()
    const = {m[0]: int(m[1]) for m in re.findall(r'public const int (\w+)Id = (\d+);', cat)}
    cname = {k: names.get(v, k) for k, v in const.items()}
    coef = {}
    for f in glob.glob(os.path.join(sc, 'Coefficients*.cs')):
        for m in re.findall(r'public double (\w+) = ([-0-9.eE+]+);', open(f, encoding='utf-8-sig').read()): coef[m[0]] = float(m[1])
    sim = open(os.path.join(sc, 'Simulation.cs'), encoding='utf-8-sig').read().split('\n')
    s0 = next(i for i, l in enumerate(sim) if 'void AddAlternateRecipes(' in l)
    s1 = next(i for i, l in enumerate(sim) if 'void AddHouseholdProducers(' in l)
    body = '\n'.join(sim[s0:s1])
    INP = r'new Input\(Catalog\.(\w+)Id, ([^,()]+(?:\([^()]*\))?)\)'
    def qty(e):
        e = e.strip()
        if e.startswith('coef.'): return coef[e[5:]]
        try: return float(e)
        except ValueError: return None   # 労働の口
    alts = {}
    for m in re.finditer(r'RecipeName = "([^"]+)"', body):
        head = body[:m.start()]; gm = list(re.finditer(r'GoodId = Catalog\.(\w+)Id', head))[-1]
        tail = body[m.end():]; nxt = re.search(r'producers\.Add\(|AddBuilding\("|AddSodaAsh\("', tail)
        seg = tail[:nxt.start()] if nxt else tail
        alts[(cname[gm.group(1)], m.group(1))] = {cname[a]: qty(b) for a, b in re.findall(INP, seg) if cname[a] not in LABORS}
    for m in re.finditer(r'AddBuilding\("([^"]+)", \[(.*?)\]', body):
        alts[('建造物', m.group(1))] = {cname[a]: qty(b) for a, b in re.findall(INP, m.group(2))}
    for m in re.finditer(r'AddSodaAsh\("([^"]+)", (.*?)\);', body):
        alts[('ソーダ灰', m.group(1))] = {cname[a]: float(b) for a, b in re.findall(r'\(Catalog\.(\w+)Id, ([0-9.]+)\)', m.group(2))}
    # 労働を作る作り方（畜力・蒸気機関・電動）は使いの数えに入れる（刻みの走査は LINE1 の財だけを歩くので対象の外のまま）
    if 'OilMachineryInput' in coef: alts[('原油', '採油')] = {'機械': coef['OilMachineryInput']}
    return goods, alts, coef, cat

def defaults(goods):
    names = {g['id']: g['name'] for g in goods}
    return {g['name']: {names[i['goodId']]: i['qtyPerOutput'] for i in g['inputs']} for g in goods}

def apply_patch(goods, alts):
    goods = json.loads(json.dumps(goods)); alts = {k: dict(v) for k, v in alts.items()}
    ids = {g['name']: g['id'] for g in goods}; byn = {g['name']: g for g in goods}
    for good, rec, inp, old, new in PATCH:
        if rec == '':
            row = next(i for i in byn[good]['inputs'] if i['goodId'] == ids[inp])
            assert abs(row['qtyPerOutput'] - old) < 1e-12, (good, inp, row['qtyPerOutput'], old)
            row['qtyPerOutput'] = new
        else:
            d = alts[(good, rec)]; assert abs(d[inp] - old) < 1e-12, (good, rec, inp, d[inp], old)
            if new is None: del d[inp]
            else: d[inp] = new
    alts = {k: v for k, v in alts.items() if v}
    return goods, alts

ADV = rpmod.ADVLAB
def refcost_labor(good, mats, rp, ids):
    # 試験の RefCost と同じ：工場の付加価値＋投入の和（労働 0.5×0.5・高度労働の口×0.8 を含む）
    lab = rpmod.LABOR_FIXED.get(good, 0.05 if good == '小麦粉' else 0.25 if good == 'パン' else 0.5)
    return 0.06 + lab * 0.5 + ADV.get(good, 0.02) * 0.8 + sum(q * rp[ids[n]] for n, q in mats.items())

GROUPS = ['ソーダ灰','ゴム','蒸気機関','火薬','肥料','建造物','鉄','銅','鉛','紙','電力','鋼','線路','機械','硫酸','染料','絹織物','住居']
def recipes_of(good, goods, alts):
    d = defaults(goods); out = {'': d[good]} if d[good] else {}
    for (g, r), v in alts.items():
        if g == good: out[r] = v
    return out

def paper(tree):
    goods, alts, coef, _ = load_tree(tree)
    ng, na = apply_patch(goods, alts)
    rp0, ids = rpmod.refprices(goods, 'cur'); rp1, _ = rpmod.refprices(ng, 'cur')
    print('## 参照の値段（線 1 だけを入れた前提・旧→新・動きが 0.1% 以上）')
    moved = [(g['name'], rp0[g['id']], rp1[g['id']]) for g in goods if abs(rp1[g['id']] / rp0[g['id']] - 1) >= 1e-3]
    for n, a, b in sorted(moved, key=lambda x: -abs(x[2] / x[1] - 1)): print(f'{n}\t{a:.6f}\t{b:.6f}\t{100*(b/a-1):+.1f}%')
    print(f'# 動く財 {len(moved)}・5% 以上 {sum(abs(b/a-1)>=0.05 for _,a,b in moved)}・10% 以上 {sum(abs(b/a-1)>=0.10 for _,a,b in moved)}')
    print('\n## 製法の順（RefCost＝労働込み・試験と同じ式・安い順）')
    for good in GROUPS:
        r0 = recipes_of(good, goods, alts); r1 = recipes_of(good, ng, na)
        c0 = sorted((refcost_labor(good, v, rp0, ids), k or '既定') for k, v in r0.items())
        c1 = sorted((refcost_labor(good, v, rp1, ids), k or '既定') for k, v in r1.items())
        print(f'{good}\t旧 ' + '・'.join(f'{n} {c:.4f}' for c, n in c0) + '\t新 ' + '・'.join(f'{n} {c:.4f}' for c, n in c1))
    print('\n## 電力の境（石炭の値段÷機械の値段・新）')
    d1 = defaults(ng)['電力']; h = na[('電力','水力発電')]['機械']; t = na[('電力','蒸気タービン')]
    print(f"水力と石炭火力 {(h-d1['機械'])/d1['石炭']:.3f}・タービンと石炭火力 {(t['機械']-d1['機械'])/(d1['石炭']-t['石炭']):.3f}・水力とタービン {(h-t['機械'])/t['石炭']:.3f}・燃料の比 {d1['石炭']/t['石炭']:.3f}")
    d0 = defaults(goods)['電力']; h0 = alts[('電力','水力発電')]['機械']; t0 = alts[('電力','蒸気タービン')]
    print(f"旧：{(h0-d0['機械'])/d0['石炭']:.3f}・{(t0['機械']-d0['機械'])/(d0['石炭']-t0['石炭']):.3f}・{(h0-t0['機械'])/t0['石炭']:.3f}・{d0['石炭']/t0['石炭']:.3f}")
    print('\n## 刻みの走査（線 1 の財の作り手・労働の 3 種を除く）')
    for lab, gs, al in (('旧', goods, alts), ('新', ng, na)):
        bad = [(g, r or '既定', i, q) for g in LINE1 for r, v in recipes_of(g, gs, al).items() for i, q in v.items() if not on_grid(q, g, r, i)]
        print(f'{lab}：刻みの外 {len(bad)} 件' + ('' if lab == '新' else '（例 ' + '・'.join(f'{a}{b}{c}{d}' for a, b, c, d in bad[:5]) + '）'))
    print(f'\n# PATCH の行 {len(PATCH)}（既定 {sum(1 for p in PATCH if p[1]=="")}・代わり {sum(1 for p in PATCH if p[1]!="")}）・名指し {len(NAMED)}')

def check(old, new):
    g0, a0, _, _ = load_tree(old); g1, a1, coef1, cat1 = load_tree(new)
    pg, pa = apply_patch(g0, a0)
    diff = []
    d1, dp = defaults(g1), defaults(pg)
    for n in dp:
        if dp[n] != d1.get(n): diff.append(('goods.json', n, dp[n], d1.get(n)))
    a1 = {k: v for k, v in a1.items() if v}   # 労働だけの作り方（水道局・水車）は PATCH の側でも空として落ちる
    for k in set(pa) | set(a1):
        if pa.get(k) != a1.get(k): diff.append(('代わり', k, pa.get(k), a1.get(k)))
    for d in diff: print('不一致', d)
    print(f'不一致 {len(diff)} 件')

def recipeout(raw, years):
    # 種ごとに (年, 財, 作り方) → 作った量の和（国を足す）
    out = {}
    for f in sorted(glob.glob(os.path.join(raw, 'recipeout_s*.tsv'))):
        s = re.search(r'_s(\d+)\.tsv$', f).group(1); t = defaultdict(float)
        with open(f, encoding='utf-8') as fh:
            hdr = fh.readline().rstrip('\n').split('\t'); iy, ig, ir, io = (hdr.index(c) for c in ('year','good','recipe','outputSum'))
            for l in fh:
                c = l.rstrip('\n').split('\t')
                if c[iy] in years: t[(c[iy], c[ig], c[ir])] += float(c[io]) if c[io] not in ('nan', '') else 0.0
        out[s] = t
    return out

def recipe_inputs(goods, alts, coef):
    d = defaults(goods); kR, kA = coef.get('WeaponStrengthRifle', 1), coef.get('WeaponStrengthArtillery', 1)
    def get(good, rec):
        if rec in ('(既定)', '家内工業', '工房'):
            if good == '紙' and rec == '家内工業': return {'木': 2.0}
            v = dict(d.get(good, {}))
            if rec == '(既定)' and good == '小銃': v = {k: q / kR for k, q in v.items()}
            if rec == '(既定)' and good == '火砲': v = {k: q / kA for k, q in v.items()}
            return v
        if (good, rec) in alts: return alts[(good, rec)]
        if rec == '油井' and good == '原油': return alts.get(('原油', '採油'), {})
        return {}
    return get

def use_ratio(goods, alts, coef, ro, years):
    get = recipe_inputs(goods, alts, coef); res = {}
    for s, t in ro.items():
        for y in years:
            use = defaultdict(float); made = defaultdict(float)
            for (yy, g, r), o in t.items():
                if yy != y: continue
                made[g] += o
                for n, q in get(g, r).items(): use[n] += o * q
            for n in use: res.setdefault((y, n), []).append((use[n], made.get(n, 0.0)))
    return res

def ratios(res):
    # 種ごとの比の中央（作った量が 0 の種は比を作らない）
    out = {}
    for k, v in res.items():
        r = [u / m for u, m in v if m > 1e-9]
        out[k] = statistics.median(r) if r else None
    return out

INPUTS_L1 = None
def use_cmd(tree, raw, years):
    goods, alts, coef, _ = load_tree(tree); ng, na = apply_patch(goods, alts)
    ro = recipeout(raw, set(years))
    r0 = ratios(use_ratio(goods, alts, coef, ro, years)); r1 = ratios(use_ratio(ng, na, coef, ro, years))
    touched = sorted({p[2] for p in PATCH})
    print('年\t投入の財\t今の使い÷作った\tPATCH の後\t後÷今（種の中央・静的）')
    for y in years:
        for n in touched:
            a, b = r0.get((y, n)), r1.get((y, n))
            if a is None or b is None: print(f'{y}\t{n}\t{a}\t{b}\t比なし'); continue
            print(f'{y}\t{n}\t{a:.3f}\t{b:.3f}\t{b/a if a>0 else float("nan"):.3f}')

SHARE_GROUPS = {'ソーダ灰': '1913', '建造物': '1913', '火薬': '1913', '鉄': '1913', '銅': '1913', '鉛': '1913', '蒸気機関': '1913', '機械': '1913', '電力': '1950'}
def shares(ro, good, y):
    out = {}
    for s, t in ro.items():
        tot = sum(o for (yy, g, r), o in t.items() if yy == y and g == good)
        for (yy, g, r), o in t.items():
            if yy == y and g == good and tot > 0: out.setdefault(r, []).append(o / tot)
    return {r: statistics.median(v + [0.0] * (len(ro) - len(v))) for r, v in out.items()}

def crude_record(base, arm):
    # 原油の記録（事前登録 追記 3・腕の前の反証役の中）：種ごとに原油の作った量（国と作り方の和）を年で並べ、初めて 1 以上・100 以上作った年と 1850・1880・1913 年の量（種の中央）
    def series(raw):
        out = {}
        for f in sorted(glob.glob(os.path.join(raw, 'recipeout_s*.tsv'))):
            s = re.search(r'_s(\d+)\.tsv$', f).group(1); t = defaultdict(float)
            with open(f, encoding='utf-8') as fh:
                hdr = fh.readline().rstrip('\n').split('\t'); iy, ig, io = (hdr.index(c) for c in ('year', 'good', 'outputSum'))
                for l in fh:
                    c = l.rstrip('\n').split('\t')
                    if c[ig] == '原油' and c[io] not in ('nan', ''): t[int(c[iy])] += float(c[io])
            out[s] = t
        return out
    print('\n## 原油（記録）：初めて作った年（1 以上・100 以上・種の中央と幅）と 1850・1880・1913 年の作った量（種の中央）')
    for lab, raw in (('基', base), ('腕', arm)):
        ser = series(raw); cols = []
        for th in (1.0, 100.0):
            first = [min((y for y, v in t.items() if v >= th), default=None) for t in ser.values()]
            fy = [y for y in first if y is not None]
            cols.append(f'{th:g} 以上 中央 {statistics.median(fy) if fy else "なし"}（{min(fy) if fy else "-"}〜{max(fy) if fy else "-"}・届かない種 {first.count(None)}）')
        cols += [f'{y} {statistics.median([t.get(y, 0.0) for t in ser.values()]):.3g}' for y in (1850, 1880, 1913)]
        print(f'{lab}\t種 {len(ser)}\t' + '\t'.join(cols))

def gate(tree, base, arm, arm_old=False):
    # 3-8 の行（事前登録 measurements/m2144_*_prereg_rs.txt 追記 3 で止める線から記録へ下げた＝全行の 基・腕・腕÷基・予言と目印を書き出すだけ・採否に使わない）。tree＝旧の木（PATCH の元）。
    goods, alts, coef, _ = load_tree(tree); ng, na = apply_patch(goods, alts)
    years = ['1850', '1880', '1913', '1950']
    rb, ra = recipeout(base, set(years)), recipeout(arm, set(years))
    # 基線の比は旧の量・腕の比は新の量で組む（それぞれの世界の作り方）。予言の向き＝基線の作った量に旧と新の量を掛けた比の向き
    b = ratios(use_ratio(goods, alts, coef, rb, years)); a = ratios(use_ratio(goods, alts, coef, ra, years) if arm_old else use_ratio(ng, na, coef, ra, years))
    # arm_old＝腕も旧の量の世界（同じ木の別の種＝ヌルの組）として読む
    pred = ratios(use_ratio(ng, na, coef, rb, years))
    stop = 0
    print('## 使い÷作った（1913 年・電力は 1950 年・種の中央）')
    for n in sorted({p[2] for p in PATCH}):
        y = '1950' if n == '電力' else '1913'
        x0, x1, xp = b.get((y, n)), a.get((y, n)), pred.get((y, n))
        if x0 is None or x1 is None or x0 <= 0: print(f'{n}\t{y}\t基 {x0}\t腕 {x1}\t判定しない（作った量 0）'); continue
        k = x1 / x0; dirp = (xp or x0) - x0; hit = ''
        if (k > 1.5 and dirp <= 0) or (k < 2 / 3 and dirp >= 0): hit = '目印（1.5 倍か 3 分の 2 を越え予言の向きと違う・記録）'
        if x0 <= 1.1 and x1 > 1.25: hit += '目印（基線 1.1 以下から 1.25 超・記録）'
        stop += bool(hit)
        print(f'{n}\t{y}\t基 {x0:.3f}\t腕 {x1:.3f}\t腕÷基 {k:.3f}\t予言 {xp:.3f}\t{hit or "-"}')
    for y in ('1850', '1880'):
        print(f'# {y} 年（記録）：' + '・'.join(f'{n} {b.get((y,n)) or 0:.2f}→{a.get((y,n)) or 0:.2f}' for n in sorted({p[2] for p in PATCH})))
    print('\n## 作り方の割合（種の中央・予言の向きは RefCost の順の変わり）')
    _, ids = rpmod.refprices(goods, 'cur'); rp0, _ = rpmod.refprices(goods, 'cur'); rp1, _ = rpmod.refprices(ng, 'cur')
    for good, y in SHARE_GROUPS.items():
        sb, sa = shares(rb, good, y), shares(ra, good, y)
        r0 = recipes_of(good, goods, alts); r1 = recipes_of(good, ng, na)
        if not sb: print(f'{good}\t{y}\t基線の作った量 0＝判定しない'); continue
        c0 = {k or '(既定)': refcost_labor(good, v, rp0, ids) for k, v in r0.items()}; c1 = {k or '(既定)': refcost_labor(good, v, rp1, ids) for k, v in r1.items()}
        m0 = statistics.mean(c0.values()); m1 = statistics.mean(c1.values())
        for r in sorted(set(sb) | set(sa)):
            x0, x1 = sb.get(r, 0.0), sa.get(r, 0.0)
            rel = (c1[r] / m1) / (c0[r] / m0) - 1 if r in c0 and r in c1 else 0.0
            hit = ''
            # 向きの止める線：予言の費用の相対の動きが 5% 以上で、基線の割合が 5% 以上の作り方だけ（雑音で向きを読まない）
            if abs(rel) >= 0.05 and x0 >= 0.05 and ((rel < 0 and x1 < x0 * 0.9) or (rel > 0 and x1 > x0 * 1.1)): hit = '目印（向きが予言と逆・記録）'
            stop += bool(hit)
            print(f'{good}\t{y}\t{r}\t基 {x0:.3f}\t腕 {x1:.3f}\t相対の費用 {100*rel:+.1f}%\t{hit or "-"}')
    print(f'\n# 目印の行 {stop}（記録・止める線ではない＝事前登録 追記 3）')
    crude_record(base, arm)

if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'paper': paper(sys.argv[2])
    elif cmd == 'check': check(sys.argv[2], sys.argv[3])
    elif cmd == 'use': use_cmd(sys.argv[2], sys.argv[3], sys.argv[4:] or ['1850', '1880', '1913', '1950'])
    elif cmd == 'gate': gate(sys.argv[2], sys.argv[3], sys.argv[4], len(sys.argv) > 5 and sys.argv[5] == 'old')
