# -*- coding: utf-8 -*-
"""(1802) 合流の記録だけの読み（c238fc の反証役 v2 の中への答え・採否に使わない・結果の前に固定）。

使い方: python -I -X utf8 rec_fc.py <生のフォルダ> <種の起点> <種の終わり> [<名札>]
数える物（merch_s の資本家の行＝州×四半期・paper_fc.py の merch と同じ行の選び方）:
  capK   資本家の人数×四半期の和（千人×四半期・人数 >0 で持ち金と物差しが有限の行）
  deepK  1 人あたりの持ち金が 0.1×物差し（capAnchorNew）の下に居る資本家の同じ和（旧の破産の線の下）
  negK   持ち金が 0 以下の資本家の同じ和
  deep%・neg%  deepK÷capK・negK÷capK（%）
種ごとに書き、最後に種の中央値の行を書く。
判定の読み（予言に書いた記録の線）: 腕の neg% の中央値が基線の 10 倍以上なら〈史実の桁の外れの候補〉として記録の先頭に書く。
"""
import csv, os, sys, statistics

csv.field_size_limit(1 << 30)
OLD_INS = 0.10


def fnum(x):
    try:
        return float(x)
    except ValueError:
        return float('nan')


def one(path):
    cap = deep = neg = 0.0
    with open(path, encoding='utf-8', newline='') as f:
        rd = csv.reader(f, delimiter='\t')
        h = next(rd)
        ix = {k: i for i, k in enumerate(h)}
        ik, ipc, ia = ix['capitalistK'], ix['capitalistSavPerCap'], ix['capAnchorNew']
        for row in rd:
            k = fnum(row[ik]); pc = fnum(row[ipc]); a = fnum(row[ia])
            if not (k > 0 and pc == pc and a == a):
                continue
            cap += k
            if pc < OLD_INS * a:
                deep += k
            if pc <= 0:
                neg += k
    return cap, deep, neg


def main():
    d, s0, s1 = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    lab = sys.argv[4] if len(sys.argv) > 4 else os.path.basename(d.rstrip('/'))
    print('label\tseed\tcapK\tdeepK\tnegK\tdeep%\tneg%')
    dp, ng = [], []
    for s in range(s0, s1 + 1):
        p = os.path.join(d, f'merch_s{s}.tsv')
        if not os.path.exists(p):
            print(f'{lab}\t{s}\tmissing'); continue
        c, de, ne = one(p)
        a = 100 * de / c if c > 0 else float('nan'); b = 100 * ne / c if c > 0 else float('nan')
        dp.append(a); ng.append(b)
        print(f'{lab}\t{s}\t{c:.4g}\t{de:.4g}\t{ne:.4g}\t{a:.3f}\t{b:.3f}')
    if dp:
        print(f'{lab}\tmedian\t\t\t\t{statistics.median(dp):.3f}\t{statistics.median(ng):.3f}')


if __name__ == '__main__':
    main()
