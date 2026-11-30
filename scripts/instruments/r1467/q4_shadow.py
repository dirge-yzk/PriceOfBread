# (1467) c158is 読むだけ：divhost_s の影の列（divNewIndex＝HostRentDividend の形）と、清の兌換の状態。引数 <raw> <out> <種の始め> <種の終わり>
import sys, csv, os, collections
raw, out, s0, s1 = sys.argv[1], sys.argv[2], int(sys.argv[3]), int(sys.argv[4])
PUMP = '清'
def f(x):
    try: return float(x)
    except Exception: return float('nan')
A = collections.defaultdict(float); Q = collections.defaultdict(lambda: collections.defaultdict(float))
for s in range(s0, s1 + 1):
    for x in csv.DictReader(open(os.path.join(raw, f'divhost_s{s}.tsv'), encoding='utf-8', newline=''), delimiter='\t'):
        if int(x['quarter']) < 1 or int(x['year']) < 1870: continue
        inv, old, new, fx, rent, fci = f(x['invSav']), f(x['divOldIndex']), f(x['divNewIndex']), f(x['fxRate']), f(x['rentMonth3']), f(x['fci'])
        A['n'] += 1; A['oldG'] += old * fx; A['newG'] += new * fx
        if inv > 0:
            A['pos'] += 1
            if old >= inv: A['oldEmpt'] += 1
            if new >= inv: A['newEmpt'] += 1
        if fci > 0 and not rent > 0: A['rentLe0'] += 1
        if fci > 0: A['fciPos'] += 1
    for x in csv.DictReader(open(os.path.join(raw, f'fiscal_s{s}.tsv'), encoding='utf-8', newline=''), delimiter='\t'):
        if x['nation'] != PUMP: continue
        d = int(x['year']) // 10 * 10; q = Q[d]; q['n'] += 1; q['conv'] += f(x['convertibilityShare']); q['onGold'] += 1 if x['onGold'] in ('1', 'True', 'true') else 0; q['dev'] += 1 if f(x['devaluedPerMonth']) > 0 else 0
with open(os.path.join(out, 'q4_shadow.txt'), 'w', encoding='utf-8') as o:
    o.write(f"1870〜1950・全ての国×四半期 {int(A['n'])}：請求の和（金建て）旧 {A['oldG']:.4g}・影（家賃の形）{A['newG']:.4g}・比 {A['newG'] / A['oldG']:.4f}\n")
    o.write(f"  貯蓄＞0 の {int(A['pos'])} のうち、請求が配当の時点の貯蓄以上：旧 {int(A['oldEmpt'])}（{A['oldEmpt'] / A['pos']:.4f}）・影 {int(A['newEmpt'])}（{A['newEmpt'] / A['pos']:.4f}）\n")
    o.write(f"  外資の残高＞0 で投資家の工業の家賃が 0 以下（影の配当が 0）：{int(A['rentLe0'])}／{int(A['fciPos'])}\n")
    o.write(f'{PUMP} の兌換（fiscal_s・10 年ごと・行の平均）\n')
    for d in sorted(Q):
        q = Q[d]; o.write(f"  {d}\tn={int(q['n'])}\tconvertibility={q['conv'] / q['n']:.3f}\tonGold={q['onGold'] / q['n']:.3f}\tdevaluedMonths={q['dev'] / q['n']:.3f}\n")
