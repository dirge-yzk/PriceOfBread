# (2194) c337cn 運河の開く四半期と、開いた運河へ動いたお金の金建ての和（記録だけ・門ではない）。
# 使い方：python -I -X utf8 read_canal.py <生のフォルダ> <StepCanals の PaySales の行の番号> [もう 1 組…]
#   例：read_canal.py D:/PoB_work/keep_2192/base_ins 1168 <新しい腕の生> <新しい木の行>
# 払い＝flow_s の kind=take・MultiNationSim.cs・その行の額（月あたり）×3 か月×nation_s の四半期末の為替。
# 限界：flow_s は大国だけを書く＝表に無い国の払いは見えない（和は下限）。為替は払った時と同じ値（為替を動かすのは国ごとの四半期の締めの World.UpdatePriceLevel だけで、StepCanals はその後に走る）＝1.00 倍を計器の丸めより大きく超えたら、為替のせいにせず機構を疑う。
# 読み方：上側だけを読む（スエズもパナマも 1.00 倍以下か）。1 より小さい種は〈表に無い国が払った〉でも出る＝効いた証拠に数えない（旧の規則のパナマも 9/10 種が 1 未満）。
# 1 四半期に 2 つの運河へ払った時は分けられない（スエズが開くまでの払いをスエズに、その後をパナマに数える）。
import sys, os
COST = {'suez': 150000.0, 'panama': 400000.0}
def rows(p):
    with open(p, encoding='utf-8') as f:
        h = f.readline().rstrip('\r\n').split('\t')
        yield h
        for l in f: yield l
def one(d, line, s):
    it = rows(f'{d}/canal_s{s}.tsv'); next(it)
    op = {}
    for l in it:
        a = l.split('\t'); op[a[0]] = (int(a[1]), a[2].strip())
    pay = {}; who = set()
    it = rows(f'{d}/flow_s{s}.tsv'); h = next(it); ix = {k: i for i, k in enumerate(h)}; who_all = set()
    key = f'\ttake\tMultiNationSim.cs\t{line}\t'
    for l in it:
        if key not in l: continue
        a = l.split('\t'); q = int(a[ix['quarter']]); n = a[ix['nation']]
        pay[q, n] = pay.get((q, n), 0.0) - float(a[ix['amountPerMonth']]) * 3
    fx = {}
    if pay:
        qs = {q for q, _ in pay}
        it = rows(f'{d}/nation_s{s}.tsv'); h = next(it); ix = {k: i for i, k in enumerate(h)}
        for l in it:
            c = l.index('\t')
            if int(l[:c]) not in qs: continue
            a = l.split('\t'); fx[int(a[0]), a[ix['nation']]] = float(a[ix['fxRate']])
    sq = op.get('suez', (-1, ''))[0]
    out = []
    for cid in ('suez', 'panama'):
        q0, y = op.get(cid, (-1, ''))
        sel = {k: v for k, v in pay.items() if (k[0] <= sq or sq < 0) == (cid == 'suez')}
        if cid == 'panama' and q0 >= 0: sel = {k: v for k, v in sel.items() if k[0] <= q0}
        nom = sum(sel.values()); gold = sum(v * (fx.get(k) or 1.0) for k, v in sel.items())
        qn = len({k[0] for k in sel}); lastq = max((k[0] for k in sel), default=-1)
        last = sum(v * (fx.get(k) or 1.0) for k, v in sel.items() if k[0] == lastq)
        out.append(f'{s}\t{cid}\t{q0}\t{y}\t{qn}\t{nom:.0f}\t{gold:.0f}\t{gold / COST[cid]:.4f}\t{last:.0f}\t{"・".join(sorted({k[1] for k in sel})) or "表に無い"}')
    return out
a = sys.argv[1:]
for i in range(0, len(a), 2):
    print(f'## {a[i]}（行 {a[i + 1]}）')
    print('種\t運河\t開いた四半期\t年\t払いの在った四半期の数\t名目の和\t金建ての和\t建設費の何倍\t最後の四半期の金建て\t払った国（表に在る）')
    for s in range(1, 21):
        if os.path.exists(f'{a[i]}/canal_s{s}.tsv') and os.path.exists(f'{a[i]}/flow_s{s}.tsv'): print('\n'.join(one(a[i], a[i + 1], s)), flush=True)
