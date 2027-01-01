# 死んだ米の市場の読み（readplan.md の版 2 の式）。python -I -X utf8 read.py <計器の表の置き場> <基線の tsreg の置き場（無ければ -）> <種>...
import csv, os, statistics as st, sys
INS, TS, SEEDS = sys.argv[1], sys.argv[2], [int(x) for x in sys.argv[3:]]
FOOD = {'パン', '加工肉', '干物', '缶詰', '米', '野菜', 'ジャガイモ', 'トウモロコシ'}; LUX = {'茶', 'コーヒー', '香辛料'}
def rows(d, n, s):
    with open(os.path.join(d, f'{n}_s{s}.tsv'), encoding='utf-8-sig') as f: yield from csv.DictReader(f, delimiter='\t')
def div(a, b): return a / b if b else float('nan')
def read(s, lo, hi):
    o = {}; inn = lambda r: lo <= int(r['year']) <= hi
    S = [r for r in rows(INS, 'deadsum', s) if inn(r)]; k = lambda c: sum(float(r[c]) for r in S); fam = k('famineK')
    o['飢えの死（千人）'] = fam; o['A'] = div(k('famCheapStaple'), fam); o['B'] = div(k('famTookCheapStaple'), k('famCheapStaple')); o['A×B'] = div(k('famTookCheapStaple'), fam); o['S'] = div(k('famSecondStaple'), fam); o['残り A−A×B−S'] = o['A'] - o['A×B'] - o['S']; o['W'] = div(k('famPayAvg'), fam)
    for n, c in (('幅 A・8 財の平均', 'famCheapAvg'), ('幅 A×B・8 財の平均', 'famTookCheapAvg'), ('幅 A・最安', 'famCheapMin'), ('幅 A×B・影の買いの払い', 'famTookPaidStaple'), ('幅 W・主食の平均', 'famPayStaple'), ('幅 影の買いが正の全部', 'famTook'), ('主食を買っていない州', 'famNoStaple'), ('死んだ米の州の全部', 'famDead')): o[n] = div(k(c), fam)
    o['確かめ auditBad'] = k('auditBad'); o['確かめ evalMonths÷deadMonths'] = div(k('evalMonths'), k('deadMonths')); o['記録 死んだ州の割合（毎月）'] = div(k('deadMonths'), k('regionMonths'))
    o['確かめ 飢えの死÷popyear'] = div(fam, sum(float(r['deathsFamineK']) for r in rows(INS, 'popyear', s) if lo <= int(r['year']) + 1 <= hi))   # popyear_s の年の札は 1 つ前（1783 年の行＝この表の 1784 年の行）
    W = [r for r in rows(INS, 'deaddraw', s) if inn(r) and r['good'] == '米']; reg = [r for r in W if r['region'] != '*']
    o['C'] = div(sum(float(r['took']) for r in reg if float(r['foodFill']) < .95), sum(float(r['took']) for r in reg))
    for n, L in (('清', [r for r in W if r['region'] == '*' and r['nation'] == '清']), ('中核ベンガル', [r for r in reg if r['region'] == '中核ベンガル']), ('内陸ベンガル', [r for r in reg if r['region'] == '内陸ベンガル'])):
        z = lambda c: sum(float(r[c]) for r in L)
        o[n + ' took÷surplus'] = div(z('took'), z('surplus')); o[n + ' displaced÷realOut'] = div(z('displaced'), z('realOut'))
        if n == '清': o[n + ' took÷sold'] = div(z('took'), z('sold'))
    D = [r for r in rows(INS, 'deadsecond', s) if inn(r)]; o['確かめ missing'] = sum(float(r['missing']) for r in D)
    for n, L in (('食', [r for r in D if r['good'] in FOOD]), ('食でない財', [r for r in D if r['good'] not in FOOD]), ('食でない財・茶コーヒー香辛料を除く', [r for r in D if r['good'] not in FOOD | LUX]), ('全部の財', D)):
        q = sum(float(r['refQty']) for r in L); z = sum(float(r['zeroAtAnyRef']) for r in L)
        o[f'D×E {n}'] = div(sum(float(r['zeroAtAnyRef']) * (1 - float(r['got']) / float(r['alt'])) for r in L if float(r['alt']) > 0), q); o[f'D {n}'] = div(z, q); o[f'cutRef÷zeroAtAnyRef {n}'] = div(sum(float(r['cutRef']) for r in L), z)
    if TS != '-':
        t = {}; m = {}
        for r in rows(TS, 'tsreg', s):
            if r['good'] == '米' and inn(r): x = t.setdefault(r['year'], [0, 0]); x[0] += float(r['demand']) < 1e-9 and float(r['shortage']) > 0; x[1] += 1
        for r in S: x = m.setdefault(r['year'], [0, 0]); x[0] += int(r['octDead']); x[1] += int(r['octRegions'])
        o['確かめ 10 月の数が tsreg と違う年'] = sum(m.get(y) != v for y, v in t.items()); o['（比べた年の数）'] = len(t)
    return o
def rule(R):
    med = lambda c: st.median(r[c] for r in R)
    if med('W') < .01: return '1 閉じる'
    if med('A×B') >= .05 and sum(r['A×B'] >= .03 for r in R) >= .75 * len(R) and med('B') >= .5: return '2 直す線を作る価値が在る' + ('（ただし C が .25 以上＝設計へ戻す）' if med('C') >= .25 else '')
    if med('A') >= .05 and med('B') < .5: return '3 需要を足すだけの形では買えない'
    return '4 間'
for name, lo, hi in (('全期間', 0, 9999), ('1790〜1849 年（記録だけ）', 1790, 1849)):
    R = []
    for s in SEEDS:
        try: R.append(read(s, lo, hi))
        except StopIteration: pass
    print(f'== {name}・種 {SEEDS} ==')
    for c in R[0]: v = [r[c] for r in R]; print(f'{c}\t中央 {st.median(v):.4g}\t種 2〜 {st.median(v[1:]) if len(v) > 1 else float("nan"):.4g}\t' + ' '.join(f'{x:.4g}' for x in v))
    if lo == 0:
        a, b = rule(R), rule(R[1:]) if len(R) > 1 else '-'; print('線 1：', a, '／種 2〜：', b, '→', a if a == b or b == '-' else '4 間（種 1 を抜くと変わる）')
        for g in ('食', '食でない財'): x = st.median(r[f'D×E {g}'] for r in R); cut = st.median(r[f'cutRef÷zeroAtAnyRef {g}'] for r in R); print('丙', g, '読めない' if cut > .5 else '在る' if x >= .01 else '.002 未満' if x < .002 else '間')
