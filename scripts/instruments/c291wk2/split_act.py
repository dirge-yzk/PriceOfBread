# (2017) c291wk2 後半（腕の前の反証役の中 1 の直し）：根の内訳を、旧の分け（hf2＝労働は LaborId だけ）と新の分け（hf3＝Catalog.IsLaborGood）の 2 つの生から数える。
#   python -I -X utf8 split_act.py <hf2 の ins> <hf3 の ins> [年の区切り...]
#   労働力＝hf2 の労働・農業労働力と高度労働力＝hf3 の労働−hf2 の労働・労働でない役務＝hf3 の役務・財＝hf3 の財（hf2 の財と一致を確かめる）。
import sys, glob, os
d2, d3 = sys.argv[1], sys.argv[2]; cuts = [int(x) for x in sys.argv[3:]]
C = ['wake', 'allOutV', 'allExFillV', 'allExLabV', 'allExSvcV', 'allExMatV']
def load(d):
    per = {}
    for p in sorted(glob.glob(os.path.join(d, 'zdfill_s*.tsv'))):
        h = None
        for l in open(p, encoding='utf-8'):
            f = l.rstrip('\n').split('\t')
            if f[0] == 'year': h = f; continue
            y = int(f[0]); k = next((c for c in cuts if y < c), None)
            for kk in ('全体', k):
                b = per.setdefault(kk, [0.0] * len(C))
                for i, c in enumerate(C): b[i] += float(f[h.index(c)])
    return per
a, b = load(d2), load(d3)
print('区切り\twake\t全産出\t賄えない分÷全産出\t労働力\t農業労働力と高度労働力\t労働の計\t労働でない役務\t財\t(旧の分けの役務)\t一致の確かめ(全産出・賄えない分・財の旧÷新)')
for k in ['全体'] + sorted((x for x in a if x != '全体'), key=lambda x: (x is None, x)):
    x, y = a[k], b[k]; ex = y[2] or 1
    name = k if k == '全体' else (f'{k} 年より前' if k else f'{cuts[-1]} 年から')
    lab = x[3] / ex; flab = (y[3] - x[3]) / ex
    print(f'{name}\t{int(y[0])}\t{y[1]:.6g}\t{y[2] / (y[1] or 1):.4f}\t{lab:.4f}\t{flab:.4f}\t{y[3] / ex:.4f}\t{y[4] / ex:.4f}\t{y[5] / ex:.4f}\t({x[4] / ex:.4f})\t'
          f'{x[1] / (y[1] or 1):.6f} {x[2] / ex:.6f} {x[5] / (y[5] or 1):.6f}')
