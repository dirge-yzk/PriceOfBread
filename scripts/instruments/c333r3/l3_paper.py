# (2173) c333r3 作り方の量を 0.25 刻みへそろえる線 3〈乗り物・電機〉の紙の台本と門の台本（SimCore を呼ばない）。
# 設計 D:/PoB_work/spare_1205/root1221_recipestep.md（版 2）の 3-1・3-2（案 1＝小銃と火砲の既定は据え置き）・3-3・3-8・3-11・3-12。
# 線 1 の道具 c324rs/l1_paper.py の読み手（load_tree ほか）と線 2 の c330r2/l2_paper.py の名指しの表を使い、表だけ線 3 の物を持つ。
# 使い方（python -I -X utf8）：
#   paper <木>                     … PATCH を当てた前と後の参照の値段・小銃と火砲の作り方の順・全ての財の刻みの走査・試験の表との照合
#   check <旧の木> <新の木>         … 新の木の量が〈旧の木に PATCH を当てた物〉と全て一致するか（実装と事前登録の一致）＋全ての財の刻みの外の数
#   use <木> <基線の生> [年...]      … 基線の recipeout の作った量×作り方の量で、使い÷作ったの今と PATCH の後（静的・値段の応えなし）
#   gate <旧の木> <基線の生> <腕の生> … 事前登録 5 節の止める線（使い÷作った・作り方の割合の向き）と種ごとの値（統計の物差し）を基線と腕の recipeout で読む
import json, re, sys, os, importlib.util, statistics, math
from collections import defaultdict

HERE = os.path.dirname(os.path.abspath(__file__))
def _load(name, rel):
    spec = importlib.util.spec_from_file_location(name, os.path.join(HERE, '..', rel))
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m); return m
l1 = _load('l1', os.path.join('c324rs', 'l1_paper.py'))
l2 = _load('l2', os.path.join('c330r2', 'l2_paper.py'))
rpmod = l1.rpmod

# 線 3 の財の集合（設計 3-3 の財の表 13 財 ＋ 代わりの作り方だけが刻みの外の 2 財＝小銃〈マスケット〉・火砲〈鋳鉄砲〉）
LINE3 = ['弾薬','汽船','機関車','機関銃','戦車','弩級戦艦','軍用機','自動車','自転車','化学兵器','電化製品','ラジオ','冷蔵庫','小銃','火砲']
# 走査から名指しで外す作り方（設計 3-2 の案 1＝構築の時に係数 k で割る既定〈後装銃・鋼の砲〉は据え置き）
WEAPON_KEEP = {('小銃', ''), ('火砲', '')}
# PATCH：(財, 作り方〔''＝財の表の既定〕, 投入, 旧, 新)。規則＝最も近い 0.25 の倍（0.125 未満は 0.25）。例外（名指し・順の直し）は無い。
PATCH = [
 ('弾薬','','火薬',0.6,0.5), ('弾薬','','鉛',0.3,0.25), ('弾薬','','銅',0.2,0.25),
 ('汽船','','蒸気機関',0.6,0.5), ('汽船','','製材',0.6,0.5),
 ('機関車','','蒸気機関',0.6,0.5),
 ('機関銃','','機械',0.645,0.75),
 ('戦車','','内燃機関',0.6,0.5), ('戦車','','火砲',0.4,0.5),
 ('弩級戦艦','','機械',0.537,0.5),
 ('軍用機','','内燃機関',0.567,0.5), ('軍用機','','製材',0.284,0.25), ('軍用機','','防水布',0.189,0.25), ('軍用機','','機関銃',0.123,0.25),
 ('自動車','','内燃機関',0.6,0.5), ('自動車','','鋼',0.4,0.5), ('自動車','','ゴム',0.2,0.25),
 ('自転車','','ゴム',0.3,0.25), ('自転車','','機械',0.218,0.25),
 ('化学兵器','','塩',0.7,0.75), ('化学兵器','','電力',0.2025,0.25), ('化学兵器','','硝石',0.2,0.25),
 ('電化製品','','機械',0.363,0.25), ('電化製品','','銅',0.3,0.25),
 ('ラジオ','','電化製品',0.6,0.5), ('ラジオ','','機械',0.145,0.25),
 ('冷蔵庫','','機械',0.43,0.5), ('冷蔵庫','','石炭',0.6444,0.75),
 ('小銃','マスケット','製材',0.4,0.5),
 ('火砲','鋳鉄砲','鉄',1.3,1.25), ('火砲','鋳鉄砲','製材',0.3,0.25),
]
NAMED_ALL = l2.NAMED_ALL   # 線 1 の 9 行＋線 2 の 2 行（線 3 は足さない）

def on_grid(q, good, recipe, inp):
    if q is None or q <= 0: return False
    if abs(q / 0.25 - round(q / 0.25)) < 1e-9: return True
    return any(n[0] == good and n[1] == recipe and n[2] == inp and abs(n[3] - q) < 1e-12 for n in NAMED_ALL)

def rule(q): return max(0.25, round(q / 0.25) * 0.25)

def apply_patch(goods, alts, patch=PATCH): return l2.apply_patch(goods, alts, patch)

def scan_all(goods, alts):
    # 試験 R1・R2 と同じ母集合：役務の財（労働の 3 種を含む）と労働の投入と小銃・火砲の既定を外し、全ての財の全ての作り方を歩く
    tier = {g['name']: g.get('tier') for g in goods}
    bad = []
    for g in tier:
        if tier[g] == 'Service': continue
        for r, v in l1.recipes_of(g, goods, alts).items():
            if (g, r) in WEAPON_KEEP: continue
            for i, q in v.items():
                if i in l1.LABORS or q is None: continue
                if not on_grid(q, g, r, i): bad.append((g, r or '既定', i, q))
    return bad

def weapon_costs(goods, alts, coef, rp, ids):
    # 世界の作り手と同じ基準：既定は構築の時に投入を k で割る（ToWeaponStrength）＝付加価値 0.06＋(労働込みの投入の和)÷k
    out = {}
    for good, k in (('小銃', coef.get('WeaponStrengthRifle', 1.0)), ('火砲', coef.get('WeaponStrengthArtillery', 1.0))):
        d = {}
        for r, v in l1.recipes_of(good, goods, alts).items():
            c = l1.refcost_labor(good, v, rp, ids)
            d[r or '既定'] = 0.06 + (c - 0.06) / k if r == '' else c
        out[good] = d
    return out

def test_table(tree):
    p = os.path.join(tree, 'PriceOfBread.Tests', 'SulfuricAcidSodaAshTests.cs')
    if not os.path.exists(p): return {}
    return {a: float(b) for a, b in re.findall(r'\("([^"]+)", ([0-9.]+)\)', open(p, encoding='utf-8-sig').read())}

def paper(tree):
    goods, alts, coef, _ = l1.load_tree(tree)
    ng, na = apply_patch(goods, alts)
    rp0, ids = rpmod.refprices(goods, 'cur'); rp1, _ = rpmod.refprices(ng, 'cur')
    tab = test_table(tree)
    miss = [(n, v, rp0[ids[n]]) for n, v in tab.items() if n in ids and abs(rp0[ids[n]] - v) > 5e-7]
    print(f'## 道具の確かめ：今の木の道具の値と試験の表（{len(tab)} 行）の不一致 {len(miss)} 件' + ('' if not miss else '：' + '・'.join(f'{a} 表 {b} 道具 {c:.6f}' for a, b, c in miss[:8])))
    print('\n## 参照の値段（線 3 だけを入れた前提・旧→新・動きが 0.1% 以上）')
    moved = [(g['name'], rp0[g['id']], rp1[g['id']]) for g in goods if abs(rp1[g['id']] / rp0[g['id']] - 1) >= 1e-3]
    for n, a, b in sorted(moved, key=lambda x: -abs(x[2] / x[1] - 1)): print(f'{n}\t{a:.6f}\t{b:.6f}\t{100*(b/a-1):+.1f}%')
    print(f'# 動く財 {len(moved)}・5% 以上 {sum(abs(b/a-1)>=0.05 for _,a,b in moved)}・10% 以上 {sum(abs(b/a-1)>=0.10 for _,a,b in moved)}')
    print('\n## 試験の表に書く新しい値（6 桁・表にある財で動く物）')
    for n, a, b in moved:
        if n in tab: print(f'("{n}", {b:.6f}),\t旧 {tab[n]:.6f}')
    print('\n## 小銃と火砲の作り方の順（世界の作り手と同じ基準＝既定は投入を k で割る・労働込み・安い順）')
    w0 = weapon_costs(goods, alts, coef, rp0, ids); w1 = weapon_costs(ng, na, coef, rp1, ids)
    for good in w0:
        print(f'{good}\t旧 ' + '・'.join(f'{n} {c:.4f}' for c, n in sorted((c, n) for n, c in w0[good].items())) +
              '\t新 ' + '・'.join(f'{n} {c:.4f}' for c, n in sorted((c, n) for n, c in w1[good].items())))
    print('\n## 刻みの走査（全ての財・役務と労働の 3 種と小銃と火砲の既定を外す＝試験 R1・R2 の母集合）')
    b0, b1 = scan_all(goods, alts), scan_all(ng, na)
    print(f'旧：刻みの外 {len(b0)} 件（線 3 の財 {sum(1 for x in b0 if x[0] in LINE3)}・その他 {sum(1 for x in b0 if x[0] not in LINE3)}）')
    for x in b0:
        if x[0] not in LINE3: print('  線 3 の外：', *x)
    print(f'新：刻みの外 {len(b1)} 件' + ('' if not b1 else '：' + '・'.join(map(str, b1))))
    print('\n## 規則と PATCH の照合（規則の値と違う行）')
    nd = [p for p in PATCH if abs(rule(p[3]) - p[4]) > 1e-12]
    for p in nd: print(*p, sep='\t')
    print(f'# PATCH の行 {len(PATCH)}（既定 {sum(1 for p in PATCH if p[1]=="")}・代わり {sum(1 for p in PATCH if p[1]!="")}）・規則と違う行 {len(nd)}・名指し 0（線 1・2 と合わせて {len(NAMED_ALL)}）')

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
    cat = open(os.path.join(new, 'PriceOfBread.SimCore', 'Catalog.cs'), encoding='utf-8-sig').read()
    for d in diff: print('不一致', d)
    print(f'不一致 {len(diff)} 件・新の木の全ての財の刻みの外 {len(scan_all(g1, a1))} 件')

def use_cmd(tree, raw, years, tin=False):
    goods, alts, coef, _ = l1.load_tree(tree); ng, na = apply_patch(goods, alts)
    ro = l1.recipeout(raw, set(years))
    r0 = l1.ratios(l1.use_ratio(goods, alts, coef, ro, years)); r1 = l1.ratios(l1.use_ratio(ng, na, coef, ro, years))
    touched = sorted({p[2] for p in PATCH})
    print('年\t投入の財\t今の使い÷作った\tPATCH の後\t後÷今（種の中央・静的）')
    for y in years:
        for n in touched:
            a, b = r0.get((y, n)), r1.get((y, n))
            if a is None or b is None: print(f'{y}\t{n}\t{a}\t{b}\t比なし'); continue
            print(f'{y}\t{n}\t{a:.3f}\t{b:.3f}\t{b/a if a>0 else float("nan"):.3f}')
    # 缶詰の錫鉱（作者の答え ②〈線 3 で扱う〉）：今の 0.25 と、名指しの 0.125 の案（缶詰と魚の缶詰の両方）
    tp = [('缶詰', '', '錫鉱', 0.25, 0.125), ('缶詰', '魚の缶詰', '錫鉱', 0.25, 0.125)]
    tg, ta = l2.apply_patch(goods, alts, tp)
    rt = l1.ratios(l1.use_ratio(tg, ta, coef, ro, years))
    print('# 錫鉱の使い÷作った（今 0.25 → 0.125 の案）：' + '・'.join(f'{y} {r0.get((y,"錫鉱"))}→{rt.get((y,"錫鉱"))}' for y in years))

SHARE_GROUPS = {'小銃': '1913', '火砲': '1913'}
T975 = {9: 2.262, 18: 2.101}
def per_seed(res, key):
    return [u / m if m > 1e-9 else None for u, m in res.get(key, [])]

def gate(tree, base, arm, arm_old=False):
    # 止める線（事前登録 5 節）：S1 使い÷作ったの向きの外れ・S2 新しい使いすぎ・S3 作り方の割合の向きの外れ。tree＝旧の木（PATCH の元）。
    goods, alts, coef, _ = l1.load_tree(tree); ng, na = apply_patch(goods, alts)
    years = ['1850', '1880', '1913', '1950']
    rb, ra = l1.recipeout(base, set(years)), l1.recipeout(arm, set(years))
    ub = l1.use_ratio(goods, alts, coef, rb, years)
    ua = l1.use_ratio(goods, alts, coef, ra, years) if arm_old else l1.use_ratio(ng, na, coef, ra, years)
    b, a = l1.ratios(ub), l1.ratios(ua)
    pred = l1.ratios(l1.use_ratio(ng, na, coef, rb, years))
    stop = 0
    print('## 使い÷作った（1913 年・種の中央）と種ごとの値（統計の物差し 一・二：基線の組の揺れから見分けられる最小の変化＝t×√2×標準偏差÷√種の数）')
    for n in sorted({p[2] for p in PATCH}):
        y = '1913'
        x0, x1, xp = b.get((y, n)), a.get((y, n)), pred.get((y, n))
        sb = [v for v in per_seed(ub, (y, n)) if v is not None]; sa = [v for v in per_seed(ua, (y, n)) if v is not None]
        mdc = (T975.get(2 * len(sb) - 2, 2.1) * math.sqrt(2) * statistics.stdev(sb) / math.sqrt(len(sb))) if len(sb) >= 2 else float('nan')
        if x0 is None or x1 is None or x0 <= 0: print(f'{n}\t{y}\t基 {x0}\t腕 {x1}\t比なし（作った量 0）＝判定しない'); continue
        k = x1 / x0; dirp = (xp or x0) - x0; hit = ''
        # 統計の物差し 一：組の平均の差を組の中の揺れの誤差の幅（両側 5%）で読む＝差が幅の内なら当たりにしない（同じ番号の種を対にしない）
        sig = len(sb) >= 2 and len(sa) >= 2 and abs(statistics.mean(sa) - statistics.mean(sb)) > T975.get(len(sb) + len(sa) - 2, 2.1) * math.sqrt(statistics.variance(sb) / len(sb) + statistics.variance(sa) / len(sa))
        # 追記 2：平均の差の向きが中央値の倍率 k の向きと同じ時だけ当たり（反証役の低・腕の前）
        md = (statistics.mean(sa) - statistics.mean(sb)) if sig else 0.0
        if sig and ((k > 1.5 and dirp <= 0 and md > 0) or (k < 2 / 3 and dirp >= 0 and md < 0)): hit = 'S1（1.5 倍か 3 分の 2 を越え予言の向きと違う）'
        if sig and md > 0 and x0 <= 1.1 and x1 > 1.25: hit += 'S2（基線 1.1 以下から 1.25 超）'
        stop += bool(hit)
        print(f'{n}\t{y}\t基 {x0:.3f}\t腕 {x1:.3f}\t腕÷基 {k:.3f}\t予言 {xp:.3f}\t最小の変化 {mdc:.3f}（基の {mdc/x0:.0%}）\t差が幅の外 {"はい" if sig else "いいえ"}\t{hit or "-"}')
        print(f'  種ごと 基 ' + ' '.join(f'{v:.3f}' for v in sb) + ' ｜ 腕 ' + ' '.join(f'{v:.3f}' for v in sa))
    for y in ('1850', '1880'):
        print(f'# {y} 年（記録）：' + '・'.join(f'{n} {b.get((y,n)) or 0:.2f}→{a.get((y,n)) or 0:.2f}' for n in sorted({p[2] for p in PATCH})))
    print('\n## 作り方の割合（1913 年・種の中央・予言の向きは世界の作り手と同じ基準の費用の相対の動き）')
    rp0, ids = rpmod.refprices(goods, 'cur'); rp1, _ = rpmod.refprices(ng, 'cur')
    w0 = weapon_costs(goods, alts, coef, rp0, ids); w1 = weapon_costs(ng, na, coef, rp1, ids)
    for good, y in SHARE_GROUPS.items():
        sb, sa = l1.shares(rb, good, y), l1.shares(ra, good, y)
        if not sb: print(f'{good}\t{y}\t基線の作った量 0＝比なし'); continue
        c0 = {('(既定)' if k == '既定' else k): v for k, v in w0[good].items()}; c1 = {('(既定)' if k == '既定' else k): v for k, v in w1[good].items()}
        m0 = statistics.mean(c0.values()); m1 = statistics.mean(c1.values())
        for r in sorted(set(sb) | set(sa)):
            x0, x1 = sb.get(r, 0.0), sa.get(r, 0.0)
            rel = (c1[r] / m1) / (c0[r] / m0) - 1 if r in c0 and r in c1 else 0.0
            hit = ''
            if abs(rel) >= 0.05 and x0 >= 0.05 and ((rel < 0 and x1 < x0 * 0.9) or (rel > 0 and x1 > x0 * 1.1)): hit = 'S3（向きが予言と逆）'
            stop += bool(hit)
            print(f'{good}\t{y}\t{r}\t基 {x0:.3f}\t腕 {x1:.3f}\t相対の費用 {100*rel:+.1f}%\t{hit or "-"}')
    print(f'\n# 止める線 S1〜S3 の当たり {stop}')

if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'paper': paper(sys.argv[2])
    elif cmd == 'check': check(sys.argv[2], sys.argv[3])
    elif cmd == 'use': use_cmd(sys.argv[2], sys.argv[3], sys.argv[4:] or ['1850', '1880', '1913', '1950'])
    elif cmd == 'gate': gate(sys.argv[2], sys.argv[3], sys.argv[4], len(sys.argv) > 5 and sys.argv[5] == 'old')
