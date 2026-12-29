# (2398) 腕 Z の検算の台本（--rewritten-tables priceelas_s@scripts/instruments/c380pe/chk_pe.py）：線 c380pe の宣言〈食の予算に縛られた層の弾力を、手元 bf を止めた時の財ごとの値にする。
#   変わるのは priceelas_s の hhElasW と hhFoodNoTVal だけ・食の財（goods.json で nutrition＞0）の行だけ〉を確かめる。
#   python -I -X utf8 chk_pe.py <基準の priceelas_s> <腕の priceelas_s>    合えば 0（1 行の要約）・合わなければ 1・台本が壊れて落ちたら 2
#   python -I -X utf8 chk_pe.py --selftest <基準の priceelas_s>   壊した写しで外れる事の自己試験（絶対の道で）
# 検算：見出しと行の数と順（year・nation・good）が同じ・hhElasW と hhFoodNoTVal 以外の列は字で一致・食でない財の行は全列一致・食の行の 2 列は有限（hhElasW は負もよい）・
#   hhElasW の大きさは額の 1000 倍を超えない（桁の誤り）・変わった食の行が 1 つ以上・食の行に額が在って hhElasW が hhVal と違う行が残る。
# hhFoodNoTVal は増えうる＝基準を超えない確かめは置かない（(2394) chk_pf.py から写さない）。
import sys, json, os
def rd(p):
    L = [l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8-sig') if l.strip()]; return L[0], L[1:]
class Bad(Exception): pass
def check(pb, pa):
    here = os.path.dirname(os.path.abspath(__file__)); root = os.path.normpath(os.path.join(here, '..', '..', '..'))
    food = {g['name'] for g in json.load(open(os.path.join(root, 'PriceOfBread.SimCore', 'goods.json'), encoding='utf-8-sig')) if g.get('nutrition', -1) > 0}
    (h, b), (k, a) = rd(pb), rd(pa)
    if h != k: raise Bad('見出し')
    if len(b) != len(a): raise Bad(f'行の数 {len(b)}→{len(a)}')
    ie, iN, iv = h.index('hhElasW'), h.index('hhFoodNoTVal'), h.index('hhVal'); free = 0; chg = 0; nonfood = 0; sb = sa = cb = ca = 0.0
    for x, y in zip(b, a):
        if x[:3] != y[:3]: raise Bad('行の並び ' + '・'.join(x[:3]))
        for i in range(len(h)):
            if i in (ie, iN): continue
            if x[i] != y[i]: raise Bad(f'{h[i]} が違う ' + '・'.join(x[:3]))
        if x[2] not in food:
            nonfood += 1
            if x[ie] != y[ie] or x[iN] != y[iN]: raise Bad('食でない財の行が変わった ' + '・'.join(x[:3]))
            continue
        for i in (ie, iN):
            v = float(y[i])
            if not (v == v and abs(v) != float('inf')): raise Bad(f'{h[i]} が有限でない ' + '・'.join(x[:3]))
        if float(y[iN]) < -1e-9: raise Bad('hhFoodNoTVal が負 ' + '・'.join(x[:3]))
        if abs(float(y[ie])) > float(y[iv]) * 1000 + 1e-9: raise Bad('hhElasW の大きさが額の 1000 倍を超えた ' + '・'.join(x[:3]))
        free += float(y[iv]) > 0 and abs(float(y[ie]) - float(y[iv])) > 1e-6 * float(y[iv])
        if x[ie] != y[ie] or x[iN] != y[iN]:
            chg += 1; sb += float(x[ie]); sa += float(y[ie]); cb += float(x[iN]); ca += float(y[iN])
    if not chg: raise Bad('変わった行が 1 つも無い（直しが効いていない）')
    if not free: raise Bad('食の行の弾力が全て 1（財ごとの値になっていない）')
    return f'行 {len(b)}（食でない {nonfood}）は hhElasW・hhFoodNoTVal 以外が字で一致・変わった食の行 {chg}・弾力が 1 でない食の行 {free}・hhElasW の和 {sb:.4g}→{sa:.4g}・hhFoodNoTVal の和 {cb:.4g}→{ca:.4g}'
def selftest(pb):
    import tempfile
    here = os.path.dirname(os.path.abspath(__file__)); root = os.path.normpath(os.path.join(here, '..', '..', '..'))
    food = {g['name'] for g in json.load(open(os.path.join(root, 'PriceOfBread.SimCore', 'goods.json'), encoding='utf-8-sig')) if g.get('nutrition', -1) > 0}
    h, b = rd(pb); ie, iN, iv = h.index('hhElasW'), h.index('hhFoodNoTVal'), h.index('hhVal')
    fi = [n for n, x in enumerate(b) if x[2] in food and float(x[iv]) > 0]; ni = [n for n, x in enumerate(b) if x[2] not in food]
    assert fi and ni, '自己試験の材料が無い'
    def write(rows, name):
        p = os.path.join(td, name)
        with open(p, 'w', encoding='utf-8', newline='') as f: f.write('\n'.join('\t'.join(r) for r in [h] + rows) + '\n')
        return p
    def mod(edit):
        rows = [list(r) for r in b]; edit(rows); return rows
    def good(rows):
        for n in fi[:3]: rows[n][ie] = repr(float(rows[n][iv]) * -0.5)   # 負もよい・食の行を変える
    def cases():
        yield '合う写し（負の弾力）', good, True
        yield '何も変わらない写し', lambda r: None, False
        yield '食でない行を変えた', lambda r: (good(r), r[ni[0]].__setitem__(ie, '123.0')), False
        yield '別の列を変えた', lambda r: (good(r), r[fi[0]].__setitem__(iv, '77.0')), False
        yield 'NaN', lambda r: (good(r), r[fi[0]].__setitem__(ie, 'nan')), False
        yield '桁の誤り', lambda r: r[fi[0]].__setitem__(ie, repr(float(r[fi[0]][iv]) * 1e5)), False
        yield '全部 hhVal と同じ（全て 1）', lambda r: [r[n].__setitem__(ie, r[n][iv]) or r[n].__setitem__(iN, '0.0') for n in fi], False
    with tempfile.TemporaryDirectory() as td:
        for n, (name, ed, ok) in enumerate(cases()):
            try: check(pb, write(mod(ed), f'c{n}.tsv')); got = True
            except Bad: got = False
            if got != ok: print(f'自己試験の外れ：{name}（期待 {ok}・実際 {got}）'); sys.exit(2)
    print('自己試験 7 件 合格'); sys.exit(0)
if __name__ == '__main__':
    try:
        if sys.argv[1] == '--selftest': selftest(sys.argv[2])
        print(check(sys.argv[1], sys.argv[2])); sys.exit(0)
    except Bad as e: print('外れ：' + str(e)); sys.exit(1)
    except SystemExit: raise
    except Exception as e: print('台本が落ちた：' + repr(e)); sys.exit(2)
