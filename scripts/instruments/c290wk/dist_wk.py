# (2013) c290wk 線の頭の確かめ：zdfill_s（在庫÷必要の列を足した使い捨ての計器＝zdfill_need.patch）の分布を数える。
# 使い方: python -I -X utf8 dist_wk.py <ins のフォルダ> [年の区切り（既定 1800,1850,1900）]
# wakeNeed0＝起きた作り手の前の月に、需要 0・在庫が正の投入の財の必要（州の作り手の DesiredOutput×投入の量の和）が 0
# wakeLt01・wakeLt1＝在庫÷必要の最小が 0.1 未満・1 未満／残り（wake−wakeNeed0−wakeLt1）＝1 以上
import csv, glob, os, sys
sys.stdout.reconfigure(newline='\n')   # measurements/ は LF
d = sys.argv[1]
cuts = [int(x) for x in (sys.argv[2] if len(sys.argv) > 2 else '1800,1850,1900').split(',')]
K = ['zdPos', 'zdPosNeed0', 'zdPosLt1', 'fillDiff', 'wake', 'wakeNeed0', 'wakeLt01', 'wakeLt1']
def blk(y):
    lo = None
    for c in cuts:
        if y < c: return f'〜{c - 1}' if lo is None else f'{lo}〜{c - 1}'
        lo = c
    return f'{lo}〜'
tot = {}
files = sorted(glob.glob(os.path.join(d, 'zdfill_s*.tsv')))
for f in files:
    for r in csv.DictReader(open(f, encoding='utf-8'), delimiter='\t'):
        for key in ('全体', blk(int(r['year']))):
            t = tot.setdefault(key, dict.fromkeys(K, 0))
            for k in K: t[k] += int(r[k])
print(f'ins {d}・表 {len(files)} 本')
print('区間\twake\t必要0\t1未満\t0.1未満\t1以上\t必要0の割合\t1未満の割合\t需要0在庫正の財×月\tその中で必要0\tその中で1未満')
for key, t in tot.items():
    w = t['wake']; ge1 = w - t['wakeNeed0'] - t['wakeLt1']
    print(f"{key}\t{w}\t{t['wakeNeed0']}\t{t['wakeLt1']}\t{t['wakeLt01']}\t{ge1}\t{t['wakeNeed0'] / max(w, 1):.4f}\t{t['wakeLt1'] / max(w, 1):.4f}\t{t['zdPos']}\t{t['zdPosNeed0']}\t{t['zdPosLt1']}")
