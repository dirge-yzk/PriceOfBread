# (2340) c367hl 読み手の自己の試し：基線の生の実の届き・実の持ち主・実の法から、lwk_s の作り物を作る（門の読み手が正しい実装を通し、壊れた実装を落とすか）。
# 使い方：python -I -X utf8 fixture_hl.py <基線の生> <出力> <種,種,…> <型>   型＝ok 正しい・noop 全部 1・farm 農民と技師にも・twice 2 回掛け・newlaw 表の国の法で掛ける
# 割譲で治める割合は 0 へ戻る＝持ち主が替わった行は前の四半期の割合を使う。
# 届き＝rule_s の治める割合×admrule_s の行政の足り具合。経済の月の持ち主＝前の四半期の region_s の持ち主（割譲は経済の月の後に起きる）。無ければその行の国。
import os, sys


def y(h):
    return h / (1 + (h / 63) ** 8 / 7)


R = {0: y(48) / y(63), 1: y(60) / y(63), 2: 1.0, 3: 1.0}


def rd(p, cols):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t')
        ix = [h.index(c) for c in cols]
        for l in f:
            x = l.rstrip('\r\n').split('\t')
            yield [x[i] for i in ix]


B, O, S, K = sys.argv[1:5]
os.makedirs(O, exist_ok=True)
for s in S.split(','):
    f = lambda t: os.path.join(B, f'{t}_s{s}.tsv')
    law = {(int(q), n): int(float(v)) for q, n, v in rd(f('monlaw'), ['quarter', 'nation', 'ShorterHours'])}
    adm = {(int(q), n): float(v) for q, n, v in rd(f('admrule'), ['quarter', 'nation', 'adminFillShare'])}
    rule = {(int(q), r): float(v) for q, r, v in rd(f('rule'), ['quarter', 'region', 'ruleStateShare'])}
    own = {(int(q), r): n for q, n, r in rd(f('region'), ['quarter', 'nation', 'region'])}
    with open(os.path.join(O, f'monlaw_s{s}.tsv'), 'w', encoding='utf-8', newline='\n') as w:
        w.write('quarter\tnation\tShorterHours\n' + ''.join(f'{q}\t{n}\t{v}\n' for (q, n), v in law.items()))
    with open(os.path.join(O, f'region_s{s}.tsv'), 'w', encoding='utf-8', newline='\n') as w:
        w.write('quarter\tnation\tregion\n' + ''.join(f'{q}\t{n}\t{r}\n' for (q, r), n in own.items()))
    with open(os.path.join(O, f'lwk_s{s}.tsv'), 'w', encoding='utf-8', newline='\n') as w:
        w.write('quarter\tnation\tregion\trole\tlawReachShare\tlawHoursMulIndex\tlawHoursCode\n')
        for q, n, r, role in rd(f('lwk'), ['quarter', 'nation', 'region', 'role']):
            q = int(q)
            o = own.get((q - 1, r), n)
            code = law.get((q, o), law.get((q - 1, o), 3))
            reach = min(1.0, max(0.0, rule.get((q if o == n else q - 1, r), 0.0))) * min(1.0, max(0.0, adm.get((q, o), adm.get((q - 1, o), 0.0))))
            m = 1.0 - reach * (1.0 - R[law.get((q, n), code) if K == 'newlaw' else code])
            if K == 'noop':
                m = 1.0
            if K == 'twice':
                m *= m
            if not int(role) & 1 and K != 'farm':
                m = 1.0
            w.write(f'{q}\t{n}\t{r}\t{role}\t{reach:.10g}\t{m:.10g}\t{code}\n')
