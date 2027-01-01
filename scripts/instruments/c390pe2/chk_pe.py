# (2439) 腕 Z の検算の台本（--rewritten-tables priceelas_s@scripts/instruments/c390pe2/chk_pe.py）：線 c390pe2 の宣言〈食の層の〈縛られた〉と〈角〉の数え方を替える＝変わってよいのは食の財の行の hhElasW・hhCornerVal・hhFoodNoTVal の 3 列だけ〉を確かめる。
#   python -I -X utf8 chk_pe.py <基準の priceelas_s> <腕の priceelas_s>    合えば 0（1 行の要約）・合わなければ 1・台本が壊れて落ちたら 2
#   python -I -X utf8 chk_pe.py --selftest <基準の priceelas_s>   壊した写しで外れる事の自己試験
# 検算：見出しが同じ・行の数と順が同じ・3 列の外は字で一致（hhVal も）。必ず同じになる量＝食でない財の行と hhVal が 0 の行は 3 列も字で一致。
#   食の行は hhCornerVal と hhFoodNoTVal が 0 以上で足して hhVal を超えない・hhElasW は有限。3 列のどれかが違う行が 1 つ以上（数え方が働いた）。
import sys, json, os, math, tempfile
def rd(p):
    L = [l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8-sig') if l.strip()]; return L[0], L[1:]
class Bad(Exception): pass
def foods():
    here = os.path.dirname(os.path.abspath(__file__)); root = os.path.normpath(os.path.join(here, '..', '..', '..'))
    return {g['name'] for g in json.load(open(os.path.join(root, 'PriceOfBread.SimCore', 'goods.json'), encoding='utf-8-sig')) if g.get('nutrition', -1) > 0}
def check(pb, pa):
    food = foods(); (h, b), (k, a) = rd(pb), rd(pa)
    if k != h: raise Bad('見出しが違う')
    if len(b) != len(a): raise Bad(f'行の数 {len(b)}→{len(a)}')
    iv, ie, ic, it = h.index('hhVal'), h.index('hhElasW'), h.index('hhCornerVal'), h.index('hhFoodNoTVal'); three = (ie, ic, it)
    same = 0; cnt = {'elas': 0, 'corner': 0, 'noT': 0}; moved = 0; sc0 = sc1 = 0.0
    for x, y in zip(b, a):
        key = '・'.join(x[:3])
        if len(x) != len(h) or len(y) != len(h): raise Bad('列の数 ' + key)
        for i in range(len(h)):
            if i not in three and x[i] != y[i]: raise Bad(f'{h[i]} が違う ' + key)
        diff = [i for i in three if x[i] != y[i]]
        if x[2] not in food or float(x[iv]) == 0:
            same += 1
            if diff: raise Bad('食でない行か額 0 の行の 3 列が違う ' + key)
            continue
        v, ev, cv, nt = float(y[iv]), float(y[ie]), float(y[ic]), float(y[it])
        if not math.isfinite(ev): raise Bad('hhElasW が有限でない ' + key)
        if not (cv >= 0 and nt >= 0): raise Bad('hhCornerVal か hhFoodNoTVal が負か数でない ' + key)
        if cv + nt > v * (1 + 1e-9) + 1e-9: raise Bad('hhCornerVal＋hhFoodNoTVal が hhVal を超えた ' + key)
        sc0 += float(x[ic]); sc1 += cv
        if diff: moved += 1
        for n, i in (('elas', ie), ('corner', ic), ('noT', it)):
            if x[i] != y[i]: cnt[n] += 1
    if not same: raise Bad('必ず同じになる行が 1 つも無い（材料が無い）')
    if not moved: raise Bad('3 列が変わった行が 1 つも無い（数え方が働いていない）')
    return f'行 {len(b)}・必ず同じ行 {same}（食でないか額 0）は全列一致・3 列が変わった食の行 {moved}（hhElasW {cnt["elas"]}・hhCornerVal {cnt["corner"]}・hhFoodNoTVal {cnt["noT"]}）・hhCornerVal の和 {sc0:.4g}→{sc1:.4g}'
def selftest(pb):
    food = foods(); h, b = rd(pb); iv, ie, ic, it = h.index('hhVal'), h.index('hhElasW'), h.index('hhCornerVal'), h.index('hhFoodNoTVal')
    fi = next(n for n, x in enumerate(b) if x[2] in food and float(x[iv]) > 0); ni = next(n for n, x in enumerate(b) if x[2] not in food and float(x[iv]) > 0)
    other = h.index('hhBoundRows'); v = float(b[fi][iv])
    def mk(edits):
        rows = [list(r) for r in b]
        for n, i, s in edits: rows[n][i] = s
        return rows
    good = [(fi, ic, repr(v * 0.5)), (fi, it, '0'), (fi, ie, '0.25')]
    cases = [
        ('合う写し', h, mk(good), True),
        ('何も変わらない写し', h, mk([]), False),
        ('見出しが違う', h + ['x'], mk(good), False),
        ('行が減った', h, mk(good)[:-1], False),
        ('3 列の外を変えた', h, mk(good + [(fi, other, '12345')]), False),
        ('hhVal を変えた', h, mk(good + [(fi, iv, repr(v * 2))]), False),
        ('食でない行の弾力', h, mk(good + [(ni, ie, '123.5')]), False),
        ('食でない行の角', h, mk(good + [(ni, ic, '1.0')]), False),
        ('角が負', h, mk(good + [(fi, ic, '-1')]), False),
        ('角＋t が作れない額が hhVal を超えた', h, mk(good + [(fi, it, repr(v * 0.6))]), False),
        ('hhElasW が NaN', h, mk(good + [(fi, ie, 'nan')]), False),
    ]
    with tempfile.TemporaryDirectory() as td:
        for n, (name, head, rows, ok) in enumerate(cases):
            p = os.path.join(td, f'c{n}.tsv')
            with open(p, 'w', encoding='utf-8', newline='') as f: f.write('\n'.join('\t'.join(r) for r in [head] + rows) + '\n')
            try: check(pb, p); got = True
            except Bad: got = False
            if got != ok: print(f'自己試験の外れ：{name}（期待 {ok}・実際 {got}）'); sys.exit(2)
    print(f'自己試験 {len(cases)} 件 合格'); sys.exit(0)
if __name__ == '__main__':
    try:
        if sys.argv[1] == '--selftest': selftest(sys.argv[2])
        print(check(sys.argv[1], sys.argv[2])); sys.exit(0)
    except Bad as e: print('外れ：' + str(e)); sys.exit(1)
    except SystemExit: raise
    except Exception as e: print('台本が落ちた：' + repr(e)); sys.exit(2)
