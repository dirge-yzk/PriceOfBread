# (2013) c290wk 後半：zdfill_own.py を当てた計器 zdfill_s の列 wkNeed0・wkLt01・wkLt1・wkGe1 を数える（起きた月のその作り手の必要で割った在庫の分布）。
#   python -I -X utf8 count_own.py <計器の出力フォルダ> [年の区切り...]
import sys, glob, os
d = sys.argv[1]; cuts = [int(x) for x in sys.argv[2:]]
C = ['wake', 'wkNeed0', 'wkLt01', 'wkLt1', 'wkGe1']
def show(name, t):
    w = t[0] or 1
    print(f'{name}\twake {t[0]}\t必要0 {t[1]}\t0.1未満 {t[2]}\t1未満 {t[3]}\t1以上 {t[4]}\t割合 必要0 {t[1]/w:.4f} 0.1未満 {t[2]/w:.4f} 1未満 {t[3]/w:.4f} 1以上 {t[4]/w:.4f}')
tot = [0]*5; per = {}
for p in sorted(glob.glob(os.path.join(d, 'zdfill_s*.tsv'))):
    h = None
    for l in open(p, encoding='utf-8'):
        f = l.rstrip('\n').split('\t')
        if f[0] == 'year': h = f; continue
        y = int(f[0]); k = next((c for c in cuts if y < c), None)
        b = per.setdefault(k, [0]*5)
        for i, c in enumerate(C):
            v = int(f[h.index(c)]); tot[i] += v; b[i] += v
show('全体', tot)
for k in sorted(per, key=lambda x: (x is None, x)):
    if cuts: show(f'{k} 年より前' if k else f'{cuts[-1]} 年から', per[k])
