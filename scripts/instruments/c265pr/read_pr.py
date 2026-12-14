"""(1902) c265pr 州の値段の往復の直し（推奨 2＋3）の記録の台本。

呼び方：python -I -X utf8 read_pr.py <基線の生> [<腕の生>] [--seed0 1] [--n 10]
  基線と腕の生（計器つきの帯の出力フォルダ）から、同じ数え方で次を数えて並べる（記録・門は (c) だけ）。
  (a) 産出の無い財×国×年（nationgood_s の producedQty＝0）のうち pband_s の lnPriceOverRefPlP90 が ln20 を超える件数（形 A の上）
  (b) 同じ母集合で lnPriceOverRefPlP10 が ln0.05 を下回る件数（形 B の床）・(b_all) は全ての行で同じ数え
  (c) Σ signFlipMonths ÷ Σ pricedMonths（pband_s の全ての行・比の和でなく和の比）・(c_rows) は行ごとの比の和（記録）
  (d) Σ bandHitMonths（pband_s の全ての行）
  (e) 越境の輸入の量 Σ crossImportQty（nationgood_s）
  (f) pxgoods_s の priceOverRefTimesLevelMaxRatio が 20 を超える行の数
  (g) imcap_s の Σ rowsDiff・Σ sumOld・Σ sumNew（表が無ければ空＝S11 は imcap_s を書かない）
表が欠けた種は飛ばし、何種を読んだかを書く。エンジンの関数は呼ばない（表だけを読む）。
"""
import math
import os
import sys

LN20 = math.log(20.0)
LN005 = math.log(0.05)


def rows(path):
    with open(path, 'rb') as f:
        data = f.read().decode('utf-8')
    lines = data.splitlines()
    if not lines:
        return [], {}
    head = lines[0].split('\t')
    idx = {h: i for i, h in enumerate(head)}
    return [ln.split('\t') for ln in lines[1:] if ln], idx


def num(s):
    try:
        v = float(s)
    except ValueError:
        return float('nan')
    return v


def count_seed(d, s):
    r = {}
    ng_path = os.path.join(d, 'nationgood_s%d.tsv' % s)
    pb_path = os.path.join(d, 'pband_s%d.tsv' % s)
    if not os.path.exists(pb_path):
        return None
    noprod = None
    imp = float('nan')
    if os.path.exists(ng_path):
        ng, gi = rows(ng_path)
        noprod = set()
        imp = 0.0
        for x in ng:
            key = (x[gi['year']], x[gi['nation']], x[gi['good']])
            if num(x[gi['producedQty']]) == 0.0:
                noprod.add(key)
            v = num(x[gi['crossImportQty']])
            if v == v:
                imp += v
    pb, pi = rows(pb_path)
    a = b = ball = nset = 0
    flip = priced = hit = 0.0
    crows = 0.0
    for x in pb:
        key = (x[pi['year']], x[pi['nation']], x[pi['good']])
        p10 = num(x[pi['lnPriceOverRefPlP10']])
        p90 = num(x[pi['lnPriceOverRefPlP90']])
        f = num(x[pi['signFlipMonths']])
        pm = num(x[pi['pricedMonths']])
        h = num(x[pi['bandHitMonths']])
        flip += f
        priced += pm
        hit += h
        if pm > 0:
            crows += f / pm
        if p10 < LN005:
            ball += 1
        if noprod is not None and key in noprod:
            nset += 1
            if p90 > LN20:
                a += 1
            if p10 < LN005:
                b += 1
    r['a'] = a if noprod is not None else float('nan')
    r['b'] = b if noprod is not None else float('nan')
    r['nset'] = nset
    r['b_all'] = ball
    r['flip'] = flip
    r['priced'] = priced
    r['c_rows'] = crows
    r['d'] = hit
    r['e'] = imp
    px_path = os.path.join(d, 'pxgoods_s%d.tsv' % s)
    fx = float('nan')
    if os.path.exists(px_path):
        px, xi = rows(px_path)
        fx = sum(1 for x in px if num(x[xi['priceOverRefTimesLevelMaxRatio']]) > 20.0)
    r['f'] = fx
    im_path = os.path.join(d, 'imcap_s%d.tsv' % s)
    if os.path.exists(im_path):
        im, ii = rows(im_path)
        r['g_diff'] = sum(num(x[ii['rowsDiff']]) for x in im)
        r['g_rows'] = sum(num(x[ii['rows']]) for x in im)
        r['g_old'] = sum(num(x[ii['sumOld']]) for x in im)
        r['g_new'] = sum(num(x[ii['sumNew']]) for x in im)
    else:
        r['g_diff'] = r['g_rows'] = r['g_old'] = r['g_new'] = float('nan')
    return r


KEYS = ['a', 'b', 'nset', 'b_all', 'flip', 'priced', 'c_rows', 'd', 'e', 'f', 'g_diff', 'g_rows', 'g_old', 'g_new']


def tally(d, s0, n):
    tot = {k: 0.0 for k in KEYS}
    got = []
    print('# dir=%s' % d)
    print('seed\t' + '\t'.join(KEYS) + '\tc')
    for s in range(s0, s0 + n):
        r = count_seed(d, s)
        if r is None:
            print('%d\t(pband_s なし＝飛ばす)' % s)
            continue
        got.append(s)
        c = r['flip'] / r['priced'] if r['priced'] > 0 else float('nan')
        print('%d\t' % s + '\t'.join('%.6g' % r[k] for k in KEYS) + '\t%.6f' % c)
        for k in KEYS:
            tot[k] += r[k]
    c = tot['flip'] / tot['priced'] if tot['priced'] > 0 else float('nan')
    print('total(%d種)\t' % len(got) + '\t'.join('%.6g' % tot[k] for k in KEYS) + '\t%.6f' % c)
    tot['c'] = c
    tot['seeds'] = len(got)
    tot['seedlist'] = got
    return tot


def main(argv):
    sys.stdout.reconfigure(newline='\n')   # measurements/ は LF
    pos = [a for a in argv if not a.startswith('--')]
    opts = {}
    i = 0
    while i < len(argv):
        if argv[i].startswith('--'):
            opts[argv[i][2:]] = argv[i + 1]
            i += 2
        else:
            i += 1
    pos = [a for a in pos if a not in opts.values()]
    s0 = int(opts.get('seed0', '1'))
    n = int(opts.get('n', '10'))
    if not pos:
        print(__doc__)
        return 2
    base = tally(pos[0], s0, n)
    if len(pos) > 1:
        arm = tally(pos[1], s0, n)
        # 追記 2 ①：推奨 2 の効く行の割合（腕の imcap_s・Σ rowsDiff ÷ Σ rows）を記録の先頭に置く
        if arm['g_rows'] > 0:
            print('効く行の割合（腕 imcap_s ΣrowsDiff÷Σrows）：%.6f（%d ÷ %d）' % (arm['g_diff'] / arm['g_rows'], arm['g_diff'], arm['g_rows']))
        else:
            print('効く行の割合：腕に imcap_s なし（S11 など）')
        print('# 腕÷基線（同じ数え方）')
        for k in ['a', 'b', 'b_all', 'c', 'd', 'e', 'f', 'g_diff']:
            bv, av = base[k], arm[k]
            ratio = av / bv if bv not in (0, 0.0) and bv == bv else float('nan')
            print('%s\t基線 %.6g\t腕 %.6g\t腕÷基線 %.4f' % (k, bv, av, ratio))
        # 追記 2 の低：基線と腕で読めた種の組が違えば門を読まない
        if base['seedlist'] != arm['seedlist']:
            print('読める条件の門 (c)：読めない（種の組が違う 基線 %s 腕 %s）' % (base['seedlist'], arm['seedlist']))
            return 0
        gate = arm['c'] < base['c']
        print('読める条件の門 (c)：腕 %.6f ＜ 基線 %.6f → %s' % (arm['c'], base['c'], '緑' if gate else '赤'))
        # 追記 2 ②：下がり幅が種の組の幅（a11 で約 0.3%＝NOISE）より小さければ〈緑だが雑音の内〉
        drop = (base['c'] - arm['c']) / base['c']
        noise = float(opts.get('noise', '0.003'))
        if gate and drop < noise:
            print('(c) の下がり幅 %.4f%% は種の組の幅 %.2f%% より小さい＝緑だが雑音の内（効きは読めない）' % (100 * drop, 100 * noise))
        else:
            print('(c) の下がり幅 %.4f%%（種の組の幅 %.2f%%）' % (100 * drop, 100 * noise))
    return 0


if __name__ == '__main__':
    sys.exit(main(sys.argv[1:]))
