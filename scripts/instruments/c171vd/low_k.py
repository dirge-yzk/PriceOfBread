#!/usr/bin/env python3
# (1530) c171vd 腕の前の反証役の中 1・中 2 への答え（事前登録 §15 の数）：k（新÷旧＝捕捉の月の DesiredOutput の和÷その月の産出）の下の尾の名簿と、R2〈早い床〉の増分の予言。
#   呼び方：python low_k.py <probe の出力（cap_s<種>.tsv）> <種の起点> <種の数>
#   エンジンの関数は呼ばない（probe の表の列だけを読む）。
#   早い床の見込み：新の初めの量＝1200×k か月分の捕捉の月の産出（年率×100 年）。産出が一定なら k<0.05 で 60 か月（20 四半期）以内に残り 0＝床。
#   産出が育つ州は k<0.1 でも届きうる＝増分の予言は [n(k<0.05), n(k<0.1)]〈推〉（旗 0 の早い床のうち新で消える州は数えていない）。
import csv, os, sys, collections
sys.stdout.reconfigure(encoding='utf-8', newline='\n')
d, s0, n = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
R = []
for s in range(s0, s0 + n):
    with open(os.path.join(d, 'cap_s%d.tsv' % s), encoding='utf-8', newline='') as h: R += list(csv.DictReader(h, delimiter='\t'))
print('# (1530) low_k 種 %d〜%d・州×種の行 %d' % (s0, s0 + n - 1, len(R)))
for nm, S in (('open', [r for r in R if r['q'] == '0']), ('later', [r for r in R if r['q'] != '0'])):
    k = [(float(r['sumDes']) / float(r['firstOut']), r) for r in S]
    c = lambda t: sum(1 for x, _ in k if x < t)
    nz = sum(1 for x, _ in k if x == 0)
    tiny = sum(1 for x, _ in k if 0 < x < 0.01)
    part = sum(1 for _, r in k if int(r['nDesPos']) < int(r['nOutPos']))
    print('LOWK\t%s\tn=%d\tk<0.05=%d\tk<0.1=%d\tk<0.3=%d\tk==0=%d\t0<k<0.01=%d\tnDesPos<nOutPos=%d' % (nm, len(k), c(0.05), c(0.1), c(0.3), nz, tiny, part))
    print('R2PRED\t%s\tadd=[%d,%d]' % (nm, c(0.05), c(0.1)))
    cnt = collections.Counter((r['nation'], r['region']) for x, r in k if 0 < x < 0.1)
    for (na, rg), m in cnt.most_common(8):
        ks = sorted(x for x, r in k if r['region'] == rg and r['nation'] == na and 0 < x < 0.1)
        print('LOWTOP\t%s\t%s\t%s\tseeds=%d\tkmin=%.4g\tkmax=%.4g' % (nm, na, rg, m, ks[0], ks[-1]))
