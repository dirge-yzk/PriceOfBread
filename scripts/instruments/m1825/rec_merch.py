# (1825) 記録だけ：商人の層の貯蓄と借り（c245tb の反証役 v2 の低〈商人への払いを消すと商人の借りが増える向き〉を読む）。
#   使い方: python -I -X utf8 rec_merch.py base=<基線の生> arm=<腕の生> sb=<1|11>
#   class_s の className=商人 の savingsStock・negativeSavingsStock（全ての行の和）と merch_s の merchantDebt（全ての行の和）を種ごとに足し、10 種の和の 腕÷基 を出す。
#   エンジンの関数を呼ばない・表を自分で読む。門にしない。
import csv, os, sys

args = dict(a.split('=', 1) for a in sys.argv[1:])
BASE, ARM, SB = args['base'], args['arm'], int(args.get('sb', '1'))
csv.field_size_limit(1 << 30)


def fl(x):
    try:
        v = float(x)
        return v if v == v else 0.0
    except Exception:
        return 0.0


def sums(d, s):
    out = {}
    p = os.path.join(d, f'class_s{s}.tsv')
    if os.path.exists(p):
        with open(p, encoding='utf-8', newline='') as f:
            r = csv.DictReader(f, delimiter='\t')
            a = b = 0.0
            for row in r:
                if row.get('className') == '商人':
                    a += fl(row.get('savingsStock'))
                    b += fl(row.get('negativeSavingsStock'))
            out['商人の貯蓄'] = a
            out['商人の負の貯蓄'] = b
    p = os.path.join(d, f'merch_s{s}.tsv')
    if os.path.exists(p):
        with open(p, encoding='utf-8', newline='') as f:
            r = csv.DictReader(f, delimiter='\t')
            out['merchantDebt'] = sum(fl(row.get('merchantDebt')) for row in r)
    return out


tot = {'base': {}, 'arm': {}}
for s in range(SB, SB + 10):
    for k, d in (('base', BASE), ('arm', ARM)):
        for n, v in sums(d, s).items():
            tot[k][n] = tot[k].get(n, 0.0) + v
print(f'種 {SB}〜{SB + 9}・10 種の和（全ての行）')
for n in ('商人の貯蓄', '商人の負の貯蓄', 'merchantDebt'):
    b, a = tot['base'].get(n), tot['arm'].get(n)
    if b is None or a is None:
        print(f'{n}\t表なし')
        continue
    print(f'{n}\t基 {b:.6g}\t腕 {a:.6g}\t腕÷基 {a / b if b else float("nan"):.4f}')
