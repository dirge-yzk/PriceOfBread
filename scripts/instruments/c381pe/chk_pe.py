# (2403) 腕 Z の検算の台本（--rewritten-tables priceelas_s@scripts/instruments/c381pe/chk_pe.py）：線 c381pe の宣言〈角の層（手元が最も安い籠の費用に近く割合が解けなかった食の層）の額を、右端の新しい列 hhCornerVal へ分け、hhElasW へは入れない〉を確かめる。
#   python -I -X utf8 chk_pe.py <基準の priceelas_s> <腕の priceelas_s>    合えば 0（1 行の要約）・合わなければ 1・台本が壊れて落ちたら 2
#   python -I -X utf8 chk_pe.py --selftest <基準の priceelas_s>   壊した写しで外れる事の自己試験
# 検算：腕の見出し＝基準の見出し＋右端に hhCornerVal・行の数と順が同じ・hhElasW と hhCornerVal 以外の列は字で一致・食でない財の行は hhElasW も字で一致して hhCornerVal が 0・
#   hhCornerVal は 0 以上で hhVal 以下・角が 0 の行は hhElasW も字で一致（変わるのは角の層を持つ行だけ）・食の行の hhElasW は有限・変わった行が 1 つ以上（角の列が働いた）。
import sys, json, os
def rd(p):
    L = [l.rstrip('\r\n').split('\t') for l in open(p, encoding='utf-8-sig') if l.strip()]; return L[0], L[1:]
class Bad(Exception): pass
def check(pb, pa):
    here = os.path.dirname(os.path.abspath(__file__)); root = os.path.normpath(os.path.join(here, '..', '..', '..'))
    food = {g['name'] for g in json.load(open(os.path.join(root, 'PriceOfBread.SimCore', 'goods.json'), encoding='utf-8-sig')) if g.get('nutrition', -1) > 0}
    (h, b), (k, a) = rd(pb), rd(pa)
    if k != h + ['hhCornerVal']: raise Bad('見出し（基準＋右端 hhCornerVal でない）')
    if len(b) != len(a): raise Bad(f'行の数 {len(b)}→{len(a)}')
    ie, iv, ic, it = h.index('hhElasW'), h.index('hhVal'), len(h), h.index('hhFoodNoTVal'); moved = 0; chg = 0; nonfood = 0; corner = 0; sc = 0.0
    for x, y in zip(b, a):
        if x[:3] != y[:3]: raise Bad('行の並び ' + '・'.join(x[:3]))
        for i in range(len(h)):
            if i not in (ie, it) and x[i] != y[i]: raise Bad(f'{h[i]} が違う ' + '・'.join(x[:3]))
        cv = float(y[ic])
        if not (cv == cv and cv >= 0): raise Bad('hhCornerVal が負か有限でない ' + '・'.join(x[:3]))
        if cv > float(y[iv]) * (1 + 1e-9) + 1e-9: raise Bad('hhCornerVal が hhVal を超えた ' + '・'.join(x[:3]))
        if x[it] != y[it]:   # (2405) 角の印が先に立つ層は〈t が作れない額〉へ数えない＝その額は右端の列へ移る
            d = float(x[it]) - float(y[it])
            if x[2] not in food or not (0 < d <= cv * (1 + 1e-9)): raise Bad('hhFoodNoTVal の違いが、角の額への移りで説明できない ' + '・'.join(x[:3]))
            moved += 1
        if x[2] not in food:
            nonfood += 1
            if x[ie] != y[ie] or cv != 0: raise Bad('食でない財の行が変わった ' + '・'.join(x[:3]))
            continue
        ev = float(y[ie])
        if not (ev == ev and abs(ev) != float('inf')): raise Bad('hhElasW が有限でない ' + '・'.join(x[:3]))
        if cv == 0 and x[ie] != y[ie]: raise Bad('角が 0 なのに hhElasW が変わった ' + '・'.join(x[:3]))
        if cv > 0: corner += 1; sc += cv
        if x[ie] != y[ie]: chg += 1
    if not corner: raise Bad('角の列が全て 0（見分けが働いていない）')
    if not chg: raise Bad('hhElasW が変わった行が 1 つも無い')
    return f'行 {len(b)}（食でない {nonfood}）は hhElasW と hhCornerVal（と、角へ移った hhFoodNoTVal {moved} 行）以外が字で一致・角を持つ食の行 {corner}・hhElasW が変わった行 {chg}・hhCornerVal の和 {sc:.4g}'
def selftest(pb):
    import tempfile
    here = os.path.dirname(os.path.abspath(__file__)); root = os.path.normpath(os.path.join(here, '..', '..', '..'))
    food = {g['name'] for g in json.load(open(os.path.join(root, 'PriceOfBread.SimCore', 'goods.json'), encoding='utf-8-sig')) if g.get('nutrition', -1) > 0}
    h, b = rd(pb); ie, iv, it = h.index('hhElasW'), h.index('hhVal'), h.index('hhFoodNoTVal')
    fi = [n for n, x in enumerate(b) if x[2] in food and float(x[iv]) > 0]; ni = [n for n, x in enumerate(b) if x[2] not in food]
    tn = [n for n in fi if 0 < float(b[n][it]) < 0.1 * float(b[n][iv])]
    assert fi and ni and tn, '自己試験の材料が無い'
    def write(rows, name, head):
        p = os.path.join(td, name)
        with open(p, 'w', encoding='utf-8', newline='') as f: f.write('\n'.join('\t'.join(r) for r in [head] + rows) + '\n')
        return p
    def cases():
        def base():
            rows = [list(r) + ['0.0'] for r in b]; return rows
        def good(rows):
            for n in fi[:3]: rows[n][len(h)] = repr(float(rows[n][iv]) * 0.5); rows[n][ie] = repr(float(rows[n][ie]) - float(rows[n][iv]) * 0.5)
            return rows
        yield '合う写し', lambda: good(base()), h + ['hhCornerVal'], True
        yield '何も変わらない写し', base, h + ['hhCornerVal'], False
        yield '見出しに列が無い', lambda: good(base()), h, False
        yield '食でない行の角', lambda: (lambda r: (r[ni[0]].__setitem__(len(h), '1.0'), r)[1])(good(base())), h + ['hhCornerVal'], False
        yield '角が hhVal を超えた', lambda: (lambda r: (r[fi[0]].__setitem__(len(h), repr(float(r[fi[0]][iv]) * 3)), r)[1])(good(base())), h + ['hhCornerVal'], False
        yield '角 0 なのに hhElasW が変わった', lambda: (lambda r: (r[fi[-1]].__setitem__(ie, '123.5'), r)[1])(good(base())), h + ['hhCornerVal'], False
        yield 'hhElasW が NaN', lambda: (lambda r: (r[fi[0]].__setitem__(ie, 'nan'), r)[1])(good(base())), h + ['hhCornerVal'], False
        yield 't が作れない額が角の額へ移った', lambda: (lambda r: (r[tn[0]].__setitem__(it, '0'), r[tn[0]].__setitem__(len(h), repr(float(r[tn[0]][iv]) * 0.5)), r)[2])(good(base())), h + ['hhCornerVal'], True
        yield 't が作れない額が増えた', lambda: (lambda r: (r[fi[0]].__setitem__(it, repr(float(r[fi[0]][it]) + 1.0)), r)[1])(good(base())), h + ['hhCornerVal'], False
        yield '角の無い行で t が作れない額が減った', lambda: (lambda r: (r[fi[-1]].__setitem__(it, '-1.0'), r)[1])(good(base())), h + ['hhCornerVal'], False
        yield '別の列を変えた', lambda: (lambda r: (r[fi[0]].__setitem__(iv, '77.0'), r)[1])(good(base())), h + ['hhCornerVal'], False
    with tempfile.TemporaryDirectory() as td:
        n = 0
        for name, mk, head, ok in cases():
            try: check(pb, write(mk(), f'c{n}.tsv', head)); got = True
            except Bad: got = False
            n += 1
            if got != ok: print(f'自己試験の外れ：{name}（期待 {ok}・実際 {got}）'); sys.exit(2)
    print('自己試験 11 件 合格'); sys.exit(0)
if __name__ == '__main__':
    try:
        if sys.argv[1] == '--selftest': selftest(sys.argv[2])
        print(check(sys.argv[1], sys.argv[2])); sys.exit(0)
    except Bad as e: print('外れ：' + str(e)); sys.exit(1)
    except SystemExit: raise
    except Exception as e: print('台本が落ちた：' + repr(e)); sys.exit(2)
