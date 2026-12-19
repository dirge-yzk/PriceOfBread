# (2068) c305rp 紙の台本：ぼろ布製紙の投入を麻だけにする線の読み（記録と止める線の一部）。
# 使い方: python -I -X utf8 paper_read.py <出力> <基線の生 ins> <種の起点> <種の数> [<腕の生 ins>]
#   腕の生を省くと基線だけの量を書く（事前登録の前の読み）。腕を渡すと同じ数え方で 腕÷基線 を並べる。
# 読む表: nationgood_s<種>.tsv（年・国・財ごとの産出・需要・在庫・値段）と recipeout_s<種>.tsv（作り方ごとの産出と能力）。
# エンジンの関数は呼ばない（表を自分で読む）。値は種の平均（非有限は数から外し、外した数を書く）。
import sys, os, math, csv
OUT, BASE, S0, NS = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
ARM = sys.argv[5] if len(sys.argv) > 5 else None
SEEDS = list(range(S0, S0 + NS))
NATIONS = ['フランス', 'イギリス', '日本', '清', 'ロシア', 'プロイセン', 'アメリカ']
# 読む財の名（番号でなく名で書く＝GoodIdGuardTests の Python の走査は〈GOODS = 〉の名の変数を財の表の直書きとして数える・(2068) 後半で名を替えた）
READ_NAMES = ['麻', '綿布', '紙', '帆布', '帆船', '軍艦', '書籍']
YEARS = ['1790', '1800', '1850']
NAVAL = ['帆布', '帆船', '軍艦']
# 追記 2（反証役の指摘の 1 つ目）：桁の判定は麻と紙を足した 5 財・種ごと・nationgood の全ての年で値段の比（腕÷基線・同じ種）の最大と最小を数える＝記録（採否に使わない・事前登録 m2068 の追記 2）。
JUDGE = ['麻', '紙', '帆布', '帆船', '軍艦']

def fl(x):
    try:
        v = float(x)
        return v
    except Exception:
        return float('nan')

def load(root):
    ng = {}; ro = {}; bad = 0
    for s in SEEDS:
        p = os.path.join(root, f'nationgood_s{s}.tsv')
        with open(p, encoding='utf-8', newline='') as f:
            for row in csv.DictReader(f, delimiter='\t'):
                if row['year'] not in YEARS or row['nation'] not in NATIONS or row['good'] not in READ_NAMES: continue
                for k in ('producedQty', 'demandQty', 'stockQty', 'priceMeanGold', 'shortageQty'):
                    v = fl(row[k])
                    if not math.isfinite(v): bad += 1; continue
                    ng.setdefault((row['year'], row['nation'], row['good'], k), []).append(v)
        p = os.path.join(root, f'recipeout_s{s}.tsv')
        with open(p, encoding='utf-8', newline='') as f:
            for row in csv.DictReader(f, delimiter='\t'):
                if row['year'] not in YEARS or row['nation'] not in NATIONS or row['good'] != '紙': continue
                for k in ('outputSum', 'capacitySum'):
                    v = fl(row[k])
                    if not math.isfinite(v): bad += 1; continue
                    ro.setdefault((row['year'], row['nation'], row['recipe'], k), []).append(v)
    return ng, ro, bad

def mean(d, key):
    v = d.get(key)
    return sum(v) / len(v) if v else float('nan')

def load_price(root):
    pr = {}
    for s in SEEDS:
        p = os.path.join(root, f'nationgood_s{s}.tsv')
        with open(p, encoding='utf-8', newline='') as f:
            for row in csv.DictReader(f, delimiter='\t'):
                if row['nation'] not in NATIONS or row['good'] not in JUDGE: continue
                v = fl(row['priceMeanGold'])
                if math.isfinite(v) and v > 0: pr[(s, row['year'], row['nation'], row['good'])] = v
    return pr

b_ng, b_ro, b_bad = load(BASE)
lines = [f'# 紙の台本 c305rp・基線 {BASE}・種 {SEEDS[0]}〜{SEEDS[-1]}・基線の非有限 {b_bad}']
if ARM:
    a_ng, a_ro, a_bad = load(ARM)
    lines.append(f'# 腕 {ARM}・腕の非有限 {a_bad}')
lines.append('年\t国\t財\t産出\t需要\t在庫\t値段' + ('\t産出の比\t需要の比\t在庫の比\t値段の比' if ARM else ''))
flag10 = []
for y in YEARS:
    for n in NATIONS:
        for g in READ_NAMES:
            vals = [mean(b_ng, (y, n, g, k)) for k in ('producedQty', 'demandQty', 'stockQty', 'priceMeanGold')]
            ln = f'{y}\t{n}\t{g}\t' + '\t'.join(f'{v:.4g}' for v in vals)
            if ARM:
                av = [mean(a_ng, (y, n, g, k)) for k in ('producedQty', 'demandQty', 'stockQty', 'priceMeanGold')]
                rs = [(a / b if b and math.isfinite(a) and math.isfinite(b) else float('nan')) for a, b in zip(av, vals)]
                ln += '\t' + '\t'.join(f'{r:.4g}' for r in rs)
                if g in NAVAL and math.isfinite(rs[3]) and (rs[3] > 10 or rs[3] < 0.1): flag10.append(f'{y} {n} {g} 値段の比 {rs[3]:.4g}')
            lines.append(ln)
lines.append('# 紙の作り方ごとの産出と能力（種の平均）')
for y in YEARS:
    for n in NATIONS:
        for rc in ('(既定)', 'ぼろ布製紙'):
            o = mean(b_ro, (y, n, rc, 'outputSum')); c = mean(b_ro, (y, n, rc, 'capacitySum'))
            ln = f'{y}\t{n}\t{rc}\t産出 {o:.4g}\t能力 {c:.4g}'
            if ARM:
                ao = mean(a_ro, (y, n, rc, 'outputSum'))
                ln += f'\t腕の産出 {ao:.4g}\t比 {(ao / o if o else float("nan")):.4g}'
            lines.append(ln)
# 麻の足りの読み（基線だけ）：投入を麻 1.0 にした時に紙が足す麻＝0.4×紙の需要（紙が全て ぼろ布製紙 の年）
lines.append('# 麻の足りの読み：足す麻＝0.4×紙の需要・余り＝麻の産出＋在庫−麻の需要−足す麻（種の平均・年の量）')
for y in YEARS[:2]:
    for n in NATIONS:
        hp, hd, hs = (mean(b_ng, (y, n, '麻', k)) for k in ('producedQty', 'demandQty', 'stockQty'))
        pd = mean(b_ng, (y, n, '紙', 'demandQty'))
        add = 0.4 * pd
        lines.append(f'{y}\t{n}\t麻の産出 {hp:.4g}\t麻の需要 {hd:.4g}\t麻の在庫 {hs:.4g}\t紙の需要 {pd:.4g}\t足す麻 {add:.4g}\t足す麻÷麻の需要 {(add / hd if hd else float("nan")):.3g}\t余り {hp + hs - hd - add:.4g}')
if ARM:
    bp, ap = load_price(BASE), load_price(ARM)
    lines.append('# 追記 2：種ごと・全ての年の値段の比（腕÷基線・同じ種・同じ年）の最大と最小（国×財・記録）')
    lines.append('国\t財\t比べた行\t最大\t最大の種と年\t最小\t最小の種と年\t10 倍超か 1/10 未満の行')
    flag_seed = []
    for n in NATIONS:
        for g in JUDGE:
            rs = [(ap[k] / bp[k], k[0], k[1]) for k in bp if k[2] == n and k[3] == g and k in ap]
            if not rs: lines.append(f'{n}\t{g}\t0'); continue
            mx = max(rs); mn = min(rs); out = [r for r in rs if r[0] > 10 or r[0] < 0.1]
            lines.append(f'{n}\t{g}\t{len(rs)}\t{mx[0]:.4g}\ts{mx[1]} {mx[2]}\t{mn[0]:.4g}\ts{mn[1]} {mn[2]}\t{len(out)}')
            flag_seed += [f'{n} {g} s{r[1]} {r[2]} {r[0]:.4g}' for r in out]
    lines.append('# 史実の桁の線・種の平均（帆布と海軍の財・1790/1800/1850）：' + ('なし' if not flag10 else '・'.join(flag10)))
    lines.append(f'# 史実の桁の線・種ごと全ての年（麻・紙・帆布・帆船・軍艦）：{len(flag_seed)} 行' + ('' if not flag_seed else '：' + '・'.join(flag_seed[:40])))
else:
    lines.append('# 腕なし')
with open(OUT, 'wb') as f:
    f.write(('\n'.join(lines) + '\n').encode('utf-8'))
print(OUT, len(lines))
