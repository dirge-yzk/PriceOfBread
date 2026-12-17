# (2017) c291wk2 線の頭の読み：zdfill_act.py を当てた計器 zdfill_s の列を数える（起きた月の実際の引き出しで割った在庫の分布と、量の物差し）。
#   python -I -X utf8 count_act.py <計器の出力フォルダ> [年の区切り...]
import sys, glob, os
d = sys.argv[1]; cuts = [int(x) for x in sys.argv[2:]]
CI = ['wake', 'wkA01', 'wkA1', 'wkAge1', 'wkF1']
CD = ['wkOutV', 'wkExStkV', 'wkExFillV', 'allOutV', 'allExFillV']
def show(name, t, v):
    w = t[0] or 1; ao = v[3] or 1; wo = v[0] or 1
    print(f'{name}\twake {t[0]}\t在庫÷実際の産出 0.1未満 {t[1]/w:.4f} 1未満 {t[2]/w:.4f} 1以上 {t[3]/w:.4f}\t起きた月の充足が1 {t[4]/w:.4f}')
    print(f'{name}\t量（値段×量）\t起きた月の産出 {v[0]:.6g}（全産出の {v[0]/ao:.6f}）\t在庫で賄えない分 {v[1]:.6g}（起きた月の産出の {v[1]/wo:.4f}・全産出の {v[1]/ao:.6f}）'
          f'\tその月の配り率で賄えない分 {v[2]:.6g}（起きた月の産出の {v[2]/wo:.4f}・全産出の {v[2]/ao:.6f}）')
    print(f'{name}\t全ての作り手\t産出 {v[3]:.6g}\tその月の配り率で賄えない分 {v[4]:.6g}（全産出の {v[4]/ao:.6f}）\t起きた月の分÷全ての分 {v[2]/(v[4] or 1):.6f}')
tot = [0]*5; totv = [0.0]*5; per = {}
for p in sorted(glob.glob(os.path.join(d, 'zdfill_s*.tsv'))):
    h = None
    for l in open(p, encoding='utf-8'):
        f = l.rstrip('\n').split('\t')
        if f[0] == 'year': h = f; continue
        y = int(f[0]); k = next((c for c in cuts if y < c), None)
        b, bv = per.setdefault(k, ([0]*5, [0.0]*5))
        for i, c in enumerate(CI):
            x = int(f[h.index(c)]); tot[i] += x; b[i] += x
        for i, c in enumerate(CD):
            x = float(f[h.index(c)]); totv[i] += x; bv[i] += x
show('全体', tot, totv)
for k in sorted(per, key=lambda x: (x is None, x)):
    if cuts: show(f'{k} 年より前' if k else f'{cuts[-1]} 年から', *per[k])
