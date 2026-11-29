# (1457) c157lg 紙の台本 2：機関車の在庫・産出・越境の輸入と輸出を、自国の発見（trnation_s の railGateFlag）で分けて数える（nationgood_s・10 種の和）。
# python -X utf8 stock_lg.py <フォルダ>
import sys, csv, collections
csv.field_size_limit(10**9)
d = sys.argv[1]
GOODS = sys.argv[2].split(',') if len(sys.argv) > 2 else ['機関車']   # (1457) 腕の前の反証の指摘 1：線路の財も同じ形で数える（第 2 引数 機関車,線路）
agg = collections.defaultdict(lambda: [0, 0.0, 0.0, 0.0, 0.0, 0.0])
for s in range(1, 11):
    gate = {}
    for r in csv.DictReader(open('%s/trnation_s%d.tsv' % (d, s), encoding='utf-8'), delimiter='\t'):
        try: gate[(int(r['year']), r['nation'])] = int(float(r['railGateFlag']))
        except ValueError: pass
    for r in csv.DictReader(open('%s/nationgood_s%d.tsv' % (d, s), encoding='utf-8'), delimiter='\t'):
        if r['good'] not in GOODS: continue
        y = int(r['year'])
        if y not in (1790, 1800, 1810, 1820, 1830, 1850, 1880, 1913): continue
        g = gate.get((y, r['nation']), -1)
        a = agg[(r['good'], y, g)]; a[0] += 1
        for i, k in enumerate(['stockQty', 'producedQty', 'crossImportQty', 'demandQty', 'crossExportQty']):
            try: a[i + 1] += float(r[k])
            except ValueError: pass
print('財 年 自国の発見 国×種 在庫の和 産出 越境の輸入 需要 越境の輸出（nationgood_s・10 種の和・その年の行）')
for k in sorted(agg): print(k[0], k[1], k[2], agg[k][0], '%.4g %.4g %.4g %.4g %.4g' % tuple(agg[k][1:]))
