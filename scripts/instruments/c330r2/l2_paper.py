# (2161) c330r2 作り方の量を 0.25 刻みへそろえる線 2〈食と日用品と贅沢品〉の紙の台本と門の台本（SimCore を呼ばない）。
# 設計 D:/PoB_work/spare_1205/root1221_recipestep.md（版 2）の 3-1・3-3・3-11・3-12・3-13・5 節。線 1 の道具 c324rs/l1_paper.py の読み手（load_tree ほか）を使い、表だけ線 2 の物を持つ。
# 使い方（python -I -X utf8）：
#   paper <木>                    … <木> の goods.json と Simulation.cs と係数を読み、PATCH を当てた前と後の参照の値段・製法の順・刻みの走査を書く
#   check <旧の木> <新の木>        … 新の木の量が〈旧の木に PATCH を当てた物〉と全て一致するか（実装と事前登録の一致）
#   use <木> <基線の生> [年...]     … 基線の recipeout の作った量×作り方の量で、使い÷作ったの今と PATCH の後（静的・値段の応えなし）・塩は 0.25 の案も並べる
#   gate <木> <基線の生> <腕の生> [old] … 使い÷作った・作り方の割合を基線と腕の recipeout で読む（全て記録・M と S11 にそのまま掛ける）
import json, re, sys, os, importlib.util, statistics
from collections import defaultdict

HERE = os.path.dirname(os.path.abspath(__file__))
spec = importlib.util.spec_from_file_location('l1', os.path.join(HERE, '..', 'c324rs', 'l1_paper.py'))
l1 = importlib.util.module_from_spec(spec); spec.loader.exec_module(l1)
rpmod = l1.rpmod

# 線 2 の財の集合（試験の写しの元）＝設計 3-3 の財の表 26 財 ＋ 線 2 の代わりの作り方だけが刻みの外の 2 財（砂糖＝甜菜糖・酒＝麦と芋と米の蒸留）。医薬品は生薬の線で済み＝外す。
LINE2 = ['小麦粉','肉','加工肉','干物','缶詰','チーズ','飼料','馬','ワイン','灯油','石鹸','チョコレート','防水布','衣料','高級衣料','家具','高級家具',
         '陶磁器','革','革製品','宝飾','時計','楽器','キニーネ','書籍','新聞','砂糖','酒']
# PATCH：(財, 作り方〔''＝財の表の既定〕, 投入, 旧, 新)。規則＝最も近い 0.25 の倍（0.125 未満は 0.25）・例外は名指し 2 件と順の 1 件（米の蒸留）。
PATCH = [
 ('小麦粉','','麦',1.3,1.25), ('肉','','畜産',2.2,2.25),
 ('加工肉','','肉',0.6,0.5), ('加工肉','','小麦粉',0.2688,0.25), ('加工肉','','塩',0.05,0.125),
 ('干物','','漁獲',2.2,2.25), ('干物','','塩',0.2,0.125),
 ('缶詰','','肉',0.6,0.5), ('缶詰','','錫鉱',0.05,0.25), ('缶詰','','塩',0.2,0.25),
 ('チーズ','','畜産',0.6,0.5), ('飼料','','麦',0.6,0.5), ('馬','','畜産',0.6,0.5), ('馬','','飼料',0.4,0.5),
 ('ワイン','','ガラス',0.2,0.25), ('灯油','','漁獲',0.8,0.75), ('石鹸','','ソーダ灰',0.2434,0.25), ('チョコレート','','砂糖',0.4,0.5),
 ('防水布','','綿布',0.4,0.5), ('衣料','','綿布',0.6,0.5), ('衣料','','染料',0.2,0.25),
 ('高級衣料','','絹織物',0.4,0.5), ('高級衣料','','毛織物',0.3,0.25), ('高級衣料','','毛皮',0.3,0.25),
 ('家具','','製材',0.6,0.5), ('家具','','革',0.3,0.25), ('高級家具','','絹織物',0.3,0.25), ('高級家具','','毛皮',0.2,0.25),
 ('陶磁器','','粘土',0.6,0.5), ('陶磁器','','珪砂',0.3,0.25), ('革','','木',0.15,0.25),
 ('革製品','','毛皮',0.2,0.25), ('革製品','','染料',0.2,0.25),
 ('宝飾','','金',0.3,0.25), ('宝飾','','銀',0.3,0.25), ('宝飾','','ガラス',0.3,0.25),
 ('時計','','金',0.2,0.25), ('時計','','銀',0.2,0.25), ('時計','','機械',0.29,0.25), ('楽器','','象牙',0.3,0.25),
 ('キニーネ','','硫酸',0.3,0.25), ('新聞','','紙',0.6,0.5), ('新聞','','機械',0.036,0.25),
 ('加工肉','冷蔵の加工肉','肉',0.6,0.5), ('加工肉','冷蔵の加工肉','冷蔵庫',0.15,0.25),
 ('缶詰','魚の缶詰','漁獲',0.55,0.5), ('缶詰','魚の缶詰','鉄',0.3,0.25), ('缶詰','魚の缶詰','錫鉱',0.05,0.25), ('缶詰','魚の缶詰','塩',0.2,0.25),
 ('砂糖','甜菜糖','野菜',2.2,2.25), ('砂糖','甜菜糖','石灰石',0.3222,0.25),
 ('石鹸','獣脂石鹸','畜産',1.1,1.0), ('石鹸','獣脂石鹸','ソーダ灰',0.2434,0.25),
 ('衣料','毛織衣料','毛織物',0.7,0.75), ('衣料','毛織衣料','染料',0.2,0.25),
 ('酒','麦の蒸留','麦',0.6,0.5), ('酒','ジャガイモ蒸留酒','ジャガイモ',0.7,0.75), ('酒','米の蒸留','米',0.6,0.75),
 ('飼料','トウモロコシ飼料','トウモロコシ',0.6,0.5),
 ('衣料','亜麻衣料','帆布',0.6,0.5), ('衣料','亜麻衣料','染料',0.2,0.25),
]
# 名指しの 0.125 刻みの値（試験の名指しの表に足す行）：(財, 作り方, 投入, 値, 必要性)
NAMED = [
 ('加工肉','','塩',0.125,'0.25 だと塩の使い÷作ったが 1.5 倍を超える（新しい使いすぎ）'),
 ('干物','','塩',0.125,'0.25 だと塩の使い÷作ったが新しい使いすぎの線に当たる'),
]
# 規則の隣でなく、もう一方の隣を選んだ値（順を保つ）：米の蒸留の米 0.6→0.75（0.5 だとジャガイモ蒸留酒より安くなり順が逆）
ORDER_FIX = [('酒','米の蒸留','米',0.5,0.75)]
NAMED_ALL = l1.NAMED + NAMED

def on_grid(q, good, recipe, inp):
    if q is None or q <= 0: return False
    if abs(q / 0.25 - round(q / 0.25)) < 1e-9: return True
    return any(n[0] == good and n[1] == recipe and n[2] == inp and abs(n[3] - q) < 1e-12 for n in NAMED_ALL)

def rule(q):
    k = q / 0.25
    return max(0.25, round(k) * 0.25)

def apply_patch(goods, alts, patch=PATCH):
    goods = json.loads(json.dumps(goods)); alts = {k: dict(v) for k, v in alts.items()}
    ids = {g['name']: g['id'] for g in goods}; byn = {g['name']: g for g in goods}
    for good, rec, inp, old, new in patch:
        if rec == '':
            row = next(i for i in byn[good]['inputs'] if i['goodId'] == ids[inp])
            assert abs(row['qtyPerOutput'] - old) < 1e-12, (good, inp, row['qtyPerOutput'], old)
            row['qtyPerOutput'] = new
        else:
            d = alts[(good, rec)]; assert abs(d[inp] - old) < 1e-12, (good, rec, inp, d[inp], old)
            d[inp] = new
    return goods, alts

def recipes_of(good, goods, alts): return l1.recipes_of(good, goods, alts)
GROUPS = ['酒','加工肉','缶詰','砂糖','石鹸','衣料','飼料','灯油','キニーネ']

def scan(goods, alts):
    return [(g, r or '既定', i, q) for g in LINE2 for r, v in recipes_of(g, goods, alts).items() for i, q in v.items() if not on_grid(q, g, r, i)]

def paper(tree):
    goods, alts, coef, _ = l1.load_tree(tree)
    ng, na = apply_patch(goods, alts)
    rp0, ids = rpmod.refprices(goods, 'cur'); rp1, _ = rpmod.refprices(ng, 'cur')
    print('## 参照の値段（線 2 だけを入れた前提・旧→新・動きが 0.1% 以上）')
    moved = [(g['name'], rp0[g['id']], rp1[g['id']]) for g in goods if abs(rp1[g['id']] / rp0[g['id']] - 1) >= 1e-3]
    for n, a, b in sorted(moved, key=lambda x: -abs(x[2] / x[1] - 1)): print(f'{n}\t{a:.6f}\t{b:.6f}\t{100*(b/a-1):+.1f}%')
    print(f'# 動く財 {len(moved)}・5% 以上 {sum(abs(b/a-1)>=0.05 for _,a,b in moved)}・10% 以上 {sum(abs(b/a-1)>=0.10 for _,a,b in moved)}')
    print('\n## 製法の順（RefCost＝労働込み・試験と同じ式・安い順）')
    for good in GROUPS:
        r0 = recipes_of(good, goods, alts); r1 = recipes_of(good, ng, na)
        c0 = sorted((l1.refcost_labor(good, v, rp0, ids), k or '既定') for k, v in r0.items())
        c1 = sorted((l1.refcost_labor(good, v, rp1, ids), k or '既定') for k, v in r1.items())
        print(f'{good}\t旧 ' + '・'.join(f'{n} {c:.4f}' for c, n in c0) + '\t新 ' + '・'.join(f'{n} {c:.4f}' for c, n in c1))
    # 順の直しの必要性：米の蒸留を規則どおり 0.5 にした時の酒の順
    rp = [(g, r, i, o, (0.5 if (g, r, i) == ('酒', '米の蒸留', '米') else n)) for g, r, i, o, n in PATCH]
    ng2, na2 = apply_patch(goods, alts, rp); rp2, _ = rpmod.refprices(ng2, 'cur')
    c2 = sorted((l1.refcost_labor('酒', v, rp2, ids), k or '既定') for k, v in recipes_of('酒', ng2, na2).items())
    print('酒（米の蒸留を規則どおり 0.5 にした時）\t' + '・'.join(f'{n} {c:.4f}' for c, n in c2))
    print('\n## 刻みの走査（線 2 の財の作り手・労働の 3 種を除く）')
    for lab, gs, al in (('旧', goods, alts), ('新', ng, na)):
        bad = scan(gs, al)
        print(f'{lab}：刻みの外 {len(bad)} 件' + ('' if lab == '新' else '（例 ' + '・'.join(f'{a}{b}{c}{d}' for a, b, c, d in bad[:5]) + '）'))
    print('\n## 規則と PATCH の照合（規則の値と違う行＝名指しか順の直し）')
    for g, r, i, o, n in PATCH:
        if abs(rule(o) - n) > 1e-12: print(f'{g}\t{r or "既定"}\t{i}\t{o}\t規則 {rule(o)}\tPATCH {n}')
    print(f'\n# PATCH の行 {len(PATCH)}（既定 {sum(1 for p in PATCH if p[1]=="")}・代わり {sum(1 for p in PATCH if p[1]!="")}）・名指し {len(NAMED)}（線 1 と合わせて {len(NAMED_ALL)}）・順の直し {len(ORDER_FIX)}')

def check(old, new):
    g0, a0, _, _ = l1.load_tree(old); g1, a1, _, _ = l1.load_tree(new)
    pg, pa = apply_patch(g0, a0)
    diff = []
    d1, dp = l1.defaults(g1), l1.defaults(pg)
    for n in dp:
        if dp[n] != d1.get(n): diff.append(('goods.json', n, dp[n], d1.get(n)))
    pa = {k: v for k, v in pa.items() if v}; a1 = {k: v for k, v in a1.items() if v}
    for k in set(pa) | set(a1):
        if pa.get(k) != a1.get(k): diff.append(('代わり', k, pa.get(k), a1.get(k)))
    for d in diff: print('不一致', d)
    print(f'不一致 {len(diff)} 件・新の木の線 2 の刻みの外 {len(scan(g1, a1))} 件')

def use_cmd(tree, raw, years):
    goods, alts, coef, _ = l1.load_tree(tree); ng, na = apply_patch(goods, alts)
    alt_salt = [(g, r, i, o, (0.25 if i == '塩' and g in ('加工肉', '干物') else n)) for g, r, i, o, n in PATCH]
    sg, sa = apply_patch(goods, alts, alt_salt)
    ro = l1.recipeout(raw, set(years))
    r0 = l1.ratios(l1.use_ratio(goods, alts, coef, ro, years)); r1 = l1.ratios(l1.use_ratio(ng, na, coef, ro, years))
    r2 = l1.ratios(l1.use_ratio(sg, sa, coef, ro, years))
    touched = sorted({p[2] for p in PATCH})
    print('年\t投入の財\t今の使い÷作った\tPATCH の後\t後÷今\t塩 0.25 の案（種の中央・静的）')
    for y in years:
        for n in touched:
            a, b, c = r0.get((y, n)), r1.get((y, n)), r2.get((y, n))
            if a is None or b is None: print(f'{y}\t{n}\t{a}\t{b}\t比なし'); continue
            print(f'{y}\t{n}\t{a:.3f}\t{b:.3f}\t{b/a if a>0 else float("nan"):.3f}\t{c:.3f}')

SHARE_GROUPS = {'酒': '1913', '加工肉': '1913', '缶詰': '1913', '砂糖': '1913', '石鹸': '1913', '衣料': '1913', '飼料': '1913', '灯油': '1913'}
def gate(tree, base, arm, arm_old=False):
    # 全て記録（事前登録 m2161 の 2 節と 5 節＝止める線は合流の M と S11 の head の標準の線だけ）。tree＝旧の木（PATCH の元）。
    goods, alts, coef, _ = l1.load_tree(tree); ng, na = apply_patch(goods, alts)
    years = ['1850', '1880', '1913', '1950']
    rb, ra = l1.recipeout(base, set(years)), l1.recipeout(arm, set(years))
    b = l1.ratios(l1.use_ratio(goods, alts, coef, rb, years))
    a = l1.ratios(l1.use_ratio(goods, alts, coef, ra, years) if arm_old else l1.use_ratio(ng, na, coef, ra, years))
    pred = l1.ratios(l1.use_ratio(ng, na, coef, rb, years))
    mark = 0
    print('## 使い÷作った（1913 年・種の中央・記録）')
    for n in sorted({p[2] for p in PATCH}):
        y = '1913'
        x0, x1, xp = b.get((y, n)), a.get((y, n)), pred.get((y, n))
        if x0 is None or x1 is None or x0 <= 0: print(f'{n}\t{y}\t基 {x0}\t腕 {x1}\t比なし（作った量 0）'); continue
        k = x1 / x0; dirp = (xp or x0) - x0; hit = ''
        if (k > 1.5 and dirp <= 0) or (k < 2 / 3 and dirp >= 0): hit = '目印（1.5 倍か 3 分の 2 を越え予言の向きと違う）'
        if x0 <= 1.1 and x1 > 1.25: hit += '目印（基線 1.1 以下から 1.25 超）'
        mark += bool(hit)
        print(f'{n}\t{y}\t基 {x0:.3f}\t腕 {x1:.3f}\t腕÷基 {k:.3f}\t予言 {xp:.3f}\t{hit or "-"}')
    for y in ('1850', '1880'):
        print(f'# {y} 年：' + '・'.join(f'{n} {b.get((y,n)) or 0:.2f}→{a.get((y,n)) or 0:.2f}' for n in sorted({p[2] for p in PATCH})))
    print('\n## 作り方の割合（種の中央・予言の向きは RefCost の相対の動き・記録）')
    rp0, ids = rpmod.refprices(goods, 'cur'); rp1, _ = rpmod.refprices(ng, 'cur')
    for good, y in SHARE_GROUPS.items():
        sb, sa = l1.shares(rb, good, y), l1.shares(ra, good, y)
        r0 = recipes_of(good, goods, alts); r1 = recipes_of(good, ng, na)
        if not sb: print(f'{good}\t{y}\t基線の作った量 0＝比なし'); continue
        c0 = {k or '(既定)': l1.refcost_labor(good, v, rp0, ids) for k, v in r0.items()}; c1 = {k or '(既定)': l1.refcost_labor(good, v, rp1, ids) for k, v in r1.items()}
        m0 = statistics.mean(c0.values()); m1 = statistics.mean(c1.values())
        for r in sorted(set(sb) | set(sa)):
            x0, x1 = sb.get(r, 0.0), sa.get(r, 0.0)
            rel = (c1[r] / m1) / (c0[r] / m0) - 1 if r in c0 and r in c1 else 0.0
            hit = ''
            if abs(rel) >= 0.05 and x0 >= 0.05 and ((rel < 0 and x1 < x0 * 0.9) or (rel > 0 and x1 > x0 * 1.1)): hit = '目印（向きが予言と逆）'
            mark += bool(hit)
            print(f'{good}\t{y}\t{r}\t基 {x0:.3f}\t腕 {x1:.3f}\t相対の費用 {100*rel:+.1f}%\t{hit or "-"}')
    print(f'\n# 目印の行 {mark}（記録・止める線ではない）')

if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'paper': paper(sys.argv[2])
    elif cmd == 'check': check(sys.argv[2], sys.argv[3])
    elif cmd == 'use': use_cmd(sys.argv[2], sys.argv[3], sys.argv[4:] or ['1850', '1880', '1913', '1950'])
    elif cmd == 'gate': gate(sys.argv[2], sys.argv[3], sys.argv[4], len(sys.argv) > 5 and sys.argv[5] == 'old')
