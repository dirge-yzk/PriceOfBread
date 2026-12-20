# (2061) c303lb 線 B（投入なしの産出の直し）の番人の止める線の台本（読むだけ）。
# 使い方：python -I -X utf8 gate_lb.py <prodguard_s*.tsv を含む出力フォルダ> [--maxq N] [--parent <親の出力フォルダ>]
#   --maxq N：四半期の番号（列 quarter）が N 未満の行だけ読む（524 四半期の段は --maxq 524）。
#   --parent：親（基線の生）の madeV と並べる（記録だけ・採否に使わない）。
# 止める線（lineB.md §6・種ごと）：overV/madeV・underV/madeV・inShortV/inGotV・retTieV/inGotV・prodBookDiffQ/prodBookQ が丸めの桁（1e-9 以下）・
#   zeroClampQ（0 に留めた量の和）が 1e-6 以下・lagProdMonths（まだ清算していない投入を前の月の配り率で読んだ作り手×月）が 0・数でない値が 0。
#   列が無い表（親の旧の見出し）は〈列なし＝赤〉。negRetV と orderDiffQ は記録。
# 終わりの行：GATE PASS か GATE FAIL（種ごとの赤の理由は上の行）。
import sys, glob, os, re, math, collections
args = sys.argv[1:]
d = args[0]
maxq = None; parent = None
if '--maxq' in args: maxq = int(args[args.index('--maxq') + 1])
if '--parent' in args: parent = args[args.index('--parent') + 1]
TOL_REL = 1e-9; TOL_CLAMP = 1e-6
NUM = ['months', 'madeV', 'overV', 'underV', 'inUseV', 'inGotV', 'inShortV', 'inUnusedV', 'retV', 'negRetV', 'retTieV', 'trickleV', 'orderDiffQ', 'prodBookDiffQ', 'prodBookQ', 'lagProdMonths', 'zeroClampQ']

def load(folder):
    files = sorted(glob.glob(os.path.join(folder, '**', 'prodguard_s*.tsv'), recursive=True))
    per = {}
    for f in files:
        m = re.search(r'prodguard_s(\d+)\.tsv$', f)
        if not m: continue
        seed = int(m.group(1))
        t = collections.defaultdict(float); t['_rows'] = 0; t['_nonfinite'] = 0; t['_missing'] = set()
        with open(f, encoding='utf-8') as fh:
            h = fh.readline().rstrip('\n').split('\t')
            ix = {k: i for i, k in enumerate(h)}
            t['_missing'] = set(k for k in NUM if k not in ix)
            for ln in fh:
                v = ln.rstrip('\n').split('\t')
                if len(v) != len(h): continue
                if maxq is not None and int(v[ix['quarter']]) >= maxq: continue
                t['_rows'] += 1
                for k in NUM:
                    if k not in ix: continue
                    x = float(v[ix[k]])
                    if not math.isfinite(x): t['_nonfinite'] += 1; continue
                    t[k] += x
        per[seed] = t
    return per

def r(a, b): return a / b if b else (0.0 if a == 0 else float('inf'))
cur = load(d)
if not cur: sys.exit('prodguard の表が無い: ' + d)
par = load(parent) if parent else {}
fail = False
for seed in sorted(cur):
    t = cur[seed]; why = []
    for name, a, b in (('over/made', 'overV', 'madeV'), ('under/made', 'underV', 'madeV'), ('short/got', 'inShortV', 'inGotV'), ('retTie/got', 'retTieV', 'inGotV'), ('bookDiff/bookQ', 'prodBookDiffQ', 'prodBookQ')):
        if a in t['_missing'] or b in t['_missing']: why.append(name + '=列なし'); continue
        x = r(t[a], t[b])
        if not (x <= TOL_REL): why.append('%s=%.3g' % (name, x))
    if 'zeroClampQ' in t['_missing']: why.append('zeroClampQ=列なし')
    elif not (t['zeroClampQ'] <= TOL_CLAMP): why.append('zeroClampQ=%.3g' % t['zeroClampQ'])
    if 'lagProdMonths' in t['_missing']: why.append('lagProdMonths=列なし')
    elif t['lagProdMonths'] != 0: why.append('lagProdMonths=%d' % t['lagProdMonths'])
    if t['_nonfinite']: why.append('数でない値=%d' % t['_nonfinite'])
    if t['_rows'] == 0: why.append('行なし')
    rec = 'over/made=%.3g under/made=%.3g short/got=%.3g retTie/got=%.3g book=%.3g zeroClampQ=%.3g lag=%s negRet/got=%.3g orderDiffQ=%.3g madeV=%.6g rows=%d' % (
        r(t['overV'], t['madeV']), r(t['underV'], t['madeV']), r(t['inShortV'], t['inGotV']), r(t['retTieV'], t['inGotV']), r(t['prodBookDiffQ'], t['prodBookQ']),
        t.get('zeroClampQ', float('nan')) if 'zeroClampQ' not in t['_missing'] else float('nan'),
        ('%d' % t['lagProdMonths']) if 'lagProdMonths' not in t['_missing'] else '列なし',
        r(t['negRetV'], t['inGotV']), t['orderDiffQ'], t['madeV'], t['_rows'])
    if seed in par and par[seed]['madeV'] > 0: rec += ' madeV÷親=%.4f' % (t['madeV'] / par[seed]['madeV'])
    print('seed %d %s %s' % (seed, 'PASS' if not why else 'FAIL[' + ' '.join(why) + ']', rec))
    if why: fail = True
print('GATE FAIL' if fail else 'GATE PASS')
