"""(2268) c352rb 鉄道の買いの読み手（事前登録 [4]〜[6] の表と門）。base.py（表 trrail_s を国×年で数える）を 2 つの生で回し、種の幅・平均・標準偏差と門の判定を出す。
使い方：python -I -X utf8 read_rb.py <M の生> <S11 の生> [出力の頭]    （M＝種 1〜10・S11＝種 11〜20。表 trrail_s だけを読む）"""
import csv, os, re, subprocess, sys
from statistics import mean, stdev
HERE = os.path.dirname(os.path.abspath(__file__)); ARMS = (('M', sys.argv[1], range(1, 11)), ('S11', sys.argv[2], range(11, 21))); HEAD = sys.argv[3] if len(sys.argv) > 3 else None
def g(l, k): return float(re.search(re.escape(k) + r'([-+0-9.e]+)', l)[1])
def yr(y): return lambda l: float(re.search(rf' {y}:(\S+)', l)[1]) / 1e4
COL = (('つながる州の前半−後半', lambda l: float(re.search(r'\[.*?前−後([-+0-9.]+)', l)[1])), ('同・前半が高い国×年 %', lambda l: float(re.search(r'\[.*?前半が上(\d+)%', l)[1])), ('同・同居', lambda l: float(re.search(r'\[.*?同居(\d+)', l)[1])),
       ('全州の前半−後半', lambda l: g(l, ' 前−後')), ('全州の同居', lambda l: float(re.search(r'\] 同居(\d+)', l)[1])), ('州の充足の開き', lambda l: g(l, '開き')), ('全部÷欲しい量', lambda l: g(l, '全部÷欲')), ('他州÷全部', lambda l: g(l, '他州÷全部')), ('自州÷欲しい量', lambda l: g(l, '自州÷欲')),
       ('線路 1870（万）', yr(1870)), ('線路 1900（万）', yr(1900)), ('線路 1930（万）', yr(1930)))
V, G2 = {}, {}
for arm, raw, seeds in ARMS:
    t = subprocess.run([sys.executable, '-I', '-X', 'utf8', f'{HERE}/base.py', raw, ','.join(map(str, seeds))], capture_output=True, check=True).stdout.decode('utf-8').replace('\r', '')
    if HEAD: open(f'{HEAD}_{arm}.txt', 'w', encoding='utf-8', newline='\n').write(t)
    for grp in ('全国', '清', '清のほか'):
        L = [l for l in t.splitlines() if l.split(' ')[0] == grp]; assert len(L) == len(seeds), (arm, grp, len(L))
        for nm, fn in COL: V[arm, grp, nm] = [fn(l) for l in L]
        G2[arm, grp] = sum(g(l, 'g2違反') for l in L)
for grp in ('全国', '清', '清のほか'):
    print(f'\n## {grp}\n量\t腕\t平均\t標準偏差\t種ごと（種の番号の順）')
    for nm, _ in COL:
        for arm, _, _ in ARMS: v = V[arm, grp, nm]; print(f"{nm}\t{arm}\t{mean(v):.4g}\t{stdev(v):.3g}\t{' '.join(f'{x:.4g}' for x in v)}")
print('\n## 8 国の鉄道の始まり（線路の財を初めて買えた年・表に行が無い国は出ない）')
for arm, raw, seeds in ARMS:
    for s in seeds:
        y0 = {}
        with open(f'{raw}/trrail_s{s}.tsv', encoding='utf-8-sig') as fh:
            rd = csv.reader(fh, delimiter='\t'); h = next(rd); ix = h.index('procureGotRailUnitsPerYear')
            for r in rd:
                if len(r) >= len(h) and r[ix] not in ('0', 'nan', '') and float(r[ix]) > 0:
                    for n in ('イギリス', 'フランス', 'プロイセン', 'オーストリア', 'ロシア', 'オスマン', '日本', 'アメリカ'):
                        if r[1].startswith(n): y0[n] = min(y0.get(n, 9999), int(float(r[0])))
        print(f'{arm} 種{s} ' + ' '.join(f'{n}:{y}' for n, y in y0.items()))
print('\n## 門と止める線（事前登録 [4]・[6]）')
K = 'つながる州の前半−後半'
def judge(nm, x, lo, hi): print(f"{nm}\t{x:+.4f}\t{lo}〜{hi}\t{'通る' if lo <= x <= hi else '★外れ'}")
for arm in ('M', 'S11'):
    judge(f'世1 全国の平均 {arm}', mean(V[arm, '全国', K]), -0.02, 0.05); judge(f'世3 清のほかの平均 {arm}', mean(V[arm, '清のほか', K]), -0.02, 0.05)
judge('世2 清の平均（20 種）', mean(V['M', '清', K] + V['S11', '清', K]), -0.03, 0.035)
x = mean(V['M', '全国', '線路 1900（万）']); print(f"止める線 世界の線路 1900 年・M の平均\t{x:.2f} 万\t35.53 万（基線 50.76 の 0.7 倍）以上\t{'通る' if x >= 35.53 else '★外れ'}")
print('計器の g2 違反\t' + ' '.join(f'{a}/{b}:{int(v)}' for (a, b), v in G2.items()))
