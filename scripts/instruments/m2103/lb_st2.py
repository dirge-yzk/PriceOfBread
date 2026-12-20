# (2103) 合流（波314）の読み手の段 lb_st2（読むだけ・Claude Opus 5.5）：線 B（c314lb）の事前登録 9. の止める行のうち gate_lb.py が読まない 2 つと記録の列を、prodguard_s の生から種ごとに足す。
# 使い方：python -I -X utf8 lb_st2.py <腕の生> [<基準の生>]
#   止める行：st2NegMonths（2 段目の比−r1 が負の州×月）の 10 種の和が 0 なら〈止める〉・lagProdMonths（前の月の配り率を読んだ作り手×月）の和が 1 以上なら〈止める〉。
#   記録：st2Months・st2MinusR1Sum・r1DenZeroMonths・st2OrdZeroMonths・merchSalesV/N・dustLo/Hi・数でない値。基準の生に列が無ければ〈列なし〉。
import sys, glob, os, re, math, collections
COLS = ['months', 'madeV', 'overV', 'lagProdMonths', 'st2Months', 'st2NegMonths', 'st2MinusR1Sum', 'r1DenZeroMonths', 'st2OrdZeroMonths',
        'merchSalesV', 'merchSalesN', 'dustLoN', 'dustLoV', 'dustHiN', 'dustHiV']
def load(folder):
    per = {}
    for f in sorted(glob.glob(os.path.join(folder, '**', 'prodguard_s*.tsv'), recursive=True)):
        m = re.search(r'prodguard_s(\d+)\.tsv$', f)
        if not m: continue
        t = collections.defaultdict(float); miss = set(); bad = 0; rows = 0
        with open(f, encoding='utf-8') as fh:
            h = fh.readline().rstrip('\n').split('\t'); ix = {k: i for i, k in enumerate(h)}
            miss = set(k for k in COLS if k not in ix)
            for ln in fh:
                v = ln.rstrip('\n').split('\t')
                if len(v) != len(h): continue
                rows += 1
                for k in COLS:
                    if k in miss: continue
                    x = float(v[ix[k]])
                    if not math.isfinite(x): bad += 1; continue
                    t[k] += x
        per[int(m.group(1))] = (t, miss, bad, rows)
    return per
def show(name, per):
    print('== ' + name)
    tot = collections.defaultdict(float); missing = set(); badall = 0
    for s in sorted(per):
        t, miss, bad, rows = per[s]; missing |= miss; badall += bad
        for k in COLS: tot[k] += t[k]
        print('seed %d rows=%d ' % (s, rows) + ' '.join('%s=%s' % (k, '列なし' if k in miss else '%.6g' % t[k]) for k in COLS[3:]) + (' 数でない値=%d' % bad if bad else ''))
    print('和 ' + ' '.join('%s=%s' % (k, '列なし' if k in missing else '%.6g' % tot[k]) for k in COLS[3:]) + ' 数でない値=%d' % badall)
    return tot, missing, badall
arm = load(sys.argv[1])
if not arm: sys.exit('prodguard の表が無い: ' + sys.argv[1])
tot, missing, bad = show('腕 ' + sys.argv[1], arm)
if len(sys.argv) > 2:
    base = load(sys.argv[2])
    if base: show('基準 ' + sys.argv[2], base)
why = []
if 'st2NegMonths' in missing: why.append('st2NegMonths=列なし')
elif not (tot['st2NegMonths'] > 0): why.append('st2NegMonths=0')
if 'lagProdMonths' in missing: why.append('lagProdMonths=列なし')
elif tot['lagProdMonths'] != 0: why.append('lagProdMonths=%d' % tot['lagProdMonths'])
if bad: why.append('数でない値=%d' % bad)
print('LBST2 ' + ('PASS' if not why else 'FAIL[' + ' '.join(why) + ']'))
