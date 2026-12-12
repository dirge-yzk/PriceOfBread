# (1811) c241pb 合流の記録だけの読み（門にしない・表を読むだけ・エンジンの関数を呼ばない）。
#   pband_s の年 1790・1850・1913・1950 で、倒産の作り手×月の 3 つの数を並べる。
#     全部＝bankruptFrozenMonths＋bankruptMovingMonths（Bankrupt の印の全部・(1807)）
#     死＝bankruptDeadFrozenMonths＋bankruptDeadMovingMonths（.cost の倒産と同じ集団＝能力 0・産出 0・建設済み・担い手の人数≠0.0・(1811)）
#     凍った側の割合（死の中）
#   死の和は全部の和以下であること（Bankrupt の部分集合）を行ごとに確かめ、破れた行の数を出す。
#   .cost の倒産（DeadProdBankrupt）の件数との比は、年別でなく走り全体の和どうし（.cost の台帳は年別を持たない）。
#   --cost <.cost のカード> を渡すと、DeadProdBankrupt を含む行を写して並べる（眠りの印の分と周の後〜月末の変化の分の食い違いが差になる）。
#   使い方: python -X utf8 -I bk_dead.py 名前=計器つきの出力のフォルダ [--cost カード] ...（種は全て足す）
import csv, sys, glob, os
sys.stdout.reconfigure(encoding='utf-8')
YEARS = (1790, 1850, 1913, 1950)
def num(s):
    try: return float(s)
    except ValueError: return float('nan')
args = sys.argv[1:]
cost = None
if '--cost' in args:
    i = args.index('--cost'); cost = args[i + 1]; del args[i:i + 2]
for arg in args:
    k, d = arg.split('=', 1)
    acc = {y: [0.0, 0.0, 0.0, 0.0, 0] for y in YEARS}   # 全部凍・全部動・死凍・死動・行
    allsum = [0.0, 0.0]; broken = 0; rows = 0
    for f in sorted(glob.glob(os.path.join(d, 'pband_s*.tsv'))):
        r = csv.reader(open(f, encoding='utf-8'), delimiter='\t'); h = next(r)
        ix = {n: i for i, n in enumerate(h)}
        need = ('year', 'bankruptFrozenMonths', 'bankruptMovingMonths', 'bankruptDeadFrozenMonths', 'bankruptDeadMovingMonths')
        if any(n not in ix for n in need):
            print(f'{k}: {os.path.basename(f)} に新しい列が無い'); break
        for row in r:
            af, am = num(row[ix['bankruptFrozenMonths']]), num(row[ix['bankruptMovingMonths']])
            df, dm = num(row[ix['bankruptDeadFrozenMonths']]), num(row[ix['bankruptDeadMovingMonths']])
            rows += 1; allsum[0] += af + am; allsum[1] += df + dm
            if df + dm > af + am: broken += 1
            y = int(num(row[ix['year']]))
            if y in acc:
                a = acc[y]; a[0] += af; a[1] += am; a[2] += df; a[3] += dm; a[4] += 1
    for y in YEARS:
        a = acc[y]; t = a[2] + a[3]
        print(f'{k} {y}: 行 {a[4]}・全部 {a[0] + a[1]:.0f}（凍 {a[0]:.0f}・動 {a[1]:.0f}）・死 {t:.0f}（凍 {a[2]:.0f}・動 {a[3]:.0f}）・死÷全部 {(t / (a[0] + a[1])) if a[0] + a[1] > 0 else float("nan"):.3f}・死の凍った側 {(a[2] / t) if t > 0 else float("nan"):.3f}')
    print(f'{k} 走り全体: 行 {rows}・全部 {allsum[0]:.0f}・死 {allsum[1]:.0f}・死が全部を超えた行 {broken}（0 のはず）')
if cost:
    for line in open(cost, encoding='utf-8', errors='replace'):
        if 'DeadProdBankrupt' in line: print('cost:', line.rstrip())
